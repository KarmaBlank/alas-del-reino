import 'dart:math' as math;

import 'package:alas_del_reino/features/player/domain/traveler_body.dart';
import 'package:alas_del_reino/features/player/presentation/hand_view.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:vector_math/vector_math.dart';

/// Las poses de la vista en 1.ª persona (`primera_persona.md` §4), en el
/// espacio de la vista: x a la derecha de la pantalla, y arriba, z
/// adelante.
void main() {
  final (arm, item, torch) = HandView.guardPoses;
  // applyQuaternion es la rotación de verdad (como la del nodo);
  // Quaternion.rotated gira al revés.
  Vector3 rot(Quaternion q, Vector3 v) => v.clone()..applyQuaternion(q);

  test('el antebrazo sale hacia la esquina de abajo a la derecha', () {
    final elbow = rot(arm, Vector3(0, 0, -1));
    expect(elbow.x, greaterThan(0.2), reason: 'hacia la derecha');
    expect(elbow.y, lessThan(-0.2), reason: 'hacia abajo');
    expect(elbow.z, lessThan(-0.5), reason: 'hacia la cámara');
  });

  test('la herramienta: cabeza arriba y adelante, filo hacia adentro', () {
    final q = arm * item;
    final head = rot(q, Vector3(0, -1, 0));
    expect(head.y, greaterThan(0.6));
    expect(head.z, greaterThan(0.3));
    expect(head.x, lessThan(0), reason: 'apenas hacia el centro');
    final edge = rot(q, Vector3(1, 0, 0));
    expect(edge.x, lessThan(-0.7), reason: 'de perfil, hacia adentro');
  });

  test('la antorcha: llama arriba, sin cruzar al centro', () {
    final flame = rot(arm * torch, Vector3(0, -1, 0));
    expect(flame.y, greaterThan(0.7));
    expect(flame.x, greaterThanOrEqualTo(0));
  });

  test('tajo: mango adelante y filo a la izquierda; pico: cabeza abajo', () {
    final (strike, down) = HandView.strikePoses;
    final head = rot(strike * item, Vector3(0, -1, 0));
    expect(head.z, greaterThan(0.99));
    expect(rot(strike * item, Vector3(1, 0, 0)).x, lessThan(-0.99));
    expect(rot(down * item, Vector3(1, 0, 0)).y, lessThan(-0.99));
  });

  test('la manga sale de la pantalla antes del plano cercano (0,1 u)', () {
    // Con el campo de visión más abierto: 100° + 16° de velocidad.
    final tanY = math.tan(58 * math.pi / 180);
    final fist = Vector3(HandView.holdX, HandView.holdY, HandView.holdZ);
    final elbow = rot(arm, Vector3(0, 0, -1));
    final t = (fist.z - 0.1) / -elbow.z;
    final cut = fist + elbow * t;
    expect(cut.y / cut.z, lessThan(-tanY),
        reason: 'el corte queda bajo el borde de abajo');
    final sleeveEnd =
        (0.04 + HandView.sleeveLength) * TravelerBody.scale * HandView.handScale;
    expect(sleeveEnd, greaterThan(t), reason: 'la manga llega hasta el borde');
  });

  test('la piel y la manga se leen sin luz del mundo (§18.24)', () {
    final [skin, fingers, sleeve, cuff] = HandView.armColors;
    // Colores lineales enteros (la vista no recibe la luz del mundo): un
    // tostado claro, nunca blanco ni oscuro.
    expect(skin.x, inInclusiveRange(0.5, 0.85));
    expect(skin.y, inInclusiveRange(0.25, 0.5));
    expect(skin.x, greaterThan(skin.y));
    expect(skin.y, greaterThan(skin.z));
    expect(fingers.x, lessThan(skin.x));
    expect(sleeve.z, greaterThan(sleeve.x), reason: 'la manga es azul');
    expect(sleeve.z, greaterThan(0.4), reason: 'clara, no un tubo oscuro');
    expect(cuff.z, lessThan(sleeve.z));
  });
}
