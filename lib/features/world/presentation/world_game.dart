import 'package:flutter/foundation.dart';
import 'package:flutter_scene/scene.dart';
import 'package:vector_math/vector_math.dart' as vm;

import '../../flight/domain/flight_abilities.dart';
import '../../flight/domain/flight_input.dart';
import '../../flight/domain/flight_physics.dart';
import '../../flight/domain/flight_state.dart';
import '../../flight/domain/spawn_point.dart';
import '../../flight/presentation/flyer_model.dart';
import '../../flight/presentation/follow_camera.dart';
import '../../flight/presentation/thermal_renderer.dart';
import '../../planet/domain/planet_config.dart';
import '../../planet/domain/terrain_sampler.dart';
import '../../planet/presentation/ocean_renderer.dart';
import '../../planet/presentation/planet_renderer.dart';
import '../data/planet_flight_world.dart';
import 'sky_rig.dart';

enum ViewMode { flight, planet }

/// Lo que el HUD muestra del vuelo, en un solo valor inmutable.
typedef FlightHudData = ({
  bool grounded,
  bool diving,
  bool inWater,
  double charges,
  int maxCharges,
  int level,
  double altitude,
  double ceiling,
  double speed,
  double maxSpeed,
  bool inUpdraft,
});

/// Dueño de la escena 3D: cielo, luz, cámaras, el planeta y el viajero.
///
/// Es una clase Dart normal (no un widget) para que la lógica del juego no
/// dependa del árbol de Flutter; la página solo la muestra y le pasa input.
class WorldGame {
  final Scene scene = Scene();

  /// Lo que la UI necesita redibujar sin reconstruir la escena.
  final ValueNotifier<ViewMode> mode = ValueNotifier(ViewMode.flight);
  final ValueNotifier<FlightHudData?> hud = ValueNotifier(null);

  /// Cuadros por segundo, promediados cada medio segundo. La meta es 60.
  final ValueNotifier<double> fps = ValueNotifier(0);
  int _frames = 0;
  double _frameTime = 0;

  static final vm.Vector3 _sunDirection = vm.Vector3(0.55, 0.35, -0.75);

  late final OrbitCameraController orbit;
  bool _underwater = false;

  /// Reloj del mundo (olas, y más adelante el día y la noche).
  double _time = 0;
  late final CameraComponent _orbitCamera;
  late final FollowCamera _followCamera;
  final FlyerModel _flyer = FlyerModel();
  late final SkyRig _sky;

  late final Node _orbitNode;
  TerrainRenderer? _terrain;
  OceanRenderer? _ocean;
  ThermalRenderer? _thermals;
  PlanetConfig? _config;
  late TerrainSampler _sampler;
  late PlanetFlightWorld _world;
  late FlightPhysics _physics;
  late FlightState _flight;
  FlightAbilities _abilities = FlightAbilities.forLevel(1);

  PlanetConfig? get config => _config;

  /// Prepara el motor y el ambiente. Se llama una sola vez.
  Future<void> init() async {
    await Scene.initializeStaticResources();
    _sky = SkyRig(scene, sunDirection: _sunDirection);
    scene.add(_flyer.root);
  }

  /// Genera (o regenera) el planeta y pone al viajero en un prado.
  Future<void> loadPlanet(PlanetConfig config) async {
    final sampler = TerrainSampler(config);
    final world = PlanetFlightWorld(sampler);
    final thermals = ThermalRenderer(world.thermals);

    _ocean?.dispose();
    for (final old in [_terrain?.root, _ocean?.root, _thermals?.root]) {
      if (old != null) scene.remove(old);
    }

    final firstLoad = _config == null;
    _config = config;
    _sampler = sampler;
    _world = world;
    _physics = FlightPhysics(world: world, abilities: _abilities);
    if (firstLoad) {
      _setUpCameras(config);
    } else {
      _followCamera.world = world;
    }
    _spawn();

    // El terreno se arma alrededor de donde mira la cámara activa.
    final terrain = TerrainRenderer(config)
      ..detail = mode.value == ViewMode.flight ? 1 : 2.2;
    _applyMode(mode.value);
    await terrain.load(_cameraPosition);
    _terrain = terrain;
    _ocean = await OceanRenderer.create(
      config,
      world.waves,
      sunDirection: _sunDirection,
    );
    _thermals = thermals;
    thermals.root.visible = mode.value == ViewMode.flight;
    scene
      ..add(terrain.root)
      ..add(_ocean!.root)
      ..add(thermals.root);
  }

  /// Nivel de alas (1–5). Por ahora se cambia con las teclas 1–5 para
  /// probar cómo se siente cada etapa; luego vendrá de la progresión.
  void setLevel(int level) {
    _abilities = FlightAbilities.forLevel(level);
    if (_config != null) _physics.abilities = _abilities;
  }

  /// Cambia entre volar y ver el planeta desde órbita.
  void toggleMode() => _applyMode(
    mode.value == ViewMode.flight ? ViewMode.planet : ViewMode.flight,
  );

  /// Vuelve a aparecer en el prado inicial (por si te pierdes).
  void respawn() {
    if (_config == null) return;
    _spawn();
  }

  /// Un paso de simulación; lo llama la vista en cada cuadro.
  void tick(double dt, FlightInput input) {
    _countFrame(dt);
    if (_config == null) return;
    // Evita saltos enormes si la ventana estuvo en pausa.
    final step = dt.clamp(0.0, 1 / 20);
    if (mode.value == ViewMode.flight) {
      _physics.step(_flight, input, step);
      _followCamera.update(_flight, step);
      _publishHud();
      // Al meter la cámara al agua cambia el ambiente (neblina turquesa).
      // Contra la superficie real (con sus olas), no contra el nivel del
      // mar: con olas de un metro, la cámara puede estar sobre el nivel y
      // aun así debajo de una cresta (o al revés), y el ambiente cambiaba
      // a destiempo.
      final eye = _followCamera.eye;
      final dir = eye.normalized();
      final under =
          _world.isWater(dir) && eye.length < _world.surfaceRadius(dir);
      if (under != _underwater) {
        _underwater = under;
        _setUpLook(mode.value);
      }
    }
    _flyer.update(_flight, step);
    _thermals?.update(step);
    _terrain?.update(_cameraPosition, step);
    _time += step;
    _world.time = _time;
    _ocean?.update(_time, _cameraPosition, underwater: _underwater);
    _sky.update(_flight.up);
  }

  void _countFrame(double dt) {
    _frames++;
    _frameTime += dt;
    if (_frameTime >= 0.5) {
      fps.value = _frames / _frameTime;
      _frames = 0;
      _frameTime = 0;
    }
  }

  vm.Vector3 get _cameraPosition => mode.value == ViewMode.flight
      ? _followCamera.eye
      : _orbitNode.globalTransform.getTranslation();

  void _publishHud() {
    final s = _flight;
    hud.value = (
      grounded: s.isGrounded,
      diving: s.isDiving,
      inWater: s.inWater,
      charges: s.charges,
      maxCharges: _abilities.flapCharges,
      level: _abilities.level,
      altitude: _physics.altitudeOf(s),
      ceiling: _abilities.ceiling,
      speed: s.speed.abs(),
      maxSpeed: _physics.tuning.maxSpeed,
      inUpdraft: s.updraft > 0.5,
    );
  }

  void _spawn() {
    final dir = findSpawnDirection(
      elevationAt: (d) => _sampler.elevation(d.x, d.y, d.z),
      preferred: _sunDirection,
      seed: _config!.seed,
    );
    // Con el sol de costado: el paisaje se ve iluminado y con relieve.
    var forward = dir.cross(_sunDirection);
    if (forward.length2 < 1e-6) forward = dir.cross(vm.Vector3(0, 1, 0));
    _flight = FlightState(
      position:
          dir * (_world.surfaceRadius(dir) + _physics.tuning.groundOffset),
      forward: forward.normalized(),
      charges: _abilities.flapCharges.toDouble(),
    );
    _flyer.update(_flight, 1);
    _followCamera.snap(_flight);
    _publishHud();
  }

  void _applyMode(ViewMode m) {
    mode.value = m;
    // Las corrientes solo sirven de cerca; desde órbita parecen pelos.
    _thermals?.root.visible = m == ViewMode.flight;
    // Desde órbita todo está lejos: se pide más detalle para que las
    // costas no se vean escalonadas.
    _terrain?.detail = m == ViewMode.flight ? 1 : 2.2;
    if (m == ViewMode.flight) {
      _followCamera.component.makeActive();
      _followCamera.snap(_flight);
    } else {
      _orbitCamera.makeActive();
    }
    _setUpLook(m);
  }

  /// Volando: neblina que da profundidad. Desde órbita: sin neblina.
  void _setUpLook(ViewMode m) {
    final flying = m == ViewMode.flight;
    final under = flying && _underwater;
    // Ojo: EnvironmentSettings también lleva el cielo. Si no se pasan,
    // asignarlo borra el skybox (fondo negro).
    scene.environmentSettings = EnvironmentSettings(
      skybox: scene.skybox,
      skyEnvironment: scene.skyEnvironment,
      environmentTransform: scene.environmentTransform,
      toneMapping: ToneMappingMode.aces,
      exposure: 0.9,
      colorGradingEnabled: true,
      saturation: 1.15,
      contrast: 1.05,
      temperature: 0.05,
      bloomEnabled: true,
      bloomThreshold: 1.0,
      bloomIntensity: 0.22,
      bloomScatter: 0.75,
      vignetteEnabled: true,
      vignetteIntensity: 0.2,
      fogEnabled: flying,
      fogMode: FogMode.exponential,
      fogColor: under
          ? vm.Vector3(0.03, 0.2, 0.26)
          : vm.Vector3(0.35, 0.48, 0.68),
      fogDensity: under ? 0.12 : 0.0035,
      ambientOcclusionEnabled: flying,
      ambientOcclusionMethod: AmbientOcclusionMethod.groundTruth,
      ambientOcclusionIntensity: 0.8,
      // Sin reflejos en espacio de pantalla: el agua es translúcida y ese
      // efecto solo ve lo opaco (el fondo), así que reflejaba corrido. El
      // agua usa su propio reflejo plano (ver OceanRenderer).
    );
  }

  void _setUpCameras(PlanetConfig config) {
    final r = config.radius;
    orbit = OrbitCameraController(
      target: vm.Vector3.zero(),
      distance: r * 2.8,
      polar: 0.35,
      minDistance: r * 1.12,
      maxDistance: r * 8,
    );
    _orbitCamera = CameraComponent(
      projection: PerspectiveProjection(far: r * 20),
    );
    _orbitNode = Node(name: 'orbit-camera')
      ..addComponent(_orbitCamera)
      ..addComponent(orbit);
    scene.add(_orbitNode);

    _followCamera = FollowCamera(world: _world, far: 4000);
    scene.add(_followCamera.node);
  }
}
