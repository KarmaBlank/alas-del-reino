import 'package:vector_math/vector_math.dart';

import '../domain/sfx_rules.dart';
import 'music_controller.dart';

/// La puerta de los efectos para el resto del juego (`audio.md` §10).
/// Todo se sintetiza en el isolate de la música; si todavía no arrancó,
/// los efectos se pierden sin error.
abstract final class GameSounds {
  /// ¿Hay hierba alta o arbustos a menos de [radius] u de [p]? Lo pone
  /// el campamento (sus nodos de recursos); null: solo cuenta el bioma.
  static bool Function(Vector3 p, double radius)? tallPlantsNear;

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

  /// Algo entró a la mochila (§10.5).
  static void pickup() =>
      MusicController.playSfx(const SfxEvent(SfxKind.pickup));
}
