import 'dart:math' as math;

import 'package:flutter_scene/scene.dart';
import 'package:vector_math/vector_math.dart' as vm;

import '../../flight/presentation/traveler_model.dart';
import '../../player/domain/arm_ik.dart';
import '../../resources/data/resource_meshes.dart';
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
    required this.bowFor,
    required this.bowString,
    required this.bowArrow,
  });

  /// La malla de [id] a la escala del modelo (null si no se empuña).
  final Node? Function(String id) itemFor;
  final Node shield, orb;

  /// El arco del cuerpo (§18.17): la madera con el agarre en el origen
  /// (`ResourceMeshes.bowLimbs`), los dos tramos de cuerda (cilindros de
  /// alto 1 por Y) que van de las puntas a la mano que tira y la flecha
  /// montada (punta en el origen, por +Z). Cuelgan del tronco.
  /// El arco de [id] (cada tier con sus refuerzos, §5.0.2).
  final Node Function(String id) bowFor;
  final Node bowArrow;
  Node? _bow;
  final List<Node> bowString;

  Node? _right, _left;
  TravelerModel? _on;
  bool _strung = false;

  /// Las armas que se ven en el cuerpo (lo demás lo anima su sistema).
  static const shown = {
    CombatItems.espada,
    CombatItems.espadaEscudo,
    CombatItems.mandoble,
    CombatItems.lanza,
    CombatItems.maza,
    CombatItems.arco,
    CombatItems.arcoCobre,
    CombatItems.arcoHierro,
    CombatItems.baston,
    CombatItems.varita,
  };

  /// La mano está a esto bajo el codo (`TravelerModel`).
  static final vm.Vector3 _handAt = vm.Vector3(0, -0.044, 0);

  /// Pone los brazos de [t] con el arma [id] de clase [kind] en la pose
  /// [pose]; [pitch]: cuánto mira abajo la cámara (para el arco);
  /// [loaded]: si quedan flechas (la flecha va encordada en reposo).
  void apply(
    TravelerModel t,
    WeaponKind kind,
    String id,
    WeaponPose pose, {
    double pitch = 0,
    bool loaded = true,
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
      WeaponKind.bow => _bow = bowFor(id),
      WeaponKind.shield => shield,
      WeaponKind.caster => off > 0.02 ? orb : null,
      _ => null,
    };
    _attach(t, rightItem, leftItem, strung: kind == WeaponKind.bow);
    final rs = _arm(t, 0, BodyArms.rightShoulder, BodyArms.rightPole, right);
    _place(_right, rs, right);
    if (left != null) {
      final ls = _arm(t, 1, BodyArms.leftShoulder, BodyArms.leftPole, left);
      _place(_left, ls, left);
      if (kind == WeaponKind.bow) {
        _string(ls, rs, off, pose.extend, loaded: loaded);
      }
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

  /// La cuerda y la flecha (§18.17, §18.18), en el tronco: de las puntas
  /// del arco a la mano derecha mientras tensa ([draw] > 0); si no, la
  /// cuerda recta detrás del agarre. La flecha va de la cuerda hacia el
  /// agarre y asoma delante del arco: encordada desde el reposo si
  /// quedan flechas ([loaded]); al soltar ([release] > 0) no hay.
  void _string(ArmSolve left, ArmSolve right, double draw, double release,
      {bool loaded = true}) {
    final q = left.forearm * (_bow?.rotation ?? vm.Quaternion.identity());
    vm.Vector3 onBow(vm.Vector3 p) => left.hand + q.rotated(p);
    final up = onBow(ResourceMeshes.bowTip(1)),
        down = onBow(ResourceMeshes.bowTip(-1));
    final drawing = draw > 0.02 && release <= 0;
    final nock = drawing ? right.hand.clone() : ((up + down)..scale(0.5));
    _segment(bowString[0], up, nock);
    _segment(bowString[1], down, nock);
    final shown = loaded && release <= 0;
    bowArrow.visible = shown;
    if (!shown) return;
    final dir = (left.hand - nock)..normalize();
    // Nunca más corta que la de verdad: en reposo asoma casi entera.
    final len = math.max(arrowLength, nock.distanceTo(left.hand) + arrowPast);
    bowArrow
      ..position = nock + dir * len
      ..rotation = vm.Quaternion.fromTwoVectors(vm.Vector3(0, 0, 1), dir)
      ..scale = vm.Vector3.all(len / arrowLength);
  }

  /// Cuánto asoma la flecha delante del agarre (u del modelo) y su largo
  /// en la malla (la de vuelo, 0,2 u, × [arrowScale]).
  static const arrowPast = 0.01;
  static const arrowScale = 0.45;
  static const arrowLength = 0.2 * arrowScale;

  /// Pone el tramo [n] (un cilindro de alto 1 por Y) de [a] a [b].
  static void _segment(Node n, vm.Vector3 a, vm.Vector3 b) {
    final d = b - a;
    final len = d.length;
    if (len < 1e-6) {
      n.visible = false;
      return;
    }
    n
      ..visible = true
      ..position = ((a + b)..scale(0.5))
      ..rotation = vm.Quaternion.fromTwoVectors(vm.Vector3(0, 1, 0), d / len)
      ..scale = vm.Vector3(1, len, 1);
  }

  /// La punta de la flecha montada, en el mundo (de ahí sale la que vuela,
  /// §18.17); null si no se ve.
  vm.Vector3? arrowTipWorld() {
    if (_on == null || !bowArrow.visible || bowArrow.parent == null) {
      return null;
    }
    return bowArrow.globalTransform.getTranslation();
  }

  /// Cuelga [right] y [left] de los codos (quita lo anterior); con el arco
  /// ([strung]), la cuerda y la flecha del tronco.
  void _attach(TravelerModel t, Node? right, Node? left, {bool strung = false}) {
    if (_on == t &&
        identical(_right, right) &&
        identical(_left, left) &&
        _strung == strung) {
      return;
    }
    hide();
    _on = t;
    _strung = strung;
    if (strung) {
      for (final n in bowString) {
        t.torso.add(n);
      }
      t.torso.add(bowArrow..visible = false);
    }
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
      if (_strung) {
        for (final n in bowString) {
          t.torso.remove(n);
        }
        t.torso.remove(bowArrow);
      }
    }
    _right = _left = null;
    _strung = false;
    _on = null;
  }
}
