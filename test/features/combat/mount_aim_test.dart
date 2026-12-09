import 'package:alas_del_reino/features/combat/domain/mount_aim.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:vector_math/vector_math.dart';

/// `combate.md` §9.2: a quién le pega la montura.
void main() {
  // La montura sobre el planeta (arriba = +Y); la cámara mira a +Z.
  final from = Vector3(0, 100, 0), look = Vector3(0, -0.4, 1);

  test('pegada al costado (fuera de la vista) recibe igual', () {
    final side = Vector3(-1.4, 100, 0);
    expect(MountAim.pick(from, look, [(side, 0.4)], 2.4), [0]);
  });

  test('al alcance y fuera del cono: apunta sola a la más cercana', () {
    final a = Vector3(2.2, 100, -1), b = Vector3(-2.0, 100, -1.5);
    expect(MountAim.pick(from, look, [(a, 0.2), (b, 0.2)], 2.6), [0]);
  });

  test('en el cono pega a esas, no a la de atrás lejos', () {
    final front = Vector3(0, 100, 2.4), back = Vector3(0, 100, -2.5);
    expect(MountAim.pick(from, look, [(front, 0.3), (back, 0.3)], 2.6), [0]);
  });

  test('fuera del alcance no pega a nadie', () {
    expect(MountAim.pick(from, look, [(Vector3(0, 100, 6), 0.4)], 2.4),
        isEmpty);
  });

  test('el borde cuenta desde el cuerpo de la montura (el ala del ave)', () {
    final wing = Vector3(-3.5, 100, -2);
    expect(
        MountAim.pick(from, look, [(wing, 0.4)], 4.5, mountRadius: 2.5), [0]);
  });
}
