import 'companion.dart';
import 'creature_gear.dart';
import 'creature_upgrades.dart';

/// Lo que suman las mejoras y el equipo de una compañera
/// (`criaturas.md` §17.6, §17.7): multiplicadores que leen el combate y
/// las monturas. Todos valen 1 sin nada. Dart puro.
class CompanionBoosts {
  const CompanionBoosts({
    this.vigor = 1,
    this.damage = 1,
    this.damageTaken = 1,
    this.speed = 1,
    this.stamina = 1,
    this.staminaRegen = 1,
    this.abilityCharge = 1,
    this.recovery = 1,
  });

  /// Aguante máximo en pelea.
  final double vigor;

  /// Daño de sus técnicas (a pie, montada y la que sueltas).
  final double damage;

  /// Daño que recibe.
  final double damageTaken;

  /// Rapidez al correr y montada.
  final double speed;

  /// Estamina máxima de montura.
  final double stamina;

  /// × de la recarga de la estamina montada (silla de juncos: 1,25).
  final double staminaRegen;

  /// Carga de la habilidad que sueltas (Q).
  final double abilityCharge;

  /// Recuperación de aguante fuera de pelea.
  final double recovery;

  static CompanionBoosts of(Companion c) {
    const k = CreatureUpgrades.perRank;
    final u = c.upgrades;
    final rv = u.rank(CreatureStat.vigor);
    final rs = u.rank(CreatureStat.strength);
    final rg = u.rank(CreatureStat.guard);
    final rq = u.rank(CreatureStat.speed);
    final saddle = c.gear[CreatureSlot.saddle];
    final armor = c.gear[CreatureSlot.armor];
    final charm = c.gear[CreatureSlot.charm];
    var taken = 1 - k * rg;
    if (armor == CreatureGear.testeraCorteza) taken *= 0.9;
    if (armor == CreatureGear.petoEscamas) taken *= 0.8;
    var speed = 1 + k * rq;
    if (saddle == CreatureGear.sillaViaje) speed *= 1.08;
    if (armor == CreatureGear.petoEscamas) speed *= 0.95;
    return CompanionBoosts(
      vigor: 1 + k * rv,
      damage: (1 + k * rs) * (charm == CreatureGear.cintaRoja ? 1.1 : 1),
      damageTaken: taken,
      speed: speed,
      stamina: (1 + k * rv) * (saddle == CreatureGear.sillaCuero ? 1.15 : 1),
      staminaRegen: saddle == CreatureGear.sillaJuncos ? 1.25 : 1,
      abilityCharge: (1 + k * rq) * (charm == CreatureGear.cascabel ? 1.2 : 1),
      recovery: charm == CreatureGear.semillaViva ? 2 : 1,
    );
  }
}
