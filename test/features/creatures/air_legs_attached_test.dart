import 'dart:math' as math;

import 'package:alas_del_reino/features/creatures/domain/body/creature_body.dart';
import 'package:alas_del_reino/features/creatures/domain/body/verlet_chain.dart';
import 'package:alas_del_reino/features/creatures/domain/creature_genome.dart';
import 'package:alas_del_reino/features/creatures/domain/planet_codex.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:vector_math/vector_math.dart';

/// Las aladas generadas de cada planeta (`criaturas.md` §4.3.3): al
/// planear o volar rápido, ningún pie queda atrás del cuerpo.
void main() {
  for (final seed in const [7, 42, 1234]) {
    test('semilla $seed: en vuelo las patas no se despegan', () {
      final winged = [
        for (final s in PlanetCodex.generate(seed).species)
          if (s.wings && s.rideable) s,
      ];
      expect(winged, isNotEmpty);
      for (final s in winged) {
        final g = CreatureGenome(s, 1);
        final b = CreatureBody(g,
            position: Vector3.zero(), ground: LocalGround());
        for (var i = 0; i < 30; i++) {
          b.step(1 / 60);
        }
        // De pie: lo más lejos que está un pie del centro del cuerpo.
        var rest = 0.0;
        for (final f in b.feet) {
          rest = math.max(rest, f.position.distanceTo(b.center));
        }
        b.teleport(b.center + Vector3(0, 60, 0));
        b.airborne = true;
        var far = 0.0, jump = 0.0;
        final prev = <Vector3>[];
        for (var i = 0; i < 360; i++) {
          final t = i / 60;
          b.desiredVelocity.setValues(math.min(11, 4 * t + 4), -1.2, 0);
          b.step(1 / 60);
          if (t < 1) continue;
          final rel = [for (final f in b.feet) f.position - b.center];
          for (var l = 0; l < rel.length; l++) {
            far = math.max(far, rel[l].length);
            if (prev.isNotEmpty) {
              jump = math.max(jump, rel[l].distanceTo(prev[l]));
            }
          }
          prev
            ..clear()
            ..addAll(rel);
        }
        // ignore: avoid_print
        print('${s.name}: lejos ${(far / rest).toStringAsFixed(2)}× · '
            'salto ${(jump / g.legLength).toStringAsFixed(3)} patas/cuadro');
        // Las traseras van estiradas hacia atrás (hasta ~1,4×); con el paso
        // en el aire quedaban a 2,3–3,2×.
        expect(far, lessThan(rest * 1.5), reason: s.name);
        expect(jump, lessThan(g.legLength * 0.06), reason: s.name);
      }
    });
  }
}
