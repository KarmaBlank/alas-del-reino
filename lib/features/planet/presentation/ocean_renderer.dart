import 'dart:io';
import 'dart:math' as math;
import 'dart:typed_data';

import 'package:flutter_scene/scene.dart';
import 'package:vector_math/vector_math.dart' as vm;

import '../../../app/render_layers.dart';
import '../data/ocean_builder.dart';
import '../domain/planet_config.dart';
import '../domain/sea_waves.dart';
import '../domain/terrain_sampler.dart';
import '../domain/water_sight.dart';
import '../domain/water_ripples.dart';
import '../../sky/domain/cloud_field.dart';
import '../../sky/presentation/cloud_shadow_params.dart';
import '../../../core/workers/worker_pool.dart';

/// El mar, dibujado con el material propio `assets/materials/water.fmat`.
///
/// Dos piezas:
/// - El reflector plano ([root]): un espejo justo bajo la cámara, al nivel
///   del mar. Da reflejos que coinciden con la superficie (los reflejos en
///   espacio de pantalla no funcionan con agua transparente).
/// - El casquete del mar: anillos densos cerca y abiertos hacia el
///   horizonte. Se recentra cuando la cámara se aleja unos metros, y en ese
///   momento se calcula (en otro hilo) cuánto oleaje lleva cada vértice:
///   mar abierto con olas, lagos quietos.
class OceanRenderer {
  OceanRenderer._(
    this._config,
    this._waves,
    this._material,
    this.root,
    this._reflector,
    this._mesh,
    this._geometry,
    this._positions,
  );

  static Future<OceanRenderer> create(
    PlanetConfig config,
    SeaWaves waves, {
    required vm.Vector3 sunDirection,
  }) async {
    final material = await loadFmatMaterial('assets/materials/water.fmat');
    material.parameters.setVec3('sun_dir', sunDirection.normalized());
    _pushWaves(material, waves);

    final m = buildOceanCap(radius: config.radius, rings: 220);
    final geometry = MeshGeometry.fromMeshData(
      MeshData.build(
        positions: m.positions,
        normals: m.normals,
        indices: m.indices,
      ),
    );
    // Hasta que llegue el primer cálculo, todo es mar abierto.
    geometry.setCustomAttribute(
      'swell',
      Float32List(m.positions.length ~/ 3)
        ..fillRange(0, m.positions.length ~/ 3, 1),
      components: 1,
    );
    geometry.setCustomAttribute(
      'seabed',
      Float32List(m.positions.length ~/ 3)
        ..fillRange(0, m.positions.length ~/ 3, 20),
      components: 1,
    );
    final mesh = Node(name: 'ocean-mesh', mesh: Mesh(geometry, material))
      ..shadowCastingMode = ShadowCastingMode.off
      ..layers = RenderLayers.ocean;

    // El mar no se dibuja dentro de su propio reflejo: las crestas de las
    // olas sobresalen del plano del espejo y, vistas desde abajo, salían
    // como manchas oscuras cortadas en escalones.
    final reflector = PlanarReflectorComponent(
      resolutionScale: 0.75,
      layerMask: kRenderLayerAll & ~RenderLayers.ocean & ~RenderLayers.clouds,
    );
    final splashMaterial =
        await loadFmatMaterial('assets/materials/splash.fmat');
    final splash = _splashNode(splashMaterial);
    final root = Node(name: 'planet-ocean')
      ..addComponent(reflector)
      ..add(mesh)
      ..add(splash);
    return OceanRenderer._(
      config,
      waves,
      material,
      root,
      reflector,
      mesh,
      geometry,
      m.positions,
    ).._splashMaterial = splashMaterial;
  }

  /// Las ondas al material: `wave_par` lleva la altura en la costa (x) y en
  /// mar abierto (w); `wave_shape`, el corrimiento y qué etapa de
  /// `water.md` §19 se dibuja.
  static void _pushWaves(PreprocessedMaterial material, SeaWaves waves) {
    for (var i = 0; i < SeaWaves.count; i++) {
      final w = waves.waves[i], d = w.direction;
      material.parameters
        ..setVec4('wave_dir$i', vm.Vector4(d.x, d.y, d.z, w.k))
        ..setVec4(
          'wave_par$i',
          vm.Vector4(waves.amplitudeOf(i), w.omega, w.phase,
              waves.openAmplitudeOf(i)),
        );
    }
    material.parameters.setVec4(
      'wave_shape',
      vm.Vector4(waves.openSlide, waves.coastSlide,
          SeaWaves.stage >= 2 ? 1 : 0, SeaWaves.stage >= 3 ? 1 : 0),
    );
  }

  /// Gotas de los chapuzones (`splash.fmat`): 24 anillos × 20 gotas, una
  /// llamada. Siempre visible (sin chapuzón las gotas no tienen área), así
  /// se precompila en la carga.
  static Node _splashNode(PreprocessedMaterial material) {
    const perRing = 20;
    const drops = WaterRipples.capacity * perRing;
    final positions = Float32List(drops * 4 * 3);
    final normals = Float32List(drops * 4 * 3);
    final colors = Float32List(drops * 4 * 4);
    final indices = Uint32List(drops * 6);
    final rnd = math.Random(77);
    for (var i = 0; i < drops; i++) {
      final seed = rnd.nextDouble(), seed2 = rnd.nextDouble();
      for (var k = 0; k < 4; k++) {
        final v = i * 4 + k;
        // Repartidas en una caja grande: solo para el recorte por vista.
        for (var c = 0; c < 3; c++) {
          positions[v * 3 + c] = (rnd.nextDouble() - 0.5) * 100;
        }
        normals[v * 3 + 1] = 1;
        colors
          ..[v * 4] = (i ~/ perRing).toDouble()
          ..[v * 4 + 1] = seed
          ..[v * 4 + 2] = seed2
          ..[v * 4 + 3] = k.toDouble();
      }
      final b = i * 4;
      indices.setAll(i * 6, [b, b + 1, b + 2, b + 1, b + 3, b + 2]);
    }
    final data = MeshData.build(
      positions: positions,
      normals: normals,
      colors: colors,
      indices: indices,
    );
    return Node(
      name: 'ocean-splash',
      mesh: Mesh(MeshGeometry.fromMeshData(data), material),
    )
      ..shadowCastingMode = ShadowCastingMode.off
      ..layers = RenderLayers.ocean;
  }

  /// Capa propia del mar (bit 1), para poder sacarlo del reflejo.

  /// Cuánto puede alejarse la cámara del centro del casquete antes de
  /// recentrarlo (y recalcular el oleaje de sus vértices).
  static const _recenterDistance = 6.0;

  final PlanetConfig _config;
  final SeaWaves _waves;
  PreprocessedMaterial? _splashMaterial;
  final List<vm.Vector4> _rings =
      List.generate(WaterRipples.capacity, (_) => vm.Vector4.zero());
  final List<double> _ringStrength =
      List<double>.filled(WaterRipples.capacity, 0);
  bool _hadRipples = true;
  final PreprocessedMaterial _material;
  final PlanarReflectorComponent _reflector;
  final Node _mesh;
  final MeshGeometry _geometry;
  final Float32List _positions;

  /// Nodo del reflector. Su origen (bajo la cámara, al nivel del mar) y su
  /// +Y son el plano del espejo. El casquete es su hijo.
  final Node root;

  vm.Matrix4? _capFrame;
  vm.Vector3? _capCenter;
  bool _computing = false;
  bool _disposed = false;

  /// El piso del Fresnel con espejo en agua quieta (`water.md` §14.5);
  /// apagado, el agua de antes (para comparar).
  set mirrorFloor(bool on) {
    if (on == _mirrorFloor) return;
    _mirrorFloor = on;
    _material.parameters.setFloat('mirror_floor', on ? 1 : 0);
  }

  bool _mirrorFloor = true;

  /// Las nubes que se reflejan: la misma capa que dibuja [CloudRenderer].
  void setClouds(CloudField field) {
    // Las sombras de nubes y del titán (`water.md` §18).
    TitanGroundShadow.register(_material);
    _material.parameters
      ..setVec4(
        'cloud_shell',
        vm.Vector4(
          field.innerRadius,
          field.outerRadius,
          field.seaRadius,
          field.coverage,
        ),
      )
      ..setFloat('cloud_scale', field.coverageScale)
      ..setVec3('cloud_wind', CloudField.wind)
      ..setVec3('cloud_seed', field.seedOffset);
  }

  /// Mueve las olas, pone el espejo bajo la cámara y, si hace falta,
  /// recentra el mar.
  void update(
    double time,
    vm.Vector3 camera, {
    bool underwater = false,
    vm.Vector3? sunDirection,
    double daylight = 1,
    vm.Vector3? cloudLit,
    vm.Vector3? cloudShade,
    vm.Vector3? skyZenith,
    vm.Vector3? skyHorizon,
    vm.Vector3? forward,
    double halfView = math.pi,
  }) {
    if (skyZenith != null) _material.parameters.setVec3('sky_zenith', skyZenith);
    if (skyHorizon != null) {
      _material.parameters.setVec3('sky_horizon', skyHorizon);
    }
    _material.parameters
      ..setFloat('time', time)
      ..setVec3('camera_pos', camera);
    _updateRipples(time, daylight, skyHorizon);
    if (sunDirection != null) {
      _material.parameters.setVec3('sun_dir', sunDirection);
    }
    _material.parameters.setFloat('daylight', daylight);
    if (cloudLit != null) _material.parameters.setVec3('cloud_lit', cloudLit);
    if (cloudShade != null) {
      _material.parameters.setVec3('cloud_shade', cloudShade);
    }
    // Bajo el agua no hay espejo: se ve el cielo a través de la superficie.
    // Si se dejaba, la captura (hecha desde arriba) se veía corrida y
    // saltando al cruzar la superficie.
    // Sin agua en todo el casquete (tierra adentro) no se captura el
    // reflejo: era un pase entero de la escena para nada
    // (`rendimiento.md` §7.1).

    _altitude = camera.length - _config.radius;
    // Tampoco si toda el agua queda fuera de la vista o tras una loma.
    _reflector.enabled =
        !underwater && _waterInView(camera, forward, halfView);
    final up = camera.normalized();
    final frame = _frameAt(up);
    root.localTransform = frame;

    final foot = up * _config.radius;
    final center = _capCenter;
    if (!_computing &&
        (center == null || center.distanceTo(foot) > _recenterDistance)) {
      _recenter(frame, foot);
    }
    final cap = _capFrame ?? frame;
    _mesh.localTransform = vm.Matrix4.inverted(frame)..multiply(cap);
  }

  Future<void> _recenter(vm.Matrix4 frame, vm.Vector3 foot) async {
    _computing = true;
    final config = _config;
    final positions = _positions;
    final storage = List<double>.of(frame.storage);
    final (swell, seabed, wetArc, sight) =
        await WorkerPool.heavy.run((Object? _) {
      final sampler = TerrainSampler(config);
      final seabed = oceanFloorDepth(sampler, positions, storage);
      final swell = oceanSwell(sampler, positions, storage);
      return (
        swell,
        seabed,
        nearestWaterArc(positions, seabed, config.radius),
        WaterSight.of(
          positions: positions,
          seabed: seabed,
          swell: swell,
          frame: storage,
          radius: config.radius,
        ),
      );
    }, null);
    _computing = false;
    if (_disposed) return;
    _geometry
      ..setCustomAttribute('swell', swell, components: 1)
      ..setCustomAttribute('seabed', seabed, components: 1);
    _capFrame = frame;
    _capCenter = foot;
    _wetArc = wetArc;
    _sight = sight;
  }

  /// Distancia (sobre la superficie) del agua más cercana al centro del
  /// casquete; infinito si no hay.
  double _wetArc = 0;
  double _altitude = 0;

  /// Dónde hay agua, por bloques (`rendimiento.md` §10.13).
  WaterSight? _sight;

  /// Hay agua antes del horizonte (con margen por lo que asoma).
  bool _waterInView(vm.Vector3 eye, vm.Vector3? forward, double half) {
    final r = _config.radius;
    final horizon = r * math.acos(r / (r + math.max(0.0, _altitude) + 1)) +
        _recenterDistance +
        400;
    if (_wetArc >= horizon) return false;
    final sight = _sight;
    if (sight == null || forward == null || _sightOff) return true;
    final o = Occlusion.forEye(eye, primaryView: true);
    return sight.sees(eye, forward, half, horizon, hides: o?.hides);
  }

  /// `ALAS_REFLEJO=1`: refleja siempre que haya agua cerca, para comparar.
  static final _sightOff = Platform.environment['ALAS_REFLEJO'] == '1';

  /// Para la medición y las pruebas.
  bool get reflecting => _reflector.enabled;

  /// Deja de aplicar cálculos pendientes (al cambiar de planeta).
  void dispose() => _disposed = true;

  /// Marco local con +Y = [up] y origen en el nivel del mar.
  vm.Matrix4 _frameAt(vm.Vector3 up) {
    final origin = up * _config.radius;
    final helper = up.y.abs() < 0.9 ? vm.Vector3(0, 1, 0) : vm.Vector3(1, 0, 0);
    final x = helper.cross(up)..normalize();
    final z = x.cross(up)..normalize();
    return vm.Matrix4(
      x.x,
      x.y,
      x.z,
      0, //
      up.x,
      up.y,
      up.z,
      0,
      z.x,
      z.y,
      z.z,
      0,
      origin.x,
      origin.y,
      origin.z,
      1,
    );
  }

  /// Pasa los anillos de [WaterRipples] al agua y a las gotas (solo si
  /// hay o acaban de apagarse).
  void _updateRipples(double time, double daylight, vm.Vector3? sky) {
    final ripples = _waves.ripples..advance(time);
    final any = ripples.active.isNotEmpty;
    if (!any && !_hadRipples) return;
    _hadRipples = any;
    ripples.pack(time, _rings, _ringStrength);
    final splash = _splashMaterial;
    for (final m in [_material, ?splash]) {
      final p = m.parameters;
      for (var i = 0; i < WaterRipples.capacity; i++) {
        p.setVec4('ripple$i', _rings[i]);
      }
      for (var k = 0; k < WaterRipples.capacity ~/ 4; k++) {
        p.setVec4(
            'ripple_str$k',
            vm.Vector4(_ringStrength[4 * k], _ringStrength[4 * k + 1],
                _ringStrength[4 * k + 2], _ringStrength[4 * k + 3]));
      }
    }
    if (splash != null) {
      final day = daylight.clamp(0.0, 1.0);
      final c = (sky ?? vm.Vector3(0.6, 0.7, 0.8)) * 0.35 +
          vm.Vector3.all(0.2 + 0.65 * day);
      splash.parameters.setVec4('tint', vm.Vector4(c.x, c.y, c.z, 0.85));
    }
  }

  /// Las ondas de lo que toca el agua (`water.md` §11): llamar
  /// `ripples.touch(posición, fuerza)`.
  WaterRipples get ripples => _waves.ripples;

  /// Las olas de este mar (las mismas que usa la física).
  SeaWaves get waves => _waves;

  double _storm = 0, _rain = 0;
  int _stage = SeaWaves.stage;

  /// El clima sobre el mar (`clima.md` §10.5): [storm] crece las olas
  /// (lo mismo en [waves], para que flotar coincida) y [rain] 0..1.
  void setWeather({required double storm, double rain = 0}) {
    if ((storm - _storm).abs() > 0.002 || _stage != SeaWaves.stage) {
      _stage = SeaWaves.stage;
      _storm = storm;
      _waves.storm = storm;
      _pushWaves(_material, _waves);
    }
    _rain = rain;
    _material.parameters.setVec4('sea_weather', vm.Vector4(_storm, _rain, 0, 0));
  }
}
