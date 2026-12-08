import 'dart:math' as math;

import 'package:vector_math/vector_math.dart';

import '../../villages/domain/culture.dart';
import '../../villages/domain/village.dart';
import 'colossus_collider.dart';
import 'colossus_kinds.dart';

/// Dónde está un vecino del pueblo en un momento: en el marco del cuerpo
/// ([x], [z] sobre la plaza, con el centro en el origen), hacia dónde
/// mira (radianes en el plano, 0 = +x, π/2 = +z) y si camina.
class TownPose {
  double x = 0, z = 0, heading = 0;
  bool moving = false;
}

/// El pueblo del lomo de un colosal (`colosales.md` §10): una aldea chica
/// en el centro de su plaza, con tienda, gremio, casas y su gente. Dart
/// puro; función de la especie y de la semilla del mundo.
///
/// Se describe con los tipos de las aldeas ([Village], [Building],
/// [Villager]) en un plano tangente al polo +Y: el punto (u, v) del plano
/// queda en (x, z) = (−v, −u) del marco del cuerpo ([toBody]). Así sirven
/// tal cual las reglas y las mallas de las aldeas.
class ColossusTown {
  ColossusTown._(this.kind, this.village, this.deck, this._legs);

  final ColossusKind kind;

  /// La aldea (centro en +Y, suelo = [deck]).
  final Village village;

  /// Alto de la plaza en el marco del cuerpo (u).
  final double deck;

  /// Por vecino: su puerta y su lugar en la plaza (x, z del cuerpo), o
  /// null si no camina (tendero y maestra).
  final List<(Vector2, Vector2)?> _legs;

  /// Ciclo de los vecinos (s): quieto en la puerta, camina, quieto en la
  /// plaza y vuelve (§10.1).
  static const cycle = 40.0, stay = 12.0, walk = 8.0;

  /// Anillos de la tienda y el gremio, y de las casas (u).
  static const ring0 = 2.8;
  static const rings = [4.2, 5.6];
  static const houseCount = 8;

  /// Id de la aldea del lomo (lejos de los de `VillagePlanner`).
  static int idOf(ColossusKind kind) => 900000 + kind.index;

  /// El pueblo de [kind] en el mundo [seed], o null si no tiene plaza.
  static ColossusTown? of(ColossusKind kind, int seed) {
    if (kind.plaza <= 0) return null;
    final deck = kind.plazaY * kind.scale + ColossusCollider.skin;
    final rng = math.Random(seed * 7919 + kind.index * 131 + 5);
    final culture = CultureId.values[rng.nextInt(CultureId.values.length)];
    final c = Culture.of(culture);
    final names = NameGen(c, seed * 61 + kind.index * 7 + 1);
    final buildings = <Building>[];

    Building at(
      BuildingKind k,
      double angle,
      double r,
      double w,
      double d,
      double h, {
      int color = 0,
    }) {
      final u = math.cos(angle) * r, v = math.sin(angle) * r;
      return Building(
        kind: k,
        u: u,
        v: v,
        yaw: math.atan2(-v, -u), // mira a la plaza
        width: w,
        depth: d,
        height: h,
        base: deck - 0.15,
        floor: deck + 0.02,
        windows: 1 + rng.nextInt(3),
        color: color,
      );
    }

    double size(double a, double b) => a + rng.nextDouble() * (b - a);
    final a0 = rng.nextDouble() * 2 * math.pi;
    buildings
      ..add(
        at(BuildingKind.market, a0, ring0, 0.85, 0.7, 0.55, color: c.cloth[0]),
      )
      ..add(
        at(
          BuildingKind.sage,
          a0 + math.pi,
          ring0,
          0.85,
          0.75,
          0.6,
          color: c.trim,
        ),
      );
    for (var i = 0; i < houseCount; i++) {
      final r = rings[i % 2];
      // Repartidas y alternadas entre anillos, un poco al azar.
      final a =
          a0 +
          (i + 0.5) / houseCount * 2 * math.pi +
          (rng.nextDouble() - 0.5) * 0.25;
      buildings.add(
        at(
          BuildingKind.house,
          a,
          r,
          size(0.6, 1.0),
          size(0.55, 0.85),
          size(0.45, 0.65),
        ),
      );
    }
    var reach = 2.0;
    for (final b in buildings) {
      reach = math.max(reach, math.sqrt(b.u * b.u + b.v * b.v) + b.width);
    }

    Vector3 door(Building b) {
      final off = b.depth / 2 + 0.18;
      return Vector3(
        b.u + math.cos(b.yaw) * off,
        b.v + math.sin(b.yaw) * off,
        deck + 0.02,
      );
    }

    final people = <Villager>[];
    final legs = <(Vector2, Vector2)?>[];
    Villager person(int i, VillagerRole role, Vector3 home, Vector3 plaza) =>
        Villager(
          id: 'lomo:${kind.name}:$i',
          name: names.name(),
          role: role,
          temper: Temper.values[rng.nextInt(Temper.values.length)],
          home: home,
          work: home,
          plaza: plaza,
          legs: const [],
          team: const [],
          level: 10,
          shift: 0,
          tint: c.cloth[i % c.cloth.length],
        );
    Vector2 body(Vector3 uvh) => Vector2(-uvh.y, -uvh.x);

    for (final (i, role) in [
      (0, VillagerRole.trader),
      (1, VillagerRole.sage),
    ]) {
      final d = door(buildings[i]);
      people.add(person(i, role, d, d));
      legs.add(null);
    }
    for (var i = 0; i < 3; i++) {
      final home = door(buildings[2 + i * 3]);
      final a = rng.nextDouble() * 2 * math.pi;
      final spot = Vector3(math.cos(a) * 0.9, math.sin(a) * 0.9, deck + 0.02);
      people.add(person(2 + i, VillagerRole.neighbor, home, spot));
      legs.add((body(home), body(spot)));
    }

    final village = Village(
      id: idOf(kind),
      name: 'Lomo de ${names.name(long: true)}',
      kind: VillageKind.village,
      culture: culture,
      continentId: -1,
      x: 0,
      y: 1,
      z: 0,
      ground: deck,
      radius: reach,
      buildings: buildings,
      people: people,
      level: 10,
    );
    return ColossusTown._(kind, village, deck, legs);
  }

  /// (u, v, h) del plano de la aldea al marco del cuerpo.
  static Vector3 toBody(double u, double v, double h) => Vector3(-v, h, -u);

  /// Cuánto se corre cada vecino en su ciclo (s), para que no vayan juntos.
  static double offsetOf(int i) => i * 13.7;

  /// Dónde está el aldeano [i] a los [t] s (en [out]).
  void pose(int i, double t, TownPose out) {
    final p = village.people[i];
    final leg = _legs[i];
    if (leg == null) {
      final d = toBody(p.home.x, p.home.y, 0);
      // Mira hacia afuera de su puerta (a la plaza).
      out
        ..x = d.x
        ..z = d.z
        ..heading = math.atan2(-d.z, -d.x)
        ..moving = false;
      return;
    }
    final (home, spot) = leg;
    var k = (t + offsetOf(i)) % cycle;
    if (k < 0) k += cycle;
    late Vector2 from, to;
    double f;
    if (k < stay) {
      (from, to, f) = (home, spot, 0.0);
      out.moving = false;
    } else if (k < stay + walk) {
      (from, to, f) = (home, spot, (k - stay) / walk);
      out.moving = true;
    } else if (k < 2 * stay + walk) {
      (from, to, f) = (spot, home, 0.0);
      out.moving = false;
    } else {
      (from, to, f) = (spot, home, (k - 2 * stay - walk) / walk);
      out.moving = true;
    }
    final s = f * f * (3 - 2 * f); // arranca y frena suave
    out
      ..x = from.x + (to.x - from.x) * s
      ..z = from.y + (to.y - from.y) * s
      ..heading = math.atan2(to.y - from.y, to.x - from.x);
  }

  /// Lo sólido del pueblo en el marco del cuerpo: (centro al ras del
  /// piso, radio, alto). Cada casa es un elipsoide parado; la pieza de la
  /// plaza, uno chico (§10.2).
  List<({Vector3 center, double radius, double height})> get solids => [
    for (final b in village.buildings)
      (
        center: toBody(b.u, b.v, deck),
        radius: math.sqrt(b.width * b.width + b.depth * b.depth) / 2 * 0.9,
        height: b.height + 0.1,
      ),
    (center: Vector3(0, deck, 0), radius: 0.35, height: 0.6),
  ];
}
