import 'dart:math' as math;
import 'dart:typed_data';

import 'package:vector_math/vector_math.dart';

import '../../creatures/domain/creature_family.dart';
import '../../planet/domain/planet_config.dart';
import '../../planet/domain/terrain_sampler.dart';
import '../../planet/domain/world_atlas.dart';
import '../../planet/domain/worldgen/continents.dart';
import 'culture.dart';
import 'duel.dart';
import 'league.dart';
import 'legendaries.dart';
import 'village.dart';

/// Las aldeas, la ciudad, los campamentos de entrenadores y la liga de un
/// planeta. Función pura de la semilla (`aldeas_y_liga.md` §4–§6).
class VillageWorld {
  const VillageWorld(this.villages, this.league, this.legendHomes);

  /// Aldeas, la ciudad y los campamentos de entrenadores (sin casas).
  final List<Village> villages;
  final League league;

  /// Hogar de cada legendario (§9), en el orden de `legends`.
  final List<LegendHome> legendHomes;

  Village village(int id) => villages[id];

  /// Aldeas (no campamentos) a ≤ [range] u de [dir].
  Iterable<Village> near(Vector3 dir, double range, double planetRadius) {
    final n = dir.normalized();
    final cos = math.cos(range / planetRadius);
    return villages.where((v) => v.x * n.x + v.y * n.y + v.z * n.z >= cos);
  }
}

/// Arma el [VillageWorld] (en un isolate: ~0,1–0,3 s).
class VillagePlanner {
  VillagePlanner(PlanetConfig config)
    : assert(config.atlas != null, 'Hace falta el atlas'),
      atlas = config.atlas!,
      sampler = TerrainSampler(config),
      radius = config.radius,
      seed = config.seed;

  final WorldAtlas atlas;
  final TerrainSampler sampler;
  final double radius;
  final int seed;

  /// Separación mínima entre aldeas (u).
  static const spacing = 3000.0;

  /// Pendiente máxima bajo una casa.
  static const maxSlope = 0.35;

  static VillageWorld build(PlanetConfig config) =>
      VillagePlanner(config).plan();

  double ground(Vector3 d) =>
      sampler.elevation(d.x, d.y, d.z) * sampler.config.maxElevation;

  bool wet(Vector3 d) {
    final h = ground(d);
    if (h < 0.6) return true;
    final lake = sampler.lakeLevel(d.x, d.y, d.z);
    return lake != null && h < lake + 0.3;
  }

  VillageWorld plan() {
    final start = TerrainSampler.startDirection;
    // 1. Sitios candidatos, por continente, del más plano al menos.
    final byContinent = <int, List<Site>>{};
    for (final s in atlas.sites) {
      if (s.kind != SiteKind.settlement) continue;
      final d = s.direction;
      if (wet(d) || ground(d) < 2) continue;
      final c = atlas.continentAt(d);
      (byContinent[c.id] ??= []).add(s);
    }
    for (final l in byContinent.values) {
      l.sort((a, b) {
        final f = b.flatness.compareTo(a.flatness);
        return f != 0 ? f : a.id.compareTo(b.id);
      });
    }
    final plates = atlas.continents.plates;
    // 2. El continente central: el de más sitios, sin contar el mar abierto.
    var central = -1;
    for (final e in byContinent.entries) {
      if (plates[e.key].character == ContinentCharacter.openSea) continue;
      if (central < 0 ||
          e.value.length > byContinent[central]!.length ||
          (e.value.length == byContinent[central]!.length && e.key < central)) {
        central = e.key;
      }
    }
    final chosen = <(Site, VillageKind, int)>[];
    bool farFromAll(Site s) => chosen.every(
      (c) => atlas.distance(c.$1.direction, s.direction) >= spacing,
    );
    if (central >= 0) {
      chosen.add((byContinent[central]!.first, VillageKind.city, central));
    }
    final ids = byContinent.keys.toList()..sort();
    for (final cid in ids) {
      final list = byContinent[cid]!;
      final want = list.length < 3 ? 1 : 2;
      var got = 0;
      for (final s in list) {
        if (got >= want) break;
        if (!farFromAll(s)) continue;
        chosen.add((s, VillageKind.village, cid));
        got++;
      }
    }

    // 3. Armar cada aldea.
    final villages = <Village>[];
    for (final (site, kind, cid) in chosen) {
      final culture = kind == VillageKind.city
          ? Culture.forCity(seed)
          : Culture.forContinent(plates[cid], seed);
      villages.add(
        _layout(
          villages.length,
          site.direction,
          kind,
          culture,
          cid,
          _zoneLevel(site.direction, start),
        ),
      );
    }

    // 4. La liga: 8 maestros en continentes distintos (luego repite).
    final candidates = [
      for (final v in villages)
        if (v.kind == VillageKind.village) v,
    ];
    final rng = math.Random(seed * 131 + 7);
    final picked = <Village>[];
    final usedContinents = <int>{};
    final shuffled = [...candidates]..shuffle(rng);
    for (final v in shuffled) {
      if (picked.length == 8) break;
      if (usedContinents.add(v.continentId)) picked.add(v);
    }
    for (final v in shuffled) {
      if (picked.length == 8) break;
      if (!picked.contains(v)) picked.add(v);
    }
    picked.sort(
      (a, b) => atlas
          .distance(a.direction, start)
          .compareTo(atlas.distance(b.direction, start)),
    );
    final elements = [
      'fire',
      'wind',
      'water',
      'plant',
      'earth',
      'stone',
      'light',
      'arrecife',
    ]..shuffle(rng);
    final masters = <LeagueMember>[];
    for (var i = 0; i < picked.length; i++) {
      final v = picked[i];
      final level = (8 + 32 * i / math.max(1, picked.length - 1)).round();
      final hall = v.buildings.indexWhere(
        (b) => b.kind == BuildingKind.masterHall,
      );
      final person = _addMaster(v, i, elements[i], level, hall);
      v.masterSlot = i;
      masters.add(
        LeagueMember(
          slot: i,
          kind: DuelKind.master,
          name: person.name,
          villageId: v.id,
          villagerId: person.id,
          element: elements[i],
          level: level,
          team: person.team,
        ),
      );
    }
    // Las aldeas sin maestro usan su casa grande como vivienda.
    for (final v in candidates) {
      if (v.masterSlot != null) continue;
      for (var i = 0; i < v.buildings.length; i++) {
        if (v.buildings[i].kind == BuildingKind.masterHall) {
          v.buildings[i] = v.buildings[i].as(BuildingKind.house);
        }
      }
    }
    final city = villages.firstWhere(
      (v) => v.kind == VillageKind.city,
      orElse: () => villages.first,
    );
    final cityNames = NameGen(Culture.of(city.culture), seed * 17 + 3);
    final councilElements = [...elements.take(4)];
    // El consejo y el campeón esperan en el estadio (en círculo).
    final stadium = city.buildings
        .where((b) => b.kind == BuildingKind.stadium)
        .firstOrNull;
    Villager stand(
      String id,
      String name,
      int k,
      int level,
      String element,
      List<DuelCreature> team,
    ) {
      final ang = k / 5 * math.pi * 2;
      final cu = (stadium?.u ?? 0) + math.cos(ang) * 1.6;
      final cv = (stadium?.v ?? 0) + math.sin(ang) * 1.6;
      final (e1, e2) = tangentBasis(city.direction);
      final d = (city.direction + (e1 * cu + e2 * cv) / radius)..normalize();
      final h = stadium?.floor ?? ground(d);
      final at = Vector3(cu, cv, h);
      final still = Float32List.fromList([cu, cv, h, cu, cv, h]);
      final c = Culture.of(city.culture);
      final p = Villager(
        id: id,
        name: name,
        role: VillagerRole.master,
        temper: Temper.values[k % Temper.values.length],
        home: at,
        work: at,
        plaza: at,
        legs: [still, still, still],
        team: team,
        level: level,
        shift: 0,
        tint: c.cloth[k % c.cloth.length],
        element: element,
      );
      city.people.add(p);
      return p;
    }

    final council = <LeagueMember>[];
    for (var i = 0; i < 4; i++) {
      final level = 45 + i * 2;
      final team = _team(rng, 3, level, element: councilElements[i]);
      final p = stand(
        'liga:consejo:$i',
        cityNames.name(long: true),
        i,
        level,
        councilElements[i],
        team,
      );
      council.add(
        LeagueMember(
          slot: i,
          kind: DuelKind.council,
          name: p.name,
          villageId: city.id,
          villagerId: p.id,
          element: councilElements[i],
          level: level,
          team: team,
        ),
      );
    }
    final champTeam = _team(rng, 3, 56);
    final champ = stand(
      'liga:campeon',
      cityNames.name(long: true),
      4,
      56,
      elements[4],
      champTeam,
    );
    final champion = LeagueMember(
      slot: 0,
      kind: DuelKind.champion,
      name: champ.name,
      villageId: city.id,
      villagerId: champ.id,
      element: elements[4],
      level: 56,
      team: champTeam,
    );

    // 5. Entrenadores en pistas y arenas cerca de una aldea.
    for (final s in atlas.sites) {
      if (s.kind != SiteKind.track && s.kind != SiteKind.arena) continue;
      final d = s.direction;
      Village? home;
      var best = 2000.0;
      for (final v in villages) {
        if (v.kind == VillageKind.camp) continue;
        final dist = atlas.distance(d, v.direction);
        if (dist < best) {
          best = dist;
          home = v;
        }
      }
      if (home == null || wet(d)) continue;
      villages.add(_camp(villages.length, d, home, _zoneLevel(d, start)));
    }

    return VillageWorld(
      villages,
      League(
        masters: masters,
        council: council,
        champion: champion,
        cityId: city.id,
      ),
      _legendHomes(villages, city, start),
    );
  }

  // ---------------------------------------------------------------------
  // Hogares de los legendarios (§9).

  List<LegendHome> _legendHomes(
    List<Village> villages,
    Village city,
    Vector3 start,
  ) {
    final plates = atlas.continents.plates;
    final startId = atlas.continents.startId;
    ContinentCharacter charOf(Vector3 d) => atlas.continentAt(d).character;
    List<Site> sites(SiteKind k) => [
      for (final s in atlas.sites)
        if (s.kind == k && !wet(s.direction)) s,
    ];
    double far(Vector3 d) => atlas.distance(d, start);
    final used = <int>{};
    Site? pick(
      List<Site> list, {
      bool Function(Site)? where,
      bool farthest = false,
    }) {
      Site? best;
      for (final s in list) {
        if (used.contains(s.id) || (where != null && !where(s))) continue;
        if (best == null ||
            (farthest
                ? far(s.direction) > far(best.direction)
                : far(s.direction) < far(best.direction))) {
          best = s;
        }
      }
      if (best != null) used.add(best.id);
      return best;
    }

    final sanct = sites(SiteKind.sanctuary);
    final ruins = sites(SiteKind.ruin);
    final nests = sites(SiteKind.nest);
    int? teacher(Vector3 d) {
      Village? best;
      for (final v in villages) {
        if (v.kind == VillageKind.camp) continue;
        if (best == null ||
            atlas.distance(d, v.direction) <
                atlas.distance(d, best.direction)) {
          best = v;
        }
      }
      return best?.id;
    }

    LegendHome home(int n, Vector3 d, {bool melody = false, double lift = 0}) =>
        LegendHome(
          n,
          d.x,
          d.y,
          d.z,
          math.max(ground(d), 0) + lift,
          teacherVillage: melody ? teacher(d) : null,
        );
    Vector3 orStart(Site? s) => s?.direction ?? start;

    final out = <LegendHome>[];
    // 144: santuario del continente de inicio.
    out.add(
      home(
        144,
        orStart(
          pick(
                sanct,
                where: (s) => atlas.continentAt(s.direction).id == startId,
              ) ??
              pick(sanct),
        ),
      ),
    );
    // 145: santuario de montaña.
    out.add(
      home(
        145,
        orStart(
          pick(
                sanct,
                where: (s) {
                  final c = charOf(s.direction);
                  return c == ContinentCharacter.highlands ||
                      c == ContinentCharacter.fjords;
                },
              ) ??
              pick(sanct),
        ),
      ),
    );
    // 146 y 147: ruinas (mesetas o volcánico; luego otro continente).
    final r146 =
        pick(
          ruins,
          where: (s) {
            final c = charOf(s.direction);
            return c == ContinentCharacter.mesas ||
                c == ContinentCharacter.volcanic;
          },
        ) ??
        pick(ruins);
    out.add(home(146, orStart(r146), melody: true));
    final c146 = r146 == null ? -1 : atlas.continentAt(r146.direction).id;
    out.add(
      home(
        147,
        orStart(
          pick(
                ruins,
                where: (s) => atlas.continentAt(s.direction).id != c146,
              ) ??
              pick(ruins),
        ),
        melody: true,
      ),
    );
    // 148: un farallón del mar abierto, flotando sobre él.
    Landmark? stack;
    for (final l in atlas.landmarks) {
      if (l.kind != LandmarkKind.seaStack &&
          l.kind != LandmarkKind.flagshipIsland) {
        continue;
      }
      final open =
          plates[atlas.continentAt(l.direction).id].character ==
          ContinentCharacter.openSea;
      if (stack == null ||
          (open &&
              plates[atlas.continentAt(stack.direction).id].character !=
                  ContinentCharacter.openSea)) {
        stack = l;
      }
    }
    final d148 = stack?.direction ?? start;
    out.add(
      LegendHome(148, d148.x, d148.y, d148.z, (stack?.topHeight ?? 0) + 12),
    );
    // 149: el estadio de la ciudad.
    final stadium = city.buildings
        .where((b) => b.kind == BuildingKind.stadium)
        .firstOrNull;
    final d149 = stadium == null
        ? city.direction
        : city.at(stadium.u, stadium.v, radius);
    out.add(home(149, d149));
    // 150: el nido más alto.
    Site? nest;
    for (final s in nests) {
      if (nest == null || s.height > nest.height) nest = s;
    }
    out.add(home(150, orStart(nest)));
    // 151: el santuario más lejano del inicio.
    out.add(home(151, orStart(pick(sanct, farthest: true))));
    return out;
  }

  int _zoneLevel(Vector3 d, Vector3 start) =>
      (5 + 35 * atlas.distance(d, start) / (math.pi * radius)).round();

  // ---------------------------------------------------------------------
  // Equipos.

  static final List<SpeciesDef> _implemented = [
    for (final s in codexSpecies)
      if (s.implemented) s,
  ];

  List<DuelCreature> _team(
    math.Random rng,
    int size,
    int level, {
    String? element,
  }) {
    var pool = _implemented;
    if (element == 'arrecife') {
      pool = [
        for (final s in _implemented)
          if (s.family == CreatureFamilyId.reef) s,
      ];
    } else if (element != null) {
      pool = [
        for (final s in _implemented)
          if (s.elements.any((e) => e.name == element)) s,
      ];
    }
    if (pool.isEmpty) pool = _implemented;
    return [
      for (var i = 0; i < size; i++)
        DuelCreature(
          pool[rng.nextInt(pool.length)].number,
          math.max(1, level - (size - 1 - i) * 2 + rng.nextInt(3) - 1),
          rng.nextInt(1 << 30),
        ),
    ];
  }

  // ---------------------------------------------------------------------
  // Trazado de una aldea (§5).

  Village _layout(
    int id,
    Vector3 center,
    VillageKind kind,
    CultureId cid,
    int continentId,
    int level,
  ) {
    final culture = Culture.of(cid);
    final rng = math.Random(seed * 7919 + id * 104729 + 1);
    final names = NameGen(culture, seed * 31 + id * 977);
    final city = kind == VillageKind.city;
    final (e1, e2) = tangentBasis(center);
    Vector3 at(double u, double v) =>
        (center + (e1 * u + e2 * v) / radius)..normalize();
    double h(double u, double v) => ground(at(u, v));

    final buildings = <Building>[];
    final circles = <(double, double, double)>[]; // u, v, radio
    bool free(double u, double v, double r) =>
        u * u + v * v > (city ? 2.6 : 1.4) * (city ? 2.6 : 1.4) + r * r &&
        circles.every((c) {
          final du = u - c.$1, dv = v - c.$2;
          return du * du + dv * dv > (r + c.$3 + 0.15) * (r + c.$3 + 0.15);
        });

    /// Intenta poner un edificio en el anillo [ring]; null si no cabe.
    Building? place(
      BuildingKind bk,
      double ring,
      double w,
      double d,
      double ht, {
      int color = 0,
    }) {
      for (var t = 0; t < 14; t++) {
        final ang = rng.nextDouble() * math.pi * 2;
        final r = ring + (rng.nextDouble() - 0.5) * 0.8;
        final u = math.cos(ang) * r, v = math.sin(ang) * r;
        final rad = math.sqrt(w * w + d * d) / 2;
        if (!free(u, v, rad)) continue;
        // Mira a la plaza.
        final yaw = math.atan2(-v, -u);
        final cy = math.cos(yaw), sy = math.sin(yaw);
        var lo = double.infinity, hi = -double.infinity;
        var ok = true;
        for (final (a, b) in const [
          (-1.0, -1.0),
          (1.0, -1.0),
          (1.0, 1.0),
          (-1.0, 1.0),
          (0.0, 0.0),
        ]) {
          final lu = a * d / 2, lv = b * w / 2;
          final pu = u + lu * cy - lv * sy, pv = v + lu * sy + lv * cy;
          final p = at(pu, pv);
          if (wet(p)) {
            ok = false;
            break;
          }
          final g = ground(p);
          lo = math.min(lo, g);
          hi = math.max(hi, g);
        }
        if (!ok || (hi - lo) / math.sqrt(w * w + d * d) > maxSlope) continue;
        circles.add((u, v, rad));
        return Building(
          kind: bk,
          u: u,
          v: v,
          yaw: yaw,
          width: w,
          depth: d,
          height: ht,
          base: lo - 0.15,
          floor: hi + 0.02,
          windows: 1 + rng.nextInt(3),
          color: color,
        );
      }
      return null;
    }

    double size(double a, double b) => a + rng.nextDouble() * (b - a);
    if (city) {
      // El estadio: un anillo de gradas de 3 u de radio.
      final s = place(BuildingKind.stadium, 7.5, 6.2, 6.2, 0.6);
      if (s != null) buildings.add(s);
    }
    final ring0 = city ? 3.6 : 2.8;
    for (final (bk, color) in [
      (BuildingKind.market, culture.cloth[0]),
      (BuildingKind.sage, culture.trim),
    ]) {
      final b = place(
        bk,
        ring0,
        size(0.7, 0.9),
        size(0.6, 0.8),
        size(0.5, 0.6),
        color: color,
      );
      if (b != null) buildings.add(b);
    }
    if (!city) {
      // Reserva para el maestro (si a la aldea le toca uno, §4).
      final b = place(
        BuildingKind.masterHall,
        ring0 + 1.6,
        1.3,
        1.1,
        0.8,
        color: culture.cloth[1],
      );
      if (b != null) buildings.add(b);
    }
    final want = city ? 26 + rng.nextInt(9) : 8 + rng.nextInt(7);
    final rings = city
        ? const [4.6, 6.0, 7.4, 8.8, 10.2, 11.6, 13.0, 14.4, 15.8]
        : const [2.8, 4.2, 5.6, 7.0, 8.2];
    var ri = 0;
    var misses = 0;
    while (buildings.length < want && misses < 60) {
      final b = place(
        BuildingKind.house,
        rings[ri % rings.length],
        size(0.6, 1.1),
        size(0.55, 0.9),
        size(0.45, 0.7),
      );
      ri++;
      if (b == null) {
        misses++;
      } else {
        buildings.add(b);
      }
    }
    var reach = 2.0;
    for (final b in buildings) {
      reach = math.max(reach, math.sqrt(b.u * b.u + b.v * b.v) + b.width);
    }

    // Aldeanos (§6).
    final people = <Villager>[];
    Vector3 point(double u, double v) => Vector3(u, v, h(u, v));
    Vector3 door(Building b) {
      final off = b.kind == BuildingKind.stadium ? 3.3 : b.depth / 2 + 0.18;
      final u = b.u + math.cos(b.yaw) * off, v = b.v + math.sin(b.yaw) * off;
      return point(u, v);
    }

    Float32List leg(Vector3 a, Vector3 b) {
      final len = math.sqrt(
        (b.x - a.x) * (b.x - a.x) + (b.y - a.y) * (b.y - a.y),
      );
      final n = math.max(1, (len / 0.5).ceil());
      final out = Float32List((n + 1) * 3);
      for (var i = 0; i <= n; i++) {
        final t = i / n;
        final u = a.x + (b.x - a.x) * t, v = a.y + (b.y - a.y) * t;
        out[i * 3] = u;
        out[i * 3 + 1] = v;
        out[i * 3 + 2] = i == 0 ? a.z : (i == n ? b.z : h(u, v));
      }
      return out;
    }

    Vector3 freeSpot(double r0, double r1) {
      for (var t = 0; t < 12; t++) {
        final ang = rng.nextDouble() * math.pi * 2;
        final r = r0 + rng.nextDouble() * (r1 - r0);
        final u = math.cos(ang) * r, v = math.sin(ang) * r;
        if (!wet(at(u, v)) && free(u, v, 0.05)) return point(u, v);
      }
      return point(0.8, 0);
    }

    final houses = [
      for (final b in buildings)
        if (b.kind == BuildingKind.house) b,
    ];
    final roles = <VillagerRole>[
      VillagerRole.trader,
      VillagerRole.sage,
      for (var i = 0; i < (city ? 2 : 2 + rng.nextInt(2)); i++)
        VillagerRole.trainer,
    ];
    final count = city ? 20 : 6 + rng.nextInt(7);
    while (roles.length < count) {
      roles.add(VillagerRole.neighbor);
    }
    final plazaR = city ? 2.0 : 1.0;
    for (var i = 0; i < roles.length; i++) {
      final role = roles[i];
      Building? own;
      if (role == VillagerRole.trader) {
        own = buildings.where((b) => b.kind == BuildingKind.market).firstOrNull;
      } else if (role == VillagerRole.sage) {
        own = buildings.where((b) => b.kind == BuildingKind.sage).firstOrNull;
      }
      final homeB = own ?? (houses.isEmpty ? null : houses[i % houses.length]);
      final home = homeB == null ? freeSpot(2, 4) : door(homeB);
      final work = switch (role) {
        VillagerRole.trainer => freeSpot(reach + 0.6, reach + 4),
        _ when own != null => door(own),
        _ => freeSpot(1.6, reach),
      };
      final plaza = freeSpot(plazaR + 0.3, plazaR + 1.4);
      final pid = 'aldea:$id:$i';
      final team = _team(
        rng,
        switch (role) {
          VillagerRole.trainer => 2,
          VillagerRole.neighbor => 1,
          _ => 1 + rng.nextInt(2),
        },
        role == VillagerRole.trainer
            ? math.max(3, (level * 0.9).round())
            : level,
      );
      people.add(
        Villager(
          id: pid,
          name: names.name(),
          role: role,
          temper: Temper.values[rng.nextInt(Temper.values.length)],
          home: home,
          work: work,
          plaza: plaza,
          legs: [leg(home, work), leg(work, plaza), leg(plaza, home)],
          team: team,
          level: level,
          shift: (rng.nextDouble() - 0.5) * 0.8,
          tint: culture.cloth[rng.nextInt(culture.cloth.length)],
          quest: _quest(rng, pid, role, culture, continentId, center),
        ),
      );
    }

    return Village(
      id: id,
      name: names.name(long: rng.nextBool()),
      kind: kind,
      culture: cid,
      continentId: continentId,
      x: center.x,
      y: center.y,
      z: center.z,
      ground: ground(center),
      radius: reach,
      buildings: buildings,
      people: people,
      level: level,
    );
  }

  /// Pone al maestro en la aldea [v] (en su casa grande, o en la plaza).
  Villager _addMaster(
    Village v,
    int slot,
    String element,
    int level,
    int hall,
  ) {
    final rng = math.Random(seed * 409 + slot * 31 + v.id);
    final culture = Culture.of(v.culture);
    final names = NameGen(culture, seed * 53 + slot);
    final b = hall >= 0 ? v.buildings[hall] : null;
    final (e1, e2) = tangentBasis(v.direction);
    double h(double u, double w) {
      final d = (v.direction + (e1 * u + e2 * w) / radius)..normalize();
      return ground(d);
    }

    final at = b == null
        ? Vector3(1.2, 0, h(1.2, 0))
        : () {
            final off = b.depth / 2 + 0.25;
            final u = b.u + math.cos(b.yaw) * off;
            final w = b.v + math.sin(b.yaw) * off;
            return Vector3(u, w, h(u, w));
          }();
    final still = Float32List.fromList([at.x, at.y, at.z, at.x, at.y, at.z]);
    final m = Villager(
      id: 'aldea:${v.id}:maestro',
      name: names.name(long: true),
      role: VillagerRole.master,
      temper: Temper.values[rng.nextInt(Temper.values.length)],
      home: at,
      work: at,
      plaza: at,
      legs: [still, still, still],
      team: _team(rng, 3, level, element: element),
      level: level,
      shift: 0,
      tint: culture.cloth[1],
      element: element,
    );
    v.people.add(m);
    return m;
  }

  /// Un entrenador solo, en una pista o arena (§4).
  Village _camp(int id, Vector3 d, Village home, int level) {
    final rng = math.Random(seed * 2741 + id);
    final culture = Culture.of(home.culture);
    final g = ground(d);
    final at = Vector3(0, 0, g);
    final still = Float32List.fromList([0, 0, g, 0, 0, g]);
    final names = NameGen(culture, seed * 89 + id);
    return Village(
      id: id,
      name: home.name,
      kind: VillageKind.camp,
      culture: home.culture,
      continentId: home.continentId,
      x: d.x,
      y: d.y,
      z: d.z,
      ground: g,
      radius: 1,
      buildings: const [],
      people: [
        Villager(
          id: 'campo:$id',
          name: names.name(),
          role: VillagerRole.trainer,
          temper: Temper.values[rng.nextInt(Temper.values.length)],
          home: at,
          work: at,
          plaza: at,
          legs: [still, still, still],
          team: _team(rng, 2, level),
          level: level,
          shift: 0,
          tint: culture.cloth[rng.nextInt(culture.cloth.length)],
        ),
      ],
      level: level,
    );
  }

  // ---------------------------------------------------------------------
  // Encargos (§7).

  static const _bring = ['madera', 'piedra', 'fibra', 'baya', 'hoja', 'resina'];

  QuestDef? _quest(
    math.Random rng,
    String pid,
    VillagerRole role,
    Culture culture,
    int continentId,
    Vector3 center,
  ) {
    if (role != VillagerRole.neighbor && role != VillagerRole.sage) return null;
    if (rng.nextDouble() > 0.6) return null;
    final reward = culture.trades[rng.nextInt(culture.trades.length)];
    final hint = rng.nextDouble() < 0.35 ? _nestHint(center) : null;
    if (rng.nextBool()) {
      return QuestDef(
        id: 'encargo:$pid',
        item: _bring[rng.nextInt(_bring.length)],
        count: 3 + rng.nextInt(6),
        rewardItem: reward.$3,
        rewardCount: 1 + rng.nextInt(3),
        hint: hint,
      );
    }
    final s = _implemented[rng.nextInt(_implemented.length)];
    final byFamily = rng.nextBool();
    return QuestDef(
      id: 'encargo:$pid',
      species: byFamily ? null : s.number,
      family: byFamily ? s.family.name : null,
      rewardItem: reward.$3,
      rewardCount: 2 + rng.nextInt(3),
      hint: hint,
    );
  }

  /// «Dicen que hay un nido a unas 1800 u al noreste».
  String? _nestHint(Vector3 center) {
    Site? best;
    var bd = double.infinity;
    for (final s in atlas.sitesNear(center, 6000, kinds: {SiteKind.nest})) {
      final d = atlas.distance(center, s.direction);
      if (d < bd) {
        bd = d;
        best = s;
      }
    }
    if (best == null) return null;
    return 'Dicen que hay un nido a unas ${(bd / 100).round() * 100} u '
        '${compass(center, best.direction)}.';
  }

  /// Rumbo de [from] a [to] en palabras («al noreste»). El norte es el
  /// polo +Y.
  static String compass(Vector3 from, Vector3 to) {
    final up = from.normalized();
    var north = Vector3(0, 1, 0) - up * up.y;
    if (north.length2 < 1e-8) north = Vector3(0, 0, 1) - up * up.z;
    north.normalize();
    final east = north.cross(up)..normalize();
    final d = to - from;
    final ang = math.atan2(d.dot(east), d.dot(north));
    const names = [
      'al norte',
      'al noreste',
      'al este',
      'al sureste',
      'al sur',
      'al suroeste',
      'al oeste',
      'al noroeste',
    ];
    final k = ((ang / (math.pi / 4)).round() % 8 + 8) % 8;
    return names[k];
  }
}
