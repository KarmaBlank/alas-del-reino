import 'dart:math' as math;

import 'package:vector_math/vector_math.dart';

import '../../digging/domain/cavern_decor.dart';
import '../../digging/domain/dig_ops.dart';
import '../domain/night_glow.dart';
import '../domain/resource_nodes.dart';
import 'small_node_field.dart';

/// Hongos de cueva (`scenery_v2.md` §21.4): en el piso de algunas esferas
/// de las cuevas (`picar.md` §13), sin las de la boca (llega la luz).
/// Salen solo de las esferas (que salen de la semilla): iguales en todas
/// las PCs. Dart puro.
abstract final class CaveGlow {
  /// Capa de sus ids (lo chico del suelo es 31; los nenúfares, 30).
  static const level = 29;

  /// Esferas del túnel con un racimo.
  static const odds = 0.3;

  /// Esferas del túnel con una flor de cueva (`picar.md` §15.3).
  static const flowerOdds = 0.2;

  /// Los hongos de [natural] (las esferas de las cuevas cercanas, en
  /// orden), sin las de [open] ni donde [carved] (lo que se picó) ya no
  /// deja piso.
  ///
  /// Una red son ~700 esferas (`picar.md` §16): lo de cada esfera se
  /// calcula una vez ([_memo]) y lo picado se mira al final, en una
  /// rejilla. Antes se rehacía todo con cada golpe del pico.
  static List<ResourceNode> plants(List<DigOp> natural,
      {Set<DigOp> open = const {}, Iterable<DigOp> carved = const []}) {
    final fresh = [
      for (final o in natural)
        if (!_memo.containsKey(o)) o,
    ];
    if (fresh.isNotEmpty) {
      final holes = _Holes(natural);
      // La forma de cada caverna (lóbulos, cúpulas y columnas, §15.3) no
      // lleva plantas propias: sus esferas no tienen piso (o son roca).
      final shapes = <DigOp, List<DigOp>>{
        for (final h in natural)
          if (CavernDecor.isHall(h)) h: CavernDecor.shapeOf(natural, h),
      };
      final shaped = {for (final s in shapes.values) ...s};
      for (final op in fresh) {
        final out = <ResourceNode>[];
        if (!open.contains(op) && !shaped.contains(op)) {
          _of(op, holes, out, shapes);
        }
        _memo[op] = out;
      }
    }
    if (_memo.length > natural.length + 4000) {
      final keep = natural.toSet();
      _memo.removeWhere((o, _) => !keep.contains(o));
    }
    final cut = [
      for (final o in carved)
        if (o.kind == DigOpKind.dig || o.kind == DigOpKind.carve) o,
    ];
    final cutHoles = cut.isEmpty ? null : _Holes(cut);
    return [
      for (final op in natural)
        if (!open.contains(op))
          for (final p in _memo[op]!)
            if (cutHoles == null || !_inHole(p.base, null, cutHoles)) p,
    ];
  }

  /// Lo ya calculado de cada esfera de cueva (sin lo picado).
  static final Map<DigOp, List<ResourceNode>> _memo = {};

  /// Las plantas de la esfera [op] (sin las de la forma de una caverna).
  static void _of(DigOp op, _Holes holes, List<ResourceNode> out,
      Map<DigOp, List<DigOp>> shapes) {
    _flowers(op, holes, out, shapes[op] ?? const []);
    if (CavernDecor.isHall(op)) _hallMushrooms(op, holes, out);
    final c = op.center;
    final rng = math.Random(_hash(c));
    if (rng.nextDouble() >= odds) return;
    final up = c.normalized();
    // Algo corrido del fondo, sobre el piso curvo de la esfera.
    final helper = up.y.abs() < 0.9 ? Vector3(0, 1, 0) : Vector3(1, 0, 0);
    final e1 = up.cross(helper)..normalize();
    final e2 = up.cross(e1)..normalize();
    final a = rng.nextDouble() * 2 * math.pi;
    final d = op.radius * 0.35 * rng.nextDouble();
    final side = e1 * (math.cos(a) * d) + e2 * (math.sin(a) * d);
    // La caverna es un elipsoide aplanado (§15.3): su piso, más arriba.
    final down = op.drop(d);
    final floor = c + side - up * (down * 0.98);
    // Piso de verdad: no dentro del hueco de otra esfera.
    if (_inHole(floor, op, holes)) return;
    final (face, u, v) = SmallNodeField.faceOf(up);
    const cells = 1 << 19;
    final i = ((u + 1) / 2 * cells).floor(), j = ((v + 1) / 2 * cells).floor();
    out.add(ResourceNode(
      id: NodeIds.pack(face, level, i, j, 0, NodeKind.glowPlant.index),
      kind: NodeKind.glowPlant,
      base: floor,
      // Parado sobre el piso de la esfera (hacia su centro).
      up: (c - floor)..normalize(),
      species: GlowSpecies.caveMushroom.index,
      height: 0.2,
      scale: 0.9 + 0.5 * rng.nextDouble(),
    ));
  }

  /// Las flores de cueva de [op] (§15.3): las de la sala, alrededor de
  /// la poza; en el túnel, una en 1 de cada 5 esferas.
  static void _flowers(DigOp op, _Holes holes, List<ResourceNode> out,
      List<DigOp> shape) {
    final c = op.center;
    final List<({Vector3 at, Vector3 up})> spots;
    if (CavernDecor.isHall(op)) {
      spots = CavernDecor.of(op, shape: shape).flowers;
    } else {
      final rng = math.Random(_hash(c) ^ 0x5F3759DF);
      if (rng.nextDouble() >= flowerOdds) return;
      final up = c.normalized();
      final (e1, e2) = CavernDecor.axes(up);
      final a = rng.nextDouble() * 2 * math.pi;
      final d = op.radius * 0.5 * rng.nextDouble();
      final down = op.drop(d);
      final at = c + (e1 * math.cos(a) + e2 * math.sin(a)) * d -
          up * (down * 0.98);
      spots = [(at: at, up: (c - at)..normalize())];
    }
    for (final (k, s) in spots.indexed) {
      if (_inHole(s.at, op, holes)) continue;
      final (face, u, v) = SmallNodeField.faceOf(s.at.normalized());
      const cells = 1 << 19;
      final i = ((u + 1) / 2 * cells).floor(), j = ((v + 1) / 2 * cells).floor();
      out.add(ResourceNode(
        id: NodeIds.pack(face, level, i, j, 1 + k % 7, NodeKind.glowPlant.index),
        kind: NodeKind.glowPlant,
        base: s.at,
        up: s.up,
        species: GlowSpecies.caveFlower.index,
        height: 0.26,
        scale: 0.9 + 0.4 * ((i + j) % 5) / 4,
      ));
    }
  }

  /// Racimos de hongos en el piso de la caverna [hall] (`picar.md` §16):
  /// 3–5, de 3 hongos juntos (una luz cada racimo, `GlowLights`), entre
  /// 0,3 y 0,75 del ancho, sin los que caen en un lóbulo o en la poza.
  static const hallClusters = 3, hallClustersMore = 3, perCluster = 3;

  static void _hallMushrooms(DigOp hall, _Holes holes, List<ResourceNode> out) {
    final c = hall.center;
    final up = c.normalized();
    final (e1, e2) = CavernDecor.axes(up);
    final rng = math.Random(_hash(c) ^ 0x6A09E667);
    final pool = CavernDecor.of(hall).pool;
    final n = hallClusters + rng.nextInt(hallClustersMore);
    for (var k = 0; k < n; k++) {
      final a = (k + 0.4 * rng.nextDouble()) * 2 * math.pi / n;
      final rho = hall.radius * (0.3 + 0.45 * rng.nextDouble());
      for (var m = 0; m < perCluster; m++) {
        final b = a + (rng.nextDouble() - 0.5) * 0.5 / math.max(1.0, rho);
        final d = rho + (rng.nextDouble() - 0.5) * 0.5;
        final side = e1 * (math.cos(b) * d) + e2 * (math.sin(b) * d);
        final floor = c + side - up * (hall.drop(d) * 0.98);
        if (pool != null &&
            (floor - pool.center).length < pool.radius * 1.05) {
          continue;
        }
        if (_inHole(floor, hall, holes)) continue;
        final (face, u, v) = SmallNodeField.faceOf(floor.normalized());
        const cells = 1 << 19;
        final i = ((u + 1) / 2 * cells).floor(),
            j = ((v + 1) / 2 * cells).floor();
        out.add(ResourceNode(
          id: NodeIds.pack(face, level, i, j, 0, NodeKind.glowPlant.index),
          kind: NodeKind.glowPlant,
          base: floor,
          up: (c - floor)..normalize(),
          species: GlowSpecies.caveMushroom.index,
          height: 0.2,
          scale: 0.9 + 0.6 * rng.nextDouble(),
        ));
      }
    }
  }

  static bool _inHole(Vector3 p, DigOp? own, _Holes holes) {
    for (final h in holes.near(p)) {
      if (identical(h, own)) continue;
      if (h.radius <= 0.08) continue;
      if (h.carveDistance(p.x, p.y, p.z) < -0.08) return true;
    }
    return false;
  }

  /// Semilla de una esfera: su centro a 1 cm (no depende del orden).
  static int _hash(Vector3 c) {
    var h = 0x2545F491;
    for (final x in [c.x, c.y, c.z]) {
      h = (h * 31 + (x * 100).round()) & 0x3FFFFFFF;
    }
    return h;
  }
}

/// Los huecos (esferas picadas) en una rejilla de [cell] u: [near] da los
/// que pueden contener un punto.
class _Holes {
  _Holes(List<DigOp> ops) {
    for (final o in ops) {
      final r = o.radius;
      final x0 = ((o.x - r) / cell).floor(), x1 = ((o.x + r) / cell).floor();
      final y0 = ((o.y - r) / cell).floor(), y1 = ((o.y + r) / cell).floor();
      final z0 = ((o.z - r) / cell).floor(), z1 = ((o.z + r) / cell).floor();
      for (var x = x0; x <= x1; x++) {
        for (var y = y0; y <= y1; y++) {
          for (var z = z0; z <= z1; z++) {
            (_cells[_key(x, y, z)] ??= []).add(o);
          }
        }
      }
    }
  }

  static const cell = 4.0;
  final Map<int, List<DigOp>> _cells = {};

  static int _key(int x, int y, int z) =>
      ((x & 0x1FFFFF) << 42) | ((y & 0x1FFFFF) << 21) | (z & 0x1FFFFF);

  List<DigOp> near(Vector3 p) =>
      _cells[_key((p.x / cell).floor(), (p.y / cell).floor(),
              (p.z / cell).floor())] ??
      const [];
}
