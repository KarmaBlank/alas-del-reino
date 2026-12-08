import 'dart:math' as math;

import 'package:vector_math/vector_math.dart';

import 'weather_field.dart';

/// Un clima forzado (para probar o para un evento): desde [from] hasta
/// [until] (tiempo del mundo) la intensidad es [intensity] en todo el
/// planeta. Entra y sale con un fundido de [WeatherState.fade] segundos.
class WeatherOverride {
  const WeatherOverride({
    required this.intensity,
    required this.from,
    required this.until,
    this.temperature,
  });

  final double intensity;
  final double from, until;

  /// Temperatura forzada a nivel del mar (−1..1), o null: la de la región.
  /// Con frío, lo que cae es nieve (`clima.md` §10.8).
  final double? temperature;

  Map<String, Object?> toJson() => {
    'intensity': intensity,
    'from': from,
    'until': until,
    if (temperature != null) 'temperature': temperature,
  };

  static WeatherOverride? fromJson(Object? json) {
    if (json is! Map) return null;
    final i = json['intensity'], f = json['from'], u = json['until'];
    if (i is! num || f is! num || u is! num) return null;
    final c = json['temperature'];
    return WeatherOverride(
      intensity: i.toDouble(),
      from: f.toDouble(),
      until: u.toDouble(),
      temperature: c is num ? c.toDouble() : null,
    );
  }
}

/// Todo el estado del clima que hay que compartir en coop (`coop.md`):
/// la semilla (la misma del planeta) y, si hay, el clima forzado. El resto
/// sale de la semilla y del reloj del mundo, que ya viajan.
class WeatherState {
  WeatherState({required this.seed, this.override});

  final int seed;
  WeatherOverride? override;

  /// Segundos del fundido al entrar o salir de un clima forzado.
  static const fade = 20.0;

  /// Intensidades con nombre (para `WL_CLIMA` y las pruebas).
  static const named = {
    'despejado': 0.0,
    'nublado': 0.35,
    'lluvia': 0.6,
    'tormenta': 0.95,
  };

  /// Climas con frío (`WL_CLIMA`, `clima.md` §10.8): intensidad con
  /// [coldTemperature], así nieva hasta en la playa.
  static const snowy = {'nevada': 0.62, 'ventisca': 0.95};
  static const coldTemperature = -0.5;

  /// Fuerza [intensity] desde [now] durante [seconds] (con [temperature],
  /// también el frío).
  void force(
    double intensity,
    double now, {
    double seconds = 1e9,
    double? temperature,
  }) => override = WeatherOverride(
    intensity: intensity,
    from: now,
    until: now + seconds,
    temperature: temperature,
  );

  /// El clima en [p] al tiempo [t], con el forzado mezclado encima.
  WeatherSample sample(
    WeatherField field,
    Vector3 p,
    double t, {
    double altitude = 0,
  }) {
    final base = field.sample(p, t, altitude: altitude);
    final o = override;
    if (o == null) return base;
    final w = _weight(o, t);
    if (w <= 0) return base;
    final c = field.region.climateAt(p);
    final temp = o.temperature ?? c.temperature;
    // El mojado del forzado también se acumula: lo que llovió forzado
    // moja el suelo igual.
    var wet = base.wetness;
    final r = WeatherField.rainOf(o.intensity);
    if (r > 0) {
      final since = (t - o.from).clamp(0.0, double.infinity);
      final after = (t - o.until).clamp(0.0, double.infinity);
      // Se moja en ~1 min de lluvia y se seca con el tiempo de siempre.
      final soaked = r * (since / 60).clamp(0.0, 1.0);
      wet = math.max(wet, soaked * _decay(after));
    }
    // La nieve forzada se junta igual: cubre en [WeatherField.snowBuild]
    // de nevada plena y se derrite con el tiempo de siempre.
    var snow = base.snowCover;
    if (r > 0) {
      final since = (t - o.from).clamp(0.0, double.infinity);
      final after = (t - o.until).clamp(0.0, double.infinity);
      final fell = r * (since - after) / WeatherField.snowBuild;
      final melt = after <= 0 ? 1.0 : math.exp(-after / WeatherField.meltTime);
      snow = math.max(snow, fell.clamp(0.0, 1.0) * melt);
    }
    final forced = WeatherField.fromIntensity(
      o.intensity,
      temperature: temp - altitude * WeatherField.lapse,
      wetness: wet,
      snowCover: snow,
      snowLine: WeatherField.snowLineFor(temp),
    );
    return base.lerp(forced, w);
  }

  /// Solo la intensidad (0..1) en [p] al tiempo [t], con el forzado
  /// encima: lo barato, para los rayos.
  double intensityAt(WeatherField field, Vector3 p, double t) {
    final base = field.intensityAt(
      p,
      t,
      humidity: field.region.climateAt(p).humidity,
    );
    final o = override;
    if (o == null) return base;
    final w = _weight(o, t);
    return base + (o.intensity - base) * w;
  }

  static double _decay(double age) =>
      age <= 0 ? 1 : math.exp(-age / WeatherField.dryTime);

  static double _weight(WeatherOverride o, double t) {
    if (t < o.from || t > o.until + fade) return 0;
    final enter = ((t - o.from) / fade).clamp(0.0, 1.0);
    final leave = 1 - ((t - o.until) / fade).clamp(0.0, 1.0);
    return math.min(enter, leave);
  }

  Map<String, Object?> toJson() => {
    'seed': seed,
    if (override != null) 'override': override!.toJson(),
  };

  static WeatherState fromJson(Map<String, Object?> json) => WeatherState(
    seed: (json['seed'] as num?)?.toInt() ?? 0,
    override: WeatherOverride.fromJson(json['override']),
  );
}
