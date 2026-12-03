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
import '../../flight/presentation/wind_lines.dart';
import '../../planet/domain/planet_config.dart';
import '../../planet/domain/terrain_sampler.dart';
import '../../planet/presentation/ocean_renderer.dart';
import '../../planet/presentation/planet_renderer.dart';
import '../data/planet_flight_world.dart';
import '../../sky/domain/cloud_field.dart';
import '../../sky/domain/day_cycle.dart';
import '../../sky/presentation/cloud_renderer.dart';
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

  static const _cycle = DayCycle();

  /// Donde amanece al empezar: el meridiano de referencia del ciclo de día
  /// (ahí son las 8:30 al arrancar el mundo).
  static final vm.Vector3 _morning = _cycle.sunDirection(
    (12 - _cycle.startHour) / 24 * _cycle.dayLength,
  );

  late final OrbitCameraController orbit;
  bool _underwater = false;
  CloudField? _cloudField;
  CloudRenderer? _clouds;
  WindLines? _wind;
  final CloudTrail _cloudTrail = CloudTrail();

  /// Qué tan metida está la cámara en una nube, de 0 a 4.
  int _cloudFogLevel = 0;
  double _lookAge = 0;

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
    _sky = SkyRig(scene, cycle: _cycle);
    scene.add(_flyer.root);
    _wind = await WindLines.create();
    scene.add(_wind!.root);
  }

  /// Genera (o regenera) el planeta y pone al viajero en un prado.
  Future<void> loadPlanet(PlanetConfig config) async {
    final sampler = TerrainSampler(config);
    final world = PlanetFlightWorld(sampler);
    final thermals = ThermalRenderer(world.thermals);

    _ocean?.dispose();
    for (final old in [
      _terrain?.root,
      _ocean?.root,
      _thermals?.root,
      _clouds?.root,
    ]) {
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
    final terrain = (await TerrainRenderer.create(config))
      ..detail = mode.value == ViewMode.flight ? 1 : 2.2;
    _applyMode(mode.value);
    await terrain.load(_cameraPosition);
    _terrain = terrain;
    _ocean = await OceanRenderer.create(
      config,
      world.waves,
      sunDirection: _sky.sunDirection,
    );
    _cloudField = CloudField(seaRadius: config.radius, seed: config.seed);
    _clouds = await CloudRenderer.create(_cloudField!);
    _ocean!.setClouds(_cloudField!);
    _thermals = thermals;
    thermals.root.visible = mode.value == ViewMode.flight;
    scene
      ..add(terrain.root)
      ..add(_ocean!.root)
      ..add(thermals.root)
      ..add(_clouds!.root);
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
      // Rayitas de viento a toda velocidad (solo volando).
      final speed01 = _flight.isGrounded
          ? 0.0
          : ((_flight.speed.abs() - 4.5) / 17.5).clamp(0.0, 1.0);
      _wind?.update(
        camera: _followCamera.node.globalTransform,
        time: _time,
        speed01: speed01,
      );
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
    // Estilo Ghibli / BotW: sombras rellenas de azul del cielo y borde de
    // luz en los contornos (de noche, la luna y casi nada de relleno).
    _terrain?.update(
      _cameraPosition,
      step,
      sunDirection: _sky.daylight > 0.02
          ? _sky.sunDirection
          : -_sky.sunDirection,
      fillColor: _sky.skyTop * (0.15 + 0.85 * _sky.daylight),
      rimColor: _sky.skyHorizon * (0.2 + 0.8 * _sky.daylight),
    );
    _time += step;
    _world.time = _time;
    _sky.update(_flight.up, _time);
    _ocean?.update(
      _time,
      _cameraPosition,
      underwater: _underwater,
      sunDirection: _sky.sunDirection,
      daylight: _sky.daylight,
      cloudLit: _sky.sunColor * (0.9 * _sky.daylight) + _sky.skyTop * 0.35,
      cloudShade: _sky.skyBottom * 0.75,
    );
    _updateClouds();
    // El color de la neblina sigue la hora del día.
    _lookAge += step;
    if (_lookAge > 1) {
      _lookAge = 0;
      _setUpLook(mode.value);
    }
  }

  /// Nubes: el rastro del viajero, el sol y, si la cámara quedó dentro de
  /// una nube, niebla blanca alrededor.
  void _updateClouds() {
    final field = _cloudField;
    final clouds = _clouds;
    if (field == null || clouds == null) return;
    _cloudTrail.record(_flight.position, _time, field);
    final trail = _cloudTrail.active(_time);
    clouds.update(
      camera: _cameraPosition,
      time: _time,
      // De noche las alumbra la luna (del lado contrario al sol).
      sunDirection: _sky.daylight > 0.02
          ? _sky.sunDirection
          : -_sky.sunDirection,
      sunColor: _sky.daylight > 0.02
          ? _sky.sunColor * (0.15 + 0.85 * _sky.daylight)
          : _sky.sunColor * 0.6,
      skyTop: _sky.skyTop,
      skyBottom: _sky.skyBottom,
      trail: trail,
    );
    // Densidad donde está la cámara, menos el hueco que abre el viajero.
    var inside = mode.value == ViewMode.flight
        ? field.density(_cameraPosition, _time)
        : 0.0;
    for (final t in trail) {
      if (t.w <= 0) continue;
      final r = CloudTrail.radius(t.w);
      final d = vm.Vector3(t.x, t.y, t.z).distanceTo(_cameraPosition);
      if (d < r) inside *= (d / r).clamp(0.0, 1.0);
    }
    // En escalones, para no rearmar el ambiente en cada cuadro.
    final level = (inside * 4).round().clamp(0, 4);
    if (level != _cloudFogLevel) {
      _cloudFogLevel = level;
      _setUpLook(mode.value);
    }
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
      preferred: _morning,
      seed: _config!.seed,
    );
    // Con el sol de costado: el paisaje se ve iluminado y con relieve.
    var forward = dir.cross(_sky.sunDirection);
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
    if (m != ViewMode.flight) _wind?.root.visible = false;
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
    final inCloud = flying ? _cloudFogLevel / 4 : 0.0;
    // Ojo: EnvironmentSettings también lleva el cielo. Si no se pasan,
    // asignarlo borra el skybox (fondo negro).
    scene.environmentSettings = EnvironmentSettings(
      skybox: scene.skybox,
      skyEnvironment: scene.skyEnvironment,
      environmentTransform: scene.environmentTransform,
      toneMapping: ToneMappingMode.aces,
      // Con el sol fuerte, más exposición quemaba el pasto a un verde
      // blanquecino (el tonemapping desatura lo muy brillante).
      exposure: 0.62,
      // El cielo rellena menos que el sol: luz con contraste, no un velo
      // gris parejo.
      environmentIntensity: 0.6,
      colorGradingEnabled: true,
      saturation: 1.2,
      contrast: 1.12,
      temperature: 0.05,
      bloomEnabled: true,
      // Brillo suave y soñador (Ghibli).
      bloomThreshold: 0.9,
      bloomIntensity: 0.32,
      bloomScatter: 0.75,
      vignetteEnabled: true,
      vignetteIntensity: 0.2,
      fogEnabled: flying,
      fogMode: FogMode.exponential,
      fogColor: under
          ? vm.Vector3(0.03, 0.2, 0.26)
          : inCloud > 0
          ? (vm.Vector3(0.85, 0.88, 0.92) * (0.2 + 0.8 * _sky.daylight))
          : _sky.skyHorizon,
      // Casi sin neblina en el aire: solo un velo muy lejano para que el
      // horizonte no corte. Dentro de una nube, apenas un velo blanco: lo
      // demás (bolitas, huecos, luz) lo dibuja el pase de nubes.
      fogDensity: under
          ? 0.12
          : inCloud > 0
          ? 0.002 + 0.01 * inCloud
          // Perspectiva aérea: lo lejano se pierde en azul (inmensidad).
          : 0.0009,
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
