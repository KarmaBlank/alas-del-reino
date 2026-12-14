import 'package:alas_del_reino/features/creatures/domain/codex.dart';
import 'package:alas_del_reino/features/creatures/domain/codex_hints.dart';
import 'package:alas_del_reino/features/creatures/domain/codex_research.dart';
import 'package:alas_del_reino/features/creatures/domain/creature_family.dart';
import 'package:alas_del_reino/features/villages/domain/culture.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:vector_math/vector_math.dart';

/// `codice_v2.md` §3.
void main() {
  const radius = 12500.0;
  // En el ecuador, mirando +X: el norte es +Y.
  final me = Vector3(radius, 0, 0);
  // Un mundo de prueba: pantano al norte, bosque en el resto.
  Habitat? world(Vector3 p) => p.y > 300 ? Habitat.wetland : Habitat.forest;
  CultureId? noCulture(Vector3 p) => null;

  test('rumbos: el norte es +Y y la distancia se respeta', () {
    final n = CodexHints.toward(me, 900, 0);
    expect(n.y, greaterThan(800));
    expect(n.length, closeTo(radius, 0.01));
    expect(CodexHints.bearingName(me, n), 'al norte');
    final e = CodexHints.toward(me, 900, 2);
    expect(CodexHints.bearingName(me, e), 'al este');
    expect(
      CodexHints.bearingName(me, CodexHints.toward(me, 900, 5)),
      'al suroeste',
    );
  });

  test('especie sin ver: apunta al hábitat donde falta alguna', () {
    final c = Codex();
    // Todo lo del bosque ya visto: la que falta vive en el pantano.
    for (final s in codexSpecies) {
      if (s.habitats.contains(Habitat.forest)) c.markSeen(s.number);
    }
    final h = CodexHints.unseenSpecies(
      me: me,
      codex: c,
      habitatAt: world,
      cultureAt: noCulture,
    );
    expect(h, isNotNull);
    expect(h!.kind, HintKind.species);
    expect(h.text, contains(Codex.habitatLabel(Habitat.wetland)));
    expect(h.text, contains('al norte'));
    expect(h.at!.y, greaterThan(300));
  });

  test('sin nada por ver no hay pista de especie', () {
    final c = Codex();
    for (final s in codexSpecies) {
      c.markSeen(s.number);
    }
    expect(
      CodexHints.unseenSpecies(
        me: me,
        codex: c,
        habitatAt: world,
        cultureAt: noCulture,
      ),
      isNull,
    );
  });

  test('tarea: la de tus criaturas primero, la más fácil', () {
    final s = codexSpecies.firstWhere((s) => s.implemented && s.rideable);
    final c = Codex()..markBonded(s.number);
    c.completeTask(s.number, CodexTask.bond);
    final t = CodexHints.pendingTasks(me: me, codex: c, mine: [s.number]);
    expect(
      t.single.text,
      '${s.name}: ${CodexResearch.label(s, CodexTask.favorite).toLowerCase()}',
    );
    c.completeTask(s.number, CodexTask.favorite);
    final t2 = CodexHints.pendingTasks(me: me, codex: c, mine: [s.number]);
    expect(t2.single.text, contains('montarla'));
  });

  test('tarea: de las vistas, la que viste más cerca', () {
    final live = [
      for (final s in codexSpecies)
        if (s.implemented) s,
    ];
    final c = Codex()
      ..markSeen(live[0].number, at: [0, radius, 0])
      ..markSeen(live[1].number, at: [radius, 10, 0]);
    final t = CodexHints.pendingTasks(me: me, codex: c, mine: const []);
    expect(t.single.text, startsWith(live[1].name));
  });

  test('3 pistas, sin repetir; el legendario solo con su hito', () {
    final live = [
      for (final s in codexSpecies)
        if (s.implemented) s,
    ];
    final c = Codex();
    for (final s in live.take(4)) {
      c.markSeen(s.number, at: [radius, 0, 0]);
    }
    final places = [(text: 'Un santuario dormido', at: Vector3(0, radius, 0))];
    final legends = [(text: 'Un legendario vive', at: Vector3(0, -radius, 0))];
    List<CodexHint> pick() => CodexHints.pick(
      me: me,
      codex: c,
      mine: const [],
      habitatAt: world,
      cultureAt: noCulture,
      places: places,
      legends: legends,
    );
    final a = pick();
    expect(a.length, 3);
    expect(a.toSet().length, 3);
    expect(a.map((h) => h.kind), isNot(contains(HintKind.legend)));
    expect(a.map((h) => h.kind), contains(HintKind.place));
    expect(pick(), a, reason: 'determinista');
    c.claimed.add(130);
    final b = pick();
    expect(b.map((h) => h.kind), contains(HintKind.legend));
    expect(b.length, 3);
  });
}
