import 'dart:typed_data';

import 'package:vector_math/vector_math.dart';

import '../../building/data/obra_mesh.dart';
import '../../building/data/piece_records.dart';
import '../../building/domain/build_state.dart';
import '../../building/domain/pieces.dart';
import '../../scenery/data/mesh_arrays.dart';
import '../domain/colossus_town.dart';

/// Las mallas del campamento del lomo: lo sólido y los faroles (que de
/// noche brillan).
typedef ColossusTownMeshes = ({List<MeshArrays> solid, List<MeshArrays> lamps});

/// El campamento del lomo (`colosales.md` §10.4) en pocas mallas, en el
/// marco del cuerpo con el **centro de la plaza en el origen** (y = 0 al
/// ras del piso), y lo que choca de él. La malla se arma en un isolate.
abstract final class ColossusTownMesh {
  static BuildBase get _base =>
      BuildBase(-1, Vector3.zero(), Vector3(0, 1, 0), '',
          east: Vector3(1, 0, 0));

  static List<PieceRecord> get _pieces => [
        for (final (i, p) in ColossusTown.camp.indexed)
          PieceRecord(
              id: i,
              base: -1,
              type: p.type,
              x: p.x,
              z: p.z,
              h: p.h,
              yaw: p.yaw,
              author: '',
              born: 0),
      ];

  static ColossusTownMeshes build() {
    final base = _base;
    List<MeshArrays> group(bool lamps) => [
          for (final c in ObraMeshes.fuse([
            for (final p in _pieces)
              if ((p.def.use == PieceUse.lantern) == lamps)
                FusePart(p.type, p.mask,
                    Float32List.fromList(PieceRecords.matrix(base, p).storage)),
          ]).near)
            _opaque(c.mesh),
        ];
    return (solid: group(false), lamps: group(true));
  }

  /// El alfa del color es una marca para `scenery.fmat`: aquí no va.
  static MeshArrays _opaque(MeshArrays m) {
    final c = Float32List.fromList(m.colors);
    for (var i = 3; i < c.length; i += 4) {
      c[i] = 1;
    }
    return MeshArrays(m.positions, m.normals, c, m.uvs, m.indices);
  }

  /// Lo que choca, pieza por pieza, con los vanos de las puertas libres
  /// (las del campamento no llevan hoja).
  static final Float32List solids = () {
    final ps = _pieces;
    return PieceRecords.solids(_base, ps,
        open: {for (final p in ps) if (p.def.use == PieceUse.door) p.id},
        groundAt: (x, z) => 0);
  }();
}
