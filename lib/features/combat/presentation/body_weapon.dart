import 'package:flutter_scene/scene.dart';
import 'package:vector_math/vector_math.dart' as vm;

import '../../flight/presentation/traveler_model.dart';
import '../../player/domain/arm_ik.dart';
import '../../player/presentation/hand_view.dart';
import '../domain/body_arms.dart';
import '../domain/combat_items.dart';
import '../domain/weapon_pose.dart';
import '../domain/weapons.dart';

/// El arma en el cuerpo del viajero en 3.ª persona (`combate.md` §17.9):
/// los brazos con IK hacia las metas de [BodyArms] y lo que lleva en
/// cada mano. Se aplica después de la animación del paso.
class BodyWeapon {
  BodyWeapon({
    required this.itemFor,
    required this.shield,
    required this.orb,
  });

  /// La malla de [id] a la escala del modelo (null si no se empuña).
  final Node? Function(String id) itemFor;
  final Node shield, orb;

  Node? _right, _left;
  TravelerModel? _on;

  /// Las armas que se ven en el cuerpo (lo demás lo anima su sistema).
  static const shown = {
    CombatItems.espada,
    CombatItems.espadaEscudo,
    CombatItems.mandoble,
    CombatItems.lanza,
    CombatItems.maza,
    CombatItems.arco,
    CombatItems.baston,
    CombatItems.varita,
  };

  /// La mano está a esto bajo el codo (`TravelerModel`).
  static final vm.Vector3 _handAt = vm.Vector3(0, -0.044, 0);

  /// Pone los brazos de [t] con el arma [id] de clase [kind] en la pose
  /// [pose]; [pitch]: cuánto mira abajo la cámara (para el arco).
  void apply(
    TravelerModel t,
    WeaponKind kind,
    String id,
    WeaponPose pose, {
    double pitch = 0,
  }) {
    final off = pose.off;
    final twist = BodyArms.twist(kind, yaw: pose.yaw, off: off);
    t.torso.rotation =
        vm.Quaternion.axisAngle(vm.Vector3(0, 1, 0), twist) * t.torso.rotation;
    ArmGoal right;
    ArmGoal? left;
    if (kind == WeaponKind.bow) {
      final (r, l) = BodyArms.bow(BodyArms.aim(pitch, twist), off);
      right = r;
      left = l;
    } else {
      final (hand, blade) = HandView.bladeForBody(pose);
      right = BodyArms.right(hand, blade);
      left = BodyArms.left(kind, right, off);
    }
    // El arco va en la izquierda; lo demás, en la derecha.
    final rightItem = kind == WeaponKind.bow ? null : itemFor(id);
    final leftItem = switch (kind) {
      WeaponKind.bow => itemFor(id),
      WeaponKind.shield => shield,
      WeaponKind.caster => off > 0.02 ? orb : null,
      _ => null,
    };
    _attach(t, rightItem, leftItem);
    final rs = _arm(t, 0, BodyArms.rightShoulder, BodyArms.rightPole, right);
    _place(_right, rs, right);
    if (left != null) {
      final ls = _arm(t, 1, BodyArms.leftShoulder, BodyArms.leftPole, left);
      _place(_left, ls, left);
    }
    if (kind == WeaponKind.caster) {
      orb.scale = vm.Vector3.all(0.6 + 0.6 * off.clamp(0.0, 1.0));
    }
  }

  ArmSolve _arm(TravelerModel t, int i, vm.Vector3 shoulder, vm.Vector3 pole,
      ArmGoal g) {
    final s = ArmIk.solve(shoulder, g.hand, pole);
    t.shoulders[i].rotation = s.shoulder;
    t.elbows[i].rotation = s.elbow;
    return s;
  }

  void _place(Node? item, ArmSolve s, ArmGoal g) {
    if (item == null) return;
    item.position = _handAt.clone();
    final along = g.along, wide = g.wide;
    item.rotation = along == null || wide == null
        ? vm.Quaternion.identity()
        : ArmIk.item(s.forearm, along, wide);
  }

  /// Cuelga [right] y [left] de los codos (quita lo anterior).
  void _attach(TravelerModel t, Node? right, Node? left) {
    if (_on == t && identical(_right, right) && identical(_left, left)) return;
    hide();
    _on = t;
    if (right != null) {
      t.elbows[0].add(right);
      right.visible = true;
    }
    if (left != null) {
      t.elbows[1].add(left);
      left.visible = true;
    }
    _right = right;
    _left = left;
  }

  /// Quita lo que llevaba el cuerpo (1.ª persona, montado, herramientas).
  void hide() {
    final t = _on;
    if (t != null) {
      if (_right != null) t.elbows[0].remove(_right!);
      if (_left != null) t.elbows[1].remove(_left!);
    }
    _right = _left = null;
    _on = null;
  }
}
