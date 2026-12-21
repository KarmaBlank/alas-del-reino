import 'dart:math' as math;

import 'package:alas_del_reino/features/resources/domain/chopping.dart';
import 'package:alas_del_reino/features/resources/domain/resource_nodes.dart';
import 'package:alas_del_reino/features/resources/domain/world_authority.dart';
import 'package:alas_del_reino/features/resources/domain/world_changes.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:vector_math/vector_math.dart';

/// La limpieza (`rendimiento.md` §9.6): troncos y sueltos sin tocar se
/// funden y se borran a los 2 min; el estado curado se poda de la memoria.
void main() {
  const r0 = 12500.0;
  const after = WorldChanges.expireAfter;

  /// Tala un árbol a la hora [t0] (golpes cada 0,5 s) y devuelve el mundo,
  /// su autoridad y la hora a la que cayó.
  (WorldChanges, WorldAuthority, double) fell(double t0) {
    final w = WorldChanges();
    final a = WorldAuthority(w);
    final dir = Vector3(0, 1, 0);
    final n = ResourceNode(
      id: 9,
      kind: NodeKind.tree,
      base: dir * r0,
      up: dir,
      height: 5.4,
      trunkRadius: 0.16,
    );
    var t = t0;
    for (var k = 0; k < 30 && w.logs.isEmpty; k++) {
      t = t0 + k * 0.5;
      for (final c in a.handle({
        'k': 'golpe',
        'n': n.id,
        'a': math.pi,
        'd': 1.0,
        'y': 0.3,
        'node': nodeJson(n),
        'j': 'yo',
      }, t)) {
        w.apply(c, me: 'yo');
      }
    }
    expect(w.logs, isNotEmpty, reason: 'el árbol no cayó');
    return (w, a, t);
  }

  void run(WorldChanges w, WorldAuthority a, Map<String, Object?> req,
      double now) {
    for (final c in a.handle({...req, 'j': 'yo'}, now)) {
      w.apply(c, me: 'yo');
    }
  }

  test('el tronco y la copa caídos vencen a los 2 min, no antes', () {
    final (w, a, t) = fell(10);
    expect(w.drops, isNotEmpty, reason: 'la copa suelta su botín');
    run(w, a, {'k': 'vencer'}, t + after - 1);
    expect(w.logs, isNotEmpty);
    expect(w.drops, isNotEmpty);
    run(w, a, {'k': 'vencer'}, t + after + 0.1);
    expect(w.logs, isEmpty);
    expect(w.drops, isEmpty);
  });

  test('un hachazo al tronco le da otros 2 min', () {
    final (w, a, t) = fell(10);
    final log = w.logs.values.first;
    run(w, a, {'k': 'golpeTronco', 'l': log.id, 'a': 0.0, 'd': 1.0},
        t + 100);
    run(w, a, {'k': 'vencer'}, t + after + 1);
    expect(w.logs.containsKey(log.id), isTrue);
    run(w, a, {'k': 'vencer'}, t + 100 + after + 0.1);
    expect(w.logs.containsKey(log.id), isFalse);
  });

  test('empujarlo también cuenta como tocarlo', () {
    final (w, a, t) = fell(10);
    final log = w.logs.values.first;
    run(w, a, {
      'k': 'tronco',
      'l': log.id,
      'c': [log.center.x, log.center.y, log.center.z],
      'x': [log.axis.x, log.axis.y, log.axis.z],
    }, t + 90);
    expect(w.expiredLogs(t + after + 1), isEmpty);
  });

  test('el fundido: entero hasta 1,5 s antes, 0 al vencer, suave', () {
    const t = 50.0;
    expect(WorldChanges.fadeOf(t, t), 1);
    expect(WorldChanges.fadeOf(t, t + after - WorldChanges.expireFade), 1);
    expect(WorldChanges.fadeOf(t, t + after), 0);
    final mid = WorldChanges.fadeOf(t, t + after - WorldChanges.expireFade / 2);
    expect(mid, closeTo(0.5, 1e-9));
    var last = 1.0;
    for (var s = 0.0; s <= WorldChanges.expireFade; s += 0.1) {
      final k = WorldChanges.fadeOf(
          t, t + after - WorldChanges.expireFade + s);
      expect(k, lessThanOrEqualTo(last));
      last = k;
    }
  });

  test('sin troncos ni sueltos vencidos, vencer no emite nada', () {
    final (w, a, t) = fell(10);
    expect(a.handle({'k': 'vencer', 'j': 'yo'}, t + 5), isEmpty);
  });

  test('guardado: la hora del toque viaja; lo viejo cuenta desde la carga',
      () {
    final (w, _, t) = fell(10);
    final saved = w.toJson(t + 30);
    final back = WorldChanges()..loadJson({...saved, 'edad': t + 30});
    expect(back.logs.values.first.touched, closeTo(t, 1e-9));
    expect(back.drops.values.first.touched, closeTo(t, 1e-9));
    // Un guardado de antes de §9.6 (sin `v`).
    final old = {
      ...saved,
      'troncos': [
        for (final l in saved['troncos'] as List)
          {...(l as Map)}..remove('v'),
      ],
      'sueltos': [
        for (final d in saved['sueltos'] as List)
          {...(d as Map)}..remove('v'),
      ],
      'edad': 5000.0,
    };
    final legacy = WorldChanges()..loadJson(old);
    expect(legacy.logs.values.first.touched, 5000);
    expect(legacy.expiredLogs(5000 + after - 1), isEmpty);
    expect(legacy.expiredLogs(5000 + after), isNotEmpty);
  });

  test('podar quita lo que ya rebrotó y deja lo que no', () {
    final (w, _, t) = fell(10);
    const now = ChopTuning.smallRegrow + 10;
    w.berries[1] = 0;
    w.berries[2] = now - 1;
    w.taken[3] = 0;
    // El árbol talado sigue (tocón) hasta que vuelve a crecer.
    expect(w.felled, isNotEmpty);
    w.prune(now);
    expect(w.berries.keys, [2]);
    expect(w.taken, isEmpty);
    expect(w.felled, isNotEmpty, reason: 'todavía no volvió a crecer');
    expect(ChopTuning.grownAt, greaterThan(now - t));
    w.prune(t + ChopTuning.grownAt + 1);
    expect(w.felled, isEmpty);
    // Lo podado es justo lo que el guardado ya salteaba.
    final saved = w.toJson(t + ChopTuning.grownAt + 1);
    expect((saved['talados'] as Map), isEmpty);
  });
}
