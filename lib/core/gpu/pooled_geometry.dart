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
  static final pool = BufferPool<gpu.DeviceBuffer>(
      (bytes) =>
          gpu.gpuContext.createDeviceBuffer(gpu.StorageMode.hostVisible, bytes),
      maxFreeBytes: maxFreeMB << 20);

  /// Tope de lo libre del pool (MB). Cada byte libre vive en la copia de
  /// Impeller, la de ANGLE y la del driver (`rendimiento.md` §7.4).
  /// `ALAS_POOL_LIBRE_MB` lo cambia para medir.
  static final int maxFreeMB =
      int.tryParse(Platform.environment['ALAS_POOL_LIBRE_MB'] ?? '') ?? 192;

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

  /// Una malla de vértices ya empacados en un formato propio de
  /// [stride] bytes ([vertices]), con [layout] describiendo ese stream
  /// (`rendimiento.md` §7.4: el vértice compacto del terreno). El primer
  /// atributo debe ser `position` (float32x3 en 0): las sombras y la
  /// profundidad leen solo eso.
  ///
  /// [indices] van en el mismo buffer del pool; con [sharedIndices] (un
  /// buffer que vive siempre, el mismo para muchas mallas), no.
  static PooledGeometry buildPacked({
    required Float32List vertices,
    required int stride,
    required VertexBufferDescriptor layout,
    Uint32List? indices,
    gpu.BufferView? sharedIndices,
    gpu.IndexType sharedType = gpu.IndexType.int32,
    required vm.Aabb3 bounds,
    String site = 'pool',
  }) {
    final vertexBytes = vertices.lengthInBytes;
    final n = vertexBytes ~/ stride;
    final wide = n > 0xFFFF;
    final own = sharedIndices == null ? indices! : null;
    final indexBytes = own == null ? 0 : own.length * (wide ? 4 : 2);
    final indexAt = (vertexBytes + 15) & ~15;
    final (buffer, cap) = pool.acquire(indexAt + indexBytes);
    MemLog.upload(site, n, own?.length ?? 0, vertexBytes: stride);
    final g = PooledGeometry._(buffer, cap);
    buffer.overwrite(ByteData.sublistView(vertices));
    if (own != null) {
      final TypedData idx = wide ? own : Uint16List.fromList(own);
      buffer.overwrite(ByteData.sublistView(idx),
          destinationOffsetInBytes: indexAt);
    }
    buffer.flush(offsetInBytes: 0, lengthInBytes: indexAt + indexBytes);
    g._setPacked(vertexBytes, stride, layout);
    if (own != null) {
      g.setIndices(
          gpu.BufferView(buffer,
              offsetInBytes: indexAt, lengthInBytes: indexBytes),
          wide ? gpu.IndexType.int32 : gpu.IndexType.int16);
    } else {
      g.setIndices(sharedIndices!, sharedType);
    }
    g._setBox(bounds);
    return g;
  }

  void _setPacked(int vertexBytes, int stride, VertexBufferDescriptor layout) {
    setVertices(
        gpu.BufferView(_buffer!, offsetInBytes: 0, lengthInBytes: vertexBytes),
        vertexBytes ~/ stride);
    setVertexLayout(VertexLayoutDescriptor(buffers: [layout, instanceSlot]));
    setDepthOnlyVertex(
      _depthShader ??= baseShaderLibrary['UnskinnedDepthVertex']!,
      positionStream: VertexBufferDescriptor(
        strideInBytes: stride,
        attributes: [layout.attributes.first],
      ),
    );
  }

  void _setBox(vm.Aabb3 bounds) {
    final center = (bounds.min + bounds.max) * 0.5;
    setLocalBounds(
        bounds, vm.Sphere.centerRadius(center, (bounds.max - center).length));
  }

  static gpu.Shader? _depthShader;

  /// La ranura de instancia que agrega flutter_scene detrás de los
  /// vértices: la matriz del nodo en 4 columnas y el color de instancia
  /// (la misma de su `kUnskinnedInstancedLayout`, que es interna; un test
  /// las compara).
  static const instanceSlot = VertexBufferDescriptor(
    strideInBytes: 80,
    stepMode: gpu.VertexStepMode.instance,
    attributes: [
      VertexAttributeDescriptor(
          name: 'model_transform_0', format: gpu.VertexFormat.float32x4),
      VertexAttributeDescriptor(
          name: 'model_transform_1',
          format: gpu.VertexFormat.float32x4,
          offsetInBytes: 16),
      VertexAttributeDescriptor(
          name: 'model_transform_2',
          format: gpu.VertexFormat.float32x4,
          offsetInBytes: 32),
      VertexAttributeDescriptor(
          name: 'model_transform_3',
          format: gpu.VertexFormat.float32x4,
          offsetInBytes: 48),
      VertexAttributeDescriptor(
          name: 'instance_color',
          format: gpu.VertexFormat.float32x4,
          offsetInBytes: 64),
    ],
  );

  /// Un buffer de índices que vive siempre (no va al pool): [indices] en
  /// 16 bits si [vertexCount] cabe, si no en 32.
  static ({gpu.BufferView view, gpu.IndexType type}) sharedIndexBuffer(
      Uint32List indices, int vertexCount) {
    final wide = vertexCount > 0xFFFF;
    final TypedData idx = wide ? indices : Uint16List.fromList(indices);
    final bytes = ByteData.sublistView(idx);
    final buffer = gpu.gpuContext
        .createDeviceBuffer(gpu.StorageMode.hostVisible, bytes.lengthInBytes);
    buffer.overwrite(bytes);
    buffer.flush(offsetInBytes: 0, lengthInBytes: bytes.lengthInBytes);
    MemLog.upload('indicesCompartidos', 0, indices.length);
    return (
      view: gpu.BufferView(buffer,
          offsetInBytes: 0, lengthInBytes: bytes.lengthInBytes),
      type: wide ? gpu.IndexType.int32 : gpu.IndexType.int16,
    );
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

/// Una malla de vértices empacados que se escribe de a trozos, en varios
/// cuadros (`rendimiento.md` §9.10): [add] cada trozo y [finish] al final.
/// Hasta entonces nadie la dibuja.
class PackedAssembly {
  PackedAssembly(this._vertexBytes, {String site = 'pool'}) {
    final (buffer, cap) = PooledGeometry.pool.acquire(_vertexBytes);
    _geometry = PooledGeometry._(buffer, cap);
    MemLog.upload(site, _vertexBytes ~/ 4, 0, vertexBytes: 4);
  }

  final int _vertexBytes;
  late final PooledGeometry _geometry;
  int _at = 0;

  void add(Float32List vertices) {
    _geometry._buffer!.overwrite(ByteData.sublistView(vertices),
        destinationOffsetInBytes: _at);
    _at += vertices.lengthInBytes;
  }

  PooledGeometry finish({
    required int stride,
    required VertexBufferDescriptor layout,
    required gpu.BufferView indices,
    required gpu.IndexType indexType,
    required vm.Aabb3 bounds,
  }) {
    assert(_at == _vertexBytes);
    _geometry._buffer!.flush(offsetInBytes: 0, lengthInBytes: _vertexBytes);
    return _geometry
      .._setPacked(_vertexBytes, stride, layout)
      ..setIndices(indices, indexType)
      .._setBox(bounds);
  }

  /// La deja a medias: su buffer vuelve al pool.
  void cancel() => _geometry.release();
}
