import 'dart:math' as math;

import 'package:vector_math/vector_math.dart';

import '../../creatures/domain/creature_family.dart';
import '../../planet/domain/terrain_sampler.dart';
import 'culture.dart';
import 'duel.dart';
import 'village.dart';
import 'village_planner.dart';
import 'village_progress.dart';

/// La arena de duelos de una aldea (`carreras_tierra_agua.md` §6).
class Arena {
  const Arena({
    required this.villageId,
    required this.x,
    required this.y,
    required this.z,
    required this.ground,
    required this.guardian,
    required this.culture,
  });

  final int villageId;

  /// Dirección unitaria del centro y altura del suelo ahí (u sobre el mar).
  final double x, y, z, ground;

  /// El guardián que descansa en el centro.
  final DuelCreature guardian;

  /// La cultura de la aldea (colores de los estandartes).
  final CultureId culture;

  Vector3 get direction => Vector3(x, y, z);

  /// Clave para el progreso ([VillageProgress.arenaDay]).
  String get key => '$villageId';

  /// Radio del círculo de piedras (u).
  static const radius = 14.0;

  /// Tamaño del guardián respecto de su especie.
  static const guardianScale = 1.5;
}

/// Dónde va cada arena y quién la cuida (§6). Dart puro, determinista.
abstract final class Arenas {
  static const minDistance = 60.0, maxDistance = 160.0;

  /// Llano: pendiente ≤ esto en [flatRadius] u alrededor.
  static const maxSlope = 0.15, flatRadius = 20.0;

  /// Las arenas de las aldeas y la ciudad de la liga de [world].
  static List<Arena> plan(VillageWorld world, TerrainSampler sampler) {
    final out = <Arena>[];
    for (final v in world.villages) {
      // Solo las de la liga: los asentamientos al azar no tienen arena (§14.2).
      if (!v.leagueSite) continue;
      final a = arenaOf(v, sampler);
      if (a != null) out.add(a);
    }
    return out;
  }

  /// La arena de la aldea [v], o null si no hay llano cerca.
  static Arena? arenaOf(Village v, TerrainSampler sampler) {
    final r = sampler.config.radius;
    final top = sampler.config.maxElevation;
    final up = Vector3(v.x, v.y, v.z)..normalize();
    final helper = up.y.abs() < 0.9 ? Vector3(0, 1, 0) : Vector3(1, 0, 0);
    final e1 = up.cross(helper)..normalize();
    final e2 = up.cross(e1)..normalize();
    double h(Vector3 d) => sampler.elevation(d.x, d.y, d.z) * top;
    Vector3 at(Vector3 c, double ang, double dist) {
      final (a, b) = _basis(c);
      return (c + (a * math.cos(ang) + b * math.sin(ang)) * (dist / r))
        ..normalize();
    }

    final turn = (v.id * 2.399963229728653) % (2 * math.pi);
    final from = math.max(minDistance, v.radius + Arena.radius + 10);
    for (final dist in [from, (from + maxDistance) / 2, maxDistance]) {
      for (var k = 0; k < 16; k++) {
        final ang = turn + k * math.pi / 8;
        final c = (up + (e1 * math.cos(ang) + e2 * math.sin(ang)) * (dist / r))
          ..normalize();
        final hc = h(c);
        if (hc < 1 || sampler.lakeLevel(c.x, c.y, c.z) != null) continue;
        var flat = true;
        for (var j = 0; j < 8 && flat; j++) {
          final p = at(c, j * math.pi / 4, flatRadius);
          final hp = h(p);
          if (hp < 1 || (hp - hc).abs() / flatRadius > maxSlope) flat = false;
        }
        if (!flat) continue;
        return Arena(
          villageId: v.id,
          x: c.x,
          y: c.y,
          z: c.z,
          ground: hc,
          guardian: guardianFor(v, hc, sampler),
          culture: v.culture,
        );
      }
    }
    return null;
  }

  /// El guardián: de tierra, del hábitat de la zona, nivel de la región
  /// + 5 (10 cerca del inicio, hasta 45 lejos).
  static DuelCreature guardianFor(
    Village v,
    double ground,
    TerrainSampler sampler,
  ) {
    final habitat = ground > 60 ? Habitat.peaks : Habitat.forest;
    bool landish(SpeciesDef s) =>
        s.implemented &&
        !s.aquatic &&
        (s.plan == BodyPlan.quadruped || s.plan == BodyPlan.biped);
    var pool = [
      for (final s in codexSpecies)
        if (landish(s) && s.habitats.contains(habitat)) s,
    ];
    if (pool.isEmpty) {
      pool = [
        for (final s in codexSpecies)
          if (landish(s)) s,
      ];
    }
    final seed = (v.id * 7919 + sampler.config.seed * 104729) & 0x7fffffff;
    final species = pool[seed % pool.length];
    return DuelCreature(species.number, levelAt(v, sampler), seed);
  }

  /// Nivel del guardián: el de la región (5 + 1 por km desde el inicio,
  /// hasta 40) + 5.
  static int levelAt(Village v, TerrainSampler sampler) {
    final s = TerrainSampler.startDirection.normalized();
    final d = Vector3(v.x, v.y, v.z).normalized().dot(s).clamp(-1.0, 1.0);
    final km = math.acos(d) * sampler.config.radius / 1000;
    return (5 + km).round().clamp(5, 40) + 5;
  }

  /// El pedido de duelo contra el guardián de [a] (centro en el mundo:
  /// [planetRadius] más el suelo).
  static DuelRequest request(Arena a, double planetRadius, {bool coop = true}) {
    return DuelRequest(
      id: 'arena:${a.key}',
      kind: DuelKind.arena,
      title: 'Guardián de la arena',
      center: a.direction * (planetRadius + a.ground),
      zoneRadius: Arena.radius,
      team: [a.guardian],
      coop: coop,
    );
  }

  /// Por qué no se puede retar hoy (null: se puede).
  static String? blocked(Arena a, VillageProgress p, int day) =>
      p.arenaDay[a.key] == day ? 'El guardián descansa hasta mañana' : null;

  /// Se le ganó al guardián [a] el día [day]: anota y da el premio
  /// (id → cantidad). [roll] en [0, 1) decide el cristal extra (1 de 4).
  static Map<String, int> win(
    Arena a,
    VillageProgress p,
    int day,
    double roll,
  ) {
    p.arenaDay[a.key] = day;
    return {'escama': 2, 'cristal': roll < 0.25 ? 2 : 1};
  }

  static (Vector3, Vector3) _basis(Vector3 up) {
    final helper = up.y.abs() < 0.9 ? Vector3(0, 1, 0) : Vector3(1, 0, 0);
    final e1 = up.cross(helper)..normalize();
    final e2 = up.cross(e1)..normalize();
    return (e1, e2);
  }
}
