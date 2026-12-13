import 'dart:math' as math;

import 'package:vector_math/vector_math.dart';

import 'cloud_field.dart';

/// Algo que cruza las nubes y las aparta (`clouds.md` §4.1): un jugador,
/// su ave, un ave salvaje, la base voladora…
typedef CloudMover = ({Object id, Vector3 position, double size});

/// Un tramo del hueco: un tubo de [a] a [b] (xyz: posición del mundo; w:
/// fuerza, 1 recién abierto, 0 ya cerrado) del grosor [size].
typedef WakeSegment = ({Vector4 a, Vector4 b, double size});

/// Las estelas de todo lo que vuela por la capa de nubes (`clouds.md`
/// §4.1). Es la misma cuenta que `Carve()` en `shaders/clouds_raymarch.frag`: si cambias
/// una, cambia la otra.
///
/// Cada PC la arma con las posiciones que ve (las suyas y las que le
/// llegan de los demás): en el online todos ven los mismos huecos sin
/// mandar nada nuevo por la red.
class CloudWakes {
  CloudWakes({this.heal = 8, this.points = 6});

  /// Cuánto tarda en cerrarse un hueco.
  final double heal;

  /// Puntos fijos por estela (más la cabeza, pegada al cuerpo).
  final int points;

  /// Tubos que recibe el shader.
  static const maxSegments = 12;

  /// Radio del hueco de un empujador de tamaño 1, recién abierto.
  static const baseRadius = 6.5;

  /// Cada cuánto se fija un punto: así el más viejo ya se cerró cuando
  /// sale de la lista (nada reaparece de golpe).
  double get interval => heal / (points - 1);

  final Map<Object, _Wake> _wakes = {};

  /// Cuántas estelas hay abiertas (para los tests).
  int get count => _wakes.length;

  /// Anota dónde está cada empujador en [time]. Los que no están en la
  /// capa no dejan puntos nuevos; una estela sin nada abierto se olvida.
  void update(Iterable<CloudMover> movers, double time, CloudField field) {
    final drift = CloudField.wind * time;
    final seen = <Object>{};
    for (final m in movers) {
      final h = m.position.length - field.seaRadius;
      final margin = baseRadius * m.size;
      final inside = h > field.bottom - margin && h < field.top + margin;
      final wake = _wakes[m.id];
      if (!inside) continue;
      seen.add(m.id);
      // En el espacio del viento: el hueco viaja con la nube.
      final q = m.position + drift;
      final w = wake ?? (_wakes[m.id] = _Wake(m.size));
      w.size = m.size;
      w.head = (q: q, time: time);
      if (w.fixed.isEmpty || time - w.fixed.last.time >= interval) {
        w.fixed.add((q: q, time: time));
        if (w.fixed.length > points) w.fixed.removeAt(0);
      }
    }
    for (final e in _wakes.entries) {
      if (!seen.contains(e.key)) e.value.head = null;
    }
    _wakes.removeWhere((_, w) => w.fixed.every((p) => time - p.time >= heal));
  }

  double _strength(double born, double time) =>
      1 - ((time - born) / heal).clamp(0.0, 1.0);

  /// Los tubos abiertos, de los más cercanos a [camera] a los más lejos
  /// (como mucho [maxSegments]).
  List<WakeSegment> segments(Vector3 camera, double time) {
    final drift = CloudField.wind * time;
    final all = <(double, WakeSegment)>[];
    for (final w in _wakes.values) {
      final pts = [...w.fixed, ?w.head];
      Vector4 at(({Vector3 q, double time}) p) {
        final x = p.q - drift;
        return Vector4(x.x, x.y, x.z, _strength(p.time, time));
      }

      for (var i = 0; i + 1 < pts.length; i++) {
        final a = at(pts[i]), b = at(pts[i + 1]);
        if (a.w <= 0 && b.w <= 0) continue;
        final seg = (a: a, b: b, size: w.size);
        all.add((_distance(camera, seg), seg));
      }
      if (pts.length == 1) {
        final a = at(pts.first);
        if (a.w > 0) {
          final seg = (a: a, b: a, size: w.size);
          all.add((_distance(camera, seg), seg));
        }
      }
    }
    all.sort((x, y) => x.$1.compareTo(y.$1));
    return [for (final s in all.take(maxSegments)) s.$2];
  }

  static double _distance(Vector3 p, WakeSegment s) {
    final (d, _) = segmentDistance(p, s.a.xyz, s.b.xyz);
    return d;
  }

  /// Distancia de [p] al tramo [a]–[b] y en qué parte del tramo cae (0 en
  /// [a], 1 en [b]).
  static (double, double) segmentDistance(Vector3 p, Vector3 a, Vector3 b) {
    final ab = b - a;
    final len2 = ab.length2;
    final t = len2 < 1e-6 ? 0.0 : ((p - a).dot(ab) / len2).clamp(0.0, 1.0);
    return ((a + ab * t).distanceTo(p), t);
  }

  /// Radio del hueco con fuerza [s]: el primer 1,6 s se abre de golpe
  /// (hasta 1,5 veces) y luego se cierra despacio.
  static double radius(double s, double size) =>
      baseRadius * size * math.sqrt(s) * (1 + 0.5 * _smoothstep(0.8, 1, s));

  /// Cuánto sube el centro del hueco en el ¡pum! (fracción del radio).
  static double lift(double s) => 0.3 * _smoothstep(0.8, 1, s);

  /// Cuánta nube queda en [p] (1 intacta, 0 hueco) y cuánto se amontona
  /// en el borde ([rim], 0..1). [up] es la vertical local.
  static (double keep, double rim) carve(
    Vector3 p,
    Vector3 up,
    List<WakeSegment> segments,
  ) {
    var keep = 1.0, rim = 0.0;
    for (final s in segments) {
      final (_, t) = segmentDistance(p, s.a.xyz, s.b.xyz);
      final w = s.a.w + (s.b.w - s.a.w) * t;
      if (w <= 0) continue;
      final r = radius(w, s.size);
      // El ¡pum! empuja hacia arriba: el hueco se corre a la vertical.
      final c = s.a.xyz + (s.b.xyz - s.a.xyz) * t + up * (r * lift(w));
      final d = c.distanceTo(p);
      keep *= _smoothstep(r * 0.45, r, d);
      rim = math.max(
          rim, w * _smoothstep(r * 0.7, r, d) * _smoothstep(r * 1.5, r, d));
    }
    return (keep, rim);
  }

  /// Una esfera que envuelve todos los tubos (xyz centro, w radio; 0 si no
  /// hay): los pasos del rayo fuera de ella no miran los tubos.
  static Vector4 bounds(List<WakeSegment> segments) {
    if (segments.isEmpty) return Vector4.zero();
    final lo = Vector3.all(double.infinity), hi = -lo;
    var pad = 0.0;
    for (final s in segments) {
      for (final v in [s.a.xyz, s.b.xyz]) {
        Vector3.min(lo, v, lo);
        Vector3.max(hi, v, hi);
      }
      pad = math.max(pad, radius(1, s.size) * 1.6);
    }
    final c = (lo + hi) * 0.5;
    return Vector4(c.x, c.y, c.z, lo.distanceTo(hi) * 0.5 + pad);
  }

  static double _smoothstep(double e0, double e1, double x) {
    final t = ((x - e0) / (e1 - e0)).clamp(0.0, 1.0);
    return t * t * (3 - 2 * t);
  }
}

class _Wake {
  _Wake(this.size);
  double size;
  final List<({Vector3 q, double time})> fixed = [];
  ({Vector3 q, double time})? head;
}
