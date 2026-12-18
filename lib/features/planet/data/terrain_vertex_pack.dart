import 'dart:math' as math;
import 'dart:typed_data';

/// El vértice compacto del terreno (`rendimiento.md` §7.4): 32 B en vez
/// de los 72 del formato de flutter_scene. Cada parche vive dos veces en
/// la memoria (la copia en CPU del buffer y la del driver de GLES), así
/// que esto baja la geometría del terreno a menos de la mitad.
///
/// 8 floats por vértice:
/// - 0–2: la posición, como siempre;
/// - 3–5: tres enteros de hasta 24 bits, exactos en un float32, que el
///   `vertex { }` de `terrain.fmat` desarma con cuentas de float (sin
///   enteros en el GLSL de GLES):
///   - la normal en octaedro, 12 + 12 bits;
///   - el rojo y el verde, 12 + 12 bits;
///   - el azul (12 bits), el alfa (1 bit: 0 = hundido bajo lo picado) y
///     la marca [marker]: con ella el shader reconoce lo empacado (una
///     normal de verdad mide 1; esto, más de un millón) y las demás mallas
///     con `terrain.fmat` (rocas, el picado) siguen igual;
/// - 6–7: la uv (la alfombra de copas), tal cual.
///
/// Van en las entradas `normal` y `texture_coords` del shader de
/// flutter_scene: así no hace falta declarar atributos propios.
abstract final class TerrainVertexPack {
  static const floatsPerVertex = 8;
  static const bytesPerVertex = floatsPerVertex * 4;

  /// Suma al tercer entero: lo empacado mide más de esto.
  static const marker = 1048576.0;

  static const _q = 4095.0;

  /// Empaca [positions] (3 por vértice), [normals] (3, unitarias),
  /// [colors] (4, en 0..1) y [uvs] (2, o null: cero).
  static Float32List pack(Float32List positions, Float32List normals,
      Float32List colors, Float32List? uvs) {
    final n = positions.length ~/ 3;
    final out = Float32List(n * floatsPerVertex);
    for (var v = 0; v < n; v++) {
      final o = v * floatsPerVertex;
      out[o] = positions[v * 3];
      out[o + 1] = positions[v * 3 + 1];
      out[o + 2] = positions[v * 3 + 2];
      final (eu, ev) =
          octEncode(normals[v * 3], normals[v * 3 + 1], normals[v * 3 + 2]);
      out[o + 3] = _q12(eu * 0.5 + 0.5) * 4096 + _q12(ev * 0.5 + 0.5);
      out[o + 4] = _q12(colors[v * 4]) * 4096 + _q12(colors[v * 4 + 1]);
      out[o + 5] = marker +
          (colors[v * 4 + 3] > 0.5 ? 4096 : 0) +
          _q12(colors[v * 4 + 2]);
      if (uvs != null) {
        out[o + 6] = uvs[v * 2];
        out[o + 7] = uvs[v * 2 + 1];
      }
    }
    return out;
  }

  static double _q12(double x) => (x.clamp(0.0, 1.0) * _q).roundToDouble();

  /// La normal unitaria en el octaedro, en [-1, 1]².
  static (double, double) octEncode(double x, double y, double z) {
    final l1 = x.abs() + y.abs() + z.abs();
    if (l1 < 1e-12) return (0, 0);
    var u = x / l1, w = y / l1;
    if (z < 0) {
      final nu = (1 - w.abs()) * (u >= 0 ? 1 : -1);
      final nw = (1 - u.abs()) * (w >= 0 ? 1 : -1);
      u = nu;
      w = nw;
    }
    return (u, w);
  }

  /// Lo que hace el shader (para los tests): normal, color y alfa del
  /// vértice [v] de [packed].
  static ({List<double> normal, List<double> color}) unpack(
      Float32List packed, int v) {
    final o = v * floatsPerVertex;
    final a = packed[o + 3], b = packed[o + 4], c = packed[o + 5] - marker;
    final nu = (a / 4096).floorToDouble(), nv = a - nu * 4096;
    final eu = nu / _q * 2 - 1, ev = nv / _q * 2 - 1;
    var x = eu, y = ev;
    final z = 1 - eu.abs() - ev.abs();
    if (z < 0) {
      x = (1 - ev.abs()) * (eu >= 0 ? 1 : -1);
      y = (1 - eu.abs()) * (ev >= 0 ? 1 : -1);
    }
    final l = math.sqrt(x * x + y * y + z * z);
    final r = (b / 4096).floorToDouble(), g = b - r * 4096;
    final al = (c / 4096).floorToDouble(), bl = c - al * 4096;
    return (
      normal: [x / l, y / l, z / l],
      color: [r / _q, g / _q, bl / _q, al],
    );
  }
}
