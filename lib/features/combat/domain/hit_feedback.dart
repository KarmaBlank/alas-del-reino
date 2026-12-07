import '../../creatures/domain/creature_family.dart';
import 'melee.dart';

/// De qué está hecho lo que golpeas (`combate.md` §4.6): elige el
/// sonido del impacto.
enum HitMaterial { flesh, hard, wet }

/// El feedback de un golpe que conecta o no (`combate.md` §4.6): parón,
/// temblor, retroceso y material. Dart puro.
abstract final class HitFeedback {
  /// El material del cuerpo de una criatura.
  static HitMaterial materialOf(BodyPlan plan, List<CreatureElement> elements) {
    if (plan == BodyPlan.fish || plan == BodyPlan.manta) return HitMaterial.wet;
    final first = elements.isEmpty ? null : elements.first;
    if (first == CreatureElement.water) return HitMaterial.wet;
    if (first == CreatureElement.stone || first == CreatureElement.earth) {
      return HitMaterial.hard;
    }
    if (plan == BodyPlan.serpent || plan == BodyPlan.tentacled) {
      return HitMaterial.hard;
    }
    return HitMaterial.flesh;
  }

  /// Cuánto se congela el mundo al conectar (s, §4.6.1): el fuerte sube
  /// con la carga hasta 90 ms.
  static double hitStop(SwingKind k, {double charge = 0}) => switch (k) {
    SwingKind.light1 || SwingKind.light2 => 0.055,
    SwingKind.light3 => 0.065,
    SwingKind.heavy => 0.075 + 0.015 * charge.clamp(0.0, 1.0),
  };

  /// Cuánto retrocede la cabeza de la criatura (pico, × su tamaño).
  static double recoil(SwingKind k) => switch (k) {
    SwingKind.light1 || SwingKind.light2 => 0.12,
    SwingKind.light3 => 0.18,
    SwingKind.heavy => 0.28,
  };

  /// El retroceso de una flecha o un hechizo (a tope, el doble).
  static double recoilRanged(double charge) => charge >= 0.95 ? 0.2 : 0.1;

  /// Pausa al recibir un golpe y al bloquearlo (s).
  static const hurtStop = 0.06, blockStop = 0.04;

  /// La sacudida al recibir [damage] (rad): sube con el daño, con tope.
  static double hurtKick(double damage) =>
      (0.015 + 0.0015 * damage).clamp(0.015, 0.06);

  /// Cuánto dura el rebote del arma al conectar y el desacomodo de la
  /// mano al recibir (s).
  static const bounceTime = 0.15, knockTime = 0.25;

  /// El temblor de cámara (giro, cabeceo) en rad.
  static (double, double) kick(SwingKind k) => switch (k) {
    SwingKind.light1 => (0.02, 0.012),
    SwingKind.light2 => (-0.02, 0.012),
    SwingKind.light3 => (0.0, 0.02),
    SwingKind.heavy => (0.05, 0.03),
  };

  /// Cuánto retrocede la salvaje (u).
  static double knockback(SwingKind k) => switch (k) {
    SwingKind.light1 || SwingKind.light2 => 0.4,
    SwingKind.light3 => 0.6,
    SwingKind.heavy => 1.0,
  };

  /// La cámara lenta del parry: (segundos, escala del tiempo).
  static const parrySlow = (0.2, 0.25);

  /// El destello del parry (s).
  static const parryFlash = 0.15;
}
