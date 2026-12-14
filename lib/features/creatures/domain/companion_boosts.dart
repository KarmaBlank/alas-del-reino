import 'companion.dart';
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
    this.sprintCost = 1,
    this.glideSink = 1,
    this.swimSpeed = 1,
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

  /// × de la estamina del impulso (silla de montura: 0,85).
  final double sprintCost;

  /// × de lo que cae planeando (amuleto de planeo, arnés).
  final double glideSink;

  /// × de la rapidez nadando (aletas).
  final double swimSpeed;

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
    // El equipo (`fauna_por_planeta.md` §5): todo lo puesto, multiplicado.
    final fx = c.gear.effects;
    return CompanionBoosts(
      vigor: 1 + k * rv,
      damage: (1 + k * rs) * fx.damage,
      damageTaken: (1 - k * rg) * fx.damageTaken,
      speed: (1 + k * rq) * fx.speed,
      stamina: (1 + k * rv) * fx.maxStamina,
      staminaRegen: fx.staminaRegen,
      sprintCost: fx.sprintCost,
      glideSink: fx.glideSink,
      swimSpeed: fx.swimSpeed,
      abilityCharge: (1 + k * rq) * fx.abilityCharge,
      recovery: fx.recovery,
    );
  }
}
