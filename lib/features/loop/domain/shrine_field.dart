import 'dart:math' as math;

import 'package:vector_math/vector_math.dart';



/// Qué lugar eligió un santuario (`santuarios_y_mazmorras.md` §2.1).
enum ShrineKind {
  /// Lo más alto de los alrededores.
  cima,

  /// A la orilla del agua, o en una isla.
  orilla,

  /// Al filo de una bajada grande.
  borde,

  /// Donde no hay nada de eso (y el del inicio).
  llano,

  /// En el fondo, frente a la costa: se llega nadando o buceando.
  agua,
}

/// El arco de salida de una pista: un anillo de [radius] u con
/// centro [center] y eje [axis] (unitario, el sentido de paso).
class ShrineGate {
  const ShrineGate(this.center, this.axis, this.radius, {this.ground});

  final Vector3 center, axis;
  final double radius;

  /// El suelo bajo el aro (de ahí baja su hilo de luz).
  final Vector3? ground;

  /// Si el tramo de [from] a [to] atraviesa el anillo: corta su plano a
  /// menos de [radius] + [slack] del centro. Sirve igual a 300 u/s que
  /// caminando (no depende de cuántos cuadros tarde).
  bool crossed(Vector3 from, Vector3 to, {double slack = 1}) {
    final a = (from - center).dot(axis), b = (to - center).dot(axis);
    if (a == b) return false;
    if ((a > 0 && b > 0) || (a < 0 && b < 0)) return false;
    final t = a / (a - b);
    final hit = from + (to - from) * t;
    final reach = radius + slack;
    return hit.distanceToSquared(center) <= reach * reach;
  }
}

/// Un santuario del planeta: un pedestal de piedra en un lugar que llama la
/// atención. Llegar lo despierta.
class Shrine {
  const Shrine({required this.id, required this.kind, required this.position});

  final int id;
  final ShrineKind kind;

  /// El pie del pedestal, en el suelo (o en el fondo del mar).
  final Vector3 position;

  /// A cuánto del pie ya llegaste (u): junto al pedestal, también montado.
  static const reach = 5.5;

  /// En los de agua, cuánto sobre el mar todavía cuenta.
  static const overSea = 3.0;

  /// Si yendo de [from] a [to] llegaste. No depende de la rapidez ni de los
  /// cuadros. Los de agua valen desde arriba: basta nadar hasta su luz.
  bool reached(Vector3 from, Vector3 to, double seaRadius) {
    final foot = kind == ShrineKind.agua
        ? position.normalized() *
              to.length.clamp(position.length, seaRadius + overSea)
        : position;
    final d = to - from;
    final l2 = d.length2;
    final t = l2 < 1e-12 ? 0.0 : ((foot - from).dot(d) / l2).clamp(0.0, 1.0);
    return (from + d * t).distanceToSquared(foot) <= reach * reach;
  }
}

/// El pedestal como **suelo firme** (`coop_loop.md` §4.2): arriba es un
/// disco plano de [radius] u a [top] u del pie; el costado choca solo
/// hasta [sideTop] (más bajo que el piso, así no empuja ni hace resbalar
/// a quien está parado encima).
abstract final class ShrinePedestal {
  static const top = 0.9, radius = 2.6, sideTop = 0.5, sideRadius = 3.2;

  /// Cuánto por debajo del piso todavía cuenta como «encima» (un salto
  /// que llega al borde se para).
  static const below = 0.35;

  /// Distancia de [p] al eje del pedestal y su altura sobre el pie.
  static (double, double) _local(Shrine s, Vector3 p) {
    final up = s.position.normalized();
    final rel = p - s.position;
    final h = rel.dot(up);
    return ((rel - up * h).length, h);
  }

  /// Si [p] va sobre el piso del pedestal.
  static bool above(Shrine s, Vector3 p) {
    final (r, h) = _local(s, p);
    return r <= radius && h >= top - below;
  }

  /// Radio (desde el centro del planeta) del piso en la dirección [dir],
  /// o null fuera del disco. Un plano de verdad: sin pendiente falsa.
  static double? floorAt(Shrine s, Vector3 dir) {
    final up = s.position.normalized();
    final c = dir.dot(up);
    if (c <= 0) return null;
    final plane = s.position.length + top;
    final t = plane / c; // dónde la recta del centro corta el plano
    final (r, _) = _local(s, dir * t);
    return r <= radius ? t : null;
  }
}

/// Pasa entre el mundo y el marco de un nodo girado con
/// `Quaternion.fromTwoVectors(Y, up)` (`Node.rotation`).
///
/// Ojo: en vector_math `Quaternion.rotated` gira **al revés** que la
/// matriz que usa el motor (`Matrix4.compose`); por eso los aros salían
/// en otro lado (bajo tierra o lejos) y pasar por los que se veían no
/// contaba. Aquí todo va por la matriz.
abstract final class ShrineFrame {
  static Matrix3 _m(Vector3 up) =>
      Quaternion.fromTwoVectors(Vector3(0, 1, 0), up).asRotationMatrix();

  /// Un desplazamiento del mundo [d] al marco del nodo (Y = [up]).
  static Vector3 toLocal(Vector3 d, Vector3 up) =>
      _m(up).transposed().transformed(d);

  /// Del marco del nodo al mundo.
  static Vector3 toWorld(Vector3 l, Vector3 up) => _m(up).transformed(l);
}

/// Los anillos de piedra que flotan sobre cada santuario
/// (`santuarios_y_mazmorras.md` §1.1): su silueta se ve desde lejos.
abstract final class ShrineRings {
  /// Alto del centro sobre el pie, y radio y grosor de cada anillo (u).
  static const height = 40.0;
  static const outer = 24.0, outerThick = 3.6, outerBlocks = 19;
  static const inner = 15.0, innerThick = 2.3, innerBlocks = 13;

  /// Lo que giran dormidos (rad/s); despiertos se acuestan y giran más.
  static const spin = 0.10, awakeSpin = 0.32;

  /// Inclinación de cada uno dormido (rad): cruzados como un astrolabio.
  static const outerTilt = 1.15, innerTilt = -0.75;
}

/// Los santuarios del planeta, por celdas de [cell] u y sin guardar nada:
/// la misma semilla da los mismos. En cada celda se prueban lugares y gana
/// el que más llama la atención; la semilla decide qué clase prefiere cada
/// celda, para que no salgan todos en cimas.
class ShrineField {
  ShrineField({
    required this.seed,
    required this.seaRadius,
    required this.surfaceRadius,
    this.cell = 1500,
    this.samples = 42,
    this.judged = 16,
    this.seabed,
    this.drowned,
    this.homeSpot,
  });

  /// El fondo del mar (`FlightWorld.floorRadius`): con él hay santuarios
  /// de agua en la costa; sin él, no.
  final double Function(Vector3 unitDirection)? seabed;

  /// Si [Shrine.position] quedaría en el fondo de un lago (null: no se
  /// pregunta).
  final bool Function(Vector3 unitDirection)? drowned;

  /// El pie del santuario del inicio (`HomeShrine.of`), o null: uno más,
  /// fuera de las celdas, con una celda que el planeta no usa.
  final Vector3? homeSpot;
  static const homeCell = 127, homeClear = 500.0;

  final int seed;
  final double seaRadius;
  final double Function(Vector3 unitDirection) surfaceRadius;
  final double cell;

  /// Lugares que se prueban por celda y cuántos de los secos se miran a
  /// fondo.
  final int samples, judged;

  /// El círculo que tiene que ser caminable en el del inicio.
  static const groundRing = 14.0;

  /// Pendiente máxima bajo el pedestal (alto por u recorrida).
  static const maxSlope = 0.45;

  /// Qué tan lejos se mira alrededor de un lugar para juzgarlo.
  static const nearRing = 40.0, farRing = 140.0;

  /// Los de agua: el fondo queda entre estos (la costa, no el mar abierto).
  static const minDepth = 6.0, maxDepth = 60.0;

  final Map<int, Shrine?> _cache = {};

  static int idOf(int x, int y, int z) =>
      ((x + 128) << 16) | ((y + 128) << 8) | (z + 128);

  /// El santuario de este [id] ([idOf] al revés), o null si no existe.
  Shrine? byId(int id) =>
      at((id >> 16) - 128, ((id >> 8) & 255) - 128, (id & 255) - 128);

  /// Los santuarios a menos de [radius] de [p].
  List<Shrine> near(Vector3 p, double radius) {
    final out = <Shrine>[];
    final r2 = radius * radius;
    final lx = ((p.x - radius) / cell).floor(),
        hx = ((p.x + radius) / cell).floor();
    final ly = ((p.y - radius) / cell).floor(),
        hy = ((p.y + radius) / cell).floor();
    final lz = ((p.z - radius) / cell).floor(),
        hz = ((p.z + radius) / cell).floor();
    for (var x = lx; x <= hx; x++) {
      for (var y = ly; y <= hy; y++) {
        for (var z = lz; z <= hz; z++) {
          final s = at(x, y, z);
          if (s != null && s.position.distanceToSquared(p) <= r2) out.add(s);
        }
      }
    }
    if (homeSpot case final h? when h.distanceToSquared(p) <= r2) {
      final s = at(homeCell, homeCell, homeCell);
      if (s != null) out.add(s);
    }
    return out;
  }

  Shrine? at(int x, int y, int z) {
    final id = idOf(x, y, z);
    if (x == homeCell && y == homeCell && z == homeCell) {
      return _cache.putIfAbsent(
          id, () => homeSpot == null
              ? null
              : Shrine(id: id, kind: ShrineKind.llano, position: homeSpot!));
    }
    return _cache.putIfAbsent(id, () => _build(x, y, z, id));
  }

  Shrine? _build(int x, int y, int z, int id) {
    final c = Vector3((x + 0.5) * cell, (y + 0.5) * cell, (z + 0.5) * cell);
    final r = c.length;
    if (r < seaRadius - cell || r > seaRadius + cell) return null;
    final spots = <Vector3>[], sea = <Vector3>[];
    var h = _hash(x, y, z);
    final likes = ShrineKind.values[(h >> 4) % 3];
    for (var i = 0; i < samples; i++) {
      h = _next(h);
      final ox = _unit(h) - 0.5;
      h = _next(h);
      final oy = _unit(h) - 0.5;
      h = _next(h);
      final oz = _unit(h) - 0.5;
      final dir = (c + Vector3(ox, oy, oz) * cell).normalized();
      final pos = dir * surfaceRadius(dir);
      final inCell =
          (pos.x / cell).floor() == x &&
          (pos.y / cell).floor() == y &&
          (pos.z / cell).floor() == z;
      if (inCell) spots.add(pos);
      final wet = dir * seaRadius;
      if ((wet.x / cell).floor() == x &&
          (wet.y / cell).floor() == y &&
          (wet.z / cell).floor() == z) {
        sea.add(dir);
      }
    }
    return _bestSpot(id, spots, likes, (p) {
          return (p.x / cell).floor() == x &&
              (p.y / cell).floor() == y &&
              (p.z / cell).floor() == z;
        }) ??
        _waterShrine(id, sea);
  }

  /// El lugar que más llama la atención entre [spots]; null sin tierra.
  Shrine? _bestSpot(int id, List<Vector3> spots, ShrineKind likes,
      bool Function(Vector3) inCell) {
    Vector3? best, high;
    var kind = ShrineKind.llano;
    var bestScore = -1.0;
    var seen = 0;
    for (final p in spots) {
      if (p.length < seaRadius + 2) continue;
      // El del inicio va solo: otro al lado le quita la gracia.
      if (homeSpot case final h? when h.distanceTo(p) < homeClear) continue;
      if (++seen > judged) break;
      final (k, score) = _judge(p, likes);
      if (score > bestScore) {
        bestScore = score;
        best = p;
        kind = k;
      }
      if (high == null || p.length2 > high.length2) high = p;
    }
    // Donde se prefieren cimas, se sube hasta la punta desde lo más alto.
    if (high != null && likes == ShrineKind.cima) {
      final top = _uphill(high, inCell);
      final (k, score) = _judge(top, likes);
      if (score > bestScore) {
        best = top;
        kind = k;
      }
    }
    return best == null ? null : Shrine(id: id, kind: kind, position: best);
  }

  /// Sube desde [p] a pasos cada vez más cortos, sin salir de la celda.
  Vector3 _uphill(Vector3 p, bool Function(Vector3) inCell) {
    var at = p;
    for (final step in const [60.0, 60.0, 25.0, 10.0]) {
      final (side, other) = _tangents(at.normalized());
      var top = at;
      for (var k = 0; k < 6; k++) {
        final a = k * math.pi / 3;
        final q = _onGround(
            at + (side * math.cos(a) + other * math.sin(a)) * step);
        if (q.length2 > top.length2 && inCell(q)) top = q;
      }
      at = top;
    }
    return at;
  }

  /// Qué clase de lugar es [p] y cuánto llama la atención (0..~1,5).
  (ShrineKind, double) _judge(Vector3 p, ShrineKind likes) {
    final up = p.normalized();
    final (side, other) = _tangents(up);
    final g = p.length;
    if (drowned?.call(up) ?? false) return (ShrineKind.llano, 0.0);
    double at(double a, double r) => surfaceRadius(
        (p + (side * math.cos(a) + other * math.sin(a)) * r).normalized());
    var steep = 0.0;
    for (var k = 0; k < 4; k++) {
      steep = math.max(steep, (at(k * math.pi / 2, 5) - g).abs() / 5);
    }
    // Muy inclinado, el pedestal quedaría en el aire: solo si no hay otro.
    if (steep > maxSlope) return (ShrineKind.llano, 0.01 / (1 + steep));
    var wet = 0, higher = 0;
    var rise = 0.0, drop = 0.0;
    for (var k = 0; k < 8; k++) {
      for (final r in const [nearRing, farRing]) {
        final o = at(k * math.pi / 4 + 0.2, r);
        // La superficie no baja del mar: a su nivel es agua.
        if (o <= seaRadius + 0.3) wet++;
        final d = g - math.max(o, seaRadius);
        if (d < 0) higher++;
        if (r == farRing) rise += d / 8;
        if (r == nearRing) drop = math.max(drop, d);
      }
    }
    double liked(ShrineKind k, double s) => k == likes ? s * 1.5 : s;
    final options = [
      (
        ShrineKind.cima,
        higher > 1 ? 0.0 : liked(ShrineKind.cima, (rise / 18).clamp(0.0, 1.0)),
      ),
      (
        ShrineKind.orilla,
        wet < 4 || g > seaRadius + 15
            ? 0.0
            : liked(ShrineKind.orilla, 0.12 + wet / 32),
      ),
      (
        ShrineKind.borde,
        drop < 12 ? 0.0 : liked(ShrineKind.borde, (drop / 28).clamp(0.0, 1.0)),
      ),
      (ShrineKind.llano, 0.15 - steep * 0.2),
    ]..sort((a, b) => b.$2.compareTo(a.$2));
    return options.first;
  }

  /// En la costa (celdas sin tierra alta): el primer lugar donde el fondo
  /// queda entre [minDepth] y [maxDepth] bajo el pie.
  Shrine? _waterShrine(int id, List<Vector3> dirs) {
    final floor = seabed;
    if (floor == null) return null;
    double depth(Vector3 d) => seaRadius - floor(d);
    for (final dir in dirs) {
      final d0 = depth(dir);
      if (d0 < minDepth || d0 > maxDepth) continue;
      return Shrine(
        id: id,
        kind: ShrineKind.agua,
        position: dir * floor(dir),
      );
    }
    return null;
  }

  /// Ejes del plano tangente en [up] (fijos por dirección).
  static (Vector3, Vector3) _tangents(Vector3 up) {
    final side = up.cross(Vector3(0.3, 1, 0.2)).normalized();
    return (side, up.cross(side));
  }

  Vector3 _onGround(Vector3 p) {
    final d = p.normalized();
    return d * surfaceRadius(d);
  }

  /// La pendiente más fuerte de ir de [p] al círculo de las puertas y
  /// recorrerlo, o null si toca el agua ([wet]).
  static double? ringSlope(Vector3 p, double Function(Vector3 dir) surface,
      bool Function(Vector3 dir) wet) {
    const steps = 12;
    final (side, other) = _tangents(p.normalized());
    var worst = 0.0;
    var prev = p.length;
    for (var i = 0; i <= steps; i++) {
      final a = i / steps * 2 * math.pi;
      final d = (p + (side * math.cos(a) + other * math.sin(a)) * groundRing)
          .normalized();
      if (wet(d)) return null;
      final g = surface(d);
      final from = i == 0 ? p.length : prev;
      final run = i == 0 ? groundRing : 2 * math.pi * groundRing / steps;
      worst = math.max(worst, (g - from).abs() / run);
      prev = g;
    }
    return worst;
  }

  int _hash(int x, int y, int z) {
    var h = seed * 2654435761 + x * 40503 + y * 2246822519 + z * 3266489917;
    h = (h ^ (h >> 15)) & 0x7fffffff;
    return h == 0 ? 1 : h;
  }

  static int _next(int h) => (h * 1103515245 + 12345) & 0x7fffffff;
  static double _unit(int h) => (h % 1000003) / 1000003;
}
