import 'dart:math' as math;

/// Topes y rapidez de un cuello (`criaturas.md` §4.5.5). Dart puro.
class HeadLimits {
  const HeadLimits({
    required this.yawMax,
    this.pitchUp = 0.7,
    this.pitchDown = 0.9,
    this.maxSpeed = 2 * math.pi,
    this.omega = 14,
    this.neckShare = 0.5,
  });

  /// Giro de lado (rad, a cada lado).
  final double yawMax;

  /// Cabeceo hacia arriba y hacia abajo (rad).
  final double pitchUp, pitchDown;

  /// Tope de velocidad angular, giro y cabeceo juntos (rad/s).
  final double maxSpeed;

  /// Resorte crítico (rad/s): más alto, más rápido llega.
  final double omega;

  /// Cuánto del giro lo hace el cuello (el resto, la cabeza).
  final double neckShare;

  /// Las grandes giran más lento: ω y el tope bajan con √tamaño.
  HeadLimits scaled(double size) {
    final k = 1 / math.sqrt(math.max(1.0, size));
    return HeadLimits(
      yawMax: yawMax,
      pitchUp: pitchUp,
      pitchDown: pitchDown,
      maxSpeed: math.max(math.pi * 0.75, maxSpeed * k),
      omega: math.max(6.0, omega * k),
      neckShare: neckShare,
    );
  }
}

/// A dónde mira una cabeza (`criaturas.md` §4.5.5): giro y cabeceo
/// respecto del cuerpo, con
///
/// - topes de ángulo y de velocidad angular;
/// - un resorte crítico resuelto en forma exacta (estable con cualquier
///   paso, así da lo mismo a 60, 30 o 15 Hz) y en sub-pasos de 1/60 s;
/// - una meta estable: una zona muerta para que un blanco que se mueve
///   a saltos no la haga temblar, una espera antes de cambiar de meta a
///   lo lejos (dos blancos que se alternan no la hacen ir y venir) y
///   un lado fijo cuando la meta queda detrás (no cruza por la nuca ni
///   salta de un tope al otro al envolver ±180°);
/// - el giro repartido entre cuello y cabeza.
class HeadAim {
  HeadAim(this.limits);

  HeadLimits limits;

  /// Sub-paso máximo (s).
  static const maxStep = 1 / 60;

  /// Zona muerta de la meta (rad, ~3°).
  static const deadband = 0.05;

  /// Un cambio de meta mayor que esto (rad, ~29°) espera [dwell] s.
  static const bigJump = 0.5;
  static const dwell = 0.2;

  /// Detrás: la meta tiene que pasar a este margen (rad) del frente del
  /// otro lado para que la cabeza cambie de lado.
  static const backBand = 0.6;

  double yaw = 0, pitch = 0, yawVel = 0, pitchVel = 0;
  double _goalYaw = 0, _goalPitch = 0;
  double _pendYaw = 0, _pendPitch = 0, _pendFor = 0;
  bool _hasPending = false;

  /// Lado al que se queda mirando cuando la meta está detrás (1 o −1).
  int side = 1;

  /// La meta que sigue el resorte ahora (rad).
  double get goalYaw => _goalYaw;
  double get goalPitch => _goalPitch;

  double get neckYaw => yaw * limits.neckShare;
  double get neckPitch => pitch * limits.neckShare;
  double get headYaw => yaw - neckYaw;
  double get headPitch => pitch - neckPitch;

  /// Rapidez angular actual (rad/s).
  double get angularSpeed => math.sqrt(yawVel * yawVel + pitchVel * pitchVel);

  /// Vuelve al frente sin movimiento.
  void reset() {
    yaw = pitch = yawVel = pitchVel = 0;
    _goalYaw = _goalPitch = 0;
    _hasPending = false;
  }

  /// Un paso de [dt] s hacia [wantYaw] (rad, + derecha, cualquier valor;
  /// se envuelve a ±π) y [wantPitch] (+ arriba). [bodyTurn]: lo que giró
  /// el cuerpo en este paso (rad, + derecha), que se descuenta para que la
  /// cabeza quede quieta en el mundo. [lift]: cabeceo extra inmediato
  /// (un golpe que alza la cabeza), sin espera.
  void step(
    double dt, {
    required double wantYaw,
    double wantPitch = 0,
    double bodyTurn = 0,
    double lift = 0,
  }) {
    final l = limits;
    if (bodyTurn != 0) {
      yaw = (yaw - bodyTurn).clamp(-l.yawMax, l.yawMax);
      _goalYaw = (_goalYaw - bodyTurn).clamp(-l.yawMax, l.yawMax);
      _pendYaw -= bodyTurn;
    }
    if (dt <= 0) return;
    final want = _wrap(wantYaw);
    // Lado: lo decide la meta mientras está adelante; detrás se mantiene.
    if (want.abs() <= l.yawMax) {
      if (want.abs() > 0.05) side = want > 0 ? 1 : -1;
    } else if (want.sign != side && want.abs() < math.pi - backBand) {
      side = want > 0 ? 1 : -1;
    }
    final y = want.abs() > l.yawMax ? side * l.yawMax : want;
    final p = wantPitch.clamp(-l.pitchDown, l.pitchUp);
    _retarget(y, p, dt);

    final goalP = (_goalPitch + lift).clamp(-l.pitchDown, l.pitchUp);
    var left = dt;
    while (left > 1e-9) {
      final h = math.min(left, maxStep);
      left -= h;
      _spring(h, _goalYaw, goalP);
    }
  }

  void _retarget(double y, double p, double dt) {
    final dy = y - _goalYaw, dp = p - _goalPitch;
    final jump = math.sqrt(dy * dy + dp * dp);
    if (jump < deadband) {
      _hasPending = false;
      return;
    }
    if (jump < bigJump) {
      _goalYaw = y;
      _goalPitch = p;
      _hasPending = false;
      return;
    }
    // Lejos: tiene que sostenerse [dwell] s cerca del mismo lugar.
    final py = y - _pendYaw, pp = p - _pendPitch;
    if (!_hasPending || math.sqrt(py * py + pp * pp) > bigJump * 0.6) {
      _hasPending = true;
      _pendYaw = y;
      _pendPitch = p;
      _pendFor = 0;
    }
    _pendFor += dt;
    if (_pendFor >= dwell - 1e-9) {
      _goalYaw = y;
      _goalPitch = p;
      _hasPending = false;
    }
  }

  void _spring(double h, double gy, double gp) {
    final l = limits;
    final w = l.omega;
    final e = math.exp(-w * h);
    // Resorte crítico exacto: x(t) = meta + (e₀ + (v₀ + ω·e₀)·t)·e^(−ωt).
    double nx(double x, double v, double g) {
      final e0 = x - g;
      return g + (e0 + (v + w * e0) * h) * e;
    }

    double nv(double x, double v, double g) {
      final e0 = x - g;
      return (v - (v + w * e0) * w * h) * e;
    }

    var ny = nx(yaw, yawVel, gy), np = nx(pitch, pitchVel, gp);
    var vy = nv(yaw, yawVel, gy), vp = nv(pitch, pitchVel, gp);
    // Tope de velocidad angular (giro y cabeceo juntos).
    final dy = ny - yaw, dp = np - pitch;
    final moved = math.sqrt(dy * dy + dp * dp);
    final most = l.maxSpeed * h;
    if (moved > most) {
      final k = most / moved;
      ny = yaw + dy * k;
      np = pitch + dp * k;
      vy = dy * k / h;
      vp = dp * k / h;
    }
    final sv = math.sqrt(vy * vy + vp * vp);
    if (sv > l.maxSpeed) {
      vy *= l.maxSpeed / sv;
      vp *= l.maxSpeed / sv;
    }
    // Topes de ángulo: en el tope, la velocidad hacia afuera se pierde.
    if (ny.abs() > l.yawMax) {
      ny = ny.sign * l.yawMax;
      if (vy * ny > 0) vy = 0;
    }
    if (np > l.pitchUp || np < -l.pitchDown) {
      np = np.clamp(-l.pitchDown, l.pitchUp);
      if (vp * np > 0) vp = 0;
    }
    yaw = ny;
    pitch = np;
    yawVel = vy;
    pitchVel = vp;
  }

  static double _wrap(double a) {
    if (a.isNaN) return 0;
    var r = a % (2 * math.pi);
    if (r > math.pi) r -= 2 * math.pi;
    return r;
  }
}
