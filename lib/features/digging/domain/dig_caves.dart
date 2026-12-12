import 'dart:math' as math;

import 'package:vector_math/vector_math.dart';

import 'cavern_decor.dart';
import 'dig_materials.dart';
import 'dig_ops.dart';
import 'voxel_grid.dart';

/// Una cueva (`picar.md` §13): un gusano de esferas picadas que entra por
/// la ladera de una loma y baja hasta unos metros bajo el suelo.
class DigCave {
  const DigCave(this.region, this.ops, this.mouth, this.chamber,
      {this.open = const {}});

  /// La región que la tiene (cara, a, b).
  final (int, int, int) region;

  /// Sus esferas, en orden desde la boca.
  final List<DigOp> ops;

  /// El centro de la boca (sobre la ladera) y el de la sala del fondo.
  final Vector3 mouth, chamber;

  /// Las esferas que llegan a menos de [DigOps.bareMargin] del suelo
  /// natural: las de la boca, que quitan hierba, matas y piedras chicas y
  /// se ven de lejos. Las demás van enterradas.
  final Set<DigOp> open;
}

/// Las cuevas del planeta (`picar.md` §13): deterministas por semilla,
/// hechas de operaciones de pico ([DigOpKind.carve]) que ninguna máquina
/// guarda ni manda (todas las arman igual desde la semilla y el suelo
/// natural). Lo que se pica adentro es una operación como cualquiera.
/// Dart puro.
abstract final class DigCaves {
  /// Regiones por lado de cada cara del cubo (~400 u a radio 12 500).
  static const regions = 48;

  /// Probabilidad de que una región con lomas tenga cueva.
  static const chance = 0.45;

  /// Pendiente mínima de la ladera de la boca (≈ 14°).
  static const minSlope = 0.25;

  /// Radio de las esferas del túnel (u): el viajero (0,5) y una montura
  /// de tierra (1,2) caben de pie.
  static const minRadius = 1.2, maxRadius = 1.8;

  /// Largo del túnel principal (u) y de la rama.
  static const minLength = 40.0, maxLength = 90.0;

  /// Hondura del centro del túnel bajo el suelo natural (u), y el fondo
  /// nunca más hondo que la roca dura ([DigOps.maxDepth]).
  static const minDepth = 3.5, maxDepth = 9.0;

  /// La sala del fondo: radio × este factor si no cabe la grande.
  static const chamberScale = 1.7;

  /// La caverna amplia (`picar.md` §15.3): radio × este factor (3–4,5 u),
  /// achicada hasta [chamberScale] para que quepa entre la roca dura y un
  /// techo de 0,6 R bajo el suelo más bajo de encima.
  static const hallScale = 2.5;

  /// La caverna se busca de al menos este radio (u) donde quepa entre la
  /// roca dura y el techo (`picar.md` §15.3: el dueño pidió cavernas).
  static const hallWant = 5.4;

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

  /// La cueva de la región [region], o null si no tiene. [ground] da el
  /// radio del suelo natural en una dirección (unitaria); [sea], el radio
  /// del nivel del mar.
  static DigCave? caveOf(int seed, (int, int, int) region,
      double Function(Vector3 dir) ground, double sea) {
    final (face, a, b) = region;
    final rnd = _Rand(seed, face, a, b);
    if (rnd.next() > chance) return null;
    const w = 2 / regions;
    // La boca: la ladera más empinada de 10 puntos de la región (sin
    // costa ni fondo de mar).
    Vector3? mouthDir;
    Vector3? uphill;
    var best = minSlope;
    for (var k = 0; k < 10; k++) {
      final u = -1 + (a + 0.15 + 0.7 * rnd.next()) * w;
      final v = -1 + (b + 0.15 + 0.7 * rnd.next()) * w;
      final d = VoxelGrid.direction(face, u, v);
      final g = ground(d);
      if (g < sea + 3) continue;
      final (e, n) = _axes(d);
      const s = 1.5;
      final gx = (ground(_move(d, g, e, s)) - ground(_move(d, g, e, -s))) /
          (2 * s);
      final gz = (ground(_move(d, g, n, s)) - ground(_move(d, g, n, -s))) /
          (2 * s);
      final slope = math.sqrt(gx * gx + gz * gz);
      if (slope <= best) continue;
      best = slope;
      mouthDir = d;
      uphill = (e * gx + n * gz)..normalize();
    }
    if (mouthDir == null || uphill == null) return null;

    final radius = minRadius + (maxRadius - minRadius) * rnd.next();
    final length = minLength + (maxLength - minLength) * rnd.next();
    final target =
        math.min(minDepth + (maxDepth - minDepth) * rnd.next(), _deepest(radius));
    final ops = <DigOp>[];
    // La primera esfera, medio enterrada en la ladera: abre la boca.
    final g0 = ground(mouthDir);
    final start = mouthDir * (g0 - radius * 0.35);
    final main = _worm(rnd, start, uphill, radius, length, target, ground, sea,
        ops);
    final chamberC = main.$1;
    final cLen = chamberC.length;
    // La caverna amplia: tan grande como quepa (hasta hallScale) con el
    // techo a 0,6 R bajo el suelo de encima y el fondo sobre la roca dura
    // y el mar, medidos en el centro y en 16 puntos alrededor.
    // Primero la grande (hallWant); si no cabe, la de 2,5 × el túnel (con
    // los puntos medidos más cerca, cabe más seguido): la mayor de las dos.
    final wide = _hallFit(chamberC, main.$2, radius, ground, sea, hallWant);
    final usual = _hallFit(
        chamberC, main.$2, radius, ground, sea, radius * hallScale);
    final fit = wide == null || (usual != null && usual.$1 > wide.$1)
        ? usual
        : wide;
    var chamber = chamberC;
    var chamberR = radius * chamberScale;
    if (fit != null && fit.$1 >= chamberR) {
      chamberR = fit.$1;
      chamber = chamberC.normalized() * cLen.clamp(fit.$2, fit.$3);
      final hall = DigOp.carve(chamber, radius: chamberR);
      ops
        ..add(hall)
        ..addAll(hallShape(hall, -main.$2));
    } else {
      // La sala chica de antes, si cabe sobre la roca dura y el mar.
      final cg = _highGround(chamberC, main.$2, chamberR, ground);
      final cBottom = cLen - chamberR;
      final lift = math.max(0.0, math.max(
          (cg - DigOps.maxDepth + 0.2) - cBottom, sea + seaGap - cBottom));
      chamber = chamberC.normalized() * (cLen + lift);
      if (cg - (chamber.length + chamberR) < 0.6 * radius) {
        // Muy cerca del suelo: sin sala (abriría un cráter).
      } else {
        ops.add(DigOp.carve(chamber, radius: chamberR));
      }
    }
    // Una rama, a veces, desde la mitad.
    if (rnd.next() < 0.45 && ops.length > 8) {
      final from = ops[ops.length ~/ 2].center;
      final side = (from.normalized().cross(main.$2))..normalize();
      final dir = (main.$2 + side * (rnd.next() < 0.5 ? 1.2 : -1.2))
        ..normalize();
      _worm(rnd, from, dir, radius * 0.85, length * 0.4, target, ground, sea,
          ops);
    }
    final open = {
      for (final o in ops)
        if (ground(o.center.normalized()) - o.center.length <
            o.radius + DigOps.bareMargin)
          o,
    };
    return DigCave(region, ops, start, chamber, open: open);
  }

  /// Las cuevas de las regiones a menos de [range] u de [p].
  static List<DigCave> near(int seed, Vector3 p, double range,
      double Function(Vector3 dir) ground, double sea) => [
        for (final r in regionsNear(p, range)) ?caveOf(seed, r, ground, sea),
      ];

  // ── Por dentro ────────────────────────────────────────────────────

  /// El centro más hondo para una esfera de radio [r]: su fondo, sobre la
  /// roca dura.
  static double _deepest(double r) => DigOps.maxDepth - 0.3 - r;

  /// Avanza un gusano desde [start] en la dirección [dir] (horizontal),
  /// agrega sus esferas a [ops] y devuelve dónde terminó y hacia dónde
  /// iba.
  static (Vector3, Vector3) _worm(
      _Rand rnd,
      Vector3 start,
      Vector3 dir,
      double radius,
      double length,
      double target,
      double Function(Vector3 dir) ground,
      double sea,
      List<DigOp> ops) {
    // Esferas a 0,75 R: la pared queda con ondas de ~0,07 R (se ve
    // tallada, no lisa) y una cueva son ~70 operaciones.
    final step = radius * 0.75;
    var p = start.clone();
    var heading = dir.clone();
    var turn = 0.0;
    var walked = 0.0;
    var moved = true;
    while (walked < length) {
      if (moved) ops.add(DigOp.carve(p, radius: radius));
      moved = true;
      final up = p.normalized();
      // Rumbo: horizontal, con un giro suave al azar.
      turn = turn * 0.8 + (rnd.next() - 0.5) * 0.35;
      heading = (heading - up * heading.dot(up))..normalize();
      final side = up.cross(heading)..normalize();
      heading = (heading * math.cos(turn) + side * math.sin(turn))
        ..normalize();
      var next = p + heading * step;
      // Hondura: hacia [target] bajo el suelo de ahí, de a lo sumo 0,45
      // del paso (una rampa de ~24°); nunca bajo la roca dura ni el mar.
      // Cerca de la boca, el techo puede quedar a menos de 1,5 R.
      final nd = next.normalized();
      final g = ground(nd);
      if (g < sea + 3) {
        // Costa o mar adelante: da la vuelta.
        heading.negate();
        walked += step;
        moved = false;
        continue;
      }
      final depth = g - next.length;
      final want = target.clamp(minDepth * 0.5, _deepest(radius));
      final dz = (want - depth).clamp(-0.45 * step, 0.45 * step);
      var len = next.length - dz;
      // La roca dura se mide en cada columna: en una ladera el fondo de la
      // esfera, bajo el lado alto, está más hondo que bajo el centro.
      len = math.max(len, _highGround(next, heading, radius, ground) -
          _deepest(radius));
      len = math.max(len, sea + seaGap + radius);
      // Más adentro, el techo nunca a menos de media R del suelo: no se
      // abre.
      if (ops.length > 4) len = math.min(len, g - radius * 1.5);
      next = nd * len;
      p = next;
      walked += step;
    }
    return (p, heading);
  }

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

  /// La caverna más grande (hasta [hallScale] × [r]) que cabe en [c]:
  /// su radio y entre qué radios del planeta puede ir su centro, o null si
  /// no cabe ninguna. En cada punto a una distancia f·R del eje (f = 0,
  /// 0,7 y 1) la esfera sube y baja √(1 − f²)·R: su techo, a 0,6 [r] bajo
  /// el suelo de ese punto; su fondo, sobre la roca dura y el mar.
  static (double, double, double)? _hallFit(Vector3 c, Vector3 heading,
      double r, double Function(Vector3) ground, double sea, double wantR) {
    final up = c.normalized();
    final side = up.cross(heading)..normalize();
    // (suelo, k = √(1 − f²)) de cada punto.
    final pts = <(double, double)>[(ground(up), 1.0)];
    for (final f in const [0.7, 1.0]) {
      final k = math.sqrt(1 - f * f);
      for (var j = 0; j < 8; j++) {
        final a = j * math.pi / 4;
        final o = heading * math.cos(a) + side * math.sin(a);
        pts.add((ground((c + o * (f * wantR)).normalized()), k));
      }
    }
    // Techo: centro ≤ suelo − 0,6 r − k R. Fondo: centro ≥ suelo −
    // roca dura + 0,2 + k R, y centro ≥ mar + seaGap + R.
    final roofs = [for (final (g, k) in pts) (g - 0.6 * r, k)];
    final floors = [
      for (final (g, k) in pts) (g - DigOps.maxDepth + 0.2, k),
      (sea + seaGap, 1.0),
    ];
    var best = wantR;
    for (final (a, ka) in roofs) {
      for (final (b, kb) in floors) {
        final k = ka + kb;
        if (k <= 0) {
          if (b > a) return null;
          continue;
        }
        best = math.min(best, (a - b) / k);
      }
    }
    if (best <= 0) return null;
    var lo = -double.infinity, hi = double.infinity;
    for (final (a, k) in roofs) {
      hi = math.min(hi, a - k * best);
    }
    for (final (b, k) in floors) {
      lo = math.max(lo, b + k * best);
    }
    if (lo > hi + 1e-9) return null;
    return (best, lo, math.max(lo, hi));
  }

  /// Lo que deja la caverna [hall] irregular (`picar.md` §15.3): una
  /// esfera sola se leía perfecta. Lóbulos que abren la pared hacia afuera
  /// (4–6, de 0,4 R hasta 1,9 u, a 0,8 R del eje y de −0,05 a +0,25 R de
  /// alto: no tocan el piso de las flores), cúpulas en el techo (2–3, de
  /// 0,38 R hasta 1,9 u, a 0,72–0,85 R de alto) y 1–2 columnas de roca
  /// (sumas apiladas cada 0,6 u del piso al techo a 0,8 R del eje: gordas
  /// donde tocan la roca y finas al medio). Nada de eso cerca de la
  /// cascada (la de [CavernDecor.fallOut], enfrente de [entrance]) ni las
  /// columnas delante de la entrada. Igual en todas las PCs.
  static List<DigOp> hallShape(DigOp hall, Vector3 entrance) {
    final big = hall.radius;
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
    final small = math.min(hallLobeMax, 0.4 * big);
    final lobes = 4 + rnd.nextInt(3);
    final turn = rnd.nextDouble() * 2 * math.pi;
    for (var k = 0; k < lobes; k++) {
      final a = turn + (k + 0.3 * rnd.nextDouble()) * 2 * math.pi / lobes;
      final h = (-0.05 + 0.3 * rnd.nextDouble()) * big;
      if (nearFall(dir(a), 0.7)) continue;
      out.add(DigOp.carve(c + dir(a) * (0.8 * big) + up * h,
          radius: small * (0.8 + 0.2 * rnd.nextDouble())));
    }
    final domes = 2 + rnd.nextInt(2);
    for (var k = 0; k < domes; k++) {
      var a = rnd.nextDouble() * 2 * math.pi;
      final rho = (0.15 + 0.3 * rnd.nextDouble()) * big;
      final h = (0.72 + 0.13 * rnd.nextDouble()) * big;
      // Del lado de la cascada no: al otro lado (su grieta sigue en roca).
      if (nearFall(dir(a), 1.2)) a += math.pi;
      out.add(DigOp.carve(c + dir(a) * rho + up * h,
          radius: math.min(hallLobeMax, 0.38 * big)));
    }
    final columns = 1 + rnd.nextInt(2);
    for (var k = 0, tries = 0; k < columns && tries < 12; tries++) {
      final d = dir(rnd.nextDouble() * 2 * math.pi);
      if (nearFall(d, 0.9) || gap(d, flat) < 0.8) continue;
      final foot = c + d * (columnAcross * big);
      final reach = math.sqrt(1 - columnAcross * columnAcross) * big;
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
