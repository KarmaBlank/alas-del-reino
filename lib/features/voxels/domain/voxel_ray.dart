import 'package:vector_math/vector_math.dart';

import 'voxel_material.dart';
import 'voxel_world.dart';

/// Dónde pega un rayo: el voxel sólido y la celda vacía justo antes.
typedef VoxelHit = ({int x, int y, int z, int px, int py, int pz});

/// Recorre la rejilla celda por celda (DDA de Amanatides y Woo) desde
/// [origin] en dirección [dir] (unidades del mundo), hasta [maxDistance].
/// Se detiene en lo visible (las briznas también) o en el agua si
/// [stopAtWater].
VoxelHit? castVoxelRay(
  VoxelWorld world,
  Vector3 origin,
  Vector3 dir, {
  double maxDistance = 30,
  bool stopAtWater = false,
}) {
  final o = origin / voxelSize;
  final d = dir.normalized();
  var x = o.x.floor(), y = o.y.floor(), z = o.z.floor();
  final stepX = d.x > 0 ? 1 : -1, stepY = d.y > 0 ? 1 : -1, stepZ = d.z > 0 ? 1 : -1;
  double next(double p, double v, int step) {
    if (v.abs() < 1e-9) return double.infinity;
    final edge = step > 0 ? p.floorToDouble() + 1 : p.floorToDouble();
    return (edge - p) / v;
  }

  var tMaxX = next(o.x, d.x, stepX), tMaxY = next(o.y, d.y, stepY), tMaxZ = next(o.z, d.z, stepZ);
  final tDeltaX = d.x.abs() < 1e-9 ? double.infinity : 1 / d.x.abs();
  final tDeltaY = d.y.abs() < 1e-9 ? double.infinity : 1 / d.y.abs();
  final tDeltaZ = d.z.abs() < 1e-9 ? double.infinity : 1 / d.z.abs();
  final limit = maxDistance / voxelSize;
  var px = x, py = y, pz = z;
  var t = 0.0;
  while (t < limit) {
    final m = world.material(x, y, z);
    if (m > 0 && VoxelMaterial.visible(m)) {
      return (x: x, y: y, z: z, px: px, py: py, pz: pz);
    }
    if (stopAtWater && world.water(x, y, z) > 0) {
      return (x: x, y: y, z: z, px: px, py: py, pz: pz);
    }
    px = x;
    py = y;
    pz = z;
    if (tMaxX < tMaxY && tMaxX < tMaxZ) {
      x += stepX;
      t = tMaxX;
      tMaxX += tDeltaX;
    } else if (tMaxY < tMaxZ) {
      y += stepY;
      t = tMaxY;
      tMaxY += tDeltaY;
    } else {
      z += stepZ;
      t = tMaxZ;
      tMaxZ += tDeltaZ;
    }
  }
  return null;
}
