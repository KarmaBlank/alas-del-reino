import 'dart:math' as math;
import 'dart:typed_data';

import 'package:vector_math/vector_math.dart';

import '../../scenery/data/scenery_records.dart';
import '../../scenery/domain/scenery_obstacles.dart';
import '../domain/base_grid.dart';
import '../domain/build_grid.dart';
import '../domain/build_state.dart';
import '../domain/pieces.dart';
import '../domain/pillar_depth.dart';
import '../domain/wall_joints.dart';
import '../domain/plants.dart';
import '../domain/walk_surfaces.dart';
import '../domain/wall_holes.dart';
import 'piece_meshes.dart';

/// Del estado de las bases a lo que dibuja la escenografía y a lo que choca
/// el viajero (`construccion.md` §4, §11). Sin motor gráfico.
abstract final class PieceRecords {
  /// Desde dónde se empieza a desvanecer a lo lejos (u), y hasta dónde.
  static const fadeOutStart = 220.0, fadeOutEnd = 260.0;

  /// Prototipos de las plantas, después de las piezas.
  static int get leavesPrototype => Pieces.all.length;
  static int get fruitPrototype => Pieces.all.length + 1;

  /// Prototipos de las hojas de puerta (§7.3), en el orden de [leafIds].
  static int leafPrototype(String id) =>
      Pieces.all.length + 2 + leafIds.indexOf(id);
  static const leafIds = [
    Pieces.puerta,
    Pieces.puertaRedonda,
    // La flecha de la veleta (`construccion.md` §5.4).
    Pieces.veletaCobre,
    // Los marcos de puerta de 2b: la hoja de madera de siempre.
    Pieces.marcoPuertaPiedra,
    Pieces.marcoPuertaLadrillo,
    Pieces.marcoPuertaAdobe,
    Pieces.marcoPuertaSillar,
    Pieces.marcoPuertaTroncos,
  ];

  /// El giro de la flecha de la veleta [p] para que la punta mire de
  /// donde viene el viento [wind] (el rumbo hacia donde sopla), más
  /// [sway] (radianes) de vaivén.
  static double vaneAngle(BuildBase b, PieceRecord p, Vector3 wind,
      {double sway = 0}) {
    final up = b.frame.up;
    final x = b.frame.direction(p.yaw);
    final z = x.cross(up)..normalize();
    final from = -wind;
    // rotateY(a) lleva +x a (cos a, 0, −sin a).
    return math.atan2(-from.dot(z), from.dot(x)) + sway;
  }

  /// La flecha de la veleta [p], girada [angle] sobre su mástil.
  static Float32List vaneRecord(BuildBase b, PieceRecord p, double angle,
      {double scale = 1}) {
    final m = matrix(b, p, scale: scale * p.def.scale)
      ..multiply(PieceMeshes.vanePose(angle));
    return record(m, leafPrototype(p.type), height: p.def.height);
  }

  /// La hoja de la puerta [p]: cerrada en el hueco o abierta hacia
  /// adentro.
  static Float32List leafRecord(BuildBase b, PieceRecord p,
      {required bool open, double scale = 1}) {
    final m = matrix(b, p, scale: scale * p.def.scale)
      ..multiply(PieceMeshes.leafPose(p.type, open: open));
    return record(m, leafPrototype(p.type), height: p.def.height);
  }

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

  /// Dónde el rayo de [eye] hacia [dir] (unitario) toca la caja de apuntar
  /// de [p] (`construccion.md` §7.4): la distancia y la normal de la cara
  /// (en el mundo), o null si no la toca antes de [maxT].
  ///
  /// Trabaja en los ejes de la pieza con la resta `eye − pie de la pieza`
  /// (sin invertir la matriz: a radio 12 500 la inversa en 32 bits pierde
  /// los centímetros).
  static (double, Vector3)? rayHit(BuildBase b, PieceRecord p, Vector3 eye,
      Vector3 dir, double maxT) {
    final box = aimBox(p.def);
    final f = b.frame;
    final at = f.toWorld(p.x, p.z, p.h);
    // Prueba barata: la esfera que envuelve la caja (crece con la pieza).
    final mid = (box.$1 + box.$2)..scale(0.5);
    final r = (box.$2 - box.$1).length / 2 + 0.05;
    final ox0 = eye.x - at.x, oy0 = eye.y - at.y, oz0 = eye.z - at.z;
    final cx = f.up.x * mid.y - ox0,
        cy = f.up.y * mid.y - oy0,
        cz = f.up.z * mid.y - oz0;
    final along = cx * dir.x + cy * dir.y + cz * dir.z;
    if (along < -r - 0.6 || along > maxT + r + 0.6) return null;
    final px = cx - dir.x * along,
        py = cy - dir.y * along,
        pz = cz - dir.z * along;
    final rr = r + 0.35 + mid.length;
    if (px * px + py * py + pz * pz > rr * rr) return null;
    // Los ejes de la pieza, como en [matrix].
    var x = f.direction(p.yaw);
    var up = f.up;
    if (p.tilt case final t?) {
      final ny = math.sqrt(math.max(0.0, 1 - t.$1 * t.$1 - t.$2 * t.$2));
      up = (f.east * t.$1 + f.up * ny + f.north * t.$2)..normalize();
      x = (x - up * x.dot(up))..normalize();
    }
    final z = x.cross(up)..normalize();
    final axes = [x, up, z];
    double dot3(Vector3 a, double bx, double by, double bz) =>
        a.x * bx + a.y * by + a.z * bz;
    final os = [for (final a in axes) dot3(a, ox0, oy0, oz0)];
    final ds = [for (final a in axes) dot3(a, dir.x, dir.y, dir.z)];
    final lo = [box.$1.x, box.$1.y, box.$1.z],
        hi = [box.$2.x, box.$2.y, box.$2.z];
    var t0 = -1e9, t1 = 1e9;
    var axis = 0;
    var sign = 1.0;
    for (var k = 0; k < 3; k++) {
      if (ds[k].abs() < 1e-9) {
        if (os[k] < lo[k] || os[k] > hi[k]) return null;
        continue;
      }
      var a = (lo[k] - os[k]) / ds[k], e = (hi[k] - os[k]) / ds[k];
      var s = -1.0;
      if (a > e) {
        (a, e) = (e, a);
        s = 1.0;
      }
      if (a > t0) {
        t0 = a;
        axis = k;
        sign = s;
      }
      t1 = math.min(t1, e);
      if (t0 > t1) return null;
    }
    if (t0 <= 0 || t0 >= maxT) return null;
    return (t0, (axes[axis] * sign)..normalize());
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
      // Los de 45° y las cumbreras son más altos (`construccion_v3.md`).
      return (
        Vector3(-c / 2, l - 0.04, -c / 2 - 0.07),
        Vector3(c / 2, l + math.max(0.3, d.modelHeight), c / 2),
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
  ///
  /// [open]: las puertas abiertas (las demás, cerradas, tapan el hueco,
  /// §7.3). [groundAt]: el alto del terreno en el marco de la base; una
  /// cerca o puerta suelta que quede por encima del terreno choca hasta
  /// el suelo (en una loma la obra queda al nivel de su punto alto); una
  /// pared o ventana no (§2.4 de v3).
  static Float32List solids(
    BuildBase b,
    Iterable<PieceRecord> pieces, {
    Set<int> open = const {},
    double Function(double x, double z)? groundAt,
  }) {
    final out = <double>[];
    final walk = groundAt == null
        ? null
        : WalkSurfaces([
            for (final p in pieces)
              if (p.def.walk != WalkShape.none && !p.def.isPath)
                (id: p.id, x: p.x, z: p.z, h: p.h, yaw: p.yaw, shape: p.def.walk),
          ]);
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

    // Las escaleras, por lugar: entre dos pegadas no hay baranda (una
    // escalinata ancha atrapaba al que subía por la junta).
    String spot(double x, double z, double h) =>
        '${(x * 20).round()} ${(z * 20).round()} ${(h * 20).round()}';
    final stairs = {
      for (final p in pieces)
        if (p.def.walk == WalkShape.stair) spot(p.x, p.z, p.h),
    };
    for (final p in pieces) {
      final d = p.def;
      // Las escaleras chocan por el costado y por detrás, bajo la rampa
      // (§7.1). Los pisos altos y techos, por abajo, los cuida
      // `WalkSurfaces.headroom` (unas varas aquí empujaban de costado a
      // las monturas que pasaban por debajo).
      if (d.walk == WalkShape.stair) {
        const c = BaseRules.cell;
        final x = math.cos(p.yaw), z = math.sin(p.yaw);
        bool open(double s) =>
            !stairs.contains(spot(p.x + x * s * c, p.z + z * s * c, p.h));
        _stairSides(out, f, p, left: open(-1), right: open(1));
      }
      if (!d.solid) continue;
      k = d.scale;
      final from = out.length;
      // Pared con huecos (`construccion_v3.md` §5): una cápsula por cada
      // tramo con material de cada fila; por los huecos se pasa.
      final holes = WallHoles.holes(p.mask);
      if (holes != 0 && WallHoles.canHole(d.id)) {
        final rows = WallHoles.rowsOf(d.id);
        const cw = WallHoles.cellW, ch = WallHoles.cellH;
        const half = BaseRules.modelCell / 2;
        for (var r = 0; r < rows; r++) {
          var c = 0;
          while (c < WallHoles.cols) {
            if (holes & WallHoles.bit(r, c) != 0) {
              c++;
              continue;
            }
            final c0 = c;
            while (c < WallHoles.cols && holes & WallHoles.bit(r, c) == 0) {
              c++;
            }
            final x0 = -half + c0 * cw, x1 = -half + c * cw;
            capsule(p, (x0 + x1) / 2, 0, (r + 0.5) * ch, 0.05,
                math.max(0.0, (x1 - x0) / 2 - 0.04));
          }
        }
        // Sin faldón hasta el suelo (§2.4 de v3): la pared suelta choca
        // solo donde se ve.
        continue;
      }
      switch (d.id) {
        case Pieces.pared ||
            Pieces.paredPiedra ||
            Pieces.ventana ||
            Pieces.hastial:
          // Hasta arriba (0,40 de modelo): una montura no la salta.
          for (final y in [0.09, 0.27, 0.40]) {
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
          if (!open.contains(p.id)) {
            for (final y in [0.09, 0.27]) {
              capsule(p, 0, 0, y, 0.04, 0.15);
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
        case Pieces.puerta ||
              Pieces.marcoPuertaPiedra ||
              Pieces.marcoPuertaLadrillo ||
              Pieces.marcoPuertaAdobe ||
              Pieces.marcoPuertaSillar ||
              Pieces.marcoPuertaTroncos:
          for (final s in [-1.0, 1.0]) {
            for (final y in [0.09, 0.27]) {
              capsule(p, s * 0.155, 0, y, 0.045, 0.012);
            }
          }
          // El dintel, a lo ancho (el que pasa no llega).
          capsule(p, 0, 0, 0.40, 0.05, 0.16);
          // Cerrada, la hoja tapa el hueco (§7.3).
          if (!open.contains(p.id)) {
            for (final y in [0.09, 0.27]) {
              capsule(p, 0, 0, y, 0.045, PieceMeshes.doorOpen);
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
        case Pieces.cimientoPiedra:
          // Cuatro costados del pie del piso hasta el terreno (§2.1 v3).
          final down = PillarDepth.depthOf(p.mask) / k;
          for (var y = 0.3; y > -down; y -= 0.2) {
            for (final side in [-1.0, 1.0]) {
              capsule(p, 0, side * 0.15, y, 0.05, 0.15);
              final dir = f.direction(p.yaw + 1.5707963267948966);
              final c = f.toWorld(p.x, p.z, p.h) +
                  (f.direction(p.yaw) * (side * 0.15) + f.up * y) * k;
              obstacle(c, dir, 0.05, 0.15);
            }
          }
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
        case Pieces.pilarPiedra || Pieces.piloteTronco:
          // De la basa (en el terreno) al capitel (§2.1 v3).
          final down = PillarDepth.depthOf(p.mask) / k;
          final top = d.modelHeight;
          capsule(p, 0, 0, (top - down) / 2, d.modelRadius,
              ((top + down) / 2 - d.modelRadius).clamp(0.0, 2.0),
              vertical: true);
        case _ when d.layer == CellLayer.diagonal:
          // Pared diagonal (v3): a lo largo de su x, de esquina a esquina.
          for (var y = 0.09; y < d.modelHeight; y += 0.18) {
            capsule(p, 0, 0, y, 0.05, 0.27);
          }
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
      // Las cercas y puertas sueltas bajan su choque hasta el suelo (la
      // puerta, a los lados y con la hoja cerrada: abierta se pasa); las
      // paredes y ventanas, no (§2.4 de v3: la pared alta tapaba la
      // puerta de abajo).
      if (walk != null &&
          groundAt != null &&
          d.snap == Snap.edge &&
          !BuildGrid.isBeam(d) &&
          !_tallGables.contains(d.id) &&
          (!WallJoints.stacks(d.id) || d.use == PieceUse.door)) {
        _skirt(out, from, f, p, walk, groundAt);
      }
    }
    return Float32List.fromList(out);
  }

  /// Los hastiales de 45°: como las paredes y las vigas, sin nada debajo se
  /// pasa (§2.4 de v3: tapaban la puerta de abajo).
  static const _tallGables = {
    Pieces.hastial45,
    Pieces.hastial45Ladrillo,
    Pieces.hastialCumbrera45,
  };

  /// Lo que solo chocan las criaturas (`criaturas.md` §4.7.5): los pisos
  /// altos (más de medio nivel sobre la base) y los faldones de techo,
  /// como una losa de 3 cápsulas acostadas de lado a lado de su celda,
  /// con la cara de arriba en su tapa. El jinete no las ve: se pisan
  /// (`WalkSurfaces`) y por debajo las cuida `headroom`.
  static Float32List creatureSolids(
    BuildBase b,
    Iterable<PieceRecord> pieces,
  ) {
    final out = <double>[];
    final f = b.frame;
    const r = 0.1, c = BaseRules.cell, half = c / 2;
    for (final p in pieces) {
      final shape = p.def.walk;
      final roof = shape.isRoof;
      if (shape != WalkShape.slab && !roof) continue;
      if (!roof && p.h < BaseRules.wallHeight * 0.5) continue;
      final w = (id: p.id, x: p.x, z: p.z, h: p.h, yaw: p.yaw, shape: shape);
      for (final lz in const [-c / 3, 0.0, c / 3]) {
        // La tapa de la fila (en el plano de la base) en su centro.
        final cs = math.cos(p.yaw), sn = math.sin(p.yaw);
        final top = WalkSurfaces.topOf(w, p.x - lz * sn, p.z + lz * cs);
        if (top == null) continue;
        _segment(out, f, p, -half + r, lz, half - r, lz, top - p.h - r, r);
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

  /// Una cerca o puerta suelta (sin piso a ningún lado) más alta que el
  /// terreno (las paredes y ventanas ya no, §2.4 de v3): sus cápsulas más bajas se repiten hacia abajo hasta
  /// el suelo, para no pasar por debajo (§7.2). Con piso a un lado (casa,
  /// balcón) no: debajo ya hay cimiento o se puede pasar.
  static void _skirt(List<double> out, int from, BaseFrame f, PieceRecord p,
      WalkSurfaces walk, double Function(double x, double z) groundAt) {
    if (out.length <= from) return;
    final ax = math.cos(p.yaw), az = math.sin(p.yaw);
    final nx = -az, nz = ax;
    const side = 0.15;
    for (final s in [-1.0, 1.0]) {
      final top = walk.floorAt(p.x + nx * side * s, p.z + nz * side * s, p.h);
      if (top != null && top > p.h - 0.1) return;
    }
    // El terreno más bajo a lo largo de todo el tramo (hasta las uniones)
    // y hasta donde llegan las patas de una montura (0,4 u a cada lado).
    var ground = double.infinity;
    final half = BaseRules.cell / 2;
    for (final d in [-0.4, -0.15, 0.0, 0.15, 0.4]) {
      for (var k = -2; k <= 2; k++) {
        final a = half * k / 2;
        ground = math.min(
            ground, groundAt(p.x + nx * d + ax * a, p.z + nz * d + az * a));
      }
    }
    final gap = p.h - ground;
    if (!(gap > 0.05) || gap > 3 * BuildGrid.level) return;
    // Las cápsulas de la fila más baja (por su alto sobre la pieza).
    final base = f.toWorld(p.x, p.z, p.h);
    double yOf(int i) =>
        (Vector3(out[i], out[i + 1], out[i + 2]) - base).dot(f.up);
    var low = double.infinity;
    for (var i = from; i < out.length; i += Obstacle.stride) {
      low = math.min(low, yOf(i));
    }
    final row = [
      for (var i = from; i < out.length; i += Obstacle.stride)
        if (yOf(i) < low + 0.02) out.sublist(i, i + Obstacle.stride),
    ];
    const step = 0.25;
    for (var y = low - step; y > -gap - step + 0.12; y -= step) {
      final dy = math.max(y, -gap + 0.12) - low;
      for (final o in row) {
        out
          ..addAll([
            o[0] + f.up.x * dy,
            o[1] + f.up.y * dy,
            o[2] + f.up.z * dy,
          ])
          ..addAll(o.sublist(3));
      }
    }
  }

  /// La escalera (rampa de −z a +z): en cada costado, dos varas bajas (a
  /// 0,02 u y a 0,2 u) desde donde la rampa ya no se sube de un paso hasta
  /// la punta, y una atrás, bajo la punta. Las de los costados van 0,075
  /// u por fuera del borde: las patas de una montura más ancha que la
  /// escalera (radio 0,36) no las tocan al subir (§7.3); el que viene de
  /// costado por el suelo, sí, y no se resbala hasta el pie de la rampa.
  static void _stairSides(
    List<double> out,
    BaseFrame f,
    PieceRecord p, {
    bool left = true,
    bool right = true,
  }) {
    const half = BaseRules.cell / 2, r = 0.06, c = BaseRules.cell;
    const level = BaseRules.wallHeight;
    // Donde la rampa (`WalkSurfaces`) pasa de un escalón (0,22) menos 0,05.
    const from = (0.17 - 0.01) / level * c - half;
    const end = half - r, rim = half + 0.075;
    for (final side in [if (left) -1.0, if (right) 1.0]) {
      final x = side * rim;
      for (final y in [0.02, 0.2]) {
        _segment(out, f, p, x, from, x, end, y, r);
      }
    }
    // Atrás, una sola y baja: una a 0,3 u la alcanzaban las patas de la
    // montura que sube.
    _segment(out, f, p, -rim, end, rim, end, 0.1, r);
  }

}
