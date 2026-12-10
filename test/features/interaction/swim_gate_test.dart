import 'package:alas_del_reino/features/interaction/domain/interact_target.dart';
import 'package:flutter_test/flutter_test.dart';

/// `recursos.md` §5.1 y `criaturas.md` §7.3.6: nadando junto a la
/// acuática montable sale «E Montar» (lo de otros sistemas), pero no lo
/// propio del campamento.
void main() {
  test('nadando se buscan las ofertas de otros sistemas, no lo propio', () {
    final g = InteractPicker.gate(onFoot: true, grounded: false, inWater: true);
    expect(g.any, isTrue);
    expect(g.own, isFalse);
  });

  test('a pie en el suelo, todo; en el aire o montado, nada', () {
    expect(InteractPicker.gate(onFoot: true, grounded: true, inWater: false), (
      any: true,
      own: true,
    ));
    expect(InteractPicker.gate(onFoot: true, grounded: false, inWater: false), (
      any: false,
      own: false,
    ));
    expect(InteractPicker.gate(onFoot: false, grounded: true, inWater: true), (
      any: false,
      own: false,
    ));
  });
}
