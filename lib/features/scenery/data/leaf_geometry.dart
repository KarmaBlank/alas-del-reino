import 'dart:math' as math;

import 'package:vector_math/vector_math.dart';

import 'mesh_arrays.dart';

/// Especies de hoja (`scenery_v2.md` §26.1).
enum LeafKind { oak, pointed, needle }

/// Parámetros de una hoja: el contorno sale de una curva y la forma 3D
/// de un pliegue en el nervio y una curva a lo largo (§26.1).
///
/// El medio ancho del contorno a la fracción `t` del largo (0 base, 1
/// punta) es
///
///     w(t) = width · sin(π·t^a)^b · lobulo(t)
///
/// donde `a` corre lo más ancho hacia la base (a < 1) o hacia la punta
/// (a > 1), `b` afila la punta (b > 1) o la redondea (b < 1), y
///
///     lobulo(t) = (1 − d) + d · |cos(π·k·t)|^0,6
///
/// recorta `k` lóbulos redondeados con senos angostos (el roble).
class LeafParams {
  const LeafParams({
    required this.width,
    required this.a,
    required this.b,
    this.lobes = 0,
    this.lobeDepth = 0,
    required this.fold,
    required this.curl,
    required this.samples,
    this.lobePoints = 4,
  });

  /// Medio ancho máximo, en fracciones del largo.
  final double width;
  final double a, b;

  /// Lóbulos por lado (`k`) y su hondura (`d`, 0–1).
  final double lobes, lobeDepth;

  /// Ángulo de cada mitad sobre el plano, en radianes (el pliegue del
  /// nervio: las dos mitades suben en V).
  final double fold;

  /// Cuánto cae la punta, en fracciones del largo (curva t²).
  final double curl;

  /// Puntos del borde por lado (sin contar base ni punta).
  final int samples;

  /// Puntos del borde por lóbulo (4 redondos; 2 en los racimos, §26.2).
  final int lobePoints;

  /// La misma hoja con otro detalle: [lobePoints] por lóbulo o, sin
  /// lóbulos ([plain]), [samples] puntos parejos (LOD de racimo, §26.2).
  LeafParams detail(
          {int? lobePoints, bool plain = false, int? samples, double widthScale = 1}) =>
      LeafParams(
        width: (plain && lobes > 0 ? width * (1 - lobeDepth * 0.4) : width) * widthScale,
        a: a, b: b,
        lobes: plain ? 0 : lobes,
        lobeDepth: plain ? 0 : lobeDepth,
        fold: fold, curl: curl,
        samples: samples ?? this.samples,
        lobePoints: lobePoints ?? this.lobePoints,
      );

  static const oak = LeafParams(
      width: 0.34, a: 1.2, b: 0.7, lobes: 3, lobeDepth: 0.3,
      fold: 0.2, curl: 0.12, samples: 5);
  static const pointed = LeafParams(
      width: 0.22, a: 0.75, b: 1.7, fold: 0.42, curl: 0.18, samples: 7);
  static const needle = LeafParams(
      width: 0.045, a: 0.5, b: 0.35, fold: 0.9, curl: 0.06, samples: 2);

  static LeafParams of(LeafKind k) => switch (k) {
        LeafKind.oak => oak,
        LeafKind.pointed => pointed,
        LeafKind.needle => needle,
      };

  /// Medio ancho a la fracción [t] del largo (en fracciones del largo).
  double halfWidth(double t) {
    if (t <= 0 || t >= 1) return 0;
    var w = width * math.pow(math.sin(math.pi * math.pow(t, a)), b);
    if (lobes > 0) {
      w *= (1 - lobeDepth) +
          lobeDepth * math.pow(math.cos(math.pi * lobes * t).abs(), 0.6);
    }
    return w.toDouble();
  }

  /// Dónde se toma el borde: parejo, [samples] puntos por lado. En las
  /// de lóbulos, 4 por lóbulo, con cada cresta y cada seno justo en un
  /// punto (los lóbulos salen redondos y no en estrella).
  List<double> edgeTs() {
    if (lobes > 0) {
      final n = (lobePoints * lobes).round();
      return [for (var j = 1; j < n; j++) j / n];
    }
    return [for (var j = 1; j <= samples; j++) j / (samples + 1)];
  }

  /// Puntos del nervio (con base y punta): pocos, para que la hoja se
  /// curve parejo a lo largo.
  static const ribTs = [0.0, 0.3, 0.65, 1.0];
}

/// Una hoja de largo 1 que nace en el origen y va hacia +x, con la cara
/// de arriba hacia +y, más un pecíolo corto hacia −x. Geometría de verdad
/// (sin recorte). Cada mitad es una tira entre el nervio (4 puntos: se
/// curva) y el borde, cosida como un cierre: `bordes + 2` triángulos por
/// lado, más 2 del pecíolo (roble 28, en punta 20, aguja 8 sin pecíolo).
///
/// La superficie de cada mitad es P(t, q) = (t, q·w(t)·sen f − c·t²,
/// ±q·w(t)·cos f), con q de 0 (nervio) a 1 (borde). La normal sale de sus
/// derivadas (∂P/∂t × ∂P/∂q): luz suave a lo largo, sin vetas de los
/// triángulos, y un quiebre neto en el nervio (cada mitad con sus propios
/// vértices): la V del pliegue la dibuja la luz sola.
MeshArrays buildLeaf(LeafParams p,
    {Vector3? color, double petiole = 0.14, List<double> rib = LeafParams.ribTs}) {
  final c = color ?? Vector3(0.24, 0.55, 0.2);
  final b = MeshBuilder();
  final (u, v) = leafUv(0, 0, LeafShape.cluster, 0);
  final sf = math.sin(p.fold), cf = math.cos(p.fold);
  Vector3 at(double t, double q, double side) {
    final w = p.halfWidth(t) * q;
    return Vector3(t, w * sf - p.curl * t * t, side * w * cf);
  }

  Vector3 normalAt(double t, double q, double side) {
    const e = 1e-3;
    final dw = (p.halfWidth((t + e).clamp(0, 1)) - p.halfWidth((t - e).clamp(0, 1))) /
        ((t + e).clamp(0, 1) - (t - e).clamp(0, 1));
    final dt = Vector3(1, q * dw * sf - 2 * p.curl * t, side * q * dw * cf);
    final dq = Vector3(0, sf, side * cf);
    final n = dt.cross(dq);
    return (n.y < 0 ? -n : n)..normalize();
  }

  for (final side in const [-1.0, 1.0]) {
    // Dos cadenas que comparten base y punta: el nervio y el borde.
    final ribPts = [for (final t in rib) (t, 0.0)];
    final edge = [(0.0, 1.0), for (final t in p.edgeTs()) (t, 1.0), (1.0, 1.0)];
    final ids = <(double, double), int>{};
    int id((double, double) k) => ids.putIfAbsent(
        k, () => b.vertex(at(k.$1, k.$2, side), normalAt(k.$1, k.$2, side), c,
            SurfaceMark.leaves, u: u, v: v));
    var i = 0, j = 0;
    while (i < ribPts.length - 1 || j < edge.length - 1) {
      // Avanza la cadena que va más atrás (cierre).
      final advanceRib = j >= edge.length - 1 ||
          (i < ribPts.length - 1 && ribPts[i + 1].$1 <= edge[j + 1].$1);
      final tri = advanceRib
          ? (ribPts[i], ribPts[i + 1], edge[j])
          : (ribPts[i], edge[j + 1], edge[j]);
      advanceRib ? i++ : j++;
      final x = at(tri.$1.$1, tri.$1.$2, side), y = at(tri.$2.$1, tri.$2.$2, side);
      final z = at(tri.$3.$1, tri.$3.$2, side);
      final n = (y - x).cross(z - x);
      // Base y punta son el mismo punto en las dos cadenas.
      if (n.length2 < 1e-12) continue;
      // Orden de cara de arriba (antihorario visto desde +y).
      n.y >= 0
          ? b.triangle(id(tri.$1), id(tri.$2), id(tri.$3))
          : b.triangle(id(tri.$1), id(tri.$3), id(tri.$2));
    }
  }
  if (petiole > 0) {
    // El pecíolo: una tira fina y algo más amarilla hacia −x.
    const hw = 0.014;
    final pc = c.clone()..multiply(Vector3(1.15, 1.0, 0.7));
    final up = Vector3(0, 1, 0);
    final k = [
      b.vertex(Vector3(-petiole, 0, -hw), up, pc, SurfaceMark.leaves, u: u, v: v),
      b.vertex(Vector3(-petiole, 0, hw), up, pc, SurfaceMark.leaves, u: u, v: v),
      b.vertex(Vector3(0.02, 0, hw), up, pc, SurfaceMark.leaves, u: u, v: v),
      b.vertex(Vector3(0.02, 0, -hw), up, pc, SurfaceMark.leaves, u: u, v: v),
    ];
    b
      ..triangle(k[0], k[1], k[2])
      ..triangle(k[0], k[2], k[3]);
  }
  return b.build();
}
