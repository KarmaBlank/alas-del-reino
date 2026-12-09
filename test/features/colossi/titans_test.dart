import 'dart:math' as math;

import 'package:alas_del_reino/features/building/data/piece_records.dart';
import 'package:alas_del_reino/features/building/domain/build_authority.dart';
import 'package:alas_del_reino/features/building/domain/build_state.dart';
import 'package:alas_del_reino/features/building/domain/pieces.dart';
import 'package:alas_del_reino/features/colossi/data/colossus_plan_worker.dart';
import 'package:alas_del_reino/features/colossi/data/titan_stone_mesh.dart';
import 'package:alas_del_reino/features/colossi/domain/colossus_collider.dart';
import 'package:alas_del_reino/features/colossi/domain/colossus_kinds.dart';
import 'package:alas_del_reino/features/colossi/domain/colossus_pathfinder.dart';
import 'package:alas_del_reino/features/colossi/domain/colossus_plan.dart';
import 'package:alas_del_reino/features/colossi/domain/colossus_walker.dart';
import 'package:alas_del_reino/features/colossi/domain/protected_zones.dart';
import 'package:alas_del_reino/features/colossi/domain/terrain_cost_map.dart';
import 'package:alas_del_reino/features/colossi/domain/titan_bond.dart';
import 'package:alas_del_reino/features/planet/domain/worldgen/atlas_builder.dart';
import 'package:alas_del_reino/features/planet/domain/planet_config.dart';
import 'package:alas_del_reino/features/planet/domain/terrain_sampler.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:vector_math/vector_math.dart';

const _r = 12500.0;

/// Una ruta larga por el ecuador.
ColossusRoute _route() => ColossusRoute([
  for (var i = 0; i <= 80; i++)
    Vector3(math.cos(i * 0.004), 0, math.sin(i * 0.004)),
], _r);

double _ground(Vector3 d) => _r + 3 * math.sin(d.x * 900);

void main() {
  group('Parar (colosales.md §11.4)', () {
    test('frena, se para al fin de un paso y sin pata en el aire', () {
      final w = ColossusWalker(_route(), _ground, scale: 1.25);
      for (var i = 0; i < 30 * 40; i++) {
        w.update(ColossusWalker.step);
      }
      expect(w.currentSpeed, greaterThan(2.5));
      w.hold = true;
      var t = 0.0;
      while (!w.stopped && t < 120) {
        w.update(ColossusWalker.step);
        t += ColossusWalker.step;
      }
      expect(w.stopped, isTrue);
      expect(t, lessThan(60));
      final q = ColossusWalker.stride * 1.25 / 4;
      final rest = w.travel / q - (w.travel / q).roundToDouble();
      expect(rest.abs(), lessThan(1e-6));
      // Ningún pie sobre el suelo (a lo sumo el que recién sale, a ras).
      for (var k = 0; k < 4; k++) {
        final f = w.foot(k);
        expect(f.length - _ground(f.normalized()), lessThan(0.1));
      }
      final before = w.distance;
      for (var i = 0; i < 30 * 10; i++) {
        w.update(ColossusWalker.step);
      }
      expect(w.distance, before);
      // Seguir: arranca de nuevo.
      w.hold = false;
      for (var i = 0; i < 30 * 20; i++) {
        w.update(ColossusWalker.step);
      }
      expect(w.distance, greaterThan(before + 10));
    });

    test('al doble lejos de la vista (pace)', () {
      final w = ColossusWalker(_route(), _ground)..pace = 2;
      for (var i = 0; i < 30 * 60; i++) {
        w.update(ColossusWalker.step);
      }
      expect(w.currentSpeed, greaterThan(5));
    });
  });

  group('La calma y el estado (colosales.md §11.2, §11.5)', () {
    test('8 s junto a la piedra doma; alejarse la corta', () {
      final rite = TitanRite(ColossusKind.tortuga);
      var last = RiteStep.calming;
      for (var i = 0; i < 30 * 7; i++) {
        last = rite.step(1 / 30, 1.5, onDeck: true);
      }
      expect(last, RiteStep.calming);
      for (var i = 0; i < 40 && last == RiteStep.calming; i++) {
        last = rite.step(1 / 30, 3.5, onDeck: true);
      }
      expect(last, RiteStep.done);
      final other = TitanRite(ColossusKind.escarcha);
      expect(other.step(0.1, 5, onDeck: true), RiteStep.broken);
      expect(other.step(0.1, 1, onDeck: false), RiteStep.broken);
    });

    test('JSON de ida y vuelta', () {
      final book = TitanBook();
      book['escarcha@3']
        ..seen = true
        ..tamed = true
        ..order = TitanOrder.ir
        ..paused = true
        ..target = Vector3(0, 1, 0)
        ..at = Vector3(1, 0, 0)
        ..heading = Vector3(0, 0, 1);
      final back = TitanBook.fromJson(book.toJson());
      final b = back['escarcha@3'];
      expect(b.seen && b.tamed && b.paused, isTrue);
      expect(b.order, TitanOrder.ir);
      expect(b.holds, isTrue);
      expect(b.target, Vector3(0, 1, 0));
      expect(b.at, Vector3(1, 0, 0));
      expect(b.heading, Vector3(0, 0, 1));
      expect(back['tortuga'].tamed, isFalse);
      expect(back['escarcha@4'].seen, isFalse);
      expect(TitanBook.fromJson('basura')['arboleda@1'].seen, false);
      // La especie sale del id (§12.1).
      expect(TitanIds.kindOf('isla@100'), ColossusKind.isla);
      expect(TitanIds.kindOf('tortuga'), ColossusKind.tortuga);
      expect(TitanIds.kindOf('nadie@3'), isNull);
    });

    test('ir hacia donde miras: 2,5 km por la superficie', () {
      final from = Vector3(0, 1, 0);
      final t = TitanCourse.aimTarget(from, Vector3(1, 0.3, 0), _r)!;
      expect(TitanCourse.arc(from, t, _r), closeTo(2500, 1));
      expect(t.x, greaterThan(0));
      expect(TitanCourse.aimTarget(from, Vector3(0, 1, 0), _r), isNull);
    });
  });

  group('Plazas y obra del lomo (colosales.md §11.3)', () {
    test('todos tienen plaza plana; solo la tortuga lleva pueblo', () {
      for (final k in ColossusKind.values) {
        // Plana y ancha: ≥ 35 u de radio a lo ancho (§11.3, §12.2).
        expect(k.shellW * k.plaza * k.scale, greaterThanOrEqualTo(35));
        expect(k.hasTown, k == ColossusKind.tortuga);
        final col = ColossusCollider(k);
        final s = k.scale;
        final h0 = col.deckHeight(0, 0)!;
        for (final (x, z) in [
          (k.shellW * k.plaza * 0.9 * s, 0.0),
          (0.0, k.shellL * k.plaza * 0.9 * s),
          (0.0, -k.shellL * k.plaza * 0.9 * s),
        ]) {
          expect(col.deckHeight(x, z), closeTo(h0, 1e-6));
        }
        // La piedra y la obra caen en lo plano.
        expect(k.onPlaza(k.stone.x, k.stone.z), isTrue);
        expect(k.onPlaza(k.baseCenter.x, k.baseCenter.z), isTrue);
      }
    });

    test('la guarda: fuera del claro, junto al pueblo y a la piedra', () {
      final t = ColossusKind.tortuga;
      final c = t.baseCenter;
      String? at(double bx, double bz) =>
          TitanDeck.guard(t.name, bx - c.x, bz - c.z);
      expect(at(0, c.z), isNull);
      expect(at(0, 4), 'Muy cerca del pueblo del lomo');
      expect(at(t.stone.x + 1, t.stone.z), 'Muy cerca de la piedra del lomo');
      expect(at(t.shellW * t.scale * 0.8, 0), 'Fuera del claro del lomo');
      // En la Arboleda el centro sí se puede (sin pueblo).
      expect(TitanDeck.guard(ColossusKind.arboleda.name, 0, 0), isNull);
      expect(TitanDeck.guard('nadie', 0, 0), isNull);
      // Por id: la guarda reconoce la especie (§12.7).
      expect(TitanDeck.guard('manta@201', 500, 0), isNotNull);
      expect(TitanDeck.guard('manta@201', 0, 0), isNull);
    });

    test('la piedra: malla chica, cerrada hacia afuera', () {
      final m = TitanStoneMesh.build();
      expect(m.stone.triangleCount, inInclusiveRange(30, 60));
      expect(m.runes.triangleCount, 6);
      final p = m.stone.positions, n = m.stone.normals;
      for (var i = 0; i < p.length; i += 9) {
        // El centro del triángulo y su normal apuntan hacia afuera del eje.
        final cx = (p[i] + p[i + 3] + p[i + 6]) / 3;
        final cz = (p[i + 2] + p[i + 5] + p[i + 8]) / 3;
        expect(cx * n[i] + cz * n[i + 2], greaterThan(-1e-4));
      }
    });

    test('la obra que viaja sigue la pose y sus choques también', () {
      final kind = ColossusKind.tortuga;
      ColossusPose pose(double yaw, Vector3 at) {
        final up = at.normalized();
        final ref = Vector3(math.cos(yaw), 0, math.sin(yaw));
        final fwd = (ref - up * ref.dot(up))..normalize();
        return ColossusPose(at, up.cross(fwd)..normalize(), up, fwd);
      }

      final a = pose(0.3, Vector3(0.2, 1, 0.1).normalized() * _r);
      Vector3 center(ColossusPose p) =>
          p.toWorld(kind.baseCenter..y += ColossusCollider.skin);
      final state = BuildState();
      final auth = BuildAuthority(state, campfireAt: (_) => null);
      List<double> j(Vector3 v) => [v.x, v.y, v.z];
      final changes = auth.handle({
        'k': 'fundar_lomo',
        'lomo': kind.name,
        'nombre': TitanDeck.baseName(kind),
        'c': j(center(a)),
        'u': j(a.up),
        'e': j(a.right),
        'j': 'yo',
      }, 0);
      for (final c in changes) {
        state.apply(c);
      }
      final b = state.bases.values.single;
      expect(b.carrier, kind.name);
      // Una sola por titán.
      expect(
        auth.handle({
          'k': 'fundar_lomo',
          'lomo': kind.name,
          'c': j(center(a)),
          'u': j(a.up),
          'e': j(a.right),
        }, 0),
        isEmpty,
      );
      // Un poste en (2, 3) de la obra.
      final rec = PieceRecord(
        id: 99,
        base: b.id,
        type: Pieces.all.first.id,
        x: 2,
        z: 3,
        h: 0,
        yaw: 0.4,
        author: 'yo',
        born: 0,
      );
      state.pieces[99] = rec;
      final w0 = b.frame.toWorld(2, 3);
      final body = a.toLocal(w0);
      // Camina y gira: la pieza queda en el mismo lugar del cuerpo.
      final bp = pose(1.1, Vector3(0.25, 1, 0.05).normalized() * _r);
      b.frame.moveTo(center(bp), bp.up, bp.right);
      final w1 = b.frame.toWorld(2, 3);
      expect((bp.toLocal(w1) - body).length, lessThan(1e-2));
      // Los choques armados en el marco local y pasados al mundo son los
      // mismos que armados en el mundo.
      final local = BuildBase(
        b.id,
        Vector3.zero(),
        Vector3(0, 1, 0),
        '',
        carrier: kind.name,
        east: Vector3(1, 0, 0),
      );
      final moved = PieceRecords.carrySolids(
        PieceRecords.solids(local, [rec]),
        b.frame,
      );
      final direct = PieceRecords.solids(b, [rec]);
      expect(moved.length, direct.length);
      for (var i = 0; i < moved.length; i++) {
        expect(moved[i], closeTo(direct[i], 2e-2));
      }
      // JSON: vuelve con su titán y su eje x.
      final again = BuildState()..loadJson(state.toJson());
      final b2 = again.bases[b.id]!;
      expect(b2.carrier, kind.name);
      expect((b2.frame.east - b.frame.east).length, lessThan(1e-4));
      // Vacía no se borra: quitar la única pieza deja la obra.
      final out = auth.handle({'k': 'desarmar', 'i': 99, 'j': 'yo'}, 1);
      for (final c in out) {
        state.apply(c);
      }
      expect(state.bases.containsKey(b.id), isTrue);
    });
  });

  group('Los tres caminan y se ven pronto (colosales.md §11.1)', () {
    late TerrainCostMap map;
    late int home;

    setUpAll(() {
      var config = const PlanetConfig(seed: 42);
      final atlas = AtlasBuilder.build(config);
      config = config.withAtlas(atlas);
      map = TerrainCostMap.build(
        config,
        zones: ProtectedZones.fromAtlas(atlas),
      );
      final s = TerrainSampler.startDirection.normalized();
      home = map.continents[map.cellOf(s.x, s.y, s.z)];
    });

    void expectPlanet(TerrainCostMap m, int seed, int h) {
      final lands = ColossusPlan.lands(m, seed, h);
      final seas = ColossusPlan.seas(m, seed);
      final skies = ColossusPlan.skies(seed, m.planetRadius);
      // ignore: avoid_print
      print(
        'semilla $seed: ${m.corridors.length} corredores · '
        '${[for (final t in [...lands, ...seas, ...skies]) '${t.id} ${t.route.length.round()} u']}',
      );
      // Uno por continente con corredor, salvo el de la tortuga (§12.1).
      final others = {...m.corridors.keys}..remove(h);
      expect(lands.length, greaterThanOrEqualTo(others.length - 1));
      expect(lands.length, lessThanOrEqualTo(others.length));
      for (final t in lands) {
        expect(t.kind.realm, TitanRealm.tierra);
        final p = t.route.points.first;
        expect(m.continents[m.cellOf(p.x, p.y, p.z)], isNot(h));
      }
      expect(seas.length, ColossusPlan.seaCount);
      for (final t in seas) {
        expect(t.kind.realm, TitanRealm.mar);
        for (final p in t.route.points) {
          expect(m.standable(m.cellOf(p.x, p.y, p.z), ColossusGait.ocean),
              isTrue);
        }
      }
      for (var i = 0; i < seas.length; i++) {
        for (var j = i + 1; j < seas.length; j++) {
          final a = seas[i].route.points.first, b = seas[j].route.points.first;
          expect(TitanCourse.arc(a, b, m.planetRadius), greaterThan(3000));
        }
      }
      expect(skies.length, ColossusPlan.skyCount);
      expect({for (final t in skies) t.kind}.length, 2);
      final ids = [for (final t in [...lands, ...seas, ...skies]) t.id];
      expect(ids.toSet().length, ids.length);
    }

    test('en todo el planeta: tierra por continente, mar y cielo', () {
      expectPlanet(map, 42, home);
      // Mismo planeta, mismos titanes.
      final again = ColossusPlan.lands(map, 42, home);
      expect([for (final t in again) t.id],
          [for (final t in ColossusPlan.lands(map, 42, home)) t.id]);
    });

    test('el primero de mar sale en el agua honda más cercana al inicio '
        '(§11.8.1)', () {
      final s = TerrainSampler.startDirection.normalized();
      final viewer = s * map.planetRadius;
      final seas = ColossusPlan.seas(map, 42, viewer);
      expect(seas.length, ColossusPlan.seaCount);
      // El agua honda más cercana, contada igual que el plan.
      final v = map.cellOf(viewer.x, viewer.y, viewer.z);
      var near = double.infinity;
      for (var c = 0; c < map.cellCount; c += 5) {
        if (!map.standable(c, ColossusGait.ocean)) continue;
        near = math.min(near, map.distance(c, v));
      }
      final p = seas.first.route.points.first;
      final from = map.distance(map.cellOf(p.x, p.y, p.z), v);
      // ignore: avoid_print
      print('primero de mar: a ${from.round()} u del inicio '
          '(agua honda más cercana a ${near.round()} u)');
      // El agua honda más cercana puede ser un lago cerrado: vale la
      // primera donde se puede nadar, y debe quedar al alcance del «que lo
      // vea pronto» (12 km, §12.4) para que venga hacia la costa.
      expect(from, greaterThanOrEqualTo(near - map.cellSize));
      expect(from, lessThan(12000));
      // Los otros dos siguen lejos de él.
      for (final t in seas.skip(1)) {
        expect(TitanCourse.arc(p, t.route.points.first, map.planetRadius),
            greaterThan(3000));
      }
    });

    test('cuatro semillas más: titanes en todo el planeta', () {
      for (final seed in [1, 2, 99, 1234]) {
        var config = PlanetConfig(seed: seed);
        final atlas = AtlasBuilder.build(config);
        config = config.withAtlas(atlas);
        final m = TerrainCostMap.build(
          config,
          zones: ProtectedZones.fromAtlas(atlas),
        );
        final s = TerrainSampler.startDirection.normalized();
        expectPlanet(m, seed, m.continents[m.cellOf(s.x, s.y, s.z)]);
      }
    });

    test('ir hacia donde miras termina caminable cerca del punto', () {
      final s = TerrainSampler.startDirection.normalized();
      final gait = ColossusGait.land(ColossusKind.tortuga.height);
      var tried = 0, found = 0;
      for (var a = 0; a < 8; a++) {
        final aim = Vector3(math.cos(a * 0.8), 0.2, math.sin(a * 0.8));
        final target = TitanCourse.aimTarget(s, aim, map.planetRadius);
        if (target == null) continue;
        tried++;
        final route = ColossusPlan.toward(map, s, target, 42, gait);
        if (route == null) continue;
        found++;
        final end = route.points.last;
        expect(
          TitanCourse.arc(end, target, map.planetRadius),
          lessThan(TitanCourse.aimSlack + map.cellSize * 2),
        );
        final c = map.cellOf(end.x, end.y, end.z);
        expect(map.standable(c, gait), isTrue);
      }
      expect(tried, 8);
      expect(found, greaterThan(0));
    });

    test('el isolate de tramos arma ir y acercarse', () async {
      final worker = await ColossusPlanWorker.start(map);
      final s = TerrainSampler.startDirection.normalized();
      final gait = ColossusGait.land(ColossusKind.tortuga.height);
      final target = TitanCourse.aimTarget(s, Vector3(1, 0, 0), _r)!;
      final a = await worker.toward(s, target, 42, gait);
      final b = ColossusPlan.toward(map, s, target, 42, gait);
      expect(a?.points.length, b?.points.length);
      final far = TitanCourse.aimTarget(
        s,
        Vector3(0, 0, 1),
        _r,
        distance: 6000,
      )!;
      final c = await worker.approach(far, s, 42, gait);
      final d = ColossusPlan.approach(map, far, s, 42, gait);
      expect(c?.points.length, d?.points.length);
      worker.dispose();
    });
  });
}
