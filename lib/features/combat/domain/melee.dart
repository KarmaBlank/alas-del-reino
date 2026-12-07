import 'dart:math' as math;

import 'posture.dart';
import 'weapons.dart';

/// En qué anda el brazo del jugador (`combate.md` §4).
enum MeleePhase { idle, windup, active, recover, charging, blocking, staggered }

/// Qué golpe: los tres del combo débil o el fuerte.
enum SwingKind { light1, light2, light3, heavy }

/// Cómo le fue al jugador contra un golpe de una salvaje (§4.4).
enum GuardResult { hit, blocked, parried, guardBroken }

/// El golpe que acaba de empezar a cortar: el controlador busca a quién
/// toca con el arco del arma.
class MeleeStrike {
  const MeleeStrike(this.kind, this.damageMult, this.poiseMult, this.charge);
  final SwingKind kind;
  final double damageMult, poiseMult;

  /// Carga del fuerte (0–1); 0 en los débiles.
  final double charge;

  bool get heavy => kind == SwingKind.heavy;
}

/// El jugador con el arma en la mano: combo débil, fuerte con carga,
/// bloqueo y parry (§4.2–4.4). Dart puro, a paso fijo (`CombatStep`).
class Melee {
  Melee([this.weapon = Weapons.fists]);

  WeaponProfile weapon;
  final PlayerStamina stamina = PlayerStamina();

  // ── Números de §4.2–4.4 ──
  static const chargeStart = 0.28, chargeFull = 0.9;
  static const comboReset = 0.45;
  static const parryCooldown = 0.35;
  static const hurtStagger = 0.25, heavyHurtStagger = 0.6;
  static const blockFrontCos = 0.34; // cono de 140° (sobre el suelo)

  /// (preparación, golpe, reposo) de los tres débiles y del fuerte.
  static const timings = <SwingKind, (double, double, double)>{
    // §18.8: fases legibles (antes 0,10/0,08: «apenas se mueve»).
    SwingKind.light1: (0.14, 0.12, 0.24),
    SwingKind.light2: (0.14, 0.12, 0.24),
    SwingKind.light3: (0.18, 0.12, 0.30),
    SwingKind.heavy: (0.12, 0.16, 0.45),
  };

  MeleePhase phase = MeleePhase.idle;
  SwingKind swing = SwingKind.light1;

  /// Segundos dentro de la fase actual.
  double t = 0;

  /// El próximo débil del combo (0–2).
  int combo = 0;

  /// Carga del fuerte en curso o del último fuerte (0–1).
  double charge = 0;

  /// Tambaleado (no ataca). Con la guardia rota tampoco bloquea.
  double stagger = 0;
  bool guardBroken = false;

  bool _attackWas = false;
  double _hold = 0;
  bool _queued = false, _wantHeavy = false;
  double _idle = 0;
  double _sinceBlockRelease = double.infinity;
  bool _parryArmed = false;

  /// Avanza [dt] con los botones de este paso. Devuelve el golpe si en
  /// este paso empezó a cortar.
  MeleeStrike? step(double dt, {required bool attack, required bool block}) {
    MeleeStrike? out;
    stamina.step(dt, blocking: phase == MeleePhase.blocking);
    _sinceBlockRelease += dt;
    final pressed = attack && !_attackWas;
    final released = !attack && _attackWas;
    _attackWas = attack;
    if (attack) _hold += dt;

    // Tambaleado: cuenta y no deja hacer nada (salvo bloquear si no fue
    // la guardia rota).
    if (stagger > 0) {
      stagger -= dt;
      if (stagger > 0) {
        if (block && !guardBroken) {
          stagger = 0;
        } else {
          phase = MeleePhase.staggered;
          if (pressed) _hold = 0;
          return null;
        }
      }
      stagger = 0;
      guardBroken = false;
      phase = MeleePhase.idle;
      t = 0;
    }

    // Bloqueo: desde quieto, el reposo o la carga.
    final canGuard =
        phase == MeleePhase.idle ||
        phase == MeleePhase.recover ||
        phase == MeleePhase.charging ||
        phase == MeleePhase.blocking;
    if (block && canGuard && !weapon.isBow) {
      if (phase != MeleePhase.blocking) {
        phase = MeleePhase.blocking;
        t = 0;
        _parryArmed = _sinceBlockRelease >= parryCooldown;
        _queued = false;
        _wantHeavy = false;
      }
    } else if (phase == MeleePhase.blocking) {
      phase = MeleePhase.idle;
      t = 0;
      _sinceBlockRelease = 0;
    }

    if (pressed) _hold = 0;
    if (phase != MeleePhase.blocking && !weapon.isBow) {
      final busy =
          phase == MeleePhase.windup ||
          phase == MeleePhase.active ||
          phase == MeleePhase.recover;
      // Mantener: carga (o la pide para después del golpe en curso).
      if (attack && _hold >= chargeStart) {
        if (phase == MeleePhase.idle && stamina.canAct) {
          phase = MeleePhase.charging;
          t = 0;
        } else if (busy) {
          _wantHeavy = true;
        }
      }
      if (released) {
        if (phase == MeleePhase.charging) {
          charge = ((_hold - chargeStart) / (chargeFull - chargeStart)).clamp(
            0.0,
            1.0,
          );
          stamina.spend(PlayerStamina.heavyCost(charge) * weapon.staminaMult);
          _start(SwingKind.heavy);
        } else if (_hold < chargeStart) {
          if (phase == MeleePhase.idle) {
            if (stamina.canAct) _startLight();
          } else if (busy && swing != SwingKind.heavy) {
            _queued = true;
          }
        }
        _wantHeavy = false;
      }
    }

    // Cargar el fuerte gasta mientras (§4.1); agotado, sale con la carga
    // que tenía.
    if (phase == MeleePhase.charging) {
      stamina.drain(PlayerStamina.heavyHold * weapon.staminaMult, dt);
      if (stamina.exhausted) {
        charge = ((_hold - chargeStart) / (chargeFull - chargeStart)).clamp(
          0.0,
          1.0,
        );
        _start(SwingKind.heavy);
        _wantHeavy = false;
      }
    }

    // Avanza la fase.
    t += dt;
    final (w, a, r) = _timing(swing);
    switch (phase) {
      case MeleePhase.windup:
        if (t >= w) {
          phase = MeleePhase.active;
          t -= w;
          out = _strike();
        }
      case MeleePhase.active:
        if (t >= a) {
          phase = MeleePhase.recover;
          t -= a;
        }
      case MeleePhase.recover:
        if (t >= r) {
          phase = MeleePhase.idle;
          t = 0;
          _idle = 0;
          if (_wantHeavy && attack && stamina.canAct) {
            phase = MeleePhase.charging;
          } else if (_queued) {
            _queued = false;
            if (stamina.canAct) _startLight();
          }
          _wantHeavy = false;
        }
      case MeleePhase.idle:
        _idle += dt;
        if (_idle > comboReset) combo = 0;
      case MeleePhase.charging:
      case MeleePhase.blocking:
      case MeleePhase.staggered:
        break;
    }
    return out;
  }

  void _startLight() {
    stamina.spend(
      (combo == 2 ? PlayerStamina.thrustCost : PlayerStamina.lightCost) *
          weapon.staminaMult,
    );
    _start(SwingKind.values[combo]);
    combo = (combo + 1) % 3;
    charge = 0;
  }

  void _start(SwingKind k) {
    swing = k;
    phase = MeleePhase.windup;
    t = 0;
    _queued = false;
    if (k == SwingKind.heavy) combo = 0;
  }

  (double, double, double) _timing(SwingKind k) {
    final (w, a, r) = timings[k]!;
    final s = weapon.speed;
    return (w / s, a / s, r / s);
  }

  MeleeStrike _strike() => switch (swing) {
    SwingKind.light1 || SwingKind.light2 => MeleeStrike(swing, 1.0, 1.0, 0),
    SwingKind.light3 => MeleeStrike(swing, 1.4, 1.6, 0),
    SwingKind.heavy => MeleeStrike(swing, 2.2 * (1 + 0.5 * charge), 3, charge),
  };

  /// Duración de la fase actual (para la pose).
  double get phaseDuration {
    final (w, a, r) = _timing(swing);
    return switch (phase) {
      MeleePhase.windup => w,
      MeleePhase.active => a,
      MeleePhase.recover => r,
      MeleePhase.charging => chargeFull - chargeStart,
      _ => 1,
    };
  }

  /// Progreso 0–1 dentro de la fase actual.
  double get progress => (t / phaseDuration).clamp(0.0, 1.0);

  /// Carga mientras se mantiene (para la pose y la mira).
  double get chargeNow => phase == MeleePhase.charging
      ? ((_hold - chargeStart) / (chargeFull - chargeStart)).clamp(0.0, 1.0)
      : 0;

  bool get blocking => phase == MeleePhase.blocking;

  /// Puede esquivar: le queda estamina y no tiene la guardia rota (§4.7).
  bool get canDodge => stamina.canAct && !(guardBroken && stagger > 0);

  /// Empezó una esquiva: gasta su estamina (§4.1). Cancela el reposo de
  /// un golpe o la carga del fuerte (§17.8: dominar es cortar a tiempo);
  /// la preparación y el golpe ya no se cortan.
  void dodged() {
    stamina.spend(PlayerStamina.dodgeCost);
    if (phase == MeleePhase.recover || phase == MeleePhase.charging) {
      phase = MeleePhase.idle;
      t = 0;
      _queued = false;
      _wantHeavy = false;
    }
  }

  /// Cuánto camina mientras (carga 60 %, bloqueo 50 %).
  double get moveFactor =>
      switch (phase) {
        MeleePhase.charging => 0.6,
        MeleePhase.blocking => 0.5,
        _ => 1.0,
      } *
      (stamina.exhausted ? PlayerStamina.exhaustedWalk : 1.0);

  /// Cuánto hace que alzaste la guardia (s de juego), o null si no
  /// bloqueas; y si el parry está armado (§18.15, el registro de F8).
  double? get guardFor => phase == MeleePhase.blocking ? t : null;
  bool get parryArmed => _parryArmed;

  /// Un golpe de una salvaje llega. [frontal]: dentro del cono de 140° de
  /// donde miras (sobre el suelo). [weight]: el peso del golpe (§8.2). [relief]: la Pluma
  /// ligera (0,3). Aplica el tambaleo y la postura.
  GuardResult receive({
    required bool frontal,
    required double weight,
    double relief = 0,
  }) {
    if (phase == MeleePhase.blocking && frontal) {
      if (_parryArmed && weapon.parryWindow > 0 && t <= weapon.parryWindow) {
        stamina.parry();
        _parryArmed = false;
        return GuardResult.parried;
      }
      if (stamina.block(weight * weapon.blockStamina, relief: relief)) {
        _stagger(PlayerStamina.brokenStagger, broken: true);
        return GuardResult.guardBroken;
      }
      return GuardResult.blocked;
    }
    _stagger(weight >= 1.5 ? heavyHurtStagger : hurtStagger);
    return GuardResult.hit;
  }

  void _stagger(double s, {bool broken = false}) {
    stagger = math.max(stagger, s);
    guardBroken = guardBroken || broken;
    phase = MeleePhase.staggered;
    t = 0;
    _queued = false;
    _wantHeavy = false;
  }

  /// Si un golpe desde [dirToAttacker] (normalizado, del jugador hacia la
  /// salvaje) entra en el cono del bloqueo mirando a [look].
  static bool frontal(
    double lookX,
    double lookY,
    double lookZ,
    double toX,
    double toY,
    double toZ,
  ) => lookX * toX + lookY * toY + lookZ * toZ >= blockFrontCos;

  /// El daño que pasa de un golpe de [damage] según el resultado.
  double damageThrough(GuardResult r, double damage) => switch (r) {
    GuardResult.hit => damage,
    GuardResult.blocked || GuardResult.guardBroken => damage * weapon.blockPass,
    GuardResult.parried => 0,
  };

  Map<String, Object> toJson() => {
    'w': weapon.id,
    'ph': phase.index,
    'sw': swing.index,
    't': t,
    'c': combo,
    'ch': charge,
    'st': stagger,
    'gb': guardBroken,
    'po': stamina.toJson(),
  };

  factory Melee.fromJson(Map<String, Object?> j) {
    final m = Melee(Weapons.of(j['w'] as String?))
      ..phase = MeleePhase.values[(j['ph'] as num?)?.toInt() ?? 0]
      ..swing = SwingKind.values[(j['sw'] as num?)?.toInt() ?? 0]
      ..t = (j['t'] as num?)?.toDouble() ?? 0
      ..combo = (j['c'] as num?)?.toInt() ?? 0
      ..charge = (j['ch'] as num?)?.toDouble() ?? 0
      ..stagger = (j['st'] as num?)?.toDouble() ?? 0
      ..guardBroken = j['gb'] == true;
    m.stamina.readJson((j['po'] as Map?)?.cast<String, Object?>() ?? const {});
    return m;
  }
}
