import 'dart:math' as math;
import 'dart:typed_data';

import '../../villages/data/village_mesh_builder.dart';
import '../domain/colossus_kinds.dart';
import '../domain/colossus_town.dart';

/// Las mallas del pueblo del lomo (`colosales.md` §10.2), en el marco del
/// cuerpo con el **centro de la plaza en el origen** (y = 0 al ras del
/// piso). Corre en un isolate.
abstract final class ColossusTownMesh {
  /// El planeta donde se arma la aldea antes de pasarla a la plaza.
  static const planetRadius = 12500.0;

  /// Lo sólido y las ventanas del pueblo de [kind] en el mundo [seed]
  /// (null si no tiene plaza).
  static VillageMeshes? build(ColossusKind kind, int seed) {
    final town = ColossusTown.of(kind, seed);
    if (town == null) return null;
    final m = VillageMeshBuilder(planetRadius).build(town.village);
    return VillageMeshes(
      _toPlaza(m.solid, town.deck),
      _toPlaza(m.windows, town.deck),
    );
  }

  /// Cada vértice del planeta al plano de la plaza: proyección gnomónica
  /// desde el centro (x = R·px/py, z = R·pz/py) y alto = |p| − R, menos
  /// el alto de la plaza. Las normales casi no giran (< 0,001 rad).
  static VillageMesh _toPlaza(VillageMesh m, double deck) {
    final p = m.positions;
    final out = Float32List(p.length);
    const r = planetRadius;
    for (var i = 0; i < p.length; i += 3) {
      final x = p[i].toDouble(), y = p[i + 1].toDouble();
      final z = p[i + 2].toDouble();
      out[i] = r * x / y;
      out[i + 1] = math.sqrt(x * x + y * y + z * z) - r - deck;
      out[i + 2] = r * z / y;
    }
    return VillageMesh(
      positions: out,
      normals: m.normals,
      colors: m.colors,
      uvs: m.uvs,
      indices: m.indices,
    );
  }
}
