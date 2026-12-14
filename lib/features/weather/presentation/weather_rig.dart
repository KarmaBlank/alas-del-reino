import 'dart:io';
import 'dart:math' as math;

import 'package:flutter_scene/scene.dart';
import 'package:vector_math/vector_math.dart' as vm;

import '../../planet/domain/terrain_sampler.dart';
import '../../sky/domain/cloud_field.dart';
import '../data/planet_weather_region.dart';
import '../domain/lightning.dart';
import '../domain/snow_ground.dart';
import '../domain/snow_trails.dart';
import '../domain/storm_gust.dart';
import '../domain/weather_field.dart';
import '../domain/weather_state.dart';
import '../domain/weather_tracker.dart';
import '../domain/wind_field.dart';
import 'lightning_renderer.dart';
import 'rain_renderer.dart';
import 'shelter_uniforms.dart';
import 'snow_uniforms.dart';
import 'wind_uniforms.dart';

/// Algo que pisa la nieve (`clima.md` §10.8): [id] estable, medio ancho de
/// la huella [width] (u) y si va apoyado en el suelo ([grounded]).
typedef SnowWalker = ({
  Object id,
  vm.Vector3 position,
  double width,
  bool grounded,
});

/// El clima en la escena (`clima.md` §10): mide el clima donde está la
/// cámara y lo reparte a nubes, luz, lluvia, rayos, mar y suelo. El juego
/// lo llama una vez por cuadro; lo pesado (las partículas, los charcos)
/// vive en la GPU.
class WeatherRig {
  WeatherRig({
    required this.sampler,
    required this.seed,
    required this.baseClouds,
  }) : field = WeatherField(seed: seed, region: PlanetWeatherRegion(sampler)),
       state = WeatherState(seed: seed) {
    tracker = WeatherTracker(field, state);
    lightning = LightningSchedule(
      LightningField((p, t) => state.intensityAt(field, p, t)),
      baseClouds.seaRadius,
    );
  }

  /// El clima con sus piezas de dibujo ya cargadas (lluvia).
  static Future<WeatherRig> create({
    required TerrainSampler sampler,
    required int seed,
    required CloudField baseClouds,
  }) async {
    final rig = WeatherRig(
      sampler: sampler,
      seed: seed,
      baseClouds: baseClouds,
    );
    rig._rain = await RainRenderer.create();
    rig._bolt = await LightningRenderer.create();
    return rig;
  }

  RainRenderer? _rain;
  LightningRenderer? _bolt;

  /// La semilla del mundo (el viento sale de ella, `clima.md` §11).
  final int seed;

  /// El viento donde está la cámara ahora (`clima.md` §11): rumbo, fondo
  /// del clima de ahí y la ráfaga que pasa. **El sonido lee esto**
  /// (`wind.gust` 0..1, `wind.strength` 0..1), no inventa ráfagas.
  WindSample wind = WindSample.calm;

  /// Las ráfagas cercanas para el pasto y los árboles (§11.3).
  final WindUniforms windUniforms = WindUniforms();

  /// Fuerza de fondo fija (`WL_VIENTO` o `--foto-rafaga`); null: la del
  /// clima del lugar.
  double? windBaseOverride;

  /// `WL_VIENTO`: `calma`, `brisa`, `ventoso`, `tormenta` o un número.
  static const windNamed = {
    'calma': 0.0,
    'brisa': 0.3,
    'ventoso': 0.65,
    'tormenta': 1.0,
  };

  /// La ráfaga (0..1) en [p] al tiempo [time], con el fondo de donde
  /// está la cámara (para los hilos de viento y lo que pase cerca).
  double windGustAt(vm.Vector3 p, double time) =>
      WindField.gustAt(p, time, wind.base, seed: seed);

  /// El planeta (para la nieve de siempre de las cimas).
  final TerrainSampler sampler;

  /// Huellas en la nieve cerca de la cámara (`clima.md` §10.8).
  final SnowTrails trails = SnowTrails();

  /// `WL_SIN_TECHOS=1`: sin el mapa de techos (para comparar en las
  /// fotos, §10.11).
  static final bool _noRoofs = Platform.environment['WL_SIN_TECHOS'] == '1';

  /// El mapa de techos de la lluvia (§10.11) para `rain.fmat` y
  /// `terrain.fmat`.
  final ShelterUniforms shelterUniforms = ShelterUniforms();

  /// Los uniformes de nieve y huellas para `terrain.fmat`.
  final SnowUniforms snowUniforms = SnowUniforms();

  /// Nieve de siempre bajo cada caminante: (dónde se midió, cuánta).
  final Map<Object, (vm.Vector3, double)> _oldSnow = {};

  /// Los rayos que ve este jugador (deterministas, `clima.md` §10.4).
  late final LightningSchedule lightning;
  final StormHazard _hazard = StormHazard();
  double? _prevTime;
  final math.Random _rnd = math.Random();

  /// Un rayo le pegó al jugador (vuela sobre las nubes en plena
  /// tormenta, tras dos avisos): el juego le quita [damage] de vida.
  void Function(double damage)? onHurt;

  /// Cuánto alumbran ahora los rayos (0..1): el juego aclara las nubes y
  /// la luz del cielo con esto.
  double flash = 0;

  /// Los truenos que llegaron desde la última vez (para el audio; los
  /// olvida al leerlos).
  List<ThunderCue> takeThunder() => lightning.takeThunder();

  /// Nodos para precompilar en la pantalla de carga (`warmUpExtras`): el
  /// motor salta lo oculto, y la lluvia empieza oculta. Son copias que
  /// ninguna escena tiene.
  late final List<Node> warmUpNodes = [
    if (_rain != null) Node(name: 'rain-warm-up', mesh: _rain!.root.mesh),
    if (_bolt != null) Node(name: 'lightning-warm-up', mesh: _bolt!.root.mesh),
  ];

  final WeatherField field;
  final WeatherState state;
  late final WeatherTracker tracker;

  /// La capa de nubes de cielo limpio (la de `clouds.md`).
  final CloudField baseClouds;

  /// Cuánto baja la base de las nubes con [WeatherSample.cloudLower] = 1
  /// (u): de 50 a 32 sobre el mar, nubes de tormenta bajas y altas.
  static const lowerBy = 18.0;

  /// El clima de ahora donde está la cámara (suavizado).
  WeatherSample get now => tracker.current;

  /// Si `WL_CLIMA` fuerza un clima (`despejado`, `nublado`, `lluvia`,
  /// `tormenta` o un número 0..1), lo aplica desde [time].
  void applyEnvironment(double time) {
    final wv = Platform.environment['WL_VIENTO']?.trim().toLowerCase();
    if (wv != null && wv.isNotEmpty) {
      windBaseOverride = windNamed[wv] ?? double.tryParse(wv);
    }
    final v = Platform.environment['WL_CLIMA'];
    if (v == null || v.isEmpty) return;
    final name = v.trim().toLowerCase();
    // Con frío (§10.8): `nevada` y `ventisca` (nieve con tormenta).
    final cold = WeatherState.snowy[name];
    if (cold != null) {
      force(cold, time, temperature: WeatherState.coldTemperature);
      return;
    }
    final i = WeatherState.named[name] ?? double.tryParse(v);
    if (i == null) return;
    force(i, time);
  }

  /// Fuerza la intensidad [intensity] (0..1) desde [time] por [seconds]
  /// (con [temperature], también el frío a nivel del mar).
  void force(
    double intensity,
    double time, {
    double seconds = 1e9,
    double? temperature,
  }) {
    state.force(
      intensity.clamp(0.0, 1.0),
      time,
      seconds: seconds,
      temperature: temperature,
    );
  }

  /// Avanza el clima: la cámara en [camera] y el reloj del mundo en
  /// [time]. [light] es la luz del cielo que reciben las gotas;
  /// [underwater] apaga la lluvia; [roofAt] da el techo de cada columna
  /// (§10.11: bajo él no caen gotas ni salpica el suelo).
  WeatherSample update(
    double dt,
    vm.Vector3 camera,
    double time, {
    vm.Vector3? light,
    bool underwater = false,
    double? Function(vm.Vector3 dir)? roofAt,
  }) {
    final altitude = camera.length - baseClouds.seaRadius;
    final w = tracker.update(dt, camera, time, altitude: altitude);
    final fixed = windBaseOverride;
    wind = fixed == null
        ? WindField.sample(w, camera, time, seed: seed)
        : WindSample(
            direction: WindField.direction,
            base: fixed,
            gust: WindField.gustAt(camera, time, fixed, seed: seed),
          );
    windUniforms.pack(camera, time, wind.base, seed: seed);
    final hidden = underwater ||
        altitude > baseClouds.bottom - lowerBy * w.cloudLower + 25;
    // El mapa de techos solo mientras cae algo (§10.11).
    if (!hidden && math.max(w.rain, w.snow) > 0.01 && !_noRoofs) {
      shelterUniforms.update(camera, roofAt);
    }
    _rain?.update(
      shelter: _noRoofs ? null : shelterUniforms,
      dt: dt,
      time: time,
      camera: camera,
      rain: w.rain,
      snow: w.snow,
      // Con la ráfaga, la lluvia y la nieve se inclinan más.
      wind: math.max(w.wind, wind.strength),
      color: (light ?? _grey) * 0.9 + _grey * 0.15,
      // Muy por encima de la base de las nubes ya no llueve (la lluvia
      // cae desde ahí).
      hidden: hidden,
    );
    _updateLightning(dt, camera, time, altitude, w);
    return w;
  }

  /// Rayos: los de la agenda (iguales para todos) y los avisos y el golpe
  /// de este jugador si vuela sobre las nubes en plena tormenta.
  void _updateLightning(
    double dt,
    vm.Vector3 camera,
    double time,
    double altitude,
    WeatherSample w,
  ) {
    var prev = _prevTime ?? time;
    // Si el reloj saltó (cambio de hora), se empieza de nuevo.
    if (time < prev || time - prev > 5) prev = time;
    _prevTime = time;
    final sea = baseClouds.seaRadius;
    final base = baseClouds.bottom - lowerBy * w.cloudLower;
    final started = lightning.update(camera, prev, time);
    if (started.isNotEmpty) {
      _bolt?.show(started.last, sea, base + 20, camera);
    }
    final event = _hazard.step(
      dt,
      altitude: altitude,
      cloudBase: base,
      storm: w.storm,
    );
    if (event != StormEvent.none) {
      final hit = event == StormEvent.hit;
      final up = camera.normalized();
      // El aviso cae cerca (30–60 u, de costado); el golpe, encima.
      var side = vm.Vector3(
        _rnd.nextDouble() - 0.5,
        _rnd.nextDouble() - 0.5,
        _rnd.nextDouble() - 0.5,
      );
      side = (side - up * side.dot(up))..normalize();
      final at = hit ? camera : camera + side * (30 + 30 * _rnd.nextDouble());
      final s = LightningStrike(
        ground: at.normalized() * sea,
        time: time,
        seed: _rnd.nextInt(1 << 30),
        warning: true,
      );
      lightning.addLocal(s);
      _bolt?.show(s, sea, math.max(base + 20, altitude + 30), camera);
      if (hit) onHurt?.call(StormHazard.damage);
    }
    _bolt?.update(time);
    flash = lightning.flash(camera, time);
  }

  static final _grey = vm.Vector3(0.55, 0.58, 0.62);

  /// Qué tan honda es la nieve bajo [id] en [p] (0..1, §10.8): la fresca
  /// del clima de ahora o la de siempre de las cimas (del color del
  /// terreno, que se vuelve a mirar cada 0,5 u).
  double snowDepthAt(Object id, vm.Vector3 p) {
    final sea = baseClouds.seaRadius;
    final hit = _oldSnow[id];
    double old;
    if (hit != null && (hit.$1 - p).length < 0.5) {
      old = hit.$2;
    } else {
      final d = p.normalized();
      final c = sampler.sample(d.x, d.y, d.z).color;
      old = SnowGround.oldFromColor(c.r, c.g, c.b);
      if (_oldSnow.length > 64) _oldSnow.clear();
      _oldSnow[id] = (p.clone(), old);
    }
    return SnowGround.depth(now, p.length - sea, old: old);
  }

  /// La ráfaga de tormenta en [p] ahora (u/s, §10.9).
  vm.Vector3 gustAt(vm.Vector3 p, double time) =>
      StormGust.at(time, p.normalized(), CloudField.wind, now.storm);

  /// Aleteos por segundo que cuesta volar con esta tormenta (§10.9).
  double get flightDrain =>
      StormGust.drain *
      ((now.storm - StormGust.from) / (StormGust.full - StormGust.from)).clamp(
        0.0,
        1.0,
      );

  /// Huellas y nieve en el suelo (§10.8): cada cosa en [walkers] que pisa
  /// nieve deja su tramo; arma los uniformes del terreno con el origen del
  /// moteado [origin] (ver `setTerrainLook`).
  void updateGround({
    required double time,
    required vm.Vector3 camera,
    required vm.Vector3 origin,
    required Iterable<SnowWalker> walkers,
  }) {
    final w = now;
    for (final k in walkers) {
      final snowy = k.grounded && snowDepthAt(k.id, k.position) > 0.05;
      trails.step(
        k.id,
        k.position,
        width: k.width,
        touching: snowy,
        time: time,
      );
    }
    trails.prune(time, camera, snowing: w.snow);
    snowUniforms.pack(
      cover: w.snowCover,
      line: w.snowLine,
      sea: baseClouds.seaRadius,
      falling: w.snow,
      trails: trails,
      time: time,
      origin: origin,
    );
  }

  CloudField? _lastClouds;

  /// La capa de nubes para el clima de ahora, o null si casi no cambió
  /// desde la última (así los materiales se tocan solo cada tanto).
  /// Cobertura fija de la capa baja (null: la del clima). Solo para fotos
  /// que piden el cielo despejado (`fauna_por_planeta.md` §7.1).
  static double? photoCoverage;

  CloudField? cloudsChanged() {
    final w = now;
    final coverage = photoCoverage ?? w.cloudCover;
    final bottom = baseClouds.bottom - lowerBy * w.cloudLower;
    final last = _lastClouds;
    if (last != null &&
        (last.coverage - coverage).abs() < 0.002 &&
        (last.bottom - bottom).abs() < 0.2) {
      return null;
    }
    return _lastClouds = baseClouds.copyWith(
      coverage: coverage,
      bottom: bottom,
    );
  }

  /// Cuánto se oscurece la luz que reciben las nubes (1 nada): las de
  /// tormenta son grises oscuras por debajo.
  double get cloudLight => 1 - 0.55 * now.storm - 0.15 * now.gloom;

  /// Cuánto queda de los rayos de sol entre nubes.
  double get shaftScale => 1 - 0.95 * now.gloom;

  /// Lo agrega a la escena.
  void addTo(Scene scene) {
    final rain = _rain;
    if (rain != null) scene.add(rain.root);
    final bolt = _bolt;
    if (bolt != null) scene.add(bolt.root);
  }

  /// Lo saca de la escena.
  void removeFrom(Scene scene) {
    final rain = _rain;
    if (rain != null) scene.remove(rain.root);
    final bolt = _bolt;
    if (bolt != null) scene.remove(bolt.root);
  }
}
