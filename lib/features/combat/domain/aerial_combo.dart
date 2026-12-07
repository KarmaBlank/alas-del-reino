import 'dart:math' as math;

/// Cómo salió un silbido en el aire (`combate.md` §17.10.3).
enum Rescue {
  /// Con tiempo: el ave llega.
  normal,

  /// En el último medio segundo de la ventana, o sobre el enemigo: el
  /// rescate justo (destello, sonido y +25 % al siguiente golpe).
  just,

  /// Tarde: puede no llegar (caes con el daño de siempre).
  late,
}

/// Los combos con tu montura (`combate.md` §17.10): caer de ella y
/// pelear en el aire, el tiempo bala, el rescate del ave, el golpe en
/// caída y la recompensa. Dart puro y serializable (el coop lo manda).
class AerialCombo {
  /// Tiempo bala al tensar o cargar en el aire: dura, a qué velocidad y
  /// cuánta estamina cuesta (una vez por caída).
  static const bulletTime = 0.5, bulletScale = 0.4, bulletCost = 20.0;

  /// El ave llega si silbas con al menos esto de caída por delante (s);
  /// el último [justWindow] de esa ventana es el rescate justo.
  static const catchLead = 1.2, justWindow = 0.5;

  /// El golpe en caída pega ×1,5; la recompensa, +25 % al siguiente
  /// (los extras no pasan del +25 %, §17.8).
  static const plungeMult = 1.5, bonus = 1.25;

  /// Cuenta como golpe en caída si bajas a más de esto (u/s): un saltito
  /// en el lugar no.
  static const plungeSpeed = 3.0;

  /// Embestir con la montura: desde esta rapidez (u/s), daño = peso ×
  /// rapidez × [ramFactor]; a cada salvaje, una vez cada [ramEvery] s.
  static const ramSpeed = 8.0, ramFactor = 0.9, ramEvery = 1.0;

  AerialCombo({
    this.falling = false,
    this.fallT = 0,
    this.bulletUsed = false,
    this.whistle,
    this.bonusReady = false,
  });

  /// Cayendo sin montura (soltado o saltando) y desde cuándo (s).
  bool falling;
  double fallT;

  /// El tiempo bala de esta caída ya se usó.
  bool bulletUsed;

  /// Cómo silbaste en esta caída (null: no silbaste).
  Rescue? whistle;

  /// El siguiente golpe lleva el +25 %.
  bool bonusReady;

  /// Avanza [dt]. [airborne]: el viajero va en caída libre; [mounted]:
  /// va montado. Devuelve cómo te rescató el ave si te atrapó en este
  /// paso (caías y ahora vas montado), o null.
  Rescue? step(double dt, {required bool airborne, required bool mounted}) {
    if (airborne && !mounted) {
      if (!falling) {
        falling = true;
        fallT = 0;
        bulletUsed = false;
        whistle = null;
      }
      fallT += dt;
      return null;
    }
    if (!falling) return null;
    falling = false;
    final w = whistle;
    whistle = null;
    if (!mounted) return null; // llegaste al suelo
    final r = w ?? Rescue.normal;
    if (r == Rescue.just) bonusReady = true;
    return r;
  }

  /// Al tensar el arco o cargar un hechizo en el aire: si toca el tiempo
  /// bala (cayendo, no usado, con estamina y tiempo de caída por
  /// delante). Si toca, queda usado.
  bool tryBulletTime({required double stamina, required double timeLeft}) {
    if (!falling || bulletUsed) return false;
    if (stamina < bulletCost || timeLeft < bulletTime + 0.3) return false;
    bulletUsed = true;
    return true;
  }

  /// Silbaste (X) cayendo con [timeLeft] s hasta el suelo; [overEnemy]:
  /// hay una salvaje justo debajo. Fuera de una caída, null.
  Rescue? whistled(double timeLeft, {bool overEnemy = false}) {
    if (!falling) return null;
    final r = timeLeft < catchLead
        ? Rescue.late
        : (timeLeft < catchLead + justWindow || overEnemy)
        ? Rescue.just
        : Rescue.normal;
    // El primer silbido decide (silbar de nuevo no lo mejora).
    whistle ??= r;
    return whistle;
  }

  /// Si un golpe a pie ahora es golpe en caída: cayendo y bajando a más
  /// de [plungeSpeed]. [downSpeed]: rapidez hacia abajo (u/s).
  bool plunging(double downSpeed) => falling && downSpeed > plungeSpeed;

  /// Un golpe en caída o un tiro en el aire acertó: el siguiente golpe
  /// lleva el +25 %.
  void reward() => bonusReady = true;

  /// El multiplicador del golpe que sale ahora (lo gasta).
  double takeBonus() {
    if (!bonusReady) return 1;
    bonusReady = false;
    return bonus;
  }

  /// Daño de embestir con una montura de [weight] a [speed] u/s (0 si va
  /// despacio).
  static double ramDamage(double weight, double speed) =>
      speed < ramSpeed ? 0 : weight * speed * ramFactor;

  /// Cuánto falta para tocar el suelo desde [height] u, bajando a
  /// [downSpeed] u/s, con [gravity] y la velocidad final [terminal] (la
  /// misma cuenta que la caída libre de `FlightPhysics`).
  static double fallTime(
    double height,
    double downSpeed, {
    double gravity = 7,
    double terminal = 12,
  }) {
    if (height <= 0) return 0;
    const dt = 1 / 60;
    var h = height, v = downSpeed, t = 0.0;
    while (h > 0 && t < 30) {
      var a = gravity - gravity * v * v.abs() / (terminal * terminal);
      a = a.clamp(-2 * gravity, gravity);
      v += a * dt;
      h -= math.max(v, 0) * dt;
      t += dt;
      if (v <= 0 && a <= 0) return double.infinity;
    }
    return t;
  }

  Map<String, Object?> toJson() => {
        if (falling) 'cae': fallT,
        if (bulletUsed) 'bala': true,
        if (whistle != null) 'silbo': whistle!.name,
        if (bonusReady) 'extra': true,
      };

  static AerialCombo fromJson(Map<String, Object?> j) {
    final cae = j['cae'];
    final silbo = j['silbo'];
    return AerialCombo(
      falling: cae is num,
      fallT: cae is num ? cae.toDouble() : 0,
      bulletUsed: j['bala'] == true,
      whistle: silbo is String
          ? Rescue.values.where((r) => r.name == silbo).firstOrNull
          : null,
      bonusReady: j['extra'] == true,
    );
  }
}
