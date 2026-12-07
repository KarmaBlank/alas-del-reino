/// Cuánto suena cada capa del ambiente según dónde estás (`audio.md`
/// §9.1). Dart puro: lo prueba `flutter test`.
library;

/// Lo que el ambiente mira del juego.
class AmbientContext {
  const AmbientContext({
    this.heightAboveGround = 0,
    this.speed = 0,
    this.daylight = 1,
    this.forest = false,
    this.cloud = 0,
  });

  /// Alto del viajero (o su ave) sobre el suelo, en u.
  final double heightAboveGround;

  /// Rapidez (u/s).
  final double speed;

  /// 0 noche cerrada, 1 pleno día.
  final double daylight;

  /// En bosque, bosque frío o pantano.
  final bool forest;

  /// Densidad de nube donde está la cámara (0..1).
  final double cloud;
}

/// Niveles buscados de las capas (0..1); el isolate los sigue con
/// fundidos (§9.2).
class AmbientLevels {
  const AmbientLevels({
    this.wind = 0,
    this.gust = 0,
    this.leaves = 0,
    this.muffle = 0,
  });

  /// Volumen del viento.
  final double wind;

  /// Hondura de las ráfagas.
  final double gust;

  /// Volumen del susurro de hojas.
  final double leaves;

  /// Cuánto apaga la nube (0 aire limpio, 1 dentro de una espesa).
  final double muffle;

  List<double> toList() => [wind, gust, leaves, muffle];

  static AmbientLevels fromList(List<Object?> v) {
    double at(int i) =>
        i < v.length && v[i] is num ? (v[i] as num).toDouble().clamp(0.0, 1.0) : 0;
    return AmbientLevels(wind: at(0), gust: at(1), leaves: at(2), muffle: at(3));
  }

  /// Ninguna capa cambió más que [eps].
  bool near(AmbientLevels o, [double eps = 0.01]) {
    final a = toList(), b = o.toList();
    for (var i = 0; i < a.length; i++) {
      if ((a[i] - b[i]).abs() > eps) return false;
    }
    return true;
  }

  @override
  String toString() => 'AmbientLevels(${toList().map((x) => x.toStringAsFixed(2)).join(', ')})';
}

/// Reglas del ambiente (`audio.md` §9.1).
abstract final class AmbientDirector {
  /// Alto desde el que el viento sopla pleno (u).
  static const fullHeight = 120.0;

  /// Rapidez con la que el viento sopla pleno (u/s).
  static const fullSpeed = 30.0;

  /// Hasta este alto se oyen las hojas (u).
  static const leavesBelow = 20.0;

  static double _clamp01(double x) => x < 0 ? 0 : (x > 1 ? 1 : x);

  static double _smooth(double a, double b, double x) {
    final t = _clamp01((x - a) / (b - a));
    return t * t * (3 - 2 * t);
  }

  static AmbientLevels levels(AmbientContext c) {
    final h = _clamp01(c.heightAboveGround / fullHeight);
    final s = _clamp01(c.speed / fullSpeed);
    // 1 de día, 0 de noche (con el anochecer suave).
    final day = _smooth(0.1, 0.35, c.daylight);
    final muffle = _clamp01(c.cloud);
    var wind = _clamp01(0.25 + 0.45 * h + 0.3 * s);
    // De noche, más quieto (§9.1); dentro de la nube, algo más bajo.
    wind *= (0.6 + 0.4 * day) * (1 - 0.3 * muffle);
    final gust = (0.35 + 0.65 * (h > s ? h : s)) * (0.5 + 0.5 * day);
    final leaves = c.forest
        ? 0.9 * day * (1 - _clamp01(c.heightAboveGround / leavesBelow))
        : 0.0;
    return AmbientLevels(
        wind: wind, gust: _clamp01(gust), leaves: leaves, muffle: muffle);
  }
}
