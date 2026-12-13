import 'dart:isolate';
import 'dart:math' as math;

import 'package:alas_del_reino/features/planet/data/landmark_mesh_builder.dart';
import 'package:alas_del_reino/features/planet/domain/planet_config.dart';
import 'package:alas_del_reino/features/planet/domain/terrain_sampler.dart';
import 'package:alas_del_reino/features/planet/domain/world_atlas.dart';
import 'package:alas_del_reino/features/planet/domain/worldgen/atlas_builder.dart';
import 'package:alas_del_reino/features/planet/domain/worldgen/continents.dart';
import 'package:alas_del_reino/features/world/data/planet_flight_world.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:vector_math/vector_math.dart';

/// `worldgen.md` §18: continentes y puntos de interés.
void main() {
  const config = PlanetConfig(seed: 42);
  late WorldAtlas atlas;
  late Duration buildTime;

  setUpAll(() {
    final sw = Stopwatch()..start();
    atlas = AtlasBuilder.build(config);
    buildTime = sw.elapsed;
    final kinds = <LandmarkKind, int>{};
    for (final l in atlas.landmarks) {
      kinds[l.kind] = (kinds[l.kind] ?? 0) + 1;
    }
    final sites = <SiteKind, int>{};
    for (final s in atlas.sites) {
      sites[s.kind] = (sites[s.kind] ?? 0) + 1;
    }
    // ignore: avoid_print
    print('atlas: ${buildTime.inMilliseconds} ms (un hilo), '
        '${atlas.landmarks.length} puntos $kinds, '
        '${atlas.sites.length} sitios $sites, '
        'continentes ${[for (final c in atlas.continents.plates) c.character.name]}');
  });

  test('misma semilla, mismo atlas (byte a byte); otra semilla, otro', () {
    final again = AtlasBuilder.build(config);
    expect(again.encode(), atlas.encode());
    final other = AtlasBuilder.build(config.copyWith(seed: 7));
    expect(other.encode(), isNot(atlas.encode()));
    // Y vuelve igual de la caché.
    final back = WorldAtlas.decode(atlas.encode(), config.seed, config.radius,
        atlas.continents)!;
    expect(back.encode(), atlas.encode());
  });

  test('cada carácter aparece; el inicio no tiene mar abierto al lado', () {
    for (final seed in [1, 2, 42, 99, 1234]) {
      final c = Continents(seed,
          startX: TerrainSampler.startDirection.x,
          startY: TerrainSampler.startDirection.y,
          startZ: TerrainSampler.startDirection.z);
      final chars = [for (final p in c.plates) p.character];
      for (final k in ContinentCharacter.values) {
        expect(chars, contains(k), reason: 'semilla $seed sin $k');
      }
      expect(chars.where((k) => k == ContinentCharacter.meadows), hasLength(1));
      expect(c.plates[c.startId].character, ContinentCharacter.meadows);
      for (final p in c.plates) {
        if (p.character == ContinentCharacter.openSea) {
          expect(c.neighbors(p.id, c.startId), isFalse,
              reason: 'semilla $seed: mar abierto junto al inicio');
        }
      }
      // La dirección de aparición está en el inicio.
      final s = TerrainSampler.startDirection;
      expect(c.continentAt(s.x, s.y, s.z).id, c.startId);
    }
  });

  test('cantidades del spec y distancias mínimas', () {
    final mains = atlas.landmarks.where((l) => l.parent < 0).toList();
    expect(mains.length, inInclusiveRange(1000, 3000));
    for (final k in [
      LandmarkKind.spire, LandmarkKind.arch, LandmarkKind.waterfall,
      LandmarkKind.flagshipIsland, LandmarkKind.seaStack, LandmarkKind.canyon,
      LandmarkKind.mountainLake, LandmarkKind.volcano,
    ]) {
      expect(atlas.landmarks.where((l) => l.kind == k), isNotEmpty,
          reason: 'falta $k');
    }
    var closest = double.infinity;
    for (var i = 0; i < mains.length; i++) {
      for (final o in atlas.landmarksNear(mains[i].direction, 600)) {
        if (o.parent >= 0 || identical(o, mains[i])) continue;
        closest = math.min(closest,
            atlas.distance(mains[i].direction, o.direction));
      }
    }
    expect(closest, greaterThanOrEqualTo(AtlasBuilder.minSpacing));
  });

  test('desde lo alto se ve un punto de interés (≥ 98 %)', () {
    final sampler = TerrainSampler(config);
    final grid = SpatialHash(config.radius);
    for (final l in atlas.landmarks) {
      grid.add(l.id, l.x, l.y, l.z);
    }
    final rng = math.Random(5);
    var land = 0, seen = 0;
    while (land < 1500) {
      final d = Vector3(rng.nextDouble() * 2 - 1, rng.nextDouble() * 2 - 1,
          rng.nextDouble() * 2 - 1);
      if (d.length2 < 0.01 || d.length2 > 1) continue;
      d.normalize();
      final h = sampler.groundHeight(d.x, d.y, d.z);
      if (h <= 0) continue;
      land++;
      if (AtlasBuilder.sees(d, h, atlas.landmarks, grid, config.radius)) {
        seen++;
      }
    }
    // ignore: avoid_print
    print('vista: $seen/$land');
    expect(seen / land, greaterThanOrEqualTo(0.98));
  });

  test('sitios: 5–8 ciudades (una en el inicio), ≥ 2 ruinas por continente',
      () {
    final cities = atlas.sites
        .where((s) => s.kind == SiteKind.settlement && s.radius == 200)
        .toList();
    expect(cities.length, inInclusiveRange(5, 8));
    final start = atlas.continents.startId;
    expect(cities.any((s) => atlas.continentAt(s.direction).id == start),
        isTrue);
    for (final c in atlas.continents.plates) {
      if (c.character == ContinentCharacter.openSea) continue;
      final ruins = atlas.sites.where((s) =>
          s.kind == SiteKind.ruin && atlas.continentAt(s.direction).id == c.id);
      expect(ruins.length, greaterThanOrEqualTo(2), reason: c.name);
    }
  });

  test('consultas: lo que devuelven está dentro del radio y ordenado', () {
    final l = atlas.landmarks[atlas.landmarks.length ~/ 2];
    final near = atlas.landmarksNear(l.direction, 2000);
    expect(near.first, same(l));
    for (final o in near) {
      expect(atlas.distance(o.direction, l.direction), lessThanOrEqualTo(2000));
    }
    expect(atlas.nearestLandmark(l.direction), same(l));
    final sites = atlas.sitesNear(l.direction, 3000);
    for (final s in sites) {
      expect(atlas.distance(s.direction, l.direction), lessThanOrEqualTo(3000));
    }
  });

  test('el terreno sigue los puntos de interés', () {
    final sampler = TerrainSampler(config.withAtlas(atlas));
    final bare = TerrainSampler(config);
    double hOf(TerrainSampler s, Anchor a) =>
        s.elevation(a.x, a.y, a.z) * config.maxElevation;
    // Una aguja sube sobre el pico.
    final spire = atlas.landmarks.firstWhere((l) => l.kind == LandmarkKind.spire);
    final top = spire.anchors.first;
    expect(hOf(sampler, top), greaterThan(hOf(bare, top) + 15));
    // Un lago de montaña es agua a su nivel, por encima del mar.
    final lake = atlas.landmarks.firstWhere(
        (l) => l.kind == LandmarkKind.mountainLake && l.parent < 0);
    expect(sampler.lakeLevel(lake.x, lake.y, lake.z), lake.a);
    expect(sampler.elevation(lake.x, lake.y, lake.z) * config.maxElevation,
        lessThan(lake.a));
    expect(lake.a, greaterThan(0));
    // Todo el borde queda sobre el nivel (el agua no se derrama), salvo la
    // salida de la cascada, que queda justo a nivel.
    final n = lake.direction;
    final helper = n.y.abs() < 0.9 ? Vector3(0, 1, 0) : Vector3(1, 0, 0);
    final e1 = n.cross(helper)..normalize();
    final e2 = n.cross(e1)..normalize();
    for (var k = 0; k < 24; k++) {
      final ang = k * math.pi / 12;
      final d = (n + (e1 * math.cos(ang) + e2 * math.sin(ang)) *
              (lake.radius * 0.95 / config.radius))
        ..normalize();
      final h = sampler.elevation(d.x, d.y, d.z) * config.maxElevation;
      expect(h, greaterThan(lake.a - 0.5), reason: 'borde $k');
    }
    // Un cañón baja el terreno.
    final canyon =
        atlas.landmarks.firstWhere((l) => l.kind == LandmarkKind.canyon);
    final floor = canyon.anchors.first;
    expect(hOf(sampler, floor), lessThan(hOf(bare, floor) - 10));
  });

  test('rendimiento: muestra ≤ 15 µs y consultas ≤ 20 µs', () {
    final sampler = TerrainSampler(config.withAtlas(atlas));
    final rng = math.Random(3);
    final dirs = [
      for (var i = 0; i < 20000; i++)
        (Vector3(rng.nextDouble() - 0.5, rng.nextDouble() - 0.5,
                rng.nextDouble() - 0.5)
              ..normalize()),
    ];
    // El mejor de tres: con otros tests corriendo en paralelo, una sola
    // medida sale inflada.
    double best(void Function() run, int n) {
      var b = double.infinity;
      for (var k = 0; k < 3; k++) {
        final sw = Stopwatch()..start();
        run();
        b = math.min(b, sw.elapsedMicroseconds / n);
      }
      return b;
    }

    final perSample = best(() {
      for (final d in dirs) {
        sampler.sample(d.x, d.y, d.z);
      }
    }, dirs.length);
    final bare = TerrainSampler(config);
    final perBare = best(() {
      for (final d in dirs) {
        bare.sample(d.x, d.y, d.z);
      }
    }, dirs.length);
    final queries = dirs.take(2000).toList();
    final perQuery = best(() {
      for (final d in queries) {
        atlas.landmarksNear(d, 3000);
      }
    }, queries.length);
    final perSmall = best(() {
      for (final d in queries) {
        atlas.landmarksNear(d, 1000);
      }
    }, queries.length);
    // ignore: avoid_print
    print('muestra ${perSample.toStringAsFixed(1)} µs '
        '(sin atlas ${perBare.toStringAsFixed(1)} µs), '
        'consulta ${perQuery.toStringAsFixed(1)} µs (3000 u), '
        '${perSmall.toStringAsFixed(1)} µs (1000 u)');
    // ≤ 15 µs en una PC libre (medido 5–7 µs). Con la PC ocupada por otros
    // tests todo se infla: entonces se pide que el atlas no cueste más de
    // un 60 % sobre la misma muestra sin él.
    expect(perSample < 15 || perSample < perBare * 1.6, isTrue,
        reason: 'muestra $perSample µs, sin atlas $perBare µs');
    expect(perQuery, lessThan(20));
  });

  test('mallas: caras hacia afuera, cascada sin subir, arcos con choque', () {
    final sampler = TerrainSampler(config.withAtlas(atlas));
    final builder = LandmarkMeshBuilder(sampler);
    Landmark first(LandmarkKind k) =>
        atlas.landmarks.firstWhere((l) => l.kind == k);
    for (final k in [LandmarkKind.arch, LandmarkKind.mountainLake]) {
      final m = builder.build(first(k)).single;
      final p = m.positions, n = m.normals, idx = m.indices;
      var outward = 0;
      for (var t = 0; t < idx.length; t += 3) {
        Vector3 v(int i) => Vector3(p[i * 3], p[i * 3 + 1], p[i * 3 + 2]);
        final a = v(idx[t]), b = v(idx[t + 1]), c = v(idx[t + 2]);
        final face = (b - a).cross(c - a);
        final i0 = idx[t];
        final normal = Vector3(n[i0 * 3], n[i0 * 3 + 1], n[i0 * 3 + 2]);
        if (face.dot(normal) > 0) outward++;
      }
      expect(outward / (idx.length / 3), greaterThan(0.9), reason: '$k');
    }
    final arch = builder.build(first(LandmarkKind.arch)).single;
    expect(arch.obstacles.length, greaterThan(0));
    final fall = builder.build(first(LandmarkKind.waterfall)).single;
    // La cinta (fila central, cada 3 vértices) nunca sube al bajar.
    final p = fall.positions;
    var last = double.infinity;
    final rows = (fall.uvs.length ~/ 2 - 12) ~/ 3;
    for (var r = 0; r < rows; r++) {
      final i = r * 3 + 1;
      final h = Vector3(p[i * 3], p[i * 3 + 1], p[i * 3 + 2]).length -
          config.radius;
      expect(h, lessThanOrEqualTo(last + 0.5));
      last = h;
    }
  });

  test('copiar la config con atlas a un isolate cuesta < 0,2 ms', () async {
    final full = config.withAtlas(atlas);
    // Lo que paga el hilo principal en cada Isolate.run es copiar lo
    // capturado: send() copia el mensaje en el acto.
    final port = ReceivePort();
    var best = double.infinity;
    for (var i = 0; i < 20; i++) {
      final sw = Stopwatch()..start();
      port.sendPort.send(full);
      best = math.min(best, sw.elapsedMicroseconds.toDouble());
    }
    port.close();
    // ignore: avoid_print
    print('copiar config con atlas: $best µs, '
        '${atlas.encode().lengthInBytes ~/ 1024} KB');
    expect(best, lessThan(200));

    // Y el atlas copiado da el mismo terreno que el original.
    final probe = [
      for (final l in atlas.landmarks.take(60)) l.direction,
    ];
    double sum(PlanetConfig c, List<Vector3> ds) {
      final sampler = TerrainSampler(c);
      var t = 0.0;
      for (final d in ds) {
        t += sampler.elevation(d.x, d.y, d.z) +
            (c.atlas!.lakeLevel(d.x, d.y, d.z) ?? 0) +
            c.atlas!.landmarksNear(d, 2000).length;
      }
      return t;
    }

    final there = await Isolate.run(() => sum(full, probe));
    expect(there, sum(full, probe));
  });

  test('mallas fusionadas: una por material, índices corridos', () {
    final sampler = TerrainSampler(config.withAtlas(atlas));
    final builder = LandmarkMeshBuilder(sampler);
    final arches = [
      for (final l in atlas.landmarks
          .where((l) => l.kind == LandmarkKind.arch)
          .take(3))
        builder.build(l).single,
    ];
    final m = LandmarkMesh.merge(LandmarkMesh.arch, arches);
    var verts = 0, idx = 0;
    for (final a in arches) {
      verts += a.positions.length ~/ 3;
      idx += a.indices.length;
    }
    expect(m.positions.length, verts * 3);
    expect(m.colors.length, verts * 4);
    expect(m.uvs.length, verts * 2);
    expect(m.indices.length, idx);
    expect(m.indices.reduce(math.max), verts - 1);
    // La segunda pieza apunta a sus propios vértices, corridos.
    final n0 = arches[0].positions.length ~/ 3;
    expect(m.indices[arches[0].indices.length], arches[1].indices[0] + n0);
    expect(m.positions[n0 * 3], arches[1].positions[0]);
  });

  test('nada queda liso como mesa: relieve mínimo en ventanas de 100 u', () {
    final sampler = TerrainSampler(config.withAtlas(atlas));
    final r = config.radius;
    double hAt(Vector3 d) => sampler.elevation(d.x, d.y, d.z) * 200;
    bool wet(Vector3 d) {
      final h = hAt(d);
      final lake = sampler.lakeLevel(d.x, d.y, d.z);
      return h <= 0.5 || (lake != null && h < lake + 0.5);
    }

    // Desviación de la altura en una ventana de 100 u (5 × 5 muestras cada
    // 25 u), quitando la pendiente media: lo que queda es el relieve.
    double? roughness(Vector3 d) {
      final helper = d.y.abs() < 0.9 ? Vector3(0, 1, 0) : Vector3(1, 0, 0);
      final e1 = d.cross(helper)..normalize();
      final e2 = d.cross(e1)..normalize();
      final hs = <double>[];
      for (var a = -2; a <= 2; a++) {
        for (var b = -2; b <= 2; b++) {
          final p = (d + (e1 * (a * 25.0) + e2 * (b * 25.0)) / r)..normalize();
          if (wet(p)) return null;
          hs.add(hAt(p));
        }
      }
      final mean = hs.reduce((a, b) => a + b) / 25;
      var ga = 0.0, gb = 0.0, i = 0;
      for (var a = -2; a <= 2; a++) {
        for (var b = -2; b <= 2; b++) {
          ga += a * hs[i];
          gb += b * hs[i];
          i++;
        }
      }
      ga /= 50;
      gb /= 50;
      var res = 0.0;
      i = 0;
      for (var a = -2; a <= 2; a++) {
        for (var b = -2; b <= 2; b++) {
          final e = hs[i] - mean - ga * a - gb * b;
          res += e * e;
          i++;
        }
      }
      return math.sqrt(res / 25);
    }

    // Puntos comunes y encima de cada tipo de punto de interés.
    final points = <(String, Vector3)>[];
    final rng = math.Random(11);
    while (points.length < 2000) {
      final d = Vector3(rng.nextDouble() * 2 - 1, rng.nextDouble() * 2 - 1,
          rng.nextDouble() * 2 - 1);
      if (d.length2 < 0.01 || d.length2 > 1) continue;
      points.add(('común', d..normalize()));
    }
    Vector3 off(Landmark l, double dist) {
      final n = l.direction;
      final helper = n.y.abs() < 0.9 ? Vector3(0, 1, 0) : Vector3(1, 0, 0);
      final e1 = n.cross(helper)..normalize();
      return (n + e1 * (dist / r))..normalize();
    }

    for (final l in atlas.landmarks.take(800)) {
      switch (l.kind) {
        case LandmarkKind.flagshipIsland:
          points.add(('cima de isla', l.direction));
        case LandmarkKind.volcano:
          points.add(('ladera de volcán', off(l, l.radius * 0.5)));
        case LandmarkKind.canyon:
          final a = l.anchors.first;
          points.add(('fondo de cañón', a.direction));
        case LandmarkKind.mountainLake when l.c > 0:
          points.add((
            'orilla de lago',
            off(l, l.radius * 1.05 + WorldAtlas.lakeBlend(l) * 0.7),
          ));
        case LandmarkKind.spire:
          points.add(('aguja', off(l, l.radius * 0.5)));
        default:
          break;
      }
    }
    final worst = <String, double>{};
    for (final (kind, d) in points) {
      if (wet(d)) continue;
      final v = roughness(d);
      if (v == null) continue;
      worst[kind] = math.min(worst[kind] ?? double.infinity, v);
    }
    // ignore: avoid_print
    print('relieve mínimo (u): ${{
      for (final e in worst.entries) e.key: e.value.toStringAsFixed(2),
    }}');
    for (final e in worst.entries) {
      expect(e.value, greaterThan(0.25), reason: e.key);
    }
  });

  // `worldgen.md` §13.5: el dueño vio una columna lisa de paredes verticales
  // en medio del pasto (un farallón). Ahora sale del agua, con talud.
  test('farallones e islas: sin paredes verticales y rodeados de mar', () {
    final sampler = TerrainSampler(config.withAtlas(atlas));
    final r = config.radius;
    final worst = <LandmarkKind, List<double>>{};
    for (final l in atlas.landmarks) {
      if (l.kind != LandmarkKind.seaStack &&
          l.kind != LandmarkKind.flagshipIsland) {
        continue;
      }
      final n = l.direction;
      final helper = n.y.abs() < 0.9 ? Vector3(0, 1, 0) : Vector3(1, 0, 0);
      final e1 = n.cross(helper)..normalize();
      final e2 = n.cross(e1)..normalize();
      var steepest = 0.0, dry = 0;
      for (var k = 0; k < 16; k++) {
        final ang = k * math.pi / 8;
        final ray = e1 * math.cos(ang) + e2 * math.sin(ang);
        double? prev;
        for (var t = 0.0; t <= l.radius * 1.5; t += 1) {
          final p = (n + ray * (t / r))..normalize();
          final h = sampler.elevation(p.x, p.y, p.z) * config.maxElevation;
          if (prev != null) steepest = math.max(steepest, (h - prev).abs());
          prev = h;
        }
        if (prev! > 1) dry++;
      }
      worst.putIfAbsent(l.kind, () => []).add(steepest);
      if (l.kind == LandmarkKind.seaStack) {
        expect(dry, lessThanOrEqualTo(4), reason: 'farallón en tierra');
        expect(l.a, lessThanOrEqualTo(l.radius + 1e-9));
      }
    }
    for (final e in worst.entries) {
      e.value.sort();
      final median = e.value[e.value.length ~/ 2];
      // ignore: avoid_print
      print('pendiente ${e.key.name}: mediana ${median.toStringAsFixed(1)}, '
          'máxima ${e.value.last.toStringAsFixed(1)} (${e.value.length})');
      final stack = e.key == LandmarkKind.seaStack;
      expect(median, lessThan(stack ? 4.5 : 6.0), reason: e.key.name);
      expect(e.value.last, lessThan(stack ? 8.0 : 9.0), reason: e.key.name);
    }
  });

  // `worldgen.md` §13.3: el agua nunca flota (el dueño vio en el tráiler
  // un lago «flotando», como una losa con canto, 2026-12-10).
  test('sin hoyos en los lagos: la física ve el agua donde se dibuja', () {
    // `worldgen.md` §13.3 (2026-12-13): el fondo bajo el mar caía al caso
    // del mar y el agua de la física quedaba 1–2 u bajo el disco.
    final sampler = TerrainSampler(config.withAtlas(atlas));
    final world = PlanetFlightWorld(sampler);
    final r0 = config.radius;
    var lakes = 0;
    final bad = <String>[];
    for (final l in atlas.landmarks) {
      if (l.kind != LandmarkKind.mountainLake) continue;
      lakes++;
      final c = l.direction.normalized();
      final helper = c.y.abs() < 0.9 ? Vector3(0, 1, 0) : Vector3(1, 0, 0);
      final e1 = c.cross(helper)..normalize();
      final e2 = c.cross(e1)..normalize();
      var low = 0, holes = 0, jumps = 0;
      final n = (l.radius * 2).ceil();
      final lim = l.radius * 0.99;
      for (var i = 0; i <= n; i++) {
        double? prev;
        for (var j = 0; j <= n; j++) {
          final u = -l.radius + i, v = -l.radius + j;
          if (u * u + v * v > lim * lim) {
            prev = null;
            continue;
          }
          final d = (c + (e1 * u + e2 * v) / r0)..normalize();
          final floor = sampler.elevation(d.x, d.y, d.z) * config.maxElevation;
          final surf = world.surfaceRadius(d) - r0;
          if (floor <= 0) low++;
          if (floor < l.a - 0.05 && (surf - l.a).abs() > 0.05) holes++;
          final wet = world.isWater(d);
          if (prev != null && wet && (surf - prev).abs() > 0.3) jumps++;
          prev = wet ? surf : null;
        }
      }
      if (low + holes + jumps > 0 && bad.length < 10) {
        bad.add(
          'lago ${atlas.landmarks.indexOf(l)}: fondo bajo el mar $low, '
          'hoyos $holes, saltos $jumps',
        );
      }
    }
    expect(lakes, greaterThan(300));
    expect(bad, isEmpty);
  }, timeout: const Timeout(Duration(minutes: 3)));

  test('ningún lago flota: la orilla rodea el agua y sin escalones', () {
    final sampler = TerrainSampler(config.withAtlas(atlas));
    final bare = TerrainSampler(config);
    final r0 = config.radius;
    var lakes = 0;
    final floating = <String>[];
    final walls = <String>[];
    for (final l in atlas.landmarks) {
      if (l.kind != LandmarkKind.mountainLake) continue;
      lakes++;
      final c = l.direction.normalized();
      final helper = c.y.abs() < 0.9 ? Vector3(0, 1, 0) : Vector3(1, 0, 0);
      final e1 = c.cross(helper)..normalize();
      final e2 = c.cross(e1)..normalize();
      Vector3 at(double ang, double dist) =>
          (c + (e1 * math.cos(ang) + e2 * math.sin(ang)) * (dist / r0))
            ..normalize();
      double h(TerrainSampler s, Vector3 d) =>
          s.elevation(d.x, d.y, d.z) * config.maxElevation;
      // El borde del disco de agua (0,995 r) y la orilla hasta 1,05 r:
      // nunca bajo el nivel (el punto más bajo de la cuenca lo contiene).
      var low = double.infinity;
      for (var k = 0; k < 120; k++) {
        final a = k / 120 * 2 * math.pi;
        for (final f in const [0.995, 1.0, 1.025, 1.05]) {
          low = math.min(low, h(sampler, at(a, l.radius * f)) - l.a);
        }
      }
      if (low < 0) floating.add('lago r=${l.radius.round()}: ${low.toStringAsFixed(2)} u');
      // Ninguna pared en la cuenca ni en su franja: el suelo no salta
      // más de 4,5 u por cada u (la guarda baja 4:1 hacia la poza de una
      // cascada; el terreno sin atlas puede ser más empinado).
      final far = l.radius * 1.05 + WorldAtlas.lakeBlend(l);
      for (var k = 0; k < 24; k++) {
        final a = k / 24 * 2 * math.pi;
        var prev = h(sampler, at(a, l.radius * 0.8));
        var prevBare = h(bare, at(a, l.radius * 0.8));
        for (var dd = l.radius * 0.8 + 1; dd < far; dd += 1) {
          final d = at(a, dd);
          final now = h(sampler, d), nowBare = h(bare, d);
          final jump = (now - prev).abs();
          if (jump > math.max(4.5, (nowBare - prevBare).abs() * 1.5 + 1)) {
            walls.add('lago r=${l.radius.round()} a ${(dd / l.radius).toStringAsFixed(2)} r: '
                '${jump.toStringAsFixed(1)} u');
          }
          prev = now;
          prevBare = nowBare;
        }
      }
    }
    expect(lakes, greaterThan(300));
    expect(floating, isEmpty);
    expect(walls, isEmpty);
  }, timeout: const Timeout(Duration(minutes: 3)));
}
