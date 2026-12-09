import 'package:alas_del_reino/features/interaction/domain/interact_rule.dart';
import 'package:flutter_test/flutter_test.dart';

/// `mount.md` §15.4 y §15.7: el aviso y la E usan la misma regla, y
/// montar no tiene regla aparte por cercanía.
void main() {
  InteractChoice pick({
    bool target = false,
    bool focus = false,
    bool inReach = false,
  }) =>
      interactChoice(hasTarget: target, hasFocus: focus, focusInReach: inReach);

  test('lo de enfrente al alcance es lo que hace la E', () {
    expect(pick(target: true), InteractChoice.target);
    expect(
      pick(target: true, focus: true, inReach: true),
      InteractChoice.target,
    );
    expect(pick(focus: true, inReach: true), InteractChoice.focus);
  });

  test('algo delante pero lejos es «acércate», nunca montar ni llamar', () {
    // El caso de v0.4.0: intentabas recoger algo y el ave, detrás o al
    // costado, se quedaba con la E.
    expect(pick(focus: true), InteractChoice.approach);
  });

  test('sin nada bajo el punto de mira: llamar', () {
    expect(pick(), InteractChoice.call);
  });

  test('no hay elección «montar»: se monta solo como objetivo', () {
    expect(InteractChoice.values.map((c) => c.name), isNot(contains('mount')));
  });
}
