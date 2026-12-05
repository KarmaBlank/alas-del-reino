import 'dart:math' as math;

import 'voxel_material.dart';
import 'voxel_world.dart';

/// Física de los voxels (`micro_voxels.md` §4 y §5), por celdas:
///
/// - **Arena y grava**: caen; si no pueden, resbalan en diagonal (se
///   apilan en talud).
/// - **Tierra y pasto**: caen derecho si les quitas el piso.
/// - **Briznas y flores**: se quitan si su piso desaparece.
/// - **Agua**: cada celda guarda cuánta tiene (0–255). Baja todo lo que
///   cabe abajo y luego se reparte con las vecinas más bajas de los lados:
///   así llena pozos, corre por zanjas y se nivela sola.
///
/// Solo se revisan las celdas "despiertas" (donde algo cambió), nunca la
/// parcela entera. Fuera de la caja cuenta como pared.
class VoxelSim {
  VoxelSim(this.world, {int seed = 1}) : _rng = math.Random(seed);

  final VoxelWorld world;
  final math.Random _rng;
  Set<int> _active = {};

  /// Celdas por revisar en el próximo paso.
  int get pending => _active.length;

  /// Lo que hizo el último paso (para el HUD).
  int lastProcessed = 0;

  int _key(int x, int y, int z) => (x * world.sizeY + y) * world.sizeZ + z;

  void wake(int x, int y, int z) {
    for (var dx = -1; dx <= 1; dx++) {
      for (var dy = -1; dy <= 1; dy++) {
        for (var dz = -1; dz <= 1; dz++) {
          final nx = x + dx, ny = y + dy, nz = z + dz;
          if (world.inside(nx, ny, nz)) _active.add(_key(nx, ny, nz));
        }
      }
    }
  }

  bool _empty(int m) => m == VoxelMaterial.air ||
      m == VoxelMaterial.tallGrass ||
      m == VoxelMaterial.flower;

  bool _blocks(int m) => m < 0 || VoxelMaterial.solid(m);

  /// Un paso de física. Revisa como mucho [budget] celdas y deja de
  /// revisar al pasar [maxMs] milisegundos: lo que sobra queda para el
  /// siguiente paso. Así una inundación grande se ve más lenta, pero el
  /// juego no se traba.
  void step({int budget = 30000, double maxMs = double.infinity}) {
    if (_active.isEmpty) {
      lastProcessed = 0;
      return;
    }
    final sy = world.sizeY, sz = world.sizeZ;
    final cells = _active.toList();
    _active = {};
    // Lo de abajo primero (el agua y la arena caen).
    cells.sort((a, b) => ((a ~/ sz) % sy).compareTo((b ~/ sz) % sy));
    final watch = Stopwatch()..start();
    final limitUs = maxMs * 1000;
    var done = 0;
    for (; done < cells.length && done < budget; done++) {
      if ((done & 255) == 0 && watch.elapsedMicroseconds > limitUs) break;
      final k = cells[done];
      final z = k % sz;
      final y = (k ~/ sz) % sy;
      final x = k ~/ (sz * sy);
      _update(x, y, z);
    }
    for (var i = done; i < cells.length; i++) {
      _active.add(cells[i]);
    }
    lastProcessed = done;
  }

  void _update(int x, int y, int z) {
    final m = world.material(x, y, z);
    if (VoxelMaterial.loose(m) || VoxelMaterial.falls(m)) {
      if (_fall(x, y, z, m)) return;
    } else if (m == VoxelMaterial.tallGrass || m == VoxelMaterial.flower) {
      final below = world.material(x, y - 1, z);
      if (!_blocks(below) && below != VoxelMaterial.tallGrass) {
        world.setMaterial(x, y, z, VoxelMaterial.air);
        wake(x, y, z);
        return;
      }
    }
    if (world.water(x, y, z) > 0) _flow(x, y, z, m);
  }

  /// Mueve el grano [m] de (x, y, z) hacia abajo (o en diagonal si es
  /// suelto). El agua que estaba ahí sube a su lugar.
  bool _fall(int x, int y, int z, int m) {
    int? tx, ty, tz;
    if (_empty(world.material(x, y - 1, z))) {
      tx = x;
      ty = y - 1;
      tz = z;
    } else if (VoxelMaterial.loose(m)) {
      final dirs = [(1, 0), (-1, 0), (0, 1), (0, -1)]..shuffle(_rng);
      for (final (dx, dz) in dirs) {
        if (_empty(world.material(x + dx, y, z + dz)) &&
            _empty(world.material(x + dx, y - 1, z + dz))) {
          tx = x + dx;
          ty = y - 1;
          tz = z + dz;
          break;
        }
      }
    }
    if (tx == null) return false;
    final displaced = world.water(tx, ty!, tz!);
    world.setMaterial(tx, ty, tz, m);
    world.setWater(tx, ty, tz, 0);
    world.setMaterial(x, y, z, VoxelMaterial.air);
    final here = world.water(x, y, z);
    world.setWater(x, y, z, math.min(255, here + displaced));
    wake(x, y, z);
    wake(tx, ty, tz);
    return true;
  }

  void _flow(int x, int y, int z, int m) {
    var a = world.water(x, y, z);
    if (_blocks(m)) {
      // Agua dentro de algo sólido (le cayó arena encima): sube.
      world.setWater(x, y, z, 0);
      if (!_blocks(world.material(x, y + 1, z))) {
        final up = world.water(x, y + 1, z);
        world.setWater(x, y + 1, z, math.min(255, up + a));
      }
      wake(x, y, z);
      return;
    }
    final start = a;
    // Abajo, todo lo que quepa.
    if (!_blocks(world.material(x, y - 1, z))) {
      final wb = world.water(x, y - 1, z);
      final f = math.min(a, 255 - wb);
      if (f > 0) {
        world.setWater(x, y - 1, z, wb + f);
        a -= f;
        wake(x, y - 1, z);
      }
    }
    // A los lados: se reparte con las vecinas más bajas (en partes
    // iguales). Un charco de menos de 6 ya no se estira más.
    if (a >= 6) {
      final open = <(int, int, int)>[];
      var total = a;
      for (final (dx, dz) in const [(1, 0), (-1, 0), (0, 1), (0, -1)]) {
        final nx = x + dx, nz = z + dz;
        if (_blocks(world.material(nx, y, nz))) continue;
        final wn = world.water(nx, y, nz);
        if (wn < a - 1) {
          open.add((nx, nz, wn));
          total += wn;
        }
      }
      if (open.isNotEmpty) {
        final share = total ~/ (open.length + 1);
        var given = 0;
        for (final (nx, nz, wn) in open) {
          if (share > wn) {
            world.setWater(nx, y, nz, share);
            given += share - wn;
            wake(nx, y, nz);
          }
        }
        a -= given;
      }
    } else if (a <= 3 && _blocks(world.material(x, y - 1, z))) {
      // Película finísima sobre el suelo: se seca (si no, se estira sin
      // fin en capas de nada).
      a = 0;
    }
    if (a != start) {
      world.setWater(x, y, z, a);
      wake(x, y, z);
    }
  }

  // --- Herramientas (lo que hace el jugador) -------------------------

  /// Quita todo lo sólido en una esfera de radio [r] voxels.
  void dig(int cx, int cy, int cz, int r) =>
      _sphere(cx, cy, cz, r, (x, y, z) {
        if (world.material(x, y, z) > VoxelMaterial.air) {
          world.setMaterial(x, y, z, VoxelMaterial.air);
        }
      });

  /// Pone [material] donde hay aire (el agua que hubiera se va).
  void place(int cx, int cy, int cz, int r, int material) =>
      _sphere(cx, cy, cz, r, (x, y, z) {
        if (_empty(world.material(x, y, z))) {
          world.setMaterial(x, y, z, material);
          world.setWater(x, y, z, 0);
        }
      });

  /// Echa agua (celdas llenas) donde hay aire.
  void pour(int cx, int cy, int cz, int r) =>
      _sphere(cx, cy, cz, r, (x, y, z) {
        if (!_blocks(world.material(x, y, z))) world.setWater(x, y, z, 255);
      });

  void _sphere(int cx, int cy, int cz, int r,
      void Function(int x, int y, int z) f) {
    for (var x = cx - r; x <= cx + r; x++) {
      for (var y = cy - r; y <= cy + r; y++) {
        for (var z = cz - r; z <= cz + r; z++) {
          final d = (x - cx) * (x - cx) + (y - cy) * (y - cy) + (z - cz) * (z - cz);
          if (d > r * r || !world.inside(x, y, z)) continue;
          f(x, y, z);
        }
      }
    }
    for (var x = cx - r - 1; x <= cx + r + 1; x++) {
      for (var y = cy - r - 1; y <= cy + r + 1; y++) {
        for (var z = cz - r - 1; z <= cz + r + 1; z++) {
          if (world.inside(x, y, z)) _active.add(_key(x, y, z));
        }
      }
    }
  }
}
