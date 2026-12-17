import 'dart:io' show Platform;
import '../../../core/gpu/pooled_geometry.dart';
import '../../../core/perf/mem_log.dart';
import 'dart:math' as math;
import 'package:flutter/foundation.dart';
import 'package:flutter_scene/scene.dart';
import 'package:vector_math/vector_math.dart' as vm;

import '../../sky/domain/cloud_field.dart';
import '../../sky/presentation/cloud_shadow_params.dart';
import '../../digging/domain/voxel_grid.dart';
import '../../scenery/data/scenery_placement.dart' show canopyCover;
import '../data/terrain_patch_builder.dart';
import 'terrain_look.dart';
import '../domain/planet_config.dart';
import '../domain/terrain_lod.dart';
import '../domain/terrain_sampler.dart';
import '../../sky/presentation/cel_style.dart';

/// El terreno del planeta como un árbol de parches con nivel de detalle:
/// finos alrededor de la cámara, toscos lejos.
///
/// Cuando la cámara se mueve, pide a un isolate los parches que faltan y,
/// solo cuando están todos, cambia los que se ven de una vez (así nunca
/// aparecen huecos).
///
/// Se dibuja con `assets/materials/terrain.fmat` (facetado), que necesita
/// saber dónde está la cámara: [update] se lo pasa cada cuadro.
class TerrainRenderer {
  TerrainRenderer._(this.config, this._material)
    : _lod = TerrainLod(
        radius: config.radius,
        maxLevel: config.maxLevel - mergeLevels,
        splitFactor: 2.2 / (1 << mergeLevels),
        maxElevation: config.maxElevation,
        merge: mergeLevels,
      );

  /// Cada parche dibujado junta 4^[mergeLevels] del árbol original
  /// (`rendimiento.md` §7 y §4.5): cada nivel menos con el doble de
  /// resolución da la misma malla con un cuarto de draw calls. Cada
  /// parche se dibuja hasta 5 veces por cuadro (sombras, profundidad,
  /// escena, reflejo) y en Windows (GLES) cada dibujo cuesta CPU del hilo
  /// principal. Con 3 (antes 2) se ven ~12 parches en vez de ~75.
  static const mergeLevels = 3;

  static Future<TerrainRenderer> create(PlanetConfig config) async {
    final material = await loadFmatMaterial('assets/materials/terrain.fmat');
    // Facetado pero suave (acuarela): se ven los triángulos sin aristas
    // duras.
    material.parameters.setFloat('facet', 0.75);
    final r = TerrainRenderer._(config, material);
    MemLog.size('parches', () => r._cache.length);
    MemLog.size('parchesSucios', () => r._dirty.length);
    return r;
  }

  final PlanetConfig config;
  final TerrainLod _lod;
  final Node root = Node(name: 'planet-terrain');
  final PreprocessedMaterial _material;

  /// Parches ya construidos (visibles o guardados por si vuelven a hacer
  /// falta pronto).
  final Map<PatchKey, Node> _cache = {};
  Set<PatchKey> _shown = {};

  /// Los parches que se ven ahora (la hierba se pone en los más finos).
  Set<PatchKey> get shownKeys => _shown;

  // ── Trozos de voxels (`picar.md` §5) ───────────────────────────────

  /// Trozos de voxels: bajo ellos el terreno se hunde.
  Set<int> _sinks = const {};

  /// Parches que hay que rehacer con los trozos nuevos.
  final Set<PatchKey> _dirty = {};

  /// Pone los trozos de voxels (los que dibuja `DigController`). Los
  /// parches que tocan un trozo nuevo o quitado se rehacen de a poco, en
  /// un isolate; hasta entonces se ve el de antes (nunca un hueco: los
  /// cubitos tapan el terreno sin hundir).
  void setSinks(Set<int> chunks) {
    final changed = chunks.difference(_sinks).union(_sinks.difference(chunks));
    _sinks = Set.of(chunks);
    if (changed.isEmpty) return;
    sinkChanges++;
    // Los que no se ven no se rehacen: se sueltan y se arman de nuevo si
    // vuelven a verse (rehacer los ocultos subía mallas a la GPU que nadie
    // dibujaba; un DeviceBuffer no se suelta hasta que el GC finaliza su
    // objeto, 2026-12-17).
    final drop = <PatchKey>[];
    for (final k in _cache.keys) {
      if (!_touches(k, changed)) continue;
      if (_shown.contains(k)) {
        _dirty.add(k);
      } else {
        drop.add(k);
      }
    }
    for (final k in drop) {
      _discard(k);
      _dirty.remove(k);
    }
  }

  /// Lo que se armó en un isolate con los trozos [used] y entra ahora: si
  /// los trozos cambiaron mientras tanto, [setSinks] no lo vio (no estaba
  /// en la caché) y quedaría con el suelo sin hundir hasta el próximo
  /// cambio, tapando un trozo de barranco o de boca (`rendimiento.md`
  /// §4.8).
  void _checkSinks(Iterable<PatchKey> keys, Set<int> used) {
    if (identical(used, _sinks)) return;
    final changed = used.difference(_sinks).union(_sinks.difference(used));
    if (changed.isEmpty) return;
    for (final k in keys) {
      if (_touches(k, changed)) _dirty.add(k);
    }
  }

  static bool _touches(PatchKey k, Set<int> chunks) {
    for (final c in chunks) {
      if (VoxelGrid.faceOfChunk(c) != k.face) continue;
      const w = 2 / VoxelGrid.chunks;
      final u = -1 + VoxelGrid.ciOf(c) * w, v = -1 + VoxelGrid.cjOf(c) * w;
      if (u + w > k.u0 && u < k.u0 + k.size && v + w > k.v0 &&
          v < k.v0 + k.size) {
        return true;
      }
    }
    return false;
  }

  /// Rehace hasta 2 parches sucios (los que se ven primero).
  Future<void> _rebuildDirty() async {
    // Solo los que se ven; los ocultos se sueltan (ver [setSinks]).
    for (final k in _dirty.where((k) => !_shown.contains(k)).toList()) {
      _dirty.remove(k);
      _discard(k);
    }
    final keys = _dirty.take(2).toList();
    _dirty.removeAll(keys);
    if (keys.isEmpty) return;
    _building = true;
    final used = _sinks;
    try {
      final built = await compute(
          _buildPatches, (config: config, keys: keys, sinks: used));
      final sw = Stopwatch()..start();
      for (var i = 0; i < keys.length; i++) {
        final old = _cache[keys[i]];
        // Desalojado o ya oculto mientras se armaba: no vuelve a la caché.
        if (old == null || !_shown.contains(keys[i])) continue;
        final node = _patchNode(built[i]);
        _cache[keys[i]] = node;
        root.remove(old);
        PooledGeometry.releaseOf(old);
        root.add(node);
      }
      _checkSinks(keys, used);
      rebuiltPatches += keys.length;
      rebuildApplyMs += sw.elapsedMicroseconds / 1000;
    } finally {
      _building = false;
    }
  }

  /// Para medir (la foto de las cuevas, `cuevas_v2.md` §12): parches
  /// rehechos por cambiar los hundidos ([setSinks]) y lo que costó
  /// ponerlos (ms, fuera del tick). Los vacía quien los lee.
  static int rebuiltPatches = 0;
  static double rebuildApplyMs = 0;
  static int sinkChanges = 0;

  // TEMPORAL: registro del vuelo de prueba.
  String get debugStats => 'terr=${_cache.length}/${_shown.length}';
  bool _building = false;

  /// Más de 1 para ver más detalle a lo lejos (la vista de órbita).
  double detail = 1;
  double _sinceCheck = 0;

  /// Parches guardados que no se ven (para volver sin reconstruir). Antes
  /// era un tope de 500 en total, pero solo lo visible ya son ~800: cada
  /// revisión tiraba los ~400 de reserva de golpe (tirón de ~50 ms) y al
  /// dar la vuelta había que rehacerlos todos. Con 3 niveles fundidos un
  /// parche pesa ~8 MB en la GPU: la reserva de 175 llegaba a 1,4 GB y,
  /// con las copias de GLES, la memoria privada a 10 GB en 30 min de vuelo
  /// (`rendimiento.md` §7.2). 32 son ~256 MB; lo tirado se rehace en el
  /// isolate si se vuelve.
  static const _maxSpare = 32;

  /// Cuántos se sueltan como mucho por revisión (5 por segundo): de a
  /// poco, sin tirones.
  static const _evictStep = 40 >> (2 * (mergeLevels - 2));
  static const _batch = mergeLevels >= 2 ? 2 : 24 >> (2 * mergeLevels);

  /// Prepara el terreno visto desde [camera] y espera a tenerlo completo.
  Future<void> load(vm.Vector3 camera) async {
    // En la pantalla de carga no hay cuadros que cuidar: todo lo que se ve
    // se arma de una vez, repartido entre varios núcleos (antes, de a 2
    // parches en uno solo: ~5 s; `rendimiento.md` §7.0).
    final missing = _lod
        .leaves(camera, detail: detail)
        .where((k) => !_cache.containsKey(k))
        .toList();
    final workers = math.max(1, math.min(4, Platform.numberOfProcessors - 1));
    final chunks = [
      for (var w = 0; w < workers; w++)
        [for (var i = w; i < missing.length; i += workers) missing[i]],
    ].where((c) => c.isNotEmpty).toList();
    final used = _sinks;
    final built = await Future.wait([
      for (final keys in chunks)
        compute(_buildPatches, (config: config, keys: keys, sinks: used)),
    ]);
    for (var c = 0; c < chunks.length; c++) {
      for (var i = 0; i < chunks[c].length; i++) {
        _cache[chunks[c][i]] = _patchNode(built[c][i]);
      }
      _checkSinks(chunks[c], used);
    }
    while (!await _refresh(camera)) {}
  }

  /// El parche, en un buffer del pool (`rendimiento.md` §7.2): rehacer
  /// el terreno al llegar cuevas reusa buffers en vez de pedir nuevos.
  Node _patchNode(MeshData data) {
    final idx = data.indices;
    final Geometry geo;
    if (PooledGeometry.enabled && idx != null) {
      geo = PooledGeometry.build(
          positions: data.positions,
          normals: data.normals,
          colors: data.colors,
          uvs: data.texCoords,
          indices: idx,
          site: 'parche');
    } else {
      MemLog.upload('parche', data.vertexCount, idx?.length ?? 0);
      geo = MeshGeometry.fromMeshData(data);
    }
    return _patchNodeOf(geo);
  }

  /// Saca de la caché el parche [k] para siempre (su buffer, al pool).
  void _discard(PatchKey k) {
    final n = _cache.remove(k);
    if (n == null) return;
    if (n.parent != null) root.remove(n);
    PooledGeometry.releaseOf(n);
  }

  Node _patchNodeOf(Geometry geo) => Node(
        name: 'patch',
        mesh: Mesh(geo, _material),
      )
        // El terreno no se mueve: su sombra se guarda entre cuadros y
        // solo se rehace cuando el sol da un paso o cambia la zona.
        ..shadowStatic = true;

  /// Las sombras de las nubes caen sobre el terreno.
  void setClouds(CloudField field) => setCloudShadowParams(_material, field);

  /// El material del terreno (`terrain.fmat`): la nieve y sus huellas
  /// (`clima.md` §10.8) se copian aquí.
  PreprocessedMaterial get material => _material;

  double _wet = -1, _rain = -1;

  /// El clima en el suelo (`clima.md` §10.6): [wetness] oscurece y hace
  /// brillar el suelo y llena los charcos; [rain] (0..1) les pone ondas.
  void setWeather({required double wetness, required double rain}) {
    if ((wetness - _wet).abs() < 0.003 && (rain - _rain).abs() < 0.01) return;
    _wet = wetness;
    _rain = rain;
    _material.parameters
        .setVec4('weather_wet', vm.Vector4(wetness, rain, 0, 0));
  }

  /// Ajustes del cel shading (panel de ajustes).
  void applyCel() => CelStyle.applyTo(_material);

  /// Llamar cada cuadro: revisa unas 5 veces por segundo si hace falta
  /// más (o menos) detalle.
  void update(
    vm.Vector3 camera,
    double dt, {
    vm.Vector3? sunDirection,
    vm.Vector3? fillColor,
    vm.Vector3? rimColor,
    vm.Vector3? bounceColor,
    double? time,
  }) {
    setTerrainLook(
      _material,
      camera: camera,
      sunDirection: sunDirection,
      fillColor: fillColor,
      rimColor: rimColor,
      bounceColor: bounceColor,
      time: time,
    );
    _sinceCheck += dt;
    if (_building) return;
    if (_dirty.isNotEmpty) {
      _rebuildDirty();
      return;
    }
    if (_sinceCheck < 0.2) return;
    _sinceCheck = 0;
    _refresh(camera);
  }

  /// Devuelve true si lo que se ve ya corresponde a [camera].
  Future<bool> _refresh(vm.Vector3 camera) async {
    final wanted = _lod.leaves(camera, detail: detail);
    final missing = wanted.where((k) => !_cache.containsKey(k)).toList();
    if (missing.isEmpty) {
      _show(wanted);
      return true;
    }
    // Los más cercanos primero.
    missing.sort(
      (a, b) => (a.centerDirection * config.radius)
          .distanceTo(camera)
          .compareTo((b.centerDirection * config.radius).distanceTo(camera)),
    );
    _building = true;
    try {
      final job =
          (config: config, keys: missing.take(_batch).toList(), sinks: _sinks);
      final built = await compute(_buildPatches, job);
      for (var i = 0; i < job.keys.length; i++) {
        _cache[job.keys[i]] = _patchNode(built[i]);
      }
      _checkSinks(job.keys, job.sinks);
    } finally {
      _building = false;
    }
    return false;
  }

  /// Hondo en la cueva (`cuevas_v2.md` §13.9): con la cáscara oscura de
  /// radio [radius] alrededor de [center], los parches enteros fuera de
  /// ella no se ven y no se mandan a dibujar. Con null, todos.
  void cullOutside(vm.Vector3? center, double radius) {
    for (final n in root.children) {
      var show = true;
      final b = center == null ? null : n.combinedWorldBounds;
      if (b != null) {
        final q = vm.Vector3.copy(center!)..clamp(b.min, b.max);
        show = q.distanceToSquared(center) <= radius * radius;
      }
      if (n.visible != show) n.visible = show;
    }
  }

  void _show(Set<PatchKey> wanted) {
    _evict(wanted);
    if (setEquals(wanted, _shown)) return;
    for (final k in _shown.difference(wanted)) {
      root.remove(_cache[k]!);
    }
    for (final k in wanted.difference(_shown)) {
      root.add(_cache[k]!);
    }
    _shown = wanted;
  }

  /// Olvida parches que no se ven si hay demasiados guardados.
  /// Nunca los que se ven ni los que se van a mostrar ([wanted]).
  void _evict(Set<PatchKey> wanted) {
    final spareCount = _cache.length - _shown.union(wanted).length;
    if (spareCount <= _maxSpare) return;
    final spare = _cache.keys
        .where((k) => !_shown.contains(k) && !wanted.contains(k))
        .toList()
      ..sort((a, b) => a.level.compareTo(b.level));
    // Se tiran primero los más finos (son los más numerosos y baratos).
    final drop = math.min(spareCount - _maxSpare, _evictStep);
    for (final k in spare.reversed.take(drop)) {
      _discard(k);
    }
  }
}

typedef _Job = ({PlanetConfig config, List<PatchKey> keys, Set<int> sinks});

/// La foto de la etapa 1 de `cuevas_v3.md` (§8): estratos y fracturas
/// pintados en el suelo.
final bool _geologyPhoto = Platform.environment['ALAS_GEOLOGIA'] == '1';

// Corre en un isolate: genera los parches y los empaqueta para la GPU.
List<MeshData> _buildPatches(_Job job) {
  final sampler = TerrainSampler(job.config);
  return [
    for (final k in job.keys)
      _pack(buildTerrainPatch(
          sampler, k, job.config.patchResolution << TerrainRenderer.mergeLevels,
          sinkChunks: job.sinks,
          mouths: true,
          geology: _geologyPhoto,
          canopy: _canopy)),
  ];
}

/// La alfombra de copas lejana (`scenery_v2.md` §19), con la regla del
/// reparto de la escenografía.
({double cover, double pine}) _canopy(
        vm.Vector3 p, TerrainSample s, double height) =>
    canopyCover(p, s.biome, height);

MeshData _pack(MeshArrays m) => MeshData.build(
  positions: m.positions,
  normals: m.normals,
  colors: m.colors,
  texCoords: m.uvs,
  indices: m.indices,
);
