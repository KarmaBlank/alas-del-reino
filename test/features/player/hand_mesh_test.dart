import 'package:alas_del_reino/features/player/data/hand_mesh.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:vector_math/vector_math.dart';

/// `combate.md` §18.24: la mano de la vista con dedos y su luz horneada.
void main() {
  final skin = Vector3(0.7, 0.4, 0.3), finger = Vector3(0.6, 0.35, 0.25);

  test('la luz horneada nunca deja una cara negra ni la quema', () {
    for (final n in [
      Vector3(0, 1, 0), Vector3(0, -1, 0), Vector3(1, 0, 0),
      Vector3(-1, 0, 0), Vector3(0, 0, 1), Vector3(0, 0, -1),
    ]) {
      expect(HandMesh.shade(n), inInclusiveRange(HandMesh.ambient, 1));
    }
    expect(HandMesh.shade(HandMesh.light), closeTo(1, 1e-6));
  });

  test('el puño cierra el mango: dedos por delante, arriba y abajo', () {
    final m = HandMesh.fist(skin, finger);
    final b = m.bounds;
    // Los dedos pasan por delante del mango (+Z) y lo rodean.
    expect(b.max.z, greaterThan(0.012));
    expect(b.max.y, greaterThan(0.009));
    expect(b.min.y, lessThan(-0.009));
    // Palma + 4 dedos × 3 tramos = 13 cajas de 12 triángulos.
    expect(m.indices.length ~/ 3, 13 * 12);
  });

  test('el antebrazo es corto y fino', () {
    final m = HandMesh.forearm(skin, finger, Vector3(0.3, 0.4, 0.7));
    final b = m.bounds;
    expect(-b.min.z, closeTo(HandMesh.forearmLength, 1e-6));
    expect(b.max.x, lessThan(0.014), reason: 'radio de la manga');
  });
}
