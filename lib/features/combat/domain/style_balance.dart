import 'bow.dart';
import 'combat_items.dart';
import 'fixed_step.dart';
import 'melee.dart';
import 'posture.dart';
import 'spells.dart';
import 'weapons.dart';

/// Los cuatro estilos de pelea (`combate.md` §17.8).
enum FightStyle { swordShield, greatsword, bow, staff }

/// Cuánto daño sostiene cada estilo (`combate.md` §17.8): se simula con
/// las clases de verdad ([Melee], [BowDraw], [SpellHand]) a paso fijo,
/// contra un blanco quieto al alcance, sin defensa ni afinidad, jugando
/// bien (el mejor de los ritmos de cada estilo). Lo usa el test que pide
/// que ningún estilo se aleje más de ±15 % de la media.
abstract final class StyleBalance {
  /// Segundos de la prueba: incluye agotarse y recuperar.
  static const seconds = 30.0;

  static const dt = CombatStep.dt;

  /// Daño por segundo sostenido de [s] en [seconds].
  static double dps(FightStyle s) => switch (s) {
    FightStyle.swordShield => _melee(CombatItems.espadaEscudo),
    FightStyle.greatsword => _melee(CombatItems.mandoble),
    FightStyle.bow => _bow(),
    FightStyle.staff => _staff(),
  };

  /// Lo mejor de: débiles seguidos o fuertes cargados a tope.
  static double _melee(String id) =>
      [_meleeLight(id), _meleeHeavy(id)].reduce((a, b) => a > b ? a : b);

  static double _meleeLight(String id) {
    final w = Weapons.of(id);
    final m = Melee(w);
    var dmg = 0.0;
    final n = (seconds / dt).round();
    for (var i = 0; i < n; i++) {
      // Toques cortos uno tras otro: el combo de débiles.
      final s = m.step(dt, attack: i.isEven, block: false);
      if (s != null) dmg += w.damage * s.damageMult;
    }
    return dmg / seconds;
  }

  static double _meleeHeavy(String id) {
    final w = Weapons.of(id);
    final m = Melee(w);
    var dmg = 0.0;
    var held = 0.0;
    final n = (seconds / dt).round();
    for (var i = 0; i < n; i++) {
      final hold = m.phase == MeleePhase.idle || m.phase == MeleePhase.charging
          ? held < Melee.chargeFull + dt
          : false;
      held = hold ? held + dt : 0;
      final s = m.step(dt, attack: hold, block: false);
      if (s != null) dmg += w.damage * s.damageMult;
    }
    return dmg / seconds;
  }

  /// Arco: tensa a tope y suelta; tensar gasta estamina (§4.1), así que
  /// cuando se agota espera a recuperarla.
  static double _bow() {
    final b = BowDraw();
    final st = PlayerStamina();
    var dmg = 0.0;
    final n = (seconds / dt).round();
    var held = 0.0;
    for (var i = 0; i < n; i++) {
      st.step(dt);
      final hold = !st.exhausted && held < BowDraw.fullTime + dt;
      held = hold ? held + dt : 0;
      final shot = b.step(dt, attack: hold, stamina: st);
      if (shot != null) dmg += ArrowFlight.damageFor(shot);
    }
    return dmg / seconds;
  }

  /// Bastón: lanza el mejor hechizo de daño activo a carga completa
  /// mientras alcance el maná; sin maná, pincha (y el golpe devuelve
  /// maná, §17.5).
  static double _staff() {
    final w = Weapons.of(CombatItems.baston);
    final best = Spells.active
        .where((s) => s.kind == SpellKind.damage)
        .reduce((a, b) => Spells.damageOf(a, 1) / a.mana >
                Spells.damageOf(b, 1) / b.mana
            ? a
            : b);
    final m = Melee(w);
    final hand = SpellHand();
    final mana = Mana();
    var dmg = 0.0;
    var held = 0.0;
    var poking = 0;
    final n = (seconds / dt).round();
    for (var i = 0; i < n; i++) {
      final can = mana.value + 1e-9 >= best.mana;
      final cast = hand.charging || (can && m.phase == MeleePhase.idle);
      if (cast) {
        final hold = held < 1 + dt;
        held = hold ? held + dt : 0;
        final c = hand.step(dt, attack: hold, block: false, spell: best, mana: mana);
        m.step(dt, attack: false, block: false);
        if (c != null) dmg += Spells.damageOf(best, c.charge, power: w.spellPower);
      } else {
        held = 0;
        hand.step(dt, attack: false, block: false, spell: best, mana: mana);
        final s = m.step(dt, attack: (poking++).isEven, block: false);
        if (s != null) {
          dmg += w.damage * s.damageMult;
          mana.onHit();
        }
      }
    }
    return dmg / seconds;
  }
}
