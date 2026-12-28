import 'dart:math' as math;

import 'package:vector_math/vector_math.dart';

import '../../planet/domain/terrain_sampler.dart';

/// Cómo se despierta un santuario (`coop_loop.md` §4.1, 2026-12-07).
enum ShrineKind {
  /// Tres aros de luz flotando: se pasan volando.
  vuelo,

  /// Tres puertas de luz en el suelo, en un círculo transitable: se pasan
  /// a pie o en montura terrestre.
  tierra,

  /// Tres aros de agua a flor del mar, en la costa: se pasan nadando (por
  /// arriba) o buceando (por abajo), a nado o en montura acuática.
  agua,
}

/// Un aro o una puerta de un santuario: un anillo de [radius] u con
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

/// Un santuario dormido (`coop_loop.md` §4): uno por región, con sus
/// tres aros (de vuelo) o puertas (de tierra) alrededor.
class Shrine {
  const Shrine({
    required this.id,
    required this.kind,
    required this.position,
    required this.gates,
  });

  final int id;
  final ShrineKind kind;

  /// El pie del pedestal, en el suelo.
  final Vector3 position;
  final List<ShrineGate> gates;

  /// El suelo bajo cada aro (compatibilidad: «faroles»).
  List<Vector3> get lanterns => [for (final g in gates) g.ground ?? g.center];

  /// Tiempo para pasar por todos (s): volando se da la vuelta rápido; a
  /// pie hay que correr el círculo.
  double get window => switch (kind) {
    ShrineKind.vuelo => 8,
    ShrineKind.tierra => 24,
    ShrineKind.agua => 32,
  };

  /// Holgura al cruzar (u): volando se perdona más.
  double get slack => switch (kind) {
    ShrineKind.vuelo => 1,
    ShrineKind.tierra => 0.6,
    ShrineKind.agua => 0.8,
  };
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

/// Los santuarios del planeta, por semilla. El mundo se parte en cubos de
/// [cell] u (≈1,5 km); en cada cubo que corta la superficie hay uno:
///
/// - **de vuelo**: en el punto más alto de [samples] lugares (no bajo el
///   agua), con 3 aros flotando en un anillo de [lanternRing] u;
/// - **de tierra** (la mitad de las celdas por semilla, y todas las de
///   cerca del inicio, para despertar el primero sin ave): en el lugar
///   más llano, con 3 puertas en el suelo en un círculo de [groundRing]
///   u que se puede recorrer caminando. Si la celda no tiene un lugar así,
///   queda de vuelo.
class ShrineField {
  ShrineField({
    required this.seed,
    required this.seaRadius,
    required this.surfaceRadius,
    this.cell = 1500,
    this.samples = 14,
    this.lanternCount = 3,
    this.lanternRing = 24,
    this.seabed,
    this.homeSpot,
    Vector3? home,
  }) : home = (home ?? TerrainSampler.startDirection).normalized();

  /// El fondo del mar (`FlightWorld.floorRadius`): con él hay santuarios
  /// de agua en la costa; sin él, no.
  final double Function(Vector3 unitDirection)? seabed;

  /// El pie del santuario del inicio (`HomeShrine.of`), o null: uno más,
  /// fuera de las celdas, con una celda que el planeta no usa.
  final Vector3? homeSpot;
  static const homeCell = 127;

  final int seed;
  final double seaRadius;
  final double Function(Vector3 unitDirection) surfaceRadius;
  final double cell;
  final int samples, lanternCount;

  /// A qué distancia del santuario van los aros de vuelo.
  final double lanternRing;

  /// Dónde se empieza: los santuarios de cerca son de tierra.
  final Vector3 home;

  /// Aros de vuelo: radio y cuánto flotan sobre el suelo más alto bajo
  /// ellos.
  static const ringRadius = 4.0, ringLift = 10.5;

  /// Puertas de tierra: radio, círculo y cuánto se hunden en el suelo.
  static const gateRadius = 2.5, groundRing = 14.0, gateSink = 0.4;

  /// Pendiente máxima del círculo de tierra (alto por u recorrida).
  static const maxSlope = 0.45;

  /// Aros de agua: radio, círculo y cuánto se hunde el centro bajo el
  /// mar; el fondo debe quedar entre [minDepth] y [maxDepth] (la costa,
  /// no el mar abierto).
  static const waterRadius = 3.0, waterRing = 12.0, waterSink = 0.8;
  static const minDepth = 6.0, maxDepth = 60.0;

  /// Celdas a menos de esto (× [cell]) del inicio son de tierra.
  static const homeCells = 1.6;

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
          id, () => homeSpot == null ? null : _groundAt(id, homeSpot!));
    }
    return _cache.putIfAbsent(id, () => _build(x, y, z, id));
  }

  /// Si la celda (x, y, z) quiere un santuario de tierra.
  bool wantsGround(int x, int y, int z) {
    final c = Vector3((x + 0.5) * cell, (y + 0.5) * cell, (z + 0.5) * cell);
    if (c.distanceTo(home * seaRadius) < homeCells * cell) return true;
    return (_hash(x, y, z) >> 4) % 2 == 0;
  }

  Shrine? _build(int x, int y, int z, int id) {
    final c = Vector3((x + 0.5) * cell, (y + 0.5) * cell, (z + 0.5) * cell);
    final r = c.length;
    if (r < seaRadius - cell || r > seaRadius + cell) return null;
    final spots = <Vector3>[], sea = <Vector3>[];
    var h = _hash(x, y, z);
    final ground = wantsGround(x, y, z);
    // Para la de tierra se prueban más lugares (buscar llano cuesta más).
    final n = ground ? samples * 3 : samples;
    for (var i = 0; i < n; i++) {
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
    if (ground) {
      final s = _groundShrine(id, spots);
      if (s != null) return s;
    }
    return _flightShrine(id, spots.take(samples)) ?? _waterShrine(id, sea);
  }

  /// En la costa (celdas sin tierra alta): el primer lugar donde el fondo
  /// queda entre [minDepth] y [maxDepth] bajo el pie y bajo los 3 aros.
  Shrine? _waterShrine(int id, List<Vector3> dirs) {
    final floor = seabed;
    if (floor == null) return null;
    double depth(Vector3 d) => seaRadius - floor(d);
    for (final dir in dirs) {
      final d0 = depth(dir);
      if (d0 < minDepth || d0 > maxDepth) continue;
      final up = dir;
      final (side, other) = _tangents(up);
      final gates = <ShrineGate>[];
      for (var k = 0; k < lanternCount; k++) {
        final a = k / lanternCount * 2 * math.pi + 0.4;
        final radial = side * math.cos(a) + other * math.sin(a);
        final g = (up * seaRadius + radial * waterRing).normalized();
        // Que el fondo quede bajo todo el aro (+1 u).
        if (depth(g) < waterRadius + waterSink + 1) break;
        final center = g * (seaRadius - waterSink);
        final axis = g.cross(radial)..normalize();
        gates.add(ShrineGate(center, axis, waterRadius));
      }
      if (gates.length < lanternCount) continue;
      return Shrine(
        id: id,
        kind: ShrineKind.agua,
        position: dir * floor(dir),
        gates: gates,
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

  Shrine? _flightShrine(int id, Iterable<Vector3> spots) {
    Vector3? best;
    var bestH = seaRadius + 6; // nunca en el agua ni en la playa
    for (final p in spots) {
      final g = p.length;
      if (g > bestH) {
        bestH = g;
        best = p;
      }
    }
    if (best == null) return null;
    final up = best.normalized();
    final (side, other) = _tangents(up);
    final gates = <ShrineGate>[];
    for (var k = 0; k < lanternCount; k++) {
      final a = k / lanternCount * 2 * math.pi + 0.4;
      final radial = side * math.cos(a) + other * math.sin(a);
      final dir = (best + radial * lanternRing).normalized();
      final floor = dir * surfaceRadius(dir).clamp(seaRadius, double.infinity);
      // El aro abarca ±radio hacia afuera y hacia adentro: flota sobre lo
      // más alto de debajo (en una ladera no se mete en el cerro).
      var top = floor.length;
      for (final o in [-ringRadius, ringRadius]) {
        final d = (floor + radial * o).normalized();
        top = math.max(top, surfaceRadius(d));
      }
      final center = dir * (top + ringLift);
      // De canto hacia el santuario: se cruza dando la vuelta.
      final axis = dir.cross(radial)..normalize();
      gates.add(ShrineGate(center, axis, ringRadius, ground: floor));
    }
    return Shrine(id: id, kind: ShrineKind.vuelo, position: best, gates: gates);
  }

  /// El lugar más llano donde el círculo de [groundRing] u es todo tierra
  /// firme y caminable; null si no hay.
  Shrine? _groundShrine(int id, List<Vector3> spots) {
    Vector3? best;
    var bestSlope = maxSlope;
    for (final p in spots) {
      if (p.length < seaRadius + 3) continue;
      final worst = ringSlope(p, surfaceRadius,
          (d) => surfaceRadius(d) < seaRadius + 2);
      if (worst != null && worst < bestSlope) {
        bestSlope = worst;
        best = p;
      }
    }
    return best == null ? null : _groundAt(id, best);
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

  Shrine _groundAt(int id, Vector3 best) {
    final up = best.normalized();
    final (side, other) = _tangents(up);
    final gates = <ShrineGate>[];
    for (var k = 0; k < lanternCount; k++) {
      final a = k / lanternCount * 2 * math.pi + 0.4;
      final radial = side * math.cos(a) + other * math.sin(a);
      final floor = _onGround(best + radial * groundRing);
      final dir = floor.normalized();
      // De pie en el suelo, de frente al camino del círculo.
      final axis = dir.cross(radial)..normalize();
      final center = floor + dir * (gateRadius - gateSink);
      gates.add(ShrineGate(center, axis, gateRadius, ground: floor));
    }
    return Shrine(
      id: id,
      kind: ShrineKind.tierra,
      position: best,
      gates: gates,
    );
  }

  int _hash(int x, int y, int z) {
    var h = seed * 2654435761 + x * 40503 + y * 2246822519 + z * 3266489917;
    h = (h ^ (h >> 15)) & 0x7fffffff;
    return h == 0 ? 1 : h;
  }

  static int _next(int h) => (h * 1103515245 + 12345) & 0x7fffffff;
  static double _unit(int h) => (h % 1000003) / 1000003;
}

/// Las reglas de despertar (`coop_loop.md` §4, faroles): hay que encender
/// todos casi al mismo tiempo. Cada farol queda prendido [window] s y se
/// apaga si no se completan.
class LanternRules {
  LanternRules(this.count, {this.window = 5});

  final int count;
  final double window;
  final Map<int, double> _litAt = {};

  /// Enciende el farol [index] en [time]. Devuelve true si con este se
  /// despierta el santuario.
  bool light(int index, double time) {
    _litAt[index] = time;
    return awake(time);
  }

  bool isLit(int index, double time) {
    final t = _litAt[index];
    return t != null && time - t <= window;
  }

  bool awake(double time) {
    for (var i = 0; i < count; i++) {
      if (!isLit(i, time)) return false;
    }
    return true;
  }

  /// Cuánto le queda prendido a un farol (0..1).
  double remaining(int index, double time) {
    final t = _litAt[index];
    if (t == null) return 0;
    return (1 - (time - t) / window).clamp(0.0, 1.0);
  }
}
