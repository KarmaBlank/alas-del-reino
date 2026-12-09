import 'dart:math' as math;
import 'dart:typed_data';

import 'package:vector_math/vector_math.dart';

import '../../scenery/data/scenery_records.dart';
import '../../scenery/domain/scenery_obstacles.dart';
import '../domain/base_grid.dart';
import '../domain/build_state.dart';
import '../domain/pieces.dart';
import '../domain/plants.dart';
import '../domain/walk_surfaces.dart';
import 'piece_meshes.dart';

/// Del estado de las bases a lo que dibuja la escenografía y a lo que choca
/// el viajero (`construccion.md` §4, §11). Sin motor gráfico.
abstract final class PieceRecords {
  /// Desde dónde se empieza a desvanecer a lo lejos (u), y hasta dónde.
  static const fadeOutStart = 220.0, fadeOutEnd = 260.0;

  /// Prototipos de las plantas, después de las piezas.
  static int get leavesPrototype => Pieces.all.length;
  static int get fruitPrototype => Pieces.all.length + 1;

  /// La matriz de la pieza [p] de la base [b] (con [scale] alrededor de su
  /// pie: al entrar y al irse).
  static Matrix4 matrix(BuildBase b, PieceRecord p, {double scale = 1}) {
    final f = b.frame;
    final at = f.toWorld(p.x, p.z, p.h);
    var x = f.direction(p.yaw);
    var up = f.up;
    // Un camino se inclina con el terreno (`construccion.md` §6).
    if (p.tilt case final t?) {
      final ny = math.sqrt(math.max(0.0, 1 - t.$1 * t.$1 - t.$2 * t.$2));
      up = (f.east * t.$1 + f.up * ny + f.north * t.$2)..normalize();
      x = (x - up * x.dot(up))..normalize();
    }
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
  static Float32List record(
    Matrix4 m,
    int prototype, {
    Vector3? tint,
    double moss = 0,
    double height = 0.4,
  }) {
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
  static Float32List pieceRecord(
    BuildBase b,
    PieceRecord p, {
    double scale = 1,
  }) => record(
    matrix(b, p, scale: scale),
    Pieces.indexOf(p.type),
    moss: p.def.stone ? 0.35 : 0,
    height: p.def.height,
  );

  /// Registros de la planta de la maceta [p] con crecida [growth] (0..1):
  /// hojas y fruto (el fruto aparece desde la mitad, ya con su color).
  static List<(int, Float32List)> plantRecords(
    BuildBase b,
    PieceRecord p,
    PlantDef plant,
    double growth,
  ) {
    final out = <(int, Float32List)>[];
    final g = growth.clamp(0.0, 1.0);
    final leaves = 0.25 + 0.75 * g;
    // La planta crece con la maceta (§3.1).
    final k0 = p.def.scale;
    final m = matrix(b, p, scale: leaves * k0);
    // Sube un poco: sale de la tierra de la maceta (0,07 u de modelo).
    final lift = b.up * (0.07 * k0 * (1 - leaves));
    m.setTranslation(m.getTranslation() + lift);
    out.add((leavesPrototype, record(m, leavesPrototype)));
    if (g > 0.5) {
      final k = ((g - 0.5) / 0.5).clamp(0.05, 1.0);
      final fm = matrix(b, p, scale: leaves * k * k0);
      fm.setTranslation(
        m.getTranslation() + b.up * (0.12 * k0 * leaves * (1 - k)),
      );
      final c = plant.color;
      out.add((
        fruitPrototype,
        record(
          fm,
          fruitPrototype,
          tint: Vector3(
            ((c >> 16) & 255) / 255,
            ((c >> 8) & 255) / 255,
            (c & 255) / 255,
          ),
        ),
      ));
    }
    return out;
  }

  /// La caja de apuntar de [d] en el marco de la pieza (§2): de
  /// (lo) a (hi).
  static (Vector3, Vector3) aimBox(PieceDef d) {
    final (lo, hi) = _modelAimBox(d);
    return (lo..scale(d.scale), hi..scale(d.scale));
  }

  /// La caja de apuntar en unidades de modelo (§3.1).
  static (Vector3, Vector3) _modelAimBox(PieceDef d) {
    const c = BaseRules.modelCell, l = BaseRules.modelLevel;
    if (d.layer == CellLayer.roof) {
      return (
        Vector3(-c / 2, l - 0.04, -c / 2 - 0.07),
        Vector3(c / 2, l + 0.3, c / 2),
      );
    }
    if (d.isPath) {
      return (Vector3(-c / 2, -0.02, -c / 2), Vector3(c / 2, 0.035, c / 2));
    }
    return switch (d.snap) {
      Snap.cell => (
        Vector3(-c / 2, 0, -c / 2),
        Vector3(c / 2, switch (d.walk) {
          WalkShape.block || WalkShape.stair => l,
          WalkShape.halfBlock => l / 2,
          _ => math.max(d.modelHeight, 0.04),
        }, c / 2),
      ),
      Snap.edge =>
        d.walk == WalkShape.ladder
            ? (Vector3(-0.11, 0, 0.02), Vector3(0.11, l, 0.08))
            : (
                Vector3(-c / 2, 0, -0.045),
                Vector3(c / 2, d.modelHeight, 0.045),
              ),
      _ => (
        Vector3(
          -math.max(d.modelRadius, 0.06),
          0,
          -math.max(d.modelRadius, 0.06),
        ),
        Vector3(
          math.max(d.modelRadius, 0.06),
          math.max(d.modelHeight, 0.05),
          math.max(d.modelRadius, 0.06),
        ),
      ),
    };
  }

  /// Las formas [local] (`Obstacle.stride` números cada una, en el marco
  /// local) en el mundo con el marco [f].
  static Float32List carrySolids(Float32List local, BaseFrame f) {
    final out = Float32List(local.length);
    const n = Obstacle.stride;
    for (var i = 0; i + n <= local.length; i += n) {
      final x = local[i], y = local[i + 1], z = local[i + 2];
      final ax = local[i + 3], ay = local[i + 4], az = local[i + 5];
      out[i] = f.center.x + f.east.x * x + f.up.x * y + f.north.x * z;
      out[i + 1] = f.center.y + f.east.y * x + f.up.y * y + f.north.y * z;
      out[i + 2] = f.center.z + f.east.z * x + f.up.z * y + f.north.z * z;
      out[i + 3] = f.east.x * ax + f.up.x * ay + f.north.x * az;
      out[i + 4] = f.east.y * ax + f.up.y * ay + f.north.y * az;
      out[i + 5] = f.east.z * ax + f.up.z * ay + f.north.z * az;
      out[i + 6] = local[i + 6];
      out[i + 7] = local[i + 7];
      out[i + 8] = local[i + 8];
    }
    return out;
  }

  /// Formas sólidas de todas las piezas de [b] (`Obstacle`, §4). Las
  /// medidas de abajo van en unidades de modelo y se agrandan con la pieza
  /// (§3.1).
  static Float32List solids(BuildBase b, Iterable<PieceRecord> pieces) {
    final out = <double>[];
    final f = b.frame;
    var k = 1.0;
    // Una cápsula de modelo (centro, eje, radio, medio largo) al mundo.
    void obstacle(Vector3 center, Vector3 dir, double radius, double half) =>
        Obstacle(center, dir, radius * k, halfLength: half * k).writeTo(out);
    void capsule(
      PieceRecord p,
      double along,
      double side,
      double y,
      double radius,
      double half, {
      bool vertical = false,
    }) {
      final x = f.direction(p.yaw);
      final z = x.cross(f.up)..normalize();
      final base = f.toWorld(p.x, p.z, p.h);
      final c = base + (x * along + z * side + f.up * y) * k;
      obstacle(c, vertical ? f.up : x, radius, half);
    }

    for (final p in pieces) {
      final d = p.def;
      // Pisos altos y techos se pisan por arriba; por abajo, saltando, el
      // cuerpo da contra ellos (§7.1). Las escaleras chocan por el costado
      // y por detrás, bajo la rampa.
      if ((d.walk == WalkShape.slab && p.h > BaseRules.wallHeight / 2) ||
          d.walk == WalkShape.roof) {
        _ceiling(out, f, p);
      } else if (d.walk == WalkShape.stair) {
        _stairSides(out, f, p);
      }
      if (!d.solid) continue;
      k = d.scale;
      switch (d.id) {
        case Pieces.pared ||
            Pieces.paredPiedra ||
            Pieces.ventana ||
            Pieces.hastial:
          for (final y in [0.09, 0.27]) {
            capsule(p, 0, 0, y, 0.05, 0.16);
          }
        // v2 (`construccion.md` §7): las puertas, el arco y las de
        // paso dejan pasar al medio; la escalera de mano choca de frente.
        case Pieces.puertaRedonda:
          // El hueco redondo llega a ±0,15 de modelo: los costados, afuera.
          for (final s in [-1.0, 1.0]) {
            for (final y in [0.09, 0.27]) {
              capsule(p, s * 0.185, 0, y, 0.02, 0.01);
            }
          }
        case Pieces.arco:
          for (final s in [-1.0, 1.0]) {
            for (final y in [0.09, 0.27]) {
              capsule(p, s * 0.16, 0, y, 0.04, 0.02);
            }
          }
        case Pieces.escaleraMano:
          capsule(p, 0, 0.03, 0.2, 0.025, 0.18, vertical: true);
        case Pieces.puerta:
          for (final s in [-1.0, 1.0]) {
            for (final y in [0.09, 0.27]) {
              capsule(p, s * 0.155, 0, y, 0.045, 0.012);
            }
          }
        case Pieces.cerca:
          capsule(p, 0, 0, 0.1, 0.035, 0.17);
        case Pieces.establo:
          const s = 2 * BaseRules.modelCell;
          for (final y in [0.08, 0.24]) {
            capsule(p, 0, -s + 0.03, y, 0.04, s - 0.04);
          }
          for (final x in [-s + 0.03, s - 0.03]) {
            // Lados: a lo largo de z.
            final dir = f.direction(p.yaw + 1.5707963267948966);
            final base = f.toWorld(p.x, p.z, p.h) +
                (f.direction(p.yaw) * x + f.up * 0.12) * k;
            obstacle(base, dir, 0.05, s - 0.04);
          }
          // El comedero de adelante (`granja.md` §6.1); el heno se pisa.
          capsule(p, 0, s - 0.17, 0.05, 0.07, 0.23);
        case Pieces.corral:
          // Cuatro lados de cerca; al frente (+z), el hueco de la
          // tranquera (`granja.md` §6).
          const s = 2 * BaseRules.modelCell - 0.03;
          const g = PieceMeshes.penGate;
          capsule(p, 0, -s, 0.1, 0.035, s);
          for (final x in [-s, s]) {
            final dir = f.direction(p.yaw + 1.5707963267948966);
            final c = f.toWorld(p.x, p.z, p.h) +
                (f.direction(p.yaw) * x + f.up * 0.1) * k;
            obstacle(c, dir, 0.035, s);
          }
          for (final sx in [-1.0, 1.0]) {
            capsule(p, sx * (s + g) / 2, s, 0.1, 0.035, (s - g) / 2);
          }
          // Comedero y bebedero al fondo (`granja.md` §6.1).
          capsule(p, -s + 0.23, -s + 0.115, 0.045, 0.065, 0.105);
          capsule(p, s - 0.21, -s + 0.105, 0.04, 0.055, 0.095);
        case _
            when d.walk == WalkShape.block || d.walk == WalkShape.halfBlock:
          // Cuatro costados bajos: no se atraviesa; se sube por arriba (o
          // por escalera: desde §3.1 un medio bloque ya no es un escalón).
          final ys = d.walk == WalkShape.block ? [0.1, 0.3] : [0.1];
          for (final y in ys) {
            for (final side in [-1.0, 1.0]) {
              capsule(p, 0, side * 0.15, y, 0.05, 0.15);
              final dir = f.direction(p.yaw + 1.5707963267948966);
              final c = f.toWorld(p.x, p.z, p.h) +
                  (f.direction(p.yaw) * (side * 0.15) + f.up * y) * k;
              obstacle(c, dir, 0.05, 0.15);
            }
          }
        case _ when d.walk == WalkShape.stair:
          break; // se pisa (rampa)
        case _ when d.snap == Snap.edge:
          // Paredes, ventanas y vallas de v2: según su alto.
          for (var y = 0.09; y < d.modelHeight; y += 0.18) {
            capsule(p, 0, 0, y, 0.05, 0.16);
          }
        default:
          capsule(
            p,
            0,
            0,
            d.modelHeight / 2,
            d.modelRadius,
            (d.modelHeight / 2 - d.modelRadius).clamp(0.0, 1.0),
            vertical: true,
          );
      }
    }
    return Float32List.fromList(out);
  }

  /// Una cápsula entre dos puntos del marco de [p] (x a lo ancho, z a lo
  /// largo, como `WalkSurfaces.local`) a la altura [y] sobre su pie, en
  /// unidades del mundo.
  static void _segment(List<double> out, BaseFrame f, PieceRecord p,
      double x0, double z0, double x1, double z1, double y, double r) {
    final c = math.cos(p.yaw), s = math.sin(p.yaw);
    Vector3 at(double lx, double lz) =>
        f.toWorld(p.x + lx * c - lz * s, p.z + lx * s + lz * c, p.h + y);
    final a = at(x0, z0), b = at(x1, z1);
    final dir = b - a;
    final len = dir.length;
    Obstacle((a + b) * 0.5, dir / len, r, halfLength: len / 2).writeTo(out);
  }

  /// Bajo un piso alto o un techo: tres varas finas, a lo ancho, por debajo
  /// de lo que se pisa (el que está encima no las toca; el que salta desde
  /// abajo da la cabeza).
  static void _ceiling(List<double> out, BaseFrame f, PieceRecord p) {
    const half = BaseRules.cell / 2, r = 0.03;
    final roof = p.def.walk == WalkShape.roof;
    final wp = (id: 0, x: 0.0, z: 0.0, h: 0.0, yaw: 0.0, shape: p.def.walk);
    // El techo, además, bajo el alero (−z): si no, saltando se agarraba de
    // él, que queda a un escalón de la cabeza.
    for (final lz in [if (roof) -0.42, -0.25, 0.0, 0.25]) {
      final y = roof ? WalkSurfaces.topOf(wp, 0, lz)! - 0.09 : -0.05;
      _segment(out, f, p, -half + r, lz, half - r, lz, y, r);
    }
  }

  /// La escalera (rampa de −z a +z): varas bajas en los costados donde la
  /// rampa ya pasa de un escalón y atrás, bajo su punta. Quedan por debajo
  /// de la rampa: el que sube no las toca.
  static void _stairSides(List<double> out, BaseFrame f, PieceRecord p) {
    const half = BaseRules.cell / 2, r = 0.06;
    for (final side in [-1.0, 1.0]) {
      final x = side * (half - r);
      _segment(out, f, p, x, -0.12, x, half - r, 0.1, r);
      _segment(out, f, p, x, 0.1, x, half - r, 0.3, r);
    }
    for (final y in [0.1, 0.3]) {
      _segment(out, f, p, -half + r, half - r, half - r, half - r, y, r);
    }
  }
}
