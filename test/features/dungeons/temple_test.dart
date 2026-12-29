import 'dart:math' as math;

import 'package:alas_del_reino/features/building/domain/pieces.dart';
import 'package:alas_del_reino/features/dungeons/data/temple_site.dart';
import 'package:alas_del_reino/features/dungeons/domain/dungeon_field.dart';
import 'package:alas_del_reino/features/dungeons/domain/temple_maze.dart';
import 'package:alas_del_reino/features/dungeons/domain/temple_plan.dart';
import 'package:alas_del_reino/features/dungeons/domain/temple_state.dart';
import 'package:alas_del_reino/features/planet/domain/worldgen/atlas_builder.dart';
import 'package:alas_del_reino/features/planet/domain/planet_config.dart';
import 'package:alas_del_reino/features/planet/domain/terrain_sampler.dart';
import 'package:alas_del_reino/features/villages/data/folk_records.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:vector_math/vector_math.dart';

/// El templo (`mazmorras.md`).
void main() {
  test('todas sus piezas existen y cada sala cabe en una obra', () {
    for (final r in TempleRoom.values) {
      final ps = TemplePlan.room(r);
      expect(ps.length, lessThan(2000), reason: '$r ${ps.length}');
      for (final p in ps) {
        expect(Pieces.of(p.type), isNotNull, reason: p.type);
      }
    }
  });

  test('el foso se cruza a saltos: ningún paso de más de 1,5 u', () {
    const c = TemplePlan.c;
    double top((int, int) a, (int, int) b) => math.sqrt(
        math.pow((a.$1 - b.$1) * c, 2) + math.pow((a.$2 - b.$2) * c, 2));
    var prev = (6, 0);
    for (final p in TemplePlan.pillars) {
      expect(top(prev, p), lessThanOrEqualTo(1.6), reason: '$prev → $p');
      prev = p;
    }
    expect(TempleRoom.foso.depth - 1 - prev.$2, lessThanOrEqualTo(2));
  });

  test('las galerías siempre tienen salida y un rincón a oscuras', () {
    var longest = 0, same = 0;
    List<(int, int)>? last;
    for (var seed = 0; seed < 400; seed++) {
      final m = TempleMaze(seed);
      expect(m.path.first, (TempleMaze.door, 0));
      expect(m.path.last, (TempleMaze.door, TempleMaze.size - 1));
      for (var i = 1; i < m.path.length; i++) {
        final a = m.path[i - 1], b = m.path[i];
        expect(m.open(a.$1, a.$2, b.$1, b.$2), isTrue);
      }
      expect(m.path.contains(m.nook), isFalse, reason: '$seed');
      expect(m.torches, isNotEmpty);
      longest = math.max(longest, m.path.length);
      if (last != null && '$last' == '${m.path}') same++;
      last = m.path;
    }
    // ignore: avoid_print
    print('galerías: el camino más largo, $longest tramos de 1,4 u');
    expect(same, lessThan(8));
  });

  test('buscar un templo en pasos da lo mismo que de una vez', () {
    const r = 12500.0;
    // Un suelo barato con lomas: solo importa que las cuentas coincidan.
    double g(Vector3 d) =>
        r + 6 + 5 * math.sin(d.x * 70) * math.cos(d.z * 60 + d.y * 40);
    DungeonField field() => DungeonField(seed: 7, seaRadius: r, ground: g);
    final whole = field(), steps = field();
    var found = 0, longest = 0;
    for (final (x, y, z) in whole.cellsNear(Vector3(0, r, 0), 6000)) {
      final a = whole.at(x, y, z);
      var n = 0;
      for (final _ in steps.search(x, y, z)) {
        n++;
        expect(steps.known(x, y, z), isFalse);
      }
      longest = math.max(longest, n);
      expect(steps.known(x, y, z), isTrue);
      final b = steps.at(x, y, z);
      expect(b?.center, a?.center);
      expect((b?.yaw, b?.floor, b?.steps, b?.skirt),
          (a?.yaw, a?.floor, a?.steps, a?.skirt));
      if (a != null) found++;
    }
    expect(found, greaterThan(0));
    expect(longest, greaterThan(20));
  });

  test('las losas abren con lo suyo, en cualquier orden', () {
    final s = TempleState();
    expect(s.open(TempleRoom.guardia), isFalse);
    expect(s.open(TempleRoom.fuego), isFalse);
    for (final i in [3, 0, 2]) {
      expect(s.light(i), isTrue);
    }
    expect(s.light(0), isFalse);
    expect(s.open(TempleRoom.fuego), isFalse);
    s.light(1);
    expect(s.open(TempleRoom.fuego), isTrue);
    expect(s.light(9), isFalse);
    s.guardsDown = true;
    expect(s.open(TempleRoom.guardia), isTrue);
    expect(s.open(TempleRoom.tesoro), isFalse);
    expect(TempleState(cleared: true).open(TempleRoom.tesoro), isTrue);
  });

  for (final seed in [42, 7, 1234]) {
    test('semilla $seed: hay de sobra, y se pisa desde afuera', () {
      final bare = PlanetConfig(seed: seed);
      final t = TerrainSampler(PlanetConfig(seed: seed, atlas: AtlasBuilder.build(bare)));
      final g = dungeonGround(t);
      final f = DungeonField(
          seed: seed, seaRadius: t.config.radius, ground: g);
      final w = Stopwatch()..start();
      final all = f.near(Vector3(0, 0, 0), 40000);
      // ignore: avoid_print
      print('semilla $seed: ${all.length} templos, '
          '${w.elapsedMilliseconds} ms, escalones '
          '${all.map((s) => s.steps).reduce(math.max)} máx.');
      expect(all.length, greaterThan(40));
      for (final s in all.take(12)) {
        final site = TempleSite(s, t.config.radius);
        // Ida y vuelta del marco.
        final p = site.local(site.world(TemplePlan.chest));
        expect(p.x, closeTo(TemplePlan.chest.x, 1e-2));
        expect(p.z, closeTo(TemplePlan.chest.z, 1e-2));
        // En seco, también al pie de la escalinata.
        for (final z in [-5.0, 0.0, TemplePlan.halfDepth * 2]) {
          expect(g(site.world((x: TemplePlan.halfWidth, z: z, h: 0)).normalized()),
              greaterThan(t.config.radius));
        }
        // El suelo no asoma dentro y las salas calzan entre sí.
        for (final r in TempleRoom.values) {
          final m = site.world(TemplePlan.middle(r));
          expect(g(m.normalized()),
              lessThan(m.length - TemplePlan.podium * TemplePlan.l));
          final b = FolkBuilt(site.village, r.index,
              site.village.plans[r.index], t.config.radius);
          final l = b.base.frame.toLocal(m);
          expect(l.x, closeTo(0, 0.02));
          expect(l.z, closeTo(0, 0.02));
          expect(b.over(m), isTrue);
        }
      }
    });
  }
}
