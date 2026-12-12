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
  static List<ResourceNode> plants(List<DigOp> natural,
      {Set<DigOp> open = const {}, Iterable<DigOp> carved = const []}) {
    final holes = [
      ...natural,
      for (final o in carved)
        if (o.kind == DigOpKind.dig || o.kind == DigOpKind.carve) o,
    ];
    final out = <ResourceNode>[];
    // La forma de cada caverna (lóbulos, cúpulas y columnas, §15.3) no
    // lleva plantas propias: sus esferas no tienen piso (o son roca).
    final shapes = <DigOp, List<DigOp>>{
      for (final h in natural)
        if (CavernDecor.isHall(h)) h: CavernDecor.shapeOf(natural, h),
    };
    final shaped = {for (final s in shapes.values) ...s};
    for (final op in natural) {
      if (open.contains(op) || shaped.contains(op)) continue;
      _flowers(op, holes, out, shapes[op] ?? const []);
      final c = op.center;
      final rng = math.Random(_hash(c));
      if (rng.nextDouble() >= odds) continue;
      final up = c.normalized();
      // Algo corrido del fondo, sobre el piso curvo de la esfera.
      final helper = up.y.abs() < 0.9 ? Vector3(0, 1, 0) : Vector3(1, 0, 0);
      final e1 = up.cross(helper)..normalize();
      final e2 = up.cross(e1)..normalize();
      final a = rng.nextDouble() * 2 * math.pi;
      final d = op.radius * 0.35 * rng.nextDouble();
      final side = e1 * (math.cos(a) * d) + e2 * (math.sin(a) * d);
      final down = math.sqrt(op.radius * op.radius - d * d);
      final floor = c + side - up * (down * 0.98);
      // Piso de verdad: no dentro del hueco de otra esfera.
      if (_inHole(floor, op, holes)) continue;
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
    return out;
  }

  /// Las flores de cueva de [op] (§15.3): las de la sala, alrededor de
  /// la poza; en el túnel, una en 1 de cada 5 esferas.
  static void _flowers(DigOp op, List<DigOp> holes, List<ResourceNode> out,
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
      final down = math.sqrt(op.radius * op.radius - d * d);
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

  static bool _inHole(Vector3 p, DigOp own, List<DigOp> holes) {
    for (final h in holes) {
      if (identical(h, own)) continue;
      final r = h.radius - 0.08;
      if (r <= 0) continue;
      if (p.distanceToSquared(h.center) < r * r) return true;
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
