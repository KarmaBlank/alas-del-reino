/// Cuánto suena cada capa del ambiente según dónde estás (`audio.md`
/// §9.1). Dart puro: lo prueba `flutter test`.
library;

import 'dart:math' as math;

/// Lo que el ambiente mira del juego.
class AmbientContext {
  const AmbientContext({
    this.heightAboveGround = 0,
    this.speed = 0,
    this.daylight = 1,
    this.forest = false,
    this.cloud = 0,
    this.breeze = 0,
    this.windBase = 0,
    this.underwater = 0,
    this.water = 0,
    this.sea = 0,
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

  /// La brisa que pasa (0 calma, 1 cumbre; `Breeze.at`, §9.5).
  final double breeze;

  /// La fuerza del viento del clima en el lugar (0 calma, 1 tormenta).
  final double windBase;

  /// Cuánto está la cámara bajo el agua (0..1, con su fundido; `water.md`
  /// §6.2).
  final double underwater;

  /// Cuánta agua hay cerca (0 nada, 1 rodeado; `audio.md` §9.6): la
  /// fracción de puntos con agua a 2, 5 y 10 u, los cercanos pesan más.
  final double water;

  /// Cuánto es mar abierto el agua de al lado (0 lago o río, 1 mar con
  /// marejada; `TerrainSampler.swell`).
  final double sea;
}

/// Niveles buscados de las capas (0..1); el isolate los sigue con
/// fundidos (§9.2).
class AmbientLevels {
  const AmbientLevels({
    this.wind = 0,
    this.gust = 0,
    this.leaves = 0,
    this.muffle = 0,
    this.water = 0,
    this.surf = 0,
  });

  /// Volumen del viento.
  final double wind;

  /// Hondura de las ráfagas.
  final double gust;

  /// Volumen del susurro de hojas.
  final double leaves;

  /// Cuánto apaga la nube (0 aire limpio, 1 dentro de una espesa).
  final double muffle;

  /// Volumen del agua que lame la orilla (§9.6).
  final double water;

  /// Cómo suena esa agua: 0 lago (golpecitos cortos), 1 mar (olas largas
  /// que van y vienen).
  final double surf;

  List<double> toList() => [wind, gust, leaves, muffle, water, surf];

  static AmbientLevels fromList(List<Object?> v) {
    double at(int i) =>
        i < v.length && v[i] is num ? (v[i] as num).toDouble().clamp(0.0, 1.0) : 0;
    return AmbientLevels(
        wind: at(0),
        gust: at(1),
        leaves: at(2),
        muffle: at(3),
        water: at(4),
        surf: at(5));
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

  /// El aire que queda en calma: casi nada (§9.5).
  static const calm = 0.04;

  static AmbientLevels levels(AmbientContext c) {
    final h = _clamp01(c.heightAboveGround / fullHeight);
    final s = _clamp01(c.speed / fullSpeed);
    final b = _clamp01(c.breeze);
    final base = _clamp01(c.windBase);
    // 1 de día, 0 de noche (con el anochecer suave).
    final day = _smooth(0.1, 0.35, c.daylight);
    // Bajo el agua, todo apagado como en la nube más espesa (§9.1).
    final under = _clamp01(c.underwater);
    final muffle = _clamp01(c.cloud > under ? c.cloud : under);
    // En calma, casi silencio; el viento llega con la brisa (más en lo
    // alto) y con la rapidez (al cuadrado: caminar no sopla, volar sí).
    // Con tormenta, un fondo más presente y ráfagas más fuertes, pero
    // siempre sutil.
    var wind = _clamp01(
        calm + 0.2 * base + b * (0.4 + 0.3 * h + 0.2 * base) + 0.8 * s * s);
    // De noche, más quieto (§9.1); dentro de la nube, algo más bajo.
    wind *= (0.6 + 0.4 * day) * (1 - 0.3 * muffle) * (1 - 0.6 * under);
    final gust =
        (0.2 + 0.5 * b + 0.2 * base + 0.3 * (h > s ? h : s)) *
            (0.5 + 0.5 * day);
    final leaves = c.forest && under < 1
        ? 0.9 *
            day *
            (0.08 + 0.92 * b) *
            (1 - _clamp01(c.heightAboveGround / leavesBelow)) *
            (1 - under)
        : 0.0;
    // El agua (§9.6): cerca de la orilla y abajo; se va del todo a 25 u
    // de alto. Con viento del clima, algo más (olas más vivas). Bajo el
    // agua se oye a la mitad (y apagada por [muffle]).
    // Solo cerca (§10.11): con la potencia 1,5, en la orilla misma
    // (≈ 1) igual; a media agua alrededor (0,5), a un tercio.
    final near = math.pow(_clamp01(c.water), 1.5).toDouble();
    final low = 1 - _smooth(4, 25, c.heightAboveGround);
    final water = _clamp01(near *
        low *
        // Lago, río o charco: agua calma, en silencio (dueño 2026-12-18:
        // el burbujeo sonaba a efervescente). Solo el mar suena.
        _smooth(0.3, 0.8, c.sea) *
        (1 + 0.3 * base) *
        (1 - 0.5 * under));
    return AmbientLevels(
        wind: wind,
        gust: _clamp01(gust),
        leaves: leaves,
        muffle: muffle,
        water: water,
        surf: _clamp01(c.sea));
  }
}
