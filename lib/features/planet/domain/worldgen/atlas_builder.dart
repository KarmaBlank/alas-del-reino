import 'dart:math' as math;
import 'dart:typed_data';

import 'package:vector_math/vector_math.dart';

import '../planet_config.dart';
import '../terrain_sampler.dart';
import '../world_atlas.dart';
import 'continents.dart';

/// Un grupo de puntos de interés que van juntos (un lago con su cascada y
/// su poza, un volcán con su lago cráter). El primero es el principal; en
/// los demás, [Landmark.parent] es el índice dentro del grupo.
class LandmarkGroup {
  const LandmarkGroup(this.items);
  final List<Landmark> items;
  Landmark get main => items.first;
}

/// Lo que propone una celda (`worldgen.md` §12.1).
class CellProposal {
  const CellProposal(this.cell, this.groups, this.chosen, this.sites);
  final int cell;

  /// Candidatos en orden de preferencia (el último suele ser el monolito
  /// de reserva, para la garantía de vista).
  final List<LandmarkGroup> groups;

  /// Si la celda tira un punto de interés (si no, sus candidatos solo se
  /// usan para la garantía de vista).
  final bool chosen;
  final List<Site> sites;
}

/// Arma el [WorldAtlas] de una semilla. Pensado en dos pasos para
/// repartirse en isolates: [proposeFace] (lo caro, una cara del cubo por
/// isolate) y [assemble] (lo que necesita ver todo el planeta, barato).
abstract final class AtlasBuilder {
  /// Distancia mínima entre dos principales, y entre dos del mismo tipo.
  static const minSpacing = 600.0;
  static const minSpacingSameKind = 900.0;

  /// Hasta dónde se mira para la garantía de vista, y a qué altura.
  static const viewRange = 1500.0;
  static const viewEye = 60.0;

  /// Todo en el hilo actual (tests y herramientas).
  static WorldAtlas build(PlanetConfig config) => assemble(
    config,
    [for (var f = 0; f < 6; f++) ...proposeFace(config, f)],
  );

  // ---------------------------------------------------------------------
  // Paso 1: candidatos por celda.

  static List<CellProposal> proposeFace(PlanetConfig config, int face) {
    final sampler = TerrainSampler(config.withAtlas(null));
    const n = WorldAtlas.cellsPerFace;
    return [
      for (var c = face * n * n; c < (face + 1) * n * n; c++)
        _Cell(sampler, c).propose(),
    ];
  }

  // ---------------------------------------------------------------------
  // Paso 2: elegir, respetar distancias, garantizar la vista y los sitios.

  static WorldAtlas assemble(PlanetConfig config, List<CellProposal> cells) {
    final sampler = TerrainSampler(config.withAtlas(null));
    final radius = config.radius;
    final seed = config.seed;
    cells.sort((a, b) => a.cell.compareTo(b.cell));
    final landmarks = <Landmark>[];
    final grid = SpatialHash(radius);
    final mains = <int>[];

    bool fits(Landmark l, {required bool sameKindRule}) {
      for (final list in grid.around(l.x, l.y, l.z, minSpacingSameKind)) {
        for (final i in list) {
          final o = landmarks[i];
          final d = _dist(l, o.x, o.y, o.z, radius);
          if (d < minSpacing) return false;
          if (sameKindRule && o.kind == l.kind && d < minSpacingSameKind) {
            return false;
          }
        }
      }
      return true;
    }

    void accept(LandmarkGroup g) {
      final base = landmarks.length;
      for (final l in g.items) {
        landmarks.add(l.parent >= 0 ? _reparent(l, base + l.parent) : l);
      }
      mains.add(base);
      grid.add(base, g.main.x, g.main.y, g.main.z);
    }

    for (final p in cells) {
      if (!p.chosen) continue;
      for (final g in p.groups) {
        if (fits(g.main, sameKindRule: true)) {
          accept(g);
          break;
        }
      }
    }

    // Garantía de vista: puntos de tierra al azar a 60 u del suelo.
    final byCell = {for (final p in cells) p.cell: p};
    final rng = math.Random(seed * 131 + 7);
    for (var tries = 0, checked = 0; checked < 2000 && tries < 20000; tries++) {
      final d = _randomDir(rng);
      final h = sampler.groundHeight(d.x, d.y, d.z);
      if (h <= 0) continue;
      checked++;
      if (sees(d, h, landmarks, grid, radius)) continue;
      final p = byCell[WorldAtlas.cellOf(d.x, d.y, d.z)];
      if (p == null) continue;
      for (final g in p.groups) {
        if (fits(g.main, sameKindRule: false)) {
          accept(g);
          break;
        }
      }
    }

    final continents = sampler.plates;
    final sites = _sites(config, cells, landmarks, mains, continents);
    return WorldAtlas(
      seed: seed,
      radius: radius,
      landmarks: landmarks,
      sites: sites,
      continents: continents,
    );
  }

  /// Si desde [d] (suelo a [h] u), a 60 u de altura, se ve algún punto de
  /// interés: a ≤ 1500 u y sobre el horizonte.
  static bool sees(Vector3 d, double h, List<Landmark> landmarks,
      SpatialHash grid, double radius) {
    final eye = math.max(h, 0) + viewEye;
    final eyeReach = math.sqrt(2 * radius * eye);
    for (final list in grid.around(d.x, d.y, d.z, viewRange)) {
      for (final i in list) {
        final l = landmarks[i];
        final dist = _dist(l, d.x, d.y, d.z, radius);
        if (dist > viewRange) continue;
        final reach = eyeReach + math.sqrt(2 * radius * math.max(l.topHeight, 1));
        if (dist <= reach) return true;
      }
    }
    return false;
  }

  static Landmark _reparent(Landmark l, int parent) => Landmark(
    kind: l.kind, x: l.x, y: l.y, z: l.z, radius: l.radius,
    topHeight: l.topHeight, continentId: l.continentId, a: l.a, b: l.b,
    c: l.c, d: l.d, path: l.path, parent: parent, anchors: l.anchors,
  );

  static List<Site> _sites(PlanetConfig config, List<CellProposal> cells,
      List<Landmark> landmarks, List<int> mains, Continents continents) {
    final radius = config.radius;
    math.Random rngOf(int id) => math.Random(config.seed * 7349 + id * 31 + 3);
    final sites = <Site>[];

    // De los puntos de interés: nidos, santuarios y ruinas.
    for (final i in mains) {
      final l = landmarks[i];
      final rng = rngOf(i);
      final char = continents.plates[l.continentId].character;
      Anchor? anchor(AnchorKind k) {
        for (final a in l.anchors) {
          if (a.kind == k) return a;
        }
        return null;
      }

      void add(SiteKind k, Anchor? a, double r) {
        if (a == null) return;
        sites.add(Site(kind: k, x: a.x, y: a.y, z: a.z, radius: r,
            flatness: 0, height: a.height, landmarkId: i));
      }

      switch (l.kind) {
        case LandmarkKind.spire:
          if (char == ContinentCharacter.highlands ||
              char == ContinentCharacter.fjords ||
              rng.nextDouble() < 0.5) {
            add(SiteKind.nest, anchor(AnchorKind.top), 8);
          }
          if (rng.nextDouble() < 0.3) add(SiteKind.ruin, anchor(AnchorKind.foot), 80);
        case LandmarkKind.flagshipIsland:
          add(SiteKind.sanctuary, anchor(AnchorKind.top), 20);
          if (rng.nextDouble() < 0.35) add(SiteKind.ruin, anchor(AnchorKind.top), 60);
        case LandmarkKind.arch:
          if (rng.nextDouble() < 0.5) add(SiteKind.sanctuary, anchor(AnchorKind.top), 6);
        case LandmarkKind.canyon:
          if (rng.nextDouble() < 0.35) add(SiteKind.ruin, anchor(AnchorKind.top), 70);
        case LandmarkKind.volcano:
          add(SiteKind.sanctuary, anchor(AnchorKind.top), 12);
        case LandmarkKind.mountainLake:
          if (rng.nextDouble() < 0.2) add(SiteKind.sanctuary, anchor(AnchorKind.shore), 10);
        case LandmarkKind.seaStack:
          if (rng.nextDouble() < 0.3) add(SiteKind.nest, anchor(AnchorKind.top), 6);
        case LandmarkKind.waterfall:
          break;
      }
    }

    // De las celdas: asentamientos, pistas, arenas, árboles gigantes. Lejos
    // de los puntos de interés que cambian el terreno.
    final all = SpatialHash(radius);
    for (var i = 0; i < landmarks.length; i++) {
      all.add(i, landmarks[i].x, landmarks[i].y, landmarks[i].z);
    }
    bool clear(Site s) {
      for (final list in all.around(s.x, s.y, s.z, 900)) {
        for (final l in list.map((i) => landmarks[i])) {
          if (!l.shapesTerrain && l.kind != LandmarkKind.arch) continue;
          if (_dist(l, s.x, s.y, s.z, radius) < l.radius * 1.4 + s.radius) {
            return false;
          }
        }
      }
      return true;
    }

    final settlements = <Site>[];
    for (final p in cells) {
      for (final s in p.sites) {
        if (!clear(s)) continue;
        if (s.kind == SiteKind.settlement) {
          var close = false;
          for (final o in settlements) {
            if (_dist2(o, s, radius) < 400) {
              close = true;
              break;
            }
          }
          if (close) continue;
          settlements.add(s);
        }
        sites.add(s);
      }
    }

    // Ciudades: 5–8 sitios grandes, lejos entre sí, uno en el inicio.
    final rng = rngOf(-1);
    final want = 5 + rng.nextInt(4);
    final ranked = [...settlements]
      ..sort((a, b) => (b.flatness + b.radius / 400)
          .compareTo(a.flatness + a.radius / 400));
    final cities = <Site>[];
    for (final s in ranked) {
      if (continents.continentAt(s.x, s.y, s.z).id == continents.startId) {
        cities.add(s);
        break;
      }
    }
    for (final s in ranked) {
      if (cities.length >= want) break;
      if (cities.contains(s)) continue;
      if (cities.every((c) => _dist2(c, s, radius) > 3000)) cities.add(s);
    }
    for (final c in cities) {
      c.radius = 200;
    }

    // Ruinas: al menos dos por continente con tierra.
    for (final cont in continents.plates) {
      if (cont.character == ContinentCharacter.openSea) continue;
      var count = sites
          .where((s) =>
              s.kind == SiteKind.ruin &&
              continents.continentAt(s.x, s.y, s.z).id == cont.id)
          .length;
      if (count >= 2) continue;
      for (final i in mains) {
        if (count >= 2) break;
        final l = landmarks[i];
        if (l.continentId != cont.id || l.anchors.isEmpty) continue;
        if (sites.any((s) => s.kind == SiteKind.ruin && s.landmarkId == i)) {
          continue;
        }
        final a = l.anchors.last;
        sites.add(Site(kind: SiteKind.ruin, x: a.x, y: a.y, z: a.z,
            radius: 60, flatness: 0, height: a.height, landmarkId: i));
        count++;
      }
      for (final s in settlements) {
        if (count >= 2) break;
        if (continents.continentAt(s.x, s.y, s.z).id != cont.id) continue;
        if (cities.contains(s)) continue;
        sites.add(Site(kind: SiteKind.ruin, x: s.x, y: s.y, z: s.z,
            radius: s.radius, flatness: s.flatness, height: s.height));
        count++;
      }
    }
    return sites;
  }

  static double _dist(Landmark l, double x, double y, double z, double r) {
    final dx = l.x - x, dy = l.y - y, dz = l.z - z;
    return math.sqrt(dx * dx + dy * dy + dz * dz) * r;
  }

  static double _dist2(Site a, Site b, double r) {
    final dx = a.x - b.x, dy = a.y - b.y, dz = a.z - b.z;
    return math.sqrt(dx * dx + dy * dy + dz * dz) * r;
  }

  static Vector3 _randomDir(math.Random rng) {
    while (true) {
      final v = Vector3(rng.nextDouble() * 2 - 1, rng.nextDouble() * 2 - 1,
          rng.nextDouble() * 2 - 1);
      final l = v.length2;
      if (l > 0.01 && l <= 1) return v..normalize();
    }
  }

  static (Vector3, Vector3) _basis(Vector3 n) {
    final helper = n.y.abs() < 0.9 ? Vector3(0, 1, 0) : Vector3(1, 0, 0);
    final e1 = n.cross(helper)..normalize();
    final e2 = n.cross(e1)..normalize();
    return (e1, e2);
  }
}

/// Las pruebas de una celda (5 × 5 muestras de la forma grande).
class _Cell {
  _Cell(this.s, this.cell)
    : rng = math.Random(
        ((s.config.seed * 73856093) ^ (cell * 19349663)) & 0x7fffffff,
      ),
      radius = s.config.radius {
    for (var a = 0; a < 5; a++) {
      for (var b = 0; b < 5; b++) {
        final d = WorldAtlas.cellPoint(cell, (a + 0.5) / 5, (b + 0.5) / 5);
        dirs.add(d);
        hs.add(s.groundHeight(d.x, d.y, d.z));
      }
    }
    final center = WorldAtlas.cellPoint(cell, 0.5, 0.5);
    continent = s.plates.continentAt(center.x, center.y, center.z);
    spacing = (dirs[0] - dirs[1]).length * radius;
    land = hs.where((h) => h > 0).length;
  }

  final TerrainSampler s;
  final int cell;
  final math.Random rng;
  final double radius;
  final dirs = <Vector3>[];
  final hs = <double>[];
  late final Continent continent;
  late final double spacing;
  late final int land;

  ContinentCharacter get char => continent.character;
  double h(Vector3 d) => s.groundHeight(d.x, d.y, d.z);
  double range(double a, double b) => a + (b - a) * rng.nextDouble();

  /// Mueve [d] [dist] u hacia la tangente [t].
  Vector3 move(Vector3 d, Vector3 t, double dist) =>
      (d + t * (dist / radius))..normalize();

  Vector3 tangent(Vector3 d, double angle) {
    final (e1, e2) = AtlasBuilder._basis(d);
    return e1 * math.cos(angle) + e2 * math.sin(angle);
  }

  /// La mayor diferencia con los vecinos de la rejilla (pendiente).
  double roughness(int i) {
    final a = i ~/ 5, b = i % 5;
    var m = 0.0;
    for (final (da, db) in const [(1, 0), (-1, 0), (0, 1), (0, -1)]) {
      final na = a + da, nb = b + db;
      if (na < 0 || na > 4 || nb < 0 || nb > 4) continue;
      m = math.max(m, (hs[na * 5 + nb] - hs[i]).abs());
    }
    return m / spacing;
  }

  static const _weights = <ContinentCharacter, Map<LandmarkKind, double>>{
    ContinentCharacter.meadows: {
      LandmarkKind.mountainLake: 1.5, LandmarkKind.arch: 1.5,
      LandmarkKind.flagshipIsland: 1.5, LandmarkKind.seaStack: 1,
      LandmarkKind.spire: 0.8, LandmarkKind.canyon: 0.5,
    },
    ContinentCharacter.highlands: {
      LandmarkKind.spire: 4, LandmarkKind.mountainLake: 3,
      LandmarkKind.canyon: 1, LandmarkKind.arch: 0.5,
    },
    ContinentCharacter.archipelago: {
      LandmarkKind.flagshipIsland: 4, LandmarkKind.seaStack: 3,
      LandmarkKind.arch: 3, LandmarkKind.mountainLake: 0.5,
    },
    ContinentCharacter.volcanic: {
      LandmarkKind.volcano: 3, LandmarkKind.arch: 2, LandmarkKind.canyon: 1.5,
      LandmarkKind.spire: 1, LandmarkKind.mountainLake: 1,
    },
    ContinentCharacter.mesas: {
      LandmarkKind.canyon: 4, LandmarkKind.arch: 3, LandmarkKind.spire: 2,
    },
    ContinentCharacter.fjords: {
      LandmarkKind.mountainLake: 3, LandmarkKind.seaStack: 2,
      LandmarkKind.spire: 2, LandmarkKind.flagshipIsland: 1,
    },
    ContinentCharacter.openSea: {
      LandmarkKind.flagshipIsland: 1, LandmarkKind.seaStack: 1,
    },
  };

  CellProposal propose() {
    final chance = char == ContinentCharacter.openSea ? 0.3 : 0.9;
    final chosen = rng.nextDouble() < chance;
    // Orden de los tipos: al azar, pesado por el carácter.
    final pool = Map.of(_weights[char]!);
    final order = <LandmarkKind>[];
    while (pool.isNotEmpty) {
      final total = pool.values.fold(0.0, (a, b) => a + b);
      var pick = rng.nextDouble() * total;
      for (final e in pool.entries) {
        pick -= e.value;
        if (pick <= 0) {
          order.add(e.key);
          break;
        }
      }
      if (pick > 0) order.add(pool.keys.last);
      pool.remove(order.last);
    }
    final groups = <LandmarkGroup>[];
    for (final k in order) {
      if (groups.length >= 3) break;
      final g = _try(k);
      if (g != null) groups.add(g);
    }
    final rock = monolith();
    if (rock != null) groups.add(rock);
    return CellProposal(cell, groups, chosen && groups.isNotEmpty, sites());
  }

  LandmarkGroup? _try(LandmarkKind k) => switch (k) {
    LandmarkKind.spire => spire(),
    LandmarkKind.arch => arch(),
    LandmarkKind.flagshipIsland => island(),
    LandmarkKind.seaStack => seaStack(),
    LandmarkKind.canyon => canyon(),
    LandmarkKind.mountainLake => lake(),
    LandmarkKind.volcano => volcano(),
    LandmarkKind.waterfall => null,
  };

  Landmark make(LandmarkKind kind, Vector3 d,
          {required double radius,
          required double top,
          double a = 0,
          double b = 0,
          double c = 0,
          double dd = 0,
          Float64List? path,
          int parent = -1,
          List<Anchor> anchors = const []}) =>
      Landmark(
        kind: kind, x: d.x, y: d.y, z: d.z, radius: radius, topHeight: top,
        continentId: s.plates.continentAt(d.x, d.y, d.z).id, a: a, b: b,
        c: c, d: dd, path: path, parent: parent, anchors: anchors,
      );

  static Anchor anchor(AnchorKind k, Vector3 d, double h) =>
      Anchor(k, d.x, d.y, d.z, h);

  /// Sube hasta la cima local (pasos de 30 u).
  (Vector3, double) climb(Vector3 d, double h) {
    for (var i = 0; i < 8; i++) {
      var best = d;
      var bestH = h;
      for (var k = 0; k < 6; k++) {
        final p = move(d, tangent(d, k * math.pi / 3), 30);
        final ph = this.h(p);
        if (ph > bestH) {
          best = p;
          bestH = ph;
        }
      }
      if (identical(best, d)) break;
      d = best;
      h = bestH;
    }
    return (d, h);
  }

  int highest() {
    var m = 0;
    for (var i = 1; i < 25; i++) {
      if (hs[i] > hs[m]) m = i;
    }
    return m;
  }

  LandmarkGroup? spire() {
    final m = highest();
    final mesas = char == ContinentCharacter.mesas;
    if (hs[m] < (mesas ? 15 : 60)) return null;
    final (d, base) = climb(dirs[m], hs[m]);
    final amp = math.min(mesas ? range(25, 45) : range(40, 80), 195 - base);
    if (amp < 25) return null;
    final r = mesas ? range(50, 90) : range(120, 220);
    final footDir = move(d, tangent(d, range(0, 6.28)), r * 0.8);
    return LandmarkGroup([
      make(LandmarkKind.spire, d, radius: r, top: base + amp, a: amp, b: base,
          anchors: [
            anchor(AnchorKind.top, d, base + amp),
            anchor(AnchorKind.foot, footDir, h(footDir)),
          ]),
    ]);
  }

  /// Monolito de reserva: una aguja chica en cualquier tierra.
  LandmarkGroup? monolith() {
    if (land < 3) return null;
    final m = highest();
    if (hs[m] < 2) return null;
    final d = dirs[m];
    final base = hs[m];
    final amp = math.min(range(28, 45), 195 - base);
    if (amp < 20) return null;
    final r = range(55, 95);
    final footDir = move(d, tangent(d, range(0, 6.28)), r * 0.8);
    return LandmarkGroup([
      make(LandmarkKind.spire, d, radius: r, top: base + amp, a: amp, b: base,
          anchors: [
            anchor(AnchorKind.top, d, base + amp),
            anchor(AnchorKind.foot, footDir, h(footDir)),
          ]),
    ]);
  }

  LandmarkGroup? island() {
    var best = -1;
    for (var i = 0; i < 25; i++) {
      if (hs[i] > -20 && hs[i] < -6 &&
          (best < 0 || (hs[i] + 10).abs() < (hs[best] + 10).abs())) {
        best = i;
      }
    }
    if (best < 0) return null;
    final d = dirs[best];
    for (var k = 0; k < 8; k++) {
      for (final dist in const [150.0, 300.0]) {
        if (h(move(d, tangent(d, k * math.pi / 4), dist)) > -1) return null;
      }
    }
    final top = range(30, 70);
    final r = range(75, 190);
    return LandmarkGroup([
      make(LandmarkKind.flagshipIsland, d, radius: r, top: top + 3, a: top,
          b: range(0, 6.28), anchors: [anchor(AnchorKind.top, d, top + 3)]),
    ]);
  }

  LandmarkGroup? seaStack() {
    if (land < 2) return null;
    for (var i = 0; i < 25; i++) {
      if (hs[i] < -12 || hs[i] > -4) continue;
      var nearLand = false;
      for (var j = 0; j < 25; j++) {
        if (hs[j] > 0 && (dirs[j] - dirs[i]).length * radius < 220) {
          nearLand = true;
          break;
        }
      }
      if (!nearLand) continue;
      // Siempre sale del agua: nada de columnas en medio del pasto
      // (`worldgen.md` §13.5). El contorno llega a ~1,25 radios.
      const reach = 1.5 * 50;
      var wet = true;
      for (var k = 0; k < 8 && wet; k++) {
        if (h(move(dirs[i], tangent(dirs[i], k * math.pi / 4), reach)) > -1) {
          wet = false;
        }
      }
      if (!wet) continue;
      // Ancho y con talud: nunca más alto que su radio.
      final drawn = range(30, 80);
      final r = range(30, 50);
      final top = math.min(drawn, r);
      return LandmarkGroup([
        make(LandmarkKind.seaStack, dirs[i], radius: r, top: top,
            a: top, b: range(0, 6.28),
            anchors: [anchor(AnchorKind.top, dirs[i], top)]),
      ]);
    }
    return null;
  }

  LandmarkGroup? volcano() {
    if (land < 15) return null;
    final base = hs[12];
    if (base < 3 || base > 50) return null;
    final d = dirs[12];
    final height = math.min(range(60, 105), 190 - base);
    final rb = range(280, 450);
    final rc = rb * range(0.14, 0.2);
    final depth = math.min(range(14, 24), height * 0.4);
    final rimTop = base + height * math.pow(1 - rc / rb, 1.3);
    final level = rimTop - depth * 0.55;
    final shoreDir = move(d, tangent(d, 0), rc * 0.7);
    return LandmarkGroup([
      make(LandmarkKind.volcano, d, radius: rb, top: rimTop, a: height,
          b: base, c: rc, dd: depth,
          anchors: [anchor(AnchorKind.top, move(d, tangent(d, 1), rc), rimTop)]),
      make(LandmarkKind.mountainLake, d, radius: rc * 0.67, top: level,
          a: level, b: 2, c: 0, parent: 0,
          anchors: [anchor(AnchorKind.shore, shoreDir, level)]),
    ]);
  }

  LandmarkGroup? lake() {
    var best = -1;
    var bestRough = double.infinity;
    for (var i = 0; i < 25; i++) {
      if (hs[i] < 30 || hs[i] > 150) continue;
      final r = roughness(i);
      if (r < bestRough) {
        bestRough = r;
        best = i;
      }
    }
    if (best < 0 || bestRough > 0.35) return null;
    final d = dirs[best];
    final r = range(40, 110);
    final level = hs[best] - 2;
    final depth = range(3, 7);
    final rim = range(2, 4);
    final shore = move(d, tangent(d, range(0, 6.28)), r * 1.15);
    final fallChance = switch (char) {
      ContinentCharacter.fjords => 0.8,
      ContinentCharacter.highlands => 0.6,
      _ => 0.45,
    };
    // Salida: la dirección más baja alrededor.
    Vector3? out;
    if (rng.nextDouble() < fallChance) {
      var low = double.infinity;
      for (var k = 0; k < 12; k++) {
        final t = tangent(d, k * math.pi / 6);
        final hh = h(move(d, t, r * 1.6));
        if (hh < low) {
          low = hh;
          out = t;
        }
      }
      if (low > level - 12) out = null;
    }
    final items = <Landmark>[
      make(LandmarkKind.mountainLake, d, radius: r, top: level, a: level,
          b: depth, c: rim, dd: out == null ? 0 : 1,
          path: out == null
              ? null
              : Float64List.fromList([out.x, out.y, out.z, 0]),
          anchors: [anchor(AnchorKind.shore, shore, level)]),
    ];
    if (out != null) {
      final fall = _waterfall(d, out, r, level);
      if (fall != null) {
        items.addAll(fall);
      } else {
        // Sin cascada: el lago se queda sin salida.
        final l = items.first;
        items[0] = make(LandmarkKind.mountainLake, d, radius: r, top: level,
            a: level, b: depth, c: rim, anchors: l.anchors);
      }
    }
    return LandmarkGroup(items);
  }

  /// Baja por la pendiente desde el borde del lago (pasos de 4 u).
  List<Landmark>? _waterfall(Vector3 center, Vector3 out, double r,
      double level) {
    var p = move(center, out, r * 1.05);
    var dir = out;
    final pts = <double>[p.x, p.y, p.z, level];
    var hNow = level;
    var length = 0.0;
    var since = 0.0;
    var lastKept = 0.0;
    var flatRun = 0.0;
    while (length < 320) {
      final (e1, e2) = AtlasBuilder._basis(p);
      final gx = h(move(p, e1, 3)) - h(move(p, e1, -3));
      final gy = h(move(p, e2, 3)) - h(move(p, e2, -3));
      final g = e1 * gx + e2 * gy;
      if (g.length2 > 1e-6) {
        final down = -g.normalized();
        dir = (dir * 0.4 + down * 0.6)..normalize();
      }
      final next = move(p, dir, 4);
      final hn = h(next);
      length += 4;
      since += 4;
      final drop = level - hn;
      if ((hNow - hn) / 4 < 0.2) {
        flatRun += 4;
      } else {
        flatRun = 0;
      }
      p = next;
      hNow = math.min(hNow, hn);
      if (since >= 8 || hn < 0.6) {
        pts.addAll([p.x, p.y, p.z, hNow]);
        since = 0;
        lastKept = length;
      }
      if (hn < 0.6 || drop >= 90) break;
      if (drop >= 20 && flatRun >= 12) break;
    }
    if (lastKept < length) pts.addAll([p.x, p.y, p.z, hNow]);
    final drop = level - hNow;
    if (drop < 18) return null;
    final n = pts.length ~/ 4;
    final mid = Vector3.zero();
    for (var i = 0; i < n; i++) {
      mid.add(Vector3(pts[i * 4], pts[i * 4 + 1], pts[i * 4 + 2]));
    }
    mid.normalize();
    var reach = 0.0;
    for (var i = 0; i < n; i++) {
      reach = math.max(reach,
          (Vector3(pts[i * 4], pts[i * 4 + 1], pts[i * 4 + 2]) - mid).length *
              radius);
    }
    final width = (r * 0.12).clamp(4.0, 14.0);
    final foot = Vector3(pts[(n - 1) * 4], pts[(n - 1) * 4 + 1],
        pts[(n - 1) * 4 + 2]);
    final lip = Vector3(pts[0], pts[1], pts[2]);
    final items = <Landmark>[
      make(LandmarkKind.waterfall, mid, radius: reach + width, top: level,
          a: width, path: Float64List.fromList(pts), parent: 0, anchors: [
        anchor(AnchorKind.top, lip, level),
        anchor(AnchorKind.waterfallFoot, foot, hNow),
      ]),
    ];
    if (hNow > 1) {
      // La poza al pie.
      items.add(make(LandmarkKind.mountainLake, foot,
          radius: range(9, 15), top: hNow, a: hNow, b: 2.5, c: 1.5,
          parent: 1, anchors: [anchor(AnchorKind.shore, foot, hNow)]));
    }
    return items;
  }

  LandmarkGroup? canyon() {
    final starts = [for (var i = 0; i < 25; i++) if (hs[i] > 15) i];
    if (starts.isEmpty) return null;
    var p = dirs[starts[rng.nextInt(starts.length)]];
    var angle = range(0, 6.28);
    final segments = 5 + rng.nextInt(4);
    final pts = <double>[p.x, p.y, p.z, h(p)];
    var minH = pts[3];
    var maxH = pts[3];
    for (var k = 0; k < segments; k++) {
      angle += range(-0.6, 0.6);
      // Avanza recto en el plano tangente del punto actual.
      final next = move(p, tangent(p, angle), range(150, 300));
      final hn = h(next);
      if (hn < 10) break;
      // Mantener el rumbo: el ángulo es relativo a la base local, que
      // cambia poco en 300 u.
      p = next;
      pts.addAll([p.x, p.y, p.z, hn]);
      minH = math.min(minH, hn);
      maxH = math.max(maxH, hn);
    }
    final n = pts.length ~/ 4;
    if (n < 4) return null;
    final width = range(30, 90);
    final depth = math.min(range(25, 45), minH - 1.5);
    if (depth < 12) return null;
    final mid = Vector3.zero();
    for (var i = 0; i < n; i++) {
      mid.add(Vector3(pts[i * 4], pts[i * 4 + 1], pts[i * 4 + 2]));
    }
    mid.normalize();
    var reach = 0.0;
    for (var i = 0; i < n; i++) {
      reach = math.max(reach,
          (Vector3(pts[i * 4], pts[i * 4 + 1], pts[i * 4 + 2]) - mid).length *
              radius);
    }
    final start = Vector3(pts[0], pts[1], pts[2]);
    final m = n ~/ 2;
    final middle = Vector3(pts[m * 4], pts[m * 4 + 1], pts[m * 4 + 2]);
    return LandmarkGroup([
      make(LandmarkKind.canyon, mid,
          radius: reach + width / 2 + depth * 0.8 + 10, top: maxH, a: width,
          b: depth, path: Float64List.fromList(pts), anchors: [
        anchor(AnchorKind.foot, middle, math.max(pts[m * 4 + 3] - depth, 1.5)),
        anchor(AnchorKind.top, start, pts[3]),
      ]),
    ]);
  }

  LandmarkGroup? arch() {
    final inland = char == ContinentCharacter.mesas ||
        (char == ContinentCharacter.volcanic && rng.nextBool());
    Vector3? mid;
    Vector3? axis;
    if (inland) {
      final opts = [for (var i = 0; i < 25; i++) if (hs[i] > 3) i];
      if (opts.isEmpty) return null;
      mid = dirs[opts[rng.nextInt(opts.length)]];
      axis = tangent(mid, range(0, 6.28));
    } else {
      // Un par vecino de tierra y mar: el arco cruza la costa.
      for (var i = 0; i < 25 && mid == null; i++) {
        if (hs[i] < 0.5 || hs[i] > 25) continue;
        final a = i ~/ 5, b = i % 5;
        for (final (da, db) in const [(1, 0), (-1, 0), (0, 1), (0, -1)]) {
          final na = a + da, nb = b + db;
          if (na < 0 || na > 4 || nb < 0 || nb > 4) continue;
          final j = na * 5 + nb;
          if (hs[j] >= 0) continue;
          final t = dirs[j] - dirs[i];
          // La costa queda entre los dos: interpolar donde h = 0.
          final f = hs[i] / (hs[i] - hs[j]);
          mid = (dirs[i] + t * f)..normalize();
          axis = (t - mid * t.dot(mid))..normalize();
          break;
        }
      }
      if (mid == null) return null;
    }
    final span = range(30, 90);
    final legA = move(mid, axis!, -span / 2);
    final legB = move(mid, axis, span / 2);
    final ha = h(legA), hb = h(legB);
    final ground = math.max(math.max(ha, hb), 0.0);
    final eye = range(25, 70);
    final thick = (span * range(0.14, 0.22)).clamp(6.0, 16.0);
    return LandmarkGroup([
      make(LandmarkKind.arch, mid, radius: span / 2 + thick,
          top: ground + eye + thick, a: eye, b: thick,
          path: Float64List.fromList(
              [legA.x, legA.y, legA.z, ha, legB.x, legB.y, legB.z, hb]),
          anchors: [
            anchor(AnchorKind.archEye, mid, ground + eye * 0.5),
            anchor(AnchorKind.top, mid, ground + eye + thick),
          ]),
    ]);
  }

  /// Sitios reservados de la celda (§14).
  List<Site> sites() {
    final out = <Site>[];
    var best = -1;
    var bestFlat = -1.0;
    for (var i = 0; i < 25; i++) {
      if (hs[i] < 1 || hs[i] > 40) continue;
      final flat = (1 - roughness(i) / 0.15).clamp(0.0, 1.0);
      if (flat > bestFlat) {
        bestFlat = flat;
        best = i;
      }
    }
    if (best < 0) return out;
    final d = dirs[best];
    final coast = hs.any((v) => v < 0);
    if (bestFlat > 0.4 && rng.nextDouble() < (coast ? 0.6 : 0.4)) {
      out.add(Site(kind: SiteKind.settlement, x: d.x, y: d.y, z: d.z,
          radius: rng.nextDouble() < 0.3 ? 120 : 60, flatness: bestFlat,
          height: hs[best]));
    }
    if (bestFlat > 0.7 && rng.nextDouble() < 0.12) {
      final t = move(d, tangent(d, range(0, 6.28)), 180);
      out.add(Site(kind: SiteKind.track, x: t.x, y: t.y, z: t.z,
          radius: 150, flatness: bestFlat, height: h(t)));
    }
    if (bestFlat > 0.5 && rng.nextDouble() < 0.05) {
      final t = move(d, tangent(d, range(0, 6.28)), 120);
      out.add(Site(kind: SiteKind.arena, x: t.x, y: t.y, z: t.z,
          radius: 40, flatness: bestFlat, height: h(t)));
    }
    if (rng.nextDouble() < 0.2) {
      final i = rng.nextInt(25);
      if (hs[i] > 2 && hs[i] < 30) {
        final m = s.sample(dirs[i].x, dirs[i].y, dirs[i].z).moisture;
        if (m > 0.6) {
          out.add(Site(kind: SiteKind.giantTree, x: dirs[i].x, y: dirs[i].y,
              z: dirs[i].z, radius: 25, flatness: 0, height: hs[i]));
        }
      }
    }
    return out;
  }
}
