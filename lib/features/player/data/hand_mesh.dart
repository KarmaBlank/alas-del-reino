import 'dart:math' as math;

import 'package:vector_math/vector_math.dart';

import '../../mount/data/mesh_arrays.dart';

/// Las manos de la vista en 1.ª persona (`combate.md` §18.24), como
/// mallas planas con la luz **horneada** en el color de cada cara: la
/// vista se dibuja sin luz del mundo (a contraluz salía negra), así que
/// la forma la dan estos tonos. Ejes del brazo: el puño en el origen,
/// los dedos hacia +Z, el codo hacia −Z, el dorso hacia +Y. Unidades de
/// la malla (las escala la vista). Dart puro.
abstract final class HandMesh {
  /// De dónde viene la luz horneada (ejes del brazo): de arriba y de la
  /// cámara (que mira el puño desde atrás, −Z).
  static final Vector3 light = Vector3(0.35, 0.75, -0.55)..normalize();

  /// Lo más oscuro de una cara de espaldas a la luz (0–1).
  static const ambient = 0.45;

  /// El tono de una cara con normal [n].
  static double shade(Vector3 n) =>
      ambient + (1 - ambient) * math.max(0.0, n.dot(light));

  /// Una caja de [lo] a [hi] con [c] y su luz por cara.
  static void box(MeshArrays m, Vector3 lo, Vector3 hi, Vector3 c) {
    Vector3 p(int i) => Vector3(i & 1 == 0 ? lo.x : hi.x,
        i & 2 == 0 ? lo.y : hi.y, i & 4 == 0 ? lo.z : hi.z);
    for (final f in const [
      [0, 2, 3, 1], [4, 5, 7, 6], [0, 1, 5, 4],
      [2, 6, 7, 3], [0, 4, 6, 2], [1, 3, 7, 5],
    ]) {
      _quad(m, p(f[0]), p(f[1]), p(f[2]), p(f[3]), c);
    }
  }

  /// Un tubo de [sides] lados a lo largo de Z, de [z0] (radio [r0]) a
  /// [z1] (radio [r1]), con tapas.
  static void tube(MeshArrays m, double z0, double z1, double r0, double r1,
      Vector3 c,
      {int sides = 8, double x = 0, double y = 0}) {
    Vector3 at(int k, double z, double r) {
      final a = (k + 0.5) / sides * 2 * math.pi;
      return Vector3(x + math.cos(a) * r, y + math.sin(a) * r, z);
    }

    final mid = Vector3(x, y, (z0 + z1) / 2);
    for (var k = 0; k < sides; k++) {
      final a0 = at(k, z0, r0), a1 = at(k + 1, z0, r0);
      final b0 = at(k, z1, r1), b1 = at(k + 1, z1, r1);
      final out = (a0 + b1) / 2 - mid..z = 0;
      _tri(m, a0, a1, b1, c, out: out);
      _tri(m, a0, b1, b0, c, out: out);
    }
    final c0 = Vector3(x, y, z0), c1 = Vector3(x, y, z1);
    final s0 = Vector3(0, 0, z0 - z1), s1 = Vector3(0, 0, z1 - z0);
    for (var k = 0; k < sides; k++) {
      _tri(m, c0, at(k + 1, z0, r0), at(k, z0, r0), c, out: s0);
      _tri(m, c1, at(k, z1, r1), at(k + 1, z1, r1), c, out: s1);
    }
  }

  static void _quad(
      MeshArrays m, Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 col) {
    _tri(m, a, b, c, col);
    _tri(m, a, c, d, col);
  }

  static void _tri(MeshArrays m, Vector3 a, Vector3 b, Vector3 c, Vector3 col,
      {Vector3? out}) {
    final n = (b - a).cross(c - a);
    if (n.length2 < 1e-20) return;
    // Hacia afuera (antihorario visto desde afuera).
    if (out != null && n.dot(out) < 0) {
      final t = b;
      b = c;
      c = t;
      n.negate();
    }
    n.normalize();
    final k = col * shade(n);
    m.tri(a, b, c, k, k, k);
  }

  /// Los cuatro dedos: su centro en x y su ancho.
  static const fingerX = [-0.0066, -0.0022, 0.0022, 0.0066];
  static const fingerW = 0.0039;

  /// El puño cerrado: la palma y cuatro dedos que envuelven el mango en
  /// tres tramos (nudillos arriba al frente, el medio bajando por delante
  /// y las puntas recogidas abajo), alternando dos tonos para que se lea
  /// cada dedo. El pulgar va aparte ([thumb]).
  static MeshArrays fist(Vector3 skin, Vector3 finger) {
    final m = MeshArrays();
    box(m, Vector3(-0.009, -0.0095, -0.012), Vector3(0.009, 0.0095, 0.004),
        skin);
    for (var i = 0; i < 4; i++) {
      final x = fingerX[i], h = fingerW / 2;
      final c = i.isEven ? finger : skin * 0.94;
      box(m, Vector3(x - h, 0.002, 0.003), Vector3(x + h, 0.0098, 0.0115), c);
      box(m, Vector3(x - h * 0.95, -0.0075, 0.0085),
          Vector3(x + h * 0.95, 0.0035, 0.0145), c);
      box(m, Vector3(x - h * 0.9, -0.0098, 0.002),
          Vector3(x + h * 0.9, -0.0045, 0.0095), c * 0.92);
    }
    return m;
  }

  /// El pulgar: cruza por delante de los dedos desde el costado de
  /// adentro (origen en su base; el costado lo pone la vista).
  static MeshArrays thumb(Vector3 skin) {
    final m = MeshArrays();
    box(m, Vector3(-0.003, -0.0035, -0.006), Vector3(0.003, 0.0035, 0.004),
        skin);
    box(m, Vector3(-0.0015, -0.003, 0.003), Vector3(0.0065, 0.003, 0.0085),
        skin * 0.95);
    return m;
  }

  /// Largo del antebrazo a la vista desde el puño (unidades de malla):
  /// corto, sale por el borde de la pantalla.
  static const forearmLength = 0.15;

  /// El antebrazo: un brazal de cuero con su correa clara y la manga,
  /// más fina que antes, hasta [forearmLength]: sale siempre por el borde (más corta, en el tajo se veía el corte).
  static MeshArrays forearm(Vector3 leather, Vector3 strap, Vector3 sleeve,
      {double length = forearmLength}) {
    final m = MeshArrays();
    tube(m, -0.006, -0.034, 0.0092, 0.0104, leather);
    tube(m, -0.016, -0.021, 0.0106, 0.0108, strap);
    tube(m, -0.03, -0.036, 0.0118, 0.0118, leather * 0.85);
    tube(m, -0.034, -length, 0.0112, 0.0128 + 0.01 * (length - forearmLength), sleeve);
    return m;
  }

  /// Lo más oscuro del lado en sombra de lo que llevan las manos: la luz
  /// clave contra la sombra queda ~1:2,4 (§18.26).
  static const itemAmbient = 0.42;

  /// [src] con la luz clave [toLight] (hacia la luz, en los ejes de la
  /// malla) horneada por cara sobre su color: el lado de la luz entero y
  /// el otro hasta [itemAmbient]. Las caras casi de frente a la luz
  /// suman un brillo (el filo del acero).
  static MeshArrays relit(MeshArrays src, Vector3 toLight) {
    final l = toLight.normalized();
    final p = src.positions, c = src.colors, idx = src.indices;
    final stride = c.length ~/ (p.length ~/ 3);
    final m = MeshArrays();
    Vector3 v(int i) => Vector3(p[3 * i], p[3 * i + 1], p[3 * i + 2]);
    Vector3 col(int i) =>
        Vector3(c[stride * i], c[stride * i + 1], c[stride * i + 2]);
    for (var k = 0; k + 2 < idx.length; k += 3) {
      final a = v(idx[k]), b = v(idx[k + 1]), d = v(idx[k + 2]);
      final n = (b - a).cross(d - a);
      if (n.length2 < 1e-24) continue;
      n.normalize();
      final lambert = math.max(0.0, n.dot(l));
      final k1 = itemAmbient + (1 - itemAmbient) * lambert;
      final shine = math.pow(lambert, 12).toDouble() * 0.25;
      Vector3 lit(Vector3 x) =>
          Vector3(x.x * k1 + shine, x.y * k1 + shine, x.z * k1 + shine);
      m.tri(a, b, d, lit(col(idx[k])), lit(col(idx[k + 1])),
          lit(col(idx[k + 2])));
    }
    return m;
  }
}
