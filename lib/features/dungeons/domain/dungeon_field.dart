import 'dart:math' as math;

import 'package:vector_math/vector_math.dart';

import 'temple_plan.dart';

/// Un templo puesto en el mundo.
class DungeonSite {
  const DungeonSite({
    required this.id,
    required this.center,
    required this.yaw,
    required this.floor,
    required this.steps,
    required this.skirt,
  });

  final int id;

  /// Dirección unitaria del medio de la huella.
  final Vector3 center;

  /// Hacia dónde mira el frente, en el plano tangente (`tangentBasis`).
  final double yaw;

  /// Radio del piso (desde el centro del planeta).
  final double floor;

  /// Niveles de la escalinata y de muro bajo el podio.
  final int steps, skirt;
}

/// Las mazmorras del planeta (`mazmorras.md` §3): una por celda de [cell]
/// u donde cabe. Sale de la semilla y del terreno original, sin guardar
/// nada.
class DungeonField {
  DungeonField({
    required this.seed,
    required this.seaRadius,
    required this.ground,
    this.avoid,
    this.cell = 3000,
    this.tries = 40,
  });

  final int seed;
  final double seaRadius, cell;
  final double Function(Vector3 unitDirection) ground;

  /// Lugares ocupados (aldeas, santuarios, el inicio).
  final bool Function(Vector3 unitDirection)? avoid;
  final int tries;

  /// Cuánto puede cambiar el suelo en la huella (u).
  static const maxRelief = 3.0;

  final Map<int, DungeonSite?> _cache = {};

  static int idOf(int x, int y, int z) =>
      ((x + 128) << 16) | ((y + 128) << 8) | (z + 128);

  DungeonSite? at(int x, int y, int z) {
    final id = idOf(x, y, z);
    if (!_cache.containsKey(id)) {
      for (final _ in search(x, y, z)) {}
    }
    return _cache[id];
  }

  /// Las celdas a menos de [radius] de [p] que tocan la superficie.
  Iterable<(int, int, int)> cellsNear(Vector3 p, double radius) sync* {
    int lo(double v) => ((v - radius) / cell).floor();
    int hi(double v) => ((v + radius) / cell).floor();
    for (var x = lo(p.x); x <= hi(p.x); x++) {
      for (var y = lo(p.y); y <= hi(p.y); y++) {
        for (var z = lo(p.z); z <= hi(p.z); z++) {
          yield (x, y, z);
        }
      }
    }
  }

  /// Si la celda ya se calculó.
  bool known(int x, int y, int z) => _cache.containsKey(idOf(x, y, z));

  List<DungeonSite> near(Vector3 p, double radius) => [
    for (final (x, y, z) in cellsNear(p, radius))
      if (at(x, y, z) case final s?
          when (s.center * s.floor).distanceTo(p) <= radius)
        s,
  ];

  /// Lo mismo que [at], en pasos cortos (unas pocas alturas del suelo cada
  /// uno): buscar lugar de una vez costaba 20 a 39 ms en un cuadro
  /// (`rendimiento.md` §10.15). El resultado queda guardado al terminar.
  Iterable<void> search(int x, int y, int z) sync* {
    final id = idOf(x, y, z);
    final mid = Vector3(x + 0.5, y + 0.5, z + 0.5) * cell;
    if ((mid.length - seaRadius).abs() > cell) {
      _cache[id] = null;
      return;
    }
    final rng = math.Random((seed * 73856093) ^ (id * 19349663));
    for (var i = 0; i < tries; i++) {
      final d = (mid +
              Vector3(rng.nextDouble() - 0.5, rng.nextDouble() - 0.5,
                      rng.nextDouble() - 0.5) *
                  cell)
          .normalized();
      final p = d * seaRadius;
      if ((p.x / cell).floor() != x ||
          (p.y / cell).floor() != y ||
          (p.z / cell).floor() != z) {
        continue;
      }
      yield null;
      if (ground(d) < seaRadius + 2) continue;
      if (avoid?.call(d) ?? false) continue;
      final fit = _Fit();
      yield* _fit(id, d, rng.nextInt(4), fit);
      if (fit.best case final s?) {
        _cache[id] = s;
        return;
      }
    }
    _cache[id] = null;
  }

  /// El templo en [d], con el frente hacia el lado donde menos escalones
  /// hacen falta, en [fit]; nada si el suelo no da.
  Iterable<void> _fit(int id, Vector3 d, int turn, _Fit fit) sync* {
    final helper = d.y.abs() < 0.9 ? Vector3(0, 1, 0) : Vector3(1, 0, 0);
    final e1 = d.cross(helper)..normalize();
    final e2 = d.cross(e1)..normalize();
    double at(double u, double v) =>
        ground((d + (e1 * u + e2 * v) / seaRadius).normalized());
    DungeonSite? best;
    for (var k = 0; k < 4; k++) {
      final yaw = (turn + k) * math.pi / 2;
      final cs = math.cos(yaw), sn = math.sin(yaw);
      var lo = double.infinity, hi = -double.infinity;
      for (var a = -6; a <= 6; a++) {
        yield null;
        for (var b = -2; b <= 2; b++) {
          final f = a / 6 * (TemplePlan.halfDepth + 1);
          final s = b / 2 * (TemplePlan.halfWidth + 1);
          final g = at(f * cs - s * sn, f * sn + s * cs);
          lo = math.min(lo, g);
          hi = math.max(hi, g);
        }
      }
      if (hi - lo > maxRelief || lo < seaRadius + 1) continue;
      const l = TemplePlan.l;
      final floor = hi + 0.3 + TemplePlan.podium * l;
      final out = TemplePlan.halfDepth + 3;
      final front = at(out * cs, out * sn);
      final steps = ((floor - front) / l).ceil();
      if (steps < 1 || steps > 9) continue;
      if (best != null && best.steps <= steps) continue;
      fit.best = best = DungeonSite(
        id: id,
        center: d,
        yaw: yaw,
        floor: floor,
        steps: steps,
        skirt: ((floor - math.min(lo, front)) / l).ceil() -
            TemplePlan.podium +
            1,
      );
    }
  }
}

/// Lo que encontró una búsqueda en pasos.
class _Fit {
  DungeonSite? best;
}
