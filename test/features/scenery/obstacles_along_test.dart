import 'dart:typed_data';

import 'package:alas_del_reino/features/scenery/domain/scenery_obstacles.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:vector_math/vector_math.dart';

/// `combate.md` §18.30: la flecha contra árboles y construcciones sin
/// saltarse un tronco fino entre dos pasos; `fuego.md` §2: qué hay en una
/// celda.
void main() {
  Float32List shapes(List<Obstacle> list) {
    final out = <double>[];
    for (final o in list) {
      o.writeTo(out);
    }
    return Float32List.fromList(out);
  }

  // Un tronco de radio 0,1 en z = 5 (de y = −1 a y = 1).
  final trunk = Obstacle(Vector3(0, 0, 5), Vector3(0, 1, 0), 0.1,
      halfLength: 1);

  test('el tramo encuentra el tronco aunque lo cruce entero en un paso', () {
    final o = SceneryObstacles()..put('parche', shapes([trunk]));
    final hit = o.firstAlong(Vector3(0, 0, 0), Vector3(0, 0, 10), 0.01)!;
    expect(hit.rock, isFalse);
    expect(hit.key, 'parche');
    // Toca a z ≈ 5 − 0,1 − 0,01.
    expect(hit.t * 10, closeTo(4.89, 0.06));
    // Al lado no lo toca.
    expect(o.firstAlong(Vector3(1, 0, 0), Vector3(1, 0, 10), 0.01), isNull);
  });

  test('de dos, el primero del tramo; con su clave', () {
    final o = SceneryObstacles()
      ..put('lejos', shapes([trunk]))
      ..put(('base', 1), shapes([
        Obstacle(Vector3(0, 0, 2), Vector3(0, 1, 0), 0.1, halfLength: 1),
      ]));
    final hit = o.firstAlong(Vector3(0, 0, 0), Vector3(0, 0, 10), 0.01)!;
    expect(hit.key, ('base', 1));
    expect(hit.t * 10, closeTo(1.89, 0.06));
  });

  test('touching dice qué forma toca una esfera', () {
    final o = SceneryObstacles()..put('parche', shapes([trunk]));
    expect(o.touching(Vector3(0, 0, 5.3), 0.25)?.key, 'parche');
    expect(o.touching(Vector3(0, 0, 6), 0.25), isNull);
  });
}
