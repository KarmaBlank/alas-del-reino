import 'dart:io' show Platform;
import '../../../core/gpu/pooled_geometry.dart';
import '../../../core/perf/mem_log.dart';
import 'dart:math' as math;
import 'dart:typed_data';
import 'package:flutter/foundation.dart';
import 'package:flutter_scene/scene.dart';
// Los tipos de la capa gpu (formatos de vértice, índices).
// ignore: implementation_imports
import 'package:flutter_scene/src/gpu/gpu.dart' as gpu;
import 'package:vector_math/vector_math.dart' as vm;

import '../../sky/domain/cloud_field.dart';
import '../../sky/presentation/cloud_shadow_params.dart';
import '../../digging/domain/voxel_grid.dart';
import '../../scenery/data/scenery_placement.dart' show canopyCover;
import '../data/terrain_patch_builder.dart';
import '../data/terrain_vertex_pack.dart';
import 'far_terrain_group.dart';
import 'terrain_look.dart';
import '../domain/planet_config.dart';
import '../domain/terrain_lod.dart';
import '../domain/terrain_sampler.dart';
import '../../sky/presentation/cel_style.dart';
import '../../../core/workers/worker_pool.dart';

/// El terreno del planeta como un árbol de parches con nivel de detalle:
/// finos alrededor de la cámara, toscos lejos.
///
/// Cuando la cámara se mueve, pide a un isolate los parches que faltan y
/// cambia cada zona cuando sus parches están todos ([readyCover]): nunca
/// aparecen huecos.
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
      ) {
    final full = config.patchResolution << mergeLevels;
    _group = FarTerrainGroup(
        root, _material, _packedLayout, _lod.resolution(0, full));
  }

  // ── El terreno lejano en un dibujo (`rendimiento.md` §9.10) ─────────

  late final FarTerrainGroup _group;

  /// Lo que hace falta para juntar cada parche lejano de la caché.
  final Map<PatchKey, FarPatch> _far = {};

  /// Lo lejano que se ve cambió: hay que juntarlo otra vez.
  bool _groupStale = true;

  /// Hondo en una cueva se descarta parche por parche ([cullOutside]).
  bool _inCave = false;

  /// Apagado, cada parche lejano se dibuja suelto (para medir: el turno
  /// `terreno-junto` de `ALAS_RAMAS`, o `ALAS_TERRENO_JUNTO=0`).
  static bool groupFar = Platform.environment['ALAS_TERRENO_JUNTO'] != '0';

  /// Pone en la caché el parche [k] recién armado.
  void _admit(PatchKey k, _Built built) {
    if (_group.contains(k)) _group.clear();
    if (_far.remove(k) != null) _groupStale = true;
    final node = _cache[k] = _patchNode(built);
    final packed = built.packed;
    // Los tres niveles finos cambian seguido al caminar y son los que
    // proyectan sombra: van sueltos.
    if (packed == null ||
        built.indices != null ||
        built.res != _group.res ||
        _lod.maxLevel - k.level < 3) {
      return;
    }
    final b = built.box;
    _far[k] = (
      node: node,
      packed: packed,
      box: vm.Aabb3.minMax(
          vm.Vector3(b[0], b[1], b[2]), vm.Vector3(b[3], b[4], b[5])),
    );
    _groupStale = true;
  }

  void _updateGroup() {
    if (_groupStale && _fadeIn.isEmpty && _fadeOut.isEmpty) {
      _groupStale = false;
      _group
        ..clear()
        ..gather({
          for (final k in _shown)
            k: ?_far[k],
        });
    }
    _group
      ..step()
      ..show(groupFar && !_inCave);
  }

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
    // Los de cobertura del fundido (§7.3): k/8 entra, 1 + k/8 sale.
    for (var k = 1; k < 8; k++) {
      r._inMats.add(await loadFmatMaterial('assets/materials/terrain.fmat')
        ..parameters.setFloat('fade_cover', k / 8));
      r._outMats.add(await loadFmatMaterial('assets/materials/terrain.fmat')
        ..parameters.setFloat('fade_cover', 1 + k / 8));
    }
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
  Set<int> get sinks => _sinks;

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

  /// Los parches que un isolate está armando.
  Iterable<PatchKey> _jobKeys = const [];

  /// Si el terreno que se ve ya va con los trozos de ahora en [chunk]: ni
  /// un parche que lo toca espera a rehacerse. Hasta entonces, el suelo de
  /// un trozo soltado sigue abierto y su malla no puede irse
  /// (`cuevas_v2.md` §13.12).
  bool sinkApplied(int chunk) => sinkDone(chunk,
      dirty: _dirty.where(_shown.contains),
      job: _building ? _jobKeys : const []);

  /// La cuenta de [sinkApplied]: [dirty] esperan a rehacerse y [job] se
  /// están armando.
  @visibleForTesting
  static bool sinkDone(int chunk,
      {required Iterable<PatchKey> dirty, required Iterable<PatchKey> job}) {
    final one = {chunk};
    bool touches(PatchKey k) => patchTouches(k, one);
    if (dirty.any(touches)) return false;
    // También el que se arma con los trozos de ahora: hasta que entra se ve
    // el de antes.
    return !job.any(touches);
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

  static bool _touches(PatchKey k, Set<int> chunks) => patchTouches(k, chunks);

  /// Si el parche [k] toca alguno de estos trozos. Si cubre menos trozos de
  /// los que hay en [chunks], busca los suyos en el conjunto: recorrerlos
  /// todos por cada parche guardado eran cientos de miles de vueltas al
  /// cambiar los hundidos volando (`rendimiento.md` §4.9).
  @visibleForTesting
  static bool patchTouches(PatchKey k, Set<int> chunks) {
    if (chunks.isEmpty) return false;
    const w = 2 / VoxelGrid.chunks;
    const last = VoxelGrid.chunks - 1;
    // Un trozo de más a cada lado, por el redondeo: el rectángulo decide.
    int cell(double x) => ((x + 1) / w).floor().clamp(0, last);
    final i0 = cell(k.u0 - w), i1 = cell(k.u0 + k.size + w);
    final j0 = cell(k.v0 - w), j1 = cell(k.v0 + k.size + w);
    if ((i1 - i0 + 1) * (j1 - j0 + 1) < chunks.length) {
      for (var i = i0; i <= i1; i++) {
        final u = -1 + i * w;
        if (u + w <= k.u0 || u >= k.u0 + k.size) continue;
        for (var j = j0; j <= j1; j++) {
          final v = -1 + j * w;
          if (v + w <= k.v0 || v >= k.v0 + k.size) continue;
          if (chunks.contains(VoxelGrid.chunkKey(k.face, i, j))) return true;
        }
      }
      return false;
    }
    for (final c in chunks) {
      if (VoxelGrid.faceOfChunk(c) != k.face) continue;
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
    _jobKeys = keys;
    try {
      final built = await WorkerPool.shared.run(
          _buildPatches, (config: config, keys: keys, sinks: used));
      final sw = Stopwatch()..start();
      for (var i = 0; i < keys.length; i++) {
        final old = _cache[keys[i]];
        // Desalojado o ya oculto mientras se armaba: no vuelve a la caché.
        if (old == null || !_shown.contains(keys[i])) continue;
        _admit(keys[i], built[i]);
        root.remove(old);
        PooledGeometry.releaseOf(old);
        root.add(_cache[keys[i]]!);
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
        _admit(chunks[c][i], built[c][i]);
      }
      _checkSinks(chunks[c], used);
    }
    while (!await _refresh(camera)) {}
  }

  /// El parche, en un buffer del pool (`rendimiento.md` §7.2): rehacer
  /// el terreno al llegar cuevas reusa buffers en vez de pedir nuevos.
  Node _patchNode(_Built built) {
    final packed = built.packed;
    if (packed != null) {
      final b = built.box;
      final box = vm.Aabb3.minMax(
          vm.Vector3(b[0], b[1], b[2]), vm.Vector3(b[3], b[4], b[5]));
      final shared = built.indices == null ? _sharedIndices(built.res) : null;
      return _patchNodeOf(PooledGeometry.buildPacked(
          vertices: packed,
          stride: TerrainVertexPack.bytesPerVertex,
          layout: _packedLayout,
          indices: built.indices,
          sharedIndices: shared?.view,
          sharedType: shared?.type ?? gpu.IndexType.int32,
          bounds: box,
          site: 'parche'));
    }
    final data = built.mesh!;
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

  /// El stream del vértice compacto ([TerrainVertexPack]): posición, y
  /// lo empacado en las entradas `normal` y `texture_coords` del shader.
  static const _packedLayout = VertexBufferDescriptor(
    strideInBytes: TerrainVertexPack.bytesPerVertex,
    attributes: [
      VertexAttributeDescriptor(
          name: 'position', format: gpu.VertexFormat.float32x3),
      VertexAttributeDescriptor(
          name: 'normal',
          format: gpu.VertexFormat.float32x3,
          offsetInBytes: 12),
      VertexAttributeDescriptor(
          name: 'texture_coords',
          format: gpu.VertexFormat.float32x2,
          offsetInBytes: 24),
    ],
  );

  /// Los índices de la rejilla sin hundidos, uno por resolución, para
  /// todos los parches (`rendimiento.md` §7.4: en uno entero son 1,6 MB).
  static final Map<int, ({gpu.BufferView view, gpu.IndexType type})>
      _gridIndices = {};

  static ({gpu.BufferView view, gpu.IndexType type}) _sharedIndices(
          int res) =>
      _gridIndices[res] ??= PooledGeometry.sharedIndexBuffer(
          terrainPatchIndices(res), (res + 1) * (res + 1) + 4 * res);

  /// Saca de la caché el parche [k] para siempre (su buffer, al pool).
  void _discard(PatchKey k) {
    final n = _cache.remove(k);
    if (n == null) return;
    if (_group.contains(k)) {
      _group.clear();
      _groupStale = true;
    }
    _far.remove(k);
    // Si se estaba yendo, el fundido termina ya: sin él quedaría un
    // hueco en lo que el que entra todavía no cubre.
    if (_fadeOut.contains(n)) _finishFade();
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
    _stepFade(dt);
    _updateGroup();
    _sinceCheck += dt;
    if (_building) return;
    // Rehacer lo picado no puede dejar sin turno al suelo que falta.
    if (_dirty.isNotEmpty && !_coarse && _sinceCheck < 0.6) {
      _rebuildDirty();
      return;
    }
    if (_sinceCheck < 0.2 && !_coarse) return;
    _sinceCheck = 0;
    _refresh(camera);
  }

  /// Lo que se ve ya es el detalle que toca desde [camera], sin fundidos en
  /// curso (para grabar: tras un salto lejos tarda en llegar entero).
  bool settledAt(vm.Vector3 camera) =>
      _fadeIn.isEmpty &&
      _fadeOut.isEmpty &&
      setEquals(_lod.leaves(camera, detail: detail), _shown);

  /// Devuelve true si lo que se ve ya corresponde a [camera].
  Future<bool> _refresh(vm.Vector3 camera) async {
    final wanted = _lod.leaves(camera, detail: detail);
    final missing = wanted.where((k) => !_cache.containsKey(k)).toList();
    if (missing.isEmpty) {
      _coarse = false;
      _show(wanted);
      return true;
    }
    final base = _coarseUnder(wanted, camera);
    _coarse = base != null;
    if (missing.length > _batch &&
        _shown.isNotEmpty &&
        (_coarse || (_fadeIn.isEmpty && _fadeOut.isEmpty))) {
      _show(readyCover(wanted, _shown, _cache.containsKey), keep: wanted);
    }
    // Los más cercanos primero; si el suelo que se pisa es el tosco de
    // lejos, antes los que hacen falta para cambiarlo.
    final far = {
      for (final k in missing)
        k: (k.centerDirection * config.radius).distanceTo(camera) +
            (base == null || _under(k, base) ? 0 : 1e9),
    };
    missing.sort((a, b) => far[a]!.compareTo(far[b]!));
    _building = true;
    try {
      final used = _sinks;
      final keys = missing.take(_coarse ? _batch * 8 : _batch).toList();
      _jobKeys = keys;
      final jobs = _coarse ? [for (final k in keys) [k]] : [keys];
      // Cada uno entra apenas está: en cuadros distintos, sin tirón.
      await Future.wait([
        for (final part in jobs)
          WorkerPool.shared
              .run(_buildPatches, (config: config, keys: part, sinks: used),
                  first: _coarse)
              .then((built) {
            for (var i = 0; i < part.length; i++) {
              _admit(part[i], built[i]);
            }
          }),
      ]);
      _checkSinks(keys, used);
    } finally {
      _building = false;
    }
    return false;
  }

  /// Tras un salto lejos, el suelo que se pisa es un parche tosco: su malla
  /// puede quedar bajo el agua y parece que no hubiera suelo.
  bool _coarse = false;

  static bool _under(PatchKey k, PatchKey base) {
    PatchKey? p = k;
    while (p != null && p.level > base.level) {
      p = p.parent;
    }
    return p == base;
  }

  /// El parche que se ve bajo [camera], si es 2 niveles o más tosco que el
  /// que toca en [wanted].
  PatchKey? _coarseUnder(Set<PatchKey> wanted, vm.Vector3 camera) {
    final dir = camera.normalized();
    PatchKey? here;
    var best = -2.0;
    for (final k in wanted) {
      if (k.level < _lod.maxLevel - 1) continue;
      final c = k.centerDirection.dot(dir);
      if (c > best) {
        best = c;
        here = k;
      }
    }
    if (here == null) return null;
    for (var p = here.parent; p != null; p = p.parent) {
      if (_shown.contains(p)) return here.level - p.level >= 2 ? p : null;
    }
    return null;
  }

  /// Hondo en la cueva (`cuevas_v2.md` §13.9): con la cáscara oscura de
  /// radio [radius] alrededor de [center], los parches enteros fuera de
  /// ella no se ven y no se mandan a dibujar. Con null, todos.
  void cullOutside(vm.Vector3? center, double radius) {
    _inCave = center != null;
    _group.show(groupFar && !_inCave);
    for (final n in root.children) {
      if (identical(n, _group.node)) continue;
      var show = true;
      final b = center == null ? null : n.combinedWorldBounds;
      if (b != null) {
        final q = vm.Vector3.copy(center!)..clamp(b.min, b.max);
        show = q.distanceToSquared(center) <= radius * radius;
      }
      if (n.visible != show) n.visible = show;
    }
  }

  /// [keep]: los que se van a mostrar después (no se sueltan).
  void _show(Set<PatchKey> wanted, {Set<PatchKey>? keep}) {
    _evict(keep == null ? wanted : wanted.union(keep));
    if (setEquals(wanted, _shown)) return;
    _finishFade();
    // Si cambia algo de lo lejano, se funde suelto y después se vuelve a
    // juntar. Al caminar casi siempre cambia solo lo de cerca.
    if (_shown.difference(wanted).any(_far.containsKey) ||
        wanted.difference(_shown).any(_far.containsKey)) {
      _group.clear();
      _groupStale = true;
    }
    final out = [for (final k in _shown.difference(wanted)) _cache[k]!];
    for (final k in wanted.difference(_shown)) {
      final n = _cache[k]!;
      root.add(n);
      _fadeIn.add(n);
    }
    // Nada aparece de golpe (§7.3): los que entran y los que salen se
    // funden en [fadeTime], repartiéndose los píxeles. En la carga (nada
    // visto aún) no hace falta.
    if (_shown.isEmpty) {
      _fadeIn.clear();
      for (final n in out) {
        root.remove(n);
      }
    } else {
      _fadeOut.addAll(out);
      _fadeT = 0;
      _fadeStepShown = -1;
      _stepFade(0);
    }
    _shown = wanted;
  }

  // ── Fundido al cambiar de parches (`rendimiento.md` §7.3) ──────────

  /// Lo que dura el fundido cruzado (s).
  static const fadeTime = 0.5;

  /// `terrain.fmat` con `fade_cover` = k/8 (entra) y 1 + k/8 (sale).
  final List<PreprocessedMaterial> _inMats = [], _outMats = [];
  final List<Node> _fadeIn = [], _fadeOut = [];
  double _fadeT = 1;
  int _fadeStepShown = -1;

  /// Para medir: fundidos empezados (los vacía quien los lee).
  static int fades = 0;

  void _stepFade(double dt) {
    if (_fadeIn.isEmpty && _fadeOut.isEmpty) return;
    if (_fadeT == 0 && dt == 0) fades++;
    _fadeT += dt / fadeTime;
    if (_fadeT >= 1 || _inMats.isEmpty) {
      _finishFade();
      return;
    }
    for (final m in [..._inMats, ..._outMats]) {
      final cover = m.parameters.getFloat('fade_cover');
      m.parameters
        ..copyStateFrom(_material.parameters)
        ..setFloat('fade_cover', cover);
    }
    // 8 escalones en el fundido: la malla cambia solo al pasar de uno.
    final step = (_fadeT * 8).floor().clamp(0, 6);
    if (step == _fadeStepShown) return;
    _fadeStepShown = step;
    for (final n in _fadeIn) {
      _setMaterial(n, _inMats[step]);
    }
    for (final n in _fadeOut) {
      _setMaterial(n, _outMats[step]);
    }
  }

  /// Termina el fundido en curso: los que entraron, enteros; los que
  /// salían, fuera de la escena (y con su material de siempre, por si
  /// vuelven de la reserva).
  void _finishFade() {
    for (final n in _fadeIn) {
      if (n.parent != null) _setMaterial(n, _material);
    }
    for (final n in _fadeOut) {
      if (n.parent != null) root.remove(n);
      _setMaterial(n, _material);
    }
    _fadeIn.clear();
    _fadeOut.clear();
    _fadeT = 1;
  }

  static void _setMaterial(Node n, Material m) {
    final mesh = n.mesh;
    if (mesh == null) return;
    final p = mesh.primitives.first;
    if (!identical(p.material, m)) p.material = m;
  }

  /// Olvida parches que no se ven si hay demasiados guardados.
  /// Nunca los que se ven ni los que se van a mostrar ([wanted]).
  void _evict(Set<PatchKey> wanted) {
    final spareCount = _cache.length - _shown.union(wanted).length;
    if (spareCount <= _maxSpare) return;
    final spare = _cache.keys
        .where((k) =>
            !_shown.contains(k) &&
            !wanted.contains(k) &&
            !_fadeOut.contains(_cache[k]))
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

/// Un parche armado en el isolate: empacado ([TerrainVertexPack], con
/// [indices] null si son los de la rejilla compartida) o, con
/// `ALAS_TERRENO_COMPACTO=0`, la malla de siempre.
typedef _Built = ({
  MeshData? mesh,
  Float32List? packed,
  Uint32List? indices,
  int res,
  Float32List box,
});

/// El vértice compacto (§7.4); `ALAS_TERRENO_COMPACTO=0` usa el de 72 B
/// (para comparar la memoria y la foto).
final bool _compact = Platform.environment['ALAS_TERRENO_COMPACTO'] != '0' &&
    PooledGeometry.enabled;

/// La foto de la etapa 1 de `cuevas_v3.md` (§8): estratos y fracturas
/// pintados en el suelo.
final bool _geologyPhoto = Platform.environment['ALAS_GEOLOGIA'] == '1';

/// Los anillos de resolución (`rendimiento.md` §7.3): con
/// `ALAS_TERRENO_ANILLOS=0`, todos los parches enteros (para la foto lado
/// a lado y la medida de antes).
final bool _rings = Platform.environment['ALAS_TERRENO_ANILLOS'] != '0';

// Corre en un isolate: genera los parches y los empaqueta para la GPU.
List<_Built> _buildPatches(_Job job) {
  final sampler = TerrainSampler(job.config);
  final lod = TerrainLod(
      radius: job.config.radius,
      maxLevel: job.config.maxLevel - TerrainRenderer.mergeLevels);
  final full = job.config.patchResolution << TerrainRenderer.mergeLevels;
  return [
    for (final k in job.keys)
      _built(buildTerrainPatch(
          sampler, k, lod.resolution(k.level, full, rings: _rings),
          sinkChunks: job.sinks,
          mouths: true,
          geology: _geologyPhoto,
          canopy: _canopy),
          lod.resolution(k.level, full, rings: _rings)),
  ];
}

/// La alfombra de copas lejana (`scenery_v2.md` §19), con la regla del
/// reparto de la escenografía.
({double cover, double pine}) _canopy(
        vm.Vector3 p, TerrainSample s, double height) =>
    canopyCover(p, s.biome, height);

_Built _built(MeshArrays m, int res) {
  final box = PooledGeometry.boundsOf(m.positions)!;
  final b = Float32List.fromList([
    box.min.x, box.min.y, box.min.z, box.max.x, box.max.y, box.max.z, //
  ]);
  if (!_compact) {
    return (mesh: _pack(m), packed: null, indices: null, res: res, box: b);
  }
  return (
    mesh: null,
    packed: TerrainVertexPack.pack(m.positions, m.normals, m.colors, m.uvs),
    indices: m.sharedIndices ? null : m.indices,
    res: res,
    box: b,
  );
}

MeshData _pack(MeshArrays m) => MeshData.build(
  positions: m.positions,
  normals: m.normals,
  colors: m.colors,
  texCoords: m.uvs,
  indices: m.indices,
);
