import 'dart:typed_data';

import 'package:vector_math/vector_math.dart';

import '../../scenery/data/scenery_records.dart';
import '../../scenery/domain/scenery_obstacles.dart';
import '../domain/base_grid.dart';
import '../domain/build_state.dart';
import '../domain/pieces.dart';
import '../domain/plants.dart';
import 'piece_meshes.dart';

/// Del estado de las bases a lo que dibuja la escenografía y a lo que choca
/// el viajero (`construccion.md` §4, §11). Sin motor gráfico.
abstract final class PieceRecords {
  /// Desde dónde se empieza a desvanecer a lo lejos (u), y hasta dónde.
  static const fadeOutStart = 160.0, fadeOutEnd = 200.0;

  /// Prototipos de las plantas, después de las piezas.
  static int get leavesPrototype => Pieces.all.length;
  static int get fruitPrototype => Pieces.all.length + 1;

  /// La matriz de la pieza [p] de la base [b] (con [scale] alrededor de su
  /// pie: al entrar y al irse).
  static Matrix4 matrix(BuildBase b, PieceRecord p, {double scale = 1}) {
    final f = b.frame;
    final at = f.toWorld(p.x, p.z, p.h);
    final x = f.direction(p.yaw);
    final up = f.up;
    // z = x × y (mano derecha, como `frameAround`).
    final z = x.cross(up)..normalize();
    return Matrix4.columns(
      Vector4(x.x * scale, x.y * scale, x.z * scale, 0),
      Vector4(up.x * scale, up.y * scale, up.z * scale, 0),
      Vector4(z.x * scale, z.y * scale, z.z * scale, 0),
      Vector4(at.x, at.y, at.z, 1),
    );
  }

  /// El registro (`scenery_records.dart`) de una pieza o una planta.
  static Float32List record(Matrix4 m, int prototype,
      {Vector3? tint, double moss = 0, double height = 0.4}) {
    final r = Float32List(recordStride);
    r.setAll(0, m.storage);
    r[17] = fadeOutStart;
    r[18] = fadeOutEnd;
    final t = tint ?? Vector3(1, 1, 1);
    r[20] = t.x;
    r[21] = t.y;
    r[22] = t.z;
    r[23] = moss;
    // Musgo verde suave en la piedra; sin viento.
    r[24] = 0.42;
    r[25] = 0.55;
    r[26] = 0.3;
    r[27] = 0;
    r[28] = prototype.toDouble();
    r[29] = height;
    return r;
  }

  /// Registro de la pieza [p].
  static Float32List pieceRecord(BuildBase b, PieceRecord p,
          {double scale = 1}) =>
      record(matrix(b, p, scale: scale), Pieces.indexOf(p.type),
          moss: p.def.stone ? 0.35 : 0, height: p.def.height);

  /// Registros de la planta de la maceta [p] con crecida [growth] (0..1):
  /// hojas y fruto (el fruto aparece desde la mitad, ya con su color).
  static List<(int, Float32List)> plantRecords(
      BuildBase b, PieceRecord p, PlantDef plant, double growth) {
    final out = <(int, Float32List)>[];
    final g = growth.clamp(0.0, 1.0);
    final leaves = 0.25 + 0.75 * g;
    final m = matrix(b, p, scale: leaves);
    // Sube un poco: sale de la tierra de la maceta (0,07 u).
    final lift = b.up * (0.07 * (1 - leaves));
    m.setTranslation(m.getTranslation() + lift);
    out.add((leavesPrototype, record(m, leavesPrototype)));
    if (g > 0.5) {
      final k = ((g - 0.5) / 0.5).clamp(0.05, 1.0);
      final fm = matrix(b, p, scale: leaves * k);
      fm.setTranslation(m.getTranslation() + b.up * (0.12 * leaves * (1 - k)));
      final c = plant.color;
      out.add((
        fruitPrototype,
        record(fm, fruitPrototype,
            tint: Vector3(((c >> 16) & 255) / 255, ((c >> 8) & 255) / 255,
                (c & 255) / 255)),
      ));
    }
    return out;
  }

  /// Formas sólidas de todas las piezas de [b] (`Obstacle`, §4).
  static Float32List solids(BuildBase b, Iterable<PieceRecord> pieces) {
    final out = <double>[];
    final f = b.frame;
    void capsule(PieceRecord p, double along, double side, double y,
        double radius, double half, {bool vertical = false}) {
      final x = f.direction(p.yaw);
      final z = x.cross(f.up)..normalize();
      final base = f.toWorld(p.x, p.z, p.h);
      final c = base + x * along + z * side + f.up * y;
      Obstacle(c, vertical ? f.up : x, radius, halfLength: half).writeTo(out);
    }

    for (final p in pieces) {
      final d = p.def;
      if (!d.solid) continue;
      switch (d.id) {
        case Pieces.pared ||
              Pieces.paredPiedra ||
              Pieces.ventana ||
              Pieces.hastial:
          for (final y in [0.09, 0.27]) {
            capsule(p, 0, 0, y, 0.05, 0.16);
          }
        case Pieces.puerta:
          for (final s in [-1.0, 1.0]) {
            for (final y in [0.09, 0.27]) {
              capsule(p, s * 0.155, 0, y, 0.045, 0.012);
            }
          }
        case Pieces.cerca:
          capsule(p, 0, 0, 0.1, 0.035, 0.17);
        case Pieces.establo:
          const s = 2 * BaseRules.cell;
          for (final y in [0.08, 0.24]) {
            capsule(p, 0, -s + 0.03, y, 0.04, s - 0.04);
          }
          for (final x in [-s + 0.03, s - 0.03]) {
            // Lados: a lo largo de z.
            final dir = f.direction(p.yaw + 1.5707963267948966);
            final base = f.toWorld(p.x, p.z, p.h) +
                f.direction(p.yaw) * x +
                f.up * 0.12;
            Obstacle(base, dir, 0.05, halfLength: s - 0.04).writeTo(out);
          }
        case Pieces.corral:
          // Cuatro lados de cerca; al frente (+z), el hueco de la
          // tranquera (`granja.md` §6).
          const s = 2 * BaseRules.cell - 0.03;
          const g = PieceMeshes.penGate;
          capsule(p, 0, -s, 0.1, 0.035, s);
          for (final x in [-s, s]) {
            final dir = f.direction(p.yaw + 1.5707963267948966);
            final c = f.toWorld(p.x, p.z, p.h) +
                f.direction(p.yaw) * x +
                f.up * 0.1;
            Obstacle(c, dir, 0.035, halfLength: s).writeTo(out);
          }
          for (final sx in [-1.0, 1.0]) {
            capsule(p, sx * (s + g) / 2, s, 0.1, 0.035, (s - g) / 2);
          }
        default:
          capsule(p, 0, 0, d.height / 2, d.radius,
              (d.height / 2 - d.radius).clamp(0.0, 1.0),
              vertical: true);
      }
    }
    return Float32List.fromList(out);
  }
}
