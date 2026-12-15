import 'dart:math' as math;

import 'package:alas_del_reino/features/scenery/data/branch_skeleton.dart';
import 'package:flutter_test/flutter_test.dart';

/// Etapa 3 de la vegetación matemática (`scenery_v2.md` §26.3).
void main() {
  group('esqueleto por colonización del espacio (§26.3)', () {
    final s = SkeletonParams.oak;
    final sk = growSkeleton(s, 1);

    test('misma semilla, mismo árbol; otra, otro', () {
      final again = growSkeleton(s, 1), other = growSkeleton(s, 2);
      expect([for (final n in again.nodes) n.p.x], [for (final n in sk.nodes) n.p.x]);
      expect(other.nodes.length == sk.nodes.length &&
          other.nodes.last.p == sk.nodes.last.p, isFalse);
    });

    test('un solo tronco desde el pie y muchas puntas en la copa', () {
      expect(sk.nodes.first.parent, -1);
      expect(sk.nodes.where((n) => n.parent < 0), hasLength(1));
      final tips = sk.tips.toList();
      expect(tips.length, greaterThan(30));
      for (final i in tips) {
        // Las puntas, arriba del arranque de la copa.
        expect(sk.nodes[i].p.y, greaterThan(s.crownBottom * 0.8));
      }
    });

    test('regla de Leonardo: r^2,5 del padre = suma de los hijos', () {
      var checked = 0;
      for (final n in sk.nodes) {
        if (n.children.length < 2 || n.p.y < 1) continue;
        final sum = n.children.fold<double>(0, (a, c) => a + math.pow(sk.nodes[c].radius, 2.5));
        expect(math.pow(n.radius, 2.5), closeTo(sum, sum * 0.02));
        checked++;
      }
      expect(checked, greaterThan(10));
      // Del pie a la punta, más fino.
      expect(sk.nodes.first.radius, greaterThan(s.tipRadius * 5));
    });

    test('sin rizos: ninguna rama vuelve hacia atrás (> ~110°)', () {
      for (var seed = 1; seed <= 4; seed++) {
        final k = growSkeleton(s, seed);
        for (final n in k.nodes) {
          if (n.parent < 0) continue;
          final par = k.nodes[n.parent];
          if (par.parent < 0) continue;
          final a = (par.p - k.nodes[par.parent].p).normalized();
          final b = (n.p - par.p).normalized();
          expect(a.dot(b), greaterThan(-0.35), reason: 'semilla $seed');
        }
      }
    });

    test('la base del tronco queda bajo el piso', () {
      expect(sk.nodes.first.p.y, lessThan(0));
    });

    test('las raíces se abren al pie y se hunden', () {
      expect(sk.roots, hasLength(s.roots));
      for (final r in sk.roots) {
        expect(r.last.$1.y, lessThan(0));
        expect(r.last.$2, lessThan(r.first.$2));
        final reach = math.sqrt(r.last.$1.x * r.last.$1.x + r.last.$1.z * r.last.$1.z);
        // Más allá del pie ya ensanchado (×1,9).
        expect(reach, greaterThan(sk.nodes.first.radius * 1.3));
      }
    });

    test('la malla de corteza: triángulos acotados y hacia afuera', () {
      final m = buildSkeletonMesh(sk);
      expect(m.triangleCount, inInclusiveRange(1200, 2600));
      var out = 0, total = 0;
      for (var t = 0; t < m.indices.length; t += 3) {
        final a = m.position(m.indices[t]), b = m.position(m.indices[t + 1]);
        final c = m.position(m.indices[t + 2]);
        final n = (b - a).cross(c - a);
        if (n.length2 < 1e-14) continue;
        total++;
        if (n.dot(m.normal(m.indices[t]) + m.normal(m.indices[t + 1]) + m.normal(m.indices[t + 2])) > 0) {
          out++;
        }
      }
      expect(out / total, greaterThan(0.95));
    });
  });
}
