import 'dart:math' as math;

import 'package:vector_math/vector_math.dart';

import '../../building/domain/base_grid.dart';
import '../../building/domain/blueprints.dart';
import '../../building/domain/build_grid.dart';
import '../../building/domain/pieces.dart';
import '../../building/domain/town_houses.dart';
import '../../building/domain/walk_surfaces.dart';
import '../../villages/domain/culture.dart';
import '../../villages/domain/village.dart';
import 'colossus_collider.dart';
import 'colossus_kinds.dart';

/// Dónde está un vecino del pueblo en un momento: en el marco del cuerpo
/// ([x], [z] sobre la plaza, con el centro en el origen; [y] sobre el
/// piso de la plaza), hacia dónde
/// mira (radianes en el plano, 0 = +x, π/2 = +z) y si camina.
class TownPose {
  double x = 0, y = 0, z = 0, heading = 0;
  bool moving = false;
}

/// El pueblo del lomo de un colosal (`colosales.md` §10.4): un campamento
/// de piezas del jugador ([TownHouses.titanCamp]) en el centro de su
/// plaza, con su tendero, su maestra y sus vecinos. Dart puro; función de
/// la especie y de la semilla del mundo.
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

  /// El plano del campamento y sus piezas en el marco del cuerpo: el
  /// centro de la huella en el origen y h sobre el piso de la plaza.
  static final Blueprint plan = TownHouses.titanCamp();
  static final List<PlanPiece> camp = [
    for (final p in plan.pieces)
      (
        type: p.type,
        x: p.x - plan.width * _c / 2,
        z: p.z - plan.depth * _c / 2,
        h: p.h,
        yaw: p.yaw,
      ),
  ];

  /// Lo que se pisa del campamento.
  static final WalkSurfaces walkway = WalkSurfaces([
    for (final (i, p) in camp.indexed)
      if (Pieces.of(p.type) case final d?
          when d.walk != WalkShape.none && !d.isPath)
        (id: i, x: p.x, z: p.z, h: p.h, yaw: p.yaw, shape: d.walk),
  ]);

  static const _c = BaseRules.cell;

  /// Medio ancho y medio fondo de la huella (u).
  static final double halfX = plan.width * _c / 2, halfZ = plan.depth * _c / 2;

  /// Dónde atienden, en celdas del plano y piso: el tendero en la
  /// plataforma baja, junto al refugio; la maestra en la alta.
  static const _posts = [(2.9, 1.6, 1), (10.1, 2.2, 2)];

  /// Id de la aldea del lomo (lejos de los de `VillagePlanner`).
  static int idOf(ColossusKind kind) => 900000 + kind.index;

  /// El pueblo de [kind] en el mundo [seed], o null si no tiene plaza.
  static ColossusTown? of(ColossusKind kind, int seed) {
    if (!kind.hasTown) return null;
    final deck = kind.plazaY * kind.scale + ColossusCollider.skin;
    final rng = math.Random(seed * 7919 + kind.index * 131 + 5);
    final culture = CultureId.values[rng.nextInt(CultureId.values.length)];
    final c = Culture.of(culture);
    final names = NameGen(c, seed * 61 + kind.index * 7 + 1);
    final buildings = <Building>[];
    final posts = <Vector3>[];
    for (final (i, (cx, cz, level)) in _posts.indexed) {
      final x = cx * _c - halfX, z = cz * _c - halfZ;
      final h = deck + level * BuildGrid.level + 0.02;
      posts.add(Vector3(-z, -x, h));
      // Solo dice qué hay ahí (tienda, gremio): se dibuja [camp].
      buildings.add(Building(
        kind: i == 0 ? BuildingKind.market : BuildingKind.sage,
        u: -z,
        v: -x,
        yaw: 0,
        width: 2 * _c,
        depth: 2 * _c,
        height: BuildGrid.level,
        base: deck,
        floor: h,
        windows: 0,
        color: i == 0 ? c.cloth[0] : c.trim,
      ));
    }
    const reach = 7.0;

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
      people.add(person(i, role, posts[i], posts[i]));
      legs.add(null);
    }
    // Los vecinos, por la plaza delante del campamento.
    for (var i = 0; i < 3; i++) {
      Vector3 at(double x, double z) => Vector3(-z, -x, deck + 0.02);
      final x = -1.4 + 1.8 * i + (rng.nextDouble() - 0.5) * 0.5;
      final home = at(x, -halfZ - 0.7);
      final spot = at(x + (rng.nextDouble() - 0.5) * 1.6,
          -halfZ - 2.4 - rng.nextDouble() * 0.8);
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
      // Mira al frente del campamento.
      out
        ..x = d.x
        ..y = p.home.z - deck
        ..z = d.z
        ..heading = -math.pi / 2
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
      ..y = 0.02
      ..x = from.x + (to.x - from.x) * s
      ..z = from.y + (to.y - from.y) * s
      ..heading = math.atan2(to.y - from.y, to.x - from.x);
  }

  /// Si (x, z, h) del campamento cae sobre él (con [margin]).
  static bool over(double x, double z, double h, {double margin = 0}) =>
      x.abs() < halfX + margin &&
      z.abs() < halfZ + margin &&
      h > -1 &&
      h < 6;

  /// Si el punto cae dentro de un techo (la cámara no lo atraviesa).
  static bool inRoof(double x, double z, double h) {
    if (!over(x, z, h)) return false;
    final r = walkway.roofSpan(x, z);
    return r != null && h > r.under && h < r.top + 0.05;
  }
}
