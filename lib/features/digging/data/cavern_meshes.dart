import 'dart:math' as math;
import 'dart:typed_data';

import 'package:vector_math/vector_math.dart';

import '../domain/cave_field.dart' show caveWaterSpan;
import '../domain/cavern_decor.dart';

/// Una malla suelta (arreglos planos, sin motor): colores de a 4.
class CavernMesh {
  CavernMesh(
    this.origin,
    this.positions,
    this.normals,
    this.colors,
    this.uvs,
    this.indices,
  );

  /// Lo demás va relativo a este punto (para encogerla al borrarse).
  final Vector3 origin;
  final Float32List positions, normals, colors, uvs;
  final Uint32List indices;
}

/// Las mallas de la poza y la cascada de una caverna (`picar.md` §15.3).
abstract final class CavernMeshes {
  /// La cascada de la caverna mide unas pocas u (4–8): las bandas de
  /// `waterfall.fmat` (pensadas para cascadas de decenas de u) corren así
  /// a buen ritmo.
  static const fallUvScale = 6.0;

  /// Lados y anillos del disco de la poza.
  static const poolSides = 32, poolRings = 4;

  /// La poza: un disco de [poolSides] lados y [poolRings] anillos para
  /// `lake.fmat`. uv = el punto en el plano de la poza (÷ [caveWaterSpan]); color: r
  /// = radio / 8, g y b = el pie de la cascada en el plano (/ 8 × ½ + ½),
  /// a = distancia al centro / radio (0 al medio, 1 en la orilla).
  static CavernMesh pool(CavernDecor d) {
    final p = d.pool!;
    final up = p.center.normalized();
    final (e1, e2) = CavernDecor.axes(up);
    var fx = 0.0, fz = 0.0;
    if (d.fall.isNotEmpty) {
      final f = d.fall.last - p.center;
      fx = f.dot(e1);
      fz = f.dot(e2);
    }
    final pos = <double>[], nor = <double>[], col = <double>[], uv = <double>[];
    void vertex(double x, double z) {
      final v = e1 * x + e2 * z;
      pos.addAll([v.x, v.y, v.z]);
      nor.addAll([up.x, up.y, up.z]);
      col.addAll([
        p.radius / 8,
        fx / 16 + 0.5,
        fz / 16 + 0.5,
        math.sqrt(x * x + z * z) / p.radius,
      ]);
      uv.addAll([x / caveWaterSpan, z / caveWaterSpan]);
    }

    vertex(0, 0);
    for (var k = 1; k <= poolRings; k++) {
      final rho = p.radius * k / poolRings;
      for (var i = 0; i < poolSides; i++) {
        final a = i * 2 * math.pi / poolSides;
        vertex(math.cos(a) * rho, math.sin(a) * rho);
      }
    }
    final idx = <int>[];
    int at(int ring, int i) =>
        ring == 0 ? 0 : 1 + (ring - 1) * poolSides + i % poolSides;
    for (var i = 0; i < poolSides; i++) {
      idx.addAll([0, at(1, i), at(1, i + 1)]);
    }
    for (var k = 1; k < poolRings; k++) {
      for (var i = 0; i < poolSides; i++) {
        final a = at(k, i), b = at(k, i + 1);
        final c = at(k + 1, i + 1), e = at(k + 1, i);
        idx.addAll([a, e, c, a, c, b]);
      }
    }
    return CavernMesh(
      p.center,
      Float32List.fromList(pos),
      Float32List.fromList(nor),
      Float32List.fromList(col),
      Float32List.fromList(uv),
      Uint32List.fromList(idx),
    );
  }

  /// Columnas de cada lámina de la cascada.
  static const fallColumns = 5;

  /// La cascada es más angosta arriba (sale de la grieta) y se abre al
  /// caer: × el ancho, arriba y abajo.
  static const fallTopWidth = 0.5, fallFootWidth = 1.8;

  /// Lo que se corre al azar cada borde, por fila (× el ancho).
  static const fallEdgeJitter = 0.24;

  /// Nubes de niebla y salpicaduras al pie.
  static const mistCards = 3, splashes = 7;

  /// La cascada: dos láminas curvas (la de atrás más angosta, para que
  /// tenga cuerpo) que se abren al caer, con el borde irregular; al pie,
  /// [mistCards] tarjetas cruzadas de niebla y [splashes] salpicaduras
  /// chicas en un anillo (color.g = 1, como `waterfall.fmat`; color.b =
  /// la fase de cada una).
  static CavernMesh fall(CavernDecor d) {
    final pts = d.fall;
    final foot = pts.last;
    final up = foot.normalized();
    final hall = d.hall.center;
    final rnd = math.Random(CavernDecor.hashOf(hall) ^ 0x5A17);
    final w = d.fallWidth;
    final pos = <double>[], nor = <double>[], col = <double>[], uv = <double>[];
    final idx = <int>[];
    var count = 0;
    void vertex(Vector3 p, Vector3 n, double g, double b, double u, double v) {
      final q = p - foot;
      pos.addAll([q.x, q.y, q.z]);
      nor.addAll([n.x, n.y, n.z]);
      col.addAll([1, g, b, 1]);
      uv.addAll([u, v]);
      count++;
    }

    // Hacia el centro de la sala (la cara que se ve).
    final inward = (hall - foot)..sub(up * (hall - foot).dot(up));
    if (inward.length2 < 1e-8) inward.setFrom(CavernDecor.axes(up).$1);
    inward.normalize();
    final side = inward.cross(up)..normalize();
    // El borde de cada lado, corrido al azar y suavizado entre filas.
    final left = <double>[], right = <double>[];
    var l = 0.0, r = 0.0;
    for (var i = 0; i < pts.length; i++) {
      l = l * 0.5 + (rnd.nextDouble() * 2 - 1) * fallEdgeJitter * 0.5;
      r = r * 0.5 + (rnd.nextDouble() * 2 - 1) * fallEdgeJitter * 0.5;
      left.add(i == 0 ? 0 : l);
      right.add(i == 0 ? 0 : r);
    }
    for (final (sheet, scale, back, vShift) in const [
      (0, 1.0, 0.0, 0.0),
      (1, 0.7, 0.14, 3.7),
    ]) {
      var along = 0.0;
      final rows = <int>[];
      for (var i = 0; i < pts.length; i++) {
        final c = pts[i];
        if (i > 0) along += (c - pts[i - 1]).length;
        final f = i / (pts.length - 1);
        final half = w *
            0.5 *
            scale *
            (fallTopWidth + (fallFootWidth - fallTopWidth) * math.pow(f, 0.8));
        // Abajo la lámina se adelanta un poco (el agua se abre al caer).
        final spill = inward * (0.22 * f * f - back);
        rows.add(count);
        for (var k = 0; k < fallColumns; k++) {
          final across = k / (fallColumns - 1);
          final edge = sheet == 0
              ? (k == 0 ? -left[i] : (k == fallColumns - 1 ? right[i] : 0.0))
              : 0.0;
          final x = (across - 0.5) * 2 * half + edge * w;
          // Curva: el medio, más adelante que los bordes.
          final bulge = 0.1 * w * math.sin(across * math.pi);
          vertex(
            c + side * x + inward * bulge + spill,
            inward,
            0,
            0,
            across,
            (along + vShift) * fallUvScale,
          );
        }
      }
      for (var i = 0; i < rows.length - 1; i++) {
        for (var k = 0; k < fallColumns - 1; k++) {
          final a = rows[i] + k, b = rows[i] + k + 1;
          final c = rows[i + 1] + k + 1, e = rows[i + 1] + k;
          idx.addAll([a, b, c, a, c, e]);
        }
      }
    }
    void card(Vector3 center, Vector3 s, double size, double seed) {
      final first = count;
      for (final (u, v) in const [
        (0.0, 0.0),
        (1.0, 0.0),
        (1.0, 1.0),
        (0.0, 1.0),
      ]) {
        vertex(
          center + s * ((u - 0.5) * 2 * size) + up * ((v - 0.5) * size),
          up,
          1,
          seed,
          u,
          v,
        );
      }
      idx.addAll([first, first + 1, first + 2, first, first + 2, first + 3]);
    }

    // Niebla al pie: tarjetas cruzadas, del ancho de la cascada abajo.
    final size = w * fallFootWidth * 0.95;
    final (t1, _) = CavernDecor.axes(up);
    for (var k = 0; k < mistCards; k++) {
      final s = Quaternion.axisAngle(up, k * math.pi / mistCards).rotated(t1);
      card(foot + up * (size * 0.3), s, size, k / mistCards);
    }
    // Salpicaduras: puffs chicos en un anillo, a distintas alturas.
    for (var k = 0; k < splashes; k++) {
      final a = (k + rnd.nextDouble() * 0.6) * 2 * math.pi / splashes;
      final out = side * math.cos(a) + inward * math.sin(a);
      final ring = w * (0.55 + 0.45 * rnd.nextDouble());
      final puff = w * (0.18 + 0.16 * rnd.nextDouble());
      final lift = w * (0.05 + 0.5 * rnd.nextDouble());
      final face = up.cross(out)..normalize();
      card(foot + out * ring + up * lift, face, puff, rnd.nextDouble());
    }
    return CavernMesh(
      foot,
      Float32List.fromList(pos),
      Float32List.fromList(nor),
      Float32List.fromList(col),
      Float32List.fromList(uv),
      Uint32List.fromList(idx),
    );
  }
}
