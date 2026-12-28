import 'dart:math' as math;
import 'dart:typed_data';

import 'package:vector_math/vector_math.dart';

import '../../building/domain/base_grid.dart';
import '../../building/domain/blueprints.dart';
import '../../creatures/domain/creature_family.dart';
import '../../planet/domain/planet_config.dart';
import '../../planet/domain/terrain_sampler.dart';
import '../../planet/domain/world_atlas.dart';
import '../../planet/domain/worldgen/continents.dart';
import 'culture.dart';
import 'duel.dart';
import 'folk.dart';
import 'folk_history.dart';
import 'folk_house.dart';
import 'league.dart';
import 'legendaries.dart';
import 'village.dart';

/// Las aldeas, la ciudad, los campamentos de entrenadores y la liga de un
/// planeta. Función pura de la semilla (`aldeas_y_liga.md` §4–§6).
class VillageWorld {
  VillageWorld(
    this.villages,
    this.league,
    this.legendHomes, {
    FolkRoster? roster,
    List<FolkChronicle>? chronicles,
  }) : roster = roster ?? FolkRoster.of(0),
       chronicles = chronicles ?? const [];

  /// Las razas del mundo (§14.1).
  final FolkRoster roster;

  /// La historia de cada raza, en el orden de [FolkRoster.all] (§14.3).
  final List<FolkChronicle> chronicles;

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

  /// Asentamientos al azar (§14.2): separación y tope.
  static const scatterSpacing = 900.0, citySpacing = 1200.0;
  static const maxScattered = 90, maxCities = 3;

  /// Las razas de este mundo (§14.1).
  late final FolkRoster roster = FolkRoster.of(seed);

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
          folk: _leagueFolk(site.direction),
        ),
      );
    }

    // 3b. Caseríos, pueblos y ciudades al azar (§14.2).
    _scatter(villages, start);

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
      final cu = (stadium?.u ?? 0) + math.cos(ang) * 1.6 * VillageScale.k;
      final cv = (stadium?.v ?? 0) + math.sin(ang) * 1.6 * VillageScale.k;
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
        if (!v.leagueSite) continue;
        final dist = atlas.distance(d, v.direction);
        if (dist < best) {
          best = dist;
          home = v;
        }
      }
      if (home == null || wet(d)) continue;
      villages.add(_camp(villages.length, d, home, _zoneLevel(d, start)));
    }

    final homes = _legendHomes(villages, city, start);
    final chronicles = [
      for (final f in roster.all)
        FolkChronicle.of(
          f,
          roster,
          seed,
          creature: _implemented[(seed * 13 + f.id * 7).abs() %
                  _implemented.length]
              .name,
        ),
    ];
    // 6. Ruinas de las razas que existieron y su sobreviviente (§14.3).
    _ruins(villages, homes, chronicles, start);
    // 7. Lo que se cuenta de los lugares cercanos (§14.4).
    _rumors(villages, chronicles);

    return VillageWorld(
      villages,
      League(
        masters: masters,
        council: council,
        champion: champion,
        cityId: city.id,
      ),
      homes,
      roster: roster,
      chronicles: chronicles,
    );
  }

  // ---------------------------------------------------------------------
  // Asentamientos al azar, razas y ruinas (§14).

  /// Qué terreno es [d] para una raza (§14.2).
  FolkHome homeAt(Vector3 d) {
    final h = ground(d);
    // Los sitios de asentamiento son llanos y bajos (mediana ~6 u): los
    // umbrales salen de medir la semilla 42.
    if (h > 16) return FolkHome.peaks;
    if (h > 10) return FolkHome.mountains;
    if (h < 3) return FolkHome.coast;
    final (e1, e2) = tangentBasis(d);
    for (final (a, b) in const [(1.0, 0.0), (-1.0, 0.0), (0.0, 1.0), (0.0, -1.0)]) {
      final p = (d + (e1 * a + e2 * b) * (40 / radius))..normalize();
      if (ground(p) < 0.6) return FolkHome.coast;
    }
    final c = sampler.climate(d.x, d.y, d.z);
    if (c.humidity > 0.25 && c.temperature > -0.3) return FolkHome.forest;
    return FolkHome.plains;
  }

  /// La raza de una aldea de la liga: la de su terreno, o los Llaneros si
  /// esa ya no existe (la liga siempre tiene gente).
  int _leagueFolk(Vector3 d) {
    final f = roster.commonOf(homeAt(d));
    return f.alive ? f.id : 0;
  }

  bool _farFrom(List<Village> all, Vector3 d, double gap) {
    for (final v in all) {
      if (v.kind == VillageKind.camp) continue;
      final need = (v.kind == VillageKind.city ||
              v.kind == VillageKind.metropolis)
          ? math.max(gap, citySpacing)
          : gap;
      if (atlas.distance(v.direction, d) < need) return false;
    }
    return true;
  }

  void _scatter(List<Village> villages, Vector3 start) {
    final rng = math.Random(seed * 6151 + 11);
    final plates = atlas.continents.plates;
    // Ánimo de poblado por continente: unos llenos, otros casi vacíos.
    final busy = [
      for (final p in plates)
        p.character == ContinentCharacter.openSea
            ? 0.15
            : 0.25 + 0.75 * rng.nextDouble(),
    ];
    final sites = [
      for (final s in atlas.sites)
        if (s.kind == SiteKind.settlement) s,
    ]..shuffle(rng);
    var added = 0, cities = 0;
    for (final s in sites) {
      if (added >= maxScattered) break;
      final roll = rng.nextDouble(), sizeRoll = rng.nextDouble();
      final rareRoll = rng.nextDouble(), pickRoll = rng.nextInt(1 << 20);
      final d = s.direction;
      final cont = atlas.continentAt(d);
      // Puede que sí, puede que no.
      if (roll > 0.5 * busy[cont.id]) continue;
      if (ground(d) < 2 || wet(d)) continue;
      if (!_farFrom(villages, d, scatterSpacing)) continue;
      var kind = sizeRoll < 0.08 && s.flatness > 0.6 && cities < maxCities
          ? VillageKind.metropolis
          : (sizeRoll < 0.4 ? VillageKind.town : VillageKind.hamlet);
      if (kind == VillageKind.metropolis &&
          !_farFrom(villages, d, citySpacing)) {
        kind = VillageKind.town;
      }
      final home = homeAt(d);
      Folk folk;
      if (kind == VillageKind.hamlet && rareRoll < 0.15) {
        final rare = roster.rareOf(home);
        folk = rare[pickRoll % rare.length];
      } else {
        folk = roster.commonOf(home);
      }
      // Su raza ya no existe: aquí no vive nadie.
      if (!folk.alive) continue;
      final v = _layout(
        villages.length,
        d,
        kind,
        Culture.forContinent(plates[cont.id], seed),
        cont.id,
        _zoneLevel(d, start),
        folk: folk.id,
      );
      if (v.buildings.length < 2) continue;
      villages.add(v);
      added++;
      if (kind == VillageKind.metropolis) cities++;
    }
  }

  void _ruins(
    List<Village> villages,
    List<LegendHome> homes,
    List<FolkChronicle> chronicles,
    Vector3 start,
  ) {
    final rng = math.Random(seed * 4513 + 3);
    final plates = atlas.continents.plates;
    final sites = [
      for (final s in atlas.sites)
        if (s.kind == SiteKind.ruin) s,
    ]..shuffle(rng);
    bool clearOfLegends(Vector3 d) => homes.every(
      (h) => atlas.distance(Vector3(h.x, h.y, h.z), d) >= 80,
    );
    var next = 0;
    for (final folk in roster.extinct) {
      final story = chronicles[folk.id];
      final want = 2 + rng.nextInt(3); // la ciudad muerta y 1–3 chicas
      var made = 0;
      Village? deadCity;
      while (made < want && next < sites.length) {
        final s = sites[next++];
        final d = s.direction;
        if (ground(d) < 2 || wet(d)) continue;
        if (!_farFrom(villages, d, scatterSpacing) || !clearOfLegends(d)) {
          continue;
        }
        final cont = atlas.continentAt(d);
        final v = _layout(
          villages.length,
          d,
          VillageKind.ruin,
          Culture.forContinent(plates[cont.id], seed),
          cont.id,
          _zoneLevel(d, start),
          folk: folk.id,
          name: made == 0 ? story.city : null,
        );
        if (v.buildings.where((b) => b.kind == BuildingKind.stele).isEmpty) {
          continue;
        }
        villages.add(v);
        deadCity ??= v;
        made++;
      }
      // Un sobreviviente, a veces, cerca de su ciudad muerta.
      if (deadCity == null || rng.nextDouble() >= 0.5) continue;
      final (e1, e2) = deadCity.basis;
      for (var t = 0; t < 12; t++) {
        final a = rng.nextDouble() * math.pi * 2;
        final dist = 120 + rng.nextDouble() * 200;
        final d = (deadCity.direction +
                (e1 * math.cos(a) + e2 * math.sin(a)) * (dist / radius))
            ..normalize();
        if (ground(d) < 2 || wet(d)) continue;
        final cont = atlas.continentAt(d);
        final v = _hermit(
          villages.length,
          d,
          Culture.forContinent(plates[cont.id], seed),
          cont.id,
          _zoneLevel(d, start),
          folk,
          story,
        );
        if (v == null) continue;
        villages.add(v);
        break;
      }
    }
  }

  /// Un ermitaño de una raza extinta: una casa y él (§14.3).
  Village? _hermit(
    int id,
    Vector3 d,
    CultureId cid,
    int continentId,
    int level,
    Folk folk,
    FolkChronicle story,
  ) {
    final base = _layout(id, d, VillageKind.hamlet, cid, continentId, level,
        folk: folk.id, name: 'Choza de ${story.last}');
    final house = base.buildings
        .where((b) => b.kind == BuildingKind.house)
        .firstOrNull;
    if (house == null || base.people.isEmpty) return null;
    final p = base.people.first;
    // Su choza es de piezas, como las demás (§16.1): la primera casa.
    final plan = base.plans
        .where((x) => x.house != null && base.buildings[x.building] == house)
        .firstOrNull;
    return Village(
      id: id,
      name: base.name,
      kind: VillageKind.hamlet,
      culture: cid,
      continentId: continentId,
      x: d.x,
      y: d.y,
      z: d.z,
      ground: base.ground,
      radius: math.sqrt(house.u * house.u + house.v * house.v) + house.width,
      buildings: [house],
      people: [
        Villager(
          id: p.id,
          name: story.last,
          role: VillagerRole.sage,
          temper: Temper.shy,
          home: p.home,
          work: p.work,
          plaza: p.plaza,
          legs: p.legs,
          team: p.team,
          level: level,
          shift: p.shift,
          tint: p.tint,
          folk: folk.id,
          indoors: p.indoors,
        ),
      ],
      level: level,
      folk: folk.id,
      scale: VillageScale.k,
      plans: [if (plan != null) plan.of(0)],
      rumors: [
        'Soy el último de los ${folk.name}.',
        ...story.chapters.skip(2),
      ],
    );
  }

  /// Rumores: el asentamiento más cercano y las ruinas más cercanas.
  void _rumors(List<Village> villages, List<FolkChronicle> chronicles) {
    String about(double d) => '${(d / 100).round() * 100} u';
    for (final v in villages) {
      if (!v.inhabited) continue;
      Village? near, ruin;
      var dn = 2500.0, dr = 5000.0;
      for (final o in villages) {
        if (identical(o, v) || o.kind == VillageKind.camp) continue;
        final d = atlas.distance(v.direction, o.direction);
        if (o.kind == VillageKind.ruin) {
          if (d < dr) {
            dr = d;
            ruin = o;
          }
        } else if (d < dn && d > 50) {
          dn = d;
          near = o;
        }
      }
      if (near != null) {
        v.rumors.add(
          'Hay ${near.kindWithArticle} ${roster[near.folk].ofThem} a unas '
          '${about(dn)} ${compass(v.direction, near.direction)}.',
        );
      }
      if (ruin != null) {
        final f = roster[ruin.folk];
        v.rumors.add(
          'Dicen que ${f.ofThem.replaceFirst('de los', 'los')} vivían '
          '${compass(v.direction, ruin.direction)}, a unas ${about(dr)}. '
          'Ya no queda nadie.',
        );
      }
    }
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
        if (!v.leagueSite) continue;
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
    int level, {
    int folk = 0,
    String? name,
  }) {
    const k = VillageScale.k;
    final culture = Culture.of(cid);
    final rng = math.Random(seed * 7919 + id * 104729 + 1);
    final names = NameGen(culture, seed * 31 + id * 977);
    final city = kind == VillageKind.city;
    final league = kind == VillageKind.village || city;
    final metro = kind == VillageKind.metropolis;
    final town = kind == VillageKind.town;
    final hamlet = kind == VillageKind.hamlet;
    final ruin = kind == VillageKind.ruin;
    final big = city || metro;
    // Las casas de la liga no cambian de forma; las nuevas, con la escala
    // de su raza. Todo × k: a la medida del viajero (§14.10).
    final scale = (league ? 1.0 : roster[folk].houseScale) * k;
    final (e1, e2) = tangentBasis(center);
    Vector3 at(double u, double v) =>
        (center + (e1 * u + e2 * v) / radius)..normalize();
    double h(double u, double v) => ground(at(u, v));

    // Casas de piezas (§16.1): la casa de cada edificio y su ancho en
    // celdas (3–5) según un número del generador (el mismo que antes daba
    // el ancho: así no se corre lo que sigue).
    const cell = BaseRules.cell;
    final planOf = Map<Building, FolkPlan>.identity();
    var houseTry = 0;
    int cellsOf(double t) => 3 + (t * 3).floor().clamp(0, 2);
    const houseH = FolkHouses.l + FolkHouses.roofRise;

    final buildings = <Building>[];
    final streets = <Float32List>[];
    final circles = <(double, double, double)>[]; // u, v, radio
    final clear =
        (city
            ? 2.6
            : metro
            ? 2.2
            : hamlet
            ? 1.0
            : 1.4) *
        k;
    final gap = 0.15 * k;
    bool hits(double u, double v, double r) => circles.any((c) {
      final du = u - c.$1, dv = v - c.$2;
      return du * du + dv * dv <= (r + c.$3 + gap) * (r + c.$3 + gap);
    });
    bool free(double u, double v, double r) =>
        u * u + v * v > clear * clear + r * r && !hits(u, v, r);

    /// Pone un edificio en (u, v) mirando a [yaw]; null si cae al agua, en
    /// pendiente o encima de otro.
    Building? placeAt(
      BuildingKind bk,
      double u,
      double v,
      double yaw,
      double w,
      double d,
      double ht, {
      int color = 0,
      double slope = maxSlope,
      bool plazaOk = false,
      double? radius,
      bool register = true,
      int cells = 0,
    }) {
      // Las casas en fila usan un radio chico (la calle las ordena); los
      // tramos de muralla no se anotan (van pegados uno al otro).
      final rad = radius ?? math.sqrt(w * w + d * d) / 2;
      if (plazaOk ? hits(u, v, rad) : !free(u, v, rad)) return null;
      final cy = math.cos(yaw), sy = math.sin(yaw);
      var lo = double.infinity, hi = -double.infinity;
      // El suelo bajo todo el zócalo (esquinas, medios de cada lado y el
      // centro, un poco más afuera que la pared), §14.11: en ladera el
      // zócalo de piedra tapa el desnivel sin huecos ni paredes enterradas.
      final hd = d / 2 + 0.05 * k, hw = w / 2 + 0.05 * k;
      for (final a in const [-1.0, 0.0, 1.0]) {
        for (final b in const [-1.0, 0.0, 1.0]) {
          final lu = a * hd, lv = b * hw;
          final pu = u + lu * cy - lv * sy, pv = v + lu * sy + lv * cy;
          final p = at(pu, pv);
          if (wet(p)) return null;
          final g = ground(p);
          lo = math.min(lo, g);
          hi = math.max(hi, g);
        }
      }
      if ((hi - lo) / math.sqrt(w * w + d * d) > slope) return null;
      // Delante de la puerta (+f), donde van los escalones.
      final du = d / 2 + 0.35 * k;
      final door = ground(at(u + du * cy, v + du * sy));
      // La casa de piezas, asentada como un plano del jugador (§16.1):
      // si pide demasiado cimiento, no va aquí.
      FolkPlan? plan;
      if (bk == BuildingKind.house && cells > 0) {
        final hr = math.Random(seed * 7919 + id * 104729 + 7 * ++houseTry);
        final style = FolkHouses.styleFor(culture.roofStyle, hr);
        plan = FolkHouses.seat(
          u: u,
          v: v,
          yaw: yaw,
          width: cells,
          style: style,
          heightAt: h,
          twoStory: (town || metro) && cells == 4 && hr.nextDouble() < 0.35,
        );
        if (plan == null) return null;
      }
      if (register) circles.add((u, v, rad));
      final b = Building(
        kind: bk,
        u: u,
        v: v,
        yaw: yaw,
        width: w,
        depth: d,
        height: ht,
        // Hundido bajo lo más bajo y apenas sobre lo más alto: el facetado
        // del terreno no lo deja flotar ni lo entierra.
        base: lo - 0.3 * k,
        floor: plan?.h0 ?? hi + 0.05 * k,
        windows: 1 + rng.nextInt(3),
        color: color,
        door: plan?.h0 ?? math.min(door, hi + 0.05 * k),
      );
      if (plan != null) planOf[b] = plan;
      return b;
    }

    /// Intenta poner un edificio en el anillo [ring], mirando a la plaza.
    Building? place(
      BuildingKind bk,
      double ring,
      double w,
      double d,
      double ht, {
      int color = 0,
      int cells = 0,
    }) {
      for (var t = 0; t < 14; t++) {
        final ang = rng.nextDouble() * math.pi * 2;
        final r = ring + (rng.nextDouble() - 0.5) * 0.8 * k;
        final u = math.cos(ang) * r, v = math.sin(ang) * r;
        final b = placeAt(bk, u, v, math.atan2(-v, -u), w, d, ht,
            color: color, cells: cells);
        if (b != null) return b;
      }
      return null;
    }

    void put(Building? b) {
      if (b != null) buildings.add(b);
    }

    /// Una calle de (u0, v0) a (u1, v1), con un punto por unidad.
    var streetW = 0.0;
    void street(double u0, double v0, double u1, double v1) {
      final len = math.sqrt((u1 - u0) * (u1 - u0) + (v1 - v0) * (v1 - v0));
      final n = math.max(1, len.ceil());
      final out = Float32List((n + 1) * 3);
      // La calle es plana de lado a lado: se apoya en lo más alto entre el
      // centro y los dos bordes, para que en una ladera no quede medio
      // enterrada (el borde de abajo lo tapa el faldón), §14.10.
      final half = streetW / 2;
      final su = len < 1e-9 ? 0.0 : -(v1 - v0) / len * half;
      final sv = len < 1e-9 ? 0.0 : (u1 - u0) / len * half;
      for (var i = 0; i <= n; i++) {
        final u = u0 + (u1 - u0) * i / n, v = v0 + (v1 - v0) * i / n;
        out[i * 3] = u;
        out[i * 3 + 1] = v;
        out[i * 3 + 2] =
            math.max(h(u, v), math.max(h(u + su, v + sv), h(u - su, v - sv)));
      }
      streets.add(out);
    }

    double size(double a, double b) => a + rng.nextDouble() * (b - a);
    final ring0 = (big ? 3.6 : 2.8) * k;
    var plazaR = (city ? 2.0 : (metro ? 1.8 : 1.0)) * k;
    // Trabajo de los vecinos de un caserío: la huerta.
    final fields = <Building>[];

    if (league || ruin) {
      // ── Anillos alrededor de la plaza (la liga, §5; las ruinas, §14.3).
      if (city) {
        // El estadio: un anillo de gradas de 3 u de radio (× k).
        put(place(BuildingKind.stadium, 7.5 * k, 6.2 * k, 6.2 * k, 0.6 * k));
      }
      if (league) {
        for (final (bk, color) in [
          (BuildingKind.market, culture.cloth[0]),
          (BuildingKind.sage, culture.trim),
        ]) {
          put(
            place(
              bk,
              ring0,
              size(0.7, 0.9) * scale,
              size(0.6, 0.8) * scale,
              size(0.5, 0.6) * scale,
              color: color,
            ),
          );
        }
      }
      if (kind == VillageKind.village) {
        // Reserva para el maestro (si a la aldea le toca uno, §4).
        put(
          place(
            BuildingKind.masterHall,
            ring0 + 1.6 * k,
            1.3 * k,
            1.1 * k,
            0.8 * k,
            color: culture.cloth[1],
          ),
        );
      }
      if (ruin) {
        // Torres rotas, altas (se ven de lejos), y tres estelas (§14.3).
        final n = name != null ? 2 : 1;
        for (var t = 0; t < n; t++) {
          for (var tries = 0; tries < 3; tries++) {
            final b = place(
              BuildingKind.tower,
              (3.2 + t * 2.4 + tries * 1.4) * k,
              0.8 * scale,
              0.8 * scale,
              size(3, 6) * k,
              color: culture.cloth[t % culture.cloth.length],
            );
            if (b == null) continue;
            buildings.add(b);
            break;
          }
        }
        for (var t = 0; t < 3; t++) {
          put(place(BuildingKind.stele, 1.7 * k, 0.3 * k, 0.12 * k, 0.55 * k));
        }
      }
      final want = switch (kind) {
        VillageKind.city => 26 + rng.nextInt(9),
        VillageKind.village => 8 + rng.nextInt(7),
        _ => (name != null ? 18 : 7) + rng.nextInt(6),
      };
      final rings = city || (ruin && name != null)
          ? const [4.6, 6.0, 7.4, 8.8, 10.2, 11.6, 13.0, 14.4, 15.8]
          : const [2.8, 4.2, 5.6, 7.0, 8.2];
      var ri = 0;
      var misses = 0;
      while (buildings.length < want && misses < 60) {
        final b = ruin
            ? place(
                BuildingKind.ruin,
                rings[ri % rings.length] * k,
                size(0.6, 1.2) * scale,
                size(0.55, 1.0) * scale,
                size(0.15, 0.55) * scale,
              )
            : () {
                // Ancho en celdas; fondo y alto, los de la grilla (§16.1).
                final wc = cellsOf(rng.nextDouble());
                rng
                  ..nextDouble()
                  ..nextDouble();
                return place(BuildingKind.house, rings[ri % rings.length] * k,
                    wc * cell, 2 * cell, houseH,
                    cells: wc);
              }();
        ri++;
        if (b == null) {
          misses++;
        } else {
          buildings.add(b);
        }
      }
    } else if (hamlet) {
      // ── Caserío: 3–6 casas juntas alrededor de un patio, con huerta.
      final n = 3 + rng.nextInt(4);
      final turn = rng.nextDouble() * math.pi * 2;
      for (var i = 0; i < n; i++) {
        for (var t = 0; t < 4; t++) {
          final ang = turn + (i + rng.nextDouble() * 0.3) / n * math.pi * 2;
          final r = (2.0 + rng.nextDouble() * 0.6 + t * 0.5) * k;
          final u = math.cos(ang) * r, v = math.sin(ang) * r;
          final wc = cellsOf(rng.nextDouble());
          rng
            ..nextDouble()
            ..nextDouble();
          final b = placeAt(
            BuildingKind.house,
            u,
            v,
            math.atan2(-v, -u),
            wc * cell,
            2 * cell,
            houseH,
            cells: wc,
          );
          if (b == null) continue;
          buildings.add(b);
          break;
        }
      }
      // Una o dos huertas afuera del patio.
      for (var g = 0; g < 1 + rng.nextInt(2); g++) {
        for (var t = 0; t < 8; t++) {
          final ang = rng.nextDouble() * math.pi * 2;
          final r = (3.6 + t * 0.3) * k;
          final u = math.cos(ang) * r, v = math.sin(ang) * r;
          final b = placeAt(
            BuildingKind.garden,
            u,
            v,
            math.atan2(-v, -u),
            1.4 * k,
            1.0 * k,
            0.12 * k,
          );
          if (b == null) continue;
          buildings.add(b);
          fields.add(b);
          break;
        }
      }
      // Un sendero que sale del patio.
      final out = rng.nextDouble() * math.pi * 2;
      streetW = 0.5 * k;
      street(0, 0, math.cos(out) * 6 * k, math.sin(out) * 6 * k);
    } else {
      // ── Pueblo (una calle con plaza) o ciudad (cuadrícula, plaza grande,
      // muralla con puertas y torres), §14.10.
      final theta = rng.nextDouble() * math.pi;
      final au = math.cos(theta), av = math.sin(theta); // a lo largo
      final nu = -av, nv = au; // de costado
      (double, double) xy(double a, double n) =>
          (au * a + nu * n, av * a + nv * n);
      streetW = (metro ? 1.0 : 0.9) * k;
      plazaR = (metro ? 2.2 : 1.6) * k;
      final reachHalf = metro ? (7.5 + rng.nextDouble() * 1.5) * k : 0.0;
      final block = 3.8 * k;
      // Edificios de la plaza: mercado y sabio a los lados, torres en las
      // esquinas.
      for (final (bk, side, color) in [
        (BuildingKind.market, 1.0, culture.cloth[0]),
        (BuildingKind.sage, -1.0, culture.trim),
      ]) {
        final d = size(0.7, 0.85) * scale;
        final (u, v) = xy(0, side * (plazaR + d / 2 + 0.2 * k));
        put(placeAt(bk, u, v, math.atan2(-v, -u), size(0.9, 1.1) * scale, d,
            size(0.55, 0.65) * scale, color: color, plazaOk: true));
      }
      final towers = metro ? 2 : 1;
      for (var t = 0; t < towers; t++) {
        final c = t == 0 ? 1.0 : -1.0;
        final (u, v) = xy(c * (plazaR + 0.6 * k), c * (plazaR + 0.6 * k));
        put(placeAt(BuildingKind.tower, u, v, math.atan2(-v, -u), 0.8 * scale,
            0.8 * scale, size(2.5, 4) * scale,
            color: culture.cloth[t % culture.cloth.length],
            // Torre de piedra: aguanta ladera como la muralla (§14.11).
            slope: 0.6, plazaOk: true));
      }
      // Calles: el pueblo, una; la ciudad, tres a lo largo y tres de costado.
      final lines = <(bool, double, double)>[]; // (a lo largo, desvío, medio largo)
      if (metro) {
        for (final off in [0.0, -block, block]) {
          lines
            ..add((true, off, reachHalf))
            ..add((false, off, reachHalf));
        }
      } else {
        lines.add((true, 0, (4.5 + rng.nextDouble() * 2.5) * k));
      }
      for (final (along, off, half) in lines) {
        final (u0, v0) = along ? xy(-half - 1 * k, off) : xy(off, -half - 1 * k);
        final (u1, v1) = along ? xy(half + 1 * k, off) : xy(off, half + 1 * k);
        street(u0, v0, u1, v1);
      }
      final want = metro ? 40 + rng.nextInt(20) : 9 + rng.nextInt(6);
      bool crossing(double a, double n, double margin) {
        if (!metro) return false;
        for (final off in [0.0, -block, block]) {
          if ((a - off).abs() < streetW / 2 + margin) return true;
        }
        return false;
      }

      // Casas a los dos lados de cada calle, mirando a la calle.
      for (final (along, off, half) in lines) {
        for (final sideSign in [1.0, -1.0]) {
          var t = -half;
          while (t < half && buildings.length < want + towers + 2) {
            final wc = cellsOf(rng.nextDouble());
            rng.nextDouble();
            final w = wc * cell, d = 2 * cell;
            final a = t + w / 2;
            final n = off + sideSign * (streetW / 2 + 0.15 * k + d / 2);
            // Un pasillo entre casa y casa (§16.2): cada una se lee sola.
            t += w + size(0.3, 0.6) * k;
            // Ni en la plaza ni en los cruces.
            final pa = along ? a : n, pn = along ? n : a;
            if (pa.abs() < plazaR + 0.6 * k && pn.abs() < plazaR + 0.6 * k) {
              continue;
            }
            if (crossing(a, n, w / 2 + 0.1 * k)) continue;
            final (u, v) = along ? xy(a, n) : xy(n, a);
            // Mira a la calle.
            final (fu, fv) = along ? xy(0, -sideSign) : xy(-sideSign, 0);
            rng.nextDouble();
            put(placeAt(BuildingKind.house, u, v, math.atan2(fv, fu), w, d,
                houseH,
                plazaOk: true, radius: math.min(w, d) / 2, cells: wc));
          }
        }
      }
      if (metro) {
        // Muralla: cuatro lados con puertas donde salen las calles
        // principales y torres en las puertas y las esquinas.
        final r = reachHalf + 1.6 * k;
        const seg = 1.4;
        final thick = 0.28 * k, tall = 0.8 * k;
        for (var side = 0; side < 4; side++) {
          final along = side.isEven;
          final sign = side < 2 ? 1.0 : -1.0;
          for (var t = -r; t < r - 0.1; t += seg * k) {
            final mid = t + seg * k / 2;
            final gate = mid.abs() < streetW / 2 + 0.7 * k;
            final (u, v) = along ? xy(mid, sign * r) : xy(sign * r, mid);
            final yaw = along ? math.atan2(-sign * nv, -sign * nu) : math.atan2(-sign * av, -sign * au);
            if (gate) continue;
            put(placeAt(BuildingKind.wall, u, v, yaw, seg * k * 1.02, thick, tall,
                color: culture.trim, slope: 0.6, plazaOk: true,
                radius: thick, register: false));
          }
          for (final t in [-r, streetW / 2 + 0.75 * k, -(streetW / 2 + 0.75 * k)]) {
            final (u, v) = along ? xy(t, sign * r) : xy(sign * r, t);
            put(placeAt(BuildingKind.tower, u, v, math.atan2(-v, -u), 0.7 * k,
                0.7 * k, 1.6 * k, color: culture.cloth[side % culture.cloth.length],
                slope: 0.6, plazaOk: true));
          }
        }
      }
    }
    // ── Lo de piezas que no es casa (§16.2): la plaza del pozo, huertas
    // con valla en el pueblo y faroles en la calle. Con su propio
    // generador, para no correr lo que sigue.
    final extras = <FolkPlan>[];
    final extra = math.Random(seed * 6131 + id * 271 + 5);
    /// El edificio que tapa (u, v) con [m] de margen, o null.
    Building? buildingAt(double u, double v, double m,
        {Set<Building>? skip, List<Building>? among}) {
      for (final b in among ?? buildings) {
        if (skip != null && skip.contains(b)) continue;
        // Una casa de piezas: su huella y la escalera delante de la puerta.
        if (planOf[b] case final p?) {
          final hs = p.house!;
          final du = u - p.u, dv = v - p.v;
          final sn = math.sin(p.yaw), cs = math.cos(p.yaw);
          final x = du * sn - dv * cs, z = -du * cs - dv * sn;
          if (x.abs() < hs.halfWidth + m && z.abs() < hs.halfDepth + m) {
            return b;
          }
          if ((x - hs.threshold.x).abs() < cell / 2 + m &&
              z < 0 &&
              z > hs.outside.z - m) {
            return b;
          }
          continue;
        }
        final du = u - b.u, dv = v - b.v;
        final a = du * math.cos(b.yaw) + dv * math.sin(b.yaw);
        final c = -du * math.sin(b.yaw) + dv * math.cos(b.yaw);
        if (a > -b.depth / 2 - m &&
            a < b.depth / 2 + m &&
            c.abs() < b.width / 2 + m) {
          return b;
        }
      }
      return null;
    }

    bool inBuilding(double u, double v, double m) =>
        buildingAt(u, v, m) != null;

    bool onStreet(double u, double v, double m) {
      final r = streetW / 2 + m;
      for (final line in streets) {
        for (var i = 0; i + 1 < line.length; i += 3) {
          final du = u - line[i], dv = v - line[i + 1];
          if (du * du + dv * dv < r * r) return true;
        }
      }
      return false;
    }

    // ── Casas con carácter (§17.4): ocupan el lugar de una casa común (y
    // de la que quede debajo), con su frente en la misma línea.
    final taste = math.Random(seed * 8053 + id * 389 + 11);
    bool grandAt(Building old, String gid) {
      const c = FolkHouses.c;
      final bp = FolkHouses.grandPlan(gid);
      final w = bp.width * c, d = bp.depth * c;
      final cy = math.cos(old.yaw), sy = math.sin(old.yaw);
      (double, Set<Building>, double, double, double)? best;
      final span = math.sqrt(w * w + d * d) / 2 + 1.5;
      final near = [
        for (final b in buildings)
          if (math.sqrt((b.u - old.u) * (b.u - old.u) +
                  (b.v - old.v) * (b.v - old.v)) <
              span + 4 * c + d / 2 + math.sqrt(b.width * b.width + b.depth * b.depth))
            b,
      ];
      final road = <(double, double)>[
        for (final line in streets)
          for (var i = 0; i + 1 < line.length; i += 3)
            if ((line[i] - old.u).abs() < span + 4 * c + d &&
                (line[i + 1] - old.v).abs() < span + 4 * c + d)
              (line[i], line[i + 1]),
      ];
      final half2 = streetW * streetW / 4;
      for (var t = 0; t < 9; t++) {
        // Corrida a lo largo del frente: 0, 1, −1, 2, −2… celdas.
        final slide = (t.isOdd ? 1 : -1) * ((t + 1) ~/ 2) * c;
        final back = old.depth / 2 - d / 2;
        final cu = old.u + cy * back - sy * slide;
        final cv = old.v + sy * back + cy * slide;
        final gone = <Building>{old};
        var ok = true;
        // Primero lo barato de descartar: agua o demasiado desnivel.
        var lo = double.infinity, hi = -double.infinity;
        for (final a in const [-0.5, 0.0, 0.5]) {
          for (final s in const [-0.5, 0.0, 0.5]) {
            final p = at(cu + cy * a * d - sy * s * w, cv + sy * a * d + cy * s * w);
            if (wet(p)) ok = false;
            final g = ground(p);
            lo = math.min(lo, g);
            hi = math.max(hi, g);
          }
        }
        if (!ok || hi - lo > PlanSeat.tallFooting) continue;
        // La huella con un paso alrededor; adelante, además, la entrada.
        for (var a = -d / 2 - 0.4; ok && a <= d / 2 + 1.0; a += 0.35) {
          for (var s = -w / 2 - 0.4; ok && s <= w / 2 + 0.4; s += 0.35) {
            final pu = cu + cy * a - sy * s, pv = cv + sy * a + cy * s;
            final inside = a <= d / 2;
            if (inside &&
                (pu * pu + pv * pv < (plazaR + 0.3) * (plazaR + 0.3) ||
                    road.any((q) =>
                        (pu - q.$1) * (pu - q.$1) + (pv - q.$2) * (pv - q.$2) <
                        half2))) {
              ok = false;
            } else if (buildingAt(pu, pv, 0.1, skip: gone, among: near) case final b?) {
              final plain =
                  b.kind == BuildingKind.house && planOf[b]?.house?.grand == null;
              if (plain && gone.length < 3) {
                gone.add(b);
              } else {
                ok = false;
              }
            }
          }
        }
        if (!ok) continue;
        final cost = gone.length + 0.01 * t;
        if (best == null || cost < best.$1) best = (cost, gone, cu, cv, lo);
        if (gone.length == 1) break;
      }
      if (best == null) return false;
      final (_, gone, cu, cv, lo) = best;
      // Que siga habiendo casas comunes: la aldea no se vacía.
      final plainLeft = buildings
          .where((b) => b.kind == BuildingKind.house && !gone.contains(b))
          .length;
      if (plainLeft < (hamlet ? 2 : 4)) return false;
      final plan = FolkHouses.grand(
          id: gid, u: cu, v: cv, yaw: old.yaw, heightAt: h);
      if (plan == null) return false;
      final top = plan.house!.wallTop;
      final b = Building(
        kind: old.kind,
        u: cu,
        v: cv,
        yaw: old.yaw,
        width: w,
        depth: d,
        // El humo sale de «alto + 0,35 del fondo»: la boca de la chimenea.
        height: top - d * 0.35,
        base: lo - 0.4 * k,
        floor: plan.h0,
        windows: old.windows,
        color: old.color,
        door: plan.h0,
      );
      circles.removeWhere((q) => gone.any((g) => g.u == q.$1 && g.v == q.$2));
      for (var a = -d / 2 + c; a < d / 2; a += 2 * c) {
        for (var s = -w / 2 + c; s < w / 2; s += 2 * c) {
          circles.add((cu + cy * a - sy * s, cv + sy * a + cy * s, c * 1.4));
        }
      }
      buildings[buildings.indexOf(old)] = b;
      buildings.removeWhere(gone.contains);
      planOf[b] = plan;
      return true;
    }

    if (!ruin) {
      // Las de la plaza, en la casa común más cercana al centro donde
      // entren; la granja, en la más lejana. La del sabio, en su lugar.
      void settle(String gid, {bool far = false}) {
        final spots = [
          for (final b in buildings)
            if (b.kind == BuildingKind.house && planOf[b]?.house?.grand == null)
              b,
        ]..sort((a, b) => (far ? -1 : 1) *
            (a.u * a.u + a.v * a.v).compareTo(b.u * b.u + b.v * b.v));
        for (final b in spots.take(8)) {
          if (grandAt(b, gid)) return;
        }
      }

      if (hamlet) {
        if (taste.nextDouble() < 0.6) settle(FolkHouses.farm, far: true);
      } else {
        final wise =
            buildings.where((b) => b.kind == BuildingKind.sage).firstOrNull;
        if (wise != null) grandAt(wise, FolkHouses.sage);
        settle(FolkHouses.inn);
        settle(FolkHouses.forge);
        settle(FolkHouses.farm, far: true);
      }
    }

    if (hamlet || town || metro) {
      extras.add(FolkHouses.plaza(h));
      // Los aldeanos no se paran dentro del pozo.
      circles.add((0, 0, 2.6));
    }
    if (town) {
      // Una o dos huertas detrás de las casas, fuera de las calles.
      for (var g = 0; g < 1 + extra.nextInt(2); g++) {
        for (var t = 0; t < 12; t++) {
          final ang = extra.nextDouble() * math.pi * 2;
          final r = (3.2 + t * 0.35 + extra.nextDouble()) * k;
          final u = math.cos(ang) * r, v = math.sin(ang) * r;
          if (inBuilding(u, v, 2.3) || onStreet(u, v, 2.3)) continue;
          final b = placeAt(BuildingKind.garden, u, v, math.atan2(-v, -u),
              1.4 * k, 1.0 * k, 0.12 * k,
              plazaOk: true);
          if (b == null) continue;
          buildings.add(b);
          fields.add(b);
          break;
        }
      }
    }
    for (final b in fields) {
      extras.add(FolkHouses.fence(
        u: b.u,
        v: b.v,
        yaw: b.yaw,
        w: (b.width / cell).ceil(),
        d: (b.depth / cell).ceil(),
        heightAt: h,
      ));
    }
    if (town || metro) {
      // Un farol cada ~6 u a lo largo de cada calle, alternando el lado.
      final lamps = <(double, double)>[];
      for (final line in streets) {
        var side = 1.0, walked = 3.0;
        for (var i = 0; i + 5 < line.length; i += 3) {
          final du = line[i + 3] - line[i], dv = line[i + 4] - line[i + 1];
          final len = math.sqrt(du * du + dv * dv);
          if (len < 1e-6) continue;
          walked += len;
          if (walked < 6) continue;
          // Al borde de la calle, entre las escaleras de las casas.
          final off = streetW / 2 - 0.15;
          final pu = line[i] - dv / len * off * side;
          final pv = line[i + 1] + du / len * off * side;
          side = -side;
          if (pu * pu + pv * pv < (plazaR + 0.5 * k) * (plazaR + 0.5 * k)) {
            continue;
          }
          if (inBuilding(pu, pv, 0.25) || wet(at(pu, pv))) continue;
          // En un cruce no cae sobre la otra calle.
          var crossing = false;
          for (final other in streets) {
            if (identical(other, line)) continue;
            for (var j = 0; j + 1 < other.length; j += 3) {
              final eu = pu - other[j], ev = pv - other[j + 1];
              if (eu * eu + ev * ev < streetW * streetW / 4) crossing = true;
            }
          }
          if (crossing) continue;
          walked = 0;
          lamps.add((pu, pv));
        }
      }
      if (lamps.isNotEmpty) extras.add(FolkHouses.lamps(lamps, h));
    }

    var reach = 2.0 * k;
    for (final b in buildings) {
      reach = math.max(reach, math.sqrt(b.u * b.u + b.v * b.v) + b.width);
    }
    if (ruin) {
      return Village(
        id: id,
        name: name ?? names.name(long: true),
        kind: kind,
        culture: cid,
        continentId: continentId,
        x: center.x,
        y: center.y,
        z: center.z,
        ground: ground(center),
        radius: reach,
        buildings: buildings,
        people: [],
        level: level,
        folk: folk,
        scale: k,
      );
    }

    // Aldeanos (§6).
    final people = <Villager>[];
    Vector3 point(double u, double v) => Vector3(u, v, h(u, v));
    Vector3 door(Building b) {
      if (planOf[b] case final p? when p.house != null) {
        return p.villagePoint(p.house!.outside);
      }
      final off = b.kind == BuildingKind.stadium
          ? 3.3 * k
          : b.depth / 2 + 0.18 * k;
      final u = b.u + math.cos(b.yaw) * off, v = b.v + math.sin(b.yaw) * off;
      return point(u, v);
    }

    Float32List leg(Vector3 a, Vector3 b) {
      final len = math.sqrt(
        (b.x - a.x) * (b.x - a.x) + (b.y - a.y) * (b.y - a.y),
      );
      final n = math.max(1, (len / (0.5 * k)).ceil());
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

    /// Los tres caminos de la rutina (§6). Con casa de piezas (§16.6), la
    /// casa queda adentro y los caminos cruzan la puerta: adentro → umbral
    /// → afuera (pasada la escalera) → trabajo, y al revés de noche.
    List<Float32List> legsOf(
        FolkPlan? plan, Vector3 home, Vector3 work, Vector3 plaza) {
      final hs = plan?.house;
      if (plan == null || hs == null) {
        return [leg(home, work), leg(work, plaza), leg(plaza, home)];
      }
      final thr = plan.villagePoint(hs.threshold);
      final out = plan.villagePoint(hs.outside);
      final way = [for (final p in hs.approach) plan.villagePoint(p)];
      Float32List join(List<Vector3> head, Float32List mid, List<Vector3> tail) {
        final r = Float32List((head.length + tail.length) * 3 + mid.length);
        var o = 0;
        for (final p in head) {
          r[o++] = p.x;
          r[o++] = p.y;
          r[o++] = p.z;
        }
        r.setAll(o, mid);
        o += mid.length;
        for (final p in tail) {
          r[o++] = p.x;
          r[o++] = p.y;
          r[o++] = p.z;
        }
        return r;
      }

      return [
        join([home, thr, ...way], leg(out, work), const []),
        leg(work, plaza),
        join(const [], leg(plaza, out), [...way.reversed, thr, home]),
      ];
    }

    Vector3 freeSpot(double r0, double r1) {
      for (var t = 0; t < 12; t++) {
        final ang = rng.nextDouble() * math.pi * 2;
        final r = r0 + rng.nextDouble() * (r1 - r0);
        final u = math.cos(ang) * r, v = math.sin(ang) * r;
        if (!wet(at(u, v)) && !hits(u, v, 0.05 * k)) return point(u, v);
      }
      return point(0.8 * k, 0);
    }

    final houses = [
      for (final b in buildings)
        if (b.kind == BuildingKind.house) b,
    ];
    final roles = <VillagerRole>[
      if (!hamlet) ...[VillagerRole.trader, VillagerRole.sage],
      if (league)
        for (var i = 0; i < (city ? 2 : 2 + rng.nextInt(2)); i++)
          VillagerRole.trainer,
      if (town && rng.nextBool()) VillagerRole.trainer,
      if (metro)
        for (var i = 0; i < 1 + rng.nextInt(2); i++) VillagerRole.trainer,
    ];
    final count = switch (kind) {
      VillageKind.city => 20,
      VillageKind.village => 6 + rng.nextInt(7),
      VillageKind.hamlet => 3 + rng.nextInt(4),
      VillageKind.town => 10 + rng.nextInt(5),
      _ => 28 + rng.nextInt(9),
    };
    while (roles.length < count) {
      roles.add(VillagerRole.neighbor);
    }
    // Raza de cada uno: las ciudades mezclan (§14.1). Con su propio
    // generador, para no mover lo que ya salía en las aldeas de la liga.
    final mix = math.Random(seed * 3907 + id * 61 + 17);
    final others = [
      for (final f in roster.living)
        if (f.id != folk) f.id,
    ];
    int folkOf() => big && others.isNotEmpty && mix.nextDouble() < 0.3
        ? others[mix.nextInt(others.length)]
        : -1;
    for (var i = 0; i < roles.length; i++) {
      final role = roles[i];
      Building? own;
      if (role == VillagerRole.trader) {
        own = buildings.where((b) => b.kind == BuildingKind.market).firstOrNull;
      } else if (role == VillagerRole.sage) {
        own = buildings.where((b) => b.kind == BuildingKind.sage).firstOrNull;
      }
      final homeB = own ?? (houses.isEmpty ? null : houses[i % houses.length]);
      final homePlan = homeB == null ? null : planOf[homeB];
      final home = homeB == null
          ? freeSpot(2 * k, 4 * k)
          : homePlan?.house != null
              ? homePlan!.villagePoint(homePlan.house!.stand)
              : door(homeB);
      final work = switch (role) {
        VillagerRole.trainer => freeSpot(reach + 0.6 * k, reach + 4 * k),
        _ when own != null => door(own),
        _ when fields.isNotEmpty => () {
          // En la huerta, a lo largo de un surco.
          final f = fields[i % fields.length];
          final s = (rng.nextDouble() - 0.5) * f.width * 0.8;
          return point(
            f.u - math.sin(f.yaw) * s,
            f.v + math.cos(f.yaw) * s,
          );
        }(),
        _ => freeSpot(1.6 * k, reach),
      };
      final plaza = freeSpot(plazaR + 0.3 * k, plazaR + 1.4 * k);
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
          legs: legsOf(homePlan, home, work, plaza),
          indoors: homePlan?.house != null,
          team: team,
          level: level,
          shift: (rng.nextDouble() - 0.5) * 0.8,
          tint: culture.cloth[rng.nextInt(culture.cloth.length)],
          quest: _quest(rng, pid, role, culture, continentId, center),
          folk: folkOf(),
        ),
      );
    }
    if (town || metro) {
      // El sereno: de noche da vueltas a la plaza (§14.4).
      final ringR = plazaR + 0.9 * k;
      final loop = Float32List(13 * 3);
      for (var j = 0; j <= 12; j++) {
        final a = j / 12 * math.pi * 2;
        final u = math.cos(a) * ringR, v = math.sin(a) * ringR;
        loop[j * 3] = u;
        loop[j * 3 + 1] = v;
        loop[j * 3 + 2] = h(u, v);
      }
      final work = Vector3(loop[0], loop[1], loop[2]);
      final homeB = houses.isEmpty ? null : houses.last;
      final homePlan = homeB == null ? null : planOf[homeB];
      final home = homeB == null
          ? freeSpot(2 * k, 4 * k)
          : homePlan?.house != null
              ? homePlan!.villagePoint(homePlan.house!.stand)
              : door(homeB);
      final plaza = freeSpot(plazaR + 0.3 * k, plazaR + 1.4 * k);
      people.add(
        Villager(
          id: 'aldea:$id:sereno',
          name: names.name(),
          role: VillagerRole.neighbor,
          temper: Temper.values[rng.nextInt(Temper.values.length)],
          home: home,
          work: work,
          plaza: plaza,
          legs: legsOf(homePlan, home, work, plaza),
          indoors: homePlan?.house != null,
          team: _team(rng, 1, level),
          level: level,
          shift: 0,
          tint: culture.trim,
          night: true,
          patrol: loop,
        ),
      );
    }

    return Village(
      id: id,
      // Al final, como siempre: así no cambian las aldeas de la liga.
      name: name ?? names.name(long: rng.nextBool()),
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
      folk: folk,
      scale: k,
      streets: streets,
      streetWidth: streetW,
      plans: [
        for (final (i, b) in buildings.indexed)
          if (planOf[b] case final p?) p.of(i),
        ...extras,
      ],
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
        ? Vector3(1.2 * VillageScale.k, 0, h(1.2 * VillageScale.k, 0))
        : () {
            final off = b.depth / 2 + 0.25 * VillageScale.k;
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
