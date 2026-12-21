import 'dart:math' as math;

import 'package:flutter_scene/scene.dart';
import 'package:vector_math/vector_math.dart' as vm;

import '../domain/cloud_field.dart';

/// Pasa a un material con `CloudShadow` (terreno, hierba) la capa de nubes
/// para que sus sombras caigan en el mismo lugar que las nubes que se ven.
void setCloudShadowParams(PreprocessedMaterial material, CloudField field) {
  TitanGroundShadow.register(material);
  material.parameters
    ..setVec4(
      'cloud_shell',
      vm.Vector4(
        field.innerRadius,
        field.outerRadius,
        field.seaRadius,
        field.coverage,
      ),
    )
    ..setFloat('cloud_scale', field.coverageScale)
    ..setVec3('cloud_wind', CloudField.wind)
    ..setVec3('cloud_seed', field.seedOffset);
}

/// La sombra del titán del cielo en el suelo (`colosales.md` §12.3): la
/// suman a la de las nubes los mismos materiales (`TitanGroundShadow` en
/// sus `.fmat`). Cada material que recibe la capa de nubes queda anotado
/// y [set] le pasa la sombra (solo si cambió).
abstract final class TitanGroundShadow {
  static final List<WeakReference<PreprocessedMaterial>> _targets = [];
  static final Expando<bool> _known = Expando('sombra-titan');
  static final vm.Vector4 _ground = vm.Vector4(0, 1, 0, 0);
  static final vm.Vector4 _axis = vm.Vector4(0, 0, 1, 0);

  /// `--sombra-titan-roja` (`colosales.md` §12.7): pinta la mancha de rojo
  /// puro en el suelo, para ver si llega al material sin depender de la
  /// luz.
  static bool debugRed = false;

  /// `--sombra-titan-suave`: el perfil de antes (sin núcleo ni borde, sin
  /// bajar el relleno), para fotos lado a lado. Va en la fuerza + 2.
  static bool oldProfile = false;

  /// La sombra en el agua (`water.md` §18): 0 sin, 1 el color, 2 además
  /// sin el brillo del sol. `--sombra-agua N` para fotos lado a lado.
  static int waterStage = 2;

  static void register(PreprocessedMaterial m) {
    if (_known[m] == true) return;
    _known[m] = true;
    _targets.add(WeakReference(m));
    _apply(m);
  }

  /// [center]: dirección del centro (unitaria); [radius] en u (0: sin
  /// sombra); [forward]: rumbo (tangente, unitario); [strength]: cuánto
  /// oscurece en el centro (1 = como bajo una nube).
  static void set(
    vm.Vector3 center,
    double radius,
    vm.Vector3 forward,
    double strength,
  ) {
    final g = vm.Vector4(center.x, center.y, center.z, radius);
    // Prueba: fuerza en negativo = la mancha en rojo puro (los `.fmat`
    // usan el valor absoluto para oscurecer).
    final a = vm.Vector4(
      forward.x,
      forward.y,
      forward.z,
      (debugRed ? -1 : 1) *
          (oldProfile
              ? strength + 2
              : (debugRed ? math.max(strength, 0.001) : strength)),
    );
    if ((g - _ground).length2 < 1e-12 && (a - _axis).length2 < 1e-12) {
      return;
    }
    _ground.setFrom(g);
    _axis.setFrom(a);
    _targets.removeWhere((w) => w.target == null);
    for (final w in _targets) {
      final m = w.target;
      if (m != null) _apply(m);
    }
  }

  /// Sin sombra.
  static void clear() => set(vm.Vector3(0, 1, 0), 0, vm.Vector3(0, 0, 1), 0);

  static void _apply(PreprocessedMaterial m) {
    final p = m.parameters;
    if (!p.hasParameter('titan_ground')) return;
    if (p.hasParameter('water_shadow')) {
      p.setFloat('water_shadow', waterStage.toDouble());
    }
    p
      ..setVec4('titan_ground', _ground)
      ..setVec4('titan_ground_axis', _axis);
  }
}
