import 'dart:io';
import 'dart:math' as math;

import 'package:flutter_scene/scene.dart';
import 'package:vector_math/vector_math.dart' as vm;

import '../../planet/domain/terrain_sampler.dart';
import '../../sky/domain/cloud_field.dart';
import '../data/planet_weather_region.dart';
import '../domain/lightning.dart';
import '../domain/weather_field.dart';
import '../domain/weather_state.dart';
import '../domain/weather_tracker.dart';
import 'lightning_renderer.dart';
import 'rain_renderer.dart';

/// El clima en la escena (`clima.md` §10): mide el clima donde está la
/// cámara y lo reparte a nubes, luz, lluvia, rayos, mar y suelo. El juego
/// lo llama una vez por cuadro; lo pesado (las partículas, los charcos)
/// vive en la GPU.
class WeatherRig {
  WeatherRig({
    required TerrainSampler sampler,
    required int seed,
    required this.baseClouds,
  })  : field = WeatherField(seed: seed, region: PlanetWeatherRegion(sampler)),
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
    final rig =
        WeatherRig(sampler: sampler, seed: seed, baseClouds: baseClouds);
    rig._rain = await RainRenderer.create();
    rig._bolt = await LightningRenderer.create();
    return rig;
  }

  RainRenderer? _rain;
  LightningRenderer? _bolt;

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
    if (_rain != null)
      Node(name: 'rain-warm-up', mesh: _rain!.root.mesh),
    if (_bolt != null)
      Node(name: 'lightning-warm-up', mesh: _bolt!.root.mesh),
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
    final v = Platform.environment['WL_CLIMA'];
    if (v == null || v.isEmpty) return;
    final i = WeatherState.named[v.trim().toLowerCase()] ?? double.tryParse(v);
    if (i == null) return;
    force(i, time);
  }

  /// Fuerza la intensidad [intensity] (0..1) desde [time] por [seconds].
  void force(double intensity, double time, {double seconds = 1e9}) {
    state.force(intensity.clamp(0.0, 1.0), time, seconds: seconds);
  }

  /// Avanza el clima: la cámara en [camera] y el reloj del mundo en
  /// [time]. [light] es la luz del cielo que reciben las gotas;
  /// [underwater] apaga la lluvia.
  WeatherSample update(double dt, vm.Vector3 camera, double time,
      {vm.Vector3? light, bool underwater = false}) {
    final altitude = camera.length - baseClouds.seaRadius;
    final w = tracker.update(dt, camera, time, altitude: altitude);
    _rain?.update(
      dt: dt,
      time: time,
      camera: camera,
      rain: w.rain,
      snow: w.snow,
      wind: w.wind,
      color: (light ?? _grey) * 0.9 + _grey * 0.15,
      // Muy por encima de la base de las nubes ya no llueve (la lluvia
      // cae desde ahí).
      hidden: underwater ||
          altitude > baseClouds.bottom - lowerBy * w.cloudLower + 25,
    );
    _updateLightning(dt, camera, time, altitude, w);
    return w;
  }

  /// Rayos: los de la agenda (iguales para todos) y los avisos y el golpe
  /// de este jugador si vuela sobre las nubes en plena tormenta.
  void _updateLightning(double dt, vm.Vector3 camera, double time,
      double altitude, WeatherSample w) {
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
    final event = _hazard.step(dt,
        altitude: altitude, cloudBase: base, storm: w.storm);
    if (event != StormEvent.none) {
      final hit = event == StormEvent.hit;
      final up = camera.normalized();
      // El aviso cae cerca (30–60 u, de costado); el golpe, encima.
      var side = vm.Vector3(_rnd.nextDouble() - 0.5, _rnd.nextDouble() - 0.5,
          _rnd.nextDouble() - 0.5);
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

  CloudField? _lastClouds;

  /// La capa de nubes para el clima de ahora, o null si casi no cambió
  /// desde la última (así los materiales se tocan solo cada tanto).
  CloudField? cloudsChanged() {
    final w = now;
    final coverage = w.cloudCover;
    final bottom = baseClouds.bottom - lowerBy * w.cloudLower;
    final last = _lastClouds;
    if (last != null &&
        (last.coverage - coverage).abs() < 0.002 &&
        (last.bottom - bottom).abs() < 0.2) {
      return null;
    }
    return _lastClouds =
        baseClouds.copyWith(coverage: coverage, bottom: bottom);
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
