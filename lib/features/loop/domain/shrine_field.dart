import 'dart:math' as math;

import 'package:vector_math/vector_math.dart';

/// Un santuario dormido (`coop_loop.md` §4): uno por región, en lo más
/// alto que encuentra, con sus faroles alrededor.
typedef Shrine = ({int id, Vector3 position, List<Vector3> lanterns});

/// Los santuarios del planeta, por semilla. El mundo se parte en cubos de
/// [cell] u (≈1,5 km); en cada cubo que corta la superficie se prueban
/// [samples] lugares y gana el más alto que no esté bajo el agua.
class ShrineField {
  ShrineField({
    required this.seed,
    required this.seaRadius,
    required this.surfaceRadius,
    this.cell = 1500,
    this.samples = 14,
    this.lanternCount = 3,
    this.lanternRing = 24,
  });

  final int seed;
  final double seaRadius;
  final double Function(Vector3 unitDirection) surfaceRadius;
  final double cell;
  final int samples, lanternCount;

  /// A qué distancia del santuario van los faroles.
  final double lanternRing;

  final Map<int, Shrine?> _cache = {};

  static int idOf(int x, int y, int z) =>
      ((x + 128) << 16) | ((y + 128) << 8) | (z + 128);

  /// Los santuarios a menos de [radius] de [p].
  List<Shrine> near(Vector3 p, double radius) {
    final out = <Shrine>[];
    final r2 = radius * radius;
    final lx = ((p.x - radius) / cell).floor(), hx = ((p.x + radius) / cell).floor();
    final ly = ((p.y - radius) / cell).floor(), hy = ((p.y + radius) / cell).floor();
    final lz = ((p.z - radius) / cell).floor(), hz = ((p.z + radius) / cell).floor();
    for (var x = lx; x <= hx; x++) {
      for (var y = ly; y <= hy; y++) {
        for (var z = lz; z <= hz; z++) {
          final s = at(x, y, z);
          if (s != null && s.position.distanceToSquared(p) <= r2) out.add(s);
        }
      }
    }
    return out;
  }

  Shrine? at(int x, int y, int z) {
    final id = idOf(x, y, z);
    return _cache.putIfAbsent(id, () => _build(x, y, z, id));
  }

  Shrine? _build(int x, int y, int z, int id) {
    final c = Vector3((x + 0.5) * cell, (y + 0.5) * cell, (z + 0.5) * cell);
    final r = c.length;
    if (r < seaRadius - cell || r > seaRadius + cell) return null;
    Vector3? best;
    var bestH = seaRadius + 6; // nunca en el agua ni en la playa
    var h = _hash(x, y, z);
    for (var i = 0; i < samples; i++) {
      h = _next(h);
      final ox = _unit(h) - 0.5;
      h = _next(h);
      final oy = _unit(h) - 0.5;
      h = _next(h);
      final oz = _unit(h) - 0.5;
      final dir = (c + Vector3(ox, oy, oz) * cell).normalized();
      final ground = surfaceRadius(dir);
      final pos = dir * ground;
      final inCell = (pos.x / cell).floor() == x &&
          (pos.y / cell).floor() == y &&
          (pos.z / cell).floor() == z;
      if (inCell && ground > bestH) {
        bestH = ground;
        best = pos;
      }
    }
    if (best == null) return null;
    final up = best.normalized();
    final side = up.cross(Vector3(0.3, 1, 0.2)).normalized();
    final other = up.cross(side);
    final lanterns = <Vector3>[];
    for (var k = 0; k < lanternCount; k++) {
      final a = k / lanternCount * 2 * math.pi + 0.4;
      final flat = side * (lanternRing * math.cos(a)) + other * (lanternRing * math.sin(a));
      final dir = (best + flat).normalized();
      lanterns.add(dir * (surfaceRadius(dir).clamp(seaRadius, double.infinity) + 1.5));
    }
    return (id: id, position: best, lanterns: lanterns);
  }

  int _hash(int x, int y, int z) {
    var h = seed * 2654435761 + x * 40503 + y * 2246822519 + z * 3266489917;
    h = (h ^ (h >> 15)) & 0x7fffffff;
    return h == 0 ? 1 : h;
  }

  static int _next(int h) => (h * 1103515245 + 12345) & 0x7fffffff;
  static double _unit(int h) => (h % 1000003) / 1000003;
}

/// Las reglas de despertar (`coop_loop.md` §4, faroles): hay que encender
/// todos casi al mismo tiempo. Cada farol queda prendido [window] s y se
/// apaga si no se completan.
class LanternRules {
  LanternRules(this.count, {this.window = 5});

  final int count;
  final double window;
  final Map<int, double> _litAt = {};

  /// Enciende el farol [index] en [time]. Devuelve true si con este se
  /// despierta el santuario.
  bool light(int index, double time) {
    _litAt[index] = time;
    return awake(time);
  }

  bool isLit(int index, double time) {
    final t = _litAt[index];
    return t != null && time - t <= window;
  }

  bool awake(double time) {
    for (var i = 0; i < count; i++) {
      if (!isLit(i, time)) return false;
    }
    return true;
  }

  /// Cuánto le queda prendido a un farol (0..1).
  double remaining(int index, double time) {
    final t = _litAt[index];
    if (t == null) return 0;
    return (1 - (time - t) / window).clamp(0.0, 1.0);
  }
}
