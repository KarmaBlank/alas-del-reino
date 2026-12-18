import 'package:alas_del_reino/features/creatures/domain/hostile_mark.dart';
import 'package:flutter_test/flutter_test.dart';

// La marca de las que te pueden atacar (`criaturas.md` §5.2.3).

void main() {
  test('solo las territoriales; las nocturnas, de noche', () {
    expect(
      HostileMark.canAttack(territorial: true, nocturnal: false, night: 0),
      isTrue,
    );
    expect(
      HostileMark.canAttack(territorial: false, nocturnal: false, night: 1),
      isFalse,
    );
    expect(
      HostileMark.canAttack(territorial: true, nocturnal: true, night: 0),
      isFalse,
    );
    expect(
      HostileMark.canAttack(territorial: true, nocturnal: true, night: 1),
      isTrue,
    );
  });

  test('cerca, o lejos solo si te notó', () {
    double t(double d, bool n) =>
        HostileMark.target(canAttack: true, distance: d, noticed: n);
    expect(t(8, false), 1);
    expect(t(20, false), 0);
    expect(t(20, true), 1);
    expect(t(40, true), 0);
    expect(HostileMark.target(canAttack: false, distance: 2, noticed: true), 0);
  });

  test('aparece y se va con fundido, sin saltos', () {
    var a = 0.0;
    a = HostileMark.step(a, 1, 1 / 60);
    expect(a, inExclusiveRange(0, 0.1));
    for (var i = 0; i < 120; i++) {
      a = HostileMark.step(a, 1, 1 / 60);
    }
    expect(a, greaterThan(0.95));
    final b = HostileMark.step(a, 0, 1 / 60);
    expect(b, lessThan(a));
    expect(b, greaterThan(0.9));
  });

  test('chica y sutil', () {
    expect(HostileMark.side(1), lessThan(0.12));
    expect(HostileMark.side(10), lessThan(0.2));
    expect(HostileMark.opacity, lessThanOrEqualTo(0.75));
  });
}
