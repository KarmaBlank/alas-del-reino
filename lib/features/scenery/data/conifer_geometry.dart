import 'dart:math' as math;

import 'package:vector_math/vector_math.dart';

import 'cluster_geometry.dart';
import 'leaf_geometry.dart';
import 'mesh_arrays.dart';

/// Parámetros de una fronda de abeto (`vegetacion_matematica.md` §3.11):
/// una placa maciza plegada en «V», de borde aserrado (las puntas de las
/// agujas), clara arriba y oscura abajo.
class FrondParams {
  const FrondParams({
    this.length = 1,
    this.droop = 0.22,
    this.spacing = 0.009,
    this.needleLength = 0.12,
    this.needleAngle = 0.75,
    this.fold = 0.45,
    this.sideTwigs = 10,
    this.sideAngle = 0.9,
    this.sideShare = 0.7,
    this.underlay = true,
    this.underColor,
  });

  /// Largo del tallo y cuánto cae la punta (`y = −droop·s²`).
  final double length, droop;

  /// Una aguja a cada lado cada [spacing], de [needleLength] (en el medio
  /// del tallo), a [needleAngle] rad hacia adelante del tallo.
  final double spacing, needleLength, needleAngle;

  /// Cuánto baja cada lado (rad): las dos filas hacen el chevrón.
  final double fold;

  /// Ramillas laterales: cuántos pares (una a cada lado, enfrentadas, así
  /// se tocan y la placa queda maciza), a qué ángulo del tallo y su largo
  /// relativo en la base.
  final int sideTwigs;
  final double sideAngle, sideShare;

  /// La capa oscura de abajo: una tira maciza bajo cada eje, más angosta
  /// que las agujas, que tapa los huecos y es la cara de abajo de la placa.
  final bool underlay;

  /// Color de esa capa (por defecto, verde azulado muy oscuro). En el
  /// atlas va un verde medio: vista de arriba se asoma entre ramillas y,
  /// oscura, las marcaba como costillas.
  final Vector3? underColor;
}

/// Una fronda (§3.11): el tallo sobre +x, la cara de arriba hacia +y. Las
/// agujas son las de §3.1 ([LeafParams.needle]); el color va del verde
/// azulado oscuro en la base al verde claro en la punta de cada ramilla.
MeshArrays buildFrond(FrondParams p, {int seed = 1}) {
  final rng = math.Random(seed * 7907 + 13);
  // En blanco: cada aguja se tiñe con su color (la luz del pliegue queda).
  final needle = buildLeaf(LeafParams.needle, color: Vector3(1, 1, 1), petiole: 0.02);
  final b = MeshBuilder();
  final dark = Vector3(0.2, 0.46, 0.32), light = Vector3(0.6, 0.86, 0.36);
  // La cara de abajo de la placa: verde azulado muy oscuro.
  final under = p.underColor ?? Vector3(0.05, 0.16, 0.13);
  // Oliva oscuro: en la referencia el tallo no se ve.
  final stemColor = Vector3(0.2, 0.24, 0.12);

  // Un eje con agujas: de [from] en dirección [dir] (en el plano de la
  // fronda), con su propia caída; [scale] achica las agujas.
  void axis(Vector3 from, Vector3 dir, double len, double drop, double scale,
      double tipLight) {
    final d0 = Vector3(dir.x, 0, dir.z)..normalize();
    final side0 = Vector3(0, 1, 0).cross(d0)..normalize(); // a la izquierda
    Vector3 at(double s) => from + d0 * (len * s) - Vector3(0, drop * s * s, 0);
    Vector3 tangent(double s) =>
        (d0 * len - Vector3(0, 2 * drop * s, 0))..normalize();
    // El tallo: una tira fina (2 triángulos por tramo), solo para verlo.
    const segs = 6;
    for (var k = 0; k < segs; k++) {
      final s0 = k / segs, s1 = (k + 1) / segs;
      final w0 = 0.004 * (1 - 0.7 * s0) * scale, w1 = 0.004 * (1 - 0.7 * s1) * scale;
      final a0 = b.vertex(at(s0) + side0 * w0, Vector3(0, 1, 0), stemColor, 1);
      final a1 = b.vertex(at(s0) - side0 * w0, Vector3(0, 1, 0), stemColor, 1);
      final a2 = b.vertex(at(s1) + side0 * w1, Vector3(0, 1, 0), stemColor, 1);
      final a3 = b.vertex(at(s1) - side0 * w1, Vector3(0, 1, 0), stemColor, 1);
      b.triangle(a0, a1, a2);
      b.triangle(a1, a3, a2);
    }
    // La capa de abajo: en cada lado, de la línea del tallo (0,012 abajo)
    // hasta el 80 % del alcance de las agujas, bajando con la «V».
    if (p.underlay) {
      const strips = 10;
      List<int> edge(double s, double sign) {
        final reach = p.needleLength * scale * math.sin(p.needleAngle) * 0.8 *
            (0.55 + 0.45 * math.sin(math.pi * (0.15 + 0.85 * s))) *
            (s > 0.9 ? (1 - s) / 0.1 : 1);
        final c = at(s) - Vector3(0, 0.012, 0);
        final o = c + side0 * (sign * reach * math.cos(p.fold)) -
            Vector3(0, reach * math.sin(p.fold), 0);
        final nrm = (Vector3(0, 1, 0) + side0 * (sign * math.sin(p.fold) * 0.5))..normalize();
        return [
          b.vertex(c, nrm, under, SurfaceMark.leaves),
          b.vertex(o, nrm, under, SurfaceMark.leaves),
        ];
      }

      for (final sign in const [1.0, -1.0]) {
        var prev = edge(0, sign);
        for (var k = 1; k <= strips; k++) {
          final cur = edge(k / strips, sign);
          b
            ..triangle(prev[0], prev[1], cur[0])
            ..triangle(prev[1], cur[1], cur[0]);
          prev = cur;
        }
      }
    }
    final n = math.max(2, (len / p.spacing).round());
    for (var i = 0; i < n; i++) {
      final s = (i + 0.5) / n;
      final base = at(s), t = tangent(s);
      final sideT = Vector3(0, 1, 0).cross(t)..normalize();
      final size = p.needleLength * scale *
          (0.55 + 0.45 * math.sin(math.pi * (0.15 + 0.85 * s)));
      for (final sign in const [1.0, -1.0]) {
        final a = p.needleAngle + (rng.nextDouble() - 0.5) * 0.12;
        // Hacia adelante y al costado, y el lado baja (la «V»).
        final out = sideT * (sign * math.cos(p.fold)) - Vector3(0, math.sin(p.fold), 0);
        final ax = (t * math.cos(a) + out * math.sin(a))..normalize();
        final k = (0.35 + 0.55 * s * tipLight + 0.15 * rng.nextDouble()).clamp(0.0, 1.0);
        final c = dark + (light - dark) * k;
        // Contraste: la cara que mira arriba, clara; la de abajo, oscura.
        appendLeaf(b, needle, LeafPlacement(base, ax, skyward(ax, Vector3(0, 1, 0)), size),
            shade: (_, nn, cc) {
          final up = (nn.y * 0.5 + 0.5).clamp(0.0, 1.0);
          final f = 0.55 + 0.6 * up;
          return (nn, Vector3(cc.x * c.x * f, cc.y * c.y * f, cc.z * c.z * f));
        });
      }
    }
  }

  axis(Vector3.zero(), Vector3(1, 0, 0), p.length, p.droop, 1, 1);
  for (var k = 0; k < p.sideTwigs; k++) {
    final s = 0.04 + 0.76 * k / math.max(1, p.sideTwigs - 1);
    for (final sign in const [1.0, -1.0]) {
      final from = Vector3(p.length * s, -p.droop * s * s, 0);
      final dir = Vector3(math.cos(p.sideAngle), 0, -sign * math.sin(p.sideAngle));
      axis(from, dir, p.length * p.sideShare * (1 - 0.7 * s), p.droop * 0.5, 0.85, 0.9);
    }
  }
  return b.build();
}
