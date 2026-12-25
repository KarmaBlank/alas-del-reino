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
      this.openings = const [],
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
      openings: openings,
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

  /// Las entradas de las cuevas de ruido de la región (`cuevas_v2.md`
  /// §13.7): el centro de cada una sobre el suelo natural. Reemplazan a
  /// las bocas grandes de v2.1 (un tubo barrido hasta una sala).
  final List<Vector3> openings;

  /// Los barrancos (`cuevas_v2.md` §4, v2.1).
  final List<Ravine> ravines;

  /// Trozo → índices (en [ops]) de las esferas que lo tocan, si ya se
  /// calculó fuera del hilo del juego ([DigOps.indexByChunk]).
  final Map<int, List<int>>? byChunk;
}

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
    final first = big.openings.isNotEmpty
        ? big.openings.first
        : big.ravines.first.from;
    return DigCave(
      region,
      // Los puentes de las rampas de las entradas, antes que todo lo
      // cavado (§4.1).
      [...big.bridges, ...?net?.ops, ...big.ops],
      net?.mouth ?? first,
      net?.chamber ??
          (big.halls.isNotEmpty ? big.halls.first.center : first),
      open: {
        ...?net?.open,
        ..._openOf(big.ops, ground),
        for (final o in big.ops)
          if (o.kind == DigOpKind.window) o,
      },
      entrances: net?.entrances ?? const [],
      halls: [...?net?.halls, ...big.halls],
      junctions: net?.junctions ?? const [],
      shafts: net?.shafts ?? const [],
      links: net?.links ?? const [],
      descents: [...?net?.descents, ...big.descents],
      openings: big.openings,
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
      if (s != null) {
        shafts.add(s);
        // Sin boca caminable, el pozo es la única salida: lleva una rampa
        // en hélice por su pared (sin números al azar: lo demás no cambia).
        if (!reached) net.shaftRamp(s);
      }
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
            exact: true, deep: CaveField.bottomFull, ramp: rampGrade);
        if (end == null) {
          net.ops.removeRange(from, net.ops.length);
        } else {
          descents.add(goal);
        }
      }
    }

    // Puentes de roca donde el piso de un túnel cruza una caverna de
    // ruido: van antes que todo, así lo cavado de la red los atraviesa.
    final ops = [
      if (field != null) ...bridgesOf(net.ops, field, ground),
      ...net.ops
    ];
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

  // ── Puentes de roca (`cuevas_v2.md` §4.1) ─────────────────────────

  /// Hasta este radio una esfera es de túnel o rampa (las salas, más
  /// grandes, quedan como están).
  static const bridgeUpTo = 2.2;

  /// Cuánto suma la roca del puente (como las columnas): de sobra para
  /// tapar el hueco de una caverna de ruido.
  static const bridgeAmount = 40.0;

  /// El puente en el medio de un tramo, por radio del túnel; en los
  /// extremos, + [bridgeFoot] (los estribos: se ve como un arco).
  static const bridgeRadius = 1.1, bridgeFoot = 0.7;

  /// La roca bajo el piso de cada esfera de túnel de [ops] que pisa el
  /// hueco de una caverna de ruido (2026-12-16: las bajadas y rampas
  /// cruzaban cavernas que se comían el piso; subiendo se caía 5–50 u y
  /// no se salía caminando). Esferas de piedra ([DigOpKind.add]) bajo el
  /// piso, más gruesas en los extremos de cada tramo (los estribos de un
  /// arco natural, no una losa); van antes que [ops], que las cortan
  /// donde pasa el túnel. Dart puro y determinista: sale de [ops]. Con
  /// [isAir], el hueco es otro (el de un barranco, en las rampas de las
  /// entradas).
  static List<DigOp> bridgesOf(List<DigOp> ops, CaveField field,
      double Function(Vector3 dir) ground,
      {bool Function(Vector3 q, double g)? isAir}) {
    final air = isAir ??
        (q, g) =>
            DigOps.densityWith(g, q.x, q.y, q.z, const [], caves: field) < 0;
    final out = <DigOp>[];
    final run = <DigOp>[];
    void flush() {
      final n = run.length;
      for (var i = 0; i < n; i++) {
        final o = run[i];
        final up = o.center.normalized();
        // 0 en el medio del tramo, 1 en los extremos.
        final e = n == 1 ? 1.0 : ((2 * (i + 0.5) / n) - 1).abs();
        final r = o.radius * (bridgeRadius + bridgeFoot * e * e);
        final c = o.center - up * (o.rise + r * 0.45);
        out.add(DigOp(DigOpKind.add, c.x, c.y, c.z, math.min(r, 7.5),
            bridgeAmount,
            material: DigMaterial.stone));
      }
      run.clear();
    }

    for (final o in ops) {
      if (o.kind != DigOpKind.carve || o.radius > bridgeUpTo) {
        continue;
      }
      final up = o.center.normalized();
      final g = ground(up);
      final (e1, e2) = CavernDecor.axes(up);
      final foot = o.center - up * o.rise;
      // Hueco bajo el piso (a tres honduras) o a los costados de abajo.
      var hollow = false;
      for (final q in [
        foot - up * 0.2,
        foot - up * 0.6,
        foot - up * 1.2,
        foot + e1 * (o.radius * 0.6) + up * (o.rise * 0.15),
        foot - e1 * (o.radius * 0.6) + up * (o.rise * 0.15),
        foot + e2 * (o.radius * 0.6) + up * (o.rise * 0.15),
        foot - e2 * (o.radius * 0.6) + up * (o.rise * 0.15),
      ]) {
        if (air(q, g)) {
          hollow = true;
          break;
        }
      }
      if (hollow) {
        run.add(o);
      } else if (run.isNotEmpty) {
        flush();
      }
    }
    if (run.isNotEmpty) flush();
    return out;
  }

  // ── Bocas grandes y barrancos (`cuevas_v2.md` §4, v2.1) ───────────

  /// Barrancos: probabilidad por región, ancho de arriba, hondura y largo
  /// (u).
  static const ravineChance = 0.6;

  /// Desde qué pendiente del suelo (alto por largo, medida a
  /// [ravineSlopeStep] u) un barranco se achica, y desde cuál no cava.
  static const ravineSlopeFrom = 1.0, ravineSlopeTo = 1.6;
  static const ravineSlopeStep = 3.0;
  static const ravineMinWidth = 8.0, ravineMaxWidth = 16.0;
  static const ravineMinDepth = 22.0, ravineMaxDepth = 40.0;
  static const ravineMinLength = 45.0, ravineMaxLength = 90.0;

  /// La «fuerza» de una esfera de paso (bocas grandes, barrancos): no es
  /// una sala aunque pase de [CavernDecor.hallFrom] (sin poza ni
  /// cascada). La de las salas y los túneles de siempre es 0.
  static const passage = 1.0;

  /// Las entradas y los barrancos de la región: de otra serie de números
  /// al azar que la red de §16 (que así no cambia).
  static ({
    List<DigOp> ops,
    List<DigOp> bridges,
    List<DigOp> halls,
    List<Vector3> openings,
    List<Vector3> rimFloors,
    List<Ravine> ravines,
    List<Vector3> descents,
  }) bigOf(int seed, (int, int, int) region,
      double Function(Vector3 dir) ground, double sea,
      {CaveField? field}) {
    final (face, a, b) = region;
    final rnd = _Rand(seed ^ 0x2C1B3C6D, face, a, b);
    final net = _Net(rnd, ground, sea)..mark = passage;
    final openings = <Vector3>[];
    final windows = <DigOp>[];
    // Las rampas de las entradas, aparte (sin números al azar: lo demás
    // no cambia) y con sus puentes delante de todo (§4.1).
    final rims = _Net(rnd, ground, sea)..mark = passage;
    final rimFloors = <Vector3>[];
    final ravines = <Ravine>[];
    final descents = <Vector3>[];
    // El barranco primero (la misma serie de números que antes).
    if (rnd.next() < ravineChance) {
      final rv = _ravine(net, face, a, b, rnd, ground, sea);
      if (rv != null) ravines.add(rv);
    }
    // Las entradas (`cuevas_v2.md` §13.7): las de [CaveField] cuyo centro
    // cae en la región; cada una, una operación que marca sus trozos.
    if (field != null) {
      const w = 2 / regions;
      const n = 8;
      final seen = <Vector3>{};
      for (var i = 0; i <= n; i++) {
        for (var j = 0; j <= n; j++) {
          final d = VoxelGrid.direction(
              face, -1 + (a + i / n) * w, -1 + (b + j / n) * w);
          final p = d * sea;
          seen.addAll(field.entrancesNear(
              p.x, p.y, p.z, CaveField.entranceCell * 0.75));
        }
      }
      final sorted = seen.toList()
        ..sort((x, y) => x.x != y.x ? x.x.compareTo(y.x) : x.y.compareTo(y.y));
      for (final s in sorted) {
        final d = s.normalized();
        if (regionOf(d) != region) continue;
        final g = ground(d);
        // Ni en la costa ni en lo bajo (`CaveField.entranceGround`).
        if (g < sea + CaveField.entranceGround) continue;
        final c = d * g;
        openings.add(c);
        windows.add(DigOp.window(c, field.mouthRadius + 1));
        // En v3 la bajada es parte de la red (`cuevas_v3.md` §5.2).
        if (field.v3 == null) rimFloors.addAll(_rimRamps(rims, c, field));
      }
    }
    return (
      // Donde una rampa cruza el barranco, un arco de roca encima de él
      // (después del barranco, antes de la rampa).
      ops: [
        ...net.ops,
        if (field != null && net.ops.isNotEmpty)
          ...bridgesOf(rims.ops, field, ground,
              isAir: (q, g) =>
                  DigOps.densityWith(g, q.x, q.y, q.z, net.ops,
                          caves: field) <
                      0 &&
                  DigOps.densityWith(g, q.x, q.y, q.z, const [],
                          caves: field) >=
                      0),
        ...rims.ops,
        ...windows
      ],
      bridges: field == null ? const <DigOp>[] : bridgesOf(rims.ops, field, ground),
      halls: net.halls,
      openings: openings,
      rimFloors: rimFloors,
      ravines: ravines,
      descents: descents,
    );
  }

  /// Lo más lejos del centro de una entrada (u, en el plano) donde se
  /// busca el piso del hoyo, y cada cuánto.
  static const rimSearch = 8.0, rimSearchStep = 2.0;

  /// Lo más hondo que se busca el piso del hoyo bajo el suelo.
  static const rimDeepest = 45.0;

  /// Un hoyo menos hondo que esto (u) no lleva rampa: se sale de un
  /// salto o por su borde.
  static const rimMinDepth = 1.0;

  /// Radio de la hélice de la rampa de una entrada: por fuera del disco
  /// donde el ruido abre el suelo ([CaveField.entranceRadius]), así sube
  /// por la roca y sale al pasto junto al hoyo.
  static const rimHelix = CaveField.entranceRadius + 2;

  /// La rampa caminable de la entrada de ruido en [c] (`cuevas_v2.md`
  /// §4.1, §13.7; 2026-12-16: el hoyo tenía la forma que diera el ruido,
  /// a menudo un pozo, y quien caía no salía caminando). En cada columna
  /// abierta al cielo, el primer piso bajo el aire (donde cae quien cae);
  /// del más hondo, una rampa que va a nivel hasta [rimHelix] y sube en
  /// hélice a [rampGrade] hasta el pasto. Devuelve el centro de la primera
  /// esfera de cada una (vacío si la entrada no abre el suelo).
  static List<Vector3> _rimRamps(_Net rn, Vector3 c, CaveField field) {
    final up = c.normalized();
    final (e1, e2) = CavernDecor.axes(up);
    final g0 = rn.ground(up);
    // El primer piso bajo el aire de cada columna abierta al cielo.
    final found = <(Vector3, double, double)>[];
    const n = rimSearch ~/ rimSearchStep;
    for (var i = -n; i <= n; i++) {
      for (var j = -n; j <= n; j++) {
        final dx = i * rimSearchStep, dy = j * rimSearchStep;
        if (dx * dx + dy * dy > rimSearch * rimSearch) continue;
        final d = (up * g0 + e1 * dx + e2 * dy).normalized();
        final g = rn.ground(d);
        double dens(double len) => DigOps.densityWith(
            g, d.x * len, d.y * len, d.z * len, const [],
            caves: field);
        if (dens(g - 0.5) >= 0) continue;
        for (var len = g - 1; len > g - rimDeepest; len -= 0.5) {
          if (dens(len) > 0) {
            if (g - len > rimMinDepth) found.add((d, len + 0.25, g - len));
            break;
          }
        }
      }
    }
    // Una rampa por piso: del más hondo, y otra para cada piso que quede
    // a más de [rimLevels] de los que ya tienen (hasta [rimMost]).
    found.sort((x, y) => y.$3.compareTo(x.$3));
    final floors = <Vector3>[];
    final levels = <double>[];
    for (final (d, floor, _) in found) {
      if (floors.length >= rimMost) break;
      if (levels.any((l) => (l - floor).abs() < rimLevels)) continue;
      levels.add(floor);
      floors.add(_rimRamp(rn, c, d, floor));
    }
    return floors;
  }

  /// Rampas por entrada, como mucho, y cuánto (u) tienen que diferir los
  /// pisos para llevar cada uno la suya.
  static const rimMost = 3, rimLevels = 2.0;

  /// La rampa desde el piso a [bestFloor] (un radio) en la dirección
  /// [bestDir], de la entrada en [c]. Devuelve el centro de su primera
  /// esfera.
  static Vector3 _rimRamp(
      _Net rn, Vector3 c, Vector3 bestDir, double bestFloor) {
    final up = c.normalized();
    final (e1, e2) = CavernDecor.axes(up);
    final g0 = rn.ground(up);
    const rr = rampRadius, rise = rr * 0.85;
    const arc = rr * rampStep;
    final f = bestDir * (bestFloor + rise);
    rn.ops.add(rn.sphere(f, rr));
    // A nivel, del piso al radio de la hélice.
    final fl = rn.flat(f - up * g0, up);
    final ang0 = fl.length < 1e-6 ? 0.0 : math.atan2(fl.dot(e2), fl.dot(e1));
    Vector3 at(double ang, double rho, double floor) =>
        (up * floor + (e1 * math.cos(ang) + e2 * math.sin(ang)) * rho)
            .normalized();
    for (var rho = fl.length + arc; rho < rimHelix; rho += arc) {
      rn.ops.add(rn.sphere(at(ang0, rho, bestFloor) * (bestFloor + rise), rr));
    }
    // La hélice hasta el pasto.
    var floor = bestFloor, ang = ang0;
    for (var k = 0; k < 3000; k++) {
      final d = at(ang, rimHelix, floor);
      rn.ops.add(rn.sphere(d * (floor + rise), rr));
      if (floor >= rn.ground(d) - 0.2) break;
      floor += rampGrade * arc;
      ang += arc / rimHelix;
    }
    return f;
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
    var best = sea + 16.0;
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
    final before = net.ops.length;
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
      // En una pared el suelo sube varias u de una estación a la otra: las
      // esferas no se tocaban y quedaba una raja rota en huecos sueltos
      // (`cuevas_v2.md` §13.11). El barranco se cierra antes de llegar.
      var steep = 0.0;
      for (final d in [h, -h, side, -side]) {
        final q = (up * g + d * ravineSlopeStep).normalized();
        steep = math.max(steep, (ground(q) - g).abs() / ravineSlopeStep);
      }
      final fit = 1 -
          ((steep - ravineSlopeFrom) / (ravineSlopeTo - ravineSlopeFrom))
              .clamp(0.0, 1.0);
      final rTop = top * (0.5 + 0.5 * tau) * vary * (0.5 + 0.5 * fit);
      final most = fit *
          math.min(math.max(3.0, deep * math.pow(tau, 0.8)),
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
    if (deepest < 10) {
      // Una zanja, no un barranco: tampoco quedan sus huecos (sin barranco
      // ni boca, [caveOf] no tenía de dónde sacar su entrada).
      net.ops.removeRange(before, net.ops.length);
      return null;
    }
    return (from: start.normalized() * ground(start.normalized()),
        to: last, width: width, depth: deepest);
  }

  /// Radio del túnel de la bajada (entra una montura).
  static const descentRadius = 1.5;

  /// La pendiente más fuerte (alto por largo) de lo que se arma para
  /// subir caminando: el tramo final de una bajada y la rampa de un pozo
  /// (≈ 22°; el viajero se traba desde ~35° de piso local).
  static const rampGrade = 0.4;

  /// Paso entre esferas de una rampa, por radio (los túneles, 0,75).
  static const rampStep = 0.4;

  /// Radio de las esferas de una rampa de salida (entra el viajero).
  static const rampRadius = 1.2;

  /// Radio de la hélice con que una bajada da vueltas para llegar honda.
  static const spiralRadius = 3.5;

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
      if (best != null) return _toFloor(field, best, ground, sea);
    }
    return null;
  }

  /// [p] (en el aire de una cueva de ruido) bajado hasta su piso, con el
  /// centro de la bajada a un radio sobre él (2026-12-16: la bajada
  /// terminaba donde había más hueco, a veces en el techo o a media pared
  /// de una caverna, 5–37 u sobre su piso: se caía y no se volvía a
  /// subir). Si el piso queda a más de 30 u, [p] tal cual.
  static Vector3 _toFloor(CaveField field, Vector3 p,
      double Function(Vector3 dir) ground, double sea) {
    final d = p.normalized();
    final g = ground(d);
    for (var len = p.length; len > p.length - 30; len -= 0.25) {
      if (len < sea + seaGap + descentRadius) break;
      final q = d * len;
      if (field.air(q.x, q.y, q.z, g) <= 0) {
        return d * (len + descentRadius * 0.9);
      }
    }
    return p;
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

  /// Lo mismo, con la roca dura de hoy (`cuevas_v2.md` §2).
  static double _hardest(double r) => CaveField.bottomFull - r;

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

  /// El suelo natural más bajo a [far] u de [c], hacia 8 lados.
  static double _lowGround(Vector3 c, Vector3 heading, double far,
      double Function(Vector3) ground) {
    final up = c.normalized();
    final side = up.cross(heading)..normalize();
    var low = double.infinity;
    for (var k = 0; k < 8; k++) {
      final a = k * math.pi / 4;
      final o = heading * math.cos(a) + side * math.sin(a);
      low = math.min(low, ground((c + o * far).normalized()));
    }
    return low;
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
      {bool mouth = false, bool exact = false, double? deep, double? ramp}) {
    // Una rampa, con las esferas más juntas: el piso es una fila de
    // cuencos y a 0,75 r los bordes entre uno y otro subían a 45–60°
    // (el viajero se trababa en una bajada al 0,37, 2026-12-16).
    final step = r * (ramp != null ? DigCaves.rampStep : 0.75);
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
      // (Con la roca dura de hoy: un túnel bajo una pared va más hondo que
      // [deepest], y una rama que subiera hasta ahí quedaba suelta.)
      len = math.max(
          len, DigCaves._highGround(p, h, r, ground) - DigCaves._hardest(r));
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
        if (ramp != null) {
          final (q, qh) = _spiral(p, h, r, goal, ramp, swell);
          p = q;
          h = qh;
        }
        _straight(p, goal, h, r,
            exact: exact, deep: deep, step: ramp != null ? DigCaves.rampStep : 0.75);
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
      // Bajo una pared, el suelo sube más rápido que el túnel: queda más
      // hondo que [deepest] (hasta la roca dura) y sigue a su pendiente. Si
      // no, la trepaba pegado a la cara (`cuevas_v2.md` §13.11).
      final high = DigCaves._highGround(next, h, r, ground);
      len = math.max(len, math.min(high - deepest, p.length + 0.45 * step));
      len = math.max(len, high - DigCaves._hardest(r));
      len = math.max(len, sea + DigCaves.seaGap + r);
      // En una pared, 1,5 R de roca hacia arriba son centímetros hacia el
      // costado: el túnel asomaba por la cara y la rajaba de abajo arriba
      // (`cuevas_v2.md` §13.11). También bajo el suelo de los costados.
      if (!mouth || n > 4) {
        len = math.min(len,
            math.min(g - r * 1.5, DigCaves._lowGround(next, h, r + 1, ground)));
        len = math.max(len, sea + DigCaves.seaGap + r);
      }
      // Saliendo de una montaña, el suelo cae más rápido que el túnel: en
      // vez de bajar pegado a la cara, queda un callejón.
      if (n > 4 && p.length - len > 2 * step) return null;
      // Con [ramp] (la bajada a las cuevas de ruido) se tiene que poder
      // subir caminando: si el suelo de arriba, el mar o la roca dura lo
      // obligan a cambiar de hondura más empinado que eso, se abandona
      // (2026-12-16: pegada bajo una ladera empinada, la seguía a 45–70°).
      if (ramp != null && (len - p.length).abs() > ramp * step * 1.25 + 0.05) {
        return null;
      }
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

  /// Una rampa en hélice por la pared del pozo [s], del piso de la caverna
  /// al pasto, a la pendiente [DigCaves.rampGrade] (`cuevas_v2.md` §4,
  /// 2026-12-16: una red sin boca caminable solo tenía el pozo vertical;
  /// quien caía no salía caminando). Esferas de [DigCaves.rampRadius]
  /// a un costado del pozo: queda una cornisa tallada que da vueltas.
  void shaftRamp(({Vector3 top, Vector3 foot, double radius}) s) {
    final axis = s.top.normalized();
    final (e1, e2) = CavernDecor.axes(axis);
    const rr = DigCaves.rampRadius;
    final ring = s.radius + rr * 0.8;
    const arc = 0.8;
    final dAng = arc / ring;
    var floor = s.foot.length;
    var ang = 0.0;
    for (var n = 0; n < 2000; n++) {
      final d = (axis * floor + (e1 * math.cos(ang) + e2 * math.sin(ang)) * ring)
          .normalized();
      final g = ground(d);
      ops.add(sphere(d * (floor + rr * 0.85), rr));
      if (floor >= g - 0.2) break;
      floor += DigCaves.rampGrade * arc;
      ang += dAng;
    }
  }

  /// Si a la meta le falta más hondura de la que [ramp] (alto por largo)
  /// deja bajar en el tramo derecho, da vueltas en hélice alrededor de
  /// ella (radio [spiralRadius]) bajando a esa pendiente hasta que alcanza
  /// (`cuevas_v2.md` §4, 2026-12-16: la bajada a las cuevas de ruido
  /// terminaba con una caída de hasta 18 u en 4 u; se bajaba pero no se
  /// volvía a subir caminando). Cada vuelta baja ~9 u: no se pisa.
  (Vector3, Vector3) _spiral(
      Vector3 start, Vector3 heading, double r, Vector3 goal, double ramp,
      double swell) {
    final step = r * DigCaves.rampStep;
    var p = start.clone();
    var h = heading.clone();
    final want = math.max(DigCaves.spiralRadius, r * 2.5);
    for (var n = 0; n < 400; n++) {
      final up = p.normalized();
      final axis = goal.normalized();
      final dv = p.length - goal.length;
      var off = flat(p - axis * p.length, up);
      if (off.length < 0.5) off = h.clone();
      final ol = off.length;
      if (dv.abs() <= ramp * math.max(0.0, ol - 1) + 0.3) break;
      final t = up.cross(off)..normalize();
      if (t.dot(h) < 0) t.negate();
      // Vuelve de a poco al radio de la hélice.
      final next = p + t * step + off * ((want - ol) / ol * 0.5);
      final drop = dv.sign * math.min(dv.abs(), ramp * step);
      var len = next.length - drop;
      len = math.max(len, sea + DigCaves.seaGap + r);
      p = next.normalized() * len;
      h = flat(t, p.normalized())..normalize();
      ops.add(sphere(p, r * (0.85 + 0.15 * swell)));
    }
    return (p, h);
  }

  /// Esferas derecho de [from] a [goal], sin pasar la roca dura ni el mar
  /// (la última, justo en [goal] si [exact]).
  void _straight(Vector3 from, Vector3 goal, Vector3 h, double r,
      {bool exact = false, double? deep, double step = 0.75}) {
    step *= r;
    final n = math.max(1, (from.distanceTo(goal) / step).ceil());
    final deepest = deep ?? DigCaves._hardest(r);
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
