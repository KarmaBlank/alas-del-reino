import 'dart:math' as math;

import 'package:vector_math/vector_math.dart';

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
    for (final op in natural) {
      if (open.contains(op)) continue;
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
