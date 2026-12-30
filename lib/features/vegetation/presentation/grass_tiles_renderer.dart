import 'dart:io';
import 'dart:math' as math;
import 'dart:typed_data';

import 'package:flutter_scene/scene.dart';
import 'package:vector_math/vector_math.dart' as vm;

import '../../../core/display/draw_distance.dart';
import '../../planet/domain/planet_config.dart';
import '../../sky/domain/cloud_field.dart';
import '../../sky/presentation/cel_style.dart';
import '../../sky/presentation/cloud_shadow_params.dart';
import '../data/grass_tile_mesh.dart';
import '../data/grass_ring_store.dart';
import '../data/grass_tile_data.dart';
import '../data/grass_tile_manager.dart';
import 'grass_ring_component.dart';

/// Hierba v2 (`grass_v2.md`): una malla de tesela para todo el planeta,
/// dibujada en cuatro anillos alrededor del viajero (completa de cerca,
/// completa, media y rala), cada uno una sola malla de instancias ([GrassRingComponent]).
///
/// Al moverse solo cambia qué teselas hay en cada anillo (operaciones de
/// O(1)); nada se arma ni se sube en el hilo principal. Las teselas nuevas
/// entran por el borde lejano, donde sus briznas aún miden 0, y además
/// crecen 0,6 s desde que aparecen: no hay forma de que algo salga de golpe.
class GrassTilesRenderer {
  GrassTilesRenderer._(this.config, this._material, this._manager, this._rings);

  static Future<GrassTilesRenderer> create(PlanetConfig config) async {
    final material = await loadFmatMaterial('assets/materials/grass_tiles.fmat');
    material.parameters
      ..setVec3('wind', CloudField.wind)
      ..setFloat('ground_radius', config.radius)
      ..setFloat('far_end', grassTileRings.far - 1.5)
      ..setVec4('shape', vm.Vector4(shapeBow, shapeClump, 0, 0))
      // Prueba del pasto WW (§3.15 de vegetacion_matematica.md).
      ..setFloat('pasto_ww',
          Platform.environment['ALAS_PASTO_WW'] == '1' ? 1 : 0);
    final quadSize =
        config.radius * (math.pi / 2) / (1 << config.maxLevel) /
            config.patchResolution;
    final manager = await GrassTileManager.start(config);
    final r = GrassTilesRenderer._(
      config,
      material,
      manager,
      [
        // Los tramos que curvan la hoja, solo donde la esquina entre uno y
        // otro se vería: a más de 8 u con tres se aparta de la curva menos
        // de medio píxel
        // (`grass_v2.md`, «Hojas curvas y matas»).
        for (final (rank, rows) in [
          (1.0, 7), (1.0, 3), (0.45, 1), (0.2, 1), //
        ])
          _Ring(
              _geometry(buildGrassTileMesh(
                  quadSize: quadSize, maxRank: rank, rows: rows)),
              material),
      ],
    );
    for (final ring in r._rings) {
      r.root.add(Node(name: 'grass-ring')
        ..addComponent(ring.component)
        ..shadowCastingMode = ShadowCastingMode.off);
    }
    return r;
  }

  static MeshGeometry _geometry(GrassTileMesh m) => MeshGeometry.fromArrays(
        positions: m.positions,
        normals: m.normals,
        texCoords: m.uvs,
        texCoords1: m.uvs1,
        tangents: m.tangents,
        colors: m.colors,
        indices: m.indices,
        // La misma con la que se recorta cada tesela.
        bounds: GrassRingComponent.tileBox,
        retainCpuData: false,
      );

  final PlanetConfig config;
  final PreprocessedMaterial _material;
  final GrassTileManager _manager;
  final List<_Ring> _rings;
  final Node root = Node(name: 'grass-v2');

  /// En qué anillo está cada tesela que se dibuja, y sus datos.
  final Map<int, int> _placed = {};
  final Map<int, Float32List> _data = {};

  /// Teselas que no se dibujan: las que caen en un trozo de voxels
  /// (`picar.md` §5; sobre los cubitos no crece el prado). Recibe el
  /// centro de la tesela.
  bool Function(vm.Vector3 center)? hiddenAt;

  /// Otros escondites que se suman a [hiddenAt] sin encadenarse (las
  /// casas de las aldeas, `aldeas_y_liga.md` §16.2). Quien agrega uno
  /// llama a [refreshHidden] cuando cambia lo que esconde.
  final List<bool Function(vm.Vector3 center)> hiders = [];

  /// Hoyos de picar que se recortan brizna a brizna (`picar.md` §1):
  /// centro y radio sin hierba (hasta 16) y una esfera que los contiene.
  List<vm.Vector4> bare = const [];
  vm.Vector4 bareBound = vm.Vector4.zero();

  /// Vuelve a mirar [hiddenAt] en todas las teselas (al cambiar los
  /// trozos de voxels). Son miles y cada una mira lo picado: de una vez
  /// eran cuadros de 20–80 ms (rendimiento, 2026-12-14). Se reparte en
  /// cuadros, a lo sumo [hiddenBudgetUs] por cuadro, de la más cercana a
  /// la más lejana; si cambia otra vez a medias, vuelve a empezar.
  ///
  /// Con [near] (esferas: centro xyz y radio w) mira solo las teselas
  /// que caen en alguna y las suma a lo que falta: volando llegaban cuevas
  /// o cambiaban los hoyos del shader casi cada cuadro y volver a mirarlas
  /// todas era ~10 % del hilo (rendimiento, 2026-12-14).
  void refreshHidden({List<vm.Vector4>? near}) {
    if (near != null && near.isEmpty) return;
    // Por anillo (el 0 es el más cercano): ordenar miles por distancia
    // costaba 20 ms.
    final byRing = List.generate(_rings.length, (_) => <int>[]);
    for (final e in _placed.entries) {
      if (near != null) {
        final d = _data[e.key];
        if (d == null || !_inAny(d, near)) continue;
      }
      byRing[e.value].add(e.key);
    }
    final ids = [for (final r in byRing) ...r];
    final q = _hidQueue;
    if (near != null && q != null) {
      q.addAll(ids);
    } else if (near == null || ids.isNotEmpty) {
      _hidQueue = ids;
      _hidAt = 0;
    }
  }

  /// Media diagonal de una tesela, de sobra.
  static const _tileReach = 1.5;

  static bool _inAny(Float32List d, List<vm.Vector4> near) {
    final x = d[12] + d[0] + d[8], y = d[13] + d[1] + d[9];
    final z = d[14] + d[2] + d[10];
    for (final s in near) {
      final dx = x - s.x, dy = y - s.y, dz = z - s.z;
      final r = s.w + _tileReach;
      if (dx * dx + dy * dy + dz * dz < r * r) return true;
    }
    return false;
  }

  /// Lo que se mira por cuadro al rehacer lo escondido (µs).
  static int hiddenBudgetUs = 1200;

  List<int>? _hidQueue;
  int _hidAt = 0;

  /// Si quedan teselas por volver a mirar.
  bool get refreshingHidden => _hidQueue != null;

  void _stepHidden() {
    final q = _hidQueue;
    if (q == null) return;
    final sw = Stopwatch()..start();
    while (_hidAt < q.length) {
      final id = q[_hidAt++];
      final at = _placed[id];
      final d = _data[id];
      if (at != null && d != null) {
        _rings[at].store.setTransform(id, _transformOf(d).storage);
      }
      if ((_hidAt & 7) == 0 && sw.elapsedMicroseconds > hiddenBudgetUs) return;
    }
    _hidQueue = null;
  }

  static final vm.Vector3 _center = vm.Vector3.zero();
  static final vm.Matrix4 _collapsed = vm.Matrix4.zero();

  /// La transformación de la tesela, o una vacía si está escondida.
  vm.Matrix4 _transformOf(Float32List d) {
    final hide = hiddenAt;
    if (hide != null || hiders.isNotEmpty) {
      // Centro: origen + mitad de cada lado (columnas 0 y 2 = medio lado).
      _center.setValues(d[12] + d[0] + d[8], d[13] + d[1] + d[9],
          d[14] + d[2] + d[10]);
      var hidden = hide != null && hide(_center);
      for (var i = 0; !hidden && i < hiders.length; i++) {
        hidden = hiders[i](_center);
      }
      if (hidden) return _collapsed..setFrom(buriedGrassTransform(d));
    }
    return vm.Matrix4.fromFloat32List(Float32List.sublistView(d, 0, 16));
  }



  vm.Vector3? _lastCheck;
  double _lastScale = 1;
  double _sinceCheck = 1;
  /// Reloj del crecimiento (solo avanza; la hora del mundo puede saltar).
  double _grow = 0;
  bool _on = true;

  // TEMPORAL: para el registro del vuelo de prueba.
  double _worstApply = 0;
  String get debugStats {
    final s = 'v2=${_rings.map((r) => r.store.length).join('/')} '
        'aplicar=${_worstApply.toStringAsFixed(2)}';
    _worstApply = 0;
    return s;
  }

  /// Arma la hierba alrededor de [player] antes de mostrar el mundo (ya
  /// crecida).
  Future<void> load(vm.Vector3 player) async {
    _pending.add(_Batch(await _manager.check(player, on: true), born: _grow - 10));
    _applyPending(budgetUs: null);
  }

  void applyCel() => CelStyle.applyTo(_material);

  void dispose() => _manager.dispose();

  /// Pide lo que se verá desde [view], para que esté al dibujar.
  void lookAhead(vm.Frustum view) {
    for (final r in _rings) {
      r.component.lookAhead(view);
    }
  }

  void setClouds(CloudField field) => setCloudShadowParams(_material, field);

  /// El material del prado (el clima le pone el viento, `clima.md` §11.3).
  PreprocessedMaterial get material => _material;

  double _snow = -1, _snowLine = -1;

  /// La nieve fresca la tapa (`clima.md` §10.8): [cover] 0..1 sobre la cota
  /// [line] (u sobre el mar).
  void setSnow(double cover, double line) {
    if ((cover - _snow).abs() < 0.003 && (line - _snowLine).abs() < 0.5) {
      return;
    }
    _snow = cover;
    _snowLine = line;
    _material.parameters.setVec4('snow', vm.Vector4(cover, line, 0, 0));
  }

  /// Cuánto se curva la hoja de cerca y cuánto comparte rumbo cada mata
  /// (`grass_v2.md`, «Hojas curvas y matas»). `ALAS_PASTO_FORMA=curva,mata`
  /// para comparar.
  static final double shapeBow = _env('ALAS_PASTO_FORMA', 0, 1),
      shapeClump = _env('ALAS_PASTO_FORMA', 1, 1);

  /// El ancho mínimo de una hoja en píxeles, y cuánto se funde con el prado
  /// y se acorta lo más angosto (`grass_v2.md`, «Puntas de menos de un
  /// píxel»). `ALAS_PASTO_PX=ancho,fundido,corte` para comparar.
  static final double thinWidth = _env('ALAS_PASTO_PX', 0, 0.7),
      thinBlend = _env('ALAS_PASTO_PX', 1, 0.8),
      thinShort = _env('ALAS_PASTO_PX', 2, 0.25);

  static double _env(String name, int i, double normal) {
    final v = Platform.environment[name]?.split(',');
    return v == null || v.length <= i
        ? normal
        : double.tryParse(v[i]) ?? normal;
  }

  /// [pixel]: lo que mide un píxel a 1 u de la cámara (0: con MSAA no hace
  /// falta).
  void update({
    required vm.Vector3 camera,
    required vm.Vector3 player,
    required double time,
    required double wing,
    required double above,
    double buried = 0,
    required vm.Vector3 fillColor,
    required vm.Vector3 sunDirection,
    vm.Vector3? sunColor,
    double night = 0,
    required vm.Vector3 bounceColor,
    required List<vm.Vector4> trail,
    required double dt,
    double pixel = 0,
  }) {
    _grow += dt;
    _stepHidden();
    _applyPending(budgetUs: applyBudgetUs);
    // Volando alto se desvanece (shader) y solo después, con margen, se
    // quitan las teselas; al bajar se ponen antes de verse.
    if (above > 42) _on = false;
    if (above < 38) _on = true;
    // Bajo tierra se encoge igual ([buried], `grass_v2.md`, «Bajo
    // tierra»): desde una cueva se veía el prado de arriba por la roca.
    // La distancia de dibujado (`rendimiento.md` §9.8, etapa C) estira
    // los fundidos del shader y los anillos por igual: con Media (1) no
    // cambia nada.
    final scale = DrawDistance.scale;
    final reach = (1 - _smooth(22, 36, above)) * (1 - buried) * scale;

    var touch = wing > 0 ? 1.9 : 0.5;
    for (final t in trail) {
      if (t.w <= 0) continue;
      final d = vm.Vector3(t.x, t.y, t.z).distanceTo(player) + 0.5;
      if (d > touch) touch = d;
    }
    final p = _material.parameters
      ..setFloat('time', time)
      ..setFloat('grow_clock', _grow)
      ..setVec3('camera', camera)
      ..setVec4('thin', vm.Vector4(pixel, thinWidth, thinBlend, thinShort))
      ..setVec3('player', player)
      ..setFloat('wing', wing)
      ..setFloat('reach', reach)
      ..setVec3('fill_color', fillColor)
      ..setVec3('sun_dir', sunDirection)
      ..setVec3('sun_color', sunColor ?? vm.Vector3(1, 0.9, 0.72))
      ..setVec3('bounce_color', bounceColor)
      ..setFloat('night', night)
      ..setVec4('interact', vm.Vector4(player.x, player.y, player.z, touch));
    for (var i = 0; i < trail.length && i < 8; i++) {
      p.setVec4('trail$i', trail[i]);
    }
    final holes = math.min(bare.length, 16);
    p
      ..setVec4('bare_bound', holes == 0 ? vm.Vector4.zero() : bareBound)
      ..setFloat('bare_count', holes.toDouble());
    for (var i = 0; i < holes; i++) {
      p.setVec4('bare$i', bare[i]);
    }

    // La cuenta la lleva el hilo de la hierba; aquí solo se le avisa dónde
    // está el viajero (una revisión a la vez).
    _sinceCheck += dt;
    if (_manager.busy || _pending.isNotEmpty) return;
    final moved = _lastCheck == null ||
        _lastCheck!.distanceTo(player) > 0.3 ||
        scale != _lastScale;
    if (!moved && _sinceCheck < 0.5) return;
    if (_sinceCheck < 0.05) return;
    _sinceCheck = 0;
    _lastCheck = player.clone();
    _lastScale = scale;
    _manager.check(player, on: _on, scale: scale).then((c) => _pending.add(_Batch(c)));
  }

  /// Lo que se aplica por cuadro de lo que llega del hilo de la hierba
  /// (µs). Volando rápido (picada, subida) llegan miles de cambios de una
  /// vez y aplicarlos juntos, fuera del cuadro, eran pausas de 40–60 ms
  /// (`rendimiento.md` §4.5); repartidos, la hierba cercana va primero.
  static int applyBudgetUs = 1500;

  /// Lo que llegó y falta aplicar, en orden.
  final List<_Batch> _pending = [];

  /// Aplica lo pendiente, a lo sumo [budgetUs] (null: todo). Primero las
  /// teselas nuevas, del anillo más cercano al más lejano; después se
  /// quitan las que se fueron (así no quedan huecos a medias).
  void _applyPending({required int? budgetUs}) {
    if (_pending.isEmpty) return;
    final sw = Stopwatch()..start();
    var ops = 0;
    bool spent() =>
        budgetUs != null && (++ops & 7) == 0 && sw.elapsedMicroseconds > budgetUs;
    while (_pending.isNotEmpty) {
      final b = _pending.first;
      final c = b.changes;
      final born = b.born ?? _grow;
      while (b.add < b.order.length) {
        final k = b.order[b.add++];
        final id = c.added[k];
        // Cambia de anillo: se saca del viejo antes de ponerlo.
        if (_placed.containsKey(id)) {
          _remove(id);
          b.moved.add(id);
        }
        final Float32List data;
        final off = b.offsets[k];
        if (off >= 0) {
          data = Float32List.sublistView(c.data, off, off + grassTileFloats);
          // Crece desde que aparece (0,6 s, en el shader).
          data[27] = born;
          _data[id] = data;
        } else {
          data = _data[id]!;
        }
        _rings[c.rings[k]].store.add(id, data, _transformOf(data).storage);
        _placed[id] = c.rings[k];
        if (spent()) return _noteApply(sw);
      }
      while (b.remove < c.removed.length) {
        final id = c.removed[b.remove++];
        if (!b.moved.contains(id)) _remove(id);
        if (spent()) return _noteApply(sw);
      }
      for (final id in c.removed) {
        if (!_placed.containsKey(id)) _data.remove(id);
      }
      _pending.removeAt(0);
    }
    _noteApply(sw);
  }

  void _noteApply(Stopwatch sw) {
    final ms = sw.elapsedMicroseconds / 1000;
    if (ms > _worstApply) _worstApply = ms;
  }

  /// Teselas por aplicar (para las pruebas).
  int get pendingChanges => _pending.length;

  void _remove(int id) {
    final at = _placed.remove(id);
    if (at != null) _rings[at].store.remove(id);
  }

  static double _smooth(double e0, double e1, double x) {
    final t = ((x - e0) / (e1 - e0)).clamp(0.0, 1.0);
    return t * t * (3 - 2 * t);
  }
}

/// Un anillo: qué teselas tiene ([GrassRingStore]) y su malla.
class _Ring {
  _Ring(this.geometry, this.material)
      : store = GrassRingComponent.storeFor(geometry);

  final MeshGeometry geometry;
  final Material material;
  final GrassRingStore store;

  late final GrassRingComponent component =
      GrassRingComponent(store, geometry, material);
}

/// Lo que llegó del hilo de la hierba y cuánto va aplicado.
class _Batch {
  _Batch(this.changes, {this.born}) {
    // Dónde empiezan los datos de cada tesela nueva (−1: ya los tenía).
    var next = 0;
    offsets = [
      for (var k = 0; k < changes.added.length; k++)
        changes.fresh[k] == 1 ? (next++) * grassTileFloats : -1,
    ];
    order = List.generate(changes.added.length, (k) => k)
      ..sort((a, b) => changes.rings[a] - changes.rings[b]);
  }

  final GrassTileChanges changes;

  /// Cuándo nacen (null: cuando se aplican).
  final double? born;
  late final List<int> offsets, order;
  int add = 0, remove = 0;

  /// Las que cambiaron de anillo (se quitaron al ponerlas).
  final Set<int> moved = {};
}
