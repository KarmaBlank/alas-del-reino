import 'dart:math' as math;

/// Ángulos de un brazo (radianes, como los nodos del viajero): abrir
/// hacia el costado, balanceo adelante(−)/atrás(+) en el hombro, y el
/// codo hacia la cabeza y hacia adelante.
typedef ArmAngles = ({
  double abduct,
  double swing,
  double elbowUp,
  double elbowFwd,
});

/// Ángulos de una pierna: abrir, adelante(−)/atrás(+) y rodilla.
typedef LegAngles = ({double spread, double swing, double knee});

/// La pose de nadar a pie (`pesca_y_cocina.md` §5.4.1): pura, sin
/// motor, para probarla con cinemática directa. La usa
/// `TravelerModel`; los ángulos de los brazos se piensan en el mundo
/// (cuánto apunta el brazo adelante desde «hacia abajo») y se pasan al
/// cuerpo restando la inclinación, así la brazada se ve igual de quieto
/// que a toda velocidad.
///
/// - En la superficie, quieto: casi derecho, pataleo de bicicleta y
///   manos que reman abiertas bajo el agua.
/// - En la superficie, avanzando: crol. El cuerpo se inclina hasta ~40°,
///   un brazo tira bajo el agua mientras el otro sale por el costado con
///   el codo alto; el tronco rueda hacia el brazo que tira; patada corta
///   de tres golpes por brazada, siempre bajo el agua.
/// - Bajo el agua: horizontal, braza con deslizamiento y patada de rana;
///   quieto, remando suave.
class SwimPose {
  SwimPose._();

  /// Inclinación hacia adelante en la superficie: quieto y a toda
  /// velocidad (rad; ~5° y ~40°).
  static const leanStill = 0.08, leanFull = 0.7;

  /// Rapidez (u/s) con la que el crol va completo.
  static const fullSpeed = 1.2;

  /// Brazadas completas (los dos brazos) por segundo: quieto y a toda
  /// velocidad; bajo el agua, braza.
  static const treadRate = 0.75, crawlRate = 0.85, underRate = 0.7;

  /// Crol: el brazo entra adelante ([reach], desde abajo hacia adelante)
  /// y termina el tirón junto a la cadera ([finish]).
  static const reach = 1.35, finish = -0.45;

  /// Cuánto pesa el crol (0 quieto, 1 avanzando) a [move] (0..1).
  static double crawlWeight(double move) => _smooth(0.12, 0.55, move);

  /// Inclinación del cuerpo en la superficie a [move] (0..1).
  static double surfaceLean(double move) =>
      leanStill + (leanFull - leanStill) * crawlWeight(move);

  /// Bajo el agua: inclinación respecto a vertical (π/2 = horizontal),
  /// con [tilt] la de la velocidad (+ sube) y [move] 0..1. Quieto queda
  /// casi horizontal, con la cabeza apenas arriba.
  static double underLean(double tilt, double move) {
    final t = tilt.clamp(-0.7, 0.7) * _smooth(0.05, 0.4, move);
    return math.pi / 2 - 0.2 * (1 - move) - t;
  }

  /// Avance de la fase (rad/s) a [move], en la superficie o bajo el agua.
  static double phaseRate(double move, {bool under = false}) {
    if (under) return 2 * math.pi * (0.35 + underRate * move);
    final c = crawlWeight(move);
    return 2 * math.pi * (treadRate * (1 - c) + crawlRate * (0.6 + 0.4 * move) * c);
  }

  /// Fase del brazo [i] (0..2π): el izquierdo media vuelta detrás.
  static double _armPhase(double phase, int i) =>
      (phase + (i == 0 ? 0 : math.pi)) % (2 * math.pi);

  /// Brazo [i] en la superficie con la fase [phase], [move] 0..1 y el
  /// cuerpo inclinado [lean].
  static ArmAngles surfaceArm(int i, double phase, double move, double lean) {
    final c = crawlWeight(move);
    // Remar quieto: brazos adelante y abiertos, que van y vienen.
    final scull = math.sin(phase + (i == 0 ? 0 : math.pi));
    final tread = (
      alpha: 0.6,
      abduct: 0.45 + 0.25 * scull,
      elbowFwd: 0.45 + 0.2 * scull,
    );
    // Crol.
    final p = _armPhase(phase, i);
    double alpha, abduct, elbowFwd, elbowUp = 0;
    if (p < math.pi) {
      // Tirón bajo el agua: de adelante a la cadera, codo doblado al medio.
      final u = p / math.pi;
      alpha = reach + (finish - reach) * _ease(u);
      abduct = 0.12;
      elbowFwd = 0.35 * math.sin(math.pi * u);
    } else {
      // Recobro fuera del agua: el brazo sale por el costado, alto, y solo
      // al final va adelante (si avanzara antes, el cuerpo inclinado lo
      // metería al agua). El codo se abre hacia arriba.
      final u = (p - math.pi) / math.pi;
      final arc = math.sin(math.pi * u);
      alpha = finish + (reach - finish) * math.pow(u, 2.5);
      abduct = 0.12 + 2.2 * arc;
      elbowFwd = 0.2 * arc;
      elbowUp = 0.6 * arc;
    }
    final a = tread.alpha + (alpha - tread.alpha) * c;
    return (
      abduct: tread.abduct + (abduct - tread.abduct) * c,
      swing: -(a + lean),
      elbowUp: elbowUp * c,
      elbowFwd: tread.elbowFwd + (elbowFwd - tread.elbowFwd) * c,
    );
  }

  /// Pierna [i] en la superficie.
  static LegAngles surfaceLeg(int i, double phase, double move) {
    final c = crawlWeight(move);
    final off = i == 0 ? 0.0 : math.pi;
    // Bicicleta lenta quieto.
    final pedal = phase + off;
    final treadSwing = -0.35 + 0.32 * math.sin(pedal);
    final treadKnee = 0.85 + 0.45 * math.sin(pedal + math.pi / 2);
    // Patada de crol: tres golpes por brazada, corta.
    final kick = 3 * phase + off;
    final crawlSwing = 0.02 + 0.22 * math.sin(kick);
    final crawlKnee = 0.18 + 0.3 * math.max(0.0, math.sin(kick + 0.9));
    return (
      spread: 0.05 + 0.05 * (1 - c),
      swing: treadSwing + (crawlSwing - treadSwing) * c,
      knee: treadKnee + (crawlKnee - treadKnee) * c,
    );
  }

  /// Rodar del tronco en el crol (rad, alrededor de su eje adelante): baja
  /// el hombro del brazo que tira.
  static double surfaceRoll(double phase, double move) =>
      0.32 * math.sin(phase) * crawlWeight(move);

  /// La cabeza se echa atrás lo que el cuerpo se inclina (mira adelante).
  static double surfaceHead(double lean) => -0.65 * lean;

  /// Brazo [i] bajo el agua: braza a [move] (0..1); quieto, remando.
  static ArmAngles underArm(int i, double phase, double move) {
    final p = phase % (2 * math.pi) / (2 * math.pi);
    // Braza: abre (0–0,35), lleva a la cadera (0,35–0,55), vuelve
    // adelante pegado al cuerpo (0,55–0,8) y desliza.
    double swing, abduct, elbow;
    if (p < 0.35) {
      final u = _ease(p / 0.35);
      swing = -2.9 + 1.2 * u;
      abduct = 0.2 + 1.1 * u;
      elbow = 0.5 * u;
    } else if (p < 0.55) {
      final u = _ease((p - 0.35) / 0.2);
      swing = -1.7 + 1.8 * u;
      abduct = 1.3 - 1.1 * u;
      elbow = 0.5 - 0.4 * u;
    } else if (p < 0.8) {
      final u = _ease((p - 0.55) / 0.25);
      swing = 0.1 - 3.0 * u;
      abduct = 0.2;
      elbow = 0.1 + 1.3 * math.sin(math.pi * u);
    } else {
      swing = -2.9;
      abduct = 0.2;
      elbow = 0.0;
    }
    final m = _smooth(0.05, 0.4, move);
    final scull = math.sin(phase * 1.5 + (i == 0 ? 0 : math.pi));
    return (
      abduct: (0.7 + 0.3 * scull) + (abduct - (0.7 + 0.3 * scull)) * m,
      swing: -1.5 + (swing + 1.5) * m,
      elbowUp: 0.0,
      elbowFwd: 0.5 + (elbow - 0.5) * m,
    );
  }

  /// Pierna [i] bajo el agua: patada de rana con la braza; quieto, un
  /// aleteo lento.
  static LegAngles underLeg(int i, double phase, double move) {
    final p = phase % (2 * math.pi) / (2 * math.pi);
    // Recoge las piernas mientras los brazos vuelven y patea al
    // deslizar.
    double knee, swing, spread;
    if (p < 0.55) {
      knee = 0.1;
      swing = 0.05;
      spread = 0.06;
    } else if (p < 0.8) {
      final u = _ease((p - 0.55) / 0.25);
      knee = 0.1 + 1.6 * u;
      swing = 0.05 - 0.5 * u;
      spread = 0.06 + 0.3 * u;
    } else {
      final u = _ease((p - 0.8) / 0.2);
      knee = 1.7 - 1.6 * u;
      swing = -0.45 + 0.5 * u;
      spread = 0.36 - 0.3 * u;
    }
    final m = _smooth(0.05, 0.4, move);
    final flutter = 0.18 * math.sin(phase * 2 + (i == 0 ? 0 : math.pi));
    return (
      spread: 0.05 + (spread - 0.05) * m,
      swing: flutter + (swing - flutter) * m,
      knee: 0.2 + (knee - 0.2) * m,
    );
  }

  static double _ease(double u) {
    final t = u.clamp(0.0, 1.0);
    return t * t * (3 - 2 * t);
  }

  static double _smooth(double a, double b, double x) =>
      _ease((x - a) / (b - a));
}
