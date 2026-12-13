import 'dart:math' as math;

import 'package:vector_math/vector_math.dart';

import '../../sky/domain/cloud_field.dart';
import 'weather_field.dart';

/// El viento en un lugar y momento (`clima.md` §11): hacia dónde sopla,
/// la fuerza de fondo del clima de ahí y la ráfaga que está pasando.
class WindSample {
  const WindSample({
    required this.direction,
    required this.base,
    required this.gust,
  });

  static final WindSample calm = WindSample(
    direction: CloudField.wind.normalized(),
    base: 0,
    gust: 0,
  );

  /// Hacia dónde sopla (unitario, en el mundo; el de las nubes).
  final Vector3 direction;

  /// Fuerza de fondo (0 calma, ~0,3 brisa, ~0,6 ventoso, 1 tormenta).
  final double base;

  /// La ráfaga que pasa (0 nada, 1 la más fuerte).
  final double gust;

  /// Todo junto, 0..1: lo que mueve el pasto, inclina la lluvia y suena.
  double get strength => (0.6 * base + gust * (0.55 + 0.45 * base))
      .clamp(0.0, 1.0);

  /// Cómo se llama (para el registro y las pruebas).
  String get label => base < 0.15
      ? 'calma'
      : base < 0.45
          ? 'brisa'
          : base < 0.8
              ? 'ventoso'
              : 'tormenta';
}

/// Una ráfaga: un frente que barre el mundo en la dirección del viento a
/// [WindField.frontSpeed] u/s. En cada punto sube y baja en [length] s
/// (seno al cuadrado, hasta [peak]); de costado cubre franjas de
/// [halfWidth] u que se repiten cada [WindField.sidePeriod] u.
class GustFront {
  const GustFront({
    required this.slot,
    required this.start,
    required this.length,
    required this.peak,
    required this.sideOffset,
    required this.halfWidth,
  });

  /// El tramo (índice) del que sale: lo identifica.
  final int slot;

  /// Tiempo de frente (s) en que empieza y cuánto dura en un punto.
  final double start, length;

  /// Fuerza en la cumbre (0..1).
  final double peak;

  /// Dónde caen sus franjas de costado (0..1 del período) y su medio
  /// ancho (u).
  final double sideOffset, halfWidth;

  /// Cuánto se siente en un punto con tiempo de frente [tau] y coordenada
  /// de costado [side] (u).
  double at(double tau, double side) {
    final phase = (tau - start) / length;
    if (phase <= 0 || phase >= 1) return 0;
    final s = math.sin(math.pi * phase);
    return peak * s * s * lateral(side);
  }

  /// 1 en el centro de una franja, 0 fuera (orilla suave).
  double lateral(double side) {
    final x = side / WindField.sidePeriod + sideOffset;
    final d = (x - x.roundToDouble()).abs() * WindField.sidePeriod;
    return 1 - _smooth(halfWidth * 0.55, halfWidth, d);
  }
}

/// La única fuente del viento (`clima.md` §11). Sin estado: función de la
/// semilla, la posición, el reloj del mundo y el clima del lugar. En coop
/// todos ven y oyen las mismas ráfagas al mismo tiempo.
///
/// - **Fondo** ([baseAt]): el viento del clima (`WeatherSample.wind`,
///   sube con nubes y tormenta) o, con cielo limpio, el de una mancha de
///   viento lenta (algunos días de sol son ventosos).
/// - **Ráfagas** ([gustAt]): frentes planos perpendiculares al viento que
///   barren el planeta a [frontSpeed]. En cada tramo de [slot] s de
///   «tiempo de frente» puede haber uno; la probabilidad y la fuerza suben
///   con el fondo: casi ninguno en calma, seguidos en tormenta.
abstract final class WindField {
  /// Velocidad del frente (u/s) en el mundo.
  static const frontSpeed = 8.0;

  /// Un frente posible por tramo (s de tiempo de frente).
  static const slot = 12.0;

  /// Cada cuánto (u) se repiten de costado las franjas de un frente.
  static const sidePeriod = 260.0;

  /// Lo que dura una ráfaga en un punto (s): de [minLength] a
  /// [maxLength] con calma, hasta [stormExtra] s más en tormenta (cabe
  /// siempre en su tramo).
  static const minLength = 3.0, maxLength = 7.0, stormExtra = 4.0;

  /// Rumbo del viento (el de las nubes, fijo en el mundo).
  static final Vector3 direction = CloudField.wind.normalized();

  /// El eje de costado de los frentes (perpendicular al viento).
  static final Vector3 sideAxis = () {
    var s = direction.cross(Vector3(0, 1, 0));
    if (s.length2 < 1e-6) s = direction.cross(Vector3(1, 0, 0));
    return s..normalize();
  }();

  /// Probabilidad de que un tramo traiga ráfaga con fondo [base].
  /// En calma, una de cada ~5 (antes 0,07: una cada ~3 min, y el dueño
  /// no veía ráfagas; `clima.md` §11.7).
  static double chance(double base) =>
      0.18 + 0.74 * _smooth(0.1, 0.9, base);

  /// Fuerza de fondo en [p] con el clima [w] de ahí, al tiempo [time].
  static double baseAt(WeatherSample w, Vector3 p, double time,
      {int seed = 0}) {
    // La mancha de viento: celdas de ~3000 u que cambian en ~25 min.
    final q = p / 3000 +
        Vector3(time / 1500, (seed % 97) * 1.37, (seed % 89) * 2.11);
    final n = CloudField.noise(q);
    // Casi la mitad del tiempo calma; brisa lo común; a veces ventoso.
    final patch = 0.65 * _smooth(0.42, 0.85, n);
    return math.max(w.wind, patch).clamp(0.0, 1.0);
  }

  /// Tiempo de frente en [p] al tiempo [time]: lo que tardó el frente en
  /// llegar ahí (los de más adelante en el viento lo ven después).
  static double frontTime(Vector3 p, double time) =>
      time - p.dot(direction) / frontSpeed;

  /// El frente del tramo [k] con fondo [base] (null si ese tramo no trae).
  static GustFront? front(int k, double base, {int seed = 0}) {
    if (_rand(k, 0, seed) >= chance(base)) return null;
    final length = minLength +
        (maxLength - minLength) * _rand(k, 1, seed) +
        stormExtra * base;
    final start = k * slot + (slot - length) * _rand(k, 2, seed);
    final peak = (0.35 + 0.65 * base) * (0.65 + 0.35 * _rand(k, 3, seed));
    return GustFront(
      slot: k,
      start: start,
      length: length,
      peak: peak.clamp(0.0, 1.0),
      sideOffset: _rand(k, 4, seed),
      halfWidth: 40 + 75 * _rand(k, 5, seed),
    );
  }

  /// La ráfaga en [p] al tiempo [time] con fondo [base] (0..1).
  static double gustAt(Vector3 p, double time, double base, {int seed = 0}) {
    final tau = frontTime(p, time);
    final k = (tau / slot).floor();
    final f = front(k, base, seed: seed);
    if (f == null) return 0;
    return f.at(tau, p.dot(sideAxis));
  }

  /// Todo el viento en [p] con el clima [w] de ahí.
  static WindSample sample(WeatherSample w, Vector3 p, double time,
      {int seed = 0}) {
    final base = baseAt(w, p, time, seed: seed);
    return WindSample(
      direction: direction,
      base: base,
      gust: gustAt(p, time, base, seed: seed),
    );
  }

  /// Los frentes que pueden tocar algo a menos de [radius] u de [p] (para
  /// los shaders), con el fondo [base] de ahí.
  static List<GustFront> frontsNear(Vector3 p, double time, double base,
      {double radius = 80, int seed = 0}) {
    final tau = frontTime(p, time);
    final spread = radius / frontSpeed;
    final from = ((tau - spread) / slot).floor();
    final to = ((tau + spread) / slot).floor();
    return [
      for (var k = from; k <= to; k++) ?front(k, base, seed: seed),
    ];
  }

  /// Un número en 0..1 fijo para el tramo [k] y la tirada [i].
  static double _rand(int k, int i, int seed) {
    var x = (k * 0x9E3779B1 + i * 0x85EBCA77 + seed * 0xC2B2AE3D + 0x5bd1e995) &
        0xffffffff;
    x ^= x >> 16;
    x = (x * 0x7FEB352D) & 0xffffffff;
    x ^= x >> 15;
    x = (x * 0x846CA68B) & 0xffffffff;
    x ^= x >> 16;
    return x / 0x100000000;
  }
}

double _smooth(double e0, double e1, double x) {
  final t = ((x - e0) / (e1 - e0)).clamp(0.0, 1.0);
  return t * t * (3 - 2 * t);
}
