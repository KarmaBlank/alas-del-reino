import 'package:alas_del_reino/features/wildlife/domain/animal_agent.dart';
import 'package:alas_del_reino/features/wildlife/domain/game_animals.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:vector_math/vector_math.dart';

class _Flat implements AnimalGround {
  @override
  double floorRadius(Vector3 d) => 100;
  @override
  bool isWater(Vector3 d) => false;
}

/// `pesca_y_cocina.md` §13.3.1: detrás de algo, solo te oye de cerca.
void main() {
  AnimalState after(bool hidden) {
    final a = AnimalAgent(
      id: 1,
      def: Animals.deer,
      home: Vector3(0, 100, 0),
      size: 1,
      seed: 8,
    );
    // Caminando (2 u/s) a 0,8 de su alerta.
    final player = Vector3(Animals.deer.alert * 0.8, 100, 0);
    for (var i = 0; i < 60; i++) {
      a.step(1 / 60, player, 2, _Flat(), playerHidden: hidden);
    }
    return a.state;
  }

  test('a la vista se alerta; escondido sigue comiendo', () {
    expect(after(false), isIn([AnimalState.alert, AnimalState.flee]));
    expect(after(true), isNot(AnimalState.alert));
    expect(after(true), isNot(AnimalState.flee));
  });
}
