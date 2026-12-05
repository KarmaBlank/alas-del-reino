import 'dart:typed_data';

import 'package:vector_math/vector_math.dart';

/// Arma una malla facetada (cada triángulo con su normal) con color por
/// vértice, como arreglos planos: sin motor gráfico, para probarse y
/// construirse donde sea.
class MeshArrays {
  final List<double> _p = [], _n = [], _c = [];
  final List<int> _i = [];

  int get triangleCount => _i.length ~/ 3;

  /// La Y más alta de la malla (0 si está vacía).
  double get maxY {
    var m = 0.0;
    for (var k = 1; k < _p.length; k += 3) {
      if (_p[k] > m) m = _p[k];
    }
    return m;
  }

  /// Un triángulo (a, b, c en sentido antihorario visto desde afuera).
  void tri(Vector3 a, Vector3 b, Vector3 c, Vector3 ca, Vector3 cb, Vector3 cc) {
    final n = (b - a).cross(c - a);
    if (n.length2 < 1e-14) return;
    n.normalize();
    final base = _p.length ~/ 3;
    for (final (v, col) in [(a, ca), (b, cb), (c, cc)]) {
      _p.addAll([v.x, v.y, v.z]);
      _n.addAll([n.x, n.y, n.z]);
      _c.addAll([col.x, col.y, col.z, 1]);
    }
    _i.addAll([base, base + 1, base + 2]);
  }

  /// Triángulo por las dos caras (plumas finas).
  void tri2(Vector3 a, Vector3 b, Vector3 c, Vector3 ca, Vector3 cb, Vector3 cc) {
    tri(a, b, c, ca, cb, cc);
    tri(a, c, b, ca * 0.8, cc * 0.8, cb * 0.8);
  }

  /// Agrega otra malla movida por [transform].
  void addAll(MeshArrays o, [Matrix4? transform]) {
    final base = _p.length ~/ 3;
    final m = transform ?? Matrix4.identity();
    final rot = m.getRotation();
    for (var k = 0; k < o._p.length; k += 3) {
      final v = m.transformed3(Vector3(o._p[k], o._p[k + 1], o._p[k + 2]));
      final n = rot.transformed(Vector3(o._n[k], o._n[k + 1], o._n[k + 2]))
        ..normalize();
      _p.addAll([v.x, v.y, v.z]);
      _n.addAll([n.x, n.y, n.z]);
    }
    _c.addAll(o._c);
    _i.addAll(o._i.map((i) => i + base));
  }

  Float32List get positions => Float32List.fromList(_p);
  Float32List get normals => Float32List.fromList(_n);
  Float32List get colors => Float32List.fromList(_c);
  Uint32List get indices => Uint32List.fromList(_i);

  Aabb3 get bounds {
    if (_p.isEmpty) return Aabb3();
    final min = Vector3.all(double.infinity), max = -min;
    for (var k = 0; k < _p.length; k += 3) {
      final v = Vector3(_p[k], _p[k + 1], _p[k + 2]);
      Vector3.min(min, v, min);
      Vector3.max(max, v, max);
    }
    return Aabb3.minMax(min, max);
  }
}
