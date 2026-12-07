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

  /// Cuánto se congela el mundo al conectar (s).
  static double hitStop(SwingKind k) => switch (k) {
    SwingKind.light1 || SwingKind.light2 => 0.045,
    SwingKind.light3 => 0.055,
    SwingKind.heavy => 0.07,
  };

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
  static const parrySlow = (0.1, 0.25);

  /// El destello del parry (s).
  static const parryFlash = 0.15;
}
