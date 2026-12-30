import 'dart:math' as math;
import 'dart:async';
import 'dart:io';
import 'dart:ui' show Size;

import 'package:flutter/foundation.dart';
import 'package:flutter_scene/scene.dart';
import 'package:vector_math/vector_math.dart' as vm;

import '../../../core/perf/mem_log.dart';
import '../../../core/perf/sub_laps.dart';
import '../../../core/workers/frame_helper.dart';
import '../../cooking/domain/cooking.dart';
import '../../coop/domain/world_clock_sync.dart';
import '../../../core/session/test_mode.dart';
import '../../../core/session/test_sandbox.dart';
import '../../creatures/data/creature_store.dart';
import '../../creatures/domain/planet_codex.dart';
import '../../colossi/domain/titan_forms.dart';
import '../../flight/domain/flight_abilities.dart';
import '../../flight/domain/flight_input.dart';
import '../../flight/domain/fixed_step.dart';
import '../../flight/domain/flight_physics.dart';
import '../../flight/domain/grapple.dart';
import '../../sky/domain/cloud_veil.dart';
import '../../sky/domain/night_look.dart';
import '../../sky/domain/air_haze.dart';
import '../../flight/domain/flight_state.dart';
import '../../mount/domain/bird.dart';
import '../../mount/domain/bird_genome.dart';
import '../../mount/domain/ride.dart';
import '../../mount/domain/mount_stamina.dart';
import '../../mount/presentation/bird_model.dart';
import '../../player/domain/health.dart';
import '../../player/domain/hunger.dart';
import '../../player/domain/crouch.dart';
import '../../player/domain/traveler_body.dart';
import '../../flight/domain/ride_camera_mode.dart';
import '../../flight/domain/spawn_point.dart';
import '../../flight/presentation/traveler_model.dart';
import '../../flight/presentation/follow_camera.dart';
import '../../flight/presentation/thermal_renderer.dart';
import '../../flight/presentation/wind_lines.dart';
import '../domain/render_quality.dart';
import 'branch_cost.dart';
import 'hidden_census.dart';
import 'node_census.dart';
import 'perf_measurement.dart';
import '../../planet/domain/view_cone.dart';
import '../../planet/domain/planet_config.dart';
import '../../planet/domain/terrain_sampler.dart';
import '../../planet/data/atlas_loader.dart';
import '../../planet/presentation/landmark_renderer.dart';
import '../../planet/presentation/ocean_renderer.dart';
import '../../planet/presentation/planet_renderer.dart';
import '../../planet/presentation/terrain_occlusion.dart';
import '../data/planet_flight_world.dart';
import '../../sky/domain/cloud_field.dart';
import '../../sky/domain/day_cycle.dart';
import '../../sky/presentation/cloud_renderer.dart';
import '../../sky/presentation/wind_wisps_renderer.dart';
import '../../scenery/presentation/rock_photo.dart';
import '../../sky/presentation/cloud_photo.dart';
import '../../audio/domain/world_sounds.dart' as sounds;
import '../../audio/presentation/game_sounds.dart';
import '../../weather/presentation/wind_photo.dart';
import '../../sky/presentation/sky_photo.dart';
import '../../weather/presentation/leaf_drift_renderer.dart';
import '../../scenery/presentation/scenery_renderer.dart';
import '../../sky/domain/cloud_wake.dart';
import '../../trailer/presentation/trailer_capture.dart';
import '../../vegetation/domain/grass_burial.dart';
import '../../vegetation/domain/grass_trail.dart';
import '../../vegetation/presentation/grass_tiles_renderer.dart';
import '../../vegetation/presentation/grass_renderer.dart';
import 'sky_rig.dart';
import '../../planet/presentation/ripple_uniforms.dart';
import '../../planet/presentation/terrain_look.dart';
import '../../sky/presentation/cel_style.dart';
import '../../sky/presentation/cloud_shadow_params.dart';
import '../../weather/domain/snow_ground.dart';
import '../../weather/presentation/weather_rig.dart';
import '../../planet/domain/underwater_look.dart';
import '../../planet/domain/water_ripples.dart';

enum ViewMode { flight, planet }

/// Lo que el HUD muestra del vuelo, en un solo valor inmutable.
typedef FlightHudData = ({
  String state,
  bool mounted,
  double altitude,
  double speed,
  double maxSpeed,
  bool inUpdraft,
  bool birdComing,
  String bird,
});

/// Lo que se marca sobre la imagen (`mount.md` §5, §7): el aviso «E
/// Montar» sobre el ave y, mientras viene, desde dónde llega.
/// En coop, además, el nombre sobre cada jugador (`coop.md` §6).
typedef WorldMarks = ({
  vm.Vector3? mountPrompt,
  vm.Vector3? birdComing,
  List<NameTag> tags,
  List<HeartTag> hearts,
});

/// Los corazones de confianza sobre una salvaje (`criaturas.md`
/// §17.10.2): [hearts] llenos (0–5), lo que lleva del siguiente
/// ([progress]); [pulse] 0–1 del salto del que subió ([which]); [far] 0
/// cerca – 1 lejos; [loved] 0–1 del «¡Le encanta!»; [hint] lo que
/// puedes hacer, en grande encima (null: nada).
typedef HeartTag = ({
  vm.Vector3 at,
  int hearts,
  double progress,
  double pulse,
  int which,
  double far,
  double loved,
  String? hint,
  String? ride,
});

/// Un nombre flotante: dónde y qué dice; [far] de 0 (cerca) a 1 (lejos).
typedef NameTag = ({vm.Vector3 at, String name, double far});

/// Dueño de la escena 3D: cielo, luz, cámaras, el planeta y el viajero.
///
/// Es una clase Dart normal (no un widget) para que la lógica del juego no
/// dependa del árbol de Flutter; la página solo la muestra y le pasa input.
class WorldGame {
  /// En Windows (GLES), 2 cuadros en vuelo en vez de 1: con 1, flutter_scene
  /// daba por «atrasada» a la GPU hasta que el aviso de que terminó volvía
  /// al hilo principal, y si el cuadro pesado se pasaba del vsync el
  /// siguiente no se dibujaba (7–30 % salteados con la GPU libre;
  /// `rendimiento.md` §4.7). `WL_VUELO` lo cambia para medir.
  final Scene scene = _newScene();

  static Scene _newScene() {
    final scene = Scene();
    final inFlight = int.tryParse(Platform.environment['WL_VUELO'] ?? '') ??
        (Platform.isWindows ? 2 : null);
    if (inFlight != null) scene.maxGpuFramesInFlight = inFlight;
    return scene;
  }

  /// Lo que la UI necesita redibujar sin reconstruir la escena.
  final ValueNotifier<ViewMode> mode = ValueNotifier(ViewMode.flight);
  final ValueNotifier<FlightHudData?> hud = ValueNotifier(null);

  /// Cuadros por segundo, promediados cada medio segundo. La meta es 60.
  final ValueNotifier<double> fps = ValueNotifier(0);

  /// Calidad gráfica (`render_quality.md`): el modo elegido y la escala
  /// de resolución del 3D que resulta (1 = nativa).
  final ValueNotifier<QualityMode> qualityMode =
      ValueNotifier(QualityMode.auto);
  final ValueNotifier<double> renderScale = ValueNotifier(1);
  AutoQuality _autoQuality = AutoQuality();

  void setQualityMode(QualityMode m) {
    // `--medir`: la calidad la fija la medición (sin la automática). Con
    // `--calidad` sola, esa es la de arranque y los botones de los ajustes
    // la siguen cambiando (antes la dejaba fija: no respondían).
    if (measureQuality case final q? when autopilot) m = q;
    final changed = qualityMode.value != m;
    qualityMode.value = m;
    // Hojas sueltas del roble (`vegetacion_matematica.md` §4): más lejos
    // solo en Alta.
    SceneryRenderer.leafBand = SceneryRenderer.leafBandFor(high: m == QualityMode.high);
    _autoQuality = AutoQuality();
    _applyScale(QualityLevels.scaleFor(m));
    // Los efectos caros dependen del modo (no de la escala automática:
    // rearmarlos en pleno vuelo puede compilar shaders).
    if (changed && _config != null) {
      _setUpLook(mode.value);
      if (m == QualityMode.high) _warmFullTier();
    }
  }

  /// Si la variante «completa» de los shaders lit ya está compilada. Solo
  /// la usa la oclusión ambiental (calidad Alta); las demás calidades
  /// dibujan con la variante liviana y no la precompilan al abrir
  /// (`rendimiento.md` §7.0: ~1/3 menos de carga).
  bool _fullTierWarm = false;

  /// `ALAS_UNA=0`: la escena dos veces y con MSAA, para comparar (§10.10).
  static final bool oneScenePass = Platform.environment['ALAS_UNA'] != '0';
  bool _warmingFull = false;

  /// Al pasar a Alta en plena partida: compila la variante completa de a
  /// tandas (la ventana sigue respondiendo) y recién entonces enciende la
  /// oclusión ambiental, para que no congele un cuadro al despegar.
  Future<void> _warmFullTier() async {
    final camera = scene.camera;
    if (_fullTierWarm || _warmingFull || camera == null) return;
    _warmingFull = true;
    _fullTierWarm = true; // para que el aspecto de vuelo pida el AO
    _setUpLook(ViewMode.flight);
    await scene.warmUp(
      [RenderView(camera: camera)],
      includeOffscreen: true,
      allShadingTiers: true,
      sliceBudget: _warmUpSlice,
    );
    _warmingFull = false;
    _setUpLook(mode.value);
  }

  /// Hojas al viento (`clima.md` §11.6): del mundo de ahora; se arman
  /// la primera vez y de nuevo si cambia el planeta.
  void _updateLeaves(double step) {
    final weather = _weather;
    if (weather == null) return;
    var leaves = _leaves;
    if (leaves == null || !identical(leaves.world, _world)) {
      if (leaves != null) scene.remove(leaves.root);
      leaves = _leaves = LeafDriftRenderer(_world)
        ..low = renderScale.value <= 0.6;
      scene.add(leaves.root);
    }
    leaves.update(
      step,
      camera: _cameraPosition,
      wind: weather.wind,
      gustAt: (p) => weather.windGustAt(p, _time),
      light: _sky.daylight + 0.3 * _sky.moonlight * (1 - _sky.daylight),
      visible: mode.value == ViewMode.flight,
    );
  }

  /// Hondo en la cueva, la resolución queda entera (ver [_applyScale]).
  bool _caveScaleHeld = false;

  /// `--escala-render N`: multiplica la resolución interna (2 = 4× los
  /// píxeles, el «proxy de 4K» de `vegetacion_matematica.md` §4).
  static double renderScaleFactor = 1;

  void _applyScale(double scale) {
    scale *= renderScaleFactor;
    renderScale.value = scale;
    _leaves?.low = scale <= 0.6;
    _clouds?.stepScale = QualityLevels.cloudStepFor(scale);
  }

  /// El cuadro más lento del último medio segundo, en milisegundos: el
  /// promedio de FPS esconde los tirones (un cuadro de 80 ms se siente).
  final ValueNotifier<double> worstFrameMs = ValueNotifier(0);
  double _worst = 0;
  int _frames = 0;
  double _frameTime = 0;

  static const _cycle = DayCycle();

  /// Donde amanece al empezar: el meridiano de referencia del ciclo de día
  /// (ahí son las 7:30 al arrancar el mundo).
  static final vm.Vector3 _morning = _cycle.sunDirection(
    (12 - _cycle.startHour) / 24 * _cycle.dayLength,
  );

  late final OrbitCameraController orbit;
  bool _underwater = false;

  /// El mar apagado para medir (`WL_SIN` con «mar»).
  bool _seaOff = false;
  CloudField? _cloudField;
  CloudRenderer? _clouds;
  bool _cloudsOff = false, _cloudsShown = true;
  WindLines? _wind;
  WindWispsRenderer? _wisps;

  /// Hojas y briznas que vuelan con el viento (`clima.md` §11.6).
  LeafDriftRenderer? _leaves;
  LeafDriftRenderer? get leaves => _leaves;
  GrassRenderer? _grass;
  bool _grassV1InScene = false;

  /// Hierba v2 (`grass_v2.md`), en prueba al lado de la de siempre: la
  /// tecla G alterna entre las dos para compararlas.
  GrassTilesRenderer? _grassTiles;
  int _helperWaited = 0, _helperTaken = 0;

  /// La hierba v2 (null hasta cargar): el picado esconde sus teselas
  /// sobre los trozos de voxels (`picar.md` §5).
  GrassTilesRenderer? get grassTiles => _grassTiles;
  final ValueNotifier<bool> grassV2 = ValueNotifier(true);
  void toggleGrass() => grassV2.value = !grassV2.value;

  SceneryRenderer? _scenery;
  RockPhoto? _rockPhoto;
  CloudPhoto? _cloudPhoto;
  WindPhoto? _windPhoto;
  SkyPhoto? _skyPhoto;

  /// Materiales de otros sistemas con la luz de la escenografía (las
  /// piezas de las bases, `construccion.md` §11).
  final List<PreprocessedMaterial> _sharedLook = [];

  /// Suma [m] a la luz de la escenografía: cámara, sol, cel y nubes.
  void shareSceneryLook(PreprocessedMaterial m) {
    if (_sharedLook.contains(m)) return;
    _sharedLook.add(m);
    CelStyle.applyTo(m);
    final clouds = _cloudField;
    if (clouds != null) setCloudShadowParams(m, clouds);
  }

  /// Arcos, cascadas y lagos de montaña (`worldgen.md` §13).
  LandmarkRenderer? _landmarks;

  /// Qué tan metida está la cámara en una nube, de 0 a 4.
  // Densidad de nube donde está la cámara (0–1) y su versión suavizada,
  // que es la que vela la vista.
  double _cloudInside = 0;
  double _cloudFog = 0;
  double _underFog = 0;

  /// Bajo techo de roca (`picar.md` §13): 0 al aire, 1 hondo en una
  /// cueva o un túnel. Lo pone el pico cada cuadro; sin sol ni cielo, la
  /// antorcha es la luz.
  double underground = 0;

  /// Lo mismo bajo el techo de una mazmorra (`mazmorras.md` §2.2). Lo pone
  /// el controlador de las mazmorras.
  double dungeonDark = 0;
  double _cover = 0;

  /// Hondo en las cuevas de ruido (`cuevas_v2.md` §5): 0 cerca del suelo,
  /// 1 a más de 14 u bajo él. Lo pone el pico; con él la neblina se vuelve
  /// oscura y cierra la vista donde terminan las secciones cargadas.
  double deepCave = 0;

  /// Cuánto está la cámara bajo el suelo natural (u; negativo, arriba).
  /// Lo pone el pico 4 veces por segundo; con él se esconde la hierba bajo
  /// tierra (`grass_v2.md`, «Bajo tierra»).
  double caveDepth = 0;

  /// Si el viajero va bajo tierra (lo pone el pico): la cámara de 3.ª no
  /// se sube al suelo de afuera y la frena la densidad de la cueva
  /// (`cuevas_v2.md` §7).
  bool Function()? cameraBuried;
  double _deep = 0;

  /// El color de esa neblina (y de la cáscara que tapa el cielo).
  // Roca oscura y tibia (`cuevas_v2.md` §13.4): azul, la cáscara del fondo
  // de una caverna se leía como cielo.
  static final caveFogColor = vm.Vector3(0.05, 0.042, 0.034);

  /// Cuánto del relleno del cielo se quita hondo en la cueva.
  static const caveSkyCut = 0.93;

  /// Dónde empieza y cuánto espesa la neblina de la cueva: corta y casi
  /// negra; a 20 u tapa la mitad, así el techo y los pilares se leen
  /// donde los toca una luz (`cuevas_v2.md` §7).
  static const caveFogStart = 16.0, caveFogDensity = 0.03;

  /// [underground] con su fundido (0..1): cuánto techo de roca hay sobre
  /// la cámara ahora. Las luces locales lo usan como «está oscuro aquí»
  /// (`lighting.md`, «Luz de verdad»).
  double get cover => _cover;

  /// La cámara bajo el agua (`water.md` §6.2): cuánto (0..1, con su
  /// fundido), a qué hondura (u) y el radio de la superficie sobre ella.
  double get underwaterAmount => _smooth01(_underFog);
  double get underwaterDepth => _underDepth;
  double get underwaterSurface => _underSurface;
  double _underDepth = 0, _underSurface = 0;
  final vm.Vector4 _underSent = vm.Vector4.zero();
  int _celVersion = -1;

  /// Reloj del mundo (olas, y más adelante el día y la noche).
  double _time = 0;
  late final CameraComponent _orbitCamera;
  late final FollowCamera _followCamera;
  final TravelerModel _traveler = TravelerModel();

  /// El ave dibujada (se rehace al cambiar de ave, tecla B).
  BirdModel? _birdModel;
  BirdModel get _bird => _birdModel!;
  int _birdSeed = 0;

  /// Marcas sobre la imagen; [project] las pasa a la pantalla.
  final ValueNotifier<WorldMarks> marks =
      ValueNotifier((
        mountPrompt: null,
        birdComing: null,
        tags: const [],
        hearts: const [],
      ));

  // ── Enganches del coop (`coop.md`) ──────────────────────────────────

  /// Cada cuadro, tras la física: [dt] del cuadro.
  void Function(double dt)? onFrame;

  /// Carreras (`coop_loop.md` §3): su cuadro y sus marcas en pantalla.
  void Function(double dt)? onRaceFrame;
  List<NameTag> Function()? raceTags;

  /// Plumas y santuarios (`coop_loop.md` §2, §4): su cuadro y marcas.
  void Function(double dt)? onLoopFrame;
  List<NameTag> Function()? loopTags;

  /// Recursos, fogatas y noche (`recursos.md`): su cuadro, tras las poses
  /// del viajero; y dónde reaparecer (dirección y hacia dónde mirar).
  void Function(double dt)? onCampFrame;

  /// Criaturas del Códice (`criaturas.md`): su cuadro y sus marcas.
  void Function(double dt)? onCreatureFrame;

  /// Las bases y la construcción (`construccion.md`), cada cuadro.
  void Function(double dt)? onBuildFrame;

  /// La música (`audio.md` §8), cada cuadro.
  void Function(double dt)? onMusicFrame;
  List<NameTag> Function()? creatureTags;

  /// Corazones grandes de las salvajes (`criaturas.md` §17.10.2).
  List<HeartTag> Function()? heartTags;

  /// Aldeas, liga y legendarios (`aldeas_y_liga.md`): su cuadro y marcas.
  void Function(double dt)? onVillageFrame;

  /// La tortuga colosal (`colosales.md` §7), cada cuadro, antes de la
  /// física (§12.6.3).
  void Function(double dt)? onColossusFrame;

  /// Las balsas (`balsa_y_viento.md` §6): se mueven y llevan a quien va
  /// encima antes de la física, como los titanes.
  void Function(double dt)? onRaftFrame;

  /// Quien lleva la espadilla: se queda con los controles de caminar.
  FlightInput Function(FlightInput input)? helm;

  /// La salvaje que aguantas encima (`doma_ganada.md`): recibe tus teclas
  /// y devuelve por dónde corre ella (con [FlightInput.walk] puesto).
  FlightInput Function(FlightInput input, double dt)? wildHelm;

  /// El agarre en la prueba (null: la estamina de siempre): lo muestra el
  /// arco de la derecha de la mira.
  double? wildGrip;
  bool wildSlipping = false;

  /// Solo la vista gira [angle] (la salvaje dobla y tú con ella).
  void turnView(double angle) => _followCamera.carry(angle);

  /// La vista y el cuerpo giran [angle] con la cubierta.
  void turnWithDeck(double angle) {
    _followCamera.carry(angle);
    for (final r in [_sim, _simPrev, _view]) {
      final f = r.rider;
      final up = f.position.normalized();
      f.forward = f.forward * math.cos(angle) +
          up.cross(f.forward) * math.sin(angle);
    }
  }

  /// El mapa, la cartografía y el catalejo (`mapa_y_marcas.md`), cada
  /// cuadro.
  void Function(double dt)? onMapFrame;

  /// `--temblor-viejo`: los titanes después del dibujo, como antes.
  static bool lateColossus = false;
  List<NameTag> Function()? villageTags;

  /// Quién fabrica qué en las estaciones (`granja.md` §9.7).
  List<NameTag> Function()? farmTags;
  (vm.Vector3, vm.Vector3)? Function()? spawnSpot;

  /// Hacia dónde mira el viajero al aparecer sin fogata ni cama (null: de
  /// lado al sol, como siempre): el claro de práctica mientras dure el
  /// circuito (`tutorial_combate.md` §2.1).
  /// Recibe dónde aparece: aún no hay viajero ([localState]).
  vm.Vector3? Function(vm.Vector3 at)? spawnLookAt;

  /// El viajero (para las poses de talar y la antorcha) y la cámara.
  TravelerModel get traveler => _traveler;

  /// Lo alto de la cabeza del ave, en el mundo.
  vm.Vector3 birdHeadTop(vm.Vector3 up) => _bird.headTop(up);
  Node get cameraNode => _followCamera.node;

  /// Cámara libre de la fase 9: mezcla [amount] (0..1) hacia [eye] mirando
  /// hacia [view] (`construccion.md` §5).
  /// Para los guiones de fotos: una cámara fija (ojo, a dónde mira) que
  /// gana a cualquier [followOverride] (la cámara libre de construcción
  /// la soltaba cada cuadro). Null: nada.
  (vm.Vector3, vm.Vector3)? photoCam;

  /// El terreno ya se ve con todo su detalle (para grabar).
  bool get terrainSettled => _terrain?.settledAt(_cameraPosition) ?? false;

  void followOverride(vm.Vector3? eye, vm.Vector3? view, double amount) {
    if (photoCam case (final e, final at)?) {
      eye = e;
      view = (at - e)..normalize();
      amount = 1;
    }
    _followCamera
      ..overrideEye = eye
      ..overrideView = view
      ..overrideAmount = amount;
  }

  double get firstPersonAmount => _followCamera.firstPersonAmount;

  /// 1.ª o 3.ª persona a pie (para los guiones de fotos, como F3).
  set firstPersonView(bool on) => _followCamera.firstPerson = on;

  /// Cuánto mira abajo (+) o arriba (−) la cámara (rad).
  double get lookPitch => _followCamera.lookPitch;

  /// El campo de visión vertical de la cámara (radianes).
  double get fovY => _followCamera.fovY;

  /// Las manos de 1.ª persona encogidas hacia los ojos: plano cercano
  /// ajustado (`combate.md` §18.27).
  set handsTucked(bool v) => _followCamera.tightNear = v;

  /// Sacudida de la cámara al golpear (`primera_persona.md` §3).
  void cameraKick(double yaw, double pitch) => _followCamera.kick(yaw, pitch);

  /// Zoom leve al tensar el arco (0–1, `combate.md` §17.3).
  set aimZoom(double v) => _followCamera.aimZoom = v;

  /// Aumento del catalejo (1 = sin catalejo; `mapa_y_marcas.md` §6.2).
  set scopeZoom(double v) => _followCamera.scope = v;

  /// Hacia dónde mira la cámara (unitario; el rayo del catalejo).
  vm.Vector3 get cameraLook => _followCamera.view;

  /// Apuntar en 3.ª persona: la cámara sobre el hombro (`combate.md`
  /// §17.9).
  set shoulderAim(double v) => _followCamera.shoulderAim = v;

  /// Tensando el arco: la vista de 3.ª persona sube a la de los ojos
  /// (`combate.md` §5.0).
  set aimLift(double v) => _followCamera.aimLift = v;

  /// Pescando en 3.ª persona: la cámara sobre el hombro, más suave
  /// (`pesca_y_cocina.md` §4.2.12).
  set fishingShoulder(double v) => _followCamera.fishingShoulder = v;

  /// La cámara hacia el lado al que jalas el pez (`pesca_y_cocina.md`
  /// §4.2.10).
  void cameraPull(double yaw, double roll) => _followCamera
    ..pullYaw = yaw
    ..pullRoll = roll;

  /// La vista con peso del golpe (`combate.md` §18.11).
  void cameraLean(double roll, double pitch, double push) => _followCamera
    ..leanRoll = roll
    ..leanPitch = pitch
    ..leanPush = push;

  /// Que el mundo avance a [scale] del tiempo real durante [seconds]
  /// (0: parón de impacto; 0,25: cámara lenta del parry, `combate.md`
  /// §4.6). Si ya hay uno, gana el más largo y el más lento.
  void slowTime(double seconds, double scale) {
    if (autopilot || seconds <= 0) return;
    if (_slowLeft <= 0) _slowScale = 1;
    _slowLeft = math.max(_slowLeft, seconds);
    _slowScale = math.min(_slowScale, scale.clamp(0.0, 1.0));
  }

  double _slowLeft = 0, _slowScale = 1;

  /// Lo que la cámara tenía a pie antes de montar (para volver al bajar).
  final _rideCamera = RideCameraMode();

  /// La brisa de las plumas (`fauna_por_planeta.md` §5): sube el vuelo
  /// de cualquier montura voladora (el ave, y las que planean).
  double boostScale = 1, topSpeedScale = 1;

  /// El equipo del ave y el de la montada (§5) que no es estamina: × de
  /// lo que cae planeando y × del nado. Los ponen la obra y las criaturas.
  double birdGlideScale = 1, creatureGlideScale = 1, creatureSwimScale = 1;

  /// La montada vuela o planea (la brisa también la sube).
  bool creatureFlies = false;

  /// Lo que comieron tu montura y tu compañera (`pesca_y_cocina.md`
  /// §6.5): la rapidez montada la lee aquí; la pelea y, cuando exista, la
  /// estamina de las monturas, también.
  final CreatureMeals creatureMeals = CreatureMeals();

  /// La estamina de la montura (`loop_criaturas.md` §4.2): solo mueve el
  /// boost de Shift; sin ella se va a la velocidad normal.
  final MountStamina mountStamina = MountStamina();

  /// Lo que el equipo cambia de la estamina: el del ave lo pone la
  /// construcción; el de la criatura montada, las criaturas.
  StaminaGear birdStaminaGear = StaminaGear.none;
  StaminaGear creatureStaminaGear = StaminaGear.none;

  /// Para el arco de la derecha de la mira (null: no se monta).
  final ValueNotifier<MountStaminaHud?> mountStaminaHud = ValueNotifier(null);

  /// Dónde está tu compañera de afuera (null: no hay o la montas) y su
  /// nombre; lo pone la fase de criaturas cada cuadro. [companionAte] la
  /// hace comer (gesto) cuando le das un plato.
  vm.Vector3? companionAt;
  String? companionName;
  void Function()? companionAte;

  /// El mundo para consultar el suelo (plumas, santuarios).
  PlanetFlightWorld get flightWorld => _world;

  /// La semilla del planeta cargado (null antes de cargar).
  int? get planetSeed => _config?.seed;

  /// La capa de nubes (null antes de cargar).
  CloudField? get cloudField => _cloudField;

  /// Las ondas del agua (`water.md` §11): quien toque el agua llama
  /// `waterRipples.touch(posición, fuerza)` (o usa un [WakeEmitter]).
  WaterRipples get waterRipples => _world.waves.ripples;
  final WakeEmitter _riderWake = WakeEmitter(), _birdWake = WakeEmitter();

  /// Estelas y chapuzones del viajero y del ave (`water.md` §11.2).
  void _touchWater(double step) {
    final ripples = _world.waves.ripples;
    vm.Vector3 surface(vm.Vector3 p) {
      final d = p.normalized();
      return d..scale(_world.surfaceRadius(d));
    }

    void wake(WakeEmitter e, vm.Vector3 p, bool inWater, double size) {
      final d = p.normalized();
      // Lejos del agua (o muy arriba): nada que tocar.
      if (p.length - _world.seaRadius > 260 || !_world.isWater(d)) {
        e.reset();
        return;
      }
      final h = p.length - _world.surfaceRadius(d);
      e.step(step, p, h, inWater, ripples, size: size, surface: surface);
    }

    final bird = _sim.bird.body;
    wake(_birdWake, bird.position, bird.inWater, _sim.mounted ? 2 : 1.4);
    _splashSound(_birdWake, _birdSplash, step, bird.position, 2);
    if (_sim.mounted) {
      _riderWake.reset();
    } else {
      // Buceando cuenta como fuera: al sumergirse y al salir, chapuzón
      // (`pesca_y_cocina.md` §5.4.1); bajo el agua, sin estela arriba.
      final r = _sim.rider;
      wake(_riderWake, r.position, r.inWater && !r.isDiving, 1);
      _splashSound(_riderWake, _riderSplash, step, r.position, 1);
    }
    _wingSound(step);
  }

  // ── Sonidos del ave y del agua (`audio.md` §10.9) ─────────────────

  final sounds.WingSounds _wings = sounds.WingSounds();
  final sounds.SplashGate _birdSplash = sounds.SplashGate(),
      _riderSplash = sounds.SplashGate();

  /// De qué lado suena [p] (0 izquierda, 1 derecha).
  double _panTo(vm.Vector3 p) {
    final to = p - _cameraPosition;
    final look = cameraLook;
    final up = _cameraPosition.normalized();
    return sounds.panFor((x: to.x, y: to.y, z: to.z),
        (x: look.x, y: look.y, z: look.z), (x: up.x, y: up.y, z: up.z));
  }

  void _splashSound(WakeEmitter e, sounds.SplashGate gate, double step,
      vm.Vector3 p, double size) {
    final s = e.splash;
    if (!gate.step(step, s != null) || s == null) return;
    final ev = sounds.splash(
      entering: s.entering,
      down: s.down,
      distance: p.distanceTo(_cameraPosition),
      size: size,
      pan: _panTo(p),
    );
    if (ev != null) GameSounds.play(ev);
  }

  void _wingSound(double step) {
    final b = _sim.bird.body;
    for (final e in _wings.step(
      step,
      wingPhase: b.wingPhase,
      strength: (b.lift / 3.5).clamp(0.0, 1.0),
      airborne: !b.isGrounded && !b.inWater,
      speed: b.speed.abs(),
      distance: b.position.distanceTo(_cameraPosition),
      pan: _panTo(b.position),
      size: 1.6,
    )) {
      GameSounds.play(e);
    }
  }

  /// El clima (`clima.md` §10), null antes de cargar.
  WeatherRig? get weather => _weather;
  WeatherRig? _weather;

  /// Cambió nuestra ave (tecla B).
  void Function(int seed)? onBirdChanged;

  /// Nombres sobre los otros jugadores.
  List<NameTag> Function()? nameTags;

  /// Lo de los demás que aparta las nubes (`clouds.md` §4.1): sus
  /// jugadores y aves, con [cloudMoversOf]. Cada PC dibuja los huecos con
  /// las posiciones que ya recibe; no se manda nada nuevo.
  Iterable<CloudMover> Function()? cloudMovers;

  /// Techos para la lluvia (`clima.md` §10.11): cada feature pone el suyo
  /// (el picado, la construcción, los pueblos). Para una dirección desde
  /// el centro del planeta, el radio de lo sólido más alto de esa columna
  /// (null: nada). Bajo eso no caen gotas ni salpica el suelo.
  final Map<Object, double? Function(vm.Vector3 dir)> rainRoofs = {};

  /// Lo más alto de todos los [rainRoofs] en la columna [dir].
  double? rainRoofAt(vm.Vector3 dir) {
    double? top;
    for (final f in rainRoofs.values) {
      final t = f(dir);
      if (t != null && (top == null || t > top)) top = t;
    }
    return top;
  }

  /// Los anillos de [waterRipples] para los lagos y el agua de celdas
  /// (`water.md` §11): se arman una vez por cuadro.
  final RippleUniforms rippleUniforms = RippleUniforms();

  /// Más cosas que pisan la nieve (criaturas, `clima.md` §10.8): las pone
  /// su controlador. El viajero, su ave y los demás jugadores ya van.
  Iterable<SnowWalker> Function()? snowWalkers;

  /// Quién de un viajero con su ave aparta las nubes: montado, solo el
  /// ave; si no, el viajero (a pie o cayendo) y el ave por su lado.
  static Iterable<CloudMover> cloudMoversOf(Object id, RideState s) => [
        if (!s.mounted)
          (id: (id, 'viajero'), position: s.rider.position, size: 0.8),
        (id: (id, 'ave'), position: s.bird.body.position, size: 1.2),
      ];

  /// Invitado: lleva la hora del mundo hacia la del anfitrión.
  WorldClockSync? clockSync;

  /// Lugar al aparecer: cada jugador un poco al lado del anterior.
  int spawnSlot = 0;

  /// El estado de la física más reciente (lo que se manda por red).
  RideState get localState => _sim;

  /// El estado que se dibuja (interpolado): para pegar cosas al ave.
  RideState get viewState => _view;
  int get birdSeed => _birdSeed;
  double get worldTime => _time;

  /// Cuánto día hay (0 noche cerrada, 1 pleno día): para la música.
  double get daylight => _sky.daylight;

  /// Hacia el sol (unitario; de noche, la luna va del otro lado).
  vm.Vector3 get sunDirection => _sky.sunDirection;

  /// Cuánto oscurece la sombra del titán del cielo donde está la cámara
  /// (0 a 1; lo pone el controlador de titanes, `colosales.md` §12.3):
  /// apaga los rayos de sol del aire.
  double titanShade = 0;

  /// Etapas de la neblina a la sombra de un titán (`colosales.md` §12.3),
  /// para fotos lado a lado con `--neblina-titan N`: 0 como antes; 1 sin
  /// brillo del sol en la neblina; 2 además sin rayos del motor; 3 además
  /// la neblina más oscura; 4 además sin destello y con menos resplandor;
  /// 5 además sin el color del cielo en la neblina. El juego usa la última.
  static int titanHazeStage = 5;

  /// Lo que baja el resplandor (bloom) a la sombra de un titán (etapa 4).
  static const titanBloomCut = 0.6;

  /// Lo que oscurece la sombra de un titán el color de la neblina (etapa 3).
  static const titanHazeDark = 0.35;

  /// Densidad de nube donde está la cámara, 0..1 (el ambiente la usa
  /// para apagar el viento, `audio.md` §9.1).
  double get cloudInside => _cloudInside;

  /// Los hilos de viento (su soplo suena, `audio.md` §10.4).
  WindWispsRenderer? get windWisps => _wisps;

  /// Invitado al entrar: la hora del anfitrión, de una vez.
  void setWorldTime(double value) => _time = value;
  vm.Vector3 get cameraPosition => _cameraPosition;

  /// Lo que la cámara puede ver en este cuadro (`rendimiento.md` §10.15).
  ViewCone? viewCone;

  /// Hacia dónde mira la cámara en el plano del suelo (radar, `coop.md`
  /// §6.1).
  vm.Vector3 get cameraHeading => _followCamera.heading;
  late final SkyRig _sky;

  late final Node _orbitNode;
  TerrainRenderer? _terrain;

  /// El terreno dibujado (null hasta cargar): el picado lo hunde bajo los
  /// trozos de voxels (`picar.md` §5).
  TerrainRenderer? get terrain => _terrain;
  OceanRenderer? _ocean;
  ThermalRenderer? _thermals;
  PlanetConfig? _config;
  late TerrainSampler _sampler;
  late PlanetFlightWorld _world;
  /// El viajero y su ave (`mount.md`).
  late Ride _ride;
  FlightPhysics get _physics => _ride.walker;

  /// Lo que se dibuja: entre los dos últimos pasos de la física
  /// ([_simPrev] y [_sim]), así se ve suave a cualquier FPS.
  late RideState _view;

  /// El cuerpo que se sigue y se dibuja como "el jugador": el ave montada
  /// o el viajero.
  FlightState get _flight => _view.active;

  /// La física corre a paso fijo (120 Hz), nunca atada a los FPS
  /// (`flight.md`, «Física a paso fijo»).
  late RideState _sim;
  late RideState _simPrev;
  final FixedStep _clock = FixedStep();

  /// Un toque de la acción o de E en un cuadro sin pasos de física no se
  /// pierde: lo recibe el paso siguiente.
  bool _actionLatch = false;
  bool _interactLatch = false;

  /// La E de [_interactLatch] va al ave bajo el punto de mira (`mount.md`
  /// §15.7): solo así la monta.
  bool _interactAimed = false;

  /// X: llamar al ave en el siguiente paso (`mount.md` §15).
  bool _callLatch = false;

  /// Ctrl (o LT): esquivar en el siguiente paso de la física.
  bool _dodgeLatch = false;

  /// Un paso de la estamina de la montura. Devuelve el boost que vale.
  bool _stepMountStamina(double dt, FlightInput input, vm.Vector3? walk) {
    final riding = _sim.mounted || _onCreature;
    // A pie, con hambre no hay impulso (`progresion_y_automatizacion.md`
    // §3.1).
    if (!riding) return input.boost && !hunger.starving;
    final body = _sim.active;
    final moving = walk != null
        ? walk.length2 > 0.04
        : (!body.isGrounded || input.pitch.abs() > 0.1);
    final ok = mountStamina.step(
      dt,
      wantsBoost: input.boost && moving,
      mealBonus: creatureMeals.mountStaminaBonus,
      gear: _onCreature ? creatureStaminaGear : birdStaminaGear,
    );
    return input.boost && (ok || !moving);
  }

  void _publishMountStamina() {
    final riding = _sim.mounted || _onCreature;
    if (!riding) {
      if (mountStaminaHud.value != null) mountStaminaHud.value = null;
      return;
    }
    final grip = wildGrip;
    if (grip != null) {
      final hud = MountStaminaHud(
        fraction: (grip * 200).round() / 200,
        arcScale: 1,
        buffed: false,
        exhausted: wildSlipping,
      );
      if (hud != mountStaminaHud.value) mountStaminaHud.value = hud;
      return;
    }
    final s = mountStamina;
    // Redondeado: el arco se redibuja solo si cambia a la vista.
    final hud = MountStaminaHud(
      fraction: (s.fraction * 200).round() / 200,
      arcScale: (s.arcScale * 100).round() / 100,
      buffed: creatureMeals.mountStaminaBonus > 0,
      exhausted: s.exhausted,
    );
    if (hud != mountStaminaHud.value) mountStaminaHud.value = hud;
  }

  /// La vida del jugador (`loop_criaturas.md` §14.1).
  final Health health = Health();

  /// El hambre suave (`progresion_y_automatizacion.md` §3).
  final PlayerHunger hunger = PlayerHunger();

  /// Hay una pelea mía (lo pone el combate): el hambre baja más.
  bool fighting = false;

  /// Corre a pie con Shift (lo último que pidió el paso de la física).
  bool _runningOnFoot = false;

  /// Vida (0..1) para el arco junto a la mira; solo cambia si cambia.
  final ValueNotifier<double> healthFraction = ValueNotifier(1);

  /// Blanco de la pantalla al quedarse sin vida (0..1): sube, reaparece
  /// en blanco y baja.
  final ValueNotifier<double> whiteout = ValueNotifier(0);

  /// Segundos desde que se quedó sin vida (negativo: no está muriendo).
  double _deathT = -1;
  static const _fadeIn = 0.6, _fadeOut = 0.8;

  PlanetConfig? get config => _config;

  /// Suelta lo que no cuelga solo de este juego (`mundos.md` §8.5): los
  /// hilos del pasto y del agua, y los ganchos estáticos que apuntan a su
  /// planeta. Lo demás (escena, mallas) lo junta el recolector al soltar
  /// la página. Se llama después de soltar los sistemas.
  void dispose() {
    _disposed = true;
    _occlusion?.dispose();
    _ocean?.dispose();
    _grassTiles?.dispose();
    _grass?.dispose();
    if (identical(SceneryRenderer.current, _scenery)) {
      SceneryRenderer.current = null;
    }
    GameSounds.windAt = null;
    PlanetLeafWorld.current = null;
    CloudRenderer.titanShadow = null;
    TitanGroundShadow.clear();
    titanShade = 0;
  }

  // ── Lo que tapa el terreno (`rendimiento.md` §10.11) ───────────────

  TerrainOcclusion? _occlusion;
  double _settledClock = 0;
  vm.Vector3? _settledAt;

  void _hideBehindTerrain(double dt) {
    final terrain = _terrain, config = _config;
    if (terrain == null || config == null) return;
    var o = _occlusion;
    if (o == null || !identical(o.config, config)) {
      o?.dispose();
      o = _occlusion = TerrainOcclusion(config);
      _settledAt = null;
    }
    final eye = _cameraPosition;
    // Tras un salto largo el terreno tarda en afinarse: mientras tanto no
    // tapa nada, porque se dibuja otra forma.
    _settledClock += dt;
    if (_settledClock > 0.5) {
      _settledClock = 0;
      if (terrain.settledAt(eye)) _settledAt = eye.clone();
    }
    final above = eye.length - _world.floorRadius(eye.normalized());
    final near = _settledAt;
    o.frame(eye, dt, terrain.sinks,
        trust: near != null &&
            near.distanceToSquared(eye) < 150 * 150 &&
            underground == 0 &&
            above > 0 &&
            above < TerrainOcclusion.maxHeight);
  }

  /// Ya se soltó: la carga que siga en vuelo no arma nada más.
  bool get disposed => _disposed;
  bool _disposed = false;

  /// Prepara el motor y el ambiente. Se llama una sola vez.
  Future<void> init() async {
    await Scene.initializeStaticResources();
    _sky = SkyRig(scene, cycle: _cycle);
    scene.add(_traveler.root);
    _wind = await WindLines.create();
    scene.add(_wind!.root);
    _wisps = await WindWispsRenderer.create();
    scene.add(_wisps!.root);
  }

  /// Genera (o regenera) el planeta y pone al viajero en un prado.
  Future<void> loadPlanet(PlanetConfig config) async {
    _loadingPlanet = true;
    try {
      await _loadPlanet(config);
    } finally {
      _loadingPlanet = false;
    }
  }

  bool _loadingPlanet = false;

  /// Cuánto queda de la exposición con la luna alta (`NightLook`).
  /// `WL_NOCHE=<número>` la cambia para comparar en las fotos.
  static final double nightExposure =
      double.tryParse(Platform.environment['WL_NOCHE'] ?? '') ??
          NightLook.exposureKeep;

  /// Si todavía carga el planeta (las fotos esperan a que termine).
  bool get planetLoading => _loadingPlanet || _config == null;

  /// Qué está haciendo la carga ahora (para la pantalla de carga).
  final ValueNotifier<String> loadStage =
      ValueNotifier('Generando el mundo…');

  /// Cuánto tardó cada etapa de la última carga, en ms (`--medir`).
  final Map<String, int> loadTimes = {};
  final _loadWatch = Stopwatch();
  void _loadStep(String name) {
    loadTimes[name] = _loadWatch.elapsedMilliseconds;
    MemLog.stage(name);
    _loadWatch.reset();
  }

  Future<void> _loadPlanet(PlanetConfig config) async {
    // El Códice del planeta (`fauna_por_planeta.md` §6), antes que nada
    // mire las especies: el de la sala, el que pide `--codice`, o el de
    // la partida (clásico si ya existía sin modo; generado si es nuevo).
    final codexMode =
        nextCodexMode ??
        codexOverride ??
        (TestSandbox.isolated
            ? CodexMode.classic
            : CreatureStore().modeOf(config.seed));
    nextCodexMode = null;
    PlanetCodex.use(config.seed, codexMode);
    // Los titanes del planeta, con el mismo modo (`fauna_por_planeta.md`
    // §7): en modo clásico, los de siempre.
    final titanSeed = titanSeedOverride;
    TitanForms.use(
      titanSeed ?? config.seed,
      classic: titanSeed == null && codexMode == CodexMode.classic,
    );
    loadTimes.clear();
    _loadWatch
      ..reset()
      ..start();
    // Continentes y puntos de interés (`worldgen.md` §15): una vez por
    // semilla, en isolates, con caché en disco.
    if (config.atlas == null) {
      loadStage.value = 'Dibujando continentes…';
      config = config.withAtlas(await AtlasLoader.load(config));
      _loadStep('atlas');
    }
    final sampler = TerrainSampler(config);
    final world = PlanetFlightWorld(sampler);
    final thermals = ThermalRenderer(world.thermals);

    _ocean?.dispose();
    _grassTiles?.dispose();
    _grass?.dispose();
    for (final old in [
      _terrain?.root,
      _ocean?.root,
      _thermals?.root,
      if (_grassV1InScene) _grass?.root,
      _grassTiles?.root,
      _scenery?.root,
      _landmarks?.root,
    ]) {
      if (old != null) scene.remove(old);
    }
    _clouds?.removeFrom(scene);
    _weather?.removeFrom(scene);

    _grassV1InScene = false;
    final firstLoad = _config == null;
    _config = config;
    _sampler = sampler;
    _world = world;
    _birdSeed = preferredBird ?? config.seed * 31 + 1;
    final genome = BirdGenome.fromSeed(_birdSeed);
    _ride = Ride(world: world, genome: genome);
    _setBirdModel(genome);
    if (firstLoad) {
      _setUpCameras(config);
    } else {
      _followCamera.world = world;
    }
    _spawn();
    if (firstLoad && startHour != null) setHour(startHour! % 24);

    // El terreno se arma alrededor de donde mira la cámara activa.
    final terrain = (await TerrainRenderer.create(config))
      ..detail = mode.value == ViewMode.flight ? _flightDetail : 2.2;
    _applyMode(mode.value);
    _loadStep('inicio');
    loadStage.value = 'Levantando montañas y valles…';
    await terrain.load(_cameraPosition);
    _loadStep('terreno');
    _terrain = terrain;
    _ocean = await OceanRenderer.create(
      config,
      world.waves,
      sunDirection: _sky.sunDirection,
    );
    _cloudField = CloudField(seaRadius: config.radius, seed: config.seed);
    _clouds = await CloudRenderer.create(_cloudField!)
      ..stepScale = QualityLevels.cloudStepFor(renderScale.value);
    final oldWeather = _weather;
    if (oldWeather != null) {
      warmUpExtras.removeWhere(oldWeather.warmUpNodes.contains);
    }
    _weather = await WeatherRig.create(
        sampler: sampler, seed: config.seed, baseClouds: _cloudField!)
      ..applyEnvironment(_time)
      ..onHurt = hurtPlayer;
    warmUpExtras.addAll(_weather!.warmUpNodes);
    _ocean!.setClouds(_cloudField!);
    terrain.setClouds(_cloudField!);
    // La hierba vieja no se arma en la carga: solo si se pide
    // ([_loadOldGrass], `rendimiento.md` §10).
    _grass = null;
    _loadStep('mar y nubes');
    loadStage.value = 'Sembrando el pasto…';
    _grassTiles = await GrassTilesRenderer.create(config)
      ..setClouds(_cloudField!);
    await _grassTiles!.load(_flight.position);
    _loadStep('pasto');
    _scenery = await SceneryRenderer.create(config, world.obstacles)
      ..setClouds(_cloudField!);
    loadStage.value = 'Poniendo árboles y piedras…';
    await _scenery!.load(_cameraPosition);
    _loadStep('escenografia');
    _landmarks = await LandmarkRenderer.create(
      config,
      onSolids: (key, solids) => solids == null
          ? world.obstacles.remove(key)
          : world.obstacles.put(key, solids),
    );
    _landmarks?.setClouds(_cloudField!);
    await _landmarks?.load(_cameraPosition);
    _loadStep('puntos de interes');
    loadStage.value =
        'Preparando los gráficos…\n(tarda menos de un minuto; la primera vez, '
        'un poco más)';
    _thermals = thermals;
    thermals.root.visible = mode.value == ViewMode.flight;
    scene
      ..add(terrain.root)
      ..add(_ocean!.root)
      ..add(thermals.root)
      ..add(_grassTiles!.root)
      ..onFrameView = ((view) => _grassTiles?.lookAhead(view))
      ..add(_scenery!.root);
    _clouds!.addTo(scene);
    _weather!.addTo(scene);
    if (_landmarks != null) scene.add(_landmarks!.root);
    await _warmUp();
    // Para aislar costos al medir (`rendimiento.md` §3): WL_SIN=arboles,
    // puntos,pasto,nubes,mar apaga esos sistemas (solo se dibujan; la lógica sigue).
    final off = (Platform.environment['WL_SIN'] ?? '').split(',');
    if (off.contains('arboles')) _scenery!.root.visible = false;
    if (off.contains('puntos')) _landmarks?.root.visible = false;
    if (off.contains('pasto')) _grassTiles!.root.visible = false;
    if (off.contains('nubes')) {
      _cloudsOff = true;
      _clouds!.visible = false;
    }
    if (off.contains('mar')) {
      _seaOff = true;
      _ocean!.root.visible = false;
    }
    _loadStep('shaders');
  }

  /// Compila de una vez, en la pantalla de carga, todos los shaders que el
  /// juego puede necesitar. Sin esto el motor los compilaba la primera vez
  /// que algo salía en pantalla (en OpenGL, en el hilo de dibujo): al volar
  /// y darse vuelta o picar al agua, un cuadro de más de 1 s (el contador
  /// marcaba 1 FPS). Con las dos variantes de luz (con y sin oclusión
  /// ambiental). Dos pasadas: la primera espera los shaders que el motor
  /// carga a pedido y no compila nada (con una sola, el primer cuadro del
  /// juego tardaba 18 s).
  /// Cosas que no están en la escena al cargar pero se verán después (el
  /// escudo de las carreras): se precompilan igual, así no dan un tirón
  /// la primera vez.
  final List<Node> warmUpExtras = [];

  /// Corre el cuadro de una fase sin que un error suyo congele todo el
  /// juego (pasó: un NaN en la fauna dejó el juego en 0 FPS). El error se
  /// anota una vez por sistema y el resto sigue.
  final Set<String> _failed = {};
  void _guard(String name, void Function(double)? fn, double step) {
    if (fn == null) return;
    try {
      fn(step);
    } catch (e, st) {
      if (_failed.add(name)) {
        debugPrint('Error en el cuadro de «$name»: $e');
        debugPrint('$st');
      }
    }
  }

  Future<void> _warmUp() async {
    final camera = scene.camera;
    if (camera == null) return;
    // La variante completa (con AO) solo si se abre en Alta.
    final full = qualityMode.value == QualityMode.high;
    _fullTierWarm = full;
    _setUpLook(ViewMode.flight);
    // El motor salta lo oculto al precompilar: lo que solo aparece al
    // despegar (rayitas de velocidad, hilos de viento, motas de las
    // corrientes) se compilaba la primera vez que se veía y congelaba el
    // juego casi un segundo (el dueño: "empecé a volar y me bajó a 13").
    final hidden = [_wind?.root, _wisps?.root]
        .whereType<Node>()
        .where((n) => !n.visible)
        .toList();
    for (final n in hidden) {
      n.visible = true;
    }
    _thermals?.showAllForWarmUp();
    // Los pipelines del motor, en cada etapa y cada minuto (rendimiento
    // §7.5).
    MemLog.size('pipelines',
        () => scene.renderStats.latest?.pipelineCacheSize ?? -1);
    // Lo que crece al jugar (`rendimiento.md` §9): nodos de la escena y
    // lo que dibujó el último cuadro.
    MemLog.size('nodos', () {
      var n = 0;
      void walk(Node x) {
        n++;
        for (final c in x.children) {
          walk(c);
        }
      }

      walk(scene.root);
      return n;
    });
    MemLog.size('draws', () => scene.renderStats.latest?.counters.draws ?? -1);
    MemLog.size(
        'enviados', () => scene.renderStats.latest?.counters.submitted ?? -1);
    MemLog.size(
        'descartados', () => scene.renderStats.latest?.counters.culled ?? -1);
    MemLog.size('instancias',
        () => scene.renderStats.latest?.counters.instances ?? -1);
    // Promedios desde la línea anterior (ms ×10, enteros).
    int avg(List<double> acc) {
      final v = acc[1] == 0 ? 0 : (acc[0] / acc[1] * 10).round();
      acc[0] = 0;
      acc[1] = 0;
      return v;
    }

    MemLog.size('tickMs10', () => avg(_memTick));
    MemLog.size('renderMs10', () => avg(_memRender));
    MemLog.stage('shaders:antes');
    // De noche el sol no da sombra y eso pide otras variantes (el reflejo
    // del agua compilaba una al anochecer: tirón de ~320 ms en vuelo).
    final light = scene.directionalLight;
    final castsShadow = light?.castsShadow ?? false;
    if (light != null) {
      light.castsShadow = !castsShadow;
      await scene.warmUp(
        [RenderView(camera: camera)],
        includeOffscreen: true,
        allShadingTiers: full,
        sliceBudget: _warmUpSlice,
      );
      light.castsShadow = castsShadow;
      MemLog.stage('shaders:otra-sombra');
    }
    for (var pass = 0; pass < 2; pass++) {
      // De a tandas cortas que devuelven el control a Windows entre una y
      // otra: compilarlo todo de un golpe bloqueaba el hilo principal
      // tanto que Windows marcaba la ventana «No responde».
      await scene.warmUp(
        [RenderView(camera: camera)],
        includeOffscreen: true,
        allShadingTiers: full,
        sliceBudget: _warmUpSlice,
        extraNodes: warmUpExtras,
      );
      MemLog.stage('shaders:pasada$pass');
    }
    for (final n in hidden) {
      n.visible = false;
    }
    _setUpLook(mode.value);
  }

  /// El ave que eligió el jugador (`mount.md` §14.7); null: la del
  /// planeta.
  static int? preferredBird;

  /// Opción (Esc): en el aire W baja y S sube (como un avión).
  static bool invertFlight = false;

  /// Opción (Esc): tope de cuadros por segundo (`render_quality.md` §4);
  /// null: sin tope (lo que dé la pantalla).
  static double? fpsLimit;

  /// Solo pruebas (`--cuadro-lento <ms>`): cada cuadro tarda al menos
  /// esto en el hilo de la interfaz, como en una PC lenta, para probar
  /// que las teclas no se atrasan (`ui.md` §13.8.1).
  static int slowFrameMs = 0;

  /// Elige el ave de semilla [seed] y la recuerda (también al cambiar de
  /// planeta o entrar a una sala).
  void chooseBird(int seed) {
    preferredBird = seed;
    setBird(seed);
  }

  /// TEMPORAL (B): cambia a otra ave generada, para ver variantes.
  void nextBird() => setBird(_birdSeed + 1);

  /// Cambia a el ave de semilla [seed].
  void setBird(int seed) {
    if (_config == null) return;
    _birdSeed = seed;
    onBirdChanged?.call(seed);
    final genome = BirdGenome.fromSeed(_birdSeed);
    for (final r in [_sim, _simPrev, _view]) {
      _ride.setGenome(r, genome);
    }
    _setBirdModel(genome);
  }

  BirdLineage get birdLineage => _view.bird.genome.lineage;

  /// La envergadura del ave (u): F6 montado pone la salvaje fuera de las
  /// alas (`combate.md` §9.2).
  double get birdWingspan => _view.bird.genome.wingspan;

  /// El nombre corto del ave, como el de cualquier criatura
  /// (`fauna_por_planeta.md` §5): «Fénix carmesí».
  String get birdTitle {
    final n = _view.bird.genome.palette.name;
    return n.isEmpty ? 'Ave' : '${n[0].toUpperCase()}${n.substring(1)}';
  }

  /// Nombre de la paleta del ave (para el HUD).
  String get birdName {
    final g = _view.bird.genome;
    return '${g.palette.name} · envergadura ${g.wingspan.toStringAsFixed(1)} u';
  }

  void _setBirdModel(BirdGenome genome) {
    final old = _birdModel;
    if (old != null) scene.remove(old.root);
    _birdModel = BirdModel(genome);
    // Se coloca en el siguiente cuadro.
    scene.add(_birdModel!.root);
  }

  /// E: montar, bajar o llamar al ave (lo recibe el siguiente paso).
  /// [aimed]: el ave es el objetivo bajo el punto de mira; sin eso no la
  /// monta, y si ya está cerca tampoco la llama (`mount.md` §15.7).
  void interact({bool aimed = false}) {
    _interactLatch = true;
    _interactAimed = _interactAimed || aimed;
  }

  /// Llama al ave (X): viene rapidito a donde estás (`mount.md` §15).
  void callBird() => _callLatch = true;

  /// El hilo de Viento del viajero (planear a pie), o null si no lo tiene
  /// (`santuarios_y_mazmorras.md` §3.1); lo pone el telar.
  GlideLevel? footGlide;

  /// Prende el gancho del viajero (§3.2): la física lo jala desde el
  /// próximo paso.
  void hookOn(GrappleLine line) => _ride.walker
    ..grappleArrived = false
    ..grapple = line;

  /// Suelta el gancho conservando el impulso.
  void hookOff() => _ride.walker.releaseGrapple(_sim.rider);

  /// El hilo prendido ahora (null: ninguno).
  GrappleLine? get hookLine => _ride.walker.grapple;

  /// Si llegó al ancla desde la última vez que se preguntó.
  bool takeHookArrival() {
    final was = _ride.walker.grappleArrived;
    _ride.walker.grappleArrived = false;
    return was;
  }

  /// Va a pie (ni en el ave ni en una criatura) y puede usar los hilos.
  bool get onOwnFeet =>
      !_sim.mounted && !_sim.mounting && !_onCreature && _deathT < 0;

  /// Llega con el gancho al ave: la monta de una.
  void hookMountBird() {
    _ride.hookMount(_sim);
    _simPrev.setFrom(_sim);
  }

  /// Montado en una criatura de tierra o agua (`criaturas.md` §7.3): el
  /// viajero usa los números de la montura (null: vuelve a pie).
  void setCreatureMount(FlightTuning? tuning, {FlightAbilities? wings}) {
    _ride.setWalkerTuning(tuning, wings: wings);
    // Bajarse volando (`criaturas.md` §20.3): sin alas, se cae como al
    // saltar del ave (`mount.md` §6).
    final r = _sim.rider;
    if (tuning == null && r.mode == MotionMode.airborne) {
      r
        ..mode = MotionMode.falling
        ..hop = false
        ..lift = 0
        ..flapPower = 0;
    }
    _onCreature = tuning != null;
    // Las de agua bucean con el jinete encima (`criaturas.md` §18.1).
    _onSwimMount = tuning?.surfaceDive ?? false;
  }

  /// Montado en una criatura de agua (pescar montado,
  /// `pesca_y_cocina.md` §4.2.11).
  bool get onSwimMount => _onCreature && _onSwimMount;
  bool _onSwimMount = false;

  /// Montado en una criatura: el viajero va sentado a horcajadas.
  bool _onCreature = false;
  bool get onCreature => _onCreature;

  /// Rebote de la montura bajo el jinete (u, lo da el cuerpo de la
  /// criatura cada cuadro): solo se dibuja, la física no lo ve.
  double creatureBob = 0;

  /// Montado en una criatura: de dónde dice la física que va el jinete a
  /// la silla real sobre su columna (`criaturas.md` §7.3.1), con el
  /// cabeceo y el alabeo del lomo. Lo pone el controlador de criaturas
  /// cada cuadro; solo se dibuja.
  final vm.Vector3 creatureSeatShift = vm.Vector3.zero();
  double creatureSeatPitch = 0, creatureSeatBank = 0;

  /// Grosor del lomo montado (u), para abrir las piernas del jinete.
  double creatureGirth = 0;

  /// Apoyos de las patas de la montura de ahora desde que salió y su
  /// tamaño (`audio.md` §10.2): cada pisada suena cuando la pata toca
  /// el suelo, con el ritmo de su andar («ta-ta-tam» al galope).
  int creatureTouchdowns = 0;
  double creatureSize = 1;

  /// El corte del cuerpo bajo la silla (`CreatureBody.rideSection`): las
  /// piernas del jinete a horcajadas (`criaturas.md` §7.3.7).
  List<(double, double, double)> creatureSection = const [];

  /// Montado en una criatura: el tamaño de la cámara en 3.ª persona
  /// (`MountCamera.sizeFor`, `criaturas.md` §7.3.3) y lo alto de su
  /// cabeza (para que la vista en 1.ª pase por encima). Los pone el
  /// controlador de criaturas.
  double creatureCameraSize = 0;
  vm.Vector3? creatureHeadTop;

  /// Dónde dibuja la física al jinete este cuadro (antes de la silla).
  final vm.Vector3 riderDrawBase = vm.Vector3.zero();

  /// El ave montada o llegando (para no subir a una criatura a la vez).
  bool get birdBusy => _sim.mounted || _sim.mounting;

  /// Salvaje, domada o descansando (`mount.md` §16). Se conserva al
  /// reaparecer; en `--medir` siempre domada.
  BirdStatus _birdStatus = BirdStatus.tame;
  vm.Vector3? _nest;
  bool _simReady = false;

  BirdStatus get birdStatus => _simReady ? _sim.status : _birdStatus;

  /// Lo pone el combate al cargar `combate.json` (§16.1).
  void setBirdStatus(BirdStatus s) {
    if (autopilot) s = BirdStatus.tame;
    // `--prueba` empieza con el ave domada (`guia.md` §6): los combos
    // aéreos se prueban sin domarla antes.
    if (TestMode.on && s == BirdStatus.wild) s = BirdStatus.tame;
    _birdStatus = s;
    if (!_simReady) return;
    _sim.status = s;
    if (s == BirdStatus.wild) _toNest(_sim);
    if (s == BirdStatus.resting) _sim.bird.timer = Ride.restFade;
    _simPrev.setFrom(_sim);
  }

  /// Puede darle las bayas al ave salvaje ahora.
  bool get canTameBird => _simReady && _ride.canTame(_sim);

  /// Se deja montar por primera vez (`doma_ganada.md` §5).
  bool tryWildBird() => _simReady && _ride.tryWild(_sim);

  /// Terminó la prueba con el ave del inicio.
  void endWildBird({required bool tamed, bool thrown = false}) {
    _ride.endWild(_sim, tamed: tamed, thrown: thrown);
    _birdStatus = _sim.status;
    _simPrev.setFrom(_sim);
  }

  /// Rueda por el suelo, sin daño (te tiró la salvaje).
  void tumble() {
    _sim.rider.tumble = FlightTuning.traveler.tumbleTime;
    _softFall = 3;
  }

  /// Segundos en que caer no duele: te tiró una salvaje, y desde el lomo
  /// de una gigante hay 2 u hasta el suelo.
  double _softFall = 0;

  /// Solo con `--prueba`: el ave del inicio, salvaje y en su nido.
  vm.Vector3 debugWildBird() {
    _birdStatus = _sim.status = BirdStatus.wild;
    _toNest(_sim);
    _simPrev.setFrom(_sim);
    return _sim.nest!.clone();
  }

  /// El ave salvaje se deja domar.
  void tameBird() {
    _ride.tame(_sim);
    _birdStatus = _sim.status;
  }

  /// El ave está afuera (domada, a la vista, sin jinete): V la guarda
  /// (`criaturas.md` §7.1.1).
  bool get birdOut =>
      _simReady && _sim.status == BirdStatus.tame && !birdBusy;

  /// V: guarda el ave al momento (el efecto lo pone quien llama).
  bool storeBird() {
    if (!_simReady || !_ride.store(_sim)) return false;
    _birdStatus = _sim.status;
    _simPrev.setFrom(_sim);
    return true;
  }

  /// V: invoca el ave en [point] (suelo o agua) mirando a [forward]; en
  /// el aire ([air]) sale debajo de ti y te atrapa.
  bool summonBird(vm.Vector3 point, vm.Vector3 forward, {bool air = false}) {
    if (!_simReady || !_ride.summon(_sim, point, forward, air: air)) {
      return false;
    }
    _birdStatus = _sim.status;
    _simPrev.setFrom(_sim);
    return true;
  }

  /// Salió una compañera: el ave se va a descansar.
  void restBird() {
    if (!_simReady || _sim.status != BirdStatus.tame) return;
    _ride.rest(_sim);
    _birdStatus = _sim.status;
  }

  /// El punto de inicio del planeta (de la semilla, sin contar fogatas):
  /// cerca quedan el nido y la primera montura (`combate.md` §14).
  vm.Vector3? get startPoint {
    if (_config == null) return null;
    final dir = _startDir ??= findSpawnDirection(
      elevationAt: (d) => _sampler.elevation(d.x, d.y, d.z),
      preferred: _morning,
      seed: _config!.seed,
      accept: (d) =>
          _sampler.plates.continentAt(d.x, d.y, d.z).id ==
          _sampler.plates.startId,
    );
    return dir * _world.surfaceRadius(dir);
  }

  vm.Vector3? _startDir;

  /// Pone al ave salvaje en su nido (de la semilla, cerca del inicio).
  void _toNest(RideState r) {
    final nest = _nest ??= Ride.nestFor(
      _world,
      startPoint!,
      _config!.seed,
      r.bird.genome.groundOffset,
    );
    r.nest = nest;
    r.bird.body.position = nest.clone();
    r.bird.velocity.setZero();
    _ride.pilot.settle(r.bird);
  }

  /// Esquivar (`loop_criaturas.md` §14).
  void dodge() => _dodgeLatch = true;

  /// En la ventana de esquiva (las marcas no le pegan, `combate.md` §7.1).
  bool get dodging => _physics.invulnerable(_sim.rider);

  /// Un golpe de una criatura (`combate.md` §7, §9): sin vida, reaparece.
  void hurtPlayer(double amount) {
    if (health.hurt(amount) && _deathT < 0) _deathT = 0;
  }

  /// Pasa [world] (un punto del mundo) a la pantalla de [width]×[height]
  /// (null si queda detrás de la cámara).
  ({double x, double y, bool behind}) project(
    vm.Vector3 world,
    double width,
    double height,
  ) => _followCamera.project(world, width, height);

  /// F3: 1.ª persona → 3.ª detrás → 3.ª de frente (`primera_persona.md`
  /// §3.2). Solo montado: a pie, siempre 1.ª (§3.3).
  void cycleView() {
    if (_config == null || mode.value != ViewMode.flight) return;
    if (!_rideCamera.canCycle) return;
    _followCamera.cycleView();
  }

  /// Cambia entre volar y ver el planeta desde órbita.
  void toggleMode() => _applyMode(
    mode.value == ViewMode.flight ? ViewMode.planet : ViewMode.flight,
  );

  /// Mirar con el mouse (solo volando): [dx], [dy] en píxeles.
  void look(double dx, double dy) {
    if (_config == null || mode.value != ViewMode.flight) return;
    _followCamera.look(dx, dy);
  }

  /// Acercar o alejar la cámara de vuelo (ya no la rueda: la foto del
  /// arco y la galería, `primera_persona.md` §3.2).
  void zoom(double steps) {
    if (_config == null || mode.value != ViewMode.flight) return;
    _followCamera.zoom(steps);
  }

  /// Vuelo de prueba (`--prueba-vuelo`): vuela solo, rápido y bajo, para
  /// medir la carga del pasto y los FPS sin nadie al teclado.
  static bool autopilot = false;

  /// `--toma-bosque`: el autopiloto no vuela (la cámara la pone la toma).
  static bool autopilotStill = false;

  /// `--medir` (`rendimiento.md` §3): vuelo fijo del autopiloto con esta
  /// calidad; graba cada cuadro, escribe `perf_medicion.json` y se cierra.
  static QualityMode? measureQuality;

  /// `--solo-carga`: carga el planeta, escribe `perf_carga.json` y se
  /// cierra (para medir la carga sin volar).
  static bool loadOnly = false;

  /// `--codice clasico|planeta`: fuerza el modo del Códice (las fotos
  /// corren en la caja de prueba, que por defecto usa el clásico).
  static CodexMode? codexOverride;

  /// `--titanes-semilla N`: los titanes de la semilla N en este mundo
  /// (para comparar planetas en las fotos, `fauna_por_planeta.md` §7).
  static int? titanSeedOverride;

  /// El modo del Códice de la próxima carga (lo pone el coop: el del
  /// anfitrión).
  CodexMode? nextCodexMode;

  /// `--precalentar N`: tope en µs de cada tanda del precalentamiento de
  /// shaders (negativo: todo de un golpe). Con casi cero, el motor compila
  /// **un shader por tanda**: en OpenGL la compilación real ocurre al
  /// enviar el cuadro, no al crear el pipeline, así que un tope en ms
  /// dejaba pasar varios juntos y la ventana se colgaba.
  static int warmUpSliceUs = 1;

  Duration? get _warmUpSlice =>
      warmUpSliceUs < 0 ? null : Duration(microseconds: warmUpSliceUs);
  PerfMeasurement? _measure;

  /// `--registro`: anota los tirones en `perf_log.txt` (apagado para los
  /// jugadores, `distribution.md` §8).
  static bool perfLog = false;

  /// Hora con la que empieza el mundo donde aparece el viajero (null: la
  /// de siempre, de mañana). `--hora N`.
  static double? startHour;

  /// Adelanta el reloj del mundo [hours] horas (tecla T, para probar la
  /// luz de cada hora sin esperar).
  void advanceHours(double hours) => setHour((hour.value + hours) % 24);

  /// Hora local (0–24) donde está el viajero; se actualiza 2 veces por
  /// segundo (para el selector de hora).
  final ValueNotifier<double> hour = ValueNotifier(7.5);

  /// Pone el reloj del mundo para que donde está el viajero sean las
  /// [value] (selector de hora: todo cambia en vivo mientras se arrastra).
  void setHour(double value) {
    if (_config == null) return;
    _time = _cycle.secondsForLocalHour(_flight.up, _time, value);
    hour.value = value;
    // El reloj puede ir para atrás: el clima forzado (`WL_CLIMA`) vuelve a
    // empezar desde la hora nueva (si no, quedaba en el futuro y no
    // llovía en las fotos).
    _weather?.applyEnvironment(_time);
  }
  int _autoFrame = 0;
  double _autoClock = 0;

  FlightInput _autopilot() {
    _autoFrame++;
    _autoClock += 1 / 60;
    // `--toma-bosque`: el reloj de la medición corre, pero a pie y quieto
    // (montado, la cámara tomaba el ladeo del ave).
    if (autopilotStill) return FlightInput();
    if (_autoFrame == 1) {
      _ride.mountNow(_sim);
      _simPrev.setFrom(_sim);
      _view.setFrom(_sim);
    }
    final altitude = _physics.altitudeOf(_flight);
    if (_flight.isGrounded) {
      return FlightInput(pitch: 1, boost: true, action: _autoFrame % 20 == 0);
    }
    // Ciclo de 70 s (lo que hace el dueño al probar; en círculos no salía
    // el problema): 25 s recto y bajo a toda velocidad, media vuelta,
    // subida vertical 20 s, media vuelta arriba y picada hasta el suelo.
    final t = _autoClock % 70;
    final climbing = t >= 28 && t < 48;
    final diving = t >= 51;
    final turning = (t >= 25 && t < 28) || (t >= 48 && t < 51);
    // Sube hasta la capa de nubes (50–170) y la cruza recto a 110: entra
    // y sale de nubes (ahí el dueño notaba micro-tirones).
    final pitch = climbing
        ? (altitude < 105 ? 1.0 : ((110 - altitude) * 0.1).clamp(-1.0, 1.0))
        : diving
            ? (altitude > 6 ? -1.0 : ((5 - altitude) * 0.5).clamp(-1.0, 1.0))
            : turning && altitude > 6
                ? 0.0
                : ((5 - altitude) * 0.5).clamp(-1.0, 1.0);
    return FlightInput(
      pitch: pitch,
      boost: true,
      turn: turning ? 1.0 : 0.0,
      action: (climbing && altitude < 105 && _autoFrame % 10 == 0) ||
          (altitude < 1.5 && _autoFrame % 15 == 0),
    );
  }

  /// Distancia del centro del planeta al suelo en la dirección [dir].
  double groundRadius(vm.Vector3 dir) => _world.surfaceRadius(dir);

  /// Altura de los aros que cruzan las nubes: en la parte baja de la capa,
  /// donde los cúmulos son más espesos (`clouds.md`).
  double? get raceCloudRadius {
    final c = _cloudField;
    return c == null ? null : c.seaRadius + c.bottom + 35;
  }

  /// Carrera: el jugador montado en su ave, volando en [position] hacia
  /// [forward] a la rapidez de crucero (línea de salida).
  void placeForRace(vm.Vector3 position, vm.Vector3 forward) {
    if (_config == null) return;
    final up = position.normalized();
    final f = (forward - up * forward.dot(up)).normalized();
    // Montar primero (deja al ave posada) y después ponerla a volar.
    _ride.mountNow(_sim);
    final bird = _sim.bird.body;
    bird
      ..position = position.clone()
      ..forward = f
      ..mode = MotionMode.airborne
      ..speed = _ride.flyer.tuning.cruiseSpeed
      ..pitchAngle = 0
      ..bank = 0
      ..climb = 0
      ..inWater = false;
    _sim.bird.velocity.setFrom(f * bird.speed);
    _sim.rider
      ..position = _sim.bird.saddle
      ..forward = f.clone();
    _simPrev.setFrom(_sim);
    _view.setFrom(_sim);
  }

  /// Carrera: suma [dv] u/s a la rapidez del ave montada (aros, rebufo).
  void addSpeed(double dv) {
    if (!_sim.mounted) return;
    final body = _sim.active;
    if (body.isGrounded) return;
    final max = _ride.flyer.tuning.maxSpeed * 1.25;
    body.speed = math.min(body.speed + dv, max);
  }

  /// Carrera: corre al ave montada [delta] (empujones de viento), sin
  /// salto en el dibujo.
  void nudge(vm.Vector3 delta) {
    if (!_sim.mounted) return;
    for (final r in [_sim, _simPrev, _view]) {
      r.bird.body.position = r.bird.body.position + delta;
      r.rider.position = r.rider.position + delta;
    }
  }

  /// Mueve al viajero (y al ave si va montado) [delta], sin salto en el
  /// dibujo: lo lleva el lomo de un colosal (`colosales.md` §9.1).
  void carry(vm.Vector3 delta) {
    for (final r in [_sim, _simPrev, _view]) {
      r.rider.position = r.rider.position + delta;
      if (r.mounted) r.bird.body.position = r.bird.body.position + delta;
    }
    onCarried?.call(delta);
  }

  /// Al viajero lo llevó [carry] (el lomo de un titán): la compañera que
  /// va parada en el mismo lomo se mueve igual (`criaturas.md` §7.1.1).
  void Function(vm.Vector3 delta)? onCarried;

  /// Los lomos de los titanes avanzaron un paso (`colosales.md` §12.6.4):
  /// [motion] dice cuánto se movió el punto del lomo bajo `p` (null si `p`
  /// no va parado en uno, hasta `above` u sobre él). Las criaturas lo usan
  /// para ir firmes encima, vaya el viajero o no.
  void Function(vm.Vector3? Function(vm.Vector3 p, double above) motion)?
  onDecksMoved;

  /// El ave sin jinete se mueve [delta] sin salto visible: la lleva el
  /// lomo de un titán (`colosales.md` §12.6.1).
  void carryBird(vm.Vector3 delta) {
    for (final r in [_sim, _simPrev, _view]) {
      if (!r.mounted) r.bird.body.position = r.bird.body.position + delta;
    }
  }

  /// El punto donde el ave sin jinete se posa o espera (su ancla) se
  /// mueve [delta]: va sobre el lomo de un titán (`colosales.md` §12.6.4;
  /// si no, se posaba persiguiendo un punto que el lomo dejaba atrás).
  void carryBirdAnchor(vm.Vector3 delta) {
    for (final r in [_sim, _simPrev, _view]) {
      if (!r.mounted) r.bird.anchor.add(delta);
    }
  }

  /// Carrera: gira el rumbo del ave montada [angle] rad (remolino).
  void turnBy(double angle) {
    if (!_sim.mounted) return;
    final body = _sim.active;
    final q = vm.Quaternion.axisAngle(body.up, angle);
    body.forward = q.rotated(body.forward)..normalize();
  }

  /// Cuánto camina el viajero (`combate.md` §4: cargar, bloquear o
  /// tensar el arco frenan; la cota de escamas también). La pone el
  /// combate cada cuadro.
  double walkScale = 1;

  /// Si se corrió a pie en el cuadro. Correr no gasta estamina
  /// (`combate.md` §4.1, dueño 2026-12-09): siempre se puede.
  bool runningOnFoot = false;

  /// Agacharse (`primera_persona.md` §10): la C mantenida lo pide.
  bool crouchHeld = false;

  /// Solo modos de foto (`--foto-doma`): camina o nada hacia [debugWalk]
  /// (en el mundo), con Shift si [debugBoost], como con el teclado.
  vm.Vector3? debugWalk;
  bool debugBoost = false;

  /// Solo modos de foto (`--foto-correr`): Espacio mantenido y la física
  /// en cámara lenta (× [debugTimeScale]) para fotografiar la rodada.
  bool debugJump = false;
  double debugTimeScale = 1;

  /// Solo modos de foto (`--foto-vuelo`, `criaturas.md` §20): en el aire,
  /// estas teclas en vez de las del jugador (cabeceo, giro, Espacio y
  /// Shift), sin invertir ni seguir a la cámara.
  FlightInput? debugAir;
  final Crouch crouch = Crouch();

  /// Alto de lo que te tapa en un punto (pasto alto, arbusto); lo pone
  /// el campamento.
  double Function(vm.Vector3 p)? coverAt;

  /// Agachado y tapado: las criaturas no te ven (`criaturas.md` §5.2.1).
  bool get hiddenInCover {
    if (!crouch.crouched) return false;
    final cover = coverAt?.call(_sim.rider.position) ?? 0;
    return Crouch.hidden(
        crouched: true,
        coverHeight: cover,
        eyeAboveFeet: (TravelerBody.eyeAboveCenter() +
                TravelerBody.feetBelowCenter) *
            crouch.eyeScale);
  }

  /// Cuánto duele una caída (`combate.md` §6: el manto de plumas, ×0,5).
  double fallScale = 1;

  /// Cuánto se cae a pie (§14.1).
  final FallMeter fallMeter = FallMeter();

  /// Lo que cayó en el último aterrizaje a pie (u), para las fotos.
  double lastFallDrop = 0;

  /// Daño por caída alta y recuperación, un paso fijo a la vez (§14.1):
  /// la altura caída a pie, desde lo más alto de la caída.
  void _stepHealth(double dt) {
    final rider = _sim.rider;
    if (_softFall > 0) _softFall -= dt;
    final drop = fallMeter.step(
      radius: rider.position.length,
      falling: rider.isFalling,
      landed: rider.impact > 0,
      // El salto propio no cuenta: subía 6 m y dolía cada vez.
      jumped: rider.hop,
      // Montado (ave o criatura), planeando, buceando o en el agua: no
      // duele y la cuenta vuelve a empezar.
      safe: _sim.mounted ||
          _softFall > 0 ||
          _onCreature ||
          rider.gliding ||
          rider.hooked ||
          rider.mode == MotionMode.airborne ||
          rider.mode == MotionMode.diving ||
          rider.inWater,
    );
    if (drop > 0) lastFallDrop = drop;
    if (drop > 0 && _deathT < 0) {
      // Salir volando del gancho te sube: esa parte no cuenta.
      final fall = Health.fallDamage(
              rider.fling
                  ? math.max(0, drop - GrappleTuning.fallForgive)
                  : drop,
              health.tuning) *
          fallScale;
      // 1 % por metro (§14.1): 100 m matan aun sano.
      if (health.hurt(fall)) {
        _deathT = 0;
      }
    }
    rider.impact = 0;
    hunger.step(
      dt,
      fighting
          ? HungerPace.fight
          : rider.inWater || rider.isDiving
          ? HungerPace.swim
          : _runningOnFoot
          ? HungerPace.run
          : HungerPace.rest,
    );
    health.noRegen = hunger.starving;
    health.step(dt);
    final f = (health.fraction * 100).round() / 100;
    if (f != healthFraction.value) healthFraction.value = f;
  }

  /// Sin vida: blanco suave, reaparece en el punto de reaparición (por
  /// ahora el prado inicial; con las fogatas, la última, §9.6) sin perder
  /// nada, y el blanco se va.
  /// Cuánto suben los ojos sobre la cabeza del ave (suavizado).
  double _eyeLift = 0;

  /// Los ojos del viajero para la primera persona. Montado, van por
  /// encima de la cabeza y la cresta del ave: en algunas aves tapaban
  /// toda la vista (pedido del dueño, 2026-12-05).
  vm.Vector3 _eyes(FlightState rider) {
    final up = rider.up;
    // Ojos del viajero dibujado × 1,8 (`primera_persona.md` §2-3).
    final eye = rider.position +
        up *
            ((TravelerBody.eyeAboveCenter(
                            eyeHeight: _physics.tuning.eyeHeight,
                            seated: _view.mounted || _onCreature ? 1 : 0) +
                        TravelerBody.feetBelowCenter) *
                    crouch.eyeScale -
                TravelerBody.feetBelowCenter);
    var want = 0.0;
    if (_view.mounted && _birdModel != null) {
      final top = _bird.headTop(up);
      want = math.max(0.0, (top - eye).dot(up) + 0.08 * _view.bird.genome.size);
    } else if (_onCreature && creatureHeadTop != null) {
      // En una criatura, igual: la vista pasa por encima de su cabeza
      // (`criaturas.md` §7.3.3); si no, la cabeza tapa medio cuadro.
      want = math.max(0.0, (creatureHeadTop! - eye).dot(up) + 0.08);
    }
    // Suave: la cabeza del ave se mueve y la vista no debe saltar.
    _eyeLift += (want - _eyeLift) * 0.15;
    return eye + up * _eyeLift;
  }

  void _stepDeath(double dt) {
    if (_deathT < 0) return;
    final before = _deathT;
    _deathT += dt;
    if (before < _fadeIn && _deathT >= _fadeIn) {
      _spawn();
      health.restore();
      healthFraction.value = 1;
    }
    if (_deathT >= _fadeIn + _fadeOut) {
      _deathT = -1;
      whiteout.value = 0;
      return;
    }
    whiteout.value = _deathT < _fadeIn
        ? _deathT / _fadeIn
        : 1 - (_deathT - _fadeIn) / _fadeOut;
  }

  /// Vuelve a aparecer en el prado inicial (por si te pierdes).
  void respawn() {
    if (_config == null) return;
    _spawn();
  }

  /// Un paso de simulación; lo llama la vista en cada cuadro.
  /// Lo que pidió el jugador en el último cuadro (para las escaleras de
  /// mano de las casas de aldea).
  FlightInput lastInput = const FlightInput();

  /// Solo pruebas (`ALAS_CUADRO_HZ=120`): cada cuadro avanza 1/120 s, para
  /// medir cuánto cuesta uno a 120 FPS con una pantalla de 60 Hz (el juego
  /// se ve a la mitad de su velocidad; `rendimiento.md` §10.19).
  static final double? _measureHz =
      double.tryParse(Platform.environment['ALAS_CUADRO_HZ'] ?? '');

  void tick(double dt, FlightInput input) {
    // El contador, con lo que tardó de verdad: midiendo a 120 decía «120 FPS,
    // peor 8 ms» en pleno parón.
    _countFrame(dt);
    if (_measureHz case final hz? when hz > 0) dt = 1 / hz;
    lastInput = input;
    final hitch = hitchLog;
    if (hitch != null) {
      // Las partes finas del picado y las cuevas (`SubLaps`) también.
      SubLaps.sink ??=
          (name, ms) => _frameLaps[name] = (_frameLaps[name] ?? 0) + ms;
      if (dt > hitchOver) _logHitch(hitch, dt);
    }
    if (_config == null) return;
    final sw = Stopwatch()..start(); // TEMPORAL
    _lapWatch..reset()..start();
    // Parón de impacto o cámara lenta (`combate.md` §4.6): el mundo
    // avanza más lento mientras dura (cuenta en tiempo real).
    var world = dt;
    if (_slowLeft > 0) {
      _slowLeft -= dt;
      world = dt * _slowScale;
    }
    _tickBody(world, input);
    _lap('resto');
    final ms = sw.elapsedMicroseconds / 1000;
    if (ms > _worstTick) _worstTick = ms;
    if (MemLog.enabled) {
      _memTick[0] += ms;
      _memTick[1]++;
      if (scene.renderStats.latest case final r?) {
        _memRender[0] += r.cpuMicros / 1000;
        _memRender[1]++;
      }
    }
    HiddenCensus.frame(scene, _world, dt, autopilot ? 'vuelo' : 'pie',
        '${_occlusion?.state} techo=${underground.toStringAsFixed(2)}');
    if (measureQuality case final q? when autopilot) {
      final m = _measure ??= PerfMeasurement(q, loadTimes: loadTimes);
      if ((_autoClock / 5).floor() != (_censusAt / 5).floor()) {
        _censusAt = _autoClock;
        m.addCensus(_census());
        _nodeCensusPending = true;
      }
      if (_nodeCensusPending) {
        final n = _nodeCensus.step(scene);
        if (n != null) {
          _nodeCensusPending = false;
          m.addNodes(n);
        }
      }
      SubLaps.sink ??= (name, ms) =>
          _frameLaps[name] = (_frameLaps[name] ?? 0) + ms;
      // [dt] es el hueco que terminó al empezar este tick: lo llenó el
      // cuadro ANTERIOR (su tick, su render y lo que corrió entre medio).
      // Antes se anotaba con las partes de este tick y el culpable de un
      // tirón no salía (`rendimiento.md` §4.4).
      final now = _frameLaps;
      _frameLaps = _prevLaps..clear();
      _frameLaps.addAll(_prevTickLaps);
      _prevTickLaps
        ..clear()
        ..addAll(now);
      _prevLaps = now;
      final prevTick = _prevTickMs;
      _prevTickMs = ms;
      // Lo que costó en la CPU dibujar el cuadro anterior (flutter_scene
      // lo cronometra por pase) y cuántos draw calls hizo.
      if (scene.renderStats.latest case final r?) {
        _frameLaps['render'] = r.cpuMicros / 1000;
        _frameLaps['#draws'] = r.counters.draws.toDouble();
        // Lo que el hilo que dibuja esperó al ayudante (µs) y cuántas
        // cuentas recogió hechas (`rendimiento.md` §10.18).
        _frameLaps['#ayudante espera'] =
            (FrameLane.waitedUs - _helperWaited).toDouble();
        _frameLaps['#ayudante hechas'] =
            (FrameLane.taken - _helperTaken).toDouble();
        _helperWaited = FrameLane.waitedUs;
        _helperTaken = FrameLane.taken;
        // Nodos en que entró el recorrido previo (§10, etapa 2).
        // ignore: invalid_use_of_internal_member
        final visits = Node.debugPrePassVisits;
        _frameLaps['#nodos'] = (visits - _visitsSeen).toDouble();
        _visitsSeen = visits;
        _frameLaps['#binds'] = r.counters.pipelineBinds.toDouble();
        _frameLaps['#builds'] = r.counters.pipelineBuilds.toDouble();
        for (final v in r.views) {
          for (final pass in v.passes) {
            final k = 'pase ${pass.name}';
            _frameLaps[k] = (_frameLaps[k] ?? 0) + pass.cpuMicros / 1000;
            final d = '#d ${pass.name}';
            _frameLaps[d] = (_frameLaps[d] ?? 0) + pass.counters.draws;
          }
        }
      }
      BranchCost.instance?.frame(scene, _autoClock,
          _frameLaps['render'] ?? 0, _frameLaps['#draws'] ?? 0);
      // Si el render anterior no dibujó: flutter_scene volvió a presentar
      // la imagen de antes (`maxGpuFramesInFlight`). La métrica del cuadro
      // no lo ve (`rendimiento.md` §4.7).
      final paced = scene.pacedFrameCount;
      _frameLaps['#salteado'] = paced > _pacedSeen ? 1 : 0;
      _pacedSeen = paced;
      // Lo que no fue ni tick ni render (otros eventos del hilo, GC,
      // widgets, esperar el vsync).
      _frameLaps['fuera'] = math.max(
          0, dt * 1000 - prevTick - (_frameLaps['render'] ?? 0));
      if (BranchCost.instance != null) {
        // La fila de este cuadro lleva lo que se cambió en el anterior.
        final churn = m.churn;
        churn.row(
            dt * 1000,
            prevTick,
            _frameLaps['render'] ?? 0,
            _frameLaps.entries
                .where((e) => e.key.startsWith('pase '))
                .fold(0.0, (n, e) => n + e.value),
            _churnPrev);
        _churnPrev = churn.scan(scene);
      }
      if (m.frame(
          clock: _autoClock,
          frameMs: dt * 1000,
          tickMs: prevTick,
          laps: _frameLaps,
          renderScale: renderScale.value)) {
        setHour(22);
      }
    }
    // Lo del último cuadro, para las pruebas que anotan sus cuadros lentos
    // (`picar.md` §5): las partes, el tick y el render del anterior.
    lastLaps
      ..clear()
      ..addAll(_frameLaps)
      ..['tick'] = ms;
    if (hitchLog != null) {
      _hitchPrev
        ..clear()
        ..addAll(_frameLaps);
      _hitchPrevTick = ms;
    }
    if (scene.renderStats.latest case final r?) {
      lastLaps['render'] = r.cpuMicros / 1000;
      lastLaps['#builds'] = r.counters.pipelineBuilds.toDouble();
      lastLaps['#draws'] = r.counters.draws.toDouble();
      if (lapPasses) {
        for (final v in r.views) {
          for (final pass in v.passes) {
            final k = 'pase ${pass.name}';
            lastLaps[k] = (lastLaps[k] ?? 0) + pass.cpuMicros / 1000;
          }
        }
        lastLaps['#ayudante espera'] =
            (FrameLane.waitedUs - _helperWaited).toDouble();
        lastLaps['#ayudante hechas'] =
            (FrameLane.taken - _helperTaken).toDouble();
        _helperWaited = FrameLane.waitedUs;
        _helperTaken = FrameLane.taken;
      }
    }
    _frameLaps.clear();
  }

  /// Las partes del último cuadro (ms; ver [lastLaps] arriba).
  final Map<String, double> lastLaps = {};

  /// Solo pruebas: [lastLaps] trae también el dibujo por pasada.
  static bool lapPasses = false;

  /// `--prueba-rendimiento` (`rendimiento.md` §9.3): cada cuadro de más
  /// de 250 ms, una línea con lo que lo llenó (el tick anterior por
  /// partes, su render, los pipelines que compiló y lo de fuera).
  static void Function(String line)? hitchLog;

  /// Desde cuánto se anota un cuadro (s): 0,25, o los ms de `ALAS_TIRON`
  /// (`rendimiento.md` §10.14: las caídas de 60 a 40 FPS duran 25 ms).
  static final hitchOver =
      (double.tryParse(Platform.environment['ALAS_TIRON'] ?? '') ?? 250) / 1000;
  final Map<String, double> _hitchPrev = {};
  double _hitchPrevTick = 0;

  void _logHitch(void Function(String line) out, double dt) {
    final r = scene.renderStats.latest;
    final render = (r?.cpuMicros ?? 0) / 1000;
    final parts = _hitchPrev.entries
        .where((e) => !e.key.startsWith('#') && e.value >= 1)
        .toList()
      ..sort((a, b) => b.value.compareTo(a.value));
    out('cuadro=${(dt * 1000).round()}ms '
        'tick=${_hitchPrevTick.toStringAsFixed(0)} '
        'render=${render.toStringAsFixed(0)} '
        'pipelines=${r?.counters.pipelineBuilds ?? 0} '
        'fuera=${(dt * 1000 - _hitchPrevTick - render).toStringAsFixed(0)} | '
        '${parts.take(12).map((e) => '${e.key}=${e.value.toStringAsFixed(0)}').join(' ')}');
  }

  double _worstTick = 0; // TEMPORAL
  double _censusAt = 0;
  final _nodeCensus = NodeCensus();
  bool _nodeCensusPending = false;
  int _visitsSeen = 0;
  int _pacedSeen = 0;

  /// Mallas visibles por rama de la escena (para `--medir`): cuántas,
  /// cuántas dan sombra y cuántas instancias.
  /// Lo mismo que [_census], para `--prueba-rendimiento` (§9.3).
  Map<String, Map<String, int>> census() => _census();

  Map<String, Map<String, int>> _census() {
    final out = <String, Map<String, int>>{};
    final cam = scene.camera;
    void walk(Node n, Map<String, int> into) {
      if (!n.visible) return;
      final mesh = n.mesh;
      final inst = n.getComponent<InstancedMeshComponent>();
      final draws = (mesh?.primitives.length ?? 0) + (inst == null ? 0 : 1);
      if (draws > 0) {
        into['mallas'] = (into['mallas'] ?? 0) + draws;
        // Las que caen en la vista (las que dibuja la escena).
        if (cam != null && n.isVisibleTo(cam, const Size(1920, 1080))) {
          into['vista'] = (into['vista'] ?? 0) + draws;
        }
        if (n.shadowCastingMode != ShadowCastingMode.off) {
          into['sombra'] = (into['sombra'] ?? 0) + draws;
        }
        if (inst != null) {
          into['instancias'] =
              (into['instancias'] ?? 0) + inst.instancedMesh.instanceCount;
        }
      }
      for (final c in n.children) {
        walk(c, into);
      }
    }

    for (final top in scene.root.children) {
      final name = top.name.isEmpty ? '(sin nombre)' : top.name;
      walk(top, out[name] ??= {});
      // Con `ALAS_RAMAS`, también por hijo: qué mallas hay en cada rama.
      if (BranchCost.instance?.names.contains(name) ?? false) {
        for (final c in top.children) {
          walk(c, out['$name/${c.name}'] ??= {});
        }
      }
    }
    return out;
  }
  // TEMPORAL: lo peor de cada parte del cuadro en el último medio segundo.
  final _lapWatch = Stopwatch();
  final Map<String, double> _laps = {};

  /// Lo de este cuadro (para `--medir`).
  Map<String, double> _frameLaps = {};
  Map<String, double> _prevLaps = {};
  final Map<String, double> _prevTickLaps = {};
  double _prevTickMs = 0;
  Map<String, int> _churnPrev = const {};

  /// Suma y cuenta del tick y del render para [MemLog].
  final List<double> _memTick = [0, 0], _memRender = [0, 0];
  void _lap(String name) {
    final ms = _lapWatch.elapsedMicroseconds / 1000;
    _lapWatch.reset();
    if (ms > (_laps[name] ?? 0)) _laps[name] = ms;
    _frameLaps[name] = (_frameLaps[name] ?? 0) + ms;
  }

  /// El tráiler (`trailer.md` §4): cada cuadro, antes de la física, sus
  /// controles (null: los del teclado).
  FlightInput? Function(double dt)? scriptInput;

  /// Apaga el espejo de los lagos (`water.md` §14): para medir cuánto
  /// cuesta (`--espejo`).
  bool lakeMirrorOff = false;

  /// El agua del mar como antes de `water.md` §14.5 (sin los árboles de
  /// la orilla en el reflejo ni el piso del Fresnel), para comparar.
  bool seaMirrorOld = false;

  /// La vista a pie al bajarte del ave (true: 1.ª persona). El tráiler la
  /// pone en 3.ª antes de soltarse en el aire (`trailer.md` §3).
  set footFirstPerson(bool v) => _rideCamera.footFirstPerson = v;

  /// TEMPORAL (`--prueba-ave`): recorre solo lo del ave para verlo en
  /// capturas: esperar a su lado, montar, subir, soltarse en picada,
  /// llamarla, que te atrape, y primera persona.
  static bool birdDemo = false;

  /// Esconde el ave (para las fotos de las armas, `combate.md` §18.24).
  static bool hideBird = false;

  /// TEMPORAL (`--galeria-aves`, `mount.md` §14.5): un ave de cada linaje
  /// en fila frente al viajero, de perfil, para capturas.
  static bool birdGallery = false;
  final List<(BirdModel, BirdState)> _gallery = [];
  double _galleryClock = 0;

  void _setUpGallery(FlightState rider) {
    for (final (model, _) in _gallery) {
      scene.remove(model.root);
    }
    _gallery.clear();
    final right = rider.right;
    for (var i = 0; i < BirdLineage.values.length; i++) {
      final genome =
          BirdGenome.fromSeed(firstSeedOf(BirdLineage.values[i], from: 3));
      // Volando en el lugar, de perfil y un poco de espaldas, a distintas
      // alturas: se ven las alas abiertas y las cintas ondeando.
      final at = rider.position +
          rider.forward * 9 +
          right * (i * 5.0 - 7.5) +
          rider.up * (i.isEven ? 0.4 : 1.3);
      final dir = at.normalized();
      final heading = right * 0.95 - rider.forward * 0.3;
      final state = BirdState(
        genome: genome,
        body: FlightState(
          position: at,
          forward: (heading - dir * heading.dot(dir)).normalized(),
          mode: MotionMode.airborne,
          speed: 10,
          lift: 2.2,
          wingPhase: i * 1.3,
        ),
      );
      final model = BirdModel(genome);
      scene.add(model.root);
      model.update(state, 1);
      _gallery.add((model, state));
    }
    // La cámara se aleja y mira un poco hacia abajo para que quepan todas.
    // El ave propia estorbaba en la foto: la galería la esconde.
    _birdModel?.root.visible = false;
    _followCamera.zoom(4);
    setQualityMode(QualityMode.high);
  }
  double _demoClock = 0;
  int _demoBirds = 0;
  int _demoStage = 0;

  FlightInput _birdDemo(double dt) {
    _demoClock += dt;
    final t = _demoClock;
    var interact = false;
    void at(double when, int stage, void Function() run) {
      if (t >= when && _demoStage == stage) {
        _demoStage++;
        run();
      }
    }
    at(5, 0, () => interact = true); // montar
    at(16, 1, () => interact = true); // soltarse en el aire
    at(17.5, 2, () => interact = true); // llamarla
    at(30, 3, () => _followCamera.firstPerson = true);
    at(36, 4, () => _followCamera.firstPerson = false);
    // Para las capturas: la cámara mira al ave al empezar.
    if (t > 1 && t < 2.2) _followCamera.look(4, 0);
    // Y muestra otras aves generadas (como la tecla B).
    for (final (k, at) in [(0, 2.6), (1, 3.4), (2, 4.2)]) {
      if (t >= at && _demoBirds == k) {
        _demoBirds++;
        nextBird();
      }
    }
    if (t < 5) return const FlightInput();
    if (t < 16) {
      // Despega y sube aleteando.
      return FlightInput(
        pitch: t < 6 ? 0 : 0.9,
        action: (t * 4).floor().isEven,
        boost: true,
        interact: interact,
      );
    }
    if (!_view.mounted) {
      // Picada con W (las alas se barren hacia atrás), y luego abierto.
      return FlightInput(
        pitch: t > 16.4 && t < 17.6 ? 1 : 0,
        interact: interact,
      );
    }
    return FlightInput(
      pitch: t < 26 ? 0.4 : 0,
      turn: 0.3,
      action: (t * 2).floor() % 3 == 0,
      interact: interact,
    );
  }

  void _tickBody(double dt, FlightInput input) {
    if (autopilot) input = _autopilot();
    if (birdDemo) {
      input = _birdDemo(dt.clamp(0.0, _clock.maxFrame));
      if (input.interact) _interactLatch = true;
    }
    // El tráiler (`trailer.md`): sus controles en lugar del teclado.
    final script = scriptInput;
    if (script != null) {
      final s = script(dt.clamp(0.0, _clock.maxFrame));
      if (s != null) input = s;
      // Quien lee [lastInput] ve lo mismo que la física.
      lastInput = input;
    }
    // Lo visual avanza con el tiempo real (salvo una pausa larga, que se
    // descarta igual que en el reloj de la física).
    final step = dt.clamp(0.0, _clock.maxFrame);
    if (mode.value == ViewMode.flight) {
      // Sin vida: no se controla mientras la pantalla se pone blanca.
      if (_deathT >= 0) input = FlightInput.none;
      input = helm?.call(input) ?? input;
      input = wildHelm?.call(input, step) ?? input;
      // Corre ella sola: ni la cámara ni tus opciones de vuelo la llevan.
      final wild = input.walk != null;
      if (input.action) _actionLatch = true;
      // En el suelo se camina en relación a la cámara (`mount.md` §3).
      final heading = _followCamera.heading;
      final body = _sim.active;
      vm.Vector3? walk;
      runningOnFoot = false;
      if (body.isGrounded && heading.length2 > 0.5 && !autopilot) {
        final up = body.up;
        walk = heading * input.pitch + up.cross(heading) * input.turn;
        if (walk.length > 1) walk.normalize();
        final run = input.boost && !_sim.mounted;
        runningOnFoot = run && walk.length2 > 0.04;
        walk.scale(walkScale *
            crouch.walkScale(
                boost: run,
                walkSpeed: _physics.tuning.walkSpeed,
                runSpeed: _physics.tuning.runSpeed));
      }
      // Buceando a pie: nado libre hacia donde miras, también arriba o
      // abajo (`pesca_y_cocina.md` §5.5).
      if (body.isDiving &&
          !_onCreature &&
          heading.length2 > 0.5 &&
          !autopilot &&
          !birdDemo) {
        final up = body.up;
        final pitch = _followCamera.lookPitch;
        final look = heading * math.cos(pitch) - up * math.sin(pitch);
        walk = look * input.pitch + up.cross(heading) * input.turn;
        if (walk.length > 1) walk.normalize();
      }
      // Por el aire con los hilos (`santuarios_y_mazmorras.md` §3): WASD
      // dirige el planeo, el columpio y el impulso.
      final threads = body.isFalling && onOwnFeet;
      if (threads && heading.length2 > 0.5 && !autopilot && !birdDemo) {
        walk = heading * input.pitch + body.up.cross(heading) * input.turn;
        if (walk.length > 1) walk.normalize();
      }
      if (wild) walk = input.walk;
      final drive = debugWalk;
      if (drive != null && (body.isGrounded || threads)) {
        walk = drive.clone();
        input = FlightInput(
          turn: input.turn,
          pitch: input.pitch,
          action: input.action || debugJump,
          boost: debugBoost,
          interact: input.interact,
        );
      }
      crouch.step(step,
          held: crouchHeld,
          allowed: body.isGrounded &&
              !_sim.mounted &&
              !body.inWater &&
              _deathT < 0);
      // Opciones de control (Esc): invertir arriba/abajo en el aire y
      // manejar el ave con la cámara (va hacia donde miras).
      if (!body.isGrounded && !autopilot && !birdDemo && !wild) {
        var pitch = input.pitch;
        var turn = input.turn;
        if (FollowCamera.steerByCamera &&
            (_sim.mounted || _onCreature) &&
            heading.length2 > 0.5) {
          final up = body.up;
          final fwd = body.forward - up * body.forward.dot(up);
          if (fwd.length2 > 1e-6) {
            fwd.normalize();
            final angle = math.atan2(
                heading.dot(up.cross(fwd)), heading.dot(fwd));
            turn = (turn + angle * 2.5).clamp(-1.0, 1.0);
          }
          // Mirar abajo pica, mirar arriba sube.
          pitch = (pitch - _followCamera.lookPitch * 2.5).clamp(-1.0, 1.0);
        }
        // Planeando a pie, W es hacia adelante como al caminar.
        if (invertFlight && !body.gliding) pitch = -pitch;
        input = FlightInput(
          turn: turn,
          pitch: pitch,
          action: input.action,
          boost: input.boost,
          interact: input.interact,
        );
        final air = debugAir;
        if (air != null) {
          input = FlightInput(
            turn: air.turn,
            pitch: air.pitch,
            action: air.action,
            boost: air.boost,
            interact: input.interact,
          );
        }
      }
      // Los titanes se mueven y llevan a quien va en su lomo ANTES de la
      // física, la cámara y el dibujo del cuadro: si no, el viajero y la
      // cámara quedaban un cuadro atrás del lomo y temblaban sobre él
      // (`colosales.md` §12.6.3).
      if (!lateColossus) {
        _guard('colosal', onColossusFrame, step);
        _guard('balsas', onRaftFrame, step);
        _lap('colosal');
      }
      final steps = _clock.advance(dt * debugTimeScale);
      _ride.walker.footGlide = footGlide;
      for (var i = 0; i < steps; i++) {
        _simPrev.setFrom(_sim);
        if (_callLatch) {
          _ride.call(_sim);
          _callLatch = false;
          // Contesta con un grito (`audio.md` §10.9.1).
          final at = _sim.bird.body.position;
          GameSounds.play(sounds.birdCall(
              distance: at.distanceTo(_cameraPosition), pan: _panTo(at)));
        }
        _ride.aimed = _interactAimed || birdDemo;
        // El boost montado gasta estamina; sin ella, no hay boost y la
        // montura va a su velocidad normal (§4.2).
        final boost = _stepMountStamina(_clock.step, input, walk);
        _runningOnFoot = boost &&
            !_sim.mounted &&
            !_onCreature &&
            _sim.rider.isGrounded &&
            walk != null &&
            walk.length2 > 0.04;
        _ride.step(
          _sim,
          input.copyWith(
            boost: boost,
            walk: walk,
            action: input.action || _actionLatch,
            interact: _interactLatch,
            dodge: _dodgeLatch && _deathT < 0,
            // C montado en una de agua: bucea (`mount.md` §18.4); a pie,
            // en el agua o buceando, también (`pesca_y_cocina.md` §5.5); a
            // pie en tierra, corriendo, se desliza (`flight.md`
            // «Deslizarse con C»).
            descend: input.descend || !wild && crouchHeld &&
                (_onCreature ||
                    _sim.rider.inWater ||
                    _sim.rider.isDiving ||
                    !_sim.mounted),
          ),
          _clock.step,
        );
        _actionLatch = false;
        _interactLatch = false;
        _interactAimed = false;
        _dodgeLatch = false;
        _stepHealth(_clock.step);
      }
      _stepDeath(step);
      _publishMountStamina();
      _view.setLerp(_simPrev, _sim, _clock.alpha);
      _lap('fisica');
      final rider = _view.rider;
      riderDrawBase.setFrom(rider.position);
      if (_onCreature) {
        // En la silla real (§7.3.1), con su cabeceo y su alabeo.
        rider.position.add(creatureSeatShift);
        if (creatureBob != 0) {
          rider.position.addScaled(rider.position.normalized(), creatureBob);
        }
        rider
          ..pitchAngle = creatureSeatPitch
          ..bank = creatureSeatBank;
      }
      _traveler.rideGirth = _onCreature ? creatureGirth : 0;
      _traveler.rideSection = _onCreature ? creatureSection : const [];
      final riding = _view.mounted || _view.mounting;
      // 1.ª persona a pie por defecto; al montar cualquier montura (el ave
      // o una criatura de tierra o agua), 3.ª detrás; montado, F3 puede
      // entrar a 1.ª; al bajar, lo que tenías a pie (`primera_persona.md`
      // §3, §3.2).
      final fp = _rideCamera.update(
        riding: riding || _onCreature,
        firstPerson: _followCamera.firstPerson,
      );
      if (fp != null) {
        _followCamera
          ..firstPerson = fp
          ..facing = false;
      }
      _followCamera.update(
        _flight,
        step,
        size: _view.mounted
            ? 2.5 * _view.bird.genome.size
            : _onCreature
            ? math.max(TravelerBody.cameraSize, creatureCameraSize)
            : TravelerBody.cameraSize,
        head: _eyes(rider),
        freeLook: !_view.mounted,
        onFoot: !_view.mounted,
      );
      // En primera persona el cuerpo del viajero se esconde (la cámara va
      // en su cabeza); el ave se sigue viendo por delante.
      _traveler.root.visible = _followCamera.firstPersonAmount < 0.5;
      _traveler.crouch = crouch.amount;
      _traveler.update(
        rider,
        step,
        riding: riding || _onCreature,
        birdSpeed: _onCreature
            ? rider.speed.abs()
            : _view.bird.body.speed.abs(),
      );
      // Cada mano del crol que entra al agua salpica (`pesca_y_cocina.md`
      // §5.4.1).
      for (final p in _traveler.handSplashes) {
        final d = p.normalized();
        waterRipples.touch(d..scale(_world.surfaceRadius(d)), 0.22,
            splash: true);
      }
      _traveler.handSplashes.clear();
      // Con la cámara pegada a la cola, la cola se recoge (`mount.md`).
      final bp = _view.bird.body.position, bd = bp.normalized();
      _bird
        ..camera = _cameraPosition
        ..altitude = bp.length - _world.surfaceRadius(bd)
        ..update(_view.bird, step);
      // Con `--foto-arco`/`--foto-armas` el ave no sale en las fotos
      // (`combate.md` §18.24): tapaba la 3.ª persona.
      if (!birdGallery) _bird.root.visible = !Ride.hidden(_view) && !hideBird;
      // Galería: las aves se muestran y se esconden cada 15 s, para medir
      // cuánto cuestan con la misma vista (`mount.md` §14.5).
      _galleryClock += step;
      final showGallery = (_galleryClock ~/ 15).isEven;
      for (final (model, state) in _gallery) {
        model.root.visible = showGallery;
        state.body.wingPhase += step * 5;
        model.update(state, step);
      }
      final view = cameraNode.globalTransform;
      viewCone = ViewCone(
        _cameraPosition,
        vm.Vector3(view[8], view[9], view[10]),
        // La media diagonal, con lugar para una pantalla ultraancha.
        math.atan(math.tan(_followCamera.fovY / 2) * 2.7),
      );
      _lap('camara');
      _guard('frame', onFrame, step);
      _guard('carreras', onRaceFrame, step);
      _lap('carreras');
      _guard('plumas', onLoopFrame, step);
      _lap('plumas');
      _guard('recursos', onCampFrame, step);
      _lap('recursos');
      _guard('criaturas', onCreatureFrame, step);
      _lap('criaturas');
      _guard('aldeas', onVillageFrame, step);
      _lap('aldeas');
      if (lateColossus) {
        _guard('colosal', onColossusFrame, step);
        _lap('colosal');
      }
      _guard('bases', onBuildFrame, step);
      _lap('bases');
      _guard('mapa', onMapFrame, step);
      _lap('mapa');
      _guard('musica', onMusicFrame, step);
      _lap('musica');
      // La comida de la montura (§6.5) solo vale montado.
      final meal = localState.mounted || _onCreature
          ? creatureMeals.mountSpeedScale
          : 1.0;
      _ride.flyer
        ..boostScale = boostScale * meal
        ..topSpeedScale = topSpeedScale * meal
        ..runScale = meal
        ..glideScale = birdGlideScale;
      // La comida también vale en las monturas de tierra y agua
      // (`fauna_por_planeta.md` §6): antes solo llegaba al ave.
      final creatureMeal = _onCreature ? meal : 1.0;
      _ride.walker
        ..topSpeedScale =
            _onCreature && creatureFlies ? topSpeedScale * creatureMeal : 1
        ..runScale = creatureMeal
        ..glideScale = _onCreature ? creatureGlideScale : 1
        ..swimScale = _onCreature ? creatureSwimScale : 1;
      _publishMarks();
      // Rayitas de viento a toda velocidad (solo volando).
      final speed01 = _flight.isGrounded
          ? 0.0
          : ((_flight.speed.abs() - 4.5) / 17.5).clamp(0.0, 1.0);
      _lap('marcas');
      _wind?.update(
        camera: _followCamera.node.globalTransform,
        time: _time,
        speed01: speed01,
      );
      // Hilos de viento a ras del suelo: de día, cerca del suelo y sin ir
      // rápido (ahí ya están las rayitas de velocidad).
      final altitude = _physics.altitudeOf(_flight);
      final low = 1 - ((altitude - 6) / 20).clamp(0.0, 1.0);
      _wisps?.update(
        time: _time,
        player: _flight.position,
        camera: _cameraPosition,
        strength: _sky.daylight * low * (1 - speed01),
        // Los hilos salen con la ráfaga del clima (`clima.md` §11.3).
        breeze: _weather?.wind.gust,
      );
      _updateLeaves(step);
      _lap('viento');
      _publishHud();
      // Al meter la cámara al agua cambia el ambiente (neblina turquesa).
      // Contra la superficie real (con sus olas), no contra el nivel del
      // mar: con olas de un metro, la cámara puede estar sobre el nivel y
      // aun así debajo de una cresta (o al revés), y el ambiente cambiaba
      // a destiempo.
      _lap('hud');
      final eye = _followCamera.eye;
      final dir = eye.normalized();
      // Con margen: rozando las olas, la cámara entraba y salía del agua
      // cada pocos cuadros y la vista parpadeaba entre la neblina de abajo
      // y la de arriba (el dueño: "la sombra se quitaba, se ponía").
      final depth = _world.surfaceRadius(dir) - eye.length;
      final under =
          _world.isWater(dir) && depth > (_underwater ? -0.1 : 0.12);
      // Al cruzar la superficie con la cámara, un salpicón donde la cruza
      // (`water.md` §6.2.1): tapa el cambio de un lado al otro.
      if (under != _underwater && _world.isWater(dir)) {
        waterRipples.touch(dir * _world.surfaceRadius(dir), 0.45,
            splash: true);
      }
      _underwater = under;
      _underDepth = math.max(depth, 0);
      _underSurface = _world.surfaceRadius(dir);
    }
    _lap('agua');
    _thermals?.update(step, _cameraPosition, viewCone);
    // Estilo Ghibli / BotW: sombras rellenas de azul del cielo y borde de
    // luz en los contornos (de noche, la luna y casi nada de relleno).
    _lap('vuelo');
    _terrain?.update(
      _cameraPosition,
      step,
      sunDirection: _sky.daylight > 0.02
          ? _sky.sunDirection
          : -_sky.sunDirection,
      fillColor: _fillColor,
      rimColor: _sky.skyHorizon * (0.2 + 0.8 * _sky.daylight),
      bounceColor: _bounceColor,
      time: _time,
    );
    _hideBehindTerrain(dt);
    // Cáusticas y luz de agua en el fondo con la cámara abajo (`water.md`
    // §6.2): solo si cambió.
    final terrainMat = _terrain?.material;
    final uw = vm.Vector4(_underSurface, _smooth01(_underFog),
        UnderwaterLook.caustics * _sky.daylight, 0);
    // Solo si el material lo declara: escribir uno que no existe lanza cada
    // cuadro (pasó en bab2621).
    if (terrainMat != null &&
        terrainMat.parameters.hasParameter('under_water') &&
        (uw.y > 0 || _underSent.y > 0) &&
        (uw - _underSent).length2 > 1e-8) {
      terrainMat.parameters.setVec4('under_water', uw);
      _underSent.setFrom(uw);
    }
    _lap('terreno');
    SubLaps.start();
    _scenery?.update(
      camera: _cameraPosition,
      dt: step,
      sunDirection: _sky.daylight > 0.02
          ? _sky.sunDirection
          : -_sky.sunDirection,
      fillColor: _fillColor,
      rimColor: _sky.skyHorizon * (0.2 + 0.8 * _sky.daylight),
      bounceColor: _bounceColor,
      time: _time,
      sunColor: _sky.glowColor,
    );
    if (RockPhoto.dir != null) {
      (_rockPhoto ??= RockPhoto(this)).tick(step, _scenery);
    }
    if (CloudPhoto.dir != null) (_cloudPhoto ??= CloudPhoto(this)).tick(step);
    if (WindPhoto.dir != null) (_windPhoto ??= WindPhoto(this)).tick(step);
    if (SkyPhoto.dir != null) (_skyPhoto ??= SkyPhoto(this)).tick(step);
    for (final m in _sharedLook) {
      setTerrainLook(
        m,
        camera: _cameraPosition,
        sunDirection:
            _sky.daylight > 0.02 ? _sky.sunDirection : -_sky.sunDirection,
        fillColor: _fillColor,
        rimColor: _sky.skyHorizon * (0.2 + 0.8 * _sky.daylight),
        bounceColor: _bounceColor,
        time: _time,
      );
    }
    SubLaps.mark('escenario:resto');
    // El espejo de los lagos: fuera de Calidad Baja (`water.md` §14).
    _landmarks?.mirrorAllowed =
        qualityMode.value != QualityMode.low && !lakeMirrorOff;
    // El mar y los lagos al nivel del mar con los árboles de la orilla y
    // el piso del Fresnel (§14.5); Baja queda como antes.
    final seaMirror = qualityMode.value != QualityMode.low && !seaMirrorOld;
    _scenery?.reflectNearTrees = seaMirror;
    _ocean?.mirrorFloor = seaMirror;
    _landmarks?.update(
      camera: _cameraPosition,
      dt: step,
      time: _time,
      sunDirection: _sky.daylight > 0.02
          ? _sky.sunDirection
          : -_sky.sunDirection,
      daylight: _sky.daylight,
      skyZenith: _sky.skyZenith,
      skyHorizon: _sky.skyHorizon,
      fillColor: _fillColor,
      rimColor: _sky.skyHorizon * (0.2 + 0.8 * _sky.daylight),
      bounceColor: _bounceColor,
      sunColor: _sky.glowColor,
      cloudLit: _sky.sunColor * (0.9 * _sky.daylight) + _sky.skyTop * 0.35,
      cloudShade: _sky.skyBottom * 0.75,
      wind: _weather?.now.wind ?? 0,
    );
    SubLaps.mark('escenario:hitos');
    _lap('escenario');
    _updateGrass(step);
    _lap('pasto');
    _time = clockSync?.advance(_time, step) ?? _time + step;
    _world.time = _time;
    _updateWeather(step);
    _touchWater(step);
    _sky.update(_flight.up, _time);
    _lap('cielo');
    // Hondo en la cueva no se dibuja el mar: las cavernas de las cuevas
    // v2.1 bajan del nivel del mar tierra adentro y su superficie se veía
    // como un techo de agua (`cuevas_v2.md` §7).
    final sea = !_seaOff && _deep < 0.5;
    if (_ocean != null && _ocean!.root.visible != sea) {
      _ocean!.root.visible = sea;
    }
    final look = cameraNode.globalTransform;
    _ocean?.update(
      _time,
      _cameraPosition,
      underwater: _underwater,
      sunDirection: _sky.sunDirection,
      daylight: _sky.daylight,
      cloudLit: _sky.sunColor * (0.9 * _sky.daylight) + _sky.skyTop * 0.35,
      cloudShade: _sky.skyBottom * 0.75,
      skyZenith: _sky.skyZenith,
      skyHorizon: _sky.skyHorizon,
      forward: vm.Vector3(look[8], look[9], look[10])..normalize(),
      // La media diagonal, con lugar para una pantalla ultraancha.
      halfView: math.atan(math.tan(_followCamera.fovY / 2) * 2.7),
    );
    _lap('cielo+mar');
    _updateClouds();
    // Neblina, exposición, bloom… siguen la hora y las nubes en cada cuadro
    // (solo se cambian números: rearmar todo el ambiente daba tirones).
    _lap('nubes');
    _tuneLook(step);
    if (_celVersion != CelStyle.version) {
      _celVersion = CelStyle.version;
      _terrain?.applyCel();
      _scenery?.applyCel();
      for (final m in _sharedLook) {
        CelStyle.applyTo(m);
      }
      _landmarks?.applyCel();
      _grass?.applyCel();
      _grassTiles?.applyCel();
    }
  }

  /// Nieve, huellas y ráfagas (`clima.md` §10.8–10.9): quién pisa la
  /// nieve, los uniformes del terreno y del pasto, y lo que el clima le
  /// hace a la física (nieve honda frena; la tormenta empuja y cansa).
  void _updateSnowAndGusts(WeatherRig weather) {
    final s = _sim;
    bool onGround(FlightState f) =>
        f.mode == MotionMode.grounded && !f.inWater;
    final walkers = <SnowWalker>[
      if (!s.mounted)
        (id: 'viajero', position: s.rider.position, width: 0.06,
            grounded: onGround(s.rider)),
      (id: 'ave', position: s.bird.body.position, width: 0.15,
          grounded: onGround(s.bird.body)),
      for (final m in cloudMovers?.call() ?? const <CloudMover>[])
        (id: m.id, position: m.position, width: m.size < 1 ? 0.06 : 0.15,
            grounded: m.position.length -
                    _world.surfaceRadius(m.position.normalized()) <
                0.45),
      ...?snowWalkers?.call(),
    ];
    weather.updateGround(
        time: _time,
        camera: _cameraPosition,
        origin: patternOriginOf(_cameraPosition),
        walkers: walkers);
    final terrain = _terrain;
    if (terrain != null) {
      weather.snowUniforms.applyTo(terrain.material);
      weather.shelterUniforms.applyTo(terrain.material);
    }
    for (final m in _sharedLook) {
      weather.snowUniforms.applyTo(m);
      weather.shelterUniforms.applyTo(m);
    }
    _grassTiles?.setSnow(weather.now.snowCover, weather.now.snowLine);
    // Viento del clima (`clima.md` §11.3): ráfagas en el pasto y la
    // escenografía; el sonido oye la misma ráfaga (`audio.md` §9.5).
    final wind = weather.windUniforms;
    if (_grassTiles case final g?) wind.applyTo(g.material);
    for (final m in _scenery?.materials ?? const <PreprocessedMaterial>[]) {
      wind.applyTo(m);
    }
    // (Se reasigna cada cuadro: si el mundo se rearma, nunca queda el
    // clima de antes.)
    GameSounds.install();
    GameSounds.windAt = (p, t) =>
        (gust: weather.windGustAt(p, t), base: weather.wind.base);
    final depth = weather.snowDepthAt('viajero', s.rider.position);
    _ride.walker
      ..groundSpeedScale = SnowGround.walkScale(depth)
      ..gust = weather.gustAt(s.rider.position, _time);
    final birdDepth = weather.snowDepthAt('ave', s.bird.body.position);
    _ride.flyer
      ..groundSpeedScale = SnowGround.walkScale(birdDepth * 0.5)
      ..gust = weather.gustAt(s.bird.body.position, _time)
      ..airDrain = weather.flightDrain;
  }

  /// El clima donde está la cámara (`clima.md` §10): nubes que se cargan
  /// y luz gris.
  void _updateWeather(double step) {
    rippleUniforms.update(waterRipples, _time);
    _landmarks?.setRipples(rippleUniforms);
    final weather = _weather;
    if (weather == null) return;
    weather.update(step, _cameraPosition, _time,
        light: _fillColor,
        underwater: _underwater,
        roofAt: rainRoofs.isEmpty ? null : rainRoofAt);
    _updateSnowAndGusts(weather);
    _sky.gloom = weather.now.gloom;
    // Olas de tormenta (las mismas en el dibujo y al flotar).
    _ocean?.setWeather(storm: weather.now.waves, rain: weather.now.rain);
    // Suelo mojado y charcos.
    _terrain?.setWeather(
        wetness: weather.now.wetness, rain: weather.now.rain);
    final f = weather.cloudsChanged();
    if (f == null) return;
    _cloudField = f;
    _clouds?.field = f;
    _ocean?.setClouds(f);
    _terrain?.setClouds(f);
    _grass?.setClouds(f);
    _grassTiles?.setClouds(f);
    _scenery?.setClouds(f);
    _landmarks?.setClouds(f);
    for (final m in _sharedLook) {
      setCloudShadowParams(m, f);
    }
  }

  static final _flashTint = vm.Vector3(0.75, 0.82, 1.0);

  /// Nubes: el sol y, si la cámara quedó dentro de una nube, niebla blanca
  /// alrededor. Sin rastro (dueño, 2026-12-06): se cruzan sin que nada se
  /// abra ni se mueva (`clouds.md` §4.1).
  void _updateClouds() {
    final field = _cloudField;
    final clouds = _clouds;
    if (field == null || clouds == null) return;
    // Con la cámara bajo el agua no se dibujan (`water.md` §6.2): su pase
    // va después del agua y sin la niebla, y salían delante del fondo. El
    // cielo se ve por la ventana de Snell de la superficie.
    final show = !_cloudsOff && _underFog < 0.5;
    if (show != _cloudsShown) {
      _cloudsShown = show;
      clouds.visible = show;
    }
    clouds.update(
      camera: _cameraPosition,
      time: _time,
      // De noche las alumbra la luna (del lado contrario al sol).
      sunDirection: _sky.daylight > 0.02
          ? _sky.sunDirection
          : -_sky.sunDirection,
      // La luna entra de a poco (antes saltaban de 0,17 sol a 0,6 luna).
      sunColor: (_sky.daylight > 0.02
              ? _sky.sunColor * (0.15 + 0.85 * _sky.daylight)
              : _sky.sunColor * (0.7 * _sky.moonlight)) *
          (_weather?.cloudLight ?? 1),
      // Un rayo enciende las nubes por dentro.
      skyTop: _sky.skyTop + _flashTint * (2.5 * (_weather?.flash ?? 0)),
      skyBottom: _sky.skyBottom + _flashTint * (2.0 * (_weather?.flash ?? 0)),
      wakes: const [],
      moonDirection: _sky.moonDirection,
      moonGlow: _sky.moonGlow,
    );
    clouds.shaftScale = _weather?.shaftScale ?? 1;
    clouds.titanShade = titanShade * (titanHazeStage >= 2 ? 1.0 : 0.9);
    // Densidad donde está la cámara.
    _cloudInside = mode.value == ViewMode.flight
        ? math.max(field.density(_cameraPosition, _time),
            field.high.density(_cameraPosition, _time))
        : 0.0;
  }

  /// Luz que rebota del suelo soleado: el verde-ocre del pasto teñido por
  /// el color del sol (dorado al atardecer), nada de noche.
  // Al atardecer el rebote del suelo es más fuerte y la luz del cielo se
  // entibia (en la referencia del dueño la sombra no es azul fría sino
  // dorada y luminosa: todo el prado brilla con el sol bajo).
  // De noche, un rebote frío y tenue de la luna (`lighting.md`, «Noche con
  // luna»).
  vm.Vector3 get _bounceColor => _inCave(
      (vm.Vector3(0.34, 0.36, 0.17)
            ..multiply(_sky.sunColor)
            ..scale(_sky.daylight * (1 + 0.9 * _sky.goldenHour))) +
          _nightBounce * _sky.moonlight,
      caveBounce);

  // De noche el cielo casi no rellena: se suma un azul de luna para que lo
  // que no da la luz quede azul oscuro, nunca negro.
  vm.Vector3 get _fillColor {
    final g = _sky.goldenHour;
    return _inCave(
        (_sky.skyTop * (1 - 0.45 * g) +
                    vm.Vector3(0.95, 0.68, 0.45) * (0.45 * g)) *
                (0.15 + 0.85 * _sky.daylight) +
            _nightFill * (1 - _sky.daylight),
        caveFill);
  }

  /// Hondo en la cueva, el relleno del cielo del terreno (que va como
  /// emisivo, aparte de [Scene.environmentIntensity]) pasa a uno gris
  /// oscuro: con el del cielo el piso de la caverna se veía celeste
  /// pálido de día (`cuevas_v2.md` §7).
  vm.Vector3 _inCave(vm.Vector3 sky, vm.Vector3 cave) =>
      _deep <= 0 ? sky : sky * (1 - _deep) + cave * _deep;

  /// El relleno de la roca hondo en la cueva (v2.1, `cuevas_v2.md` §7):
  /// frío y suave, que deja leer paredes, techo y pilares a 30–40 u (oscura
  /// pero legible, como la noche); antes (0,26; 0,28; 0,34) la caverna
  /// grande se veía casi negra.
  static final caveFill = vm.Vector3(0.62, 0.68, 0.85),
      caveBounce = vm.Vector3(0.3, 0.29, 0.28);

  // Verde azulados (`lighting.md`, «Noche como BotW»; antes azul marino).
  static final _nightFill = NightLook.fill;
  static final _nightBounce = NightLook.bounce;

  /// Detalle del terreno al volar (multiplica a qué distancia se parten
  /// los parches): más alto, montañas lejanas más definidas.
  static const _flightDetail = 1.5;

  final _grassTrail = GrassTrail();
  vm.Vector3? _lastGrassPlayer;

  void _updateGrass(double dt) {
    // Hacia dónde va (para tener lista la hierba donde va a llegar).
    final last = _lastGrassPlayer ?? _flight.position;
    final velocity = dt > 0
        ? (_flight.position - last) / dt
        : vm.Vector3.zero();
    _lastGrassPlayer = _flight.position.clone();
    final flying = mode.value == ViewMode.flight;
    final tiles = _grassTiles;
    final v1 = flying && (!grassV2.value || tiles == null);
    // La hierba vieja (v1, tecla de prueba) entra a la escena solo cuando
    // se pide: si estaba siempre, su shader se compilaba al cargar
    // (3,4 s en ANGLE, `rendimiento.md` §7) para nada.
    if (v1 && _grass == null) unawaited(_loadOldGrass());
    final grass = _grass;
    if (v1 && grass != null && !_grassV1InScene) {
      _grassV1InScene = true;
      scene.add(grass.root);
    }
    grass?.root.visible = v1;
    tiles?.root.visible = flying && grassV2.value;
    if (!flying) return;
    // Volando a ras (< 3 u), el aire de las alas aplasta la hierba.
    final altitude = _physics.altitudeOf(_flight);
    final wing = _flight.isGrounded
        ? 0.0
        : (1 - (altitude / 3).clamp(0.0, 1.0)) *
              (0.4 + 0.6 * (_flight.speed.abs() / 8).clamp(0.0, 1.0));
    // El rastro: solo al tocar la hierba (caminando o rozándola al volar).
    _grassTrail.record(_flight.position, _time,
        touching: _flight.isGrounded || altitude < 0.15);
    if (tiles != null && grassV2.value) {
      // El alto de verdad de la imagen: la captura va a tamaño completo.
      final rows = TrailerCapture.on
          ? TrailerCapture.height.toDouble()
          : PlatformDispatcher.instance.views.first.physicalSize.height *
              renderScale.value;
      tiles.update(
        pixel: SceneDepthReuse.enabled && rows > 0
            ? 2 * math.tan(_followCamera.fovY / 2) / rows
            : 0,
        trail: _grassTrail.active(_time),
        camera: _cameraPosition,
        player: _flight.position,
        time: _time,
        wing: wing,
        above: altitude,
        buried: grassBuried(deep: _deep, cover: _cover, depth: caveDepth),
        fillColor: _fillColor,
        sunDirection: _sky.daylight > 0.02
            ? _sky.sunDirection
            : -_sky.sunDirection,
        sunColor: _sky.glowColor,
        night: _sky.moonlight,
        bounceColor: _bounceColor,
        dt: dt,
      );
      return;
    }
    grass?.update(
      trail: _grassTrail.active(_time),
      velocity: velocity,
      camera: _cameraPosition,
      player: _flight.position,
      time: _time,
      wing: wing,
      fillColor: _fillColor,
      sunDirection: _sky.daylight > 0.02
          ? _sky.sunDirection
          : -_sky.sunDirection,
      sunColor: _sky.glowColor,
      bounceColor: _bounceColor,
      dt: dt,
    );
  }

  bool _oldGrassLoading = false;

  Future<void> _loadOldGrass() async {
    final config = _config, clouds = _cloudField;
    if (_oldGrassLoading || config == null || clouds == null) return;
    _oldGrassLoading = true;
    final g = await GrassRenderer.create(config)
      ..setClouds(clouds);
    await g.load(_cameraPosition);
    _oldGrassLoading = false;
    // Cambió de planeta o salió mientras se armaba.
    if (_disposed || !identical(_config, config)) return g.dispose();
    _grass = g;
  }

  void _countFrame(double dt) {
    // El cuadro más trabado mientras carga: si pasa de unos segundos,
    // Windows marca «No responde».
    if (_loadingPlanet) {
      final ms = (dt * 1000).round();
      if (ms > (loadTimes['cuadro_max_cargando'] ?? 0)) {
        loadTimes['cuadro_max_cargando'] = ms;
      }
    }
    _frames++;
    _frameTime += dt;
    if (dt > _worst) _worst = dt;
    if (_frameTime >= 0.5) {
      if (autopilot ||
          (perfLog && (_frames / _frameTime < 30 || _worst > 0.2))) {
        // TEMPORAL: registro de rendimiento (vuelo de prueba, o tirones
        // del dueño jugando, para cazar la caída a 1 FPS).
        File('perf_log.txt').writeAsStringSync(
          't=${_time.toStringAsFixed(1)} fps=${(_frames / _frameTime).toStringAsFixed(0)} '
          'worst=${(_worst * 1000).round()} tick=${_worstTick.toStringAsFixed(1)} [${_laps.entries.map((e) => '${e.key}=${e.value.toStringAsFixed(1)}').join(' ')}] nube=${_cloudFog.toStringAsFixed(2)} v=${_flight.speed.toStringAsFixed(0)} alt=${_config == null ? 0 : _physics.altitudeOf(_flight).toStringAsFixed(0)} '
          '${grassV2.value ? _grassTiles?.debugStats ?? '' : _grass?.debugStats ?? ''} ${_terrain?.debugStats ?? ''} ${_scenery?.debugStats ?? ''}\n',
          mode: FileMode.append,
        );
      }
      fps.value = _frames / _frameTime;
      if (qualityMode.value == QualityMode.auto) {
        // Hondo en la cueva el cuadro es de la CPU (`cuevas_v2.md` §10):
        // bajar la resolución no lo acelera y desenfoca la pared cercana.
        // Ahí, resolución entera; al salir, vuelve el escalón automático.
        if (deepCave > 0.5) {
          _caveScaleHeld = true;
          if (renderScale.value != 1) _applyScale(1);
        } else if (_caveScaleHeld) {
          _caveScaleHeld = false;
          _applyScale(_autoQuality.scale);
        } else if (_autoQuality.sample(fps.value, _frameTime,
            loading: _loadingPlanet || _config == null)) {
          _applyScale(_autoQuality.scale);
        }
      }
      if (_config != null) hour.value = _cycle.localHour(_flight.up, _time);
      worstFrameMs.value = _worst * 1000;
      _worst = 0;
      _worstTick = 0;
      _laps.clear();
      _frames = 0;
      _frameTime = 0;
    }
  }

  vm.Vector3 get _cameraPosition => mode.value == ViewMode.flight
      ? _followCamera.eye
      : _orbitNode.globalTransform.getTranslation();

  void _publishHud() {
    final s = _flight;
    final mounted = _view.mounted;
    final String state;
    if (_view.mounting) {
      state = 'Subiendo al ave';
    } else if (mounted) {
      state = s.isGrounded
          ? (s.inWater ? 'Ave flotando' : 'Ave caminando')
          : (s.updraft > 0.5 ? 'Ave en corriente' : 'Volando en el ave');
    } else if (s.isDiving) {
      state = 'Buceando';
    } else if (s.isFalling) {
      state = s.pitchAngle < -0.8 ? 'Picada' : 'Caída libre';
    } else if (s.tumble > 0) {
      state = '¡Voltereta!';
    } else {
      state = !s.inWater
          ? 'A pie'
          : (s.wading ? 'Vadeando' : (s.afloat || mounted ? 'Nadando' : 'A pie'));
    }
    final speed = mounted && !s.isGrounded
        ? s.speed.abs()
        : s.velocity.length;
    hud.value = (
      state: state,
      mounted: mounted,
      altitude: _physics.altitudeOf(s),
      speed: speed,
      maxSpeed: mounted ? _ride.flyer.tuning.maxSpeed : 30,
      inUpdraft: s.updraft > 0.5,
      birdComing: _view.bird.mode == BirdMode.coming,
      bird: birdName,
    );
  }

  void _publishMarks() {
    final bird = _view.bird.body;
    final prompt = _ride.canMount(_sim)
        ? bird.position + bird.up * (1.2 * _view.bird.genome.size)
        : null;
    final coming = _view.bird.mode == BirdMode.coming ? bird.position : null;
    final tags = [
      ...?nameTags?.call(),
      ...?raceTags?.call(),
      ...?loopTags?.call(),
      ...?creatureTags?.call(),
      ...?villageTags?.call(),
      ...?farmTags?.call(),
    ];
    final hearts = heartTags?.call() ?? const <HeartTag>[];
    final old = marks.value;
    if (prompt == null && coming == null && tags.isEmpty &&
        hearts.isEmpty &&
        old.mountPrompt == null && old.birdComing == null &&
        old.tags.isEmpty && old.hearts.isEmpty) {
      return;
    }
    marks.value = (
      mountPrompt: prompt,
      birdComing: coming,
      tags: tags,
      hearts: hearts,
    );
  }

  void _spawn() {
    // Fogata o lecho donde descansaste (`recursos.md` §9.4).
    final spot = spawnSpot?.call();
    final dir = spot?.$1.normalized() ?? findSpawnDirection(
      elevationAt: (d) => _sampler.elevation(d.x, d.y, d.z),
      preferred: _morning,
      seed: _config!.seed,
      // En el continente de inicio (`worldgen.md` §11).
      accept: (d) =>
          _sampler.plates.continentAt(d.x, d.y, d.z).id ==
          _sampler.plates.startId,
    );
    // Con el sol adelante y a un lado (como la referencia): contraluz, el
    // pasto brilla y el sol entra en cuadro arriba.
    final sun = _sky.sunDirection;
    final toSun = sun - dir * sun.dot(dir);
    var forward = toSun.length2 < 1e-6
        ? dir.cross(vm.Vector3(0, 1, 0))
        : toSun.normalized() * 0.75 + dir.cross(toSun).normalized() * 0.65;
    forward = forward.normalized();
    // Galería: de espaldas al sol, para ver las aves iluminadas de frente.
    if (birdGallery) forward = -forward;
    if (spot != null) {
      final look = spot.$2 - dir * spot.$2.dot(dir);
      if (look.length2 > 1e-8) forward = look.normalized();
    } else if (!birdGallery) {
      final at = spawnLookAt?.call(dir * _world.surfaceRadius(dir));
      if (at != null) {
        final to = at.normalized() - dir;
        final look = to - dir * to.dot(dir);
        if (look.length2 > 1e-12) forward = look.normalized();
      }
    }
    // En coop, los invitados aparecen detrás del anfitrión, alternando
    // lados, mirando hacia el mismo lado: al entrar lo ven adelante (§6).
    if (spawnSlot > 0 && spot == null) {
      final right = dir.cross(forward).normalized();
      final side = spawnSlot.isOdd ? 1.5 : -1.5;
      final back = 3.0 + 2.0 * ((spawnSlot - 1) ~/ 2);
      final offset = right * side - forward * back;
      final moved = (dir + offset / _world.surfaceRadius(dir)).normalized();
      dir.setFrom(moved);
      forward = (forward - dir * forward.dot(dir)).normalized();
    }
    final rider = FlightState(
      position:
          dir * (_world.surfaceRadius(dir) + _physics.tuning.groundOffset),
      forward: forward,
    );
    // El ave espera a un costado, mirándote.
    final side = (rider.position +
            rider.right * (0.6 + 1.1 * _ride.flyerGenome.size) +
            forward * 0.5)
        .normalized();
    final genome = _ride.flyerGenome;
    final bird = BirdState(
      genome: genome,
      body: FlightState(
        position: side * (_world.surfaceRadius(side) + genome.groundOffset),
        forward: forward,
      ),
    );
    _ride.pilot.settle(bird, face: rider.position);
    if (_simReady) _birdStatus = _sim.status;
    _sim = RideState(rider: rider, bird: bird);
    _simReady = true;
    _sim.status = _birdStatus;
    if (_birdStatus == BirdStatus.wild) _toNest(_sim);
    if (_birdStatus == BirdStatus.resting) _sim.bird.timer = Ride.restFade;
    _simPrev = _sim.copy();
    _view = _sim.copy();
    _clock.reset();
    _traveler.update(_view.rider, 1);
    _bird.update(_view.bird, 1);
    _followCamera.snap(_flight);
    if (birdGallery) _setUpGallery(rider);
    _publishHud();
  }

  void _applyMode(ViewMode m) {
    mode.value = m;
    // Las corrientes solo sirven de cerca; desde órbita parecen pelos.
    _thermals?.root.visible = m == ViewMode.flight;
    if (m != ViewMode.flight) {
      _wind?.root.visible = false;
      _wisps?.root.visible = false;
    }
    // Desde órbita todo está lejos: se pide más detalle para que las
    // costas no se vean escalonadas.
    _terrain?.detail = m == ViewMode.flight ? _flightDetail : 2.2;
    if (m == ViewMode.flight) {
      _followCamera.component.makeActive();
      _followCamera.snap(_flight);
    } else {
      _orbitCamera.makeActive();
    }
    _setUpLook(m);
  }

  /// Arma el ambiente completo (cielo, efectos, neblina). Solo al cambiar
  /// de modo o al meter la cámara al agua: lo que cambia con la hora y las
  /// nubes lo ajusta [_tuneLook] cada cuadro sin rearmar nada (rearmarlo al
  /// entrar y salir de una nube daba micro-tirones). Los efectos tampoco se
  /// prenden y apagan con la hora: se bajan a cero (prender uno nuevo puede
  /// pedir compilar un shader en pleno vuelo).
  void _setUpLook(ViewMode m) {
    final flying = m == ViewMode.flight;
    // La oclusión ambiental obliga a un pase de profundidad extra (todos
    // los objetos otra vez, ~3,5 ms de CPU en la medición): solo en Alta.
    final q = qualityMode.value;
    final ao = flying && q == QualityMode.high && _fullTierWarm;
    final rays = flying && q != QualityMode.low;
    // Fuera de Alta nadie lee la profundidad antes del color: sale de esa
    // pasada y la escena se dibuja una vez (`rendimiento.md` §10.10). Con
    // MSAA no se puede leer.
    SceneDepthReuse.enabled = oneScenePass && q != QualityMode.high;
    scene.antiAliasingMode = SceneDepthReuse.enabled
        ? AntiAliasingMode.fxaa
        : AntiAliasingMode.auto;
    // Ojo: EnvironmentSettings también lleva el cielo. Si no se pasan,
    // asignarlo borra el skybox (fondo negro).
    scene.environmentSettings = EnvironmentSettings(
      skybox: scene.skybox,
      skyEnvironment: scene.skyEnvironment,
      environmentTransform: scene.environmentTransform,
      toneMapping: ToneMappingMode.aces,
      colorGradingEnabled: true,
      // Acuarela: colores vivos pero sin contraste duro (las sombras no se
      // van a negro, todo se lee suave y luminoso).
      saturation: 1.2,
      contrast: 1.08,
      bloomEnabled: true,
      // Menos: mirando al sol el bloom y la neblina lavaban todo a blanco
      // (el dueño: "te rompe las córneas").
      bloomThreshold: 0.95,
      bloomScatter: 0.8,
      // Halo suave alrededor del sol (sin fantasmas marcados).
      lensFlareEnabled: flying,
      lensFlareGhostCount: 2,
      lensFlareHaloIntensity: 0.35,
      lensFlareChromaticAberration: 0.002,
      // Rayos de sol en el aire (luz que entra entre colinas, el viajero y
      // los árboles), dorados y suaves; fuera del agua.
      godRaysEnabled: rays,
      godRaysDensity: 0.35,
      godRaysAnisotropy: 0.75,
      godRaysStepCount: 16,
      godRaysMaxDistance: 160,
      vignetteEnabled: true,
      vignetteIntensity: 0.2,
      fogEnabled: flying,
      fogMode: FogMode.exponential,
      fogSunInScatterExponent: 9,
      fogMaxOpacity: 0.85,
      ambientOcclusionEnabled: ao,
      ambientOcclusionMethod: AmbientOcclusionMethod.groundTruth,
      // Suave: con más, las briznas finas se oscurecían contra el suelo
      // (pasto oscuro sobre suelo claro, nada que ver con la referencia).
      ambientOcclusionIntensity: 0.45,
      // Sin reflejos en espacio de pantalla: el agua es translúcida y ese
      // efecto solo ve lo opaco (el fondo), así que reflejaba corrido. El
      // agua usa su propio reflejo plano (ver OceanRenderer).
    );
    _tuneLook(0);
  }

  /// Lo que cambia con la hora, las nubes y el agua: solo números, cada
  /// cuadro (`lighting.md`, hora dorada).
  void _tuneLook(double dt) {
    final flying = mode.value == ViewMode.flight;
    final rate = dt <= 0 ? 1.0 : math.min(1.0, dt * 5);
    // La niebla de nube entra y sale suave (antes iba en 4 escalones).
    // Más lenta que lo demás (`clouds.md` §14): cruzando los bollos con
    // huecos la densidad en la cámara va y viene, y con el ritmo de antes
    // (0,2 s) el paisaje y las nubes de alrededor se apagaban y volvían
    // por partes al subir volando.
    final fogRate = dt <= 0 ? 1.0 : math.min(1.0, dt * CloudVeil.rate);
    _cloudFog += ((flying ? _cloudInside : 0.0) - _cloudFog) * fogRate;
    final cloud = _smooth01(_cloudFog / 0.25);
    // Bajo el agua, también en una transición corta (antes de golpe).
    _underFog += ((flying && _underwater ? 1.0 : 0.0) - _underFog) * rate;
    final under = _smooth01(_underFog);
    // La hora dorada (sol bajo): aire tibio y brumoso como la referencia
    // del dueño (un atardecer). Al mediodía queda el aspecto de siempre.
    final golden = _sky.goldenHour;
    final day = _sky.daylight;
    // Clima (`clima.md` §10.2): cielo gris y bruma de lluvia.
    final gloom = _weather?.now.gloom ?? 0.0;
    final rain = _weather?.now.precipitation ?? 0.0;
    final flash = _weather?.flash ?? 0.0;
    final sunUp =
        _smooth01((day - 0.1) / 0.2) * (1 - under) * (1 - 0.9 * gloom);
    // Bajo techo de roca: sin sol y casi sin cielo (`picar.md` §13).
    final covered = math.max(underground, dungeonDark);
    _cover += (covered - _cover) * rate * 0.6;
    _sky.cover = _cover;

    // Con el sol fuerte, más exposición quemaba el pasto a un verde
    // blanquecino; más al atardecer: con el sol rasante quedaba oscuro.
    // (Solo se asigna si cambió: no ensuciar el motor cada cuadro.)
    // De noche, más exposición y más cielo: la noche se lee (Ghibli).
    final night = 1 - day;
    // Bajo el agua (`water.md` §6.1), un poco más oscuro.
    // Con la luna ya alta, la mitad (`lighting.md`, «Noche más oscura»,
    // segunda vuelta): la luz de la luna casi no movía el prado; lo
    // aclaraban la exposición y el relleno del cielo.
    final exposure =
        (0.72 + 0.3 * golden + 0.2 * night) *
            NightLook.exposureScale(_sky.moonlight, keep: nightExposure) *
            (1 - UnderwaterLook.dimAt(_underDepth) * under) *
            // Bajo roca, ojos acostumbrados: la pared se lee como roca
            // (`picar.md` §15.3, 2026-12-11).
            (1 + 0.35 * _cover);
    if (_differs(scene.exposure, exposure)) scene.exposure = exposure;
    // El cielo rellena mucho menos que el sol: se nota de dónde viene la luz.
    // De noche menos que antes (`lighting.md`, «Noche más oscura»): que la
    // antorcha tenga sentido.
    // Hondo en la cueva, casi sin cielo: el relleno azul del cielo lavaba
    // la roca de celeste pálido; la marcan los hongos y la antorcha
    // (`cuevas_v2.md` §7).
    final env = (0.38 + 0.15 * golden + 0.12 * night + 1.6 * flash) *
        (1 - 0.74 * _cover) *
        (1 - caveSkyCut * _deep);
    if (_differs(scene.environmentIntensity, env)) {
      scene.environmentIntensity = env;
    }
    final post = scene.postProcess;
    // Tibio de día; dorado al atardecer.
    final temperature = (0.05 + 0.12 * golden - 0.08 * night - 0.07 * gloom) *
            (1 - under) +
        UnderwaterLook.temperature * under;
    if (_differs(post.colorGrading.temperature, temperature)) {
      post.colorGrading.temperature = temperature;
    }
    // Bajo el agua el rojo se apaga primero: la arena del fondo se ve
    // verde azulada desde cerca, no pálida (`water.md` §6.1).
    final gain = post.colorGrading.gain;
    final gr = 1 + (UnderwaterLook.gain.x - 1) * under,
        gg = 1 + (UnderwaterLook.gain.y - 1) * under,
        gb = 1 + (UnderwaterLook.gain.z - 1) * under;
    if (_differs(gain.x, gr) || _differs(gain.y, gg) || _differs(gain.z, gb)) {
      gain.setValues(gr, gg, gb);
    }
    final vignette = 0.2 + UnderwaterLook.vignette * under;
    if (_differs(post.vignette.intensity, vignette)) {
      post.vignette.intensity = vignette;
    }
    // En la cueva, menos resplandor: los halos de los hongos se sumaban
    // en un velo lechoso.
    // A la sombra de un titán el sol está tapado: sin destello y con
    // menos resplandor (si no, el aro de cielo brillante alrededor del
    // cuerpo se corría hacia el medio y dejaba una mancha de luz donde
    // está el sol; `colosales.md` §12.3).
    final glare = titanHazeStage >= 4 ? titanShade : 0.0;
    final bloom = (0.35 + 0.15 * golden) *
        (1 - 0.45 * _deep) *
        (1 - titanBloomCut * glare);
    if (_differs(post.bloom.intensity, bloom)) post.bloom.intensity = bloom;
    final flare = 0.18 * sunUp * (1 - glare);
    if (_differs(post.bloom.lensFlare.intensity, flare)) {
      post.bloom.lensFlare.intensity = flare;
    }
    final rays = scene.godRays;
    // Bajo el agua, rayos turquesa desde la superficie, que se apagan
    // hacia lo hondo (`water.md` §6.2).
    // En la sombra de un titán del cielo, el aire no está al sol (el
    // cuerpo no va en el mapa de sombras; `colosales.md` §12.3).
    final raysIntensity = (0.35 + 0.25 * golden) * sunUp *
            (1 - (titanHazeStage >= 2 ? 1.0 : 0.9) * titanShade) +
        UnderwaterLook.raysAt(_underDepth) * under * _smooth01((day - 0.1) / 0.2);
    if (_differs(rays.intensity, raysIntensity)) rays.intensity = raysIntensity;
    final raysColor = _sky.sunColor * (1 - under) +
        UnderwaterLook.raysColor * under;
    if (rays.color.distanceTo(raysColor) > 1e-3) {
      rays.color.setFrom(raysColor);
    }

    // Perspectiva aérea: de día verde-cian claro (capas de colinas que se
    // pierden en turquesa); al atardecer azul lavanda (la referencia: lo
    // cercano dorado, las montañas lejanas en azul).
    // Un poco más azul (0,5; 0,78; 0,55 → 0,46; 0,74; 0,66): del lado
    // contrario al sol la neblina queda azulada y hacia el sol la enciende
    // el brillo dorado (`iluminacion.md` §3).
    var air = _sky.skyHorizon * 0.45 +
        (vm.Vector3(0.46, 0.74, 0.66) * (1 - golden) +
                vm.Vector3(0.6, 0.66, 0.9) * golden) *
            (0.55 * day) +
        // De noche, neblina azul verdosa en lo lejano y lo bajo
        // (`lighting.md`, «Noche como BotW»).
        NightLook.hazeColor * _sky.moonlight;
    if (gloom > 0) {
      air += (vm.Vector3(0.42, 0.46, 0.5) * (0.15 + 0.85 * day) - air) *
          (0.7 * gloom);
    }
    // Dentro de una nube, apenas un velo blanco: lo demás (bolitas, huecos,
    // luz) lo dibuja el pase de nubes.
    final white = vm.Vector3(0.85, 0.88, 0.92) * (0.2 + 0.8 * day);
    // Más oscura y espesa cuanto más hondo (`water.md` §6.2); de noche,
    // casi negra.
    final water = UnderwaterLook.fogColorAt(_underDepth) * (0.15 + 0.85 * day);
    final color = (air * (1 - cloud) + white * cloud) * (1 - under) +
        water * under;
    // Casi sin neblina en el aire: un velo lejano para que el horizonte no
    // corte; más brumoso al atardecer. Arriba el aire se aclara: menos
    // neblina con la altura de la cámara y mirando hacia arriba (`lighting.md`,
    // «Neblina que baja con la altura»).
    final thin = flying ? _airThin() : 1.0;
    final density = ((0.0007 +
                            0.0005 * golden +
                            0.0016 * rain +
                            NightLook.hazeDensity * _sky.moonlight) *
                        thin *
                        (1 - cloud) +
                CloudVeil.density(_cloudFog) * cloud) *
            (1 - under) +
        UnderwaterLook.fogDensityAt(_underDepth) * under;
    // Hondo en la cueva: neblina casi negra que cierra la vista.
    // Dentro de una mazmorra también: sin cielo que lave la piedra.
    _deep += (math.max(deepCave, dungeonDark * 0.8) - _deep) * rate;
    final deep = _deep < 1e-3 ? 0.0 : _deep;
    final open = (1 - cloud) * (1 - under) * (1 - deep);
    final fog = scene.fog;
    // A la sombra de un titán, el aire de cerca no recibe sol: neblina
    // más oscura (§12.3).
    final shaded = titanHazeStage >= 3
        ? color * (1 - titanHazeDark * titanShade)
        : color;
    final fogColor =
        deep > 0 ? shaded * (1 - deep) + caveFogColor * deep : shaded;
    final fogDensity = density * (1 - deep) + caveFogDensity * deep;
    if (fog.color.distanceTo(fogColor) > 1e-3) fog.color.setFrom(fogColor);
    if (_differs(fog.density, fogDensity, 1e-6)) fog.density = fogDensity;
    final fogStart = caveFogStart * deep;
    if (_differs(fog.start, fogStart)) fog.start = fogStart;
    // Hacia el sol la neblina se enciende (aire dorado de contraluz).
    // A la sombra de un titán, sin el color del cielo en la neblina: el
    // cielo de esa dirección es el sol (tapado), y dejaba una mancha de
    // luz en el medio del cuerpo (`colosales.md` §12.3).
    final sky = 0.25 *
        open *
        (1 - (titanHazeStage >= 5 ? titanShade : 0.0));
    if (_differs(fog.skyColorInfluence, sky)) fog.skyColorInfluence = sky;
    // Más fuerte (0,28 → 0,34) y más ancho (exponente 8 → 3: a 60° del sol
    // todavía un 12 %): el aire dorado abarca medio cielo hacia el sol
    // (`iluminacion.md` §3).
    // A la sombra de un titán del cielo, el aire de delante no recibe sol:
    // sin brillo (si no, el cuerpo se lavaba de gris a contraluz;
    // `colosales.md` §12.3).
    final scatter = (0.34 + 0.3 * golden) *
        open *
        (1 - 0.8 * gloom) *
        thin *
        (1 - (titanHazeStage >= 1 ? titanShade : 0.0));
    if (_differs(fog.sunInScatter, scatter)) fog.sunInScatter = scatter;
    if (fog.sunInScatterExponent != sunScatterExponent) {
      fog.sunInScatterExponent = sunScatterExponent;
    }
  }

  /// Ancho del brillo del sol en la neblina (`pow(cos, e)`; el motor trae
  /// 8, `iluminacion.md` §3).
  static const sunScatterExponent = 3.0;

  /// `--neblina-plana`: la neblina pareja de antes (comparar en fotos).
  static bool flatHaze = false;

  /// Cuánto de la neblina del aire queda este cuadro ([AirHaze]).
  double _airThin() {
    if (flatHaze || _config == null) return 1;
    final eye = _followCamera.eye;
    final r = eye.length;
    if (r < 1) return 1;
    final up = eye / r;
    final world = _physics.world;
    final ground = math.max(world.surfaceRadius(up), world.seaRadius);
    final view = _followCamera.view;
    final elevation = math.asin(view.dot(up).clamp(-1.0, 1.0));
    return AirHaze.factor(r - ground, elevation, _followCamera.fovY);
  }

  static bool _differs(double a, double b, [double eps = 1e-3]) =>
      (a - b).abs() > eps;

  static double _smooth01(double x) {
    final t = x.clamp(0.0, 1.0);
    return t * t * (3 - 2 * t);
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

    _followCamera = FollowCamera(world: _world, far: 4000)
      // El caparazón de un titán tapa (`colosales.md` §9.1).
      ..solidAt = ((p) => _world.cameraSolid(p))
      // Bajo tierra la frena la cueva, no el suelo de afuera.
      ..buried = () => cameraBuried?.call() ?? false;
    scene.add(_followCamera.node);
  }
}
