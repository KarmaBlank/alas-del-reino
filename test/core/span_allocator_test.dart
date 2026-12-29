import 'dart:math' as math;

import 'package:alas_del_reino/core/gpu/span_allocator.dart';
import 'package:flutter_test/flutter_test.dart';

void main() {
  test('nunca reparte dos veces lo mismo y al final queda todo libre', () {
    for (var seed = 0; seed < 40; seed++) {
      final r = math.Random(seed);
      final a = SpanAllocator(200);
      final used = <int, int>{};
      final owner = List<int?>.filled(1600, null);
      for (var step = 0; step < 400; step++) {
        if (used.isNotEmpty && r.nextBool()) {
          final at = used.keys.elementAt(r.nextInt(used.length));
          final n = used.remove(at)!;
          for (var i = at; i < at + n; i++) {
            owner[i] = null;
          }
          a.give(at, n);
        } else {
          final n = 1 + r.nextInt(40);
          var at = a.take(n);
          if (at == null && a.capacity < 1600) {
            a.grow(a.capacity * 2);
            at = a.take(n);
          }
          if (at == null) continue;
          for (var i = at; i < at + n; i++) {
            expect(owner[i], isNull);
            owner[i] = at;
          }
          used[at] = n;
        }
        final last = owner.lastIndexWhere((o) => o != null) + 1;
        expect(a.end, last);
      }
      for (final e in used.entries) {
        a.give(e.key, e.value);
      }
      expect(a.end, 0);
      expect(a.take(a.capacity), 0);
    }
  });
}
