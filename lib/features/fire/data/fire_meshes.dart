import 'dart:math' as math;
import 'dart:typed_data';

/// Una malla en arreglos planos con color RGBA por vértice.
class FireArrays {
  final List<double> pos = [], nrm = [], col = [];
  final List<int> idx = [];

  Float32List get positions => Float32List.fromList(pos);
  Float32List get normals => Float32List.fromList(nrm);
  Float32List get colors => Float32List.fromList(col);
  Uint32List get indices => Uint32List.fromList(idx);
  int get vertices => pos.length ~/ 3;

  int _v(double x, double y, double z, List<double> c) {
    pos.addAll([x, y, z]);
    nrm.addAll([0, 1, 0]);
    col.addAll(c);
    return vertices - 1;
  }
}

/// Mallas del fuego (`fuego.md` §3), facetadas y sin luz: la llama y la
/// mancha de suelo quemado. El color de cada instancia las tiñe.
abstract final class FireMeshes {
  /// La llama: una punta de 6 caras de alto 1 y ancho 1 (base en y = 0),
  /// abombada en el medio. Abajo más oscura y opaca, la punta clara y
  /// transparente.
  static FireArrays flame() {
    final m = FireArrays();
    const sides = 6;
    final base = [0.9, 0.35, 0.1, 0.9],
        mid = [1.0, 0.65, 0.2, 0.8],
        tip = [1.0, 0.95, 0.6, 0.0];
    final b = <int>[], md = <int>[];
    for (var k = 0; k < sides; k++) {
      final a = k * 2 * math.pi / sides;
      // El medio girado media cara: se ve facetado, no liso.
      final a2 = a + math.pi / sides;
      b.add(m._v(0.35 * math.cos(a), 0, 0.35 * math.sin(a), base));
      md.add(m._v(0.5 * math.cos(a2), 0.35, 0.5 * math.sin(a2), mid));
    }
    final t = m._v(0, 1, 0, tip);
    for (var k = 0; k < sides; k++) {
      final n = (k + 1) % sides;
      m.idx.addAll([b[k], md[k], b[n], b[n], md[k], md[n]]);
      m.idx.addAll([md[k], t, md[n]]);
    }
    return m;
  }

  /// La mancha quemada: un disco de radio 1 en el plano XZ, oscuro en el
  /// centro y transparente en el borde.
  static FireArrays scorch() {
    final m = FireArrays();
    const sides = 9;
    final c = m._v(0, 0, 0, [1, 1, 1, 1]);
    final ring = <int>[], edge = <int>[];
    for (var k = 0; k < sides; k++) {
      final a = k * 2 * math.pi / sides;
      ring.add(m._v(0.6 * math.cos(a), 0, 0.6 * math.sin(a), [1, 1, 1, 0.9]));
      edge.add(m._v(math.cos(a + 0.3), 0, math.sin(a + 0.3), [1, 1, 1, 0]));
    }
    for (var k = 0; k < sides; k++) {
      final n = (k + 1) % sides;
      m.idx.addAll([c, ring[n], ring[k]]);
      m.idx.addAll([ring[k], ring[n], edge[k], ring[n], edge[n], edge[k]]);
    }
    return m;
  }

  /// Una bocanada de humo: un poliedro de 8 caras de radio 1, gris claro
  /// y algo transparente (el color de la instancia lo tiñe y lo apaga).
  static FireArrays smoke() {
    final m = FireArrays();
    const c = [1.0, 1.0, 1.0, 1.0], e = [0.85, 0.85, 0.85, 0.7];
    final top = m._v(0, 1, 0, c), bottom = m._v(0, -0.8, 0, e);
    final ring = <int>[];
    for (var k = 0; k < 4; k++) {
      final a = k * math.pi / 2 + 0.4;
      ring.add(m._v(math.cos(a), 0.1, math.sin(a), c));
    }
    for (var k = 0; k < 4; k++) {
      final n = (k + 1) % 4;
      m.idx.addAll([ring[k], top, ring[n], ring[n], bottom, ring[k]]);
    }
    return m;
  }
}
