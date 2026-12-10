import 'package:vector_math/vector_math.dart';

import '../../fishing/domain/fishing_minigame.dart';
import '../domain/sfx_rules.dart';
import 'music_controller.dart';

/// La puerta de los efectos para el resto del juego (`audio.md` §10).
/// Todo se sintetiza en el isolate de la música; si todavía no arrancó,
/// los efectos se pierden sin error.
abstract final class GameSounds {
  /// ¿Hay hierba alta o arbustos a menos de [radius] u de [p]? Lo pone
  /// el campamento (sus nodos de recursos); null: solo cuenta el bioma.
  static bool Function(Vector3 p, double radius)? tallPlantsNear;

  /// El viento donde está el jugador (§9.5): [gust] la ráfaga que pasa
  /// (0..1, la misma que se ve en el pasto y los hilos) y [base] la
  /// fuerza del viento del clima (0 calma, 1 tormenta). Lo pone el clima;
  /// null: el reloj propio de brisas (`Breeze.at`) y base 0.
  static ({double gust, double base}) Function(Vector3 p, double time)?
      windAt;

  /// Una pisada de coloso a [distance] u del viajero (§10.6). [size]:
  /// tamaño relativo (1 el coloso normal). Llamar una vez por pisada; el
  /// sonido ya trae su retraso por distancia.
  static void colossusStep({required double distance, double size = 1}) {
    final e = SfxRules.colossusStep(distance, size);
    if (e != null) MusicController.playSfx(e);
  }

  /// Un sonido del combate (§10.8.1): silbido, impactos, metal, parry y
  /// roce de la esquiva. [pitch] < 1 suena más grave (el fuerte).
  static void combat(SfxKind kind, {double gain = 1, double pitch = 1}) =>
      MusicController.playSfx(SfxEvent(kind, gain: gain, pitch: pitch));

  /// Cualquier efecto ya armado (los de `world_sounds.dart`).
  static void play(SfxEvent e) => MusicController.playSfx(e);

  /// La pesca del jugador (§10.9.3): el sedal al lanzar y el «plop» del
  /// corcho al caer al agua (en tierra no suena: se pierde el lance).
  static void fishPhase(FishPhase from, FishPhase to) {
    if (to == FishPhase.flying) {
      MusicController.playSfx(const SfxEvent(SfxKind.lineCast));
    } else if (from == FishPhase.flying && to == FishPhase.waiting) {
      MusicController.playSfx(const SfxEvent(SfxKind.bobberPlop, gain: 0.8));
    }
  }

  /// Conecta los avisos de otras features (la pesca).
  static void install() => FishingMinigame.onPhase = fishPhase;

  /// Algo entró a la mochila (§10.5).
  static void pickup() =>
      MusicController.playSfx(const SfxEvent(SfxKind.pickup));
}
