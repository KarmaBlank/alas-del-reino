import 'dart:math' as math;

import 'package:vector_math/vector_math.dart';

import 'cave_field.dart';
import 'cavern_decor.dart';
import 'dig_materials.dart';
import 'dig_ops.dart';
import 'voxel_grid.dart';

/// La red de cuevas de una región (`picar.md` §13 y §16): túneles de
/// esferas picadas que serpentean entre cavernas, con bocas en las
/// laderas, bifurcaciones, pozos que suben a la superficie y enlaces con
/// las redes vecinas.
class DigCave {
  const DigCave(this.region, this.ops, this.mouth, this.chamber,
      {this.open = const {},
      this.entrances = const [],
      this.halls = const [],
      this.junctions = const [],
      this.shafts = const [],
      this.links = const [],
      this.descents = const [],
      this.bigMouths = const [],
      this.ravines = const [],
      this.byChunk});

  /// La misma red con su índice por trozo (lo arma el isolate, `picar.md`
  /// §16).
  DigCave withIndex(Map<int, List<int>> byChunk) => DigCave(
      region, ops, mouth, chamber,
      open: open,
      entrances: entrances,
      halls: halls,
      junctions: junctions,
      shafts: shafts,
      links: links,
      descents: descents,
      bigMouths: bigMouths,
      ravines: ravines,
      byChunk: byChunk);

  /// La región que la tiene (cara, a, b).
  final (int, int, int) region;

  /// Sus esferas, en orden (cada túnel sale de algo ya picado).
  final List<DigOp> ops;

  /// La primera boca (o la del pozo si no hay) y el centro de la caverna
  /// del medio.
  final Vector3 mouth, chamber;

  /// Las esferas que llegan a menos de [DigOps.bareMargin] del suelo
  /// natural: las de las bocas y los pozos, que quitan hierba, matas y
  /// piedras chicas y se ven de lejos. Las demás van enterradas.
  final Set<DigOp> open;

  /// Las bocas en las laderas (la primera esfera de cada una).
  final List<Vector3> entrances;

  /// Las cavernas: la del medio primero.
  final List<DigOp> halls;

  /// Las bifurcaciones: dónde nace la rama, hacia dónde sigue el túnel y
  /// hacia dónde va la rama (horizontales).
  final List<({Vector3 at, Vector3 main, Vector3 branch})> junctions;

  /// Los pozos: su boca en la superficie, su pie en la caverna y su radio.
  final List<({Vector3 top, Vector3 foot, double radius})> shafts;

  /// Los puntos donde un túnel se junta con la red vecina.
  final List<Vector3> links;

  /// Dónde terminan las bajadas a las cuevas de ruido (`cuevas_v2.md` §4).
  final List<Vector3> descents;

  /// Las bocas grandes (`cuevas_v2.md` §4, v2.1): dónde abren en la
  /// ladera, la sala grande a la que llegan y el largo del túnel (u, por
  /// los centros de sus esferas, de la boca a la puerta de la sala).
  final List<BigMouth> bigMouths;

  /// Los barrancos (`cuevas_v2.md` §4, v2.1).
  final List<Ravine> ravines;

  /// Trozo → índices (en [ops]) de las esferas que lo tocan, si ya se
  /// calculó fuera del hilo del juego ([DigOps.indexByChunk]).
  final Map<int, List<int>>? byChunk;
}

/// Una boca grande (`cuevas_v2.md` §4): el piso bajo el arco (donde
/// empieza la roca encima), la sala a la que llega, el camino desde el arco
/// hasta su puerta (u), la pendiente de la ladera, el radio del arco y
/// hacia dónde entra (horizontal).
typedef BigMouth = ({
  Vector3 mouth,
  DigOp hall,
  double path,
  double slope,
  double arch,
  Vector3 inward,
});

/// Un barranco (`cuevas_v2.md` §4): sus dos puntas sobre el suelo, el
/// ancho de arriba y la hondura del medio (u).
typedef Ravine = ({Vector3 from, Vector3 to, double width, double depth});

/// Las cuevas del planeta (`picar.md` §13): deterministas por semilla,
/// hechas de operaciones de pico ([DigOpKind.carve]) que ninguna máquina
/// guarda ni manda (todas las arman igual desde la semilla y el suelo
/// natural). Lo que se pica adentro es una operación como cualquiera.
/// Dart puro.
abstract final class DigCaves {
  /// Regiones por lado de cada cara del cubo (~400 u a radio 12 500).
  static const regions = 48;

  /// Pendiente mínima de la ladera de la boca (≈ 14°).
  static const minSlope = 0.25;

  /// Radio de las esferas del túnel (u): el viajero (0,5) y una montura
  /// de tierra (1,2) caben de pie.
  static const minRadius = 1.2, maxRadius = 1.8;

  /// Largo del túnel principal (u) y de la rama.
  static const minLength = 40.0, maxLength = 90.0;

  /// Hondura del centro del túnel bajo el suelo natural (u), y el fondo
  /// nunca más hondo que el piso de las redes ([networkFloor]).
  static const minDepth = 3.5, maxDepth = 9.0;

  /// La sala del fondo: radio × este factor si no cabe la grande.
  static const chamberScale = 1.7;

  /// La caverna (`picar.md` §15.3): un elipsoide aplanado de hasta
  /// [hallWant] de ancho (radio, u), achicado de a [hallStep] hasta
  /// [chamberScale] × el túnel para que quepa entre la roca dura y un
  /// techo de 0,6 r bajo el suelo de encima. El dueño pidió cavernas
  /// (2026-12-12): más anchas que altas, sin bajar la roca dura.
  static const hallWant = 6.0, hallStep = 0.25;

  /// Medio alto de la caverna (u): 0,68 × el ancho entre estos dos.
  static const hallRise = 4.0, hallMinRise = 2.4;

  /// Sobre el nivel del mar: el fondo a más de esto (u).
  static const seaGap = 1.5;

  /// La región (cara, a, b) de la dirección [d] (unitaria).
  static (int, int, int) regionOf(Vector3 d) {
    final f = VoxelGrid.faceUv(d);
    int cell(double t) => (((t + 1) / 2) * regions).floor().clamp(0, regions - 1);
    return (f.face, cell(f.u), cell(f.v));
  }

  /// Las regiones cuyo centro está a menos de [range] u de [p] (y la de
  /// [p]), para armar las cuevas cercanas.
  static Set<(int, int, int)> regionsNear(Vector3 p, double range) {
    final d = p.normalized();
    final out = <(int, int, int)>{regionOf(d)};
    // Muestras en un anillo: las regiones miden ~400 u, alcanza con 8.
    final up = d;
    final ref = up.y.abs() < 0.9 ? Vector3(0, 1, 0) : Vector3(1, 0, 0);
    final e = up.cross(ref)..normalize();
    final n = up.cross(e)..normalize();
    for (var k = 0; k < 8; k++) {
      final a = k * math.pi / 4;
      final q = p + (e * math.cos(a) + n * math.sin(a)) * range;
      out.add(regionOf(q.normalized()));
    }
    return out;
  }

  /// Regiones con red (las demás quedan sin red: mar, costa o nada). Desde
  /// v2.1 la red es lo menor: las bocas grandes y los barrancos ([bigOf])
  /// son la entrada de siempre.
  static const networkChance = 0.5;

  /// Enlaces con la región vecina (por borde, en la misma cara): la
  /// probabilidad, la hondura del punto de encuentro bajo el suelo y el
  /// radio del túnel (igual de los dos lados, así se juntan).
  static const linkChance = 0.4, linkDepth = 5.0, linkRadius = 1.5;

  /// Probabilidad de un pozo que sube de una caverna a la superficie (por
  /// el que entra un rayo de luz). Si ninguna boca llegó, hay pozo igual.
  static const shaftChance = 0.7;

  /// Radio de un pozo (u).
  static const shaftMin = 1.0, shaftMax = 1.3;

  /// La red de la región [region], o null si no tiene (`picar.md` §16).
  /// [ground] da el radio del suelo natural en una dirección (unitaria);
  /// [sea], el radio del nivel del mar.
  ///
  /// Una caverna en el medio (el punto más alto de 8, para que quepa);
  /// 1–2 túneles desde bocas en las laderas hasta ella; 2–3 túneles a
  /// cavernas más chicas, con ramas (algunas cierran un anillo con otra
  /// caverna); enlaces con las regiones vecinas por puntos que las dos
  /// calculan igual; y a veces un pozo vertical. Todo nace de algo ya
  /// picado: la red queda conectada.
  ///
  /// [field]: las cuevas de ruido (`cuevas_v2.md` §4): con ellas, una
  /// bajada desde la caverna del medio hasta el hueco más cercano.
  static DigCave? caveOf(int seed, (int, int, int) region,
      double Function(Vector3 dir) ground, double sea,
      {CaveField? field}) {
    final net = networkOf(seed, region, ground, sea, field: field);
    final big = bigOf(seed, region, ground, sea, field: field);
    if (big.ops.isEmpty) return net;
    final first = big.mouths.isNotEmpty
        ? big.mouths.first.mouth
        : big.ravines.first.from;
    return DigCave(
      region,
      [...?net?.ops, ...big.ops],
      net?.mouth ?? first,
      net?.chamber ??
          (big.halls.isNotEmpty ? big.halls.first.center : first),
      open: {...?net?.open, ..._openOf(big.ops, ground)},
      entrances: net?.entrances ?? const [],
      halls: [...?net?.halls, ...big.halls],
      junctions: net?.junctions ?? const [],
      shafts: net?.shafts ?? const [],
      links: net?.links ?? const [],
      descents: [...?net?.descents, ...big.descents],
      bigMouths: big.mouths,
      ravines: big.ravines,
    );
  }

  /// Las esferas que llegan a menos de [DigOps.bareMargin] del suelo
  /// natural (se ven de lejos, `DigCave.open`).
  static Set<DigOp> _openOf(
          List<DigOp> ops, double Function(Vector3 dir) ground) =>
      {
        for (final o in ops)
          if (o.kind == DigOpKind.carve &&
              ground(o.center.normalized()) - o.center.length <
                  o.radius + DigOps.bareMargin)
            o,
      };

  /// La red de túneles de §16 de la región (sin las bocas grandes ni los
  /// barrancos de [bigOf]).
  static DigCave? networkOf(int seed, (int, int, int) region,
      double Function(Vector3 dir) ground, double sea,
      {CaveField? field}) {
    final (face, a, b) = region;
    final rnd = _Rand(seed, face, a, b);
    if (rnd.next() > networkChance) return null;
    const w = 2 / regions;
    // El medio: el punto más alto de 8 cerca del centro de la región.
    Vector3? hubDir;
    var hubG = sea + 9.0;
    for (var k = 0; k < 8; k++) {
      final u = -1 + (a + 0.3 + 0.4 * rnd.next()) * w;
      final v = -1 + (b + 0.3 + 0.4 * rnd.next()) * w;
      final d = VoxelGrid.direction(face, u, v);
      final g = ground(d);
      if (g <= hubG) continue;
      hubG = g;
      hubDir = d;
    }
    if (hubDir == null) return null;
    final net = _Net(rnd, ground, sea);
    final radius = minRadius + (maxRadius - minRadius) * rnd.next();
    final target = math.min(
        minDepth + (maxDepth - minDepth) * rnd.next(), _deepest(radius));
    final (e, n) = _axes(hubDir);
    Vector3 around(Vector3 from, double dist, double ang) =>
        (from * ground(from) + (e * math.cos(ang) + n * math.sin(ang)) * dist)
            .normalized();
    final hubAt = hubDir * math.max(hubG - target, sea + seaGap + radius);
    final hub = net.fitHall(hubAt, e, radius, hallWant);
    if (hub == null) return null;

    // Las bocas: la ladera más empinada de 10 puntos a 45–115 u del medio,
    // la segunda del otro lado. Cada túnel entra a la loma y gira hacia la
    // caverna.
    final entrances = <Vector3>[];
    final mouths = rnd.next() < 0.55 ? 2 : 1;
    final ang0 = rnd.next() * 2 * math.pi;
    var reached = false;
    for (var k = 0; k < mouths; k++) {
      Vector3? mouthDir, uphill;
      var best = -1.0;
      for (var j = 0; j < 10; j++) {
        final ang = ang0 + k * math.pi + (rnd.next() - 0.5) * 1.6;
        final d = around(hubDir, 45 + 70 * rnd.next(), ang);
        final g = ground(d);
        // La primera esfera, medio enterrada, sobre el mar.
        if (g < sea + seaGap + 1.35 * radius || g < sea + 3) continue;
        final (de, dn) = _axes(d);
        const s = 1.5;
        final gx = (ground(_move(d, g, de, s)) - ground(_move(d, g, de, -s))) /
            (2 * s);
        final gz = (ground(_move(d, g, dn, s)) - ground(_move(d, g, dn, -s))) /
            (2 * s);
        final slope = math.sqrt(gx * gx + gz * gz);
        if (slope <= best) continue;
        best = slope;
        mouthDir = d;
        final up = de * gx + dn * gz;
        // En lo llano, derecho hacia la caverna.
        uphill = slope > 1e-6
            ? (up..normalize())
            : (net.flat(hubAt - d, d)..normalize());
      }
      if (mouthDir == null || uphill == null) continue;
      final start = mouthDir * (ground(mouthDir) - radius * 0.35);
      final from = net.ops.length;
      final end = net.guide(start, uphill, radius, net.door(hub, radius),
          mouth: true);
      if (end == null) {
        // Dio con agua antes de llegar: sería una cueva suelta. Se borra.
        net.ops.removeRange(from, net.ops.length);
      } else {
        entrances.add(start);
        reached = true;
      }
      // La caverna, después del primer túnel que llega (su entrada).
      if (end != null && net.halls.isEmpty) net.addHall(hub, end.$2);
    }
    if (net.halls.isEmpty) net.addHall(hub, e);

    // Túneles a cavernas más chicas.
    final sides = <(DigOp, int, int)>[];
    final count = 2 + (rnd.next() < 0.5 ? 1 : 0);
    final turn = rnd.next() * 2 * math.pi;
    for (var k = 0; k < count; k++) {
      final ang = turn + (k + 0.25 * rnd.next()) * 2 * math.pi / count;
      final d = around(hub.center.normalized(), 45 + 45 * rnd.next(), ang);
      final g = ground(d);
      if (g < sea + 8) continue;
      final r = radius * (0.85 + 0.15 * rnd.next());
      final depth = (target + (rnd.next() - 0.5) * 3)
          .clamp(minDepth, _deepest(r));
      final at = d * math.max(g - depth, sea + seaGap + r);
      final heading = net.flat(at - hub.center, d)..normalize();
      final room = net.fitHall(at, heading, r, 3.5 + 2 * rnd.next());
      final from = net.inside(hub, heading, r);
      final first = net.ops.length;
      final end = net.guide(from, heading, r,
          room == null ? at : net.door(room, r));
      if (end == null) continue;
      final last = net.ops.length;
      if (room != null) {
        net.addHall(room, end.$2);
        sides.add((room, first, last));
      } else {
        sides.add((DigOp.carve(at, radius: r), first, last));
      }
    }

    // Ramas desde la mitad de esos túneles: un callejón (a veces con una
    // sala chica) o un anillo hasta la caverna de al lado.
    final junctions = <({Vector3 at, Vector3 main, Vector3 branch})>[];
    for (var k = 0; k < sides.length; k++) {
      final (_, first, last) = sides[k];
      if (last - first < 16 || rnd.next() >= 0.65) continue;
      final mid = first + (last - first) ~/ 2;
      final at = net.ops[mid].center;
      final up = at.normalized();
      final main = net.flat(net.ops[mid + 1].center - net.ops[mid - 1].center,
          up)
        ..normalize();
      final side = up.cross(main)..normalize();
      final dir = (main + side * (rnd.next() < 0.5 ? 1.3 : -1.3))..normalize();
      final r = net.ops[mid].radius * 0.85;
      final other = sides.length > 1 ? sides[(k + 1) % sides.length].$1 : null;
      final ring = other != null && rnd.next() < 0.4;
      Vector3 goal;
      DigOp? room;
      if (ring) {
        goal = CavernDecor.isHall(other) ? net.door(other, r) : other.center;
      } else {
        final d = (at + dir * (25 + 25 * rnd.next())).normalized();
        final g = ground(d);
        if (g < sea + 8) continue;
        final depth = ground(up) - at.length;
        goal = d * math.max(g - depth, sea + seaGap + r);
        if (rnd.next() < 0.35) {
          room = net.fitHall(goal, dir, r, 3.0);
          if (room != null) goal = net.door(room, r);
        }
      }
      final end = net.guide(at, dir, r, goal);
      if (end == null) continue;
      junctions.add((at: at.clone(), main: main, branch: dir));
      if (room != null) net.addHall(room, end.$2);
    }

    // Enlaces con las redes vecinas: un punto en el borde común que las
    // dos regiones calculan igual (solo dentro de la cara).
    final links = <Vector3>[];
    for (final (da, db) in const [(1, 0), (-1, 0), (0, 1), (0, -1)]) {
      final link = linkPoint(seed, face, a, b, da, db, ground, sea);
      if (link == null) continue;
      final heading = net.flat(link - hub.center, link.normalized())
        ..normalize();
      final end = net.guide(net.inside(hub, heading, linkRadius), heading,
          linkRadius, link,
          exact: true);
      if (end != null) links.add(link);
    }

    // Un pozo vertical desde el techo de una caverna hasta el pasto.
    final shafts = <({Vector3 top, Vector3 foot, double radius})>[];
    if (rnd.next() < shaftChance || !reached) {
      final halls = net.halls;
      final h = halls[(rnd.next() * halls.length).floor() % halls.length];
      final s = net.shaft(h, rnd.next() * 2 * math.pi,
          shaftMin + (shaftMax - shaftMin) * rnd.next());
      if (s != null) shafts.add(s);
    }

    // La bajada a las cuevas de ruido (`cuevas_v2.md` §4): de la caverna
    // del medio al hueco más cercano que se alcance con la pendiente del
    // gusano. Al final, para no cambiar lo de antes.
    final descents = <Vector3>[];
    if (field != null) {
      final goal = descentGoal(field, hub, ground, sea, e, n);
      if (goal != null) {
        final heading = net.flat(goal - hub.center, goal.normalized())
          ..normalize();
        final from = net.ops.length;
        final end = net.guide(net.inside(hub, heading, descentRadius),
            heading, descentRadius, goal,
            exact: true, deep: CaveField.bottomFull);
        if (end == null) {
          net.ops.removeRange(from, net.ops.length);
        } else {
          descents.add(goal);
        }
      }
    }

    final ops = net.ops;
    final open = _openOf(ops, ground);
    if (entrances.isEmpty && shafts.isEmpty) return null;
    return DigCave(region, ops,
        entrances.isNotEmpty ? entrances.first : shafts.first.top, hub.center,
        open: open,
        entrances: entrances,
        halls: net.halls,
        junctions: junctions,
        shafts: shafts,
        links: links,
        descents: descents);
  }

  // ── Bocas grandes y barrancos (`cuevas_v2.md` §4, v2.1) ───────────

  /// Celdas por lado de la región para las bocas grandes: una boca por
  /// celda (de ~200 u) con [bigMouthChance]. Así ningún lugar queda a más
  /// de ~300 u de una.
  static const bigCells = 2, bigMouthChance = 0.9;

  /// Radio de las esferas del túnel de una boca grande (u): de 4,8 a 7 u
  /// de ancho.
  static const bigMinRadius = 2.4, bigMaxRadius = 3.5;

  /// La sala de la boca: ancho (radio, u) y medio alto; su techo, a
  /// [bigRoof] u bajo el suelo; a [bigReach] u de la boca en el plano.
  static const bigHallMin = 11.0, bigHallMax = 14.0, bigHallRise = 6.5;
  static const bigRoof = 4.0, bigReach = 12.0;

  /// La boca (`cuevas_v2.md` §4): solo en laderas de más de ~25°
  /// (pendiente [bigSlope]). Un piso parejo entra a la loma derecho, en
  /// corte abierto hasta que hay [bigArchRoof] u de roca sobre el arco; ahí
  /// el arco ([bigArchMin]..[bigArchMax] de radio: 6–8 u de alto) se
  /// angosta en [bigArchFan] u hasta el túnel.
  static const bigSlope = 0.47;
  static const bigArchMin = 3.0, bigArchMax = 4.0;
  static const bigArchRoof = 2.5, bigArchFan = 8.0;

  /// Los escalones del piso de la boca hacia adentro (u cada uno, y el
  /// total).
  static const bigStep = 0.45, bigStepMax = 1.35, bigStepFrom = 4.5;

  /// El corte abierto antes del arco, a lo sumo (u), y cuánto puede
  /// hundirse su piso bajo el pie de la cara.
  /// Lo que se mira despejado delante del umbral (u).
  static const bigFront = 15.0;
  static const bigCutMax = 30.0, bigSink = 3.0;

  /// El túnel de la boca a la sala: nunca más largo que esto (u).
  static const bigPath = 38.0;

  /// La sala nunca más angosta que esto (radio, u): 21 u de ancho.
  static const bigHallLeast = 10.5;

  /// Radio del túnel que baja de la sala grande al ruido.
  static const bigDescentRadius = 2.2;

  /// Barrancos: probabilidad por región, ancho de arriba, hondura y largo
  /// (u).
  static const ravineChance = 0.6;
  static const ravineMinWidth = 8.0, ravineMaxWidth = 16.0;
  static const ravineMinDepth = 22.0, ravineMaxDepth = 40.0;
  static const ravineMinLength = 45.0, ravineMaxLength = 90.0;

  /// La «fuerza» de una esfera de paso (bocas grandes, barrancos): no es
  /// una sala aunque pase de [CavernDecor.hallFrom] (sin poza ni
  /// cascada). La de las salas y los túneles de siempre es 0.
  static const passage = 1.0;

  /// Las bocas grandes y los barrancos de la región: de otra serie de
  /// números al azar que la red de §16 (que así no cambia).
  static ({
    List<DigOp> ops,
    List<DigOp> halls,
    List<BigMouth> mouths,
    List<Ravine> ravines,
    List<Vector3> descents,
  }) bigOf(int seed, (int, int, int) region,
      double Function(Vector3 dir) ground, double sea,
      {CaveField? field}) {
    final (face, a, b) = region;
    final rnd = _Rand(seed ^ 0x2C1B3C6D, face, a, b);
    final net = _Net(rnd, ground, sea)..mark = passage;
    final mouths = <BigMouth>[];
    final ravines = <Ravine>[];
    final descents = <Vector3>[];
    const w = 2 / regions;
    // El barranco primero: una boca no pone su umbral encima de él.
    if (rnd.next() < ravineChance) {
      final rv = _ravine(net, face, a, b, rnd, ground, sea);
      if (rv != null) ravines.add(rv);
    }
    for (var ci = 0; ci < bigCells; ci++) {
      for (var cj = 0; cj < bigCells; cj++) {
        if (rnd.next() > bigMouthChance) continue;
        // La ladera más empinada de 64 puntos de la celda (las de más de
        // 25° son pocas y angostas).
        final cands = <(double, Vector3, Vector3)>[];
        for (var k = 0; k < 64; k++) {
          final u = -1 + (a + (ci + 0.1 + 0.8 * rnd.next()) / bigCells) * w;
          final v = -1 + (b + (cj + 0.1 + 0.8 * rnd.next()) / bigCells) * w;
          final d = VoxelGrid.direction(face, u, v);
          final g = ground(d);
          if (g < sea + 12) continue;
          final (de, dn) = _axes(d);
          const s = 2.0;
          final gx =
              (ground(_move(d, g, de, s)) - ground(_move(d, g, de, -s))) /
                  (2 * s);
          final gz =
              (ground(_move(d, g, dn, s)) - ground(_move(d, g, dn, -s))) /
                  (2 * s);
          final slope = math.sqrt(gx * gx + gz * gz);
          if (slope < bigSlope) continue;
          cands.add((slope, d, (de * gx + dn * gz)..normalize()));
        }
        // De la más empinada a la menos: las 12 primeras, hasta que una
        // tenga techo, umbral y sala.
        cands.sort((x, y) => y.$1.compareTo(x.$1));
        for (final (best, mouthDir, uphill) in cands.take(12)) {
          if (_bigMouth(net, rnd, ground, sea, field, best, mouthDir,
              uphill, mouths, descents)) {
            break;
          }
        }
      }
    }
    return (
      ops: net.ops,
      halls: net.halls,
      mouths: mouths,
      ravines: ravines,
      descents: descents,
    );
  }

  /// Una boca grande en [mouthDir] (`cuevas_v2.md` §4): el corte, el arco,
  /// el túnel y la sala, y la bajada al ruido. false (sin dejar nada) si
  /// no hay techo, umbral o sala a tiro.
  static bool _bigMouth(
      _Net net,
      _Rand rnd,
      double Function(Vector3 dir) ground,
      double sea,
      CaveField? field,
      double best,
      Vector3 mouthDir,
      Vector3 uphill,
      List<BigMouth> mouths,
      List<Vector3> descents) {
    final r = bigMinRadius + (bigMaxRadius - bigMinRadius) * rnd.next();
    final arch = bigArchMin + (bigArchMax - bigArchMin) * rnd.next();
    final g = ground(mouthDir);
    // El piso de la boca: parejo (un radio fijo), al pie de la cara o
    // hasta [bigSink] u más abajo (un corte hundido) si así hay techo.
    var floorR = g - 0.3;
    Vector3 floorAt(double s) =>
        (mouthDir * floorR + uphill * s).normalized() * floorR;
    // Hasta dónde va abierto: desde donde la roca tapa el arco en todo
    // su largo (una loma que cae del otro lado no sirve).
    bool roofed(double s0) {
      for (var s = s0; s <= s0 + bigArchFan + 2; s += 1) {
        final t = ((s - s0) / bigArchFan).clamp(0.0, 1.0);
        final top = 2 * (arch + (r - arch) * t) + bigArchRoof;
        final f = floorAt(s);
        final gs = ground(f.normalized());
        if (gs - floorR < top) return false;
        // Sin un hueco del ruido bajo el umbral (un pozo en el piso).
        if (field != null) {
          final u = f.normalized();
          final side = u.cross(uphill)..normalize();
          // Ni otro túnel de la región (el barranco, otra boca) que pase
          // por debajo del umbral o por el techo del arco.
          final under = f - u * 1.5;
          final over = f + u * (top - bigArchRoof + 1.0);
          // Ni un hueco del ruido en el techo del arco.
          for (var h = top - bigArchRoof + 0.5; h <= 2 * arch + 2; h += 1) {
            final q = f + u * h;
            if (field.air(q.x, q.y, q.z, gs) > 0) return false;
          }
          for (final o in net.ops) {
            if (o.center.distanceTo(under) < o.radius + 1.5 ||
                o.center.distanceTo(over) < o.radius + 1.0) {
              return false;
            }
          }
          for (final x in [-1.5, 0.0, 1.5]) {
            for (final z in [0.6, 1.5, 2.5]) {
              final q = f + side * x - u * z;
              if (field.air(q.x, q.y, q.z, gs) > 0) return false;
            }
          }
        }
      }
      return true;
    }

    double? s0;
    for (var sink = 0.0; sink <= bigSink && s0 == null; sink += 1.5) {
      floorR = g - 0.3 - sink;
      for (var s = 0.0; s <= bigCutMax; s += 1) {
        if (roofed(s)) {
          s0 = s;
          break;
        }
      }
    }
    if (s0 == null) return false;
    // Una ladera de verdad, no un escalón al fondo de un pozo: delante
    // del umbral el suelo baja o queda parejo, así la boca se ve de frente.
    for (var s = -bigFront; s <= -3; s += 3) {
      if (ground(floorAt(s).normalized()) > floorR + 3) return false;
    }
    final from = net.ops.length;
    // El corte y el arco: una bóveda (esfera con el fondo en el piso) y
    // un elipsoide ancho y bajo que deja el piso parejo. Nada de caño
    // (revisión v2.1): el ancho ondula, la bóveda se carga a un lado, el
    // piso baja en escalones hacia adentro y la boca tiene lóbulos, un
    // labio roto y piedras caídas.
    final sOpen = s0;
    // Su propia tirada (por dónde está la boca): la forma no cambia
    // qué bocas y salas salen.
    final rnd2 = _Rand((mouthDir.x * 1e6).round(), (mouthDir.y * 1e6).round(),
        (mouthDir.z * 1e6).round(), 0x5ca1);
    final p1 = rnd2.next() * 6.283, p2 = rnd2.next() * 6.283;
    final p3 = rnd2.next() * 6.283;
    final lean =
        (rnd2.next() < 0.5 ? -1.0 : 1.0) * (0.12 + 0.1 * rnd2.next());
    // El primer escalón a [bigStepFrom] u del umbral: la entrada, pareja.
    double drop(double s) => s < sOpen + bigStepFrom
        ? 0
        : math.min(bigStepMax,
            bigStep * (1 + ((s - sOpen - bigStepFrom) / 2.2).floor()));
    ({Vector3 f, Vector3 up, Vector3 side, double rr}) shape(double s) {
      final t = ((s - sOpen) / bigArchFan).clamp(0.0, 1.0);
      // De 0 a +10 %: el arco nunca más bajo, el techo con su roca.
      final wobble = 1 + 0.03 * (1 + math.sin(s * 0.5 + p1)) +
          0.02 * (1 + math.sin(s * 1.3 + p2));
      final rr = (arch + (r - arch) * t) * wobble;
      final f0 = floorAt(s);
      final up = f0.normalized();
      final side = up.cross(uphill)..normalize();
      final f = f0 + side * (0.5 * math.sin(s * 0.35 + p3));
      return (f: f, up: up, side: side, rr: rr);
    }

    for (var s = -2.0; s <= sOpen + bigArchFan; s += 0.8) {
      final (:f, :up, :side, :rr) = shape(s);
      net.ops.add(net.sphere(f + up * (rr * 0.98) + side * (lean * rr), rr));
      final wide = rr * 1.1;
      // El piso baja en escalones (la bóveda queda donde estaba).
      final w = f + up * (0.8 - drop(s)) - side * (lean * rr * 0.5);
      net.ops.add(DigOp(DigOpKind.carve, w.x, w.y, w.z, wide, net.mark,
          material: DigMaterial.air, plane: 1.0 / wide));
    }
    // Lóbulos a los costados (la roca se desprendió a pedazos).
    final lobes = 3 + (rnd2.next() * 3).floor();
    for (var i = 0; i < lobes; i++) {
      final s = -1.5 + (sOpen + bigArchFan * 0.7 + 1.5) * rnd2.next();
      final (:f, :up, :side, :rr) = shape(s);
      final sign = rnd2.next() < 0.5 ? -1.0 : 1.0;
      // Sin hundir el piso: el fondo del lóbulo, 0,4 u sobre él.
      final rad = rr * (0.3 + 0.15 * rnd2.next());
      final c = f +
          up * (rad + 0.4 + rr * 0.4 * rnd2.next()) +
          side * (sign * rr * (0.6 + 0.2 * rnd2.next()));
      net.ops.add(net.sphere(c, rad));
    }
    // El labio roto: mordidas en el borde de arriba, por fuera del umbral.
    for (var i = 0; i < 2; i++) {
      final s = -1.5 + (sOpen + 1.5) * rnd2.next();
      final (:f, :up, :side, :rr) = shape(s);
      final c = f +
          up * (rr * (1.75 + 0.2 * rnd2.next())) +
          side * ((rnd2.next() - 0.5) * rr * 1.1);
      net.ops.add(net.sphere(c, rr * (0.3 + 0.12 * rnd2.next())));
    }
    // Piedras caídas contra las paredes: delante de la boca (cayeron del
    // labio) y al fondo del arco; el paso del medio queda libre.
    final rocks = 2 + (rnd2.next() * 3).floor();
    for (var i = 0; i < rocks; i++) {
      final s = i.isEven
          ? -2 + (sOpen + 1.5) * rnd2.next()
          : sOpen + 5.5 + (bigArchFan - 5.5) * rnd2.next();
      final (:f, :up, :side, :rr) = shape(s);
      final sign = rnd2.next() < 0.5 ? -1.0 : 1.0;
      final c = f + side * (sign * rr * (0.8 + 0.2 * rnd2.next())) + up * 0.2;
      final size = 0.5 + 0.6 * rnd2.next();
      net.ops.add(DigOp(DigOpKind.add, c.x, c.y, c.z, size, size * 1.1,
          material: DigMaterial.stone));
    }
    final portal = floorAt(s0);
    // El túnel sigue desde el último escalón del piso.
    final inside = shape(s0 + bigArchFan).f -
        mouthDir * drop(s0 + bigArchFan);
    final start = inside + inside.normalized() * r;
    final hall = _bigHall(
        (start + uphill * bigReach).normalized(), uphill, rnd, ground, sea);
    if (hall == null) {
      net.ops.removeRange(from, net.ops.length);
      return false;
    }
    final tunnel = net.ops.length;
    final end = net.guide(start, uphill, r, net.door(hall, r),
        deep: CaveField.bottomFull);
    if (end == null) {
      net.ops.removeRange(from, net.ops.length);
      return false;
    }
    var path = bigArchFan;
    for (var k = tunnel + 1; k < net.ops.length; k++) {
      path += net.ops[k].center.distanceTo(net.ops[k - 1].center);
    }
    // Lejos de la sala (el gusano dio vueltas): sin boca. Desde la boca,
    // una caverna de más de 20 u a menos de 40 u de camino.
    if (path > bigPath) {
      net.ops.removeRange(from, net.ops.length);
      return false;
    }
    net.addHall(hall, end.$2);
    mouths.add((
      mouth: portal,
      hall: hall,
      path: path,
      slope: best,
      arch: arch,
      inward: uphill.clone(),
    ));
    // Y de la sala, al hueco del ruido más cercano.
    if (field == null) return false;
    final (e, n) = _axes(hall.center.normalized());
    final goal = descentGoal(field, hall, ground, sea, e, n);
    if (goal == null) return false;
    final heading = net.flat(goal - hall.center, goal.normalized())
      ..normalize();
    final at = net.ops.length;
    final down = net.guide(
        net.inside(hall, heading, bigDescentRadius),
        heading,
        bigDescentRadius,
        goal,
        exact: true,
        deep: CaveField.bottomFull);
    if (down == null) {
      net.ops.removeRange(at, net.ops.length);
    } else {
      descents.add(goal);
    }
    return true;
  }


  /// La sala grande de una boca alrededor de [d] (el techo a [bigRoof] u
  /// bajo el suelo en todo su ancho, el piso sobre el mar y la roca
  /// dura), o null si no cabe ni achicada.
  static DigOp? _bigHall(Vector3 d, Vector3 heading, _Rand rnd,
      double Function(Vector3) ground, double sea) {
    var big = bigHallMin + (bigHallMax - bigHallMin) * rnd.next();
    var tall = bigHallRise * (0.9 + 0.2 * rnd.next());
    final side = d.cross(heading)..normalize();
    final g0 = ground(d);
    for (var tries = 0; tries < 3; tries++) {
      var hi = g0 - bigRoof - tall;
      for (final f in const [0.5, 0.8, 1.0]) {
        final k = math.sqrt(1 - f * f) * tall;
        for (var j = 0; j < 8; j++) {
          final t = j * math.pi / 4;
          final o = heading * math.cos(t) + side * math.sin(t);
          final p = d * g0 + o * (f * big);
          hi = math.min(hi, ground(p.normalized()) - bigRoof - k);
        }
      }
      final lo = math.max(
          sea + seaGap + tall + 1, g0 - CaveField.bottomFull + tall);
      if (hi >= lo) {
        return DigOp.carve(d * hi, radius: big, rise: tall);
      }
      // Más baja, casi igual de ancha.
      big = math.max(bigHallLeast, big * 0.92);
      tall *= 0.8;
    }
    return null;
  }

  /// Un barranco en la región: una grieta de [ravineMinWidth]–
  /// [ravineMaxWidth] u de ancho arriba que se angosta hacia el fondo, de
  /// [ravineMinDepth]–[ravineMaxDepth] u de hondo al medio (menos en las
  /// puntas), que serpentea suave. Esferas de paso apiladas por estación
  /// (cada 0,6 del ancho), de arriba (medio afuera del suelo) al fondo;
  /// cada capa corrida un poco a los costados: la pared queda áspera.
  static Ravine? _ravine(_Net net, int face, int a, int b, _Rand rnd,
      double Function(Vector3) ground, double sea) {
    const w = 2 / regions;
    // El punto más alto de 6 del medio de la región.
    Vector3? mid;
    var best = sea + 25.0;
    for (var k = 0; k < 6; k++) {
      final u = -1 + (a + 0.25 + 0.5 * rnd.next()) * w;
      final v = -1 + (b + 0.25 + 0.5 * rnd.next()) * w;
      final d = VoxelGrid.direction(face, u, v);
      final g = ground(d);
      if (g <= best) continue;
      best = g;
      mid = d;
    }
    if (mid == null) return null;
    final width =
        ravineMinWidth + (ravineMaxWidth - ravineMinWidth) * rnd.next();
    final deep =
        ravineMinDepth + (ravineMaxDepth - ravineMinDepth) * rnd.next();
    final length =
        ravineMinLength + (ravineMaxLength - ravineMinLength) * rnd.next();
    final (e, n) = _axes(mid);
    final ang = rnd.next() * 2 * math.pi;
    var h = e * math.cos(ang) + n * math.sin(ang);
    final bend = (rnd.next() - 0.5) * 0.02;
    final phase = rnd.next() * 6.28;
    // Del medio hacia atrás, para empezar en una punta.
    var p = mid * best - h * (length / 2);
    final top = width / 2;
    // Estaciones juntas (a lo sumo 0,5 × el radio de arriba): con 0,6 los
    // casquetes de las esferas partían el barranco en cajones.
    final step = (0.5 * top).clamp(1.2, 2.5);
    final start = p.clone();
    var last = p.clone();
    var deepest = 0.0;
    // Una repisa de un lado, a 35–55 % de la hondura (§4).
    final ledgeAt = 0.35 + 0.2 * rnd.next();
    final ledgeSide = rnd.next() < 0.5 ? -1.0 : 1.0;
    for (var t = 0.0; t <= length; t += step) {
      final up = p.normalized();
      h = net.flat(h, up)..normalize();
      final side = up.cross(h)..normalize();
      final g = ground(up);
      // Más angosto y menos hondo en las puntas; el ancho varía suave a lo
      // largo (ruido de senos, sin saltos de estación a estación).
      final tau = math.pow(math.sin(math.pi * t / length), 0.6).toDouble();
      final vary = 0.85 +
          0.12 * math.sin(0.09 * t + phase) +
          0.08 * math.sin(0.23 * t + 2 * phase);
      final rTop = top * (0.5 + 0.5 * tau) * vary;
      final most = math.min(
          math.max(3.0, deep * math.pow(tau, 0.8)),
          math.min(g - sea - seaGap - 2, CaveField.bottomFull - 4));
      if (g > sea + 6 && most > 2) {
        deepest = math.max(deepest, most);
        last = up * g;
        var z = 0.0;
        while (z <= most) {
          final q = (z / most).clamp(0.0, 1.0);
          // Ancho arriba, angosto abajo.
          final r = math.max(0.9, rTop * (1 - 0.65 * math.pow(q, 1.2)));
          // Salientes: la pared se corre de a poco con la hondura y a lo
          // largo; bajo la repisa, el fondo se corre al otro lado.
          var wob = 0.2 * rTop * math.sin(0.45 * z + 0.21 * t + phase) +
              0.12 * rTop * math.sin(1.3 * z + 0.5 * t);
          if (q > ledgeAt) {
            wob -= ledgeSide *
                0.45 *
                rTop *
                ((q - ledgeAt) / 0.08).clamp(0.0, 1.0);
          }
          final c = up * (g + 0.1 * rTop - z) + side * wob;
          net.ops.add(net.sphere(c, r));
          z += 0.85 * r;
        }
      }
      // Gira suave y avanza.
      final turn = bend * step + 0.04 * math.sin(t * 0.05 + phase);
      h = (h * math.cos(turn) + side * math.sin(turn))..normalize();
      p = (up * g + h * step).normalized() * g;
    }
    if (deepest < 10) return null;
    return (from: start.normalized() * ground(start.normalized()),
        to: last, width: width, depth: deepest);
  }

  /// Radio del túnel de la bajada (entra una montura).
  static const descentRadius = 1.5;

  /// Lo más lejos (en el plano) que se busca el hueco de la bajada (u).
  static const descentReach = 60.0;

  /// Dónde termina la bajada desde [hub]: el hueco de las cuevas de ruido
  /// más cercano (en el plano) que el gusano alcanza con su pendiente
  /// (baja como mucho 0,35 u por u). null si no hay ninguno.
  static Vector3? descentGoal(CaveField field, DigOp hub,
      double Function(Vector3 dir) ground, double sea, Vector3 e, Vector3 n) {
    final up = hub.center.normalized();
    final hubDepth = ground(up) - hub.center.length;
    for (var dist = 24.0; dist <= descentReach; dist += 6) {
      Vector3? best;
      var bestAir = 1.2;
      for (var k = 0; k < 16; k++) {
        final ang = k * math.pi / 8;
        final dir = (hub.center + (e * math.cos(ang) + n * math.sin(ang)) * dist)
            .normalized();
        final g = ground(dir);
        final most = math.min(hubDepth + dist * 0.35, CaveField.bottomFull);
        for (var depth = CaveField.topFull; depth <= most; depth += 2) {
          final p = dir * (g - depth);
          if (p.length < sea + seaGap + descentRadius + 0.5) break;
          final a = field.air(p.x, p.y, p.z, g);
          if (a > bestAir) {
            bestAir = a;
            best = p;
          }
        }
      }
      if (best != null) return best;
    }
    return null;
  }

  /// El punto donde la red de ([face], [a], [b]) se junta con la de al lado
  /// ([da], [db]), o null si ese borde no tiene enlace. Las dos regiones
  /// lo calculan igual: sale de la semilla y del borde.
  static Vector3? linkPoint(int seed, int face, int a, int b, int da, int db,
      double Function(Vector3 dir) ground, double sea) {
    final na = a + da, nb = b + db;
    if (na < 0 || nb < 0 || na >= regions || nb >= regions) return null;
    // El borde, con un número que no depende de qué lado lo mira.
    final ea = da == 0 ? 2 * a : a + na + 1, eb = db == 0 ? 2 * b : b + nb + 1;
    final rnd = _Rand(seed ^ 0x2B5A1E37, face, ea, eb);
    if (rnd.next() >= linkChance) return null;
    const w = 2 / regions;
    final t = 0.25 + 0.5 * rnd.next();
    final u = da == 0 ? -1 + (a + t) * w : -1 + math.max(a, na) * w;
    final v = db == 0 ? -1 + (b + t) * w : -1 + math.max(b, nb) * w;
    final d = VoxelGrid.direction(face, u, v);
    final g = ground(d);
    final at = g - linkDepth;
    if (at - linkRadius < sea + seaGap || g < sea + 3) return null;
    return d * at;
  }

  /// Las redes de las regiones a menos de [range] u de [p].
  static List<DigCave> near(int seed, Vector3 p, double range,
      double Function(Vector3 dir) ground, double sea) => [
        for (final r in regionsNear(p, range)) ?caveOf(seed, r, ground, sea),
      ];

  // ── Por dentro ────────────────────────────────────────────────────

  /// El centro más hondo para una esfera de radio [r]: su fondo, sobre la
  /// roca dura.
  static double _deepest(double r) => networkFloor - 0.3 - r;

  /// El piso de las redes de túneles (u bajo el suelo natural): la roca
  /// dura de antes de las cuevas v2. Con la roca dura a 80 u
  /// (`cuevas_v2.md` §2) las redes no cambian; solo la bajada pasa de acá.
  static const networkFloor = 12.0;

  /// El suelo natural más alto sobre la esfera en [c] de radio [r] (el
  /// del centro y el de 4 puntos a 0,7 R a los costados): donde el fondo
  /// queda más hondo respecto de su columna.
  static double _highGround(
      Vector3 c, Vector3 heading, double r, double Function(Vector3) ground) {
    final up = c.normalized();
    final side = up.cross(heading)..normalize();
    var high = ground(up);
    for (final o in [heading, -heading, side, -side]) {
      high = math.max(high, ground((c + o * (0.7 * r)).normalized()));
    }
    return high;
  }

  /// Medio alto de una caverna de [a] de ancho (`picar.md` §15.3): más
  /// ancha que alta, 0,68 × [a], entre [hallMinRise] y [hallRise] (y
  /// nunca más que [a]).
  static double riseFor(double a) =>
      math.min(a, (0.68 * a).clamp(hallMinRise, hallRise));

  /// Si la caverna de [a] de ancho y [b] de medio alto cabe en [c]: entre
  /// qué radios del planeta puede ir su centro, o null. En cada punto a
  /// f·[a] del eje (f = 0, 0,7 y 1) el elipsoide sube y baja √(1 − f²)·[b]:
  /// su techo, a 0,6 [r] bajo el suelo de ese punto; su fondo, sobre la
  /// roca dura y el mar.
  static (double, double)? _hallFit(Vector3 c, Vector3 heading, double r,
      double Function(Vector3) ground, double sea, double a, double b) {
    final up = c.normalized();
    final side = up.cross(heading)..normalize();
    var hi = ground(up) - 0.6 * r - b;
    var lo = math.max(ground(up) - networkFloor + 0.2 + b, sea + seaGap + b);
    for (final f in const [0.7, 1.0]) {
      final k = math.sqrt(1 - f * f) * b;
      for (var j = 0; j < 8; j++) {
        final t = j * math.pi / 4;
        final o = heading * math.cos(t) + side * math.sin(t);
        final g = ground((c + o * (f * a)).normalized());
        hi = math.min(hi, g - 0.6 * r - k);
        lo = math.max(lo, g - networkFloor + 0.2 + k);
      }
      if (lo > hi) return null;
    }
    return (lo, hi);
  }

  /// Lo que deja la caverna [hall] irregular (`picar.md` §15.3): una
  /// esfera sola se leía perfecta. Con R el ancho y H el medio alto:
  /// lóbulos que abren la pared hacia afuera (4–6, de 0,4 H hasta 1,9 u, a
  /// 0,8 R del eje y de −0,05 a +0,25 H de alto: no tocan el piso de las
  /// flores), cúpulas en el techo (2–3, de 0,32 H hasta 1,9 u, a 0,7–0,8 H
  /// de alto) y 1–2 columnas de roca (sumas apiladas cada 0,6 u del piso
  /// al techo a 0,8 R del eje: gordas
  /// donde tocan la roca y finas al medio). Nada de eso cerca de la
  /// cascada (la de [CavernDecor.fallOut], enfrente de [entrance]) ni las
  /// columnas delante de la entrada. Igual en todas las PCs.
  static List<DigOp> hallShape(DigOp hall, Vector3 entrance) {
    // A lo ancho y de alto (la caverna es un elipsoide aplanado).
    final big = hall.radius, tall = hall.rise;
    final c = hall.center;
    final up = c.normalized();
    final (e1, e2) = CavernDecor.axes(up);
    final flat = (entrance - up * entrance.dot(up))..normalize();
    final fall = CavernDecor.fallOut(hall, entrance: flat);
    final rnd = math.Random(CavernDecor.hashOf(c) ^ 0x5DEECE66D);
    Vector3 dir(double a) => e1 * math.cos(a) + e2 * math.sin(a);
    double gap(Vector3 a, Vector3 b) => math.acos(a.dot(b).clamp(-1.0, 1.0));
    bool nearFall(Vector3 d, double min) => fall != null && gap(d, fall) < min;
    final out = <DigOp>[];
    final small = math.min(hallLobeMax, 0.4 * tall);
    final lobes = 4 + rnd.nextInt(3);
    final turn = rnd.nextDouble() * 2 * math.pi;
    for (var k = 0; k < lobes; k++) {
      final a = turn + (k + 0.3 * rnd.nextDouble()) * 2 * math.pi / lobes;
      final h = (-0.05 + 0.3 * rnd.nextDouble()) * tall;
      if (nearFall(dir(a), 0.7)) continue;
      out.add(DigOp.carve(c + dir(a) * (0.8 * big) + up * h,
          radius: small * (0.8 + 0.2 * rnd.nextDouble())));
    }
    final domes = 2 + rnd.nextInt(2);
    for (var k = 0; k < domes; k++) {
      var a = rnd.nextDouble() * 2 * math.pi;
      final rho = (0.15 + 0.3 * rnd.nextDouble()) * big;
      final h = (0.7 + 0.1 * rnd.nextDouble()) * tall;
      // Del lado de la cascada no: al otro lado (su grieta sigue en roca).
      if (nearFall(dir(a), 1.2)) a += math.pi;
      out.add(DigOp.carve(c + dir(a) * rho + up * h,
          radius: math.min(hallLobeMax, 0.32 * tall)));
    }
    final columns = 1 + rnd.nextInt(2);
    for (var k = 0, tries = 0; k < columns && tries < 12; tries++) {
      final d = dir(rnd.nextDouble() * 2 * math.pi);
      if (nearFall(d, 0.9) || gap(d, flat) < 0.8) continue;
      final foot = c + d * (columnAcross * big);
      final reach = hall.drop(columnAcross * big);
      for (var h = -reach; h <= reach + 1e-9; h += 0.6) {
        out.add(DigOp(DigOpKind.add, foot.x + up.x * h, foot.y + up.y * h,
            foot.z + up.z * h, columnRadius, columnAmount,
            material: DigMaterial.stone));
      }
      k++;
    }
    return out;
  }

  /// Lóbulos y cúpulas de la caverna: nunca más que esto (u), así no se
  /// confunden con una sala ([CavernDecor.hallFrom]).
  static const hallLobeMax = 1.9;

  /// Columnas: a esta fracción del radio desde el eje, de sumas de este
  /// radio (u) y esta fuerza.
  static const columnAcross = 0.8, columnRadius = 0.9, columnAmount = 10.0;

  static (Vector3, Vector3) _axes(Vector3 up) {
    final ref = up.y.abs() < 0.9 ? Vector3(0, 1, 0) : Vector3(1, 0, 0);
    final e = up.cross(ref)..normalize();
    final n = up.cross(e)..normalize();
    return (e, n);
  }

  static Vector3 _move(Vector3 d, double r, Vector3 axis, double s) =>
      (d * r + axis * s)..normalize();
}

/// Lo que va armando una red (`picar.md` §16): sus esferas en orden y sus
/// cavernas.
class _Net {
  _Net(this.rnd, this.ground, this.sea);

  final _Rand rnd;
  final double Function(Vector3 dir) ground;
  final double sea;
  final List<DigOp> ops = [];
  final List<DigOp> halls = [];

  /// La «fuerza» de las esferas de los túneles ([DigCaves.passage] en las
  /// bocas grandes y los barrancos; 0 en la red de §16).
  double mark = 0;

  /// Una esfera de túnel de radio [r] en [p], con [mark].
  DigOp sphere(Vector3 p, double r) => mark == 0
      ? DigOp.carve(p, radius: r)
      : DigOp(DigOpKind.carve, p.x, p.y, p.z, r, mark,
          material: DigMaterial.air);

  /// [v] sin su parte a lo largo de [up] (horizontal ahí).
  Vector3 flat(Vector3 v, Vector3 up) {
    final u = up.normalized();
    return v - u * v.dot(u);
  }

  /// La caverna más ancha (de [want] hacia abajo) que cabe en [c] (`picar.md`
  /// §15.3), o la sala chica de antes, o null si ni esa cabe.
  DigOp? fitHall(Vector3 c, Vector3 heading, double r, double want) {
    final small = r * DigCaves.chamberScale;
    for (var a = want; a >= small - 1e-9; a -= DigCaves.hallStep) {
      final b = DigCaves.riseFor(a);
      final span = DigCaves._hallFit(c, heading, r, ground, sea, a, b);
      if (span != null) {
        return DigOp.carve(c.normalized() * c.length.clamp(span.$1, span.$2),
            radius: a, rise: b);
      }
    }
    final cg = DigCaves._highGround(c, heading, small, ground);
    final bottom = c.length - small;
    final lift = math.max(
        0.0,
        math.max((cg - DigCaves.networkFloor + 0.2) - bottom,
            sea + DigCaves.seaGap - bottom));
    final at = c.normalized() * (c.length + lift);
    // Muy cerca del suelo: sin sala (abriría un cráter).
    if (cg - (at.length + small) < 0.6 * r) return null;
    return DigOp.carve(at, radius: small);
  }

  /// Por dónde entra un túnel de radio [r] a [hall]: abajo del centro,
  /// sin que la esfera pase el fondo de la sala.
  Vector3 door(DigOp hall, double r) {
    final up = hall.center.normalized();
    final down = (hall.rise - r - 0.15).clamp(0.0, 0.4 * hall.rise);
    return hall.center - up * down;
  }

  /// Un punto adentro de [hall], hacia [heading], a la altura de [door]:
  /// de ahí sale un túnel. Cerca del centro (a 0,35 del ancho): más
  /// afuera, ajustarlo a la roca dura lo podía sacar de la sala.
  Vector3 inside(DigOp hall, Vector3 heading, double r) =>
      door(hall, r) + heading * (0.35 * hall.radius);

  /// Pone la caverna [hall] (y su forma, si es amplia) después del túnel
  /// que llega con rumbo [arrive].
  void addHall(DigOp hall, Vector3 arrive) {
    ops.add(hall);
    halls.add(hall);
    if (hall.flattened) ops.addAll(DigCaves.hallShape(hall, -arrive));
  }

  /// Un túnel de radio [r] desde [start] con rumbo [heading] hasta [goal]:
  /// serpentea (un giro suave al azar), dobla de a poco hacia la meta y
  /// baja o sube de a lo sumo 0,45 del paso (~24°) hasta su hondura. Nunca
  /// bajo la roca dura ni el mar, y el techo a ≥ 1,5 R del suelo (salvo en
  /// las primeras 4 esferas de una boca, [mouth]). A 5 u de la meta va
  /// derecho y termina en ella (justo en ella si [exact]: el punto de un
  /// enlace, que las dos redes comparten). Devuelve la meta y el rumbo con
  /// que llegó, o null si dio con costa o agua (queda un callejón).
  (Vector3, Vector3)? guide(
      Vector3 start, Vector3 heading, double r, Vector3 goal,
      {bool mouth = false, bool exact = false, double? deep}) {
    final step = r * 0.75;
    // [deep]: hasta dónde puede bajar (la bajada a las cuevas de ruido).
    final deepest = deep ?? DigCaves._deepest(r);
    final goalDepth = (ground(goal.normalized()) - goal.length)
        .clamp(DigCaves.minDepth * 0.5, deepest);
    var p = start.clone();
    var h = flat(heading, p)..normalize();
    // Sale de una caverna o de otro túnel: sin pasar la roca dura ni el
    // mar (la boca sí queda donde está, medio enterrada en la ladera).
    if (!mouth) {
      var len = p.length;
      len = math.max(len, DigCaves._highGround(p, h, r, ground) - deepest);
      len = math.max(len, sea + DigCaves.seaGap + r);
      p.scale(len / p.length);
    }
    var wander = 0.0, swell = rnd.next();
    final far = flat(goal - start, start).length;
    final most = (far / step * 2.5).ceil() + 30;
    for (var n = 0; n < most; n++) {
      // El ancho varía suave (0,85–1 × r): esferas iguales se leían como
      // anillos de un resorte. Los límites se miden con r, el mayor.
      swell = swell * 0.7 + rnd.next() * 0.3;
      ops.add(sphere(p, r * (0.85 + 0.15 * swell)));
      final up = p.normalized();
      final to = flat(goal - p, up);
      final dist = to.length;
      h = flat(h, up)..normalize();
      if (dist < 5) {
        _straight(p, goal, h, r, exact: exact, deep: deep);
        return (goal.clone(), h);
      }
      final side = up.cross(h)..normalize();
      to.scale(1 / dist);
      final ang = math.atan2(to.dot(side), to.dot(h));
      // Serpentea lejos de la meta y se calma al llegar.
      wander = wander * 0.8 + (rnd.next() - 0.5) * 0.35;
      final calm = (dist / 25).clamp(0.0, 1.0);
      final turn = (ang * 0.15 + wander * calm).clamp(-0.3, 0.3);
      h = (h * math.cos(turn) + side * math.sin(turn))..normalize();
      final next = p + h * step;
      final nd = next.normalized();
      final g = ground(nd);
      // Costa, agua o tierra tan baja que el techo y el mar no dejan lugar
      // para el túnel: ahí termina (la boca, en sus primeras esferas, solo
      // pide 3 u sobre el mar).
      final low = mouth && n <= 4
          ? sea + 3
          : sea + DigCaves.seaGap + 2.5 * r;
      if (g < low) return null;
      final dz = (goalDepth - (g - next.length)).clamp(-0.45 * step, 0.45 * step);
      var len = next.length - dz;
      len = math.max(len, DigCaves._highGround(next, h, r, ground) - deepest);
      len = math.max(len, sea + DigCaves.seaGap + r);
      if (!mouth || n > 4) len = math.min(len, g - r * 1.5);
      final q = nd * len;
      // Bajo un barranco el techo empuja la esfera muy abajo (o la roca
      // dura muy arriba): se rellena el salto para que el túnel siga.
      final gap = q.distanceTo(p);
      if (gap > 1.2 * step) {
        final k = (gap / step).ceil();
        for (var i = 1; i < k; i++) {
          ops.add(sphere(p + (q - p) * (i / k), r));
        }
      }
      p = q;
    }
    return null;
  }

  /// Esferas derecho de [from] a [goal], sin pasar la roca dura ni el mar
  /// (la última, justo en [goal] si [exact]).
  void _straight(Vector3 from, Vector3 goal, Vector3 h, double r,
      {bool exact = false, double? deep}) {
    final step = r * 0.75;
    final n = math.max(1, (from.distanceTo(goal) / step).ceil());
    final deepest = deep ?? DigCaves._deepest(r);
    for (var i = 1; i <= n; i++) {
      final q = from + (goal - from) * (i / n);
      if (i < n || !exact) {
        var len = q.length;
        len = math.max(len, DigCaves._highGround(q, h, r, ground) - deepest);
        len = math.max(len, sea + DigCaves.seaGap + r);
        q.scale(len / q.length);
      }
      ops.add(sphere(q, r));
    }
  }

  /// Un pozo de radio [rs] desde el techo de [hall] (a 0,35 de su ancho,
  /// hacia [ang]) derecho hasta el pasto, o null si arriba hay agua.
  ({Vector3 top, Vector3 foot, double radius})? shaft(
      DigOp hall, double ang, double rs) {
    final up = hall.center.normalized();
    final (e1, e2) = CavernDecor.axes(up);
    final rho = 0.35 * hall.radius;
    final d = (hall.center + (e1 * math.cos(ang) + e2 * math.sin(ang)) * rho)
        .normalized();
    final g = ground(d);
    if (g < sea + 3) return null;
    final foot = hall.center.length - hall.drop(rho);
    // Hasta que la última esfera quede con el centro sobre el pasto: la
    // boca, abierta del todo.
    for (var len = hall.center.length + 0.5 * hall.rise;
        len < g + 0.3 + 0.8 * rs;
        len += 0.8 * rs) {
      ops.add(DigOp.carve(d * len, radius: rs));
    }
    return (top: d * g, foot: d * foot, radius: rs);
  }
}

/// Números al azar deterministas por (semilla, región): un splitmix64
/// recortado a 53 bits (igual en todas las máquinas).
class _Rand {
  _Rand(int seed, int face, int a, int b)
      : _s = (seed * 0x9E3779B1 + face * 0x85EBCA77 + a * 0xC2B2AE3D +
                b * 0x27D4EB2F) &
            _mask;

  static const _mask = (1 << 53) - 1;
  int _s;

  /// En [0, 1).
  double next() {
    _s = (_s + 0x9E3779B97F4A7) & _mask;
    var z = _s;
    z = ((z ^ (z >> 30)) * 0x1CE4E5B9) & _mask;
    z = ((z ^ (z >> 27)) * 0x133111EB) & _mask;
    z = z ^ (z >> 31);
    return (z & ((1 << 30) - 1)) / (1 << 30);
  }
}
