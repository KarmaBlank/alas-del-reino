import 'dart:math' as math;
import 'dart:typed_data';

import 'package:vector_math/vector_math.dart';

import '../../building/data/obra_mesh.dart';
import '../../building/data/piece_meshes.dart';
import '../../building/data/piece_records.dart';
import '../../building/domain/build_state.dart';
import '../../building/domain/pieces.dart';
import '../../building/domain/walk_surfaces.dart';
import '../../scenery/data/scenery_records.dart';
import '../domain/folk_house.dart';
import '../domain/village.dart';

/// Una puerta de una casa de aldea: su pieza, su umbral en el mundo y
/// cuánto está abierta.
class FolkDoor {
  FolkDoor(this.piece, this.at);
  final PieceRecord piece;
  final Vector3 at;

  /// Cuánto está abierta la hoja (0..1) y si el viajero choca con ella.
  double open = 0;
  bool solidOpen = false;
}

/// Un plano de piezas de una aldea, listo para dibujar, chocar y pisar
/// (`aldeas_y_liga.md` §16.4, §16.7). Sin motor gráfico.
class FolkBuilt {
  FolkBuilt(this.village, this.index, this.plan, double planetRadius)
      : base = _baseOf(village, plan, planetRadius) {
    pieces = [
      for (final (i, p) in plan.pieces.indexed)
        PieceRecord(
          id: i + 1,
          base: -1,
          type: p.type,
          x: p.x,
          z: p.z,
          h: p.h,
          yaw: p.yaw,
          author: '',
          born: 0,
        ),
    ];
    final hs = plan.house;
    walk = WalkSurfaces([
      for (final p in pieces)
        if (p.def.walk != WalkShape.none && !p.def.isPath)
          (id: p.id, x: p.x, z: p.z, h: p.h, yaw: p.yaw, shape: p.def.walk),
    ]);
    doors = [
      if (hs != null && !hs.bare)
        for (final i in [hs.door, ...hs.otherDoors])
          FolkDoor(pieces[i],
              base.frame.toWorld(pieces[i].x, pieces[i].z, pieces[i].h + 0.2)),
    ];
    if (hs?.grand != null) {
      const c = FolkHouses.c;
      for (final p in pieces) {
        if (p.def.snap == Snap.cell && p.h < 0.06) {
          _ground.add(((p.x / c * 2).round(), (p.z / c * 2).round()));
        }
      }
    }
    var reach = 0.0;
    for (final p in pieces) {
      reach = math.max(reach, math.sqrt(p.x * p.x + p.z * p.z));
    }
    this.reach = reach + 1;
  }

  static BuildBase _baseOf(Village v, FolkPlan p, double planetRadius) {
    final f = p.frame(v, planetRadius);
    return BuildBase(-1, f.center, f.up, '', east: f.east);
  }

  final Village village;

  /// Su lugar en `Village.plans`.
  final int index;
  final FolkPlan plan;

  /// La base de mentira con el marco del plano (para `PieceRecords`).
  final BuildBase base;
  late final List<PieceRecord> pieces;

  /// Sus puertas (la principal, primera; ninguna si no es casa).
  late final List<FolkDoor> doors;

  /// Casa con carácter (§17): el centro de cada celda que tapa a ras del
  /// suelo, en medias celdas.
  final Set<(int, int)> _ground = {};
  late final WalkSurfaces walk;

  /// Radio que envuelve todas sus piezas (u).
  late final double reach;

  FolkHouse? get house => plan.house;

  /// Lo que choca (§16.4), con cada hoja abierta o cerrada.
  Float32List solids(double Function(double x, double z) groundAt) =>
      PieceRecords.solids(base, pieces,
          open: {for (final d in doors) if (d.solidOpen) d.piece.id},
          groundAt: groundAt);

  /// Registros de todas las piezas (menos la hoja) y el lecho, con el
  /// fundido de salida [fadeStart]..[fadeEnd] y el farol aclarado si
  /// [lit] (§16.5). [tone]: tinte parejo de la casa (que no salgan todas
  /// iguales).
  ///
  /// Con [fused], solo lo que no va en la malla unida de la casa
  /// ([fuses]): los faroles y el lecho.
  ({Float32List records, int count}) records({
    required double fadeStart,
    required double fadeEnd,
    required bool lit,
    double tone = 1,
    bool fused = false,
  }) {
    final hs = plan.house;
    final n = pieces.length + (hs == null || hs.bare ? 0 : 1);
    final out = Float32List(n * recordStride);
    var k = 0;
    void add(Float32List r) {
      r[17] = fadeStart;
      r[18] = fadeEnd;
      out.setAll(k * recordStride, r);
      k++;
    }

    for (final p in pieces) {
      if (fused && fuses(p)) continue;
      final r = PieceRecords.pieceRecord(base, p);
      if (covered(p)) r[23] = 0;
      final glow = p.def.use == PieceUse.lantern && lit;
      final t = glow ? 1.5 : tone;
      r[20] = t;
      r[21] = t;
      r[22] = t;
      add(r);
    }
    if (hs != null && !hs.bare) add(bedRecord(base, hs));
    return (records: out, count: k);
  }

  /// Si [p] va en la malla unida de la casa (`construccion_v3.md` §10):
  /// todo menos los faroles (cambian de luz de noche).
  static bool fuses(PieceRecord p) => p.def.use != PieceUse.lantern;

  /// Si un techo o un piso alto tapa a [p]: ahí no crece musgo.
  bool covered(PieceRecord p) {
    if (p.def.snap != Snap.cell) return false;
    final top = walk.floorAt(p.x, p.z, double.infinity);
    return top != null && top > p.h + 0.3;
  }

  /// Las piezas de la malla unida, en el marco de la casa, con el tono
  /// [tone] horneado.
  List<FusePart> fuseParts({double tone = 1}) {
    final local = BuildBase(-1, Vector3.zero(), Vector3(0, 1, 0), '',
        east: Vector3(1, 0, 0));
    return [
      for (final p in pieces)
        if (fuses(p))
          FusePart(p.type, p.mask,
              Float32List.fromList(PieceRecords.matrix(local, p).storage),
              tint: tone, covered: covered(p)),
    ];
  }

  /// El marco de la casa (local → mundo) para la malla unida.
  Matrix4 get frameMatrix {
    final f = base.frame;
    return Matrix4.columns(
      Vector4(f.east.x, f.east.y, f.east.z, 0),
      Vector4(f.up.x, f.up.y, f.up.z, 0),
      Vector4(f.north.x, f.north.y, f.north.z, 0),
      Vector4(f.center.x, f.center.y, f.center.z, 1),
    );
  }

  /// Las hojas de las puertas, giradas según lo abiertas que están (§16.3).
  Float32List leafRecords(
      {required double fadeStart, required double fadeEnd}) {
    final out = Float32List(doors.length * recordStride);
    for (final (i, d) in doors.indexed) {
      out.setAll(i * recordStride, _leaf(d, fadeStart, fadeEnd));
    }
    return out;
  }

  Float32List _leaf(FolkDoor door, double fadeStart, double fadeEnd) {
    final d = door.piece, open = door.open;
    final ease = open * open * (3 - 2 * open);
    final m = PieceRecords.matrix(base, d, scale: d.def.scale)
      ..multiply(PieceMeshes.leafPoseAt(d.type, ease * PieceMeshes.leafOpen));
    final r = PieceRecords.record(m, PieceRecords.leafPrototype(d.type),
        height: d.def.height);
    r[17] = fadeStart;
    r[18] = fadeEnd;
    return r;
  }

  /// El prototipo del lecho: después de las hojas de puerta.
  static int get bedPrototype =>
      PieceRecords.leafPrototype(PieceRecords.leafIds.last) + 1;

  /// El lecho de paja del campamento, agrandado (§16.1).
  static Float32List bedRecord(BuildBase b, FolkHouse hs) {
    final f = b.frame;
    final at = f.toWorld(hs.bed.x, hs.bed.z, hs.bed.h);
    final x = f.direction(hs.bed.yaw);
    final up = f.up;
    final z = x.cross(up)..normalize();
    const s = FolkHouses.bedScale;
    final m = Matrix4.columns(
      Vector4(x.x * s, x.y * s, x.z * s, 0),
      Vector4(up.x * s, up.y * s, up.z * s, 0),
      Vector4(z.x * s, z.y * s, z.z * s, 0),
      Vector4(at.x, at.y, at.z, 1),
    );
    return PieceRecords.record(m, bedPrototype, height: 0.1);
  }

  /// Los faroles del plano en el mundo (para la luz de verdad, §16.5).
  late final List<Vector3> lampsWorld = [
        for (final p in pieces)
          if (p.def.use == PieceUse.lantern)
            base.frame.toWorld(p.x, p.z, p.h + p.def.height * 0.8),
      ];

  /// Si [p] (mundo) cae en el techo de la casa: entre el alto de pared y
  /// la cumbrera, sobre la huella (§16.4, la cámara no lo atraviesa).
  bool inRoof(Vector3 p) {
    final hs = plan.house;
    if (hs == null) return false;
    final l = base.frame.toLocal(p);
    if (hs.grand != null) {
      final roof = walk.roofSpan(l.x, l.z);
      return roof != null && l.h > roof.under && l.h < roof.top + 0.05;
    }
    if (l.h < hs.wallTop - 0.04 || l.h > hs.wallTop + FolkHouses.roofRise) {
      return false;
    }
    return l.x.abs() < hs.halfWidth + 0.1 && l.z.abs() < hs.halfDepth + 0.15;
  }

  /// El radio de lo más alto del techo sobre la columna [dir] (una
  /// dirección desde el centro del planeta), o null si la columna no pasa
  /// por la huella de la casa: bajo eso no llueve (`clima.md` §10.11). Se
  /// toma la cumbrera en toda la huella (de afuera solo se pierden unas
  /// gotas justo encima del faldón).
  double? roofTop(Vector3 dir) {
    final hs = plan.house;
    if (hs == null) return null;
    final l = base.frame.toLocal(dir * base.center.length);
    if (hs.grand != null) {
      final top = walk.floorAt(l.x, l.z, double.infinity);
      return top == null ? null : base.frame.toWorld(l.x, l.z, top).length;
    }
    if (l.x.abs() > hs.halfWidth + 0.1 || l.z.abs() > hs.halfDepth + 0.15) {
      return null;
    }
    return base.frame
        .toWorld(l.x, l.z, hs.wallTop + FolkHouses.roofRise)
        .length;
  }

  /// Si [p] (mundo, sobre el suelo) cae en la planta de la casa: ahí no
  /// crece pasto que atraviese el piso (§16.4).
  bool floorCovers(Vector3 p) {
    final hs = plan.house;
    if (hs == null) return false;
    final l = base.frame.toLocal(p);
    if (hs.grand != null) {
      // Las celdas con piso o camino: en el patio y el huerto hay pasto.
      if (l.h.abs() >= 3) return false;
      const c = FolkHouses.c, half = c / 2 + 0.2;
      return _ground.any((k) =>
          (l.x - k.$1 * c / 2).abs() < half &&
          (l.z - k.$2 * c / 2).abs() < half);
    }
    return l.x.abs() < hs.halfWidth + 0.25 &&
        l.z.abs() < hs.halfDepth + 0.25 &&
        l.h.abs() < 3;
  }

  /// Si [p] (mundo) está sobre la huella de la casa (con [margin]).
  bool over(Vector3 p, {double margin = 0}) {
    final hs = plan.house;
    if (hs == null) return false;
    final l = base.frame.toLocal(p);
    return l.x.abs() < hs.halfWidth + margin &&
        l.z.abs() < hs.halfDepth + margin + hs.apron &&
        l.h > -hs.below &&
        l.h < hs.wallTop + 1;
  }
}

/// Del marco de una casa al de su aldea (los dos ortonormales, por
/// columnas), con cuentas de 64 bits: a 12 500 u del centro del planeta las
/// de 32 se corren milímetros.
Float32List houseToTown(Matrix4 town, Matrix4 house) {
  final t = town.storage, h = house.storage, out = Float32List(16);
  for (var c = 0; c < 4; c++) {
    final x = h[c * 4] - (c == 3 ? t[12] : 0),
        y = h[c * 4 + 1] - (c == 3 ? t[13] : 0),
        z = h[c * 4 + 2] - (c == 3 ? t[14] : 0);
    for (var r = 0; r < 3; r++) {
      out[c * 4 + r] = t[r * 4] * x + t[r * 4 + 1] * y + t[r * 4 + 2] * z;
    }
  }
  out[15] = 1;
  return out;
}
