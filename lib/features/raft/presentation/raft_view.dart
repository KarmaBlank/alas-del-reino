import 'dart:math' as math;

import 'package:flutter_scene/scene.dart';
import 'package:vector_math/vector_math.dart' as vm;

import '../../wildlife/data/part_mesh.dart';
import '../../wildlife/presentation/wild_view.dart';
import '../domain/sail_shape.dart';

/// Lo que se mueve de las balsas: velas, verga y espadilla
/// (`balsa_y_viento.md` §4). Todas en una llamada de dibujo.
class RaftView {
  RaftView(this.scene) {
    final m = PartMesh.tube();
    _batch = PartBatch(
      MeshGeometry.fromArrays(
        positions: m.positions,
        normals: m.normals,
        colors: m.colors,
        indices: m.indices,
        bounds: m.bounds,
        retainCpuData: false,
      ),
      PhysicallyBasedMaterial()
        ..vertexColorWeight = 1
        ..metallicFactor = 0
        ..roughnessFactor = 0.9,
      shadow: true,
    );
    scene.add(_batch.node);
  }

  final Scene scene;
  late final PartBatch _batch;

  static const _wood = 0x8A6038, _rope = 0xC9B07A;
  static const _cloth = [0xEFE3C8, 0xE8D9BA];

  void begin() => _batch.begin();
  void end() => _batch.end();

  /// Una vela: [foot] el pie del mástil, [across] la verga, [up] arriba y
  /// [to] hacia donde se infla.
  void sail(vm.Vector3 foot, vm.Vector3 across, vm.Vector3 up, vm.Vector3 to,
      double open, double fill, double time) {
    vm.Vector3 at(double a, double b) {
      final p = SailShape.point(a, b, open, fill, time);
      return foot + across * p.x + up * p.y + to * p.z;
    }

    final yard = foot + up * SailShape.top;
    _batch.stretch(yard - across * 0.72, yard + across * 0.72, 0.028, _wood);
    const nx = SailShape.columns, ny = SailShape.rows;
    final grid = [
      for (var j = 0; j <= ny; j++)
        [for (var i = 0; i <= nx; i++) at(i / nx * 2 - 1, j / ny)],
    ];
    for (var j = 0; j < ny; j++) {
      for (var i = 0; i < nx; i++) {
        _batch.panel(grid[j][i], grid[j][i + 1], grid[j + 1][i],
            grid[j + 1][i + 1], 0.006, _cloth[i.isEven ? 0 : 1]);
      }
    }
    // Las escotas: de las puntas de abajo al pie.
    if (open > 0.3) {
      for (final i in const [0, nx]) {
        _batch.stretch(grid[ny][i], foot + up * 0.12, 0.007, _rope);
      }
    }
  }

  /// La espadilla: del puño a la pala, girando en su horquilla.
  /// El alto de la horquilla y cuánto baja el remo hacia la pala.
  static const oarPivot = 0.22, oarDip = 0.27, oarGrip = 0.62;

  void oar(vm.Vector3 pivot, vm.Vector3 aft, vm.Vector3 right, vm.Vector3 up,
      double swing) {
    final out = aft * math.cos(swing) + right * math.sin(swing);
    final dir = (out - up * oarDip)..normalize();
    final grip = pivot - dir * oarGrip, tip = pivot + dir * 1.45;
    _batch.stretch(grip, tip, 0.024, _wood);
    final flat = dir.cross(up)..normalize();
    final blade = tip + dir * 0.55;
    _batch.panel(tip - flat * 0.06, tip + flat * 0.06, blade - flat * 0.1,
        blade + flat * 0.1, 0.018, _wood);
  }

  static const windStreaks = 26, windReach = 14.0;

  /// El Soplo a los [k] (0–1) de su vida: vetas de aire que corren por el
  /// cono girando en espiral. Se afinan hasta nada en las puntas y al
  /// nacer y morir: aparecen y se van sin golpe.
  void wind(vm.Vector3 from, vm.Vector3 dir, vm.Vector3 up, double k) {
    final side = up.cross(dir)..normalize();
    final rise = dir.cross(side)..normalize();
    vm.Vector3 at(int i, double s) {
      final a = i * 2.39996 + s * 0.35;
      final r = (0.12 + 0.2 * s) * math.sqrt((i + 1) / windStreaks) + 0.06;
      return from +
          dir * s +
          side * (math.cos(a) * r) +
          rise * (math.sin(a) * r - 0.05);
    }

    for (var i = 0; i < windStreaks; i++) {
      // Cada veta sale un poco después que la anterior.
      final late = 0.6 * ((i * 7) % windStreaks) / windStreaks;
      final t = (k - late) / 0.4;
      if (t <= 0 || t >= 1) continue;
      final head = 0.9 + t * (windReach - 0.9), len = 1 + 2.5 * t;
      final w = 0.02 * math.sin(math.pi * t);
      const parts = 6;
      var a = at(i, head);
      for (var p = 1; p <= parts; p++) {
        final b = at(i, math.max(0.6, head - len * p / parts));
        _batch.stretch(
            a, b, w * math.sin(math.pi * (p - 0.5) / parts), 0xeef6fb);
        a = b;
      }
    }
  }

  void dispose() => scene.remove(_batch.node);
}
