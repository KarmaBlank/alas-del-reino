import 'dart:math' as math;
import 'dart:typed_data';

import 'package:vector_math/vector_math.dart';

import '../../scenery/data/mesh_arrays.dart';
import '../domain/base_grid.dart';
import '../domain/pieces.dart';
import '../domain/wall_joints.dart';
import 'wall_hole_meshes.dart';

part 'piece_meshes_energy.dart';
part 'piece_meshes_stations.dart';
part 'piece_meshes_v2.dart';

/// Las mallas de las piezas (`construccion.md` §4, §11), en el marco de la
/// pieza: x a lo largo (este con giro 0), y arriba, z de frente; el origen
/// es el punto del suelo bajo su centro. Facetadas y pintadas con las
/// marcas de `scenery.fmat`: madera = corteza (veta), piedra = piedra
/// (vetas y musgo), paja = corteza dorada, el resto color liso.
abstract final class PieceMeshes {
  // Las mallas se arman en unidades de modelo y se agrandan al final
  // (`construccion.md` §3.1).
  static const _c = BaseRules.modelCell, _h = BaseRules.modelLevel;

  /// Bajo tierra, para que en pendientes suaves no se vean huecos.
  static const skirt = 0.15;

  static final _wood = Vector3(0.66, 0.46, 0.28);
  static final _woodLight = Vector3(0.78, 0.58, 0.36);
  static final _woodDark = Vector3(0.45, 0.3, 0.18);
  static final _stone = Vector3(0.66, 0.64, 0.58);
  static final _straw = Vector3(0.86, 0.72, 0.4);
  static final _strawDark = Vector3(0.7, 0.55, 0.28);
  static final _shutter = Vector3(0.36, 0.55, 0.52);
  static final _iron = Vector3(0.28, 0.27, 0.3);
  static final _clay = Vector3(0.78, 0.45, 0.3);
  static final _soil = Vector3(0.3, 0.2, 0.13);
  static final _glow = Vector3(1.0, 0.86, 0.5);
  static final _cloth = Vector3(0.82, 0.36, 0.3);

  /// Cobre nuevo y con verdín (`construccion.md` §5.4).
  static final _copper = Vector3(0.78, 0.42, 0.2);
  static final _verdigris = Vector3(0.36, 0.62, 0.52);

  /// La malla simple de lejos (`construccion.md` §13) de la pieza [id].
  static MeshArrays lod(String id) => _scaled(
      _lodOf(model(id), Pieces.of(id)?.walk ?? WalkShape.none), id);

  /// La pieza [id] en el mundo: la de modelo agrandada (§3.1).
  static MeshArrays build(String id) => _scaled(model(id), id);

  static MeshArrays _scaled(MeshArrays m, String id) {
    final s = Pieces.of(id)?.scale ?? 1;
    if (s == 1) return m;
    final pos = Float32List.fromList(m.positions);
    for (var i = 0; i < pos.length; i++) {
      pos[i] *= s;
    }
    return MeshArrays(pos, m.normals, m.colors, m.uvs, m.indices);
  }

  /// La pieza [id] en unidades de modelo (celda 0,4, nivel 0,42).
  ///
  /// [joints]: las uniones con paredes apiladas (`WallJoints`, §2.4 de
  /// v3): sin viga arriba o sin solera abajo.
  static MeshArrays model(String id, {int joints = 0}) {
    final b = MeshBuilder();
    switch (id) {
      case Pieces.suelo:
        _floor(b, stone: false);
      case Pieces.sueloPiedra:
        _floor(b, stone: true);
      case Pieces.pared:
        _wall(b, joints: joints);
      case Pieces.paredPiedra:
        _stoneWall(b);
      case Pieces.ventana:
        _window(b, joints: joints);
      case Pieces.puerta:
        _door(b, joints: joints);
      case Pieces.techo:
        _roof(b);
      case Pieces.cerca:
        _fence(b);
      case Pieces.establo:
        _stable(b);
      case Pieces.nido:
        _nest(b);
      case Pieces.mesa:
        // Con herramientas y virutas (`estaciones.md` §3).
        _stWorkbench(b);
      case Pieces.cofre:
        _chest(b);
      case Pieces.maceta:
        _pot(b);
      case Pieces.farol:
        _lantern(b);
      case Pieces.farolCobre:
        _copperLantern(b);
      case Pieces.veletaCobre:
        _vaneMast(b);
      case Pieces.altar:
        _altar(b);
      case Pieces.hastial:
        _gable(b);
      case Pieces.corral:
        _pen(b);
      default:
        _buildV2(b, id, joints: joints);
    }
    return b.build();
  }

  // ── Piezas ─────────────────────────────────────────────────────────

  static void _floor(MeshBuilder b, {required bool stone}) {
    const half = _c / 2, top = 0.03;
    if (stone) {
      // Mortero hundido y losas irregulares encima (§15).
      box(
        b,
        Vector3(-half, -skirt, -half),
        Vector3(half, top - 0.012, half),
        _stone * 0.62,
        SurfaceMark.stone,
      );
      const cuts = [
        [-0.2, -0.2, -0.04, 0.02],
        [-0.04, -0.2, 0.2, -0.06],
        [-0.2, 0.02, -0.06, 0.2],
        [-0.06, -0.06, 0.08, 0.2],
        [0.08, -0.06, 0.2, 0.2],
      ];
      for (var k = 0; k < cuts.length; k++) {
        final q = cuts[k];
        _rough(
          b,
          Vector3(q[0] + 0.006, 0, q[1] + 0.006),
          Vector3(q[2] - 0.006, top - 0.004 * (k % 3), q[3] - 0.006),
          _stone * (0.9 + 0.06 * (k % 3)),
          SurfaceMark.stone,
          31 + k,
          jitter: 0.22,
          keepBottom: true,
        );
      }
      return;
    }
    // Vigas debajo y tablas a lo largo de x con las juntas salteadas.
    box(
      b,
      Vector3(-half, -skirt, -half + 0.02),
      Vector3(half, 0, -half + 0.06),
      _woodDark,
      SurfaceMark.bark,
    );
    box(
      b,
      Vector3(-half, -skirt, half - 0.06),
      Vector3(half, 0, half - 0.02),
      _woodDark,
      SurfaceMark.bark,
    );
    // El forro: entre tabla y tabla no se ve para el otro lado.
    box(b, Vector3(-half, 0.006, -half), Vector3(half, 0.014, half),
        _woodDark * 0.8, SurfaceMark.bark);
    const n = 5;
    for (var k = 0; k < n; k++) {
      final z0 = -half + k * _c / n + 0.003, z1 = z0 + _c / n - 0.006;
      final cut = -0.12 + 0.24 * _hash(k, 7);
      final t = top - 0.004 * (k % 2);
      for (final (x0, x1, seg) in [
        (-half, cut - 0.003, 0),
        (cut + 0.003, half, 1),
      ]) {
        _rough(
          b,
          Vector3(x0, 0, z0),
          Vector3(x1, t, z1),
          _plankTint(k * 2 + seg),
          SurfaceMark.bark,
          k * 2 + seg,
          jitter: 0.08,
          keepBottom: true,
        );
      }
    }
  }

  /// Un poste de tronco: prisma de 6 caras, más fino arriba (§15).
  static void _post(
    MeshBuilder b,
    double x,
    double z,
    double top, {
    double w = 0.028,
    Vector3? color,
    bool pointed = false,
    // Las paredes, desde su pie (sin faldón, §2.4 de v3).
    double bottom = -skirt,
  }) {
    final col = color ?? _woodDark;
    final b2 = MeshBuilder();
    _cylinder(b2, w * 1.1, w * 0.92, bottom, top, 6, col, SurfaceMark.bark);
    if (pointed) {
      for (var k = 0; k < 6; k++) {
        final a0 = k * math.pi / 3, a1 = (k + 1) * math.pi / 3;
        final p0 = Vector3(
          math.cos(a0) * w * 0.92,
          top,
          math.sin(a0) * w * 0.92,
        );
        final p1 = Vector3(
          math.cos(a1) * w * 0.92,
          top,
          math.sin(a1) * w * 0.92,
        );
        _triOut(
          b2,
          p0,
          p1,
          Vector3(0, top + w * 1.6, 0),
          Vector3(0, top, 0),
          col * 1.08,
          SurfaceMark.bark,
        );
      }
    }
    _appendTransformed(b, b2.build(), Matrix4.translationValues(x, 0, z));
  }

  /// Tablas horizontales de [y0] a [y1]: cada una apenas torcida, de
  /// tono distinto (§15).
  static void _planks(
    MeshBuilder b,
    double x0,
    double x1,
    double y0,
    double y1, {
    double t = 0.022,
    int seed = 0,
  }) {
    const rows = 5;
    final dy = (y1 - y0) / rows;
    // El forro: por las juntas no se ve para el otro lado.
    box(b, Vector3(x0, y0, -0.004), Vector3(x1, y1, 0.004), _woodDark * 0.8,
        SurfaceMark.bark);
    for (var k = 0; k < rows; k++) {
      final ya = y0 + k * dy, yb = ya + dy - 0.005;
      final off = (k.isEven ? 0.003 : -0.003);
      _rough(
        b,
        Vector3(x0, ya, -t + off),
        Vector3(x1, yb, t + off),
        _plankTint(k + seed * 5),
        SurfaceMark.bark,
        k + seed * 5,
        jitter: 0.1,
      );
    }
  }

  /// Tono de la tabla [k]: entre madera clara y oscura, sin repetirse.
  static Vector3 _plankTint(int k) {
    final h = _hash(k, 3);
    return _wood * (1 - h) * 0.9 + _woodLight * h * 0.9 + _woodDark * 0.1;
  }

  /// La pared de tablas. Sin faldón bajo el pie (§2.4 de v3); la solera
  /// y la viga solo donde no hay otra pared apilada ([joints]).
  static void _wall(MeshBuilder b, {int joints = 0}) {
    const half = _c / 2;
    final below = joints & WallJoints.below != 0;
    final above = joints & WallJoints.above != 0;
    if (!below) _sill(b, -half, half);
    _planks(b, -half + 0.02, half - 0.02, below ? 0 : 0.02,
        above ? _h : _h - 0.03);
    _post(b, -half, 0, _h, bottom: 0);
    _post(b, half, 0, _h, bottom: 0);
    if (!above) _beam(b);
  }

  /// La solera de una pared de madera, de [x0] a [x1], sobre su pie.
  static void _sill(MeshBuilder b, double x0, double x1) => box(
        b,
        Vector3(x0, 0, -0.03),
        Vector3(x1, 0.02, 0.03),
        _woodDark,
        SurfaceMark.bark,
      );

  /// La viga de arriba de una pared de madera de un nivel.
  static void _beam(MeshBuilder b) {
    const half = _c / 2;
    box(
      b,
      Vector3(-half - 0.01, _h - 0.035, -0.032),
      Vector3(half + 0.01, _h, 0.032),
      _woodDark,
      SurfaceMark.bark,
    );
  }

  static void _stoneWall(MeshBuilder b) {
    const half = _c / 2, rows = 5, t = 0.034;
    // Mortero hundido y piedras irregulares por hileras (§15).
    box(
      b,
      Vector3(-half, 0, -t + 0.006),
      Vector3(half, _h - 0.01, t - 0.006),
      _stone * 0.58,
      SurfaceMark.stone,
    );
    final dy = _h / rows;
    for (var k = 0; k < rows; k++) {
      final ya = k * dy, yb = ya + dy - 0.006;
      // 3 o 4 piedras por hilera, de largos distintos y juntas salteadas.
      final n = 3 + (k % 2);
      final cuts = <double>[-half];
      for (var i = 1; i < n; i++) {
        cuts.add(-half + _c * (i + (_hash(k * 7 + i, 5) - 0.5) * 0.5) / n);
      }
      cuts.add(half);
      for (var i = 0; i < n; i++) {
        final sh = 0.86 + 0.16 * _hash(k * 11 + i, 9);
        _rough(
          b,
          Vector3(cuts[i] + 0.004, ya, -t),
          Vector3(cuts[i + 1] - 0.004, yb, t),
          _stone * sh,
          SurfaceMark.stone,
          k * 13 + i,
          jitter: 0.2,
        );
      }
    }
  }

  static void _window(MeshBuilder b, {int joints = 0}) {
    const half = _c / 2, lo = 0.16, hi = 0.33, side = 0.09;
    final below = joints & WallJoints.below != 0;
    final above = joints & WallJoints.above != 0;
    if (!below) _sill(b, -half, half);
    _planks(b, -half + 0.02, half - 0.02, below ? 0 : 0.02, lo, seed: 1);
    _planks(b, -half + 0.02, half - 0.02, hi, above ? _h : _h - 0.03,
        seed: 2);
    _planks(b, -half + 0.02, -side, lo, hi, seed: 3);
    _planks(b, side, half - 0.02, lo, hi, seed: 4);
    // Marco y cruz del vidrio (abierto: se ve adentro).
    box(
      b,
      Vector3(-side, lo - 0.012, -0.034),
      Vector3(side, lo, 0.034),
      _woodLight,
      SurfaceMark.bark,
    );
    box(
      b,
      Vector3(-0.006, lo, -0.008),
      Vector3(0.006, hi, 0.008),
      _woodDark,
      SurfaceMark.bark,
    );
    box(
      b,
      Vector3(-side, (lo + hi) / 2 - 0.006, -0.008),
      Vector3(side, (lo + hi) / 2 + 0.006, 0.008),
      _woodDark,
      SurfaceMark.bark,
    );
    // Postigos abiertos a los lados.
    for (final s in [-1.0, 1.0]) {
      final x0 = s * (side + 0.002), x1 = s * (side + 0.07);
      box(
        b,
        Vector3(math.min(x0, x1), lo, 0.03),
        Vector3(math.max(x0, x1), hi, 0.042),
        _shutter,
        SurfaceMark.plain,
      );
    }
    _post(b, -half, 0, _h, bottom: 0);
    _post(b, half, 0, _h, bottom: 0);
    if (!above) _beam(b);
  }

  static void _door(MeshBuilder b, {int joints = 0}) {
    const half = _c / 2, open = 0.11, top = 0.32;
    final below = joints & WallJoints.below != 0;
    final above = joints & WallJoints.above != 0;
    if (!below) {
      _sill(b, -half, -open);
      _sill(b, open, half);
    }
    final y0 = below ? 0.0 : 0.02, y1 = above ? _h : _h - 0.03;
    _planks(b, -half + 0.02, -open, y0, y1);
    _planks(b, open, half - 0.02, y0, y1);
    _planks(b, -open, open, top, y1);
    _post(b, -open, 0, top, w: 0.016, color: _woodLight, bottom: 0);
    _post(b, open, 0, top, w: 0.016, color: _woodLight, bottom: 0);
    _post(b, -half, 0, _h, bottom: 0);
    _post(b, half, 0, _h, bottom: 0);
    if (!above) _beam(b);
    // La hoja va aparte ([doorLeaf]): se abre y se cierra (§7.3).
  }

  /// La hoja de la puerta (de [Pieces.puerta]): bisagra en el origen, a
  /// lo largo de +x, en unidades de modelo.
  static MeshBuilder _doorPanel() {
    const open = doorOpen, top = 0.32;
    final panel = MeshBuilder();
    box(
      panel,
      Vector3(0, 0.005, -0.009),
      Vector3(2 * open - 0.01, top - 0.006, 0.009),
      _cloth * 0.55 + _wood * 0.5,
      SurfaceMark.plain,
    );
    box(
      panel,
      Vector3(2 * open - 0.04, 0.15, 0.009),
      Vector3(2 * open - 0.028, 0.17, 0.018),
      _iron,
      SurfaceMark.plain,
    );
    return panel;
  }

  /// Medio hueco de la puerta de madera (modelo).
  static const doorOpen = 0.11;

  /// La hoja de una puerta (`construccion.md` §7.3), en unidades de
  /// modelo: se dibuja con [leafPose] sobre la matriz de la pieza.
  static MeshArrays doorLeaf(String id) => switch (id) {
        Pieces.puertaRedonda => v2RoundDoorLeaf().build(),
        Pieces.veletaCobre => _vaneArrow().build(),
        _ => _doorPanel().build(),
      };

  /// Dónde va la hoja en el marco de la pieza (modelo): cerrada, en el
  /// hueco; abierta, girada hacia adentro (−z).
  static Matrix4 leafPose(String id, {required bool open}) =>
      leafPoseAt(id, open ? leafOpen : 0.0);

  /// Cuánto gira la hoja abierta (radianes).
  static const leafOpen = 1.45;

  /// La hoja girada [a] radianes (0 cerrada, [leafOpen] abierta): para
  /// la que se abre de a poco (las casas de aldea, `aldeas_y_liga.md`
  /// §16.3).
  static Matrix4 leafPoseAt(String id, double a) {
    if (id == Pieces.puertaRedonda) {
      const r = v2RoundDoorRadius, cy = v2RoundDoorCenter;
      return Matrix4.translationValues(-r, cy, 0)
        ..rotateY(a)
        ..translateByDouble(r, 0.0, 0.0, 1.0);
    }
    return Matrix4.translationValues(-doorOpen, 0, 0)..rotateY(a);
  }

  static void _roof(MeshBuilder b) {
    // Un faldón: bajo en −z (con alero), alto en +z (el caballete, que
    // encaja con el faldón de la celda vecina girado 180°).
    const half = _c / 2, over = 0.07, rise = 0.24, t = 0.05;
    final lowY = _h - 0.02, highY = _h + rise;
    final z0 = -half - over, z1 = half;
    Vector3 p(double x, double z, double dy) {
      final k = (z - z0) / (z1 - z0);
      return Vector3(x, lowY + (highY - lowY) * k + dy, z);
    }

    // Tres capas de paja escalonadas (se ve el borde de cada una).
    const layers = 3;
    for (var l = 0; l < layers; l++) {
      final za = z0 + (z1 - z0) * l / layers - 0.02,
          zb = z0 + (z1 - z0) * (l + 1) / layers;
      final col = l.isEven ? _straw : _straw * 0.93 + _strawDark * 0.07;
      _slab(
        b,
        [
          p(-half - 0.02, za, 0.012 * (layers - l)),
          p(half + 0.02, za, 0.012 * (layers - l)),
          p(half + 0.02, zb, 0),
          p(-half - 0.02, zb, 0),
        ],
        t,
        col,
      );
    }
    // Viga del caballete.
    box(
      b,
      Vector3(-half - 0.02, highY - 0.01, half - 0.025),
      Vector3(half + 0.02, highY + 0.035, half + 0.005),
      _woodDark,
      SurfaceMark.bark,
    );
    // Fleco de mechones colgando del alero, de largos distintos (§15).
    const tufts = 9;
    final eave = p(0, z0, 0.012 * layers);
    for (var k = 0; k < tufts; k++) {
      final xa = -half - 0.02 + (_c + 0.04) * k / tufts;
      final xb = xa + (_c + 0.04) / tufts;
      final drop = 0.035 + 0.03 * _hash(k, 21);
      final a = Vector3(xa, eave.y, z0), c = Vector3(xb, eave.y, z0);
      final tip = Vector3(
        (xa + xb) / 2 + 0.006 * (_hash(k, 4) - 0.5),
        eave.y - drop,
        z0 - 0.012,
      );
      final back = Vector3((xa + xb) / 2, eave.y - 0.01, z0 + 0.03);
      final col = _straw * (0.9 + 0.12 * _hash(k, 8));
      _triOut(b, a, c, tip, back, col, SurfaceMark.bark);
      _triOut(b, a, tip, back, c, col * 0.85, SurfaceMark.bark);
      _triOut(b, c, back, tip, a, col * 0.85, SurfaceMark.bark);
    }
  }

  /// Hastial: la pared del costado bajo el techo (§15). Tablas hasta el
  /// alto de pared y un triángulo que sube de −x a +x siguiendo el faldón
  /// de paja (que sube de −z a +z en su celda).
  static void _gable(MeshBuilder b) {
    const half = _c / 2, rise = 0.22, t = 0.02;
    _wall(b);
    // Tablas del triángulo: cada una un trapecio, más corta cuanto más
    // arriba.
    const rows = 4;
    double topAt(double x) => _h + rise * (x + half) / _c;
    for (var k = 0; k < rows; k++) {
      final ya = _h + rise * k / rows, yb = _h + rise * (k + 1) / rows - 0.004;
      final xa = -half + _c * k / rows + 0.01; // donde la tabla toca el faldón
      final xb = -half + _c * (k + 1) / rows;
      final col = _plankTint(40 + k);
      final f = [
        Vector3(xa, ya, -t),
        Vector3(half - 0.02, ya, -t),
        Vector3(half - 0.02, yb, -t),
        Vector3(math.min(xb, half - 0.03), math.min(yb, topAt(xb)), -t),
      ];
      final bk = [for (final v in f) Vector3(v.x, v.y, t)];
      final center = Vector3((xa + half) / 2, (ya + yb) / 2, 0);
      _quadOut(b, f, center, col, SurfaceMark.bark);
      _quadOut(b, bk, center, col, SurfaceMark.bark);
      for (var i = 0; i < 4; i++) {
        final j = (i + 1) % 4;
        _quadOut(
          b,
          [f[i], f[j], bk[j], bk[i]],
          center,
          col * 0.85,
          SurfaceMark.bark,
        );
      }
    }
    // Viga inclinada bajo el faldón y poste del lado alto.
    final lo = Vector3(-half - 0.01, _h, 0),
        hi = Vector3(half + 0.01, _h + rise, 0);
    final up = Vector3(-rise, _c, 0)..normalize();
    const w = 0.022;
    final side = Vector3(0, 0, 0.026);
    final beam = [lo - side, hi - side, hi + side, lo + side];
    final top = [for (final v in beam) v + up * w];
    final mid = (lo + hi) * 0.5 + up * (w / 2);
    _quadOut(b, top, mid, _woodDark * 1.05, SurfaceMark.bark);
    _quadOut(b, beam, mid, _woodDark * 0.8, SurfaceMark.bark);
    for (var i = 0; i < 4; i++) {
      final j = (i + 1) % 4;
      _quadOut(
        b,
        [beam[i], beam[j], top[j], top[i]],
        mid,
        _woodDark,
        SurfaceMark.bark,
      );
    }
    _post(b, half, 0, _h + rise, bottom: 0);
  }

  static void _fence(MeshBuilder b) {
    const half = _c / 2;
    _post(b, -half + 0.02, 0, 0.2, w: 0.018, pointed: true);
    _post(b, half - 0.02, 0, 0.2, w: 0.018, pointed: true);
    for (final (k, y) in [(0, 0.08), (1, 0.16)]) {
      _rough(
        b,
        Vector3(-half, y - 0.012, -0.01),
        Vector3(half, y + 0.012, 0.01),
        _plankTint(60 + k),
        SurfaceMark.bark,
        60 + k,
        jitter: 0.25,
      );
    }
  }

  static void _stable(MeshBuilder b) {
    const s = 2 * _c; // de −2c a 2c: 4×4 celdas (caben las criaturas)
    const h = 0.62;
    for (final x in [-s + 0.03, s - 0.03]) {
      for (final z in [-s + 0.03, s - 0.03]) {
        _post(b, x, z, h);
      }
    }
    // Paredes bajas atrás y a los lados; el frente (+z) abierto.
    final back = MeshBuilder();
    _planks(back, -s + 0.03, s - 0.03, 0.0, 0.3, t: 0.018);
    _appendTransformed(
      b,
      back.build(),
      Matrix4.translationValues(0, 0, -s + 0.03),
    );
    for (final x in [-s + 0.03, s - 0.03]) {
      _appendTransformed(
        b,
        back.build(),
        Matrix4.translationValues(x, 0, 0)..rotateY(math.pi / 2),
      );
    }
    // Techo a dos aguas de paja, con el caballete a lo largo de x.
    const over = 0.1, rise = 0.32;
    for (final side in [-1.0, 1.0]) {
      final zEdge = side * (s + over), zTop = 0.0;
      _slab(
        b,
        [
          Vector3(-s - 0.05, h - 0.03, zEdge),
          Vector3(s + 0.05, h - 0.03, zEdge),
          Vector3(s + 0.05, h + rise, zTop),
          Vector3(-s - 0.05, h + rise, zTop),
        ],
        0.05,
        side < 0 ? _straw : _straw * 0.95,
      );
    }
    box(
      b,
      Vector3(-s - 0.05, h + rise - 0.02, -0.02),
      Vector3(s + 0.05, h + rise + 0.03, 0.02),
      _woodDark,
      SurfaceMark.bark,
    );
    // Heno y un comedero.
    box(
      b,
      Vector3(-s + 0.06, 0, -s + 0.06),
      Vector3(s - 0.06, 0.035, s - 0.2),
      _straw * 1.05,
      SurfaceMark.bark,
    );
    box(
      b,
      Vector3(-0.3, 0.0, s - 0.24),
      Vector3(0.3, 0.1, s - 0.1),
      _woodLight,
      SurfaceMark.bark,
    );
  }

  /// Mitad del hueco de la tranquera del corral (al frente, +z).
  static const penGate = 0.2;

  /// Corral (`granja.md` §6): cerca de troncos de 4×4 celdas con la
  /// tranquera abierta al frente (+z), comedero y bebedero al fondo.
  static void _pen(MeshBuilder b) {
    const s = 2 * _c - 0.03;
    // Postes cada media celda por lado; en la tranquera, dos más altos.
    for (var k = 0; k <= 8; k++) {
      final t = -s + k * (2 * s / 8);
      _post(b, t, -s, 0.2, w: 0.02, pointed: true);
      _post(b, -s, t, 0.2, w: 0.02, pointed: true);
      _post(b, s, t, 0.2, w: 0.02, pointed: true);
      if (t.abs() > penGate) _post(b, t, s, 0.2, w: 0.02, pointed: true);
    }
    for (final x in [-penGate, penGate]) {
      _post(b, x, s, 0.26, w: 0.026);
    }
    // Dos travesaños por lado (el frente, partido por la tranquera).
    void rail(double x0, double x1, double z, bool alongZ, int seed) {
      for (final (k, y) in [(0, 0.07), (1, 0.15)]) {
        final lo = alongZ
            ? Vector3(z - 0.011, y - 0.012, x0)
            : Vector3(x0, y - 0.012, z - 0.011);
        final hi = alongZ
            ? Vector3(z + 0.011, y + 0.012, x1)
            : Vector3(x1, y + 0.012, z + 0.011);
        _rough(b, lo, hi, _plankTint(70 + seed * 2 + k), SurfaceMark.bark,
            70 + seed * 2 + k,
            jitter: 0.25);
      }
    }

    rail(-s, s, -s, false, 0);
    rail(-s, s, -s, true, 1);
    rail(-s, s, s, true, 2);
    rail(-s, -penGate, s, false, 3);
    rail(penGate, s, s, false, 4);
    // Hoja de la tranquera, abierta hacia afuera.
    final leaf = MeshBuilder();
    for (final y in [0.08, 0.17]) {
      box(leaf, Vector3(0, y - 0.01, -0.008), Vector3(0.36, y + 0.01, 0.008),
          _woodLight, SurfaceMark.bark);
    }
    _appendTransformed(
      b,
      leaf.build(),
      Matrix4.translationValues(penGate, 0, s)..rotateY(-1.1),
    );
    // Comedero (heno) y bebedero (agua) al fondo.
    box(b, Vector3(-s + 0.06, 0, -s + 0.05), Vector3(-s + 0.4, 0.07, -s + 0.18),
        _wood, SurfaceMark.bark);
    box(b, Vector3(-s + 0.08, 0.07, -s + 0.07),
        Vector3(-s + 0.38, 0.09, -s + 0.16), _straw, SurfaceMark.bark);
    box(b, Vector3(s - 0.36, 0, -s + 0.05), Vector3(s - 0.06, 0.06, -s + 0.16),
        _stone, SurfaceMark.bark);
    box(b, Vector3(s - 0.34, 0.06, -s + 0.07),
        Vector3(s - 0.08, 0.065, -s + 0.14), Vector3(0.55, 0.72, 0.82),
        SurfaceMark.bark);
  }

  static void _nest(MeshBuilder b) {
    const n = 10;
    for (var k = 0; k < n; k++) {
      final a = k * 2 * math.pi / n;
      final m =
          Matrix4.translationValues(
              math.cos(a) * 0.075,
              0.025,
              math.sin(a) * 0.075,
            )
            ..rotateY(-a)
            ..rotateX(0.35);
      final stick = MeshBuilder();
      box(
        stick,
        Vector3(-0.012, -0.02, -0.035),
        Vector3(0.012, 0.02, 0.035),
        k.isEven ? _strawDark : _wood,
        SurfaceMark.bark,
      );
      _appendTransformed(b, stick.build(), m);
    }
    box(
      b,
      Vector3(-0.06, 0, -0.06),
      Vector3(0.06, 0.03, 0.06),
      _straw,
      SurfaceMark.bark,
    );
  }

  static void _chest(MeshBuilder b) {
    const hx = 0.09, hz = 0.06, h = 0.08;
    box(
      b,
      Vector3(-hx, -0.02, -hz),
      Vector3(hx, h, hz),
      _wood,
      SurfaceMark.bark,
    );
    box(
      b,
      Vector3(-hx - 0.004, h, -hz - 0.004),
      Vector3(hx + 0.004, h + 0.035, hz + 0.004),
      _woodLight,
      SurfaceMark.bark,
    );
    for (final x in [-hx + 0.03, hx - 0.03]) {
      box(
        b,
        Vector3(x - 0.008, -0.02, -hz - 0.006),
        Vector3(x + 0.008, h + 0.04, hz + 0.006),
        _iron,
        SurfaceMark.plain,
      );
    }
    box(
      b,
      Vector3(-0.012, h - 0.02, hz + 0.004),
      Vector3(0.012, h + 0.01, hz + 0.01),
      _glow * 0.8,
      SurfaceMark.plain,
    );
  }

  static void _pot(MeshBuilder b) {
    _cylinder(b, 0.045, 0.06, -0.01, 0.07, 8, _clay, SurfaceMark.plain);
    _cylinder(b, 0.064, 0.066, 0.06, 0.075, 8, _clay * 0.9, SurfaceMark.plain);
    _cylinder(b, 0.055, 0.055, 0.07, 0.072, 8, _soil, SurfaceMark.plain);
  }

  /// El farol de cobre (§5.4): un poste con brazo de cobre y una caja de
  /// vidrio con techito a cuatro aguas y verdín en los bordes.
  static void _copperLantern(MeshBuilder b) {
    _post(b, 0, 0, 0.31, w: 0.014, color: _woodDark);
    box(b, Vector3(-0.004, 0.285, -0.008), Vector3(0.075, 0.297, 0.008),
        _copper, SurfaceMark.plain);
    // Vidrio con luz.
    box(b, Vector3(0.042, 0.19, -0.022), Vector3(0.09, 0.255, 0.022), _glow,
        SurfaceMark.plain);
    // Marco: base, tapa y cuatro varillas.
    box(b, Vector3(0.036, 0.18, -0.028), Vector3(0.096, 0.19, 0.028),
        _copper, SurfaceMark.plain);
    box(b, Vector3(0.034, 0.255, -0.03), Vector3(0.098, 0.265, 0.03),
        _verdigris, SurfaceMark.plain);
    for (final (x, z) in const [
      (0.038, -0.026), (0.088, -0.026), (0.038, 0.018), (0.088, 0.018),
    ]) {
      box(b, Vector3(x, 0.19, z), Vector3(x + 0.008, 0.255, z + 0.008),
          _copper, SurfaceMark.plain);
    }
    // Techito (pirámide) y argolla.
    final apex = Vector3(0.066, 0.29, 0);
    final c = [
      Vector3(0.032, 0.265, -0.032),
      Vector3(0.1, 0.265, -0.032),
      Vector3(0.1, 0.265, 0.032),
      Vector3(0.032, 0.265, 0.032),
    ];
    for (var k = 0; k < 4; k++) {
      _tri(b, c[(k + 1) % 4], c[k], apex, _copper);
    }
  }

  /// El mástil de la veleta (§5.4): poste, cruz con los rumbos y un pomo.
  /// La flecha va aparte ([doorLeaf]) y gira con el viento.
  static void _vaneMast(MeshBuilder b) {
    _post(b, 0, 0, 0.34, w: 0.016);
    _cylinder(b, 0.006, 0.006, 0.34, 0.44, 6, _copper, SurfaceMark.plain);
    // La cruz de los rumbos (fija: el norte de la base).
    box(b, Vector3(-0.07, 0.355, -0.004), Vector3(0.07, 0.363, 0.004),
        _verdigris, SurfaceMark.plain);
    box(b, Vector3(-0.004, 0.355, -0.07), Vector3(0.004, 0.363, 0.07),
        _verdigris, SurfaceMark.plain);
    _cylinder(b, 0.012, 0.0, 0.44, 0.465, 6, _copper, SurfaceMark.plain);
  }

  /// La flecha de la veleta, en el marco de la pieza: gira en el eje del
  /// mástil a la altura [vaneHeight]; la punta en +x, la cola en −x.
  static MeshBuilder _vaneArrow() {
    final b = MeshBuilder();
    const y = vaneHeight, t = 0.003;
    box(b, Vector3(-0.09, y - t, -t), Vector3(0.08, y + t, t), _copper,
        SurfaceMark.plain);
    // Punta (dos caras) y cola ancha (dos caras).
    final tip = [
      Vector3(0.11, y, 0),
      Vector3(0.075, y + 0.022, 0),
      Vector3(0.075, y - 0.022, 0),
    ];
    _tri(b, tip[0], tip[1], tip[2], _copper);
    _tri(b, tip[0], tip[2], tip[1], _copper);
    final tail = [
      Vector3(-0.06, y, 0),
      Vector3(-0.11, y + 0.045, 0),
      Vector3(-0.12, y - 0.03, 0),
    ];
    _tri(b, tail[0], tail[1], tail[2], _verdigris);
    _tri(b, tail[0], tail[2], tail[1], _verdigris);
    return b;
  }

  /// Un triángulo plano (a, b, c antihorario visto de frente).
  static void _tri(
      MeshBuilder m, Vector3 a, Vector3 b, Vector3 c, Vector3 color) {
    final n = (b - a).cross(c - a);
    if (n.length2 < 1e-16) return;
    n.normalize();
    m.triangle(m.vertex(a, n, color, SurfaceMark.plain),
        m.vertex(b, n, color, SurfaceMark.plain),
        m.vertex(c, n, color, SurfaceMark.plain));
  }

  /// Alto de la flecha de la veleta (modelo).
  static const vaneHeight = 0.405;

  /// Dónde va la flecha de la veleta: girada [angle] (radianes, desde +x
  /// de la pieza hacia −z) sobre el mástil.
  static Matrix4 vanePose(double angle) => Matrix4.rotationY(angle);

  static void _lantern(MeshBuilder b) {
    _post(b, 0, 0, 0.3, w: 0.014);
    box(
      b,
      Vector3(-0.004, 0.27, -0.01),
      Vector3(0.07, 0.285, 0.01),
      _woodDark,
      SurfaceMark.bark,
    );
    box(
      b,
      Vector3(0.04, 0.19, -0.024),
      Vector3(0.088, 0.25, 0.024),
      _glow,
      SurfaceMark.plain,
    );
    box(
      b,
      Vector3(0.036, 0.25, -0.028),
      Vector3(0.092, 0.262, 0.028),
      _iron,
      SurfaceMark.plain,
    );
    box(
      b,
      Vector3(0.036, 0.18, -0.028),
      Vector3(0.092, 0.19, 0.028),
      _iron,
      SurfaceMark.plain,
    );
  }

  static void _altar(MeshBuilder b) {
    box(
      b,
      Vector3(-0.14, -0.05, -0.1),
      Vector3(0.14, 0.04, 0.1),
      _stone * 0.85,
      SurfaceMark.stone,
    );
    box(
      b,
      Vector3(-0.1, 0.04, -0.07),
      Vector3(0.1, 0.09, 0.07),
      _stone,
      SurfaceMark.stone,
    );
    for (final x in [-0.08, 0.08]) {
      box(
        b,
        Vector3(x - 0.02, 0.09, -0.02),
        Vector3(x + 0.02, 0.33, 0.02),
        _stone * 0.95,
        SurfaceMark.stone,
      );
    }
    box(
      b,
      Vector3(-0.11, 0.33, -0.025),
      Vector3(0.11, 0.37, 0.025),
      _stone,
      SurfaceMark.stone,
    );
    // Banderines de carrera.
    box(
      b,
      Vector3(-0.06, 0.24, -0.004),
      Vector3(0.06, 0.32, 0.004),
      _cloth,
      SurfaceMark.plain,
    );
  }

  // ── Plantas (§10) ──────────────────────────────────────────────────

  /// Hojas de la planta madura (escala 1, ~0,13 u de alto): tarjetas de
  /// hojas con el recorte de la escenografía (`LeafShape.frond`).
  static MeshArrays plantLeaves() {
    final b = MeshBuilder();
    final green = Vector3(0.38, 0.62, 0.3);
    const n = 6;
    for (var k = 0; k < n; k++) {
      final a = k * 2 * math.pi / n + 0.3;
      final len = 0.07 + 0.015 * (k % 3);
      final tilt = 0.75 + 0.15 * (k % 2);
      final dir = Vector3(math.cos(a), 0, math.sin(a));
      final side = Vector3(-dir.z, 0, dir.x);
      final base = Vector3(0, 0.07, 0);
      final tip =
          base +
          dir * (len * math.cos(tilt)) +
          Vector3(0, len * math.sin(tilt), 0);
      final w = side * 0.025;
      final up = (tip - base).cross(side)..normalize();
      final seed = k % leafSeeds;
      final corners = [
        (base - w, -1.0, -1.0),
        (base + w, -1.0, 1.0),
        (tip + w, 1.0, 1.0),
        (tip - w, 1.0, -1.0),
      ];
      final ids = [
        for (final (p, x, y) in corners)
          b.vertex(
            p,
            up,
            green * (0.9 + 0.1 * (k % 2)),
            SurfaceMark.leaves,
            u: leafUv(x, y, LeafShape.frond, seed).$1,
            v: leafUv(x, y, LeafShape.frond, seed).$2,
          ),
      ];
      b
        ..triangle(ids[0], ids[1], ids[2])
        ..triangle(ids[0], ids[2], ids[3])
        ..triangle(ids[0], ids[2], ids[1])
        ..triangle(ids[0], ids[3], ids[2]);
    }
    // Tallo.
    _cylinder(b, 0.006, 0.006, 0.07, 0.12, 5, green * 0.8, SurfaceMark.plain);
    return b.build();
  }

  /// El fruto o la flor, blanco: el color de cada planta va en el tono de
  /// la instancia.
  static MeshArrays plantFruit() {
    final b = MeshBuilder();
    final white = Vector3(1, 1, 1);
    for (var k = 0; k < 3; k++) {
      final a = k * 2.1;
      final c = Vector3(
        math.cos(a) * 0.022,
        0.12 + 0.012 * k,
        math.sin(a) * 0.022,
      );
      _gem(b, c, 0.016, white);
    }
    return b.build();
  }

  // ── Ayudas ─────────────────────────────────────────────────────────

  /// Una caja con sus seis caras planas.
  static void box(
    MeshBuilder b,
    Vector3 lo,
    Vector3 hi,
    Vector3 color,
    double mark,
  ) {
    final p = [
      for (var i = 0; i < 8; i++)
        Vector3(
          i & 1 == 0 ? lo.x : hi.x,
          i & 2 == 0 ? lo.y : hi.y,
          i & 4 == 0 ? lo.z : hi.z,
        ),
    ];
    // Caras (antihorario visto desde afuera) y su normal.
    const faces = [
      ([0, 4, 6, 2], -1, 0, 0),
      ([1, 3, 7, 5], 1, 0, 0),
      ([0, 1, 5, 4], 0, -1, 0),
      ([2, 6, 7, 3], 0, 1, 0),
      ([0, 2, 3, 1], 0, 0, -1),
      ([4, 5, 7, 6], 0, 0, 1),
    ];
    for (final (q, nx, ny, nz) in faces) {
      final n = Vector3(nx.toDouble(), ny.toDouble(), nz.toDouble());
      // Arriba un poco más claro (luz pintada), abajo más oscuro.
      final shade = ny > 0 ? 1.06 : (ny < 0 ? 0.8 : 1.0);
      final ids = [for (final i in q) b.vertex(p[i], n, color * shade, mark)];
      b
        ..triangle(ids[0], ids[1], ids[2])
        ..triangle(ids[0], ids[2], ids[3]);
    }
  }

  /// Un número fijo en [0, 1) para (k, salt): la misma pieza sale igual
  /// siempre.
  static double _hash(int k, int salt) {
    var h = (k * 374761393 + salt * 668265263) & 0x7fffffff;
    h = ((h ^ (h >> 13)) * 1274126177) & 0x7fffffff;
    return (h & 0xffff) / 0x10000;
  }

  /// Una caja irregular (§15): cada esquina se mete hacia adentro hasta
  /// [jitter] × su lado (nunca sale de la caja), y cada triángulo lleva su
  /// propia normal: se ve facetada, como las piedras y los troncos del
  /// mundo. Con [keepBottom] la base queda plana (apoya en el suelo).
  static void _rough(
    MeshBuilder b,
    Vector3 lo,
    Vector3 hi,
    Vector3 color,
    double mark,
    int seed, {
    double jitter = 0.15,
    bool keepBottom = false,
  }) {
    final size = hi - lo;
    final p = <Vector3>[];
    for (var i = 0; i < 8; i++) {
      final sx = i & 1 == 0 ? 1.0 : -1.0;
      final sy = i & 2 == 0 ? 1.0 : -1.0;
      final sz = i & 4 == 0 ? 1.0 : -1.0;
      final base = Vector3(
        i & 1 == 0 ? lo.x : hi.x,
        i & 2 == 0 ? lo.y : hi.y,
        i & 4 == 0 ? lo.z : hi.z,
      );
      final m = math.min(size.x, math.min(size.y, size.z));
      // Hacia adentro en los tres ejes, en proporción al lado más corto.
      final a = jitter * m;
      base.x += sx * a * _hash(seed * 8 + i, 1);
      if (!(keepBottom && i & 2 == 0)) {
        base.y += sy * a * _hash(seed * 8 + i, 2);
      }
      base.z += sz * a * _hash(seed * 8 + i, 3);
      p.add(base);
    }
    final center = (lo + hi) * 0.5;
    const faces = [
      [0, 4, 6, 2],
      [1, 3, 7, 5],
      [0, 1, 5, 4],
      [2, 6, 7, 3],
      [0, 2, 3, 1],
      [4, 5, 7, 6],
    ];
    for (var f = 0; f < 6; f++) {
      final q = faces[f];
      final shade = f == 3 ? 1.06 : (f == 2 ? 0.8 : 1.0);
      _triOut(b, p[q[0]], p[q[1]], p[q[2]], center, color * shade, mark);
      _triOut(b, p[q[0]], p[q[2]], p[q[3]], center, color * shade, mark);
    }
  }

  /// Un triángulo con la cara hacia afuera de [center] y su normal propia.
  static void _triOut(
    MeshBuilder b,
    Vector3 a,
    Vector3 c,
    Vector3 d,
    Vector3 center,
    Vector3 color,
    double mark,
  ) {
    var n = (c - a).cross(d - a);
    if (n.length2 < 1e-16) return;
    final mid = (a + c + d) / 3;
    final flip = n.dot(mid - center) < 0;
    if (flip) n = -n;
    n.normalize();
    final ids = [
      b.vertex(a, n, color, mark),
      b.vertex(flip ? d : c, n, color, mark),
      b.vertex(flip ? c : d, n, color, mark),
    ];
    b.triangle(ids[0], ids[1], ids[2]);
  }

  /// Una losa de grosor [t] bajo el cuadrilátero [top].
  static void _slab(MeshBuilder b, List<Vector3> top, double t, Vector3 color) {
    final n = (top[1] - top[0]).cross(top[3] - top[0])..normalize();
    final up = n.y < 0 ? -n : n;
    final bot = [for (final p in top) p - up * t];
    final center = Vector3.zero();
    for (final p in [...top, ...bot]) {
      center.add(p / 8);
    }
    _quadOut(b, top, center, color, SurfaceMark.bark);
    _quadOut(b, bot, center, color * 0.7, SurfaceMark.bark);
    for (var i = 0; i < 4; i++) {
      final j = (i + 1) % 4;
      _quadOut(
        b,
        [top[i], top[j], bot[j], bot[i]],
        center,
        color * 0.85,
        SurfaceMark.bark,
      );
    }
  }

  /// Un cuadrilátero con la cara hacia afuera de [center].
  static void _quadOut(
    MeshBuilder b,
    List<Vector3> q,
    Vector3 center,
    Vector3 color,
    double mark,
  ) {
    var n = (q[1] - q[0]).cross(q[2] - q[0]);
    if (n.length2 < 1e-14) n = (q[2] - q[0]).cross(q[3] - q[0]);
    if (n.length2 < 1e-14) return;
    final mid = (q[0] + q[1] + q[2] + q[3]) * 0.25;
    final order = n.dot(mid - center) >= 0 ? q : q.reversed.toList();
    final nn = n.dot(mid - center) >= 0 ? n : -n;
    nn.normalize();
    final ids = [for (final p in order) b.vertex(p, nn, color, mark)];
    b
      ..triangle(ids[0], ids[1], ids[2])
      ..triangle(ids[0], ids[2], ids[3]);
  }

  static void _cylinder(
    MeshBuilder b,
    double r0,
    double r1,
    double y0,
    double y1,
    int sides,
    Vector3 color,
    double mark,
  ) {
    for (var k = 0; k < sides; k++) {
      final a0 = k * 2 * math.pi / sides, a1 = (k + 1) * 2 * math.pi / sides;
      final p00 = Vector3(math.cos(a0) * r0, y0, math.sin(a0) * r0);
      final p01 = Vector3(math.cos(a1) * r0, y0, math.sin(a1) * r0);
      final p10 = Vector3(math.cos(a0) * r1, y1, math.sin(a0) * r1);
      final p11 = Vector3(math.cos(a1) * r1, y1, math.sin(a1) * r1);
      final n = (p11 - p00).cross(p01 - p00)..normalize();
      final out =
          n.dot(
                Vector3(
                  math.cos(a0 + 0.5 * (a1 - a0)),
                  0,
                  math.sin(a0 + 0.5 * (a1 - a0)),
                ),
              ) <
              0
          ? -n
          : n;
      final ids = [
        b.vertex(p00, out, color, mark),
        b.vertex(p10, out, color, mark),
        b.vertex(p11, out, color, mark),
        b.vertex(p01, out, color, mark),
      ];
      b
        ..triangle(ids[0], ids[1], ids[2])
        ..triangle(ids[0], ids[2], ids[3]);
      // Tapa de arriba.
      final up = Vector3(0, 1, 0);
      final c = b.vertex(Vector3(0, y1, 0), up, color, mark);
      final t0 = b.vertex(p10, up, color, mark),
          t1 = b.vertex(p11, up, color, mark);
      b.triangle(c, t1, t0);
    }
  }

  /// Un octaedro (fruto o botón facetado).
  static void _gem(MeshBuilder b, Vector3 c, double r, Vector3 color) {
    final xs = [Vector3(r, 0, 0), Vector3(-r, 0, 0)];
    final ys = [Vector3(0, r * 1.2, 0), Vector3(0, -r, 0)];
    final zs = [Vector3(0, 0, r), Vector3(0, 0, -r)];
    for (final x in xs) {
      for (final y in ys) {
        for (final z in zs) {
          final p = [c + x, c + y, c + z];
          var n = (p[1] - p[0]).cross(p[2] - p[0]);
          final out = (p[0] + p[1] + p[2]) / 3 - c;
          final tri = n.dot(out) >= 0 ? p : [p[0], p[2], p[1]];
          if (n.dot(out) < 0) n = -n;
          n.normalize();
          final ids = [
            for (final v in tri) b.vertex(v, n, color, SurfaceMark.plain),
          ];
          b.triangle(ids[0], ids[1], ids[2]);
        }
      }
    }
  }

  /// Copia [m] tal cual en [b] (los marcos de 2b, en `WallHoleMeshes`).
  static void appendMesh(MeshBuilder b, MeshArrays m) =>
      _appendTransformed(b, m, Matrix4.identity());

  static void _appendTransformed(MeshBuilder b, MeshArrays m, Matrix4 t) {
    final rot = t.getRotation();
    for (var k = 0; k < m.indices.length; k += 3) {
      final ids = <int>[];
      for (var j = 0; j < 3; j++) {
        final i = m.indices[k + j];
        final p = t.transformed3(m.position(i));
        final n = rot.transformed(m.normal(i))..normalize();
        ids.add(
          b.vertex(
            p,
            n,
            Vector3(m.colors[i * 4], m.colors[i * 4 + 1], m.colors[i * 4 + 2]),
            m.colors[i * 4 + 3],
            u: m.uvs[i * 2],
            v: m.uvs[i * 2 + 1],
          ),
        );
      }
      b.triangle(ids[0], ids[1], ids[2]);
    }
  }
}
