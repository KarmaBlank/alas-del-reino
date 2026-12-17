import 'dart:math' as math;

import 'package:alas_del_reino/features/planet/domain/biome.dart';
import 'package:alas_del_reino/features/planet/domain/planet_config.dart';
import 'package:alas_del_reino/features/planet/domain/terrain_lod.dart';
import 'package:alas_del_reino/features/planet/domain/terrain_sampler.dart';
import 'package:alas_del_reino/features/scenery/data/impostor_baker.dart';
import 'package:alas_del_reino/features/scenery/data/leaf_atlas.dart';
import 'package:alas_del_reino/features/scenery/data/mesh_arrays.dart';
import 'package:alas_del_reino/features/scenery/data/plant_generator.dart';
import 'package:alas_del_reino/features/scenery/data/ww_flora.dart';
import 'package:alas_del_reino/features/scenery/data/scenery_objects.dart';
import 'package:alas_del_reino/features/scenery/data/scenery_placement.dart';
import 'package:alas_del_reino/features/scenery/data/scenery_records.dart';
import 'package:alas_del_reino/features/scenery/data/tree_geometry.dart';
import 'package:alas_del_reino/features/scenery/domain/scenery_obstacles.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:vector_math/vector_math.dart';

/// Árboles, arbustos, impostores y reparto de la escenografía v2
/// (`docs/specs/scenery_v2.md`).
void main() {
  const config = PlanetConfig(seed: 42);

  group('plantas', () {
    final plants = {
      for (final k in PlantKind.values) k: buildPlant(k, config.seed, 0),
    };

    test('la misma semilla da la misma planta', () {
      final again = buildPlant(PlantKind.oak, config.seed, 0);
      expect(again.lod0.positions, plants[PlantKind.oak]!.lod0.positions);
      expect(again.lod1.indices, plants[PlantKind.oak]!.lod1.indices);
      expect(buildPlant(PlantKind.oak, config.seed, 1).lod0.positions,
          isNot(plants[PlantKind.oak]!.lod0.positions));
    });

    test('presupuesto de triángulos (§3)', () {
      for (final MapEntry(key: k, value: p) in plants.entries) {
        if (k.isTree) {
          // §25: el pino de mechones, hasta 3 000 (denso abajo).
          // vegetacion_matematica.md §3.9: el roble suma sus hojas sueltas
          // (hexágono: 4 triángulos y su cara de atrás cada una), con tope
          // propio por sobredibujo.
          expect(p.lod0.triangleCount,
              lessThanOrEqualTo(k == PlantKind.pine
                  ? 3000
                  : 2500 + (k == PlantKind.oak ? 8 * maxSingleLeaves : 0)),
              reason: k.name);
          // §18: faldas y domos suman triángulos (no píxeles). El pino
          // de frondas (vegetacion_matematica.md §3.11): las mismas
          // frondas que el LOD0 en hexágono, hasta 700 (aceptado: con la
          // mitad se veía ralo). Desde el 2026-12-16, una de cada dos con
          // el contorno ajustado y más ancha (§3.11, rendimiento en 4K):
          // menos relleno, hasta 760 triángulos.
          expect(p.lod1.triangleCount,
              lessThanOrEqualTo(k == PlantKind.pine ? 760 : 420), reason: k.name);
        } else {
          // Las bayas suman unos 70; los domos de las masas, unos 150.
          // §25: racimos tipo nube (≤ 700, como §24.3).
          expect(p.lod0.triangleCount, lessThanOrEqualTo(700), reason: k.name);
          expect(p.lod1.triangleCount, lessThanOrEqualTo(100), reason: k.name);
        }
        expect(p.lod0.triangleCount, greaterThan(p.lod1.triangleCount));
      }
    });

    test('las hojas miran hacia afuera de la copa', () {
      for (final MapEntry(key: k, value: p) in plants.entries) {
        final m = p.lod0;
        var leaves = 0, out = 0;
        for (var i = 0; i < m.vertexCount; i++) {
          if (!_anyLeaf(m.colors[i * 4 + 3])) continue;
          // Las faldas del pino y los domos (§18) tienen cara de abajo.
          if (_solidLeaf(m, i)) continue;
          leaves++;
          final away = m.position(i) - p.crownCenter;
          if (m.normal(i).dot(away) > 0) out++;
        }
        // La mata seca es solo ramitas. Las frondas del pino (§25) llevan
        // su cara de abajo con vértices propios (mira al suelo).
        if (k == PlantKind.dryBush || k == PlantKind.pine) continue;
        expect(leaves, greaterThan(0), reason: k.name);
        expect(out / leaves, greaterThan(0.75), reason: k.name);
      }
    });

    test('los árboles tienen tronco y ramas; las bayas, en su mata', () {
      for (final MapEntry(key: k, value: p) in plants.entries) {
        var bark = 0;
        for (var i = 0; i < p.lod0.vertexCount; i++) {
          if ((p.lod0.colors[i * 4 + 3] - SurfaceMark.bark).abs() < 0.01) bark++;
        }
        // El pino WW: tronco cono de 6 caras (7 vértices).
        if (k.isTree) {
          expect(bark, greaterThan(k == PlantKind.pine ? 6 : 50), reason: k.name);
        }
        expect(p.berries, k == PlantKind.berryBush, reason: k.name);
      }
    });

    test('la copa son racimos de doble cara, recortados con borde de hoja', () {
      for (final MapEntry(key: k, value: p) in plants.entries) {
        if (k == PlantKind.dryBush) continue;
        // §25: los mechones del pino llevan su cara de abajo con vértices
        // propios (otra normal y otro color) y los chicos van de una sola
        // cara contra el alma oscura: no son tarjetas gemelas.
        if (k == PlantKind.pine) continue;
        final m = p.lod0;
        final faces = <String>{};
        var leafTris = 0;
        for (var t = 0; t < m.indices.length; t += 3) {
          final a = m.indices[t], b = m.indices[t + 1], c = m.indices[t + 2];
          if (!_anyLeaf(m.colors[a * 4 + 3])) continue;
          if (_solidLeaf(m, a)) continue;
          leafTris++;
          faces.add('$a,$b,$c');
        }
        expect(leafTris, greaterThan(0), reason: k.name);
        // Cada triángulo de hoja tiene su gemelo al revés.
        for (var t = 0; t < m.indices.length; t += 3) {
          final a = m.indices[t], b = m.indices[t + 1], c = m.indices[t + 2];
          if (!_anyLeaf(m.colors[a * 4 + 3])) continue;
          if (_solidLeaf(m, a)) continue;
          expect(
            faces.contains('$a,$c,$b') ||
                faces.contains('$c,$b,$a') ||
                faces.contains('$b,$a,$c'),
            isTrue,
            reason: k.name,
          );
        }
      }
    });

    test('recortes de hojas: ni llenos ni vacíos, y variados', () {
      for (final shape in [LeafShape.cluster, LeafShape.needles, LeafShape.frond]) {
        final fills = <double>[];
        for (var seed = 0; seed < leafSeeds; seed++) {
          var kept = 0;
          const n = 40;
          for (var j = 0; j < n; j++) {
            for (var i = 0; i < n; i++) {
              final (u, v) = leafUv(
                  (i + 0.5) / n * 2 - 1, (j + 0.5) / n * 2 - 1, shape, seed);
              if (leafKeeps(u, v)) kept++;
            }
          }
          fills.add(kept / (n * n));
        }
        for (final f in fills) {
          expect(f, inInclusiveRange(0.2, 0.75), reason: 'forma $shape');
        }
      }
      // Las esquinas nunca: el borde de la tarjeta no se ve.
      expect(leafKeeps(0.99, 0.99), isFalse);
      expect(leafKeeps(0, 0), isTrue);
    });

    test('las medidas baratas coinciden con la malla', () {
      for (final k in PlantKind.values) {
        final m = measurePlant(k, config.seed, 0);
        final p = plants[k]!;
        expect(m.height, closeTo(p.height, 1e-6), reason: k.name);
        expect(m.trunkRadius, closeTo(p.trunkRadius, 1e-6), reason: k.name);
        // La copa real de un árbol, cerca del alto de la especie (los
        // racimos de hojas sobresalen algo).
        if (!k.isTree) continue;
        var top = 0.0;
        for (var i = 0; i < p.lod0.vertexCount; i++) {
          top = math.max(top, p.lod0.position(i).y);
        }
        expect(top, closeTo(p.height, p.height * 0.25), reason: k.name);
      }
    });

    test('hoja ancha: la copa son 6–12 masas (§16.1)', () {
      for (final k in [PlantKind.tallForest, PlantKind.oak, PlantKind.birch,
          PlantKind.willow]) {
        expect(plants[k]!.masses, inInclusiveRange(6, 12), reason: k.name);
      }
    });

    // El pino del juego es el de frondas §3.11 (12–18 pisos); el WW (§3.15,
    // `ALAS_PINO_WW=1`), 7.
    test('pinos: sus pisos; la variante 1 más baja', () {
      final straight = buildPlant(PlantKind.pine, config.seed, 0);
      final crooked = buildPlant(PlantKind.pine, config.seed, 1);
      final tiers = wwPineInGame ? inInclusiveRange(7, 7) : inInclusiveRange(12, 18);
      expect(straight.tiers, tiers);
      expect(crooked.tiers, tiers);
      expect(crooked.height, lessThan(straight.height));
      // Cuánto se corre del eje la punta del tronco.
      double offTop(PlantVariant p) {
        var top = -1.0, off = 0.0;
        final m = p.lod0;
        for (var i = 0; i < m.vertexCount; i++) {
          if ((m.colors[i * 4 + 3] - SurfaceMark.bark).abs() > 0.01) continue;
          final q = m.position(i);
          if (q.y > top) {
            top = q.y;
            off = math.sqrt(q.x * q.x + q.z * q.z);
          }
        }
        return off;
      }
      // El pino WW es recto: ≤ 3°.
      expect(offTop(crooked) / crooked.height,
          lessThan(math.tan(3 * math.pi / 180)));
    });

    test('tronco caído: corteza, musgo y acostado (§16.3)', () {
      final p = plants[PlantKind.log]!;
      var bark = 0, moss = 0;
      for (var i = 0; i < p.lod0.vertexCount; i++) {
        final mark = p.lod0.colors[i * 4 + 3];
        if ((mark - SurfaceMark.bark).abs() < 0.01) bark++;
        if ((mark - SurfaceMark.leaves).abs() < 0.01) moss++;
      }
      expect(bark, greaterThan(30));
      expect(moss, greaterThan(0));
      expect(p.crownRadii.x, greaterThan(p.height * 2));
      expect(p.kind.isTree, isFalse);
    });

    test('alturas: dosel de 9–14 u (§3), matas bajas', () {
      for (final MapEntry(key: k, value: p) in plants.entries) {
        if (k == PlantKind.tallForest) {
          expect(p.height, inInclusiveRange(9, 14));
        }
        if (!k.isTree) expect(p.height, lessThan(2.5), reason: k.name);
      }
    });
  });

  group('impostores', () {
    test('cada vista se reconoce desde su dirección', () {
      for (var f = 0; f < impostorFrames; f++) {
        expect(impostorFrameFor(impostorViewDir(f)), f);
      }
      // Casi desde arriba: la vista de arriba.
      expect(impostorFrameFor(Vector3(0.1, 1, 0)), impostorFrames - 1);
    });

    test('los ejes de cada vista: de mano derecha y mirando a la cámara', () {
      for (var f = 0; f < impostorFrames; f++) {
        final d = impostorViewDir(f);
        final (right, up) = impostorAxes(d);
        expect(right.dot(up).abs(), lessThan(1e-6));
        expect(right.cross(up).dot(d), closeTo(1, 1e-6));
      }
    });

    test('todas las vistas pintan la planta, con normales hacia la vista', () {
      final oak = buildPlant(PlantKind.oak, config.seed, 0);
      final atlas = bakeImpostors([oak], frame: 24);
      expect(atlas.tiles, hasLength(1));
      for (var f = 0; f < impostorFrames; f++) {
        final d = impostorViewDir(f);
        final fx = (f % impostorFramesPerSide) * atlas.frame;
        final fy = (f ~/ impostorFramesPerSide) * atlas.frame;
        var covered = 0;
        var facing = 0.0;
        for (var y = 0; y < atlas.frame; y++) {
          for (var x = 0; x < atlas.frame; x++) {
            final q = ((fy + y) * atlas.width + fx + x) * 4;
            if (atlas.color[q + 3] < 128) continue;
            covered++;
            final n = Vector3(atlas.normal[q] / 255 * 2 - 1,
                atlas.normal[q + 1] / 255 * 2 - 1,
                atlas.normal[q + 2] / 255 * 2 - 1);
            facing += n.dot(d);
          }
        }
        final area = atlas.frame * atlas.frame;
        expect(covered, greaterThan(area * 0.15), reason: 'vista $f');
        // El roble de planos (§26.5) lleva en cada plano la luz de su masa
        // mezclada con la de la copa: de costado, del lado de las masas
        // de atrás, las normales miran más arriba que a la vista (0,12–
        // 0,2), igual que en la malla. Que miren hacia la vista, no atrás.
        expect(facing / covered, greaterThan(d.y.abs() < 0.1 ? 0.1 : 0.3),
            reason: 'vista $f: ${facing / covered}');
      }
    });

    test('la copa es una masa: sin huecos sueltos rodeados de hojas', () {
      // De lejos un hueco de un píxel en la copa se veía como puntitos.
      final oak = buildPlant(PlantKind.oak, config.seed, 0);
      final atlas = bakeImpostors([oak], frame: 64);
      bool solid(int x, int y) =>
          atlas.color[(y * atlas.width + x) * 4 + 3] >= 128;
      for (var f = 0; f < impostorFrames; f++) {
        final fx = (f % impostorFramesPerSide) * atlas.frame;
        final fy = (f ~/ impostorFramesPerSide) * atlas.frame;
        var pinholes = 0;
        for (var y = 1; y < atlas.frame - 1; y++) {
          for (var x = 1; x < atlas.frame - 1; x++) {
            if (solid(fx + x, fy + y)) continue;
            var around = 0;
            for (var j = -1; j <= 1; j++) {
              for (var i = -1; i <= 1; i++) {
                if ((i != 0 || j != 0) && solid(fx + x + i, fy + y + j)) {
                  around++;
                }
              }
            }
            if (around >= 7) pinholes++;
          }
        }
        expect(pinholes, 0, reason: 'vista $f');
      }
    });
  });

  group('reparto', () {
    final sampler = TerrainSampler(config);
    final level = sceneryPatchLevel(config);
    final measures = measureAllPlants(config.seed);

    List<PatchKey> find(bool Function(Biome) wanted, int count) {
      final rng = math.Random(7);
      final n = 1 << level;
      final out = <PatchKey>[];
      for (var i = 0; i < 20000 && out.length < count; i++) {
        final k =
            PatchKey(rng.nextInt(6), level, rng.nextInt(n), rng.nextInt(n));
        final d = k.centerDirection;
        if (wanted(sampler.sample(d.x, d.y, d.z).biome)) out.add(k);
      }
      return out;
    }

    double area(PatchKey k) {
      final a = k.direction(k.u0, k.v0).normalized();
      final b = k.direction(k.u0 + k.size, k.v0).normalized();
      final c = k.direction(k.u0, k.v0 + k.size).normalized();
      return (b - a).length * (c - a).length * config.radius * config.radius;
    }

    test('el mismo parche da siempre lo mismo', () {
      final k = find((b) => b == Biome.forest, 1).single;
      final a = placeScenery(sampler, k, near: true, measures: measures);
      final b = placeScenery(sampler, k, near: true, measures: measures);
      expect(b.plants, a.plants);
      expect(b.plantIds, a.plantIds);
      expect(b.understory, a.understory);
      expect(b.obstacles, a.obstacles);
      // Lejos: el mismo dosel, sin sotobosque ni formas sólidas.
      final far = placeScenery(sampler, k, near: false, measures: measures);
      expect(far.plants, a.plants);
      expect(far.rocks, a.rocks);
      expect(far.understoryCount, 0);
      expect(far.obstacles, isEmpty);
    });

    test('hay bosque cerrado (≥ 0,03 árboles por u²) y sotobosque', () {
      var best = 0.0;
      var under = 0;
      for (final k in find((b) => b == Biome.forest, 12)) {
        final p = placeScenery(sampler, k, near: true, measures: measures);
        best = math.max(best, p.plantCount / area(k));
        under += p.understoryCount;
      }
      expect(best, greaterThanOrEqualTo(0.03));
      expect(under, greaterThan(0));
    });

    test('el bosque trae troncos caídos, con su forma sólida (§16.3)', () {
      var logs = 0;
      for (final k in find((b) => b == Biome.forest, 12)) {
        final p = placeScenery(sampler, k, near: true, measures: measures);
        final ids = p.understoryIds.toSet();
        for (var i = 0; i < p.understoryCount; i++) {
          final proto = p.understory[i * recordStride + 28].round();
          if (plantKindOf(proto) != PlantKind.log) continue;
          logs++;
          expect(p.obstacleIds, contains(p.understoryIds[i]));
        }
        expect(ids, hasLength(p.understoryCount));
      }
      expect(logs, greaterThan(0));
    });

    test('ids únicos y de su parche; registros válidos', () {
      for (final k in find((b) => b == Biome.forest || b == Biome.hills, 4)) {
        final p = placeScenery(sampler, k, near: true, measures: measures);
        final ids = [...p.plantIds, ...p.understoryIds, ...p.rockIds];
        expect(ids.toSet(), hasLength(ids.length));
        for (final id in ids) {
          expect(sceneryPatchOf(id, level), k);
        }
        for (var o = 0; o < p.plants.length; o += recordStride) {
          final m = Matrix4.fromList(p.plants.sublist(o, o + 16));
          expect(m.determinant(), greaterThan(0));
          expect(baseOf(p.plants, o).length, greaterThan(config.radius));
          final proto = prototypeOf(p.plants, o);
          expect(plantKindOf(proto).isTree, isTrue);
          expect(p.plants[o + 18], treeOutEnd);
        }
        for (var o = 0; o < p.understory.length; o += recordStride) {
          final proto = prototypeOf(p.understory, o);
          expect(plantKindOf(proto).isTree, isFalse);
        }
        expect(p.obstacleIds.length * Obstacle.stride, p.obstacles.length);
      }
    });

    test('nada bajo el agua', () {
      for (final k in find((b) => b == Biome.deepSea, 3)) {
        final p = placeScenery(sampler, k, near: true, measures: measures);
        expect(p.plantCount + p.rockCount + p.understoryCount, 0);
      }
    });

    test('sceneryObjects: lo mismo que el reparto, legible', () {
      final k = find((b) => b == Biome.forest, 1).single;
      final p = placeScenery(sampler, k, near: true, measures: measures);
      final objects = sceneryObjects(sampler, k, measures: measures);
      expect(objects, hasLength(p.plantCount + p.understoryCount + p.rockCount));
      final trees = objects.where((o) => o.kind == SceneryObjectKind.tree);
      expect(trees.map((o) => o.id), p.plantIds);
      for (final t in trees) {
        expect(t.species!.isTree, isTrue);
        expect(t.height, greaterThan(2));
        expect(t.trunkRadius, greaterThan(0));
        expect(t.up.dot(t.base.normalized()), greaterThan(0.95));
      }
      for (final o in objects.where((o) => o.kind == SceneryObjectKind.rock)) {
        expect(o.species, isNull);
      }
    });
  });

  group('look de la referencia (§17)', () {
    bool keeps(int shape, double x, double y) {
      final (u, v) = leafUv(x, y, shape, 3);
      return leafKeeps(u, v);
    }

    test('abanico de pino: angosto en la base, ancho afuera y dentado', () {
      double width(double x) {
        var w = 0.0;
        for (var y = 0.0; y < 1; y += 0.01) {
          if (keeps(LeafShape.fan, x, y)) w = y;
        }
        return w;
      }

      expect(width(-0.95), lessThan(0.4));
      expect(width(0.2), greaterThan(0.45));
      // Dientes: el ancho sube y cae a saltos a lo largo de la pluma.
      var drops = 0;
      var last = width(-0.6);
      for (var x = -0.58; x < 0.6; x += 0.02) {
        final w = width(x);
        if (w < last - 0.08) drops++;
        last = w;
      }
      expect(drops, greaterThanOrEqualTo(3));
    });

    test('racimo: hojas en punta alrededor (no un círculo)', () {
      var minR = 9.0, maxR = 0.0;
      for (var k = 0; k < 360; k++) {
        final a = k * math.pi / 180;
        var r = 0.0;
        while (r < 1.2 && keeps(LeafShape.cluster, r * math.cos(a), r * math.sin(a))) {
          r += 0.01;
        }
        minR = math.min(minR, r);
        maxR = math.max(maxR, r);
      }
      expect(maxR - minR, greaterThan(0.25));
    });

    test('verde vivo y tronco marrón rojizo', () {
      for (final k in [PlantKind.oak, PlantKind.tallForest, PlantKind.pine]) {
        final m = buildPlant(k, config.seed, 0).lod0;
        var g = 0.0, r = 0.0, leaves = 0;
        var br = 0.0, bg = 0.0, barks = 0;
        for (var i = 0; i < m.vertexCount; i++) {
          final mark = m.colors[i * 4 + 3];
          if ((mark - SurfaceMark.leaves).abs() < 0.01) {
            r += m.colors[i * 4];
            g += m.colors[i * 4 + 1];
            leaves++;
          } else if ((mark - SurfaceMark.cardLeaves).abs() < 0.01) {
            // Roble (§26.5): el color es el del vértice por el del atlas.
            final (ar, ag) = _atlasMean();
            r += m.colors[i * 4] * ar;
            g += m.colors[i * 4 + 1] * ag;
            leaves++;
          } else if ((mark - SurfaceMark.bark).abs() < 0.01) {
            br += m.colors[i * 4];
            bg += m.colors[i * 4 + 1];
            barks++;
          }
        }
        // El verde manda sobre el rojo (nada de oliva amarillento). El
        // pino (§25, la foto del dueño): verde grisáceo apagado y tronco
        // gris pardo, no rojizo.
        final pine = k == PlantKind.pine;
        // El roble de §26.5 (aprobado por el dueño): lima arriba al sol,
        // así que algo más de rojo (verde ≥ 1,4 × rojo), y tronco marrón
        // cálido, no tan rojizo como el de §17.
        final oak = k == PlantKind.oak;
        expect(g / leaves, greaterThan((pine || oak ? 1.4 : 2.5) * r / leaves),
            reason: k.name);
        expect(br / barks, greaterThan((pine ? 1.1 : oak ? 1.4 : 2.0) * bg / barks),
            reason: k.name);
        if (pine) expect(br / barks, lessThan(1.6 * bg / barks), reason: k.name);
      }
    });

    test('los pinos llevan frondas de plano del atlas (§3.11)', () {
      final p = buildPlant(PlantKind.pine, config.seed, 0);
      final atlas = oakClumpAtlas;
      final first = atlas.frondTile(0);
      for (final m in [p.lod0, p.lod1]) {
        var fronds = 0;
        for (var i = 0; i < m.vertexCount; i++) {
          if ((m.colors[i * 4 + 3] - SurfaceMark.frondCard).abs() > 0.001) continue;
          fronds++;
          // La UV cae en una casilla de fronda del atlas.
          final u = cardAtlasCoord(m.uvs[i * 2]), v = cardAtlasCoord(m.uvs[i * 2 + 1]);
          final tile = (v * atlas.tiles).floor() * atlas.tiles + (u * atlas.tiles).floor();
          expect(tile, greaterThanOrEqualTo(first));
        }
        // Una fronda: 16 vértices (12 en el nivel simple), ~50 por pino.
        expect(fronds, greaterThan(m == p.lod0 ? 600 : 150));
      }
    });
  });

  group('pisos y domos (§18)', () {
    test('el pino: frondas con cara de arriba clara y de abajo hacia el suelo (§3.11)', () {
      final p = buildPlant(PlantKind.pine, config.seed, 0);
      for (final m in [p.lod0, p.lod1]) {
        var up = 0, down = 0;
        var light = 0.0, dark = 0.0;
        for (var i = 0; i < m.vertexCount; i++) {
          if ((m.colors[i * 4 + 3] - SurfaceMark.frondCard).abs() > 0.001) continue;
          final l = m.colors[i * 4] + m.colors[i * 4 + 1] + m.colors[i * 4 + 2];
          if (m.normal(i).y > 0.3) {
            up++;
            light += l;
          }
          if (m.normal(i).y < -0.3) {
            down++;
            dark += l;
          }
        }
        expect(up, greaterThan(40));
        expect(down, greaterThan(40));
        // Abajo, verde azulado oscuro.
        expect(dark / down, lessThan(0.8 * light / up));
      }
    });

    test('hoja ancha y matas: racimos tipo nube y tarjetas en el borde (§25)', () {
      // El roble ya es de planos con atlas (§26.5) y la mata redonda, de
      // matas del roble que miran a la cámara (§3.15 de
      // vegetacion_matematica.md, el test de abajo).
      for (final k in [PlantKind.tallForest]) {
        final m = buildPlant(k, config.seed, 0).lod0;
        var solid = 0, cards = 0;
        for (var i = 0; i < m.vertexCount; i++) {
          if ((m.colors[i * 4 + 3] - SurfaceMark.leaves).abs() > 0.01) continue;
          _solidLeaf(m, i) ? solid++ : cards++;
        }
        // §25: el volumen lo dan las bolitas (geometría); las tarjetas,
        // menos y más chicas, dan la textura de hojitas del borde.
        // La mata: una sola cáscara redonda (boj podado) y muchas hojitas.
        expect(solid, greaterThan(k.isTree ? 300 : 30), reason: k.name);
        expect(cards, greaterThan(150), reason: k.name);
      }
    });

    test('mata redonda en el lenguaje del roble (§3.15): núcleo y pocas matas grandes del atlas del roble', () {
      final p = buildPlant(PlantKind.roundBush, config.seed, 0);
      final m = p.lod0;
      var clumps = 0, core = 0;
      for (var i = 0; i < m.vertexCount; i++) {
        final a = m.colors[i * 4 + 3];
        if ((a - SurfaceMark.cardLeaves).abs() < 0.001) clumps++;
        if ((a - SurfaceMark.plain).abs() < 0.001) core++;
      }
      expect(core, 6);
      expect(clumps, greaterThan(0));
      // Una cúpula de 36 matas: menos de 300 triángulos (antes ~80
      // rosetas de hojitas en domos).
      expect(m.triangleCount, lessThan(300));
      // Las matas usan casillas de mata del atlas del roble.
      for (var i = 0; i < m.vertexCount; i++) {
        if ((m.colors[i * 4 + 3] - SurfaceMark.cardLeaves).abs() > 0.001) continue;
        final u = cardAtlasCoord(m.uvs[i * 2]), v = cardAtlasCoord(m.uvs[i * 2 + 1]);
        final tile = (v * oakClumpAtlas.tiles).floor() * oakClumpAtlas.tiles +
            (u * oakClumpAtlas.tiles).floor();
        expect(tile, lessThan(oakClumpAtlas.clumpVariants));
      }
    }, skip: !wwDomeBush);

    test('mata de bayas: la misma cúpula y su fruta asomada en la superficie (§3.15)', () {
      final p = buildPlant(PlantKind.berryBush, config.seed, 0);
      expect(p.berries, isTrue);
      final f = p.berryMesh!;
      // 6–8 racimos de 3 bayas de 8 triángulos.
      expect(f.triangleCount, inInclusiveRange(6 * 24, 8 * 24));
      // Sobre la cúpula: a 0,9–1,1 de su radio desde el centro (en
      // unidades de la elipse), nada por debajo del ecuador bajo.
      final h = measurePlant(PlantKind.berryBush, config.seed, 0).height * wwBushScale;
      for (var i = 0; i < f.vertexCount; i++) {
        final x = f.positions[i * 3] / (0.5 * h);
        final y = (f.positions[i * 3 + 1] - 0.46 * h) / (0.48 * h);
        final z = f.positions[i * 3 + 2] / (0.5 * h);
        expect(math.sqrt(x * x + y * y + z * z), inInclusiveRange(0.85, 1.15));
        expect(y, greaterThan(-0.3));
      }
    }, skip: !wwDomeBush);

    test('el recorte deja entera la geometría sólida de hojas', () {
      for (final k in [PlantKind.pine, PlantKind.oak]) {
        final m = buildPlant(k, config.seed, 0).lod1;
        for (var i = 0; i < m.vertexCount; i++) {
          if (!_solidLeaf(m, i)) continue;
          expect(leafKeeps(m.uvs[i * 2], m.uvs[i * 2 + 1]), isTrue);
        }
      }
    });
  });

  // vegetacion_matematica.md §3.15: el prototipo del roble WW (apagado).
  test('roble WW en cúpulas: núcleo, tejas de cuchillas y madera, en presupuesto', () {
    final p = wwOakVariant(42, 0);
    expect(p.lod0.triangleCount, lessThanOrEqualTo(3000));
    expect(p.lod1.triangleCount, lessThanOrEqualTo(800));
    for (final m in [p.lod0, p.lod1]) {
      var fronds = 0, bark = 0, core = 0;
      for (var k = 0; k < m.indices.length; k += 3) {
        final a = m.colors[m.indices[k] * 4 + 3];
        if ((a - SurfaceMark.frondCard).abs() < 0.002) fronds++;
        if ((a - SurfaceMark.bark).abs() < 0.01) bark++;
        if ((a - SurfaceMark.plain).abs() < 0.01) core++;
      }
      expect(fronds, greaterThan(200));
      expect(core, greaterThan(0), reason: 'las cúpulas, también en el LOD1');
      expect(bark, greaterThan(0));
      expect(fronds + bark + core, m.triangleCount);
    }
  });
}

/// Hoja de geometría (falda o domo, §18): uv en el centro del racimo.
bool _solidLeaf(MeshArrays m, int i) {
  if ((m.colors[i * 4 + 3] - SurfaceMark.leaves).abs() > 0.01) return false;
  final u = m.uvs[i * 2], v = m.uvs[i * 2 + 1];
  return (u - 4 * ((u + 2) / 4).floor()).abs() < 1e-4 &&
      (v - 4 * ((v + 2) / 4).floor()).abs() < 1e-4;
}

/// Hoja de tarjeta (0,9) o de plano con atlas (0,85, el roble de §26.5).
bool _anyLeaf(double mark) =>
    (mark - SurfaceMark.leaves).abs() < 0.01 ||
    (mark - SurfaceMark.cardLeaves).abs() < 0.01;

/// Rojo y verde medios de lo cubierto del atlas de matas del roble.
(double, double) _atlasMean() {
  final px = oakClumpAtlas.rgba;
  var r = 0.0, g = 0.0, n = 0;
  for (var i = 0; i < px.length; i += 4) {
    if (px[i + 3] < 128) continue;
    r += px[i] / 255;
    g += px[i + 1] / 255;
    n++;
  }
  return (r / n, g / n);
}
