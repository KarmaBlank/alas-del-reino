import 'dart:math' as math;

import 'package:vector_math/vector_math.dart';

/// Cómo va el viajero a pie según lo hondo del agua bajo los pies
/// (`pesca_y_cocina.md` §5.4.2, vadeo).
enum WaterStance {
  /// Seco o con agua bajo la rodilla: camina como siempre.
  walk,

  /// Agua de la rodilla al pecho: camina más lento por el fondo, con el
  /// arma en la mano (puede pelear).
  wade,

  /// Agua sobre el pecho: flota y nada; recién ahí guarda el arma.
  swim,
}

/// Las reglas del vadeo: umbrales con histéresis, tiempo mínimo en cada
/// estado y la hondura medida con varias muestras bajo los pies.
class WadeRule {
  WadeRule._();

  /// Rodilla y pecho del viajero sobre el suelo (u; modelo × 1,8).
  static const knee = 0.10, chest = 0.30;

  /// Histéresis: se entra a vadear con más de [wadeIn] y se sale con
  /// menos de [wadeOut]; a nadar con más de [swimIn] y se sale con menos
  /// de [swimOut].
  static const wadeIn = 0.11, wadeOut = 0.08, swimIn = 0.32, swimOut = 0.26;

  /// Lo menos que se queda en un estado antes de cambiar (s).
  static const minHold = 0.5;

  /// Con qué rapidez la hondura medida sigue a la del suelo (1/s).
  static const follow = 3.0;

  /// Radio de las muestras alrededor de los pies (u).
  static const probe = 0.08;

  /// Rapidez a pie con agua bajo la rodilla y vadeando (× la de caminar).
  static const shallowSpeed = 0.9, wadeSpeed = 0.7;

  /// El estado que sigue a [cur] con la hondura [depth] (ya suavizada),
  /// llevando [held] segundos en [cur].
  static WaterStance next(WaterStance cur, double depth, double held) {
    if (held < minHold) return cur;
    switch (cur) {
      case WaterStance.walk:
        if (depth > swimIn) return WaterStance.swim;
        if (depth > wadeIn) return WaterStance.wade;
      case WaterStance.wade:
        if (depth > swimIn) return WaterStance.swim;
        if (depth < wadeOut) return WaterStance.walk;
      case WaterStance.swim:
        if (depth < wadeOut) return WaterStance.walk;
        if (depth < swimOut) return WaterStance.wade;
    }
    return cur;
  }

  /// La hondura bajo los pies (u): el promedio de cinco muestras (el
  /// centro y cuatro alrededor a [probe]). [depthAt] da la hondura del
  /// agua en una dirección unitaria (0 en tierra).
  static double sample(Vector3 position, Vector3 forward,
      double Function(Vector3 unitDirection) depthAt) {
    final up = position.normalized();
    final f = (forward - up * forward.dot(up));
    if (f.length2 < 1e-12) f.setValues(1, 0, 0);
    f.normalize();
    final r = up.cross(f)..normalize();
    final len = position.length;
    var sum = depthAt(up);
    for (final o in [f, -f, r, -r]) {
      sum += depthAt((position + o * probe).normalized());
    }
    return math.max(0.0, sum / 5) * (len > 0 ? 1 : 0);
  }

  /// Agua tan honda que nada en el acto (u): al caer o meterse de golpe
  /// no espera al suavizado (si no, bajaba al fondo y volvía a subir).
  static const deepNow = 0.6;

  /// Un paso del estado: sigue la hondura [raw] con [follow] y decide.
  /// Devuelve la hondura suavizada, el estado y su tiempo.
  static (double, WaterStance, double) step(double smoothed, double raw,
      WaterStance cur, double held, double dt) {
    final k = 1 - math.exp(-follow * dt);
    final d = smoothed + (raw - smoothed) * k;
    if (raw > deepNow) {
      return (
        math.max(d, raw),
        WaterStance.swim,
        cur == WaterStance.swim ? held + dt : 0,
      );
    }
    final n = next(cur, d, held + dt);
    return (d, n, n == cur ? held + dt : 0);
  }
}
