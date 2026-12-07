import 'package:alas_del_reino/features/combat/domain/surrender.dart';
import 'package:flutter_test/flutter_test.dart';

void main() {
  test('la cansada cae en tres tiempos (§18.13)', () {
    expect(Surrender.stageAt(0), SurrenderStage.reel);
    expect(Surrender.stageAt(0.34), SurrenderStage.reel);
    expect(Surrender.stageAt(0.5), SurrenderStage.sink);
    expect(Surrender.stageAt(1.0), SurrenderStage.down);
    expect(Surrender.stageAt(30), SurrenderStage.down);
    expect(Surrender.finalSlowScale, lessThan(0.5));
  });

  test('gastada bajo el 30 %: más lenta, cabeza baja, resopla más', () {
    expect(Surrender.worn(1), 0);
    expect(Surrender.worn(0.3), 0);
    expect(Surrender.worn(0.15), closeTo(0.5, 1e-9));
    expect(Surrender.worn(0), 1);
    expect(Surrender.speedScale(0), 1);
    expect(Surrender.speedScale(1), closeTo(0.75, 1e-9));
    expect(Surrender.breathEvery(1), lessThan(Surrender.breathEvery(0)));
    expect(Surrender.headDrop(1), greaterThan(Surrender.headDrop(0.2)));
  });
}
