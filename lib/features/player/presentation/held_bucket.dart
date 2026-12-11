import 'package:flutter_scene/scene.dart';
import 'package:vector_math/vector_math.dart' as vm;

import '../../resources/data/resource_meshes.dart';
import '../domain/hang_pose.dart';
import '../../flight/presentation/traveler_model.dart';

/// El balde colgado del asa (`combate.md` §18.28): lleva el reloj de la
/// inclinación al echar el agua (la vista la lee en [tilt]) y, en 3.ª
/// persona, cuelga el balde de la mano derecha del cuerpo con la boca
/// arriba en el mundo, como la antorcha que va siempre derecha.
class HeldBucket {
  HeldBucket(this.itemFor);

  /// El modelo de lo que se empuña en el cuerpo (`CampView.bodyItem`).
  final Node? Function(String id) itemFor;

  double _t = -1;
  Node? _node;
  Node? _parent;

  /// Empieza a echar el agua: se inclina [HangPose.pourTime] s.
  void pour() => _t = 0;

  void step(double dt) {
    if (_t < 0) return;
    _t += dt;
    if (_t >= HangPose.pourTime) _t = -1;
  }

  /// La inclinación de ahora (rad).
  double get tilt => HangPose.tilt(_t);

  /// La mano está a esto bajo el codo (`TravelerModel`).
  static final vm.Vector3 _handAt = vm.Vector3(0, -0.044, 0);

  /// En 3.ª persona: con [id] colgado (y [show]), el balde en la mano
  /// derecha de [t], nivelado con [up] e inclinado hacia [fwd] al echar
  /// (el brazo sube un poco al frente; [tilt] manda sobre el reloj). Si
  /// no, lo quita.
  void body(TravelerModel t, String? id, {
    double? tilt,
    required bool show,
    required vm.Vector3 up,
    required vm.Vector3 fwd,
  }) {
    final want = show && HangPose.hangs(id) ? itemFor(id!) : null;
    if (!identical(want, _node) || !identical(_parent, t.elbows[0])) {
      if (_node != null) _parent?.remove(_node!);
      _node = want;
      _parent = null;
      if (want != null) {
        t.elbows[0].add(want);
        _parent = t.elbows[0];
      }
    }
    final n = _node;
    if (n == null) return;
    n.visible = true;
    final a = tilt ?? this.tilt;
    final p = (a / HangPose.pourAngle).clamp(0.0, 1.0);
    if (p > 0) {
      // El brazo al frente para echar (en el modelo, −X sube al frente).
      t.shoulders[0].rotation =
          vm.Quaternion.axisAngle(vm.Vector3(1, 0, 0), -0.9 * p) *
              t.shoulders[0].rotation;
    }
    final g = t.elbows[0].globalTransform;
    final cx = vm.Vector3(g[0], g[1], g[2]),
        cy = vm.Vector3(g[4], g[5], g[6]),
        cz = vm.Vector3(g[8], g[9], g[10]);
    if (cx.length2 < 1e-12 || cy.length2 < 1e-12 || cz.length2 < 1e-12) return;
    final elbow = vm.Quaternion.fromRotation(vm.Matrix3.columns(
        cx..normalize(), cy..normalize(), cz..normalize()));
    // El asa de adelante atrás (los dedos del brazo que cuelga al costado).
    final world = HangPose.level(up, fwd, fwd, tiltAngle: a);
    n
      ..rotation = elbow.conjugated() * world
      ..position = _handAt.clone();
  }

  /// La boca del balde del cuerpo (mundo) y su radio (u), para el chorro
  /// (`water.md` §12.12); null si no cuelga del cuerpo.
  ({vm.Vector3 at, double r})? mouthWorld() {
    final n = _node;
    if (n == null || _parent == null) return null;
    final g = n.globalTransform;
    final at = g.transformed3(vm.Vector3(0, -ResourceMeshes.bucketRim, 0));
    final rim = g.transformed3(vm.Vector3(0.02, -ResourceMeshes.bucketRim, 0));
    return (at: at, r: rim.distanceTo(at));
  }

  /// Lo quita del cuerpo (montado, 1.ª persona, otra cosa en la mano).
  void hide() {
    if (_node != null) _parent?.remove(_node!);
    _node = null;
    _parent = null;
  }
}
