import 'dart:math' as math;

import 'package:alas_del_reino/features/interaction/domain/interact_target.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:vector_math/vector_math.dart';

InteractOffer _offer(String key, Vector3 at,
        {double radius = 0.05, double reach = 0.35, double? shyNear}) =>
    InteractOffer(
      key: key,
      point: at,
      radius: radius,
      reach: reach,
      label: 'E  $key',
      name: key,
      act: () => true,
      shyNear: shyNear,
    );

/// `mount.md` §15: recoger y accionar le ganan a «Montar».
void main() {
  final eye = Vector3.zero(), fwd = Vector3(1, 0, 0);
  final me = Vector3(0.3, 0, 0);

  InteractOffer? pick(List<InteractOffer> o) =>
      InteractPicker.pick(o, eye: eye, forward: fwd, traveler: me);

  // El ave grande a un lado: su borde toca el centro de la vista.
  final ang = 10 * math.pi / 180;
  InteractOffer bird({double near = 2.5}) => _offer(
        'ave',
        Vector3(math.cos(ang), math.sin(ang), 0) * 2,
        radius: 0.9,
        reach: double.infinity,
        shyNear: near,
      );

  test('una rama delante le gana al ave que asoma por el borde', () {
    final branch = _offer('rama', Vector3(0.6, 0.01, 0));
    expect(pick([bird(), branch])?.key, 'rama');
  });

  test('sin nada más que hacer, el ave sigue siendo el objetivo', () {
    expect(pick([bird()])?.key, 'ave');
  });

  test('mirada de frente y cerca, el ave compite como siempre', () {
    final front = _offer('ave', Vector3(1.2, 0, 0),
        radius: 0.9, reach: double.infinity, shyNear: 2.5);
    final rock = _offer('piedra', Vector3(2.5, 0.02, 0));
    expect(pick([rock, front])?.key, 'ave');
  });

  test('de frente pero lejos de montar: cede', () {
    final front = _offer('ave', Vector3(3, 0, 0),
        radius: 0.9, reach: double.infinity, shyNear: 2);
    final rock = _offer('piedra', Vector3(1, 0.02, 0));
    expect(pick([front, rock])?.key, 'piedra');
  });

  test('una que no es tímida no cambia', () {
    final a = _offer('a', Vector3(1, 0, 0)), b = _offer('b', Vector3(2, 0, 0));
    expect(pick([b, a])?.key, 'a');
  });
}
