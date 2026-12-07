import 'dart:math' as math;

import 'package:vector_math/vector_math.dart';

/// Dónde sale una pluma de luz (`coop_loop.md` §2).
enum FeatherKind {
  /// Flotando sobre el suelo o el agua.
  ground,

  /// Sobre una loma o cima alta.
  peak,

  /// Dentro de la capa de nubes.
  cloud,
}

/// Una pluma: su número fijo (para guardarla) y dónde está.
typedef FeatherSpot = ({int id, Vector3 position, FeatherKind kind});

/// Las plumas de luz del planeta: salen de la semilla, así todos los
/// jugadores ven las mismas. El mundo se parte en cubos de [cell] u; en
/// cada cubo que corta la superficie hay una pluma con probabilidad
/// [chance]. Cada pluma pertenece a un solo cubo (su número), así no se
/// repiten.
class FeatherField {
  FeatherField({
    required this.seed,
    required this.seaRadius,
    required this.surfaceRadius,
    this.cloudBottom,
    this.cloudTop,
    this.cell = 170,
    this.chance = 0.45,
  });

  final int seed;
  final double seaRadius;

  /// Radio del suelo o del agua en una dirección (de `FlightWorld`).
  final double Function(Vector3 unitDirection) surfaceRadius;

  /// Radios de la capa de nubes (null: sin plumas en las nubes).
  final double? cloudBottom, cloudTop;

  final double cell, chance;

  /// Número de la pluma de un cubo (cada eje de −127 a 127).
  static int idOf(int x, int y, int z) =>
      ((x + 128) << 16) | ((y + 128) << 8) | (z + 128);

  /// Las plumas a menos de [radius] de [p].
  List<FeatherSpot> near(Vector3 p, double radius) {
    final out = <FeatherSpot>[];
    final lo = ((p.x - radius) / cell).floor(),
        hi = ((p.x + radius) / cell).floor();
    final loY = ((p.y - radius) / cell).floor(),
        hiY = ((p.y + radius) / cell).floor();
    final loZ = ((p.z - radius) / cell).floor(),
        hiZ = ((p.z + radius) / cell).floor();
    final r2 = radius * radius;
    for (var x = lo; x <= hi; x++) {
      for (var y = loY; y <= hiY; y++) {
        for (var z = loZ; z <= hiZ; z++) {
          final f = at(x, y, z);
          if (f != null && f.position.distanceToSquared(p) <= r2) out.add(f);
        }
      }
    }
    return out;
  }

  /// La pluma del cubo (x, y, z), si tiene.
  FeatherSpot? at(int x, int y, int z) {
    final c = Vector3((x + 0.5) * cell, (y + 0.5) * cell, (z + 0.5) * cell);
    final r = c.length;
    // Lejos de la superficie no hay nada (barato: sin consultar el suelo).
    if (r < seaRadius - 400 || r > seaRadius + 600) return null;
    final h = _hash(x, y, z);
    if (_unit(h) > chance) return null;
    final jitter =
        Vector3(
          _unit(h * 7 + 1) - 0.5,
          _unit(h * 7 + 2) - 0.5,
          _unit(h * 7 + 3) - 0.5,
        ) *
        (cell * 0.8);
    final dir = (c + jitter).normalized();
    final ground = surfaceRadius(dir);
    final roll = _unit(h * 7 + 4);
    final FeatherKind kind;
    final double radius;
    final bottom = cloudBottom, top = cloudTop;
    if (bottom != null && top != null && roll < 0.22 && ground < bottom - 8) {
      kind = FeatherKind.cloud;
      radius = bottom + (top - bottom) * (0.15 + 0.35 * _unit(h * 7 + 5));
    } else if (ground > seaRadius + 25) {
      kind = FeatherKind.peak;
      radius = ground + 3.5;
    } else {
      kind = FeatherKind.ground;
      radius = math.max(ground, seaRadius) + 2.5;
    }
    final pos = dir * radius;
    // Cada pluma es de un solo cubo: el que contiene su posición.
    if ((pos.x / cell).floor() != x ||
        (pos.y / cell).floor() != y ||
        (pos.z / cell).floor() != z) {
      return null;
    }
    return (id: idOf(x, y, z), position: pos, kind: kind);
  }

  int _hash(int x, int y, int z) {
    var h = seed * 374761393 + x * 668265263 + y * 2147483647 + z * 1274126177;
    h = (h ^ (h >> 13)) * 1274126177;
    return (h ^ (h >> 16)) & 0x7fffffff;
  }

  static double _unit(int h) {
    var v = (h * 1103515245 + 12345) & 0x7fffffff;
    v = (v ^ (v >> 15)) * 2246822519 & 0x7fffffff;
    return (v % 100000) / 100000;
  }
}
