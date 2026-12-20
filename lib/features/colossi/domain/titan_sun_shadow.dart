import 'dart:math' as math;

import 'package:vector_math/vector_math.dart';

/// La gran sombra del titán del cielo en el suelo, proyectada por el sol
/// (`colosales.md` §12.3). Dart puro: la usan el controlador (dónde va la
/// mancha y cuánto tapa el sol en la cámara) y las pruebas; los `.fmat`
/// del suelo dibujan la misma elipse (`TitanGroundShadow`).
abstract final class TitanSunShadow {
  /// El corrimiento se topa en esto × el alto del cuerpo sobre el suelo.
  static const maxShift = 4.0;

  /// Con el sol más bajo que esto (seno de la altura) la mancha ya no
  /// está; se funde desde [fadeFrom].
  static const fadeTo = 0.05, fadeFrom = 0.15;

  /// Dónde toca el suelo el rayo del sol que pasa por [body] (el centro
  /// del cuerpo): dirección unitaria. [sun]: hacia el sol (unitario).
  /// [surface]: radio del suelo en una dirección. Con el sol bajo el
  /// horizonte, justo debajo.
  static Vector3 groundPoint(
    Vector3 body,
    Vector3 sun,
    double Function(Vector3 dir) surface,
  ) {
    final up = body.normalized();
    final height = body.length - surface(up);
    final s = sun.normalized();
    final elevation = s.dot(up);
    if (height <= 0 || elevation <= 0.01) return up;
    // Sobre el plano tangente bajo el cuerpo: el rayo baja `height` y se
    // corre `height / tan`; topado.
    final flat = s - up * elevation;
    final along = flat.length;
    if (along < 1e-9) return up;
    final shift = math.min(height * along / elevation, height * maxShift);
    final ground = up * surface(up) - flat / along * shift;
    return ground.normalized();
  }

  /// Cuánto queda de la mancha con el sol a [elevation] (seno de su
  /// altura sobre el horizonte): 1 alto, 0 al ponerse.
  static double sunFade(double elevation) {
    final t = ((elevation - fadeTo) / (fadeFrom - fadeTo)).clamp(0.0, 1.0);
    return t * t * (3 - 2 * t);
  }

  /// Lo que oscurece la mancha en [p] (posición): la misma elipse que los
  /// `.fmat` (`TitanGroundShadow`): [center] dirección unitaria, [radius]
  /// en u, 1,25 veces más larga por [forward], [strength] en el centro.
  static double amount(
    Vector3 p,
    Vector3 center,
    double radius,
    Vector3 forward,
    double strength,
  ) {
    if (radius <= 0 || strength <= 0) return 0;
    final n = p.normalized();
    final c = n.dot(center);
    if (c <= 0) return 0;
    final t = (n - center * c) * p.length;
    final r = center.cross(forward);
    final x = t.dot(r) / radius;
    final z = t.dot(forward) / (radius * 1.25);
    final q = math.max(1.0 - (x * x + z * z), 0.0);
    // Núcleo lleno hasta el 80 % del radio, borde suave (smoothstep de
    // 0 a 0,36 en q).
    final k = (q / 0.36).clamp(0.0, 1.0);
    return strength * k * k * (3 - 2 * k);
  }
}
