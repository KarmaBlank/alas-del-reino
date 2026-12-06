import 'package:vector_math/vector_math.dart';

import '../../flight/domain/flight_world.dart';
import '../domain/body/verlet_chain.dart';
import '../domain/creature_family.dart';
import '../domain/creature_world.dart';

/// Adaptador (`criaturas.md` §4.7): responde a las criaturas con las
/// mismas preguntas que ya hace el vuelo (`FlightWorld`). Cuando la fase 4
/// traiga regiones y biomas, [habitatAt] los usa; hoy decide por altura.
class FlightCreatureWorld implements CreatureWorld {
  FlightCreatureWorld(this.world);

  final FlightWorld world;

  /// Hondura máxima del mar con arrecife (u) y de una bahía.
  static const reefDepth = 25.0;
  static const bayDepth = 6.0;

  /// Altura sobre el mar desde la que empiezan los picos (u).
  static const peaksAbove = 140.0;

  @override
  Vector3 groundPoint(Vector3 p) {
    final d = p.normalized();
    return d * world.floorRadius(d);
  }

  @override
  LocalGround localGround(Vector3 p) {
    final d = p.normalized();
    final c = d * world.floorRadius(d);
    // Normal por diferencias, con dos puntos a 0,6 u.
    var t = d.cross(Vector3(0, 1, 0));
    if (t.length2 < 1e-6) t = d.cross(Vector3(1, 0, 0));
    t.normalize();
    final b = d.cross(t)..normalize();
    Vector3 at(Vector3 off) {
      final q = (c + off).normalized();
      return q * world.floorRadius(q);
    }

    final pa = at(t * 0.6), pb = at(b * 0.6);
    var n = (pa - c).cross(pb - c);
    if (n.dot(d) < 0) n = -n;
    if (n.length2 < 1e-12) n = d.clone();
    n.normalize();
    // Si la pendiente es muy fuerte, se mezcla con la radial: el plano
    // local nunca deja a una criatura parada de costado.
    if (n.dot(d) < 0.5) n = (n + d)..normalize();
    final water = world.isWater(d)
        ? (world.surfaceRadius(d) - world.floorRadius(d)).clamp(0.0, 1e4)
        : 0.0;
    return LocalGround(point: c, normal: n, waterHeight: water.toDouble());
  }

  @override
  Habitat? habitatAt(Vector3 p) {
    final d = p.normalized();
    final floor = world.floorRadius(d);
    final sea = world.seaRadius;
    if (world.isWater(d)) {
      final depth = sea - floor;
      if (depth <= bayDepth) return Habitat.bay;
      if (depth <= reefDepth) return Habitat.shallowSea;
      return null;
    }
    final h = floor - sea;
    if (h > peaksAbove) return Habitat.peaks;
    if (h > 1.5) return Habitat.forest;
    return null;
  }
}
