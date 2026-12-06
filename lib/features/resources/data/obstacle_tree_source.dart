import 'dart:typed_data';

import 'package:vector_math/vector_math.dart';

import '../../planet/domain/terrain_lod.dart';
import '../../scenery/domain/scenery_obstacles.dart';
import '../domain/resource_nodes.dart';

/// Respaldo mientras la escenografía v2 no da sus árboles por
/// `SceneryLink.trees` (`recursos.md` §3): reconoce los troncos entre las
/// formas de choque ya cargadas. Un tronco es una cápsula delgada seguida
/// de la copa (otra forma con el mismo "arriba"). El id sale del parche y
/// del orden de la forma: estable mientras no cambie el reparto.
class ObstacleTreeSource implements ResourceNodeSource {
  ObstacleTreeSource(this.obstacles, this.surfaceRadius);

  final SceneryObstacles obstacles;
  final double Function(Vector3 unitDirection) surfaceRadius;

  /// Árboles reconocidos por parche (se rehacen si cambia el parche).
  final Map<Object, (Float32List, List<ResourceNode>)> _cache = {};

  @override
  Iterable<ResourceNode> near(Vector3 p, double radius) sync* {
    final r2 = radius * radius;
    final seen = <Object>{};
    for (final (key, data) in obstacles.entries) {
      seen.add(key);
      var cached = _cache[key];
      if (cached == null || !identical(cached.$1, data)) {
        cached = (data, _trees(key, data));
        _cache[key] = cached;
      }
      for (final n in cached.$2) {
        if (n.base.distanceToSquared(p) <= r2) yield n;
      }
    }
    _cache.removeWhere((k, _) => !seen.contains(k));
  }

  List<ResourceNode> _trees(Object key, Float32List f) {
    const st = Obstacle.stride;
    final out = <ResourceNode>[];
    final n = f.length ~/ st;
    final base0 = key is PatchKey
        ? (((key.face * 1024 + key.x) * 1024 + key.y) * 8 + 7) << 14
        : key.hashCode << 14;
    for (var i = 0; i + 1 < n; i++) {
      final o = i * st, q = (i + 1) * st;
      final radius = f[o + 6], half = f[o + 7], squash = f[o + 8];
      if (squash != 1 || half <= 0 || radius > 0.4) continue;
      final up = Vector3(f[o + 3], f[o + 4], f[o + 5]);
      final up2 = Vector3(f[q + 3], f[q + 4], f[q + 5]);
      if (up.dot(up2) < 0.9999) continue;
      final center = Vector3(f[o], f[o + 1], f[o + 2]);
      final crown = Vector3(f[q], f[q + 1], f[q + 2]);
      if ((crown - center).dot(up) <= 0) continue;
      final dir = center.normalized();
      final base = dir * surfaceRadius(dir);
      // Lo alto de la copa: cápsula (pino) o elipsoide (frondoso).
      final cr = f[q + 6], ch = f[q + 7], cs = f[q + 8];
      final pine = cs == 1;
      final top = crown + up * (pine ? ch + cr : cr * cs);
      out.add(ResourceNode(
        id: base0 + i,
        kind: NodeKind.tree,
        species: pine ? 0 : 1,
        base: base,
        up: up,
        height: (top - base).dot(up),
        trunkRadius: radius,
      ));
      i++; // la copa ya se usó
    }
    return out;
  }
}
