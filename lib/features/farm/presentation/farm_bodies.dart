import 'dart:math' as math;

import 'package:flutter_scene/scene.dart';
import 'package:vector_math/vector_math.dart' as vm;

import '../../wildlife/data/part_mesh.dart';
import '../../wildlife/domain/animal_rig.dart';
import '../../wildlife/domain/game_animals.dart';
import '../../wildlife/presentation/wild_view.dart';

/// Los cuerpos de los animales de granja (salvajes y del corral), el
/// dardo y los productos: todo en **una** tanda de piezas con sombra
/// (`granja.md` §11). Cada cuadro se rellena desde cero.
class FarmBodies {
  FarmBodies(Scene scene) {
    final m = PartMesh.ellipsoid();
    final geo = MeshGeometry.fromArrays(
      positions: m.positions,
      normals: m.normals,
      colors: m.colors,
      indices: m.indices,
      bounds: m.bounds,
      retainCpuData: false,
    );
    final mat = PhysicallyBasedMaterial()
      ..baseColorFactor = vm.Vector4(1, 1, 1, 1)
      ..vertexColorWeight = 1
      ..roughnessFactor = 0.9;
    batch = PartBatch(geo, mat, shadow: true);
    root.add(batch.node);
    scene.add(root);
  }

  final Node root = Node(name: 'granja-animales');
  late final PartBatch batch;

  // Marco de trabajo del animal: derecha, arriba y adelante.
  final vm.Vector3 _r = vm.Vector3.zero(),
      _u = vm.Vector3.zero(),
      _f = vm.Vector3.zero(),
      _tmp = vm.Vector3.zero();

  void begin() => batch.begin();
  void end() => batch.end();

  /// Arma el marco con «arriba» [up] y adelante [heading].
  void frame(vm.Vector3 up, vm.Vector3 heading) {
    _u
      ..setFrom(up)
      ..normalize();
    _f
      ..setFrom(heading)
      ..addScaled(_u, -heading.dot(_u));
    if (_f.length2 < 1e-12) {
      _f.setValues(1, 0, 0);
      _f.addScaled(_u, -_f.dot(_u));
    }
    _f.normalize();
    _f.crossInto(_u, _r); // derecha = adelante × arriba (mano derecha)
    _r.negate();
  }

  /// Inclina el cuerpo: [roll] en la curva y [pitch] al galopar.
  void tilt(double roll, double pitch) {
    if (roll != 0) {
      final c = math.cos(roll), s = math.sin(roll);
      _tmp
        ..setFrom(_u)
        ..scale(c)
        ..addScaled(_r, s);
      _r
        ..scale(c)
        ..addScaled(_u, -s);
      _u.setFrom(_tmp);
    }
    if (pitch != 0) {
      final c = math.cos(pitch), s = math.sin(pitch);
      _tmp
        ..setFrom(_u)
        ..scale(c)
        ..addScaled(_f, s);
      _f
        ..scale(c)
        ..addScaled(_u, -s);
      _u.setFrom(_tmp);
    }
  }

  /// Tumbado de lado (al morir o cargado): 0 de pie … 1 de lado.
  void lieDown(double k) {
    if (k <= 0) return;
    final ang = k.clamp(0.0, 1.0) * math.pi / 2;
    final c = math.cos(ang), s = math.sin(ang);
    _tmp
      ..setFrom(_u)
      ..scale(c)
      ..addScaled(_r, s);
    _r
      ..scale(c)
      ..addScaled(_u, -s);
    _u.setFrom(_tmp);
  }

  /// Dibuja las piezas [poses] de [def] en [at] con fundido [k] (0..1).
  /// [shorn]: la oveja sin lana (las dos piezas del vellón, más chicas y
  /// del color de la piel).
  void body(List<PartPose> poses, vm.Vector3 at, AnimalDef def, double k,
      double shade, {bool shorn = false}) {
    for (var i = 0; i < poses.length; i++) {
      final p = poses[i];
      if (shorn && i < 2) {
        final sx = p.sx, sy = p.sy, sz = p.sz;
        p
          ..sx = sx * 0.72
          ..sy = sy * 0.72
          ..sz = sz * 0.8;
        batch.part(p, at, _r, _u, _f, k, def.colors[2], shade);
        p
          ..sx = sx
          ..sy = sy
          ..sz = sz;
        continue;
      }
      batch.part(p, at, _r, _u, _f, k, def.colors[p.slot], shade);
    }
  }

  /// Una bolita (huevo, trufa, corazón) de radio [rad].
  void ball(vm.Vector3 at, double rad, int rgb) => batch.ball(at, rad, rgb);

  /// Un palito de [a] a [b] (el dardo).
  void stick(vm.Vector3 a, vm.Vector3 b, double rad, int rgb) =>
      batch.stretch(a, b, rad, rgb);

  void dispose() => root.parent?.remove(root);
}
