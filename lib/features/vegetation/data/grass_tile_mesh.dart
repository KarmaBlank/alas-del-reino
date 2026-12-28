import 'dart:math' as math;
import 'dart:typed_data';

import 'grass_patch_builder.dart' show grassDensity;

/// La malla de UNA tesela de hierba v2 (`grass_v2.md`), la misma para todo
/// el planeta: se sube a la GPU una vez. Las briznas no traen su forma
/// final; traen números que el shader (`grass_tiles.fmat`) convierte en
/// brizna sobre el suelo de cada instancia:
///
/// - position: (a, tipo, b): raíz en cuadros de la tesela (0..2); tipo 0
///   brizna, 1 centro de flor, 2 pétalo.
/// - normal: (ángulo, lado, al azar para la densidad); lado −1 / +1, en
///   la base y en la punta (las dos de la punta coinciden, salvo que el
///   shader le dé un píxel de ancho).
/// - uv: (0 base / 1 punta, rango). Con [buildGrassTileMesh] `rows` > 1 hay
///   filas intermedias, para que la hoja se pueda curvar.
/// - uv1: (alto al azar, ancho al azar).
/// - tangent: (inclinación, separación de la raíz, alto de la brizna al
///   azar, color de la flor).
/// - color: blanco (el color de cada instancia lo multiplica).
class GrassTileMesh {
  const GrassTileMesh({
    required this.positions,
    required this.normals,
    required this.uvs,
    required this.uvs1,
    required this.tangents,
    required this.colors,
    required this.indices,
  });

  final Float32List positions, normals, uvs, uvs1, tangents, colors;
  final Uint32List indices;

  int get vertexCount => positions.length ~/ 3;
}

/// Qué parte de las matas lleva flor en la malla (la mitad se ve en el
/// prado de siempre).
const grassFlowerShare = 0.1;

/// Arma la tesela con las matas de rango menor a [maxRank] (1 = todas).
/// Las tres versiones (completa, media, rala) salen de la misma lista de
/// matas, así una mata es la misma en las tres y no salta al cambiar.
/// [quadSize]: lado de un cuadro del terreno en u (para la densidad).
/// [rows]: en cuántos tramos va cada hoja a lo largo (1 = recta).
GrassTileMesh buildGrassTileMesh({
  required double quadSize,
  double maxRank = 1,
  int rows = 1,
}) {
  final area = (2 * quadSize) * (2 * quadSize);
  final count = (area * grassDensity).round();
  final rng = math.Random(1234);
  final pos = <double>[], nor = <double>[], uv = <double>[];
  final uv1 = <double>[], tan = <double>[];
  final idx = <int>[];
  var vertices = 0;

  void vertex(
    double a,
    double kind,
    double b, {
    required double angle,
    required double side,
    required double keep,
    required double tip,
    required double rank,
    required double tall,
    required double width,
    required double lean,
    required double radial,
    required double height,
    required double flower,
  }) {
    pos.addAll([a, kind, b]);
    nor.addAll([angle, side, keep]);
    uv.addAll([tip, rank]);
    uv1.addAll([tall, width]);
    tan.addAll([lean, radial, height, flower]);
    vertices++;
  }

  for (var n = 0; n < count; n++) {
    // Siempre se sacan los mismos números aunque la mata no entre: así la
    // versión rala tiene exactamente las mismas matas de rango bajo.
    final a = rng.nextDouble() * 2, b = rng.nextDouble() * 2;
    final yaw = rng.nextDouble() * 2 * math.pi;
    final rank = rng.nextDouble();
    final tall = rng.nextDouble();
    final keep = rng.nextDouble();
    final flowerRoll = rng.nextDouble();
    final flowerKind = rng.nextInt(4);
    final blades = [
      for (var k = 0; k < 4; k++)
        (
          angle: yaw + k * 2 * math.pi / 4 + (rng.nextDouble() - 0.5),
          height: rng.nextDouble(),
          width: rng.nextDouble(),
          lean: rng.nextDouble(),
          radial: rng.nextDouble(),
        ),
    ];
    if (rank > maxRank) continue;

    for (final bl in blades) {
      final v0 = vertices;
      for (final (side, tip) in [
        for (var r = 0; r <= rows; r++) ...[(-1.0, r / rows), (1.0, r / rows)],
      ]) {
        vertex(
          a,
          0,
          b,
          angle: bl.angle,
          side: side,
          keep: keep,
          tip: tip,
          rank: rank,
          tall: tall,
          width: bl.width,
          lean: bl.lean,
          radial: bl.radial,
          height: bl.height,
          flower: 0,
        );
      }
      // Los dos lados como triángulos de frente: a una cara de atrás el
      // motor le quita el sol y la mitad de las hojas salía oscura.
      for (var r = 0; r < rows; r++) {
        final v = v0 + r * 2;
        idx.addAll([v, v + 1, v + 3, v, v + 3, v + 2]);
        idx.addAll([v + 1, v, v + 3, v + 3, v, v + 2]);
      }
    }

    // Flores mezcladas, pocas: un centro y 5 pétalos en copa. La malla
    // trae el 10 % de las matas con flor y la tirada en `radial`: el
    // prado de siempre muestra solo las de tirada < 0,05 (las mismas de
    // antes); el WW (§3.15), todas, en manchones (`grass_tiles.fmat`).
    if (flowerRoll < grassFlowerShare) {
      final v0 = vertices;
      vertex(a, 1, b,
          angle: yaw, side: 0, keep: keep, tip: 1, rank: rank, tall: tall,
          width: 0, lean: 0, radial: flowerRoll, height: 0,
          flower: flowerKind.toDouble());
      for (var k = 0; k < 5; k++) {
        vertex(a, 2, b,
            angle: yaw + k * 2 * math.pi / 5, side: 0, keep: keep, tip: 1,
            rank: rank, tall: tall, width: 0, lean: 0, radial: flowerRoll,
            height: 0, flower: flowerKind.toDouble());
      }
      for (var k = 0; k < 5; k++) {
        final p = v0 + 1 + k, q = v0 + 1 + (k + 1) % 5;
        idx.addAll([v0, p, q, v0, q, p]);
      }
    }
  }

  final colors = Float32List(vertices * 4)..fillRange(0, vertices * 4, 1);
  return GrassTileMesh(
    positions: Float32List.fromList(pos),
    normals: Float32List.fromList(nor),
    uvs: Float32List.fromList(uv),
    uvs1: Float32List.fromList(uv1),
    tangents: Float32List.fromList(tan),
    colors: colors,
    indices: Uint32List.fromList(idx),
  );
}
