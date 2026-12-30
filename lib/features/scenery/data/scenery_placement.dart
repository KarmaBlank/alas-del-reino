import 'dart:math' as math;
import 'dart:typed_data';

import 'package:vector_math/vector_math.dart';

import '../../planet/domain/biome.dart';
import '../../planet/domain/terrain_lod.dart';
import '../../planet/domain/surface_openings.dart';
import '../../planet/domain/terrain_sampler.dart';
import '../../digging/data/cave_surface_openings.dart';
import '../domain/scenery_obstacles.dart';
import 'plant_generator.dart';
import 'rock_instances.dart';
import 'scenery_records.dart';
import '../domain/scenery_keepout.dart';

/// Reparto de la escenografía v2 de un parche (`scenery_v2.md` §2), en
/// arreglos planos para armarse en un isolate.
///
/// - **Dosel** (rejilla de [canopyGrid]², una celda cada ~4,8 u): árboles
///   y, donde no hay árbol, piedras (con su propia tirada).
/// - **Sotobosque** (rejilla de [understoryGrid]², ~2,4 u; solo de cerca):
///   matas, matas de bayas, helechos y matas secas.
///
/// Cada celda tira siempre los mismos números, se use o no: lo que cambia
/// en una capa no mueve la otra, y la misma semilla da el mismo bosque en
/// todas las máquinas.
const canopyGrid = 16;
const understoryGrid = 32;

/// Margen de cada celda del dosel donde no cae nada (fracción del lado):
/// el árbol (o la piedra) de una celda queda en su parte de adentro. Las
/// celdas teselan sin huecos entre parches y entre caras, así que dos
/// árboles quedan siempre a ≥ 2 · margen · celda (≥ 1,67 u medido en las
/// esquinas de las caras, donde la celda es más chica): nunca encimados
/// ni en el mismo lugar, sin mirar los parches vecinos (`scenery_v2.md`
/// §2.3; dueño, 2026-12-18). Antes caían en cualquier punto de la celda y
/// ~1 de cada 2000 árboles tocaba el tronco de otro.
const canopyMargin = 0.22;

/// La tirada [roll] (0..1) llevada a la parte de adentro de la celda.
double canopyJitter(double roll) =>
    canopyMargin + (1 - 2 * canopyMargin) * roll;

/// Pendiente máxima (tangente) para piedras y sotobosque: más empinado,
/// la malla del terreno se aparta del punto y quedarían flotando.
const maxPropSlope = 0.6;

/// Distancias del fundido de salida (u desde la cámara): árboles hacia
/// el impostor; arbustos, hasta desaparecer (`scenery_v2.md` §4).
/// §26.4 (2026-12-15): el árbol simple hasta ~90 u (antes 110–125); de
/// ahí el impostor. Medido en el bosque: la GPU de la rama del roble
/// nuevo quedaba +10 % sobre main por los píxeles de los planos.
/// 2026-12-16: probado a 62–72 u, el cambio LOD1 → impostor se notaba
/// en la foto lado a lado (§4 de vegetacion_matematica.md): se queda.
const treeOutStart = 80.0, treeOutEnd = 92.0;
const bushOutStart = 95.0, bushOutEnd = 110.0;

/// Fundido del detalle de los árboles al nivel simple (u desde la
/// cámara; `scenery_v2.md` §26.6: 24–30, antes 30–38).
const treeLodStart = 24.0, treeLodEnd = 30.0;

/// Fundido del arbusto de rosetas a su nivel simple (u desde la cámara;
/// `vegetacion_matematica.md` §3.14).
const bushLodStart = 12.0, bushLodEnd = 16.0;

/// Lo que hay en un parche.
class SceneryPatch {
  SceneryPatch({
    required this.plants,
    required this.plantIds,
    required this.rocks,
    required this.rockIds,
    required this.understory,
    required this.understoryIds,
    required this.obstacles,
    required this.obstacleIds,
  });

  /// Árboles del dosel ([recordStride] números cada uno).
  final Float32List plants;
  final Int64List plantIds;
  final Float32List rocks;
  final Int64List rockIds;

  /// Arbustos y helechos (solo si se pidió [near]).
  final Float32List understory;
  final Int64List understoryIds;

  /// Formas sólidas (`Obstacle`), solo de cerca, y de qué objeto es cada
  /// una (para quitar las de lo talado).
  final Float32List obstacles;
  final Int64List obstacleIds;

  int get plantCount => plants.length ~/ recordStride;
  int get rockCount => rocks.length ~/ recordStride;
  int get understoryCount => understory.length ~/ recordStride;
}

/// Medidas de todas las variantes (para no armar mallas por parche).
typedef PlantMeasures = List<
    ({double height, double trunkRadius, Vector3 crownCenter, Vector3 crownRadii})>;

PlantMeasures measureAllPlants(int seed) => [
  for (final k in PlantKind.values)
    for (var v = 0; v < plantVariantsOf(k); v++) measurePlant(k, seed, v),
];

/// Un árbol plantado (`recursos.md` §5.16): su registro, igual que uno
/// del mundo (especie [kind], variante, tamaño, tono y estirado salen de
/// [seed]), y sus formas sólidas (tronco y copa). [grow]: fracción del
/// árbol entero (el arbolito es más chico; sin formas sólidas).
({Float32List record, Float32List solids}) plantedTreeRecord(
  PlantMeasures measures,
  PlantKind kind,
  Vector3 base,
  Vector3 up,
  double yaw,
  int seed, {
  double grow = 1,
}) {
  final rng = math.Random(seed);
  final variant = rng.nextInt(plantVariantsOf(kind));
  final scale = (0.8 + 0.4 * rng.nextDouble()) * grow;
  final out = <double>[], solid = <double>[];
  _addPlant(out, solid, measures, kind, variant, base, up, yaw, scale,
      rng.nextInt(1 << 30),
      near: grow >= 1, sway: 1, outStart: treeOutStart, outEnd: treeOutEnd,
      // Plantado por el jugador donde está parado: el suelo, plano.
      groundRadius: (_) => base.length);
  return (
    record: Float32List.fromList(out),
    solids: Float32List.fromList(solid),
  );
}

/// Reparte el parche [key]. [near]: también el sotobosque y las formas
/// sólidas.
SceneryPatch placeScenery(
  TerrainSampler sampler,
  PatchKey key, {
  required bool near,
  PlantMeasures? measures,
  List<SceneryKeepout> keepouts = const [],
  SurfaceOpenings? openings,
}) {
  final config = sampler.config;
  // Nada sobre las bocas de las cuevas (el dueño vio árboles y matas
  // flotando sobre ellas, 2026-12-17).
  final open = openings ?? caveOpeningsOf(config);
  final m = measures ?? measureAllPlants(config.seed);
  final plants = <double>[], rocks = <double>[], under = <double>[];
  final plantIds = <int>[], rockIds = <int>[], underIds = <int>[];
  final solid = <double>[];
  final solidIds = <int>[];
  final top = config.maxElevation;

  // --- Dosel y piedras --------------------------------------------------
  final rng = math.Random(_seedFor(config.seed, key, SceneryLayer.canopy));
  const n = canopyGrid;
  final cell = key.size / n;
  final cellU = cell * config.radius; // ~4,8 u
  final ground = List<Vector3?>.filled(n * n, null);
  final elev = Float64List(n * n);
  final samples = List<TerrainSample?>.filled(n * n, null);
  final rolls = List<List<double>>.generate(n * n, (_) => const []);
  final seeds = Int64List(n * n);
  for (var j = 0; j < n; j++) {
    for (var i = 0; i < n; i++) {
      // Siempre los mismos números por celda, se ponga algo o no.
      final r = [for (var k = 0; k < 7; k++) rng.nextDouble()];
      final seed = rng.nextInt(1 << 30);
      final c = j * n + i;
      rolls[c] = r;
      seeds[c] = seed;
      final dir = key.direction(
        key.u0 + (i + canopyJitter(r[0])) * cell,
        key.v0 + (j + canopyJitter(r[1])) * cell,
      )..normalize();
      final s = sampler.sample(dir.x, dir.y, dir.z);
      samples[c] = s;
      elev[c] = s.elevation * top;
      ground[c] = dir * (config.radius + s.elevation * top);
    }
  }
  double groundRadius(Vector3 dir) =>
      config.radius + sampler.sample(dir.x, dir.y, dir.z).elevation * top;
  // Si la huella de [radius] alrededor de [p] toca una abertura: el
  // centro y 12 puntos del borde (el borde de una grieta angosta; con 6,
  // una piedra corrida por el margen del dosel quedaba sobre una grieta
  // entre dos puntos, 2026-12-18).
  bool overOpening(Vector3 p, Vector3 up, double radius) {
    if (!open.anyNear(p.x, p.y, p.z, radius)) return false;
    final (x, _, z) = frameAround(up, 0);
    for (var k = 0; k < 13; k++) {
      final a = k * math.pi / 6;
      final q = k == 12 ? p : p + (x * math.cos(a) + z * math.sin(a)) * radius;
      final d = q.normalized();
      if (open.openAt(d.x, d.y, d.z, groundRadius(d))) return true;
    }
    return false;
  }

  double slopeAt(int i, int j) {
    final i2 = i < n - 1 ? i + 1 : i - 1, j2 = j < n - 1 ? j + 1 : j - 1;
    final dx = (elev[j * n + i2] - elev[j * n + i]) / cellU;
    final dz = (elev[j2 * n + i] - elev[j * n + i]) / cellU;
    return math.sqrt(dx * dx + dz * dz);
  }

  for (var j = 0; j < n; j++) {
    for (var i = 0; i < n; i++) {
      final c = j * n + i;
      final s = samples[c]!;
      // Nada bajo el agua ni pegado a la orilla (1 u).
      if (elev[c] <= 1.0) continue;
      final r = rolls[c];
      final p = ground[c]!;
      // Los lugares despejados (el claro de práctica): nada.
      if (keepouts.isNotEmpty && SceneryKeepout.any(keepouts, p)) continue;
      final up = p.normalized();
      final yaw = r[4] * 2 * math.pi;
      final density = _forestDensity(p, s.biome);
      final treeChance = (_treeChance[s.biome] ?? 0) * density;
      if (r[2] < treeChance && slopeAt(i, j) <= 0.55) {
        final kind = _pickTree(s.biome, r[5], density, elev[c]);
        final variant = (r[6] * plantVariantsOf(kind)).floor() % plantVariantsOf(kind);
        var scale = 0.8 + 0.4 * r[3];
        if (kind == PlantKind.pine && s.biome == Biome.tundra) scale *= 0.45;
        final pm = m[plantPrototype(kind, variant)];
        if (overOpening(p, up, math.max(1.0, plantFootprint(kind, pm, scale)))) {
          continue;
        }
        final id = sceneryObjectId(key, SceneryLayer.canopy, c);
        _addPlant(plants, solid, m, kind, variant, p, up, yaw, scale, seeds[c],
            near: near, sway: 1, outStart: treeOutStart, outEnd: treeOutEnd,
            groundRadius: groundRadius);
        plantIds.add(id);
        while (solidIds.length * Obstacle.stride < solid.length) {
          solidIds.add(id);
        }
        continue;
      }
      // Piedras: su propia tirada (la de antes era por celdas de ~3,2 u).
      final rockRoll = (r[2] - treeChance) / math.max(1e-9, 1 - treeChance);
      final rockChance = (_rocks[s.biome] ?? 0) * 2.25;
      // En una pared la malla no pasa por la altura exacta del punto: lo
      // puesto ahí flotaría (`scenery_v2.md` §2).
      if (r[2] >= treeChance && rockRoll < rockChance &&
          slopeAt(i, j) <= maxPropSlope) {
        // La mayoría medianas; de vez en cuando una roca enorme.
        final size = r[3];
        final big = size > 0.88;
        final width = big ? 1.8 + (size - 0.88) * 14 : 0.35 + size * 1.2;
        if (overOpening(p, up, 0.9 * width)) continue;
        final rock = addRock(rocks,
            ground: p, up: up, yaw: yaw, width: width, biome: s.biome,
            footDrop: footprintDrop(p, up, 0.9 * width, groundRadius),
            seed: seeds[c], worldSeed: config.seed,
            grass: Vector3(s.color.r, s.color.g, s.color.b));
        final id = sceneryObjectId(key, SceneryLayer.rocks, c);
        rockIds.add(id);
        if (near) {
          // Su poliedro exacto (§20.6): el elipsoide de antes quedaba más
          // chico que la malla en la base y se entraba en las losas.
          Obstacle.rock(rock.base, rock.up, width, rock.variant, yaw)
              .writeTo(solid);
          solidIds.add(id);
        }
      }
    }
  }

  // --- Sotobosque (solo de cerca) ------------------------------------------
  if (near) {
    final urng = math.Random(_seedFor(config.seed, key, SceneryLayer.understory));
    const un = understoryGrid;
    final ucell = key.size / un;
    for (var j = 0; j < un; j++) {
      for (var i = 0; i < un; i++) {
        final r = [for (var k = 0; k < 6; k++) urng.nextDouble()];
        final seed = urng.nextInt(1 << 30);
        // Solo se mira el terreno si la tirada puede poner algo.
        if (r[2] > _maxBushChance) continue;
        final dir = key.direction(
          key.u0 + (i + r[0]) * ucell,
          key.v0 + (j + r[1]) * ucell,
        )..normalize();
        // La pendiente de su celda del dosel: sin matas en las paredes.
        final ci = math.min(((i + r[0]) * ucell / cell).floor(), n - 1);
        final cj = math.min(((j + r[1]) * ucell / cell).floor(), n - 1);
        if (slopeAt(ci, cj) > maxPropSlope) continue;
        final s = sampler.sample(dir.x, dir.y, dir.z);
        if (s.elevation * top <= 0.6) continue;
        final p = dir * (config.radius + s.elevation * top);
        if (keepouts.isNotEmpty && SceneryKeepout.any(keepouts, p)) continue;
        final density = _forestDensity(p, s.biome);
        final kind = _pickBush(s.biome, r[2], density);
        if (kind == null) continue;
        final log = kind == PlantKind.log;
        // Un tronco largo en una ladera quedaría con una punta en el aire.
        if (log && slopeAt(ci, cj) > 0.3) continue;
        final variant = (r[5] * plantVariantsOf(kind)).floor() % plantVariantsOf(kind);
        final scale = 0.8 + 0.45 * r[3];
        if (overOpening(p, p.normalized(),
            plantFootprint(kind, m[plantPrototype(kind, variant)], scale))) {
          continue;
        }
        final id = sceneryObjectId(key, SceneryLayer.understory, j * un + i);
        _addPlant(under, solid, m, kind, variant, p, p.normalized(),
            r[4] * 2 * math.pi, scale, seed,
            // Solo el tronco caído tiene forma sólida.
            near: log,
            // El tronco casi no se mece (pero cuenta como planta para
            // encogerse al irse: `scenery.fmat`, §16.4).
            sway: kind == PlantKind.fern ? 0.6 : log ? 0.02 : 0.35,
            outStart: bushOutStart, outEnd: bushOutEnd,
            groundRadius: groundRadius);
        underIds.add(id);
        while (solidIds.length * Obstacle.stride < solid.length) {
          solidIds.add(id);
        }
      }
    }
  }

  return SceneryPatch(
    plants: Float32List.fromList(plants),
    plantIds: Int64List.fromList(plantIds),
    rocks: Float32List.fromList(rocks),
    rockIds: Int64List.fromList(rockIds),
    understory: Float32List.fromList(under),
    understoryIds: Int64List.fromList(underIds),
    obstacles: Float32List.fromList(solid),
    obstacleIds: Int64List.fromList(solidIds),
  );
}

/// Radio de la huella de una planta (u): lo que toca el suelo. La
/// cúpula (§3.15 de vegetacion_matematica.md), casi todo su ancho; los
/// árboles, el pie del tronco; el resto del sotobosque, media copa.
double plantFootprint(
    PlantKind kind,
    ({double height, double trunkRadius, Vector3 crownCenter, Vector3 crownRadii}) m,
    double scale) {
  if (isDomeBush(kind)) {
    return 0.45 * m.height * wwBushScale * scale;
  }
  if (kind.isTree) return 1.6 * m.trunkRadius * scale;
  if (kind == PlantKind.log) return m.trunkRadius * scale;
  return 0.6 * math.max(m.crownRadii.x, m.crownRadii.z) * scale;
}

/// Cuánto se hunde la base de una planta bajo el suelo del punto [p]
/// (u, por [u]): lo que baja el suelo en su huella ([footprintDrop]) más un margen:
/// 0,17 del alto de la cúpula o 0,05·escala.
double plantSink(
    PlantKind kind,
    ({double height, double trunkRadius, Vector3 crownCenter, Vector3 crownRadii}) m,
    double scale,
    double sy,
    Vector3 p,
    Vector3 u,
    double Function(Vector3 dir) groundRadius) {
  final dome = isDomeBush(kind);
  final drop = footprintDrop(p, u, plantFootprint(kind, m, scale), groundRadius,
      exact: dome || kind == PlantKind.fern);
  // La cúpula: 0,15 de su alto más la punta del núcleo (~0,01·H) y lo
  // que el relieve fino baja entre las 6 muestras (hasta ~0,05 u; con 12
  // muestras costaba 4,5 ms más por parche).
  return drop +
      (dome ? 0.17 * m.height * wwBushScale * sy + 0.06 : 0.05 * scale) +
      (kind == PlantKind.fern ? fernFloat * m.height * sy : 0);
}

/// Hasta dónde sobre su pie empiezan las frondas del helecho (en altos):
/// sus tarjetas salen a 0,26 del alto y lo dejaban flotando ~0,13 u. Se
/// hunde eso, con la bajada del suelo medida en 6 puntos de su huella
/// (sus frondas son anchas; 2026-12-17; test: no menos que la malla).
const fernFloat = 0.27;

/// Cuánto baja el suelo bajo [p] en el borde de una huella de [radius].
/// Por defecto, la pendiente del plano de 2 muestras (a [radius] por cada
/// eje) por el radio: con 6 muestras en el borde para todo, el reparto
/// tardaba el doble (5,4 → 10,6 ms por parche). [exact]: lo más bajo de
/// 6 muestras en el borde (la cúpula, que se ve entera: con el plano le
/// faltaban hasta 0,04 u). Lo que baja entre medio lo cubre el margen de
/// quien la usa.
double footprintDrop(Vector3 p, Vector3 u, double radius,
    double Function(Vector3 dir) groundRadius, {bool exact = false}) {
  final (x, _, z) = frameAround(u, 0);
  final here = p.length;
  if (!exact) {
    final dx = groundRadius((p + x * radius).normalized()) - here;
    final dz = groundRadius((p + z * radius).normalized()) - here;
    return math.sqrt(dx * dx + dz * dz);
  }
  var drop = 0.0;
  for (var k = 0; k < 6; k++) {
    final a = k * math.pi / 3;
    final q = p + (x * math.cos(a) + z * math.sin(a)) * radius;
    drop = math.max(drop, here - groundRadius(q.normalized()));
  }
  return drop;
}

/// Registro de una planta (y su forma sólida si [near]).
void _addPlant(
  List<double> out,
  List<double> solid,
  PlantMeasures measures,
  PlantKind kind,
  int variant,
  Vector3 p,
  Vector3 up,
  double yaw,
  double scale,
  int seed, {
  required bool near,
  required double sway,
  required double outStart,
  required double outEnd,
  required double Function(Vector3 dir) groundRadius,
}) {
  final proto = plantPrototype(kind, variant);
  final m = measures[proto];
  final (x, u, z) = frameAround(up, yaw);
  final rng = math.Random(seed);
  // Cada planta, de un verde algo distinto.
  final tint = Vector3(0.92 + 0.16 * rng.nextDouble(),
      0.92 + 0.16 * rng.nextDouble(), 0.92 + 0.12 * rng.nextDouble());
  // Estirada a lo alto o achatada: con una o dos variantes por especie,
  // así no hay dos iguales (`scenery_v2.md` §13).
  final stretch = 0.85 + 0.3 * rng.nextDouble();
  final sy = scale * stretch;
  // Se hunde lo que baja el suelo en su huella más un margen: en una
  // ladera el pie no queda en el aire (`scenery_v2.md` §2). La cúpula,
  // 0,15 de su alto (flotaba con el borde de abajo despegado).
  final base = p - u * plantSink(kind, m, scale, sy, p, u, groundRadius);
  addMatrix(out, x, u, z, scale, base, upScale: sy);
  out
    ..addAll([0, outStart, outEnd, 0])
    ..addAll([tint.x, tint.y, tint.z, 0])
    // x: el alto de la planta en su modelo (el peso del viento por altura,
    // §24.1: el pie quieto); w: cuánto se mece.
    ..addAll([m.height, 0, 0, sway])
    ..addAll([
      proto.toDouble(),
      m.height * sy,
      m.trunkRadius * scale,
      kind == PlantKind.berryBush ? 1 : 0,
    ]);
  if (near && kind == PlantKind.log) {
    // Cápsula acostada a lo largo del tronco (§16.3).
    final rad = m.trunkRadius * scale;
    final half = m.crownRadii.x * scale;
    Obstacle(base + u * (rad * 0.8 * stretch), x, rad,
            halfLength: math.max(0, half - rad))
        .writeTo(solid);
    return;
  }
  if (!near || !kind.isTree) return;
  // Tronco (algo más angosto que lo visible) y la copa.
  final crownLow = (m.crownCenter.y - m.crownRadii.y) * sy;
  Obstacle(base + u * (crownLow * 0.5), u, m.trunkRadius * scale * 0.9,
          halfLength: math.max(0, crownLow * 0.5 - m.trunkRadius * scale))
      .writeTo(solid);
  final cr = math.max(m.crownRadii.x, m.crownRadii.z) * 0.8 * scale;
  Obstacle(base + u * (m.crownCenter.y * sy), u, cr,
          squash: m.crownRadii.y * 0.8 * sy / cr)
      .writeTo(solid);
}

// --- Biomas ----------------------------------------------------------------

/// Probabilidad de árbol por celda del dosel (antes de la densidad).
const _treeChance = <Biome, double>{
  Biome.forest: 0.93,
  Biome.coldForest: 0.9,
  Biome.swamp: 0.2,
  Biome.hills: 0.09,
  Biome.meadow: 0.06,
  Biome.tundra: 0.04,
  Biome.dryGrass: 0.035,
};

/// Piedras por celda de ~3,2 u (como antes; el dosel lo escala).
const _rocks = <Biome, double>{
  Biome.hills: 0.09,
  Biome.rock: 0.07,
  Biome.cliffs: 0.05,
  Biome.plateau: 0.05,
  Biome.tundra: 0.045,
  Biome.dryGrass: 0.035,
  Biome.meadow: 0.025,
  Biome.forest: 0.02,
  Biome.coldForest: 0.03,
  Biome.snow: 0.012,
};

/// Alfombra de copas (`scenery_v2.md` §19): qué tanto tapan las copas
/// el suelo en [p] (posición en el mundo, sobre el terreno) y qué parte
/// son pinos, con la misma regla del reparto (bioma, densidad del bosque,
/// sin árboles bajo el agua ni pegados a la orilla) pero sin tiradas: el
/// promedio de lo que pondría el dosel. [height]: altura sobre el mar (u).
({double cover, double pine}) canopyCover(Vector3 p, Biome biome, double height) {
  if (height <= 1.0) return (cover: 0.0, pine: 0.0);
  final chance = (_treeChance[biome] ?? 0) * _forestDensity(p, biome);
  if (chance <= 0) return (cover: 0.0, pine: 0.0);
  // Una copa de ~3 u de radio tapa más que su celda de 4,8 u: con el
  // bosque cerrado (0,93) el suelo no se ve. La tundra, pinos enanos.
  final reach = biome == Biome.tundra ? 0.3 : 1.25;
  final pine = switch (biome) {
    Biome.coldForest => 0.75,
    Biome.hills => 0.5,
    Biome.tundra => 1.0,
    _ => 0.0,
  };
  return (cover: math.min(1.0, chance * reach), pine: pine);
}

/// De trabajo, uno por isolate (`rendimiento.md` §10.21).
final Vector3 _noisePoint = Vector3.zero();

/// Bosque cerrado, abierto y claros (`scenery_v2.md` §2): un ruido de
/// ~300 u. En los prados, arboledas (manchas de árboles).
double _forestDensity(Vector3 p, Biome biome) {
  final q = _noisePoint;
  q
    ..setFrom(p)
    ..scale(1.0 / 300);
  final wide = _valueNoise(q);
  q
    ..setFrom(p)
    ..scale(1.0 / 90);
  q.setValues(q.x + 7, q.y + 7, q.z + 7);
  final n = wide * 0.7 + _valueNoise(q) * 0.3;
  switch (biome) {
    case Biome.forest:
    case Biome.coldForest:
      // < 0,3 claro, 0,3–0,5 abierto, > 0,5 cerrado (§16.3).
      if (n < 0.3) return _smooth(0.24, 0.3, n) * 0.53;
      if (n < 0.5) return 0.53 + _smooth(0.42, 0.5, n) * 0.47;
      return 1;
    case Biome.meadow:
    case Biome.dryGrass:
    case Biome.hills:
      final g = _smooth(0.45, 0.75, n);
      return 2.4 * g * g;
    default:
      return 1;
  }
}

PlantKind _pickTree(Biome biome, double roll, double density, double height) {
  // Junto al agua, sauces.
  if (height < 4 &&
      (biome == Biome.swamp || biome == Biome.meadow || biome == Biome.forest) &&
      roll < 0.5) {
    return PlantKind.willow;
  }
  switch (biome) {
    case Biome.forest:
      if (density >= 0.99) {
        return roll < 0.75
            ? PlantKind.tallForest
            : roll < 0.9
            ? PlantKind.oak
            : PlantKind.birch;
      }
      return roll < 0.45
          ? PlantKind.oak
          : roll < 0.8
          ? PlantKind.tallForest
          : PlantKind.birch;
    case Biome.coldForest:
      return roll < 0.75 ? PlantKind.pine : PlantKind.birch;
    case Biome.swamp:
      return roll < 0.6
          ? PlantKind.willow
          : roll < 0.85
          ? PlantKind.tallForest
          : PlantKind.birch;
    case Biome.hills:
      return roll < 0.5 ? PlantKind.pine : PlantKind.oak;
    case Biome.meadow:
      return roll < 0.6 ? PlantKind.oak : PlantKind.birch;
    case Biome.tundra:
      return PlantKind.pine;
    default:
      return PlantKind.oak;
  }
}

const _maxBushChance = 0.34;

PlantKind? _pickBush(Biome biome, double roll, double density) {
  // Tiradas acumuladas por bioma: helecho, mata, bayas, seca y tronco
  // caído (§16.3). En el bosque abierto y el borde de los claros llega
  // más luz: más matas.
  final open = 1 - density.clamp(0.0, 1.0);
  final (fern, round, berry, dry, log) = switch (biome) {
    Biome.forest => (0.04 + 0.14 * density, 0.05 + 0.06 * open, 0.03, 0.0, 0.012),
    Biome.coldForest => (0.03 + 0.08 * density, 0.03 + 0.04 * open, 0.0, 0.0, 0.015),
    Biome.swamp => (0.12, 0.04, 0.0, 0.0, 0.01),
    Biome.meadow => (0.0, 0.025, 0.02, 0.0, 0.0),
    Biome.hills => (0.0, 0.03, 0.01, 0.0, 0.0),
    Biome.dryGrass => (0.0, 0.0, 0.0, 0.04, 0.0),
    Biome.plateau => (0.0, 0.0, 0.0, 0.03, 0.0),
    Biome.tundra => (0.0, 0.0, 0.0, 0.02, 0.0),
    _ => (0.0, 0.0, 0.0, 0.0, 0.0),
  };
  var acc = fern;
  if (roll < acc) return PlantKind.fern;
  acc += round;
  if (roll < acc) return PlantKind.roundBush;
  acc += berry;
  if (roll < acc) return PlantKind.berryBush;
  acc += dry;
  if (roll < acc) return PlantKind.dryBush;
  acc += log;
  if (roll < acc) return PlantKind.log;
  return null;
}

/// Semilla de una capa de un parche: aritmética fija (igual en todas las
/// máquinas y ejecuciones; `Object.hash` no lo promete).
int _seedFor(int seed, PatchKey k, int layer) =>
    ((seed * 73856093) ^
        (k.face * 19349663) ^
        (k.level * 83492791) ^
        (k.x * 2654435761) ^
        (k.y * 40503) ^
        (layer * 1000003)) &
    0x3fffffff;

double _smooth(double e0, double e1, double x) {
  final t = ((x - e0) / (e1 - e0)).clamp(0.0, 1.0);
  return t * t * (3 - 2 * t);
}

/// Ruido de valor 3D (0..1), fijo (no depende de la semilla: la forma de
/// los bosques ya la da el bioma, que sí depende).
double _valueNoise(Vector3 p) {
  final ix = p.x.floor(), iy = p.y.floor(), iz = p.z.floor();
  final fx = p.x - ix, fy = p.y - iy, fz = p.z - iz;
  final ux = fx * fx * (3 - 2 * fx);
  final uy = fy * fy * (3 - 2 * fy);
  final uz = fz * fz * (3 - 2 * fz);
  double h(int a, int b, int c) {
    var n = (a * 73856093) ^ (b * 19349663) ^ (c * 83492791);
    n = (n ^ (n >> 13)) * 1274126177;
    n = n ^ (n >> 16);
    return (n & 0xffff) / 0xffff;
  }

  double lerp(double a, double b, double t) => a + (b - a) * t;
  return lerp(
    lerp(lerp(h(ix, iy, iz), h(ix + 1, iy, iz), ux),
        lerp(h(ix, iy + 1, iz), h(ix + 1, iy + 1, iz), ux), uy),
    lerp(lerp(h(ix, iy, iz + 1), h(ix + 1, iy, iz + 1), ux),
        lerp(h(ix, iy + 1, iz + 1), h(ix + 1, iy + 1, iz + 1), ux), uy),
    uz,
  );
}
