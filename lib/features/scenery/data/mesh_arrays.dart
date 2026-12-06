import 'dart:typed_data';

import 'package:vector_math/vector_math.dart';

/// Una malla en arreglos planos (posición, normal, color rgba, índices),
/// para armarse en un isolate y probarse sin motor gráfico.
///
/// El alfa del color le dice a `scenery.fmat` qué es cada vértice:
/// 1 color liso (bayas), 0,9 hojas (copa), 0,6 piedra, 0,3 corteza.
class MeshArrays {
  MeshArrays(this.positions, this.normals, this.colors, this.indices);
  final Float32List positions, normals, colors;
  final Uint32List indices;
  int get vertexCount => positions.length ~/ 3;
  int get triangleCount => indices.length ~/ 3;
  bool get isEmpty => indices.isEmpty;

  Vector3 position(int i) =>
      Vector3(positions[i * 3], positions[i * 3 + 1], positions[i * 3 + 2]);
  Vector3 normal(int i) =>
      Vector3(normals[i * 3], normals[i * 3 + 1], normals[i * 3 + 2]);
}

/// Marcas del alfa del color (ver [MeshArrays]).
abstract final class SurfaceMark {
  static const plain = 1.0;
  static const leaves = 0.9;
  static const stone = 0.6;
  static const bark = 0.3;
}

/// Arma una [MeshArrays] de a vértices y triángulos.
class MeshBuilder {
  final _pos = <double>[], _nor = <double>[], _col = <double>[];
  final _idx = <int>[];

  int get vertexCount => _pos.length ~/ 3;
  int get triangleCount => _idx.length ~/ 3;

  int vertex(Vector3 p, Vector3 n, Vector3 c, double mark) {
    _pos.addAll([p.x, p.y, p.z]);
    _nor.addAll([n.x, n.y, n.z]);
    _col.addAll([c.x, c.y, c.z, mark]);
    return vertexCount - 1;
  }

  void triangle(int a, int b, int c) => _idx.addAll([a, b, c]);

  Vector3 positionOf(int i) => Vector3(_pos[i * 3], _pos[i * 3 + 1], _pos[i * 3 + 2]);

  /// Agrega otra malla entera.
  void append(MeshArrays m) {
    final first = vertexCount;
    _pos.addAll(m.positions);
    _nor.addAll(m.normals);
    _col.addAll(m.colors);
    _idx.addAll(m.indices.map((i) => i + first));
  }

  MeshArrays build() => MeshArrays(
    Float32List.fromList(_pos),
    Float32List.fromList(_nor),
    Float32List.fromList(_col),
    Uint32List.fromList(_idx),
  );
}
