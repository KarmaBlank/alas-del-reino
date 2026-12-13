import 'package:alas_del_reino/features/fishing/domain/dive_hint.dart';
import 'package:flutter_test/flutter_test.dart';

// Que se entienda que se puede bucear montado (pesca_y_cocina.md §5.6).
void main() {
  ({String? prompt, String? toast}) step(DiveHint h,
          {bool swimMount = true, bool inWater = true, bool diving = false}) =>
      h.update(0.1, swimMount: swimMount, inWater: inWater, diving: diving);

  test('flotando montado en una de agua, dice cómo bucear', () {
    final h = DiveHint();
    expect(step(h).prompt, DiveHint.floatText);
  });

  test('a pie, en tierra o en una que no bucea, nada', () {
    final h = DiveHint();
    expect(step(h, swimMount: false).prompt, isNull);
    expect(step(h, inWater: false).prompt, isNull);
  });

  test('al hundirse: el aire una sola vez y cómo subir unos segundos', () {
    final h = DiveHint();
    final first = step(h, diving: true);
    expect(first.toast, DiveHint.airText);
    expect(first.prompt, DiveHint.diveText);
    for (var t = 0.0; t < DiveHint.reminderSeconds + 0.5; t += 0.1) {
      step(h, diving: true);
    }
    expect(step(h, diving: true).prompt, isNull);
    step(h); // sube
    expect(step(h, diving: true).toast, isNull, reason: 'una sola vez');
  });

  test('tras unos buceos ya no hace falta', () {
    final h = DiveHint();
    for (var i = 0; i < DiveHint.learnedAfter; i++) {
      step(h, diving: true);
      step(h);
    }
    expect(h.dives, DiveHint.learnedAfter);
    expect(step(h).prompt, isNull);
    // Ni el recordatorio de subir en el buceo siguiente.
    expect(step(h, diving: true).prompt, isNull);
  });
}
