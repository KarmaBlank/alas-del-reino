import 'package:flutter_scene/scene.dart';
import 'package:vector_math/vector_math.dart' as vm;

/// Ajustes del cel shading (`lighting.md`): los usan el terreno, las rocas,
/// los árboles y el pasto (`Light()` de sus `.fmat`). Se cambian en vivo
/// desde el panel de ajustes.
class CelStyle {
  /// 0 = luz realista (degradé), 1 = cel shading completo.
  static double strength = 1.0;

  /// Ancho del borde entre luz y sombra (0,005 duro … 0,2 suave).
  static double softness = 0.1;

  /// Brillo de la franja intermedia, cerca del borde (0,3 … 1).
  static double midTone = 0.6;

  /// Fuerza del sol frente a la sombra (0,4 … 1,6).
  static double sunGain = 0.8;

  /// Cuánto se enfría el color de la sombra (0 gris, 1 azul lavanda).
  static double shadowCool = 0.7;

  /// Colores planos (Wind Waker): 0 con moteado y vetas, 1 liso.
  static double flatColors = 0.6;

  /// Brillo de contorno (BotW) en las siluetas al sol.
  static double rim = 0.25;

  /// Acuarela (`pulido_visual.md` §2.3): cuánto se corre el borde
  /// luz/sombra con un ruido fijo al mundo (bandas que respiran).
  static double breathe = 0.6;

  /// Pigmento que se junta donde cambia el tono (borde oscuro).
  static double pigment = 0.6;

  /// Textura de papel y granulado en las sombras.
  static double paper = 0.5;

  /// La sombra toma el color propio (lavado húmedo).
  static double bleed = 0.5;

  /// Nubes blandas: bultos grandes sin el detalle fino (estilo TotK).
  static double cloudSoft = 0.6;

  /// Nubes cálidas: sol dorado y sombra azul.
  static double cloudWarm = 0.7;

  /// Lo que recibe el shader de nubes (`paint` del pase de nubes, `shaders/clouds_raymarch.frag`).
  static vm.Vector4 get cloudParams => vm.Vector4(cloudSoft, cloudWarm, 0, 0);

  /// Vuelve todo a los valores con los que se diseñó el juego.
  static void reset() {
    strength = 1.0;
    softness = 0.1;
    midTone = 0.6;
    sunGain = 0.8;
    shadowCool = 0.7;
    flatColors = 0.6;
    rim = 0.25;
    breathe = 0.6;
    pigment = 0.6;
    paper = 0.5;
    bleed = 0.5;
    cloudSoft = 0.6;
    cloudWarm = 0.7;
    changed();
  }

  /// Cuenta los cambios: los renderers vuelven a pasar los valores solo
  /// cuando cambió algo.
  static int version = 0;

  static void changed() => version++;

  /// Pasa los ajustes a un material con los parámetros `cel*`.
  static void applyTo(PreprocessedMaterial material) {
    material.parameters
      ..setFloat('cel', strength)
      ..setFloat('cel_soft', softness)
      ..setFloat('cel_mid', midTone)
      ..setFloat('cel_gain', sunGain)
      ..setFloat('cel_flat', flatColors)
      ..setFloat('cel_rim', rim)
      ..setVec4('cel_wc', vm.Vector4(breathe, pigment, paper, bleed))
      ..setVec3(
        'cel_shadow',
        vm.Vector3(1 - 0.55 * shadowCool, 1 - 0.4 * shadowCool,
            1 - 0.02 * shadowCool),
      );
  }
}
