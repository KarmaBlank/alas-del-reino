import 'dart:math' as math;

import 'package:vector_math/vector_math.dart';

/// De qué es una veta viva y qué da (`energia_y_maquinas.md` §6).
enum VeinKind {
  cobre('cobre', 'mena_cobre', 0.30),
  hierro('hierro', 'mena_hierro', 0.30),
  carbon('carbón', 'carbon_mineral', 0.25),
  piedra('piedra', 'piedra', 0.15);

  const VeinKind(this.label, this.item, this.share);
  final String label, item;
  final double share;

  /// La de la tirada [roll] (0–1).
  static VeinKind of(double roll) {
    var r = roll;
    for (final k in values) {
      r -= k.share;
      if (r < 0) return k;
    }
    return piedra;
  }
}

/// Un peñasco con la mena a la vista. No se agota.
class LivingVein {
  const LivingVein({
    required this.id,
    required this.kind,
    required this.position,
    required this.size,
    required this.yaw,
    required this.shape,
  });

  final int id;
  final VeinKind kind;

  /// El pie, en el suelo.
  final Vector3 position;

  /// Alto (u) y giro; [shape] elige la forma.
  final double size, yaw;
  final int shape;

  /// Lo que ocupa a lo ancho (u).
  double get radius => size * 0.62;
}

/// Las vetas vivas del planeta (`energia_y_maquinas.md` §6): a lo sumo una
/// por celda. Salen de la semilla y del terreno original.
class VeinField {
  VeinField({
    required this.seed,
    required this.seaRadius,
    required this.ground,
    this.avoid,
    this.start,
  });

  final int seed;
  final double seaRadius;

  /// El radio del suelo seco; 0 donde hay lago.
  final double Function(Vector3 unitDirection) ground;
  final bool Function(Vector3 unitDirection)? avoid;

  /// Donde se aparece: cerca, solo cobre o piedra.
  final Vector3? start;

  static const cell = 800.0, tries = 14, nearStart = 1000.0;

  /// Cuánto puede cambiar el suelo a 4 u (u).
  static const maxRelief = 2.2;

  final Map<int, LivingVein?> _cache = {};

  static int idOf(int x, int y, int z) =>
      ((x + 512) << 20) | ((y + 512) << 10) | (z + 512);

  bool known(int x, int y, int z) => _cache.containsKey(idOf(x, y, z));

  LivingVein? at(int x, int y, int z) =>
      _cache.putIfAbsent(idOf(x, y, z), () => _build(x, y, z));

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

  /// La veta con el borde a menos de [reach] u de [p], o null.
  LivingVein? touching(Vector3 p, double reach) {
    for (final (x, y, z) in cellsNear(p, reach + 4)) {
      final v = at(x, y, z);
      if (v != null && v.position.distanceTo(p) <= v.radius + reach) return v;
    }
    return null;
  }

  LivingVein? _build(int x, int y, int z) {
    final id = idOf(x, y, z);
    final mid = Vector3(x + 0.5, y + 0.5, z + 0.5) * cell;
    if ((mid.length - seaRadius).abs() > cell) return null;
    final rng = math.Random((seed * 83492791) ^ (id * 19349663));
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
      final g = ground(d);
      if (g < seaRadius + 2 || (avoid?.call(d) ?? false)) continue;
      final low = _lowest(d, g);
      if (low == null) continue;
      final s = start;
      final near = s != null && s.distanceTo(d * g) < nearStart;
      final roll = rng.nextDouble();
      return LivingVein(
        id: id,
        kind: near
            ? (roll < 0.7 ? VeinKind.cobre : VeinKind.piedra)
            : VeinKind.of(roll),
        position: d * low,
        size: 6 + 3 * rng.nextDouble(),
        yaw: rng.nextDouble() * 2 * math.pi,
        shape: rng.nextInt(3),
      );
    }
    return null;
  }

  /// El suelo más bajo alrededor (para que no quede en el aire), o null si
  /// la pendiente es mucha.
  double? _lowest(Vector3 d, double g) {
    final helper = d.y.abs() < 0.9 ? Vector3(0, 1, 0) : Vector3(1, 0, 0);
    final e1 = d.cross(helper)..normalize();
    final e2 = d.cross(e1)..normalize();
    var lo = g, hi = g;
    for (var k = 0; k < 8; k++) {
      final a = k * math.pi / 4;
      final q = (d +
              (e1 * math.cos(a) + e2 * math.sin(a)) * (5.5 / seaRadius))
          .normalized();
      final h = ground(q);
      if (h <= seaRadius + 1) return null;
      lo = math.min(lo, h);
      hi = math.max(hi, h);
    }
    return hi - lo > maxRelief ? null : lo;
  }
}
