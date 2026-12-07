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
}
