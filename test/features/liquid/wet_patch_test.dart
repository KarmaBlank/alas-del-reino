import 'package:alas_del_reino/features/liquid/domain/wet_patch.dart';
import 'package:flutter_test/flutter_test.dart';

void main() {
  test('la tierra mojada crece, sigue oscura con agua encima y se seca', () {
    final p = WetPatch(10);
    expect(p.radius(10), WetPatch.startRadius);
    expect(p.radius(10 + WetPatch.growTime), closeTo(WetPatch.fullRadius, 1e-9));
    expect(p.radius(11), greaterThan(p.radius(10.5)));
    // Entra con fundido (nada aparece de golpe).
    expect(p.alpha(10), 0);
    p.wetAt = 10.2;
    expect(p.alpha(10.2), closeTo(WetPatch.darkness, 1e-9));
    // Mientras el charco sigue ahí, no se aclara.
    p.wetAt = 18;
    expect(p.alpha(18), closeTo(WetPatch.darkness, 1e-9));
    // Después se aclara de a poco y se va.
    expect(p.alpha(18 + WetPatch.dryTime / 2), inExclusiveRange(0, WetPatch.darkness));
    expect(p.done(18 + 5), isFalse);
    expect(p.done(18 + WetPatch.dryTime), isTrue);
  });
}
