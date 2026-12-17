import 'dart:io';
import 'dart:typed_data';

// La capa gpu de flutter_scene (en nativo, flutter_gpu): los mismos tipos
// que piden setVertices y setIndices.
// ignore: implementation_imports
import 'package:flutter_scene/src/gpu/gpu.dart' as gpu;
import 'package:flutter_scene/scene.dart';
import 'package:vector_math/vector_math.dart' as vm;

import '../perf/mem_log.dart';
import 'buffer_pool.dart';

/// Una malla en un buffer del pool ([BufferPool]), para lo que se rehace
/// seguido: el picado y el terreno (`rendimiento.md` §7.2).
///
/// - Usa la ruta pública de flutter_scene para buffers del llamador
///   (`setVertices` + `setIndices`): un solo stream intercalado de 72 B
///   por vértice (posición, normal, uv, uv1, color, tangente), el mismo
///   orden que `InterleavedLayoutAdapter.packUnskinned`, y los índices
///   detrás (16 bits si caben).
/// - [release] devuelve el buffer al pool. Se llama una vez, cuando el
///   nodo sale para siempre (no al sacarlo de la escena por un rato).
class PooledGeometry extends UnskinnedGeometry {
  PooledGeometry._(this._buffer, this._cap);

  gpu.DeviceBuffer? _buffer;
  final int _cap;

  /// Con `ALAS_SIN_POOL=1`, las mallas como antes (para comparar).
  static final bool enabled = Platform.environment['ALAS_SIN_POOL'] != '1';

  /// El pool de todo el juego (uno: las capacidades se comparten).
  static final pool = BufferPool<gpu.DeviceBuffer>((bytes) =>
      gpu.gpuContext.createDeviceBuffer(gpu.StorageMode.hostVisible, bytes));

  /// Floats por vértice del formato intercalado.
  static const floatsPerVertex = 18;

  /// Arma la malla en un buffer del pool. [colors] lleva 4 floats por
  /// vértice; [uvs], 2. Lo que falta toma lo neutro (normal +z, color
  /// blanco, uv 0).
  static PooledGeometry build({
    required Float32List positions,
    Float32List? normals,
    Float32List? colors,
    Float32List? uvs,
    required List<int> indices,
    String site = 'pool',
  }) {
    final n = positions.length ~/ 3;
    final vertexBytes = n * floatsPerVertex * 4;
    final wide = n > 0xFFFF;
    final indexBytes = indices.length * (wide ? 4 : 2);
    final indexAt = (vertexBytes + 15) & ~15;
    final (buffer, cap) = pool.acquire(indexAt + indexBytes);
    MemLog.upload(site, n, indices.length);
    final g = PooledGeometry._(buffer, cap);
    final packed = pack(positions, normals, colors, uvs);
    buffer.overwrite(ByteData.sublistView(packed));
    final TypedData idx = wide
        ? (indices is Uint32List ? indices : Uint32List.fromList(indices))
        : Uint16List.fromList(indices);
    buffer.overwrite(ByteData.sublistView(idx),
        destinationOffsetInBytes: indexAt);
    buffer.flush(offsetInBytes: 0, lengthInBytes: indexAt + indexBytes);
    g.setVertices(
        gpu.BufferView(buffer, offsetInBytes: 0, lengthInBytes: vertexBytes),
        n);
    g.setIndices(
        gpu.BufferView(buffer,
            offsetInBytes: indexAt, lengthInBytes: indexBytes),
        wide ? gpu.IndexType.int32 : gpu.IndexType.int16);
    final box = boundsOf(positions);
    if (box != null) {
      final center = (box.min + box.max) * 0.5;
      g.setLocalBounds(
          box, vm.Sphere.centerRadius(center, (box.max - center).length));
    }
    return g;
  }

  /// El formato intercalado de 72 B por vértice.
  static Float32List pack(Float32List positions, Float32List? normals,
      Float32List? colors, Float32List? uvs) {
    final n = positions.length ~/ 3;
    final out = Float32List(n * floatsPerVertex);
    for (var v = 0; v < n; v++) {
      final o = v * floatsPerVertex;
      out[o] = positions[v * 3];
      out[o + 1] = positions[v * 3 + 1];
      out[o + 2] = positions[v * 3 + 2];
      if (normals != null) {
        out[o + 3] = normals[v * 3];
        out[o + 4] = normals[v * 3 + 1];
        out[o + 5] = normals[v * 3 + 2];
      } else {
        out[o + 5] = 1;
      }
      if (uvs != null) {
        out[o + 6] = uvs[v * 2];
        out[o + 7] = uvs[v * 2 + 1];
      }
      if (colors != null) {
        out[o + 10] = colors[v * 4];
        out[o + 11] = colors[v * 4 + 1];
        out[o + 12] = colors[v * 4 + 2];
        out[o + 13] = colors[v * 4 + 3];
      } else {
        out[o + 10] = 1;
        out[o + 11] = 1;
        out[o + 12] = 1;
        out[o + 13] = 1;
      }
    }
    return out;
  }

  /// La caja de [positions], o null sin vértices.
  static vm.Aabb3? boundsOf(Float32List positions) {
    if (positions.length < 3) return null;
    var x0 = positions[0], y0 = positions[1], z0 = positions[2];
    var x1 = x0, y1 = y0, z1 = z0;
    for (var i = 3; i + 2 < positions.length; i += 3) {
      final x = positions[i], y = positions[i + 1], z = positions[i + 2];
      if (x < x0) x0 = x;
      if (x > x1) x1 = x;
      if (y < y0) y0 = y;
      if (y > y1) y1 = y;
      if (z < z0) z0 = z;
      if (z > z1) z1 = z;
    }
    return vm.Aabb3.minMax(vm.Vector3(x0, y0, z0), vm.Vector3(x1, y1, z1));
  }

  /// Devuelve el buffer al pool (una vez).
  void release() {
    final b = _buffer;
    if (b == null) return;
    _buffer = null;
    pool.release(b, _cap);
  }

  /// Suelta la geometría de [node] si es del pool.
  static void releaseOf(Node? node) {
    final g = node?.mesh?.primitives.firstOrNull?.geometry;
    if (g is PooledGeometry) g.release();
  }
}
