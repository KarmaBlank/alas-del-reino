import 'dart:math' as math;
import 'dart:typed_data';

import 'package:alas_del_reino/features/creatures/domain/creature_genome.dart';
import 'package:alas_del_reino/features/creatures/domain/creature_family.dart';
import 'package:alas_del_reino/features/creatures/presentation/creature_crowd.dart';
import 'package:alas_del_reino/features/creatures/presentation/creature_model.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:vector_math/vector_math.dart';

class _Crowd implements CreatureCrowd {
  @override
  void add(CreatureModel m) => m.inCrowd = true;
  @override
  dynamic noSuchMethod(Invocation i) => null;
}

/// La manada dibuja lo mismo que cada criatura sola (`rendimiento.md` §10.17).
void main() {
  final data = <CreatureMeshData>[];
  for (var n = 1; n < 200 && data.length < 12; n += 7) {
    final s = speciesByNumber(n);
    if (s == null || s.plan == BodyPlan.bird) continue;
    data.add(CreatureMeshData.of(CreatureGenome(s, n), n.isEven));
  }

  test('corridos en la malla común, vértices e índices dicen lo mismo', () {
    for (final d in data) {
      final (verts, indices) = CreatureCrowd.rebase(d, 700, 90);
      final source = d.mainIdx as List<int>;
      expect(indices.length, source.length);
      for (var i = 0; i < indices.length; i++) {
        expect(indices[i] - 700, source[i]);
      }
      for (var i = 0; i < verts.length; i++) {
        final joint = i % 26 >= 18 && i % 26 < 22;
        expect(verts[i], d.main[i] + (joint ? 90 : 0));
        if (joint) expect(d.main[i], lessThan(d.jointCount));
      }
    }
  });

  test('sus huesos son los mismos números que con un nodo por hueso', () {
    final r = math.Random(4);
    expect(data.where((d) => d.glow.isEmpty).length, greaterThan(3));
    for (final d in data) {
      if (d.glow.isNotEmpty) continue;
      final m = CreatureModel(d, glowColor: Vector3.zero(), crowd: _Crowd());
      expect(m.joinsCrowd, isFalse, reason: 'sin pose todavía');
      final frames = Float64List.fromList(d.rest);
      for (var i = 0; i < frames.length; i++) {
        frames[i] += r.nextDouble() * 0.3 + (i % 12 == 0 ? 12500 : 0);
      }
      const fade = 0.7;
      final center = Vector3(12500, 1, 2);
      m.pose(frames, fade, center);
      expect(m.joinsCrowd, isTrue);
      final out = Float32List(16 * (d.jointCount + 3));
      m.writeJoints(out, 48);
      expect(out.take(48).every((v) => v == 0), isTrue);
      Matrix4 at(Float64List f, int j, double k) {
        final o = j * 12;
        double p(int a) => center[a] + (f[o + a] - center[a]) * k;
        return Matrix4(
            f[o + 3] * k, f[o + 4] * k, f[o + 5] * k, 0,
            f[o + 6] * k, f[o + 7] * k, f[o + 8] * k, 0,
            f[o + 9] * k, f[o + 10] * k, f[o + 11] * k, 0,
            k == 1 ? f[o] : p(0), k == 1 ? f[o + 1] : p(1),
            k == 1 ? f[o + 2] : p(2), 1);
      }

      for (var j = 0; j < d.jointCount; j++) {
        final want =
            at(frames, j, fade) * Matrix4.inverted(at(d.rest, j, 1)) as Matrix4;
        for (var i = 0; i < 16; i++) {
          expect(out[48 + j * 16 + i],
              closeTo(want.storage[i], 1e-6 * want.storage[i].abs() + 1e-6));
        }
      }
    }
  });
}
