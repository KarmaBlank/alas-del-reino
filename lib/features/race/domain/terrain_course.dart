import 'dart:math' as math;

import 'package:vector_math/vector_math.dart';

import '../../planet/domain/terrain_sampler.dart';
import 'race.dart';

/// Los tres tipos de carrera (`carreras_tierra_agua.md` §1). El índice va
/// por la red (`tipo`): no reordenar.
enum RaceKind {
  air('aérea'),
  land('terrestre'),
  water('acuática');

  const RaceKind(this.label);
  final String label;

  static RaceKind of(Object? index) =>
      index is num && index >= 0 && index < values.length
      ? values[index.toInt()]
      : air;
}

/// Lo que un circuito necesita saber del planeta (Dart puro: lo cumple el
/// muestreador en un isolate, o un doble en los tests).
abstract interface class CourseGround {
  /// Radio del planeta (el nivel del mar).
  double get radius;

  /// Altura del suelo sobre el mar (u) en la dirección unitaria [dir].
  double height(Vector3 dir);

  /// Altura del agua sobre el mar (0 en el mar, la del lago en un lago) si
  /// hay agua sobre el suelo; null en tierra seca.
  double? waterLevel(Vector3 dir);

  /// Las dos cosas de una vez (más barato que pedirlas por separado).
  ({double height, double? water}) probe(Vector3 dir);
}

/// [CourseGround] con el muestreador del terreno (con su atlas: lagos).
class SamplerCourseGround implements CourseGround {
  SamplerCourseGround(this.sampler);
  final TerrainSampler sampler;

  @override
  double get radius => sampler.config.radius;

  @override
  double height(Vector3 dir) =>
      sampler.elevation(dir.x, dir.y, dir.z) * sampler.config.maxElevation;

  @override
  double? waterLevel(Vector3 dir) => probe(dir).water;

  @override
  ({double height, double? water}) probe(Vector3 dir) {
    final h = height(dir);
    if (h < 0) return (height: h, water: 0);
    final lake = sampler.lakeLevel(dir.x, dir.y, dir.z);
    return (height: h, water: lake != null && h < lake ? lake : null);
  }
}

/// Circuitos de tierra y agua sobre el terreno (§2).
abstract final class TerrainCourse {
  static const gates = 10;

  /// Tamaño del óvalo a escala completa (u).
  static const landLength = 700.0, landWidth = 380.0;
  static const waterLength = 600.0, waterWidth = 350.0;

  /// Cada cuánto se mira el terreno a lo largo del circuito (u).
  static const sampleStep = 8.0;

  static const maxSlope = 0.45;
  static const minLand = 0.6;
  static const minDepth = 1.2;

  /// Agua que una montura de tierra vadea en un tramo (nunca en una
  /// puerta): los llanos tienen muchos charcos y lagunas.
  static const maxFord = 0.8;
  static const landGateHeight = 1.6, waterGateHeight = 1.2;

  static const _scales = [1.0, 0.7, 0.5, 0.35, 0.25];

  /// Rumbos que se prueban (de a 360° / [_turns], el pedido primero).
  static const _turns = 12;

  /// El circuito de [kind] que sale de [at] hacia [forward], o null si no
  /// cabe (§2). Para [RaceKind.air] usar `RaceCourse.around`.
  static RaceCourse? build({
    required Vector3 at,
    required Vector3 forward,
    required RaceKind kind,
    required CourseGround ground,
  }) {
    assert(kind != RaceKind.air);
    final up = at.normalized();
    var f0 = forward - up * forward.dot(up);
    if (f0.length2 < 1e-12) {
      f0 = up.cross(up.y.abs() < 0.9 ? Vector3(0, 1, 0) : Vector3(1, 0, 0));
    }
    f0.normalize();
    final side0 = up.cross(f0)..normalize();
    for (var k = 0; k < _turns; k++) {
      final ang = k * 2 * math.pi / _turns;
      final f = f0 * math.cos(ang) + side0 * math.sin(ang);
      for (final hand in const [1.0, -1.0]) {
        final r = up.cross(f)..scale(hand);
        for (final s in _scales) {
          final c = _try(up, f, r, s, kind, ground);
          if (c != null) return c;
        }
      }
    }
    return null;
  }

  /// Cuánto se puede correr cada puerta por el óvalo: escala del radio y
  /// giro (rad), en orden de preferencia.
  static const _slides = [1.0, 0.85, 1.15, 0.7, 1.3, 0.55, 1.45];
  static const _nudges = [0.0, 0.12, -0.12, 0.24, -0.24];

  static RaceCourse? _try(
    Vector3 up,
    Vector3 f,
    Vector3 r,
    double scale,
    RaceKind kind,
    CourseGround ground,
  ) {
    final land = kind == RaceKind.land;
    final len = (land ? landLength : waterLength) * scale;
    final wid = (land ? landWidth : waterWidth) * scale;
    final radius = ground.radius;
    // El óvalo pasa por la salida (a = 0) y se abre hacia [r]; cada puerta
    // puede correrse hacia adentro o afuera ([k]) y por el óvalo ([a]).
    final center = up * radius + r * (len / 2);
    Vector3 dirAt(double a, double k) =>
        (center +
                r * (-math.cos(a) * len / 2 * k) +
                f *
                    ((wid / 2 * math.sin(a) + 60 * scale * math.sin(3 * a)) *
                        k))
            .normalized();

    // Altura de la superficie donde va la montura, o null si no sirve.
    // Con [gate], una montura de tierra no vadea.
    double? surface(Vector3 d, {bool gate = false}) {
      final p = ground.probe(d);
      final h = p.height, w = p.water;
      if (land) {
        if (w == null) return h >= minLand ? h : null;
        return !gate && w - h <= maxFord ? w : null;
      }
      return (w != null && w - h >= minDepth) ? w : null;
    }

    // Si el tramo recto de [a] (a altura [ha]) a [b] se puede correr.
    bool leg(Vector3 a, double ha, Vector3 b) {
      final span = (b - a).length * radius;
      // El agua se mira más fino: un bajo angosto encalla a la montura.
      final n = math.max(
        2,
        (span / (land ? sampleStep : sampleStep / 2)).ceil(),
      );
      var prev = a, prevH = ha;
      for (var i = 1; i <= n; i++) {
        final d = (a * (1 - i / n) + b * (i / n))..normalize();
        final h = surface(d);
        if (h == null) return false;
        if (land) {
          final step = (d - prev).length * radius;
          if (step > 0 && (h - prevH).abs() / step > maxSlope) return false;
        }
        prev = d;
        prevH = h;
      }
      return true;
    }

    final start = dirAt(0, 1);
    final h0 = surface(start, gate: true);
    if (h0 == null) return null;
    final lift = land ? landGateHeight : waterGateHeight;
    final rings = <RaceRing>[];
    var prev = start, prevH = h0;
    for (var g = 1; g <= gates; g++) {
      final a = 2 * math.pi * g / gates;
      Vector3? pick;
      double? pickH;
      if (g == gates) {
        // La última es la línea de salida: la meta.
        if (leg(prev, prevH, start)) {
          pick = start;
          pickH = h0;
        }
      } else {
        search:
        for (final k in _slides) {
          for (final j in _nudges) {
            final d = dirAt(a + j, k);
            final h = surface(d, gate: true);
            if (h == null || !leg(prev, prevH, d)) continue;
            pick = d;
            pickH = h;
            break search;
          }
        }
      }
      if (pick == null || pickH == null) return null;
      final tangent = dirAt(a + 0.02, 1) - dirAt(a - 0.02, 1);
      tangent.sub(pick * tangent.dot(pick));
      rings.add(RaceRing(pick * (radius + pickH + lift), tangent.normalized()));
      prev = pick;
      prevH = pickH;
    }
    return RaceCourse.custom(rings, start * (radius + h0 + lift), f.clone());
  }

  /// Largo de una vuelta: de la salida por todas las puertas (u).
  static double lapLength(RaceCourse c) {
    var total = 0.0;
    var prev = c.start;
    for (final ring in c.rings) {
      total += prev.distanceTo(ring.center);
      prev = ring.center;
    }
    return total;
  }
}
