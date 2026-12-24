import 'dart:math' as math;

import 'package:alas_del_reino/features/creatures/domain/body/creature_body.dart';
import 'package:alas_del_reino/features/creatures/domain/body/verlet_chain.dart';
import 'package:alas_del_reino/features/creatures/domain/creature_family.dart';
import 'package:alas_del_reino/features/creatures/domain/creature_genome.dart';
import 'package:alas_del_reino/features/creatures/domain/mount_tuning.dart';
import 'package:alas_del_reino/features/creatures/domain/planet_codex.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:vector_math/vector_math.dart';

/// `criaturas.md` §4.3.5: de pie, las rodillas de una cuadrúpeda de dos
/// huesos no se cruzan en X (la delantera dobla atrás, la trasera
/// adelante). Con las patas más largas que el cuerpo (Itor) se cruzaban:
/// el lomo se hundía al medio y a 0,85 × la pata cada rodilla salía más
/// de la mitad del espacio entre caderas.
void main() {
  final quads = <SpeciesDef>{
    for (final s in codexSpecies)
      if (s.implemented && s.legCount == 4) s,
    for (final seed in const [7, 42, 1234])
      for (final s in PlanetCodex.generate(seed).species)
        if (s.legCount == 4) s,
  }.where((s) => s.foot != FootStyle.hoof && s.foot != FootStyle.talon);

  test('la regla: a 0,85 sin cruzar no cambia nada; si se cruzarían, más '
      'estirada y nunca más de 0,97', () {
    expect(CreatureBody.standFor(1, 10), 0.85);
    final need = CreatureBody.standFor(1.36, 0.63);
    expect(need, greaterThan(1.36 * 0.85));
    expect(need, lessThanOrEqualTo(1.36 * 0.97 + 1e-9));
  });

  var changed = 0;
  for (final s in quads) {
    final g = CreatureGenome(s, 1);
    if (CreatureBody.uncrossedStand(g) > 0) changed++;
  }
  test('cambia solo a las de patas largas (pocas)', () {
    // ignore: avoid_print
    print('más estiradas: $changed de ${quads.length}');
    expect(changed, lessThan(quads.length ~/ 4));
  });

  for (final s in quads) {
    test(
      '${s.name}: de pie, la rodilla delantera va delante de la trasera',
      () {
        final g = CreatureGenome(s, 1);
        final b = CreatureBody(
          g,
          position: Vector3.zero(),
          ground: LocalGround(),
        );
        for (var i = 0; i < 120; i++) {
          b.step(1 / 60);
        }
        int shin(int l) =>
            b.joints.indexWhere(
              (j) => j.kind == JointKind.thigh && j.chain == l,
            ) +
            1;
        Vector3 at(int j) => Vector3(
          b.frames[j * 12],
          b.frames[j * 12 + 1],
          b.frames[j * 12 + 2],
        );
        // Adelante: de la cadera al hombro (con cuello alto, la cabeza puede
        // quedar sobre los hombros).
        final fwd = at(shin(0) - 1) - at(shin(2) - 1);
        fwd
          ..y = 0
          ..normalize();
        double along(int j) => at(j).dot(fwd);
        for (final side in const [0, 1]) {
          final front = along(shin(side)), hind = along(shin(side + 2));
          expect(
            front,
            greaterThan(hind),
            reason:
                '${s.name}: rodilla delantera ${front.toStringAsFixed(2)}, '
                'trasera ${hind.toStringAsFixed(2)}',
          );
        }
        // Las que van más estiradas: la silla sube con ellas (el centro
        // del lomo, cerca de la altura de montado menos el radio del lomo).
        if (CreatureBody.uncrossedStand(g) > 0) {
          final mid = b.spine.point(b.spine.count ~/ 2).y;
          final r = g.spineRadii();
          final want =
              MountTuning.saddleHeight(g) -
              MountTuning.seatGap -
              r[r.length ~/ 2];
          expect(
            mid,
            closeTo(want, math.max(0.15, 0.12 * g.legLength)),
            reason: s.name,
          );
        }
      },
    );
  }
}
