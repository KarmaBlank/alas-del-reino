import 'dart:math' as math;

import 'package:vector_math/vector_math.dart';

import 'package:alas_del_reino/features/colossi/domain/titan_forms.dart';
import 'package:alas_del_reino/features/creatures/data/creature_mesh.dart';
import 'package:alas_del_reino/features/creatures/domain/body/creature_body.dart';
import 'package:alas_del_reino/features/creatures/domain/creature_genome.dart';
import 'package:alas_del_reino/features/creatures/domain/planet_codex.dart';
import 'package:alas_del_reino/features/digging/domain/cave_geology.dart';
import 'package:alas_del_reino/features/digging/domain/cave_network.dart';
import 'package:alas_del_reino/features/digging/domain/phreatic_gallery.dart';
import 'package:alas_del_reino/features/planet/domain/planet_config.dart';
import 'package:alas_del_reino/features/planet/domain/terrain_lod.dart';
import 'package:alas_del_reino/features/planet/domain/terrain_sampler.dart';
import 'package:alas_del_reino/features/planet/domain/worldgen/atlas_builder.dart';
import 'package:alas_del_reino/features/scenery/data/scenery_placement.dart';
import 'package:alas_del_reino/features/vegetation/data/grass_tile_mesh.dart';
import 'package:alas_del_reino/features/villages/domain/village_planner.dart';
import 'package:alas_del_reino/features/creatures/domain/body/verlet_chain.dart';
import 'package:alas_del_reino/features/wildlife/domain/fauna_bridge.dart';
import 'package:alas_del_reino/features/wildlife/domain/fauna_species.dart';
import 'package:alas_del_reino/features/wildlife/domain/game_animals.dart';

/// La huella del mundo: un número por cada cosa que sale de la semilla.
/// Corre igual en Dart y en C#; si un renglón no coincide, esa parte del
/// mundo no es la misma (`tools/huella.sh`).
class Huella {
  Huella(this.name);
  final String name;
  int hash = 0x811C9DC5, count = 0;
  double sum = 0;

  void n(double x) {
    count++;
    sum += x;
    i((x * 1000).round());
  }

  void i(int x) {
    hash = ((hash ^ (x & 0xFFFF)) * 0x01000193) & 0xFFFFFFFF;
    hash = ((hash ^ ((x >> 16) & 0xFFFF)) * 0x01000193) & 0xFFFFFFFF;
  }

  void s(String x) {
    count++;
    for (final c in x.codeUnits) {
      i(c);
    }
  }

  void all(List<double> xs) {
    for (final x in xs) {
      n(x);
    }
  }

  void show() {
    // ignore: avoid_print
    print('HUELLA $name: $hash de $count, suma ${sum.toStringAsFixed(2)}');
  }
}

void main() {
  final h = Huella('hash');
  for (final r in [(0, 20, 24), (1, 5, 40), (-1, 2, 3)]) {
    h.i(r.hashCode);
  }
  for (final x in [0, 1, -1, 65536, 1 << 40, 123456789012345]) {
    h.i(x.hashCode);
  }
  for (final x in [0.0, 1.0, 2.5, -3.75]) {
    h.i(x.hashCode);
  }
  for (final x in ['', 'a', 'piñón', 'suelo_piedra']) {
    h.i(x.hashCode);
  }
  h.i(true.hashCode);
  h.show();
  for (final seed in [42, 7]) {
    final bare = PlanetConfig(seed: seed);
    final rnd = math.Random(5);
    (double, double, double) dir() {
      final z = rnd.nextDouble() * 2 - 1, a = rnd.nextDouble() * 2 * math.pi;
      final r = math.sqrt(1 - z * z);
      return (r * math.cos(a), r * math.sin(a), z);
    }

    final config = bare.withAtlas(AtlasBuilder.build(bare));
    final sampler = TerrainSampler(config);
    final land = Huella('$seed terreno');
    for (var k = 0; k < 4000; k++) {
      final d = dir();
      final t = sampler.sample(d.$1, d.$2, d.$3);
      land.n(t.elevation * 1000);
      land.n(t.moisture);
      land.i(t.biome.index);
    }
    land.show();

    final geo = CaveGeology(seed, config.radius);
    final rock = Huella('$seed estratos y grietas');
    for (var k = 0; k < 2000; k++) {
      final d = dir();
      final r = config.radius - 30 * rnd.nextDouble();
      rock.n(geo.strataHeight(d.$1 * r, d.$2 * r, d.$3 * r));
      rock.n(geo.fractureAt(d.$1 * r, d.$2 * r, d.$3 * r).distance);
    }
    rock.show();
    final caves = Huella('$seed galerías');
    for (var k = 0; k < 12; k++) {
      final d = dir();
      final r = config.radius - 25;
      final g = PhreaticGallery(geo, d.$1 * r, d.$2 * r, d.$3 * r);
      for (final (a, b) in g.axis) {
        caves.n(a);
        caves.n(b);
      }
      for (var j = 0; j < 60; j++) {
        final p = g.pointAt(rnd.nextDouble() * 40 - 20, rnd.nextDouble() * 6 - 3, -2 * rnd.nextDouble());
        caves.n(g.distance(p.$1, p.$2, p.$3));
      }
    }
    caves.show();

    final nets = Huella('$seed redes de cuevas');
    double ground(double x, double y, double z) => config.radius + 40;
    for (final region in [(0, 20, 24), (2, 10, 30), (1, 5, 40), (3, 33, 12), (5, 24, 24)]) {
      final net = CaveNetwork(geo, region, ground);
      nets.i(net.pieces.length);
      for (final p in net.pieces) {
        nets.i(p.kind.index);
        for (final (x, y, z) in p.axis) {
          nets.n(x);
          nets.n(y);
          nets.n(z);
        }
      }
      for (final (x, y, z) in net.mouths) {
        nets.n(x + y + z);
      }
    }
    nets.show();

    final towns = Huella('$seed aldeas');
    for (final v in VillagePlanner.build(config).villages) {
      towns.s(v.name);
      towns.i(v.buildings.length);
      for (final p in v.people) {
        towns.s(p.name);
      }
    }
    towns.show();

    final codex = Huella('$seed criaturas');
    for (final c in PlanetCodex.generate(seed).species) {
      codex.s(c.name);
      codex.n(c.minSize);
      codex.n(c.maxSize);
      codex.n(c.legLength);
      codex.n(c.tailLength);
      codex.n(c.neckLength);
      codex.i(c.palette.base);
      codex.i(c.mount.index);
      codex.i(c.plan.index);
    }
    codex.show();
    final titans = Huella('$seed titanes');
    final forms = TitanForms.generate(seed);
    for (final f in forms.values) {
      titans.n(f.scale);
      titans.n(f.shellL);
      titans.n(f.dims.spineL);
      titans.n(f.dims.legScale);
    }
    titans.show();

    final trees = Huella('$seed árboles y piedras');
    final measures = measureAllPlants(seed);
    for (var k = 0; k < 24; k++) {
      final p = placeScenery(sampler, PatchKey(k % 6, 7, 20 + k * 3, 90 - k), near: k.isEven, measures: measures);
      trees.all(p.plants);
      trees.all(p.rocks);
      trees.all(p.understory);
      trees.all(p.obstacles);
    }
    trees.show();
  }
  for (final k in AnimalKind.values) {
    final sp = FaunaSpecies.of(k);
    if (sp == null) continue;
    final g = CreatureGenome(sp, FaunaSpecies.meshSeed);
    final skin = Huella('malla de ${k.name}');
    final mesh = CreatureMesh(g);
    skin.all(mesh.main.interleaved());
    skin.all(mesh.restFrames);
    skin.show();
    final move = Huella('cuerpo de ${k.name}');
    final body = CreatureBody(g);
    for (var j = 0; j < 180; j++) {
      body.desiredVelocity.setValues(0, 0, j < 90 ? 0 : 1.2);
      body.step(1 / 60);
      if (j % 30 == 29) move.all(body.frames);
    }
    move.show();
    // Quieto en una ladera suave, como en las fotos: el puente lo sostiene.
    for (final rate in [1, 3]) {
      final still = Huella('${k.name} quieto x$rate');
// En el sitio de las fotos, a 12 500 u del centro: ahí los números
      // tienen saltos de un milímetro.
      final spot = Vector3(11685.0390625, -4431.99072265625, -268.55889892578125);
      final n = Vector3(0.9656838, -0.2491064, -0.0735)..normalize();
      Vector3 at(Vector3 p) {
        final d = p.normalized();
        return d * (spot.dot(n) / d.dot(n));
      }
      LocalGround patch(Vector3 p, double reach) =>
          LocalGround.fit(p, at, up: p.normalized(), reach: reach);
      final way = Vector3(-0.02297167293727398, 0.000014238680705602746, -0.9997361302375793);
      final b = CreatureBody(g, position: spot, heading: way, ground: patch(spot, 0.6))
        ..footQuery = at
        ..groundSource = patch;
      final a = FaunaInput(1, k)
        ..position.setFrom(spot)
        ..heading.setFrom(way);
      for (var j = 0; j < 150 * rate; j++) {
        FaunaBridge.drive(a, b, dt: 1 / 60 / rate);
        if (j % rate == 0) b.step(1 / 60);
      }
      still.all(b.frames);
      still.n(b.center.x);
      still.n(b.center.z);
      final turned = math.acos((b.forward.dot(way)).clamp(-1.0, 1.0)) * 57.3;
      still.n(turned);
      still.show();
      // ignore: avoid_print
      print('HUELLA ${k.name} x$rate se giró ${turned.toStringAsFixed(1)}°');
    }
  }
  final grass = Huella('brizna');
  final m = buildGrassTileMesh(quadSize: 1.2, maxRank: 1);
  grass.all(m.positions);
  grass.all(m.normals);
  grass.all(m.uvs1);
  grass.all(m.tangents);
  grass.show();
}
