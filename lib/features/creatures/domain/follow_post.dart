// Dónde se queda la compañera que te sigue (`criaturas.md` §7.2.1).
// Dart puro.

import 'package:vector_math/vector_math.dart';

/// El puesto de la compañera a pie: detrás de hacia donde caminas, del
/// costado en que ya está; quieto, no te rodea ni se te pone delante.
abstract final class FollowPost {
  /// Más rápido que esto (u/s, en planta) cuentas como caminando.
  static const moving = 0.6;

  /// Nunca va a quedar más cerca que esto de ti, al borde de su cuerpo
  /// (~2,7 m: «que se acerque, pero no tan cerca»).
  static const minGap = 0.8;

  /// Quieto: si ya está a menos de esto × [distance] de ti (centro), se
  /// queda donde está.
  static const settle = 1.6;

  /// Distancia del centro de su cuerpo a ti en su puesto (u). [halfLength]:
  /// media columna; así su borde queda a ≥ [minGap] aunque te dé la
  /// cabeza o la cola.
  static double distance(double size, double halfLength) {
    final d = 1.5 + 1.2 * size;
    final need = minGap + halfLength;
    return d > need ? d : need;
  }

  /// Adónde ir, o null si se queda donde está.
  ///
  /// [me] y [up]: el jugador y su vertical; [velocity]: la del jugador;
  /// [center]: el centro del cuerpo; [gap]: de ti al borde de su cuerpo
  /// ahora; [dist]: [distance].
  static Vector3? goal({
    required Vector3 me,
    required Vector3 up,
    required Vector3 velocity,
    required Vector3 center,
    required double gap,
    required double dist,
  }) {
    final rel = center - me;
    rel.addScaled(up, -rel.dot(up));
    final flat = rel.length;
    final v = velocity - up * velocity.dot(up);
    if (v.length > moving) {
      // Caminando: detrás de hacia donde vas (no de hacia donde miras) y
      // del costado en que ya está, para no cruzarte por delante.
      final back = -v.normalized();
      var side = up.cross(back)..normalize();
      if (rel.dot(side) < 0) side = -side;
      return me + back * dist + side * (dist * 0.5);
    }
    // Quieto: ni te rodea ni se te pone al lado.
    if (gap < minGap) return null; // te acercaste tú (a montarla).
    if (flat <= dist * settle) return null;
    // Viene derecho desde donde está y para en su lado.
    if (flat < 1e-6) return null;
    return me + rel * (dist / flat);
  }
}
