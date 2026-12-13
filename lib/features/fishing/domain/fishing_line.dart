import 'dart:math' as math;

import 'package:vector_math/vector_math.dart' as vm;

/// El sedal como cuerda (`pesca_y_cocina.md` §4.2.14, TABLERO 15): una
/// cadena de puntos con peso (Verlet, a paso fijo) atada a la punta de la
/// caña y al corcho. Flojo cuelga con su curva y la punta que toca el agua
/// flota encima; tenso se pone recto y, cerca del tope, vibra.
class FishingLine {
  FishingLine({this.segments = 24});

  /// Tramos de la cuerda.
  final int segments;

  /// Paso fijo de la física (nunca atado al cuadro).
  static const step = 1 / 120;

  /// Gravedad en u/s²: la cuerda es liviana y el viento la frena.
  static const gravity = 2.6;

  /// Frenado por el aire (por paso): no se columpia sin fin.
  static const drag = 0.04;

  /// Cuánto más larga que la distancia es la cuerda floja (tenso 0) y
  /// tensa (tenso 1).
  static const slackLoose = 0.1, slackTight = 0.002;

  /// Desde qué tensión vibra, y cuánto a tope (u).
  static const hum = 0.75, humAmp = 0.006;

  /// Vueltas del resolvedor de largos por paso.
  static const iterations = 8;

  final List<vm.Vector3> points = [];
  final List<vm.Vector3> _prev = [];
  final List<double> _floor = [];

  /// Lo que flota sobre el agua (u): se ve entera, sin hundirse a ratos.
  static const lift = 0.004;
  double _acc = 0;

  /// El largo de reposo de un tramo para [len] de punta a corcho.
  static double restOf(double len, double taut, int segments) {
    final t = taut.clamp(0.0, 1.0);
    final slack = slackTight + (slackLoose - slackTight) * (1 - t) * (1 - t);
    return len * (1 + slack) / segments;
  }

  /// Pone la cuerda recta de [from] a [to] (al lanzar o al empezar).
  void reset(vm.Vector3 from, vm.Vector3 to) {
    points.clear();
    _prev.clear();
    for (var i = 0; i <= segments; i++) {
      final t = i / segments;
      final p = from * (1 - t) + to * t;
      points.add(p);
      _prev.add(p.clone());
    }
    _acc = 0;
  }

  /// Avanza [dt] segundos con los extremos en [from] (punta) y [to]
  /// (corcho). [up] es el arriba local; [surfaceAt] da el radio del agua
  /// (o del suelo) en una dirección: la cuerda no se hunde, flota sobre
  /// las olas de verdad (con el radio del corcho para todo, el agua que
  /// sube la tapaba a pedazos y se veía quebrada). Se mira una vez por
  /// punto y cuadro. [taut] 0..1, [clock] para la vibración.
  void update(double dt, vm.Vector3 from, vm.Vector3 to, vm.Vector3 up,
      double Function(vm.Vector3 unitDirection) surfaceAt, double taut,
      double clock) {
    if (points.length != segments + 1) reset(from, to);
    while (_floor.length < points.length) {
      _floor.add(0);
    }
    for (var i = 1; i < segments; i++) {
      _floor[i] = surfaceAt(points[i].normalized());
    }
    _floor[0] = _floor[1];
    _floor[segments] = _floor[segments - 1];
    // El suelo facetado de la orilla, alisado (2 pasadas de 1-2-1): si no,
    // la cuerda tirada encima copiaba cada faceta y salía en zigzag.
    for (var pass = 0; pass < 2; pass++) {
      var before = _floor[0];
      for (var i = 1; i < segments; i++) {
        final here = _floor[i];
        _floor[i] = (before + 2 * here + _floor[i + 1]) / 4;
        before = here;
      }
    }
    for (var i = 1; i < segments; i++) {
      _floor[i] += lift;
    }
    final rest = restOf(from.distanceTo(to), taut, segments);
    _acc = math.min(_acc + dt, 0.1);
    final g = up * (-gravity * step * step);
    final tmp = vm.Vector3.zero();
    while (_acc >= step) {
      _acc -= step;
      for (var i = 1; i < segments; i++) {
        final p = points[i], q = _prev[i];
        tmp
          ..setFrom(p)
          ..sub(q)
          ..scale(1 - drag);
        q.setFrom(p);
        p
          ..add(tmp)
          ..add(g);
      }
      points.first.setFrom(from);
      points.last.setFrom(to);
      for (var k = 0; k < iterations; k++) {
        for (var i = 0; i < segments; i++) {
          final a = points[i], b = points[i + 1];
          tmp
            ..setFrom(b)
            ..sub(a);
          final d = tmp.length;
          if (d < 1e-9) continue;
          final diff = (d - rest) / d;
          final wa = i == 0 ? 0.0 : 0.5, wb = i + 1 == segments ? 0.0 : 0.5;
          final s = wa + wb;
          if (s == 0) continue;
          a.addScaled(tmp, diff * wa / s);
          b.addScaled(tmp, -diff * wb / s);
        }
        // Tenso, las vueltas sobrantes lo enderezan del todo: sin esto, con
        // pocas vueltas queda una panza aunque el largo sea justo.
        if (taut > 0.9) {
          final k2 = (taut - 0.9) * 2;
          for (var i = 1; i < segments; i++) {
            final t = i / segments;
            tmp
              ..setFrom(from)
              ..scale(1 - t)
              ..addScaled(to, t)
              ..sub(points[i]);
            points[i].addScaled(tmp, k2);
          }
        }
      }
      // Flota: lo que toca el agua se queda encima.
      for (var i = 1; i < segments; i++) {
        final p = points[i];
        final r = p.length;
        if (r < _floor[i]) p.scale(_floor[i] / r);
      }
    }
    _hum = taut > hum ? humAmp * (taut - hum) / (1 - hum) : 0;
    _clock = clock;
  }

  double _hum = 0, _clock = 0;

  /// La vibración (u) del punto [i] cerca del tope: una onda que corre por
  /// la cuerda; 0 en los extremos.
  double humAt(int i) {
    if (_hum == 0) return 0;
    final t = i / segments;
    return _hum * math.sin(math.pi * t) * math.sin(_clock * 55 + t * 9);
  }

  /// Cuánto cuelga el punto más bajo bajo la recta (u), para pruebas y
  /// fotos.
  double sagBelow(vm.Vector3 up) {
    if (points.length < 3) return 0;
    final a = points.first, b = points.last;
    var most = 0.0;
    for (var i = 1; i < points.length - 1; i++) {
      final t = i / segments;
      final line = a * (1 - t) + b * t;
      most = math.max(most, (line - points[i]).dot(up));
    }
    return most;
  }
}
