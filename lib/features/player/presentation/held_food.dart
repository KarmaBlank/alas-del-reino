import 'dart:math' as math;

import 'package:flutter_scene/scene.dart';
import 'package:vector_math/vector_math.dart' as vm;

import '../../creatures/domain/food_click.dart';
import '../../flight/presentation/traveler_model.dart';
import '../../resources/domain/planted_trees.dart';

/// Bayas o un pez en la mano del cuerpo en 3.ª persona
/// (`primera_persona.md` §12.2): en la mano derecha, con el antebrazo un
/// poco al frente, como quien ofrece algo a una criatura.
class HeldFood {
  HeldFood(this.itemFor);

  /// El modelo de lo que se empuña en el cuerpo (`CampView.bodyItem`).
  final Node? Function(String id) itemFor;

  Node? _node;
  Node? _parent;

  /// La mano está a esto bajo el codo (`TravelerModel`).
  static final vm.Vector3 _handAt = vm.Vector3(0, -0.044, 0);

  /// Cuánto sube el brazo al frente (rad, hombro) y cuánto se dobla el
  /// codo (rad): la mano queda adelante, a la altura de la cintura.
  static const shoulderUp = 0.45, elbowBend = 0.75;

  /// Cuánto sube la comida sobre la línea del antebrazo (rad).
  static const offerTilt = 0.4;

  /// Si [id] se le puede dar a una criatura y se ve en la mano.
  /// También una semilla de árbol (`recursos.md` §5.16): se lleva igual.
  static bool shows(String? id) =>
      FoodClick.of(id) != null || TreeSeeds.speciesOf(id) != null;

  /// Con comida [id] en la mano (y [show]), la pone en la mano derecha de
  /// [t] y adelanta el brazo; si no, la quita.
  void body(TravelerModel t, String? id, {required bool show}) {
    final want = show && shows(id) ? itemFor(id!) : null;
    if (!identical(want, _node) || !identical(_parent, t.elbows[0])) {
      hide();
      _node = want;
      if (want != null) {
        t.elbows[0].add(want);
        _parent = t.elbows[0];
      }
    }
    final n = _node;
    if (n == null) return;
    n.visible = true;
    // En el modelo, −X lleva el brazo al frente.
    t.shoulders[0].rotation =
        vm.Quaternion.axisAngle(vm.Vector3(1, 0, 0), -shoulderUp) *
        t.shoulders[0].rotation;
    t.elbows[0].rotation =
        vm.Quaternion.axisAngle(vm.Vector3(1, 0, 0), -elbowBend) *
        t.elbows[0].rotation;
    // Lo empuñado sigue al antebrazo (−Y del codo), que con el brazo así
    // ya apunta al frente; un poco más arriba, para que se vea ofrecido, y
    // girado ¼ de vuelta sobre su largo: el pez muestra el costado.
    n
      ..position = _handAt.clone()
      ..rotation =
          vm.Quaternion.axisAngle(vm.Vector3(1, 0, 0), -offerTilt) *
          vm.Quaternion.axisAngle(vm.Vector3(0, 1, 0), math.pi / 2);
  }

  /// Lo quita del cuerpo.
  void hide() {
    if (_node != null) _parent?.remove(_node!);
    _node = null;
    _parent = null;
  }
}
