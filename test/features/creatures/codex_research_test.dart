import 'dart:convert';

import 'package:alas_del_reino/features/creatures/domain/codex.dart';
import 'package:alas_del_reino/features/creatures/domain/codex_research.dart';
import 'package:alas_del_reino/features/creatures/domain/companion.dart';
import 'package:alas_del_reino/features/creatures/domain/creature_genome.dart';
import 'package:alas_del_reino/features/creatures/domain/creature_family.dart';
import 'package:flutter_test/flutter_test.dart';

/// `codice_v2.md` §1–§2 y §5.
void main() {
  final live = [
    for (final s in codexSpecies)
      if (s.implemented) s,
  ];

  group('Tareas por especie (§1)', () {
    test('de 3 a 5 tareas, en el orden de §1, sin repetir', () {
      for (final s in live) {
        final ts = CodexResearch.tasksOf(s);
        expect(ts.length, inInclusiveRange(3, 5), reason: s.name);
        expect(ts.take(3), [
          CodexTask.sight,
          CodexTask.favorite,
          CodexTask.bond,
        ], reason: s.name);
        expect(ts.toSet().length, ts.length, reason: s.name);
        for (var i = 1; i < ts.length; i++) {
          expect(ts[i].index, greaterThan(ts[i - 1].index), reason: s.name);
        }
        expect(ts.contains(CodexTask.ride), s.rideable, reason: s.name);
      }
    });

    test('las mismas siempre y nada para los legendarios', () {
      final s = live.first;
      expect(CodexResearch.tasksOf(s), same(CodexResearch.tasksOf(s)));
      for (var n = codexSpecies.length + 1; n <= Codex.total; n++) {
        final l = speciesByNumber(n);
        if (l != null) expect(CodexResearch.tasksOf(l), isEmpty);
      }
    });

    test('verla cuenta según su hora o su hábitat', () {
      for (final s in live) {
        switch (CodexResearch.sightOf(s)) {
          case SightKind.night:
            expect(
              CodexResearch.sightCounts(s, habitat: null, nightness: 1),
              isTrue,
            );
            expect(
              CodexResearch.sightCounts(s, habitat: null, nightness: 0),
              isFalse,
            );
          case SightKind.dusk:
            expect(
              CodexResearch.sightCounts(s, habitat: null, nightness: 0.5),
              isTrue,
            );
          case SightKind.habitat:
            if (s.habitats.isEmpty) continue;
            expect(
              CodexResearch.sightCounts(
                s,
                habitat: s.habitats.first,
                nightness: 0,
              ),
              isTrue,
            );
            expect(
              CodexResearch.sightCounts(s, habitat: null, nightness: 0),
              isFalse,
            );
        }
      }
    });

    test('cumplir suma un punto una vez y marca la página vista', () {
      final c = Codex();
      final s = live.first;
      final d = c.completeTask(s.number, CodexTask.favorite);
      expect(d, isNotNull);
      expect(c.points, 1);
      expect(c.levelOf(s.number), CodexLevel.seen);
      expect(c.completeTask(s.number, CodexTask.favorite), isNull);
      expect(c.points, 1);
    });

    test('una tarea que la especie no tiene no cuenta', () {
      final s = live.firstWhere((s) => !s.rideable);
      final c = Codex();
      if (!CodexResearch.tasksOf(s).contains(CodexTask.ride)) {
        expect(c.completeTask(s.number, CodexTask.ride), isNull);
        expect(c.points, 0);
      }
    });

    test('estudiada con todas sus tareas', () {
      final c = Codex();
      final s = live.first;
      final ts = CodexResearch.tasksOf(s);
      TaskDone? last;
      for (final t in ts) {
        expect(c.studied(s.number), isFalse);
        last = c.completeTask(s.number, t);
      }
      expect(last!.studied, isTrue);
      expect(c.studied(s.number), isTrue);
      expect(c.studiedCount, 1);
      expect(c.points, ts.length);
    });
  });

  group('Hitos (§2)', () {
    test('se cobran una vez, en orden, al cruzar el umbral', () {
      final c = Codex();
      final got = <ResearchReward>[];
      for (final s in live) {
        for (final t in CodexResearch.tasksOf(s)) {
          final d = c.completeTask(s.number, t)!;
          for (final m in d.milestones) {
            expect(c.points, greaterThanOrEqualTo(m.points));
            got.add(m.reward);
          }
        }
      }
      expect(got, [for (final m in CodexResearch.milestones) m.reward]);
      expect(c.claimDue(), isEmpty);
    });

    test('todos se pueden conseguir', () {
      expect(
        CodexResearch.totalTasks,
        greaterThanOrEqualTo(CodexResearch.milestones.last.points),
      );
    });

    test('una partida de antes cobra lo que le falta al cargar', () {
      final c = Codex();
      var n = 0;
      for (final s in live) {
        for (final t in CodexResearch.tasksOf(s)) {
          if (n++ >= 25) break;
          c.completeTask(s.number, t);
        }
      }
      c.claimed.clear();
      final back = Codex.fromJson(
        (jsonDecode(jsonEncode(c.toJson())) as Map).cast<String, Object?>(),
      );
      expect(back.claimDue().map((m) => m.points), [5, 20]);
      expect(back.hasReward(ResearchReward.amuletRecipes), isTrue);
      expect(back.hasReward(ResearchReward.rareCoat), isFalse);
    });

    // Nada supone que tienes ave (dueño, 2026-12-14).
    test('ningún premio es solo para el ave', () {
      for (final m in CodexResearch.milestones) {
        final label = CodexResearch.rewardLabel(m.reward).toLowerCase();
        expect(label, isNot(contains(' ave')), reason: label);
        expect(label, isNot(contains('pluma')), reason: label);
      }
    });

    test('próximo hito', () {
      expect(CodexResearch.next({})!.points, 5);
      expect(CodexResearch.next({5, 20})!.reward, ResearchReward.rareCoat);
      expect(
        CodexResearch.next({
          for (final m in CodexResearch.milestones) m.points,
        }),
        isNull,
      );
    });
  });

  group('Guardado (§5)', () {
    test('ida y vuelta con t y h', () {
      final c = Codex();
      final s = live[3];
      c.completeTask(s.number, CodexTask.sight);
      c.completeTask(s.number, CodexTask.bond);
      c.claimed.add(5);
      final j = jsonDecode(jsonEncode(c.toJson())) as Map<String, Object?>;
      expect(j['h'], [5]);
      final back = Codex.fromJson(j);
      expect(back.entry(s.number).done(CodexTask.sight), isTrue);
      expect(back.entry(s.number).done(CodexTask.bond), isTrue);
      expect(back.entry(s.number).done(CodexTask.favorite), isFalse);
      expect(back.claimed, {5});
      expect(back.points, 2);
    });

    test('el JSON viejo carga sin tareas ni hitos', () {
      final back = Codex.fromJson({
        'v': 1,
        'e': {
          '${live.first.number}': {'l': 3, 'd': 0, 'f': true, 'b': 1},
        },
      });
      expect(back.levelOf(live.first.number), CodexLevel.bonded);
      expect(back.points, 0);
      expect(back.claimed, isEmpty);
    });

    test('una partida de antes: lo vinculado ya cumple «vincularla»', () {
      final c = Codex()..markBonded(live.first.number);
      c.backfill();
      expect(c.entry(live.first.number).done(CodexTask.bond), isTrue);
      expect(c.points, 1);
      expect(c.claimed, isEmpty);
    });

    test('pelaje raro: se pone, se quita y se guarda (§2, §5)', () {
      final s = live.firstWhere((s) => s.rarePalette == null);
      var seed = 1;
      while (CreatureGenome(s, seed).rare) {
        seed++;
      }
      final c = Companion(genome: CreatureGenome(s, seed), name: s.name);
      final plain = c.genome.palette.base;
      c.coat = true;
      expect(c.genome.rare, isFalse);
      expect(c.genome.palette.base, isNot(plain));
      final back = Companion.fromJson(
        (jsonDecode(jsonEncode(c.toJson())) as Map).cast<String, Object?>(),
      );
      expect(back.coat, isTrue);
      expect(back.genome.size, c.genome.size);
      back.coat = false;
      expect(back.genome.palette.base, plain);
      expect(back.toJson().containsKey('p'), isFalse);
    });
  });
}
