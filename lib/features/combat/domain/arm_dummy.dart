/// El muñeco de brazo del claro de práctica (`tutorial_combate.md` §3):
/// barre al frente con ritmo fijo, solo si estás cerca y de frente. No
/// quita vida, solo un poco de estamina (lo resuelve el controlador).
/// Dart puro.
///
/// Dueño, 2026-12-15: «se mueve medio raro» y no quedaba claro cómo
/// esquivarlo. Ahora el golpe es lento y legible: quieto con el brazo
/// colgando; **aviso** de [windup] s (se alza, tiembla y brilla); un
/// **barrido** simple de lado a lado al frente en [swingTime] s, que pega
/// a la mitad. Cualquier esquiva durante el aviso o la primera mitad del
/// barrido lo esquiva ([noteDodge]), hacia el lado que sea.
class ArmDummy {
  /// Un barrido cada [period] s, con [windup] s de aviso; el barrido dura
  /// [swingTime] s y pega a la mitad.
  static const period = 3.0, windup = 0.6, swingTime = 0.35;

  /// El brazo llega arriba en esta parte del aviso y ahí se queda.
  static const raiseIn = 0.25;

  /// Alcance del brazo (u), su arco (grados) y desde dónde se despierta.
  static const reach = 1.6, arcDeg = 90.0, wakeRange = 3.0;

  /// Su peso para la guardia (como una salvaje de nivel 1).
  static const weight = 1.0, level = 1;

  /// Lo que cuesta de estamina un barrido que te da de lleno (la vida no
  /// baja, §3): poco; si te pega, solo hay que repetir.
  static const hitStamina = 8.0;

  /// Reloj desde que te vio (s); 0 mientras está quieto.
  double t = 0;

  /// Esquivaste durante este aviso (se borra al pegar).
  bool dodgeSeen = false;

  static const _strike = swingTime / 2;

  /// Avanza [dt]. [awake]: estás cerca y de frente; si no, se queda
  /// quieto y empieza de nuevo (salvo a mitad de un golpe). true en el instante del golpe (a la
  /// mitad del barrido).
  ///
  /// Un golpe que ya avisó **sigue** aunque te alejes: si esquivaste hacia
  /// atrás y saliste del alcance, igual cuenta como esquivado.
  bool step(double dt, {required bool awake}) {
    if (!awake && warning <= 0 && swing <= 0) {
      t = 0;
      dodgeSeen = false;
      return false;
    }
    final before = t;
    t += dt;
    if (t - _strike < period) return false;
    return ((t - _strike) / period).floor() >
        ((before - _strike) / period).floor();
  }

  /// Cuánto del aviso pasó (0–1; 0 fuera del aviso).
  double get warning {
    if (t <= 0) return 0;
    final toHit = period - t % period;
    return toHit <= windup ? 1 - toHit / windup : 0;
  }

  /// Cuánto tiene el brazo alzado (0 colgando, 1 arriba): sube rápido al
  /// empezar el aviso y se queda arriba temblando.
  double get raise => (warning / raiseIn).clamp(0.0, 1.0);

  /// El barrido (0–1; 0 si no está barriendo).
  double get swing {
    if (t < period) return 0;
    final since = t % period;
    return since < swingTime ? since / swingTime : 0;
  }

  /// Esquivaste ahora: si es durante el aviso o antes de que el barrido
  /// llegue al frente, este golpe queda esquivado.
  void noteDodge() {
    if (warning > 0 || (swing > 0 && swing < 0.5)) dodgeSeen = true;
  }
}
