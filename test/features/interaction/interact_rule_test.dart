import 'package:alas_del_reino/features/interaction/domain/interact_rule.dart';
import 'package:flutter_test/flutter_test.dart';

/// `mount.md` §15.1: el aviso y la E usan la misma regla.
void main() {
  InteractChoice pick({
    bool target = false,
    bool focus = false,
    bool inReach = false,
    bool mount = false,
  }) => interactChoice(
    hasTarget: target,
    hasFocus: focus,
    focusInReach: inReach,
    canMount: mount,
  );

  test('el ave al lado monta aunque mires otra cosa lejos', () {
    // El caso de la prueba de 26b15b8: el ave a la derecha, casi fuera
    // de la vista, y algo lejos delante. Salía «E Montar» y la E no
    // hacía nada.
    expect(pick(focus: true, mount: true), InteractChoice.mount);
    expect(pick(mount: true), InteractChoice.mount);
  });

  test('lo de enfrente al alcance gana a montar', () {
    expect(pick(target: true, mount: true), InteractChoice.target);
    expect(pick(focus: true, inReach: true, mount: true), InteractChoice.focus);
  });

  test('sin ave para montar: lejos es «acércate» y nada es llamar', () {
    expect(pick(focus: true), InteractChoice.approach);
    expect(pick(), InteractChoice.call);
  });

  test('si el aviso dice montar, la E monta (todas las combinaciones)', () {
    for (final target in [false, true]) {
      for (final focus in [false, true]) {
        for (final inReach in [false, true]) {
          final c = pick(
            target: target,
            focus: focus,
            inReach: focus && inReach,
            mount: true,
          );
          // Con el ave al lado, la E nunca se queda en «acércate».
          expect(c, isNot(InteractChoice.approach));
          expect(c, isNot(InteractChoice.call));
        }
      }
    }
  });
}
