import 'dart:math' as math;

import 'package:vector_math/vector_math.dart';

import '../../sky/domain/cloud_field.dart';

/// La etapa del clima de una celda (`clima.md` §2).
enum WeatherStage { clear, cloudy, rain, storm }

/// Humedad y temperatura de una región (lo que el planeta le dice al
/// clima). Dart puro: el planeta lo implementa con un adaptador
/// (`weather/data/planet_weather_region.dart`), igual que `FlightWorld`.
abstract interface class WeatherRegion {
  /// Humedad del lugar de 0 (desierto) a 1 (mar, selva) y temperatura de
  /// −1 (helado) a 1 (tórrido), en [p] (coordenadas del mundo).
  ({double humidity, double temperature}) climateAt(Vector3 p);
}

/// Región pareja (para pruebas y para el mar sin planeta).
class UniformWeatherRegion implements WeatherRegion {
  const UniformWeatherRegion({this.humidity = 0.6, this.temperature = 0.4});
  final double humidity, temperature;
  @override
  ({double humidity, double temperature}) climateAt(Vector3 p) =>
      (humidity: humidity, temperature: temperature);
}

/// El clima en un lugar y un momento: todos los parámetros que mueve
/// (`clima.md` §2), de 0 a 1.
class WeatherSample {
  const WeatherSample({
    required this.intensity,
    required this.cloudCover,
    required this.cloudLower,
    required this.rain,
    required this.snow,
    required this.storm,
    required this.wind,
    required this.waves,
    required this.gloom,
    required this.wetness,
    this.snowCover = 0,
    this.snowLine = WeatherField.noSnowLine,
  });

  /// Despejado (el cielo de siempre, sin nada).
  static const clear = WeatherSample(
    intensity: 0,
    cloudCover: WeatherField.clearCover,
    cloudLower: 0,
    rain: 0,
    snow: 0,
    storm: 0,
    wind: 0,
    waves: 0,
    gloom: 0,
    wetness: 0,
  );

  /// Qué tan cargada está la celda: 0 despejado … 1 tormenta plena.
  final double intensity;

  /// Cobertura de nubes (lo que va en `CloudField.coverage`).
  final double cloudCover;

  /// Cuánto baja la base de las nubes (0 la de siempre, 1 la más baja).
  final double cloudLower;

  /// Lluvia y nieve que caen (0..1). Nunca las dos a la vez enteras: lo
  /// decide el frío.
  final double rain, snow;

  /// Tormenta: rayos, ráfagas, nubes oscuras.
  final double storm;

  /// Viento extra (0 el de siempre, 1 ráfagas de tormenta).
  final double wind;

  /// Oleaje extra del mar (0 calma de hoy, 1 olas de tormenta).
  final double waves;

  /// Luz más gris (0 sol limpio, 1 cielo de tormenta).
  final double gloom;

  /// Suelo mojado y charcos: sube al llover y baja despacio al parar.
  final double wetness;

  /// Nieve fresca en el suelo (`clima.md` §10.8), 0..1: sube mientras
  /// cae algo del cielo y se derrite despacio al parar. Solo se ve donde
  /// hace frío, por encima de [snowLine].
  final double snowCover;

  /// Desde qué altura sobre el mar (u) lo que cae es nieve, con la
  /// temperatura de esta región (enfría 0,013/3 por unidad de altura).
  final double snowLine;

  /// Lo que cae del cielo, sea agua o nieve.
  double get precipitation => math.max(rain, snow);

  WeatherStage get stage => WeatherField.stageOf(intensity);

  /// Mezcla con [o] (0 = este, 1 = [o]).
  WeatherSample lerp(WeatherSample o, double t) {
    double m(double a, double b) => a + (b - a) * t;
    return WeatherSample(
      intensity: m(intensity, o.intensity),
      cloudCover: m(cloudCover, o.cloudCover),
      cloudLower: m(cloudLower, o.cloudLower),
      rain: m(rain, o.rain),
      snow: m(snow, o.snow),
      storm: m(storm, o.storm),
      wind: m(wind, o.wind),
      waves: m(waves, o.waves),
      gloom: m(gloom, o.gloom),
      wetness: m(wetness, o.wetness),
      snowCover: m(snowCover, o.snowCover),
      snowLine: m(snowLine, o.snowLine),
    );
  }

  @override
  String toString() =>
      'WeatherSample(${stage.name} i=${intensity.toStringAsFixed(2)} '
      'nubes=${cloudCover.toStringAsFixed(2)} lluvia=${rain.toStringAsFixed(2)} '
      'tormenta=${storm.toStringAsFixed(2)} mojado=${wetness.toStringAsFixed(2)})';
}

/// El clima del planeta (`clima.md` §2): una función pura de
/// **(semilla, tiempo, lugar)**. En coop todos ven el mismo cielo sin mandar
/// nada por la red (solo la semilla y el reloj, que ya se comparten).
///
/// El mundo se parte en **celdas** de [cellSize] (~2 km) que el viento
/// arrastra. Cada celda vive ciclos de [minPeriod]–[maxPeriod] segundos:
/// despejado → nublado → lluvia → tormenta → despejado. Cuánto llega a
/// cargarse en cada ciclo lo deciden el azar de la semilla y la humedad de
/// la región (el mar y la selva llegan a tormenta, el desierto apenas se
/// nubla). Entre celdas se interpola: no hay bordes.
class WeatherField {
  WeatherField({
    required this.seed,
    this.region = const UniformWeatherRegion(),
    this.cellSize = 2000,
    this.minPeriod = 22 * 60,
    this.maxPeriod = 40 * 60,
    Vector3? drift,
  }) : drift = drift ?? CloudField.wind * 0.6;

  final int seed;
  final WeatherRegion region;

  /// Lado de una celda de clima, en unidades del mundo.
  final double cellSize;

  /// Cuánto dura el ciclo completo de una celda (cada celda el suyo).
  final double minPeriod, maxPeriod;

  /// Cuánto arrastra el viento las celdas (u/s): el mismo rumbo que las
  /// nubes, algo más lento (la humedad es una masa de aire grande).
  final Vector3 drift;

  /// La cobertura de nubes con cielo despejado: la de siempre
  /// (`clouds.md`), así un día limpio se ve como hasta ahora.
  static const clearCover = 0.45;

  /// Cobertura en plena tormenta.
  static const stormCover = 0.86;

  /// Umbrales de [intensity] entre etapas.
  static const cloudyFrom = 0.2, rainFrom = 0.45, stormFrom = 0.72;

  /// Cuánto tarda el suelo en secarse (s): a esta edad la lluvia ya solo
  /// deja un tercio del mojado.
  static const dryTime = 8 * 60.0;

  /// Muestras hacia atrás para el mojado y su separación (s). Cubren
  /// ~3 [dryTime]: lo que llovió antes ya no se nota.
  static const _wetSamples = 16;
  static const _wetStep = 90.0;

  /// Nieve (§10.8): minutos de nevada plena para cubrir del todo
  /// ([snowBuild], s) y cuánto tarda en derretirse ([meltTime], s: a esa
  /// edad queda un tercio). Se mira [_snowSamples] muestras hacia atrás
  /// (45 min, ~3 [meltTime]).
  static const snowBuild = 4 * 60.0;
  static const meltTime = 15 * 60.0;
  static const _snowSamples = 30;

  /// Cuánto enfría cada unidad de altura sobre el mar.
  static const lapse = 0.013 / 3;

  /// Temperatura bajo la cual lo que cae es nieve (la mitad de la
  /// transición de [fromIntensity]).
  static const snowTemperature = -0.05;

  /// [WeatherSample.snowLine] donde nunca nieva.
  static const noSnowLine = 1e5;

  /// Altura sobre el mar (u) desde la que nieva con temperatura [t] a
  /// nivel del mar.
  static double snowLineFor(double t) =>
      math.max(0.0, (t - snowTemperature) / lapse);

  /// Nieve fresca (0..1) con lo que cayó: cada muestra suma lo que cayó en
  /// su tramo y se derrite con la edad.
  static double snowFrom(double Function(double age) fallAt) {
    var cover = 0.0;
    for (var k = 0; k < _snowSamples; k++) {
      final age = k * _wetStep;
      final f = fallAt(age);
      if (f <= 0) continue;
      cover += f * (_wetStep / snowBuild) * math.exp(-age / meltTime);
    }
    return cover.clamp(0.0, 1.0);
  }

  static WeatherStage stageOf(double intensity) => intensity >= stormFrom
      ? WeatherStage.storm
      : intensity >= rainFrom
      ? WeatherStage.rain
      : intensity >= cloudyFrom
      ? WeatherStage.cloudy
      : WeatherStage.clear;

  /// El clima en [p] (coordenadas del mundo) al tiempo [t] del mundo.
  /// [altitude] (u sobre el mar) enfría: en la montaña alta, nieve.
  WeatherSample sample(Vector3 p, double t, {double altitude = 0}) {
    final c = region.climateAt(p);
    final i = intensityAt(p, t, humidity: c.humidity);
    // Lo que cayó en cada tramo hacia atrás (lo usan el mojado y la nieve).
    final falls = List<double>.filled(_snowSamples, 0);
    for (var k = 0; k < _snowSamples; k++) {
      final past = k == 0
          ? i
          : intensityAt(p, t - k * _wetStep, humidity: c.humidity);
      falls[k] = rainOf(past);
    }
    var wet = 0.0;
    for (var k = 0; k <= _wetSamples; k++) {
      final r = falls[k];
      if (r <= 0) continue;
      wet = math.max(wet, r * math.exp(-k * _wetStep / dryTime));
    }
    return fromIntensity(
      i,
      temperature: c.temperature - altitude * lapse,
      wetness: wet,
      snowCover: snowFrom((age) => falls[(age / _wetStep).round()]),
      snowLine: snowLineFor(c.temperature),
    );
  }

  /// Los parámetros (§2) para una [intensity] dada. [temperature] < 0
  /// convierte la lluvia en nieve.
  static WeatherSample fromIntensity(
    double intensity, {
    double temperature = 0.4,
    double wetness = 0,
    double snowCover = 0,
    double snowLine = noSnowLine,
  }) {
    final i = intensity.clamp(0.0, 1.0);
    final fall = rainOf(i);
    final cold = _smooth(0.05, -0.15, temperature);
    final storm = _smooth(stormFrom - 0.02, 0.9, i);
    return WeatherSample(
      intensity: i,
      cloudCover:
          clearCover +
          (stormCover - clearCover) * _smooth(cloudyFrom * 0.5, 0.9, i),
      cloudLower: _smooth(rainFrom - 0.1, 1.0, i),
      rain: fall * (1 - cold),
      snow: fall * cold,
      storm: storm,
      wind: _smooth(cloudyFrom, 1.0, i),
      waves: _smooth(cloudyFrom + 0.1, 1.0, i),
      gloom: _smooth(cloudyFrom * 0.8, 0.88, i),
      wetness: wetness.clamp(0.0, 1.0),
      snowCover: snowCover.clamp(0.0, 1.0),
      snowLine: snowLine,
    );
  }

  /// Cuánta lluvia hay con esa intensidad: empieza al pasar a lluvia y es
  /// plena en tormenta.
  static double rainOf(double intensity) =>
      _smooth(rainFrom - 0.03, stormFrom + 0.05, intensity);

  /// Qué tan cargado está el aire en [p] al tiempo [t] (0..1), con la
  /// humedad de la región [humidity]. Interpola las 8 esquinas de la celda
  /// (arrastrada por el viento): sin bordes entre celdas.
  double intensityAt(Vector3 p, double t, {double humidity = 0.6}) {
    final q = (p - drift * t) / cellSize;
    final ix = q.x.floorToDouble(), iy = q.y.floorToDouble();
    final iz = q.z.floorToDouble();
    var fx = q.x - ix, fy = q.y - iy, fz = q.z - iz;
    fx = fx * fx * (3 - 2 * fx);
    fy = fy * fy * (3 - 2 * fy);
    fz = fz * fz * (3 - 2 * fz);
    double c(int a, int b, int d) =>
        cellCharge(ix.toInt() + a, iy.toInt() + b, iz.toInt() + d, t);
    final x00 = _mix(c(0, 0, 0), c(1, 0, 0), fx);
    final x10 = _mix(c(0, 1, 0), c(1, 1, 0), fx);
    final x01 = _mix(c(0, 0, 1), c(1, 0, 1), fx);
    final x11 = _mix(c(0, 1, 1), c(1, 1, 1), fx);
    final charge = _mix(_mix(x00, x10, fy), _mix(x01, x11, fy), fz);
    // La humedad de la región sube o baja el techo: el desierto (0) no
    // pasa de nublado; el mar y la selva (≥ 0,8) llegan a tormenta.
    final ceiling = 0.22 + 0.78 * humidity.clamp(0.0, 1.0);
    // La interpolación entre esquinas aplana las jorobas: se devuelve el
    // contraste para que haya tormentas de verdad.
    return (charge * ceiling * 1.45).clamp(0.0, 1.0);
  }

  /// La carga de la celda (x, y, z) al tiempo [t], antes de la humedad de
  /// la región: una joroba por ciclo (sube, llega a su máximo, baja) con
  /// la mitad del ciclo despejado.
  double cellCharge(int x, int y, int z, double t) {
    final h0 = _hash(x, y, z, seed);
    final period = minPeriod + (maxPeriod - minPeriod) * h0;
    final u = t / period + _hash(x, y, z, seed + 7919);
    final n = u.floorToDouble();
    final phase = u - n;
    // Cuánto se carga en este ciclo: unos solo nublan, otros llueven y
    // algunos llegan a tormenta.
    final peak = 0.35 + 0.75 * _hash(x, y, z, seed * 31 + n.toInt());
    return peak.clamp(0.0, 1.0) * hump(phase);
  }

  /// La forma de un ciclo (fase 0..1): despejado hasta 0,4, sube hasta
  /// el máximo a 0,7 y baja hasta despejar a 0,95. Cada etapa dura
  /// minutos y los cambios son suaves.
  static double hump(double phase) {
    if (phase < 0.4 || phase > 0.95) return 0;
    if (phase < 0.7) return _smooth(0.4, 0.7, phase);
    return 1 - _smooth(0.7, 0.95, phase);
  }

  /// Hash entero → [0, 1), igual en cualquier máquina.
  static double _hash(int x, int y, int z, int s) {
    var h =
        (x * 374761393 + y * 668265263 + z * 2147483647 + s * 1274126177) &
        0xffffffff;
    h = ((h ^ (h >> 13)) * 1274126177) & 0xffffffff;
    h = (h ^ (h >> 16)) & 0xffffffff;
    return h / 4294967296.0;
  }

  static double _mix(double a, double b, double t) => a + (b - a) * t;

  static double _smooth(double e0, double e1, double x) {
    final t = ((x - e0) / (e1 - e0)).clamp(0.0, 1.0);
    return t * t * (3 - 2 * t);
  }
}
