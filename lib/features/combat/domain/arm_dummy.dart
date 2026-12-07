/// El muñeco de brazo del claro de práctica (`tutorial_combate.md` §3):
/// barre al frente con ritmo fijo, solo si estás cerca y de frente. No
/// quita vida, solo estamina (lo resuelve el controlador). Dart puro.
class ArmDummy {
  /// Un barrido cada [period] s, con [windup] s de preparación; dura
  /// [swingTime] s a la vista después del golpe.
  static const period = 3.0, windup = 1.0, swingTime = 0.25;

  /// Alcance del brazo (u), su arco (grados) y desde dónde se despierta.
  static const reach = 1.6, arcDeg = 90.0, wakeRange = 3.0;

  /// Su peso para la guardia (como una salvaje de nivel 1).
  static const weight = 1.0, level = 1;

  /// Lo que cuesta de estamina un barrido que te da de lleno (la vida no
  /// baja, §3): lo de un bloqueo y un poco más.
  static const hitStamina = 18.0;

  /// Reloj desde que te vio (s); 0 mientras está quieto.
  double t = 0;

  /// Avanza [dt]. [awake]: estás cerca y de frente; si no, se queda
  /// quieto y empieza de nuevo. true en el instante del golpe.
  bool step(double dt, {required bool awake}) {
    if (!awake) {
      t = 0;
      return false;
    }
    final before = t;
    t += dt;
    return (t / period).floor() > (before / period).floor();
  }

  /// Cuánto tiene el brazo alzado (0 abajo, 1 arriba, listo).
  double get raise {
    if (t <= 0) return 0;
    final toHit = period - t % period;
    return toHit <= windup ? 1 - toHit / windup : 0;
  }

  /// El barrido después del golpe (0–1; 0 si no está barriendo).
  double get swing {
    if (t < period) return 0;
    final since = t % period;
    return since < swingTime ? since / swingTime : 0;
  }
}
