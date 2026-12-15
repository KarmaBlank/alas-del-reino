import 'dart:math' as math;

import 'package:vector_math/vector_math.dart';

import '../../planet/domain/planet_config.dart';
import '../../planet/domain/terrain_sampler.dart';
import 'titan_forms.dart';
import 'colossus_kinds.dart';
import 'colossus_pathfinder.dart';
import 'colossus_walker.dart';
import 'terrain_cost_map.dart';
import 'titan_bond.dart';

/// Las rutas de la tortuga colosal (`colosales.md` §7.1): la primera pasa
/// a la vista del jugador; después camina de un punto de corredor a otro
/// de su continente. Dart puro y determinista (semilla); las cuentas
/// largas van en un isolate.
/// Un titán por poner (§12.1): su id, su especie y su primera ruta.
typedef TitanPlan = ({String id, ColossusKind kind, ColossusRoute route});

abstract final class ColossusPlan {
  /// Cómo camina: de tierra, de [ColossusShape.height] de alto.
  static final gait = ColossusGait.land(ColossusShape.height);

  /// Rapidez de crucero (u/s), la de `firstSighting`.
  static const speed = 3.0;

  /// Arma el mapa de costo y la primera ruta, a la vista de [viewer]
  /// (dirección). ~1 s: en un isolate.
  static (TerrainCostMap, ColossusRoute?) first(
    PlanetConfig config,
    List<ProtectedZone> zones,
    Vector3 viewer,
  ) {
    final map = TerrainCostMap.build(config, zones: zones);
    final finder = ColossusPathfinder(map, seed: config.seed);
    return (map, finder.firstSighting(viewer, gait, speed: speed));
  }

  /// La ruta siguiente, desde [from] (dirección) hasta una celda al azar
  /// de un corredor de su continente a 2–8 km (o, si no hay, cualquier
  /// celda caminable a esa distancia). [leg]: cuántas rutas lleva (para
  /// que cada una sea distinta y la misma en cualquier máquina).
  static ColossusRoute? next(
    TerrainCostMap map,
    Vector3 from,
    int seed,
    int leg, {
    ColossusGait? gait,
  }) {
    final g = gait ?? ColossusPlan.gait;
    final rng = math.Random(seed * 7919 + leg * 104729);
    final finder = ColossusPathfinder(map, seed: seed);
    final here = map.cellOf(from.x, from.y, from.z);
    final continent = map.continents[here];
    final candidates = <int>[];
    final corridor = g.sea ? null : map.corridors[continent];
    if (corridor != null) {
      for (final c in corridor.cells) {
        final d = map.distance(here, c);
        if (d > 2000 && d < 8000) candidates.add(c);
      }
    }
    if (candidates.isEmpty) {
      for (var c = 0; c < map.cellCount; c++) {
        // Los de mar van por cualquier mar (§12.3).
        if (!g.sea && map.continents[c] != continent) continue;
        if (!map.standable(c, g)) continue;
        final d = map.distance(here, c);
        if (d > 2000 && d < 8000) candidates.add(c);
      }
    }
    // Unos intentos: un destino puede quedar encerrado.
    for (var t = 0; t < 6 && candidates.isNotEmpty; t++) {
      final c = candidates[rng.nextInt(candidates.length)];
      final route = finder.findPath(from, map.direction(c), g);
      if (route != null && route.length > 500) return route;
    }
    return null;
  }

  /// Las especies de tierra de los otros continentes, en rueda (§12.1).
  static const landKinds = [
    ColossusKind.escarcha,
    ColossusKind.arboleda,
    ColossusKind.cresta,
    ColossusKind.duna,
  ];

  /// Las de tierra de los otros continentes en el planeta cargado: las
  /// de siempre en modo clásico; en uno generado, las suyas sin la del
  /// inicio (`fauna_por_planeta.md` §7).
  static List<ColossusKind> get landKindsNow {
    if (TitanForms.active == null) return landKinds;
    final mine = [
      for (final k in TitanForms.kindsOf(TitanRealm.tierra))
        if (k != ColossusKind.tortuga) k,
    ];
    return mine.isEmpty ? const [ColossusKind.tortuga] : mine;
  }

  /// El bioma pesa (`fauna_por_planeta.md` §7.1): en un planeta generado,
  /// la serpiente de montaña va al continente cuyo corredor va más alto y
  /// el excavador al más seco y caliente. Continente → especie.
  static Map<int, ColossusKind> _byBiome(
    TerrainCostMap map,
    List<Corridor> all,
    int start,
    Climate Function(Vector3 dir)? climate,
  ) {
    final out = <int, ColossusKind>{};
    if (TitanForms.active == null) return out;
    final kinds = landKindsNow;
    ColossusKind? slot(TitanArchetype a) {
      for (final k in kinds) {
        if (k.form.archetype == a) return k;
      }
      return null;
    }

    final open = [
      for (final c in all)
        if (c.continent != start) c,
    ];
    double high(Corridor c) {
      var sum = 0.0;
      for (final cell in c.cells) {
        sum += map.heights[cell];
      }
      return c.cells.isEmpty ? 0 : sum / c.cells.length;
    }

    double dry(Corridor c) {
      if (climate == null || c.cells.isEmpty) return 0;
      var sum = 0.0;
      const n = 5;
      for (var i = 0; i < n; i++) {
        final cell = c.cells[(i * (c.cells.length - 1)) ~/ (n - 1)];
        final w = climate(map.direction(cell));
        sum += w.temperature - w.humidity;
      }
      return sum / n;
    }

    void place(TitanArchetype a, double Function(Corridor) score) {
      final k = slot(a);
      if (k == null || open.isEmpty) return;
      var best = open.first;
      for (final c in open) {
        if (score(c) > score(best)) best = c;
      }
      out[best.continent] = k;
      open.remove(best);
    }

    place(TitanArchetype.mountainSerpent, high);
    place(TitanArchetype.digger, dry);
    return out;
  }

  /// Cuántos de mar y de cielo (§12.1).
  static const seaCount = 3, skyCount = 3;

  /// Los de tierra (§12.1): uno por cada continente con corredor que no
  /// es [startContinent] (el de la tortuga), del corredor más largo al más
  /// corto, cada uno de una punta de su corredor a la otra. La especie
  /// rota por [landKinds]. Determinista.
  static List<TitanPlan> lands(
    TerrainCostMap map,
    int seed,
    int startContinent, {
    Climate Function(Vector3 dir)? climate,
  }) {
    final all = map.corridors.values.toList()
      ..sort((a, b) {
        final d = b.length.compareTo(a.length);
        return d != 0 ? d : a.continent.compareTo(b.continent);
      });
    final finder = ColossusPathfinder(map, seed: seed);
    final out = <TitanPlan>[];
    final picked = _byBiome(map, all, startContinent, climate);
    for (final c in all) {
      if (c.continent == startContinent) continue;
      final kinds = landKindsNow;
      final kind = picked[c.continent] ?? kinds[out.length % kinds.length];
      final g = ColossusGait.land(kind.height);
      var route = finder.findPath(map.direction(c.a), map.direction(c.b), g);
      if (route == null || route.length <= 500) {
        route = next(map, map.direction(c.a), seed, c.continent, gait: g);
      }
      if (route == null) continue;
      out.add((id: '${kind.name}@${c.continent}', kind: kind, route: route));
    }
    return out;
  }

  /// Los de mar (§12.1): [seaCount] en agua honda, lejos uno del otro
  /// (el primero, en el agua honda más cercana a [viewer] si lo hay
  /// (§11.8.1: que pase cerca de la costa del inicio), o al azar por la
  /// semilla; cada siguiente, el más lejano de los ya puestos). Nadan de
  /// ahí a otro mar a 2–8 km ([next]).
  static List<TitanPlan> seas(
    TerrainCostMap map,
    int seed, [
    Vector3? viewer,
  ]) {
    final deep = [
      for (var c = 0; c < map.cellCount; c += 5)
        if (map.standable(c, ColossusGait.ocean)) c,
    ];
    if (deep.isEmpty) return const [];
    final rng = math.Random(seed * 31 + 5);
    final kinds = ColossusKind.of(TitanRealm.mar);
    final picks = <int>[];
    final out = <TitanPlan>[];
    // Una ruta de 2–8 km desde [pick] (null si su mar es chico o cerrado).
    ColossusRoute? swim(int pick, int n) {
      ColossusRoute? route;
      for (var leg = 0; leg < 3 && route == null; leg++) {
        route = next(
          map,
          map.direction(pick),
          seed,
          n + 10 * leg,
          gait: ColossusGait.ocean,
        );
      }
      return route;
    }

    void add(int pick, ColossusRoute route) {
      final n = 100 + out.length;
      final kind = kinds[out.length % kinds.length];
      out.add((id: '${kind.name}@$n', kind: kind, route: route));
    }

    // El primero, en el agua honda más cercana al inicio donde se pueda
    // nadar (§11.8.1): las más cercanas pueden ser un lago hondo cerrado,
    // así que se prueban en orden (saltando las vecinas de una que falló).
    if (viewer != null) {
      final v = map.cellOf(viewer.x, viewer.y, viewer.z);
      final byNear = [...deep]
        ..sort((a, b) => map.distance(a, v).compareTo(map.distance(b, v)));
      final failed = <int>[];
      for (final c in byNear) {
        if (failed.length >= 10) break;
        if (failed.any((f) => map.distance(c, f) < 800)) continue;
        final route = swim(c, 100);
        if (route == null) {
          failed.add(c);
          continue;
        }
        picks.add(c);
        add(c, route);
        break;
      }
    }
    // Unos intentos: un mar puede quedar encerrado (se busca el siguiente
    // más lejano).
    for (var tries = 0; out.length < seaCount && tries < 12; tries++) {
      final int pick;
      if (picks.isEmpty) {
        pick = deep[rng.nextInt(deep.length)];
      } else {
        var best = -1;
        var far = -1.0;
        for (final c in deep) {
          var near = double.infinity;
          for (final p in picks) {
            near = math.min(near, map.distance(c, p));
          }
          if (near > far) {
            far = near;
            best = c;
          }
        }
        if (best < 0 || far < 3000) break;
        pick = best;
      }
      picks.add(pick);
      final route = swim(pick, 100 + out.length);
      if (route == null) continue;
      add(pick, route);
    }
    return out;
  }

  /// Distancia del viajero a la que empieza el primero de cielo (u): a
  /// 3 u/s le pasa por encima a los ~2 min (§12.4; a los 5 min no se
  /// alcanzaba a ver).
  static const skyFirstStart = 400.0;

  /// En línea de [from] por encima de [viewer] (direcciones) y 2 km más
  /// allá (§12.4: su sombra le pasa por encima).
  static ColossusRoute skyOver(Vector3 from, Vector3 viewer, double radius) {
    final a = from.normalized(), v = viewer.normalized();
    // El rumbo con que llega, en el viajero.
    final dir = v - a;
    dir.sub(v * dir.dot(v));
    if (dir.length2 < 1e-12) return skyNext(a, 0, 0, radius);
    dir.normalize();
    final ang = 2000 / radius;
    final beyond = (v * math.cos(ang) + dir * math.sin(ang))..normalize();
    final first = skyLine(a, v, radius);
    return ColossusRoute([
      ...first.points,
      ...skyLine(v, beyond, radius).points.skip(1),
    ], radius);
  }

  /// Los de cielo (§12.1): [skyCount] repartidos por un gran círculo al
  /// azar (a 120° uno del otro), cada uno en línea a 2–8 km ([skyNext]).
  /// El primero, si hay [viewer], empieza a [skyFirstStart] de él y le
  /// pasa por encima (§12.4: que se vea su gran sombra al empezar).
  static List<TitanPlan> skies(int seed, double radius, [Vector3? viewer]) {
    final rng = math.Random(seed * 37 + 11);
    final a = _randomDir(rng);
    var axis = a.cross(_randomDir(rng));
    if (axis.length2 < 1e-6) axis = a.cross(Vector3(0, 1, 0.3));
    axis.normalize();
    final kinds = ColossusKind.of(TitanRealm.cielo);
    return [
      for (var i = 0; i < skyCount; i++)
        () {
          final kind = kinds[i % kinds.length];
          final from = Quaternion.axisAngle(axis, i * 2 * math.pi / skyCount)
              .rotated(a.clone())
            ..normalize();
          final v = viewer;
          if (i == 0 && v != null) {
            // Del lado de un rumbo al azar, a [skyFirstStart] del viajero.
            final up = v.normalized();
            var e = Vector3(0, 1, 0).cross(up);
            if (e.length2 < 1e-6) e = Vector3(1, 0, 0).cross(up);
            e.normalize();
            final n = up.cross(e);
            final b = rng.nextDouble() * 2 * math.pi;
            final side = e * math.cos(b) + n * math.sin(b);
            final ang = skyFirstStart / radius;
            final start = (up * math.cos(ang) + side * math.sin(ang))
              ..normalize();
            return (
              id: '${kind.name}@${200 + i}',
              kind: kind,
              route: skyOver(start, up, radius),
            );
          }
          return (
            id: '${kind.name}@${200 + i}',
            kind: kind,
            route: skyNext(from, seed, 200 + i, radius),
          );
        }(),
    ];
  }

  static Vector3 _randomDir(math.Random rng) {
    final z = rng.nextDouble() * 2 - 1, t = rng.nextDouble() * 2 * math.pi;
    final r = math.sqrt(1 - z * z);
    return Vector3(r * math.cos(t), z, r * math.sin(t));
  }

  /// Un vuelo (§12.3): de [from] en línea (gran círculo) a 2–8 km hacia
  /// un rumbo al azar. Sin mapa: al instante y el mismo en cualquier
  /// máquina.
  static ColossusRoute skyNext(
    Vector3 from,
    int seed,
    int leg,
    double radius,
  ) {
    final rng = math.Random(seed * 7919 + leg * 104729 + 17);
    final up = from.normalized();
    var east = Vector3(0, 1, 0).cross(up);
    if (east.length2 < 1e-6) east = Vector3(1, 0, 0).cross(up);
    east.normalize();
    final north = up.cross(east);
    final bearing = rng.nextDouble() * 2 * math.pi;
    final dir = east * math.cos(bearing) + north * math.sin(bearing);
    final d = 2000 + rng.nextDouble() * 6000;
    final ang = d / radius;
    final to = (up * math.cos(ang) + dir * math.sin(ang))..normalize();
    return skyLine(up, to, radius);
  }

  /// Línea por el gran círculo de [from] a [to] (direcciones), con un
  /// punto cada ~250 u.
  static ColossusRoute skyLine(Vector3 from, Vector3 to, double radius) {
    final a = from.normalized(), b = to.normalized();
    final ang = math.acos(a.dot(b).clamp(-1.0, 1.0));
    final n = math.max(1, (ang * radius / 250).ceil());
    final s = math.sin(ang);
    return ColossusRoute([
      for (var k = 0; k <= n; k++)
        if (s < 1e-9)
          a.clone()
        else
          (a * (math.sin((1 - k / n) * ang) / s) +
                b * (math.sin(k / n * ang) / s))
            ..normalize(),
    ], radius);
  }

  /// «Ir hacia donde miras» (§11.4): de [from] a la celda caminable más
  /// cercana a [target] (direcciones), a ≤ [TitanCourse.aimSlack] u de
  /// él. Null si no hay celda o camino.
  static ColossusRoute? toward(
    TerrainCostMap map,
    Vector3 from,
    Vector3 target,
    int seed,
    ColossusGait gait,
  ) {
    final t = target.normalized();
    final near = map.cellOf(t.x, t.y, t.z);
    // Desde la celda del punto, por vecinos, la primera que se puede pisar.
    final seen = {near};
    final queue = [near];
    int? best;
    for (var k = 0; k < queue.length && best == null; k++) {
      final c = queue[k];
      if (map.distanceTo(c, t.x, t.y, t.z) > TitanCourse.aimSlack) continue;
      if (map.standable(c, gait)) {
        best = c;
        break;
      }
      for (var m = 0; m < 8; m++) {
        final o = map.neighbors[c * 8 + m];
        if (o >= 0 && seen.add(o)) queue.add(o);
      }
    }
    if (best == null) return null;
    final finder = ColossusPathfinder(map, seed: seed);
    return finder.findPath(from, map.direction(best), gait);
  }

  /// Que lo vea pronto (§11.1): de [from] a 1–3 km de [viewer].
  static ColossusRoute? approach(
    TerrainCostMap map,
    Vector3 from,
    Vector3 viewer,
    int seed,
    ColossusGait gait,
  ) => ColossusPathfinder(map, seed: seed).approach(from, viewer, gait);

  /// La tortuga y todos los demás (§12.1) en un solo isolate (~1–2 s).
  static (TerrainCostMap, ColossusRoute?, List<TitanPlan>) all(
    PlanetConfig config,
    List<ProtectedZone> zones,
    Vector3 viewer,
  ) {
    final (map, first) = ColossusPlan.first(config, zones, viewer);
    final start = map.continents[map.cellOf(viewer.x, viewer.y, viewer.z)];
    final sampler = TitanForms.active == null ? null : TerrainSampler(config);
    return (
      map,
      first,
      [
        ...lands(
          map,
          config.seed,
          start,
          climate: sampler == null
              ? null
              : (d) => sampler.climate(d.x, d.y, d.z),
        ),
        ...seas(map, config.seed, viewer),
        ...skies(config.seed, map.planetRadius, viewer),
      ],
    );
  }
}
