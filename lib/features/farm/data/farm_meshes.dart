import 'dart:math' as math;

import 'package:vector_math/vector_math.dart';

import '../../building/data/piece_meshes.dart';
import '../../building/domain/base_grid.dart';
import '../../scenery/data/mesh_arrays.dart';
import '../domain/plots.dart';

/// Mallas de la granja (`granja.md` §11), en el marco de su celda o de su
/// objeto: x a lo largo, y arriba, z de frente; el origen en el suelo.
/// Facetadas, con las marcas de `scenery.fmat` como las piezas.
abstract final class FarmMeshes {
  static const _c = BaseRules.cell;

  /// Tierra húmeda (#5a3d26 en pantalla al sol) y el fondo de los surcos,
  /// más oscuro. Los colores de vértice de `scenery.fmat` van en el mismo
  /// espacio que los de las piezas (la tierra de la maceta es 0,3/0,2/0,13)
  /// y la imagen sale sin corrección de gamma: el sol aclara ~×2,2 y la
  /// sombra deja ~×0,4. Con el #5a3d26 tal cual salía tostado claro
  /// (~#c8a070); pasado a lineal (d2a7113) quedaba casi en 0 y se veía
  /// negro (prueba del 2026-12-08). De ahí el #5a3d26 ×0,6.
  static final soilColor = Vector3(0.21, 0.14, 0.085);
  static final _soil = soilColor;
  static final _soilDark = Vector3(0.16, 0.105, 0.065);
  static final _wood = Vector3(0.62, 0.44, 0.27);
  static final _woodDark = Vector3(0.42, 0.28, 0.17);
  static final _straw = Vector3(0.86, 0.72, 0.4);

  /// Alto de la cara de arriba del cantero (sobre el suelo): las plantas
  /// nacen ahí.
  static const soilTop = 0.04;

  /// Tono de la tierra regada (multiplica el color): más oscura, sin
  /// llegar a negro.
  static final wetTint = Vector3(0.65, 0.6, 0.62);

  /// Tierra arada: un cantero de tierra húmeda apenas alzado
  /// ([soilTop]) con tres lomos a lo largo de x. Los bordes bajan en talud
  /// hasta el suelo (sin escalón de losa) y siguen 0,12 u bajo tierra para
  /// que no se vean huecos en pendientes suaves. Color liso
  /// (`SurfaceMark.plain`): con la marca de piedra el material le ponía
  /// vetas claras y liquen, y se leía como madera.
  static MeshArrays soil() {
    final b = MeshBuilder();
    const h = _c / 2 - 0.005, top = h - 0.05, y0 = soilTop;
    // Cara de arriba (el fondo de los surcos, el tono más oscuro).
    _quad(b, [
      Vector3(-top, y0, -top),
      Vector3(top, y0, -top),
      Vector3(top, y0, top),
      Vector3(-top, y0, top),
    ], _soilDark, Vector3(0, 1, 0));
    // Taludes: de la orilla de arriba al suelo, y abajo un faldón vertical.
    final corners = [(-1.0, -1.0), (1.0, -1.0), (1.0, 1.0), (-1.0, 1.0)];
    for (var k = 0; k < 4; k++) {
      final (ax, az) = corners[k];
      final (bx, bz) = corners[(k + 1) % 4];
      final out = Vector3((ax + bx) / 2, 0, (az + bz) / 2);
      _quad(b, [
        Vector3(ax * top, y0, az * top),
        Vector3(bx * top, y0, bz * top),
        Vector3(bx * h, 0, bz * h),
        Vector3(ax * h, 0, az * h),
      ], _soil * 0.92, out + Vector3(0, 1, 0));
      _quad(b, [
        Vector3(ax * h, 0, az * h),
        Vector3(bx * h, 0, bz * h),
        Vector3(bx * h, -0.12, bz * h),
        Vector3(ax * h, -0.12, az * h),
      ], _soilDark, out);
    }
    // Tres lomos con las caras de arriba inclinadas.
    for (var k = 0; k < 3; k++) {
      final z = -top + (k + 0.5) * (2 * top / 3);
      // Ancho a la escala de la celda (0,7 u desde la obra ×1,75).
      const w = 0.04 * BaseRules.scale, crest = y0 + 0.024, x0 = top - 0.01;
      final c = _soil * (0.96 + 0.04 * k);
      final p = [
        Vector3(-x0, y0 - 0.002, z - w),
        Vector3(x0, y0 - 0.002, z - w),
        Vector3(x0, crest, z - w * 0.25),
        Vector3(-x0, crest, z - w * 0.25),
        Vector3(-x0, crest, z + w * 0.25),
        Vector3(x0, crest, z + w * 0.25),
        Vector3(x0, y0 - 0.002, z + w),
        Vector3(-x0, y0 - 0.002, z + w),
      ];
      _quad(b, [p[0], p[1], p[2], p[3]], c * 0.92, Vector3(0, 1, -1));
      _quad(b, [p[3], p[2], p[5], p[4]], c, Vector3(0, 1, 0));
      _quad(b, [p[4], p[5], p[6], p[7]], c * 0.88, Vector3(0, 1, 1));
      // Puntas.
      _quad(b, [p[7], p[0], p[3], p[4]], c * 0.85, Vector3(-1, 0, 0));
      _quad(b, [p[1], p[6], p[5], p[2]], c * 0.85, Vector3(1, 0, 0));
    }
    // Terrones sueltos.
    final r = math.Random(17);
    for (var k = 0; k < 8; k++) {
      final x = (r.nextDouble() - 0.5) * 2 * (top - 0.03);
      final z = (r.nextDouble() - 0.5) * 2 * (top - 0.03);
      const s = 0.014;
      _clod(b, Vector3(x, y0, z), s, _soil * (k.isEven ? 1.08 : 0.9));
    }
    return b.build();
  }

  /// Un terrón: caja chica de color liso.
  static void _clod(MeshBuilder b, Vector3 at, double s, Vector3 c) {
    final lo = at + Vector3(-s, -0.004, -s), hi = at + Vector3(s, 0.016, s);
    Vector3 p(int x, int y, int z) =>
        Vector3(x == 0 ? lo.x : hi.x, y == 0 ? lo.y : hi.y, z == 0 ? lo.z : hi.z);
    _quad(b, [p(0, 1, 0), p(1, 1, 0), p(1, 1, 1), p(0, 1, 1)], c,
        Vector3(0, 1, 0));
    _quad(b, [p(0, 0, 0), p(1, 0, 0), p(1, 1, 0), p(0, 1, 0)], c * 0.85,
        Vector3(0, 0, -1));
    _quad(b, [p(0, 0, 1), p(1, 0, 1), p(1, 1, 1), p(0, 1, 1)], c * 0.85,
        Vector3(0, 0, 1));
    _quad(b, [p(0, 0, 0), p(0, 0, 1), p(0, 1, 1), p(0, 1, 0)], c * 0.8,
        Vector3(-1, 0, 0));
    _quad(b, [p(1, 0, 0), p(1, 0, 1), p(1, 1, 1), p(1, 1, 0)], c * 0.8,
        Vector3(1, 0, 0));
  }

  /// Jaula trampa (`granja.md` §5.4): base de tablas, barrotes de palo y
  /// una puerta levadiza arriba. 0,3 × 0,22 × 0,2 u.
  static MeshArrays cage() {
    final b = MeshBuilder();
    const hx = 0.15, hz = 0.11, top = 0.2, bar = 0.008;
    PieceMeshes.box(b, Vector3(-hx, 0, -hz), Vector3(hx, 0.02, hz), _woodDark,
        SurfaceMark.bark);
    PieceMeshes.box(b, Vector3(-hx, top - 0.015, -hz),
        Vector3(hx, top, hz), _wood, SurfaceMark.bark);
    for (var k = 0; k <= 6; k++) {
      final x = -hx + k * (2 * hx / 6);
      for (final z in [-hz, hz]) {
        PieceMeshes.box(b, Vector3(x - bar, 0.02, z - bar),
            Vector3(x + bar, top - 0.015, z + bar), _wood, SurfaceMark.bark);
      }
    }
    for (var k = 1; k < 4; k++) {
      final z = -hz + k * (2 * hz / 4);
      PieceMeshes.box(b, Vector3(-hx - bar, 0.02, z - bar),
          Vector3(-hx + bar, top - 0.015, z + bar), _wood, SurfaceMark.bark);
    }
    // Puerta levadiza (al frente, +x) y un poco de paja de cebo.
    PieceMeshes.box(b, Vector3(hx - 0.01, 0.02, -hz + 0.01),
        Vector3(hx + 0.01, top - 0.02, hz - 0.01), _woodDark,
        SurfaceMark.bark);
    PieceMeshes.box(b, Vector3(-0.05, 0.02, -0.04), Vector3(0.03, 0.035, 0.05),
        _straw, SurfaceMark.bark);
    return b.build();
  }

  /// Estaca para arar (`granja.md` §9.2): un palito con una cinta roja,
  /// 0,26 u de alto, en el centro de la celda.
  static MeshArrays stake() {
    final b = MeshBuilder();
    const w = 0.012, top = 0.26;
    PieceMeshes.box(b, Vector3(-w, -0.04, -w), Vector3(w, top, w), _wood,
        SurfaceMark.bark);
    _box(b, Vector3(-w - 0.003, top - 0.06, -w - 0.003),
        Vector3(w + 0.003, top - 0.035, w + 0.003), _ribbon);
    _box(b, Vector3(w, top - 0.058, -0.004), Vector3(w + 0.05, top - 0.04, 0.004),
        _ribbon);
    return b.build();
  }

  static final _ribbon = Vector3(0.7, 0.16, 0.12);

  /// Un lado del borde de la huerta (`granja.md` §4.7): una tabla baja a
  /// lo largo de x (de −c/2 a c/2, el lado de la celda) entre dos postes,
  /// [BedBorder.height] de alto, con la tabla y los postes metidos en el
  /// suelo. Los postes de las esquinas se solapan con los del lado vecino.
  static MeshArrays border() {
    final b = MeshBuilder();
    const h = _c / 2, top = BedBorder.height, t = 0.014, p = 0.022;
    for (final x in [-h, h]) {
      PieceMeshes.box(b, Vector3(x - p, -0.1, -p), Vector3(x + p, top + 0.02, p),
          _woodDark, SurfaceMark.bark);
    }
    // La tabla baja hasta dentro del suelo (faldón): en una loma no queda
    // hueco debajo (§4.7).
    PieceMeshes.box(b, Vector3(-h + p, -0.08, -t), Vector3(h - p, top - 0.01, t),
        _wood, SurfaceMark.bark);
    // Una tabla de arriba más oscura, como en el corral.
    PieceMeshes.box(b, Vector3(-h + p, top - 0.035, -t - 0.004),
        Vector3(h - p, top - 0.01, t + 0.004), _woodDark * 1.1, SurfaceMark.bark);
    return b.build();
  }

  /// Caja de color liso.
  static void _box(MeshBuilder b, Vector3 lo, Vector3 hi, Vector3 c) {
    Vector3 p(int x, int y, int z) =>
        Vector3(x == 0 ? lo.x : hi.x, y == 0 ? lo.y : hi.y, z == 0 ? lo.z : hi.z);
    _quad(b, [p(0, 1, 0), p(1, 1, 0), p(1, 1, 1), p(0, 1, 1)], c,
        Vector3(0, 1, 0));
    _quad(b, [p(0, 0, 0), p(1, 0, 0), p(1, 0, 1), p(0, 0, 1)], c * 0.7,
        Vector3(0, -1, 0));
    _quad(b, [p(0, 0, 0), p(1, 0, 0), p(1, 1, 0), p(0, 1, 0)], c * 0.85,
        Vector3(0, 0, -1));
    _quad(b, [p(0, 0, 1), p(1, 0, 1), p(1, 1, 1), p(0, 1, 1)], c * 0.85,
        Vector3(0, 0, 1));
    _quad(b, [p(0, 0, 0), p(0, 0, 1), p(0, 1, 1), p(0, 1, 0)], c * 0.8,
        Vector3(-1, 0, 0));
    _quad(b, [p(1, 0, 0), p(1, 0, 1), p(1, 1, 1), p(1, 1, 0)], c * 0.8,
        Vector3(1, 0, 0));
  }

  /// Una cara plana de 4 esquinas, vista desde [out] (el lado de afuera):
  /// antihoraria como las cajas de `PieceMeshes.box`.
  static void _quad(MeshBuilder b, List<Vector3> q, Vector3 color,
      Vector3 out, [double mark = SurfaceMark.plain]) {
    var n = (q[1] - q[0]).cross(q[2] - q[0]);
    if (n.dot(out) < 0) {
      q = q.reversed.toList();
      n = -n;
    }
    n.normalize();
    final ids = [for (final p in q) b.vertex(p, n, color, mark)];
    b
      ..triangle(ids[0], ids[1], ids[2])
      ..triangle(ids[0], ids[2], ids[3]);
  }
}
