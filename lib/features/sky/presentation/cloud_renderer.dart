import 'package:flutter_scene/scene.dart';
import 'package:vector_math/vector_math.dart' as vm;

import '../domain/cloud_wake.dart';
import 'cel_style.dart';

import '../../../app/render_layers.dart';
import '../domain/cloud_field.dart';

/// Dibuja la capa de nubes con `assets/materials/clouds.fmat`.
///
/// Una esfera chiquita pegada a la cámara cubre toda la pantalla; el
/// shader recorre el rayo de cada píxel por la capa de nubes. Va en su
/// propia capa de dibujo para que el espejo del agua no la capture.
class CloudRenderer {
  CloudRenderer._(this.field, this._material, this.root);

  static Future<CloudRenderer> create(CloudField field) async {
    final material = await loadFmatMaterial('assets/materials/clouds.fmat');
    material.parameters
      ..setVec4(
        'shell',
        vm.Vector4(
          field.innerRadius,
          field.outerRadius,
          field.seaRadius,
          field.coverage,
        ),
      )
      ..setVec4(
        'scales',
        vm.Vector4(field.coverageScale, field.shapeScale, 0, 0),
      )
      ..setVec3('wind', CloudField.wind)
      ..setVec3('seed_offset', field.seedOffset);
    final node =
        Node(
            name: 'clouds',
            mesh: Mesh(
              SphereGeometry(radius: 3, segments: 16, rings: 8),
              material,
            ),
          )
          ..shadowCastingMode = ShadowCastingMode.off
          // Después del agua (también transparente): si no, mirando desde
          // arriba de la capa el mar se pintaba encima de la nube y esta
          // solo quedaba sobre la tierra (el dueño, 2026-12-05).
          ..renderOrder = 100
          ..layers = RenderLayers.clouds;
    return CloudRenderer._(field, material, node);
  }

  final CloudField field;
  final PreprocessedMaterial _material;

  /// La esfera de las nubes (se mueve con la cámara).
  final Node root;

  /// Calidad (`render_quality.md`): pasos del rayo más largos (1 = los
  /// de siempre). Va en `scales.z`.
  set stepScale(double v) => _material.parameters.setVec4(
      'scales', vm.Vector4(field.coverageScale, field.shapeScale, v, 0));

  /// Pone la esfera en la cámara y pasa al shader el tiempo, el sol, los
  /// colores del cielo y el rastro del viajero.
  void update({
    required vm.Vector3 camera,
    required double time,
    required vm.Vector3 sunDirection,
    required vm.Vector3 sunColor,
    required vm.Vector3 skyTop,
    required vm.Vector3 skyBottom,
    required List<WakeSegment> wakes,
    vm.Vector3? moonDirection,
    double moonGlow = 0,
  }) {
    root.localTransform = vm.Matrix4.translation(camera);
    final params = _material.parameters
      ..setFloat('time', time)
      ..setVec3('sun_dir', sunDirection)
      ..setVec3('sun_color', sunColor)
      ..setVec3('sky_top', skyTop)
      ..setVec3('sky_bottom', skyBottom)
      // La luna se dibuja en este pase, detrás de las nubes
      // (`lighting.md`, «Noche con luna»).
      ..setFloat('moon_glow', moonGlow)
      // Acuarela (`pulido_visual.md` §2.3): los sliders del panel.
      ..setVec4('paint', CelStyle.cloudParams);
    if (moonDirection != null) params.setVec3('moon_dir', moonDirection);
    // Estelas (`clouds.md` §4.1): los tubos vacíos con grosor 0.
    final zero = vm.Vector4.zero();
    final sizes = List<double>.filled(CloudWakes.maxSegments, 0);
    for (var i = 0; i < CloudWakes.maxSegments; i++) {
      final s = i < wakes.length ? wakes[i] : null;
      params
        ..setVec4('wake${2 * i}', s?.a ?? zero)
        ..setVec4('wake${2 * i + 1}', s?.b ?? zero);
      sizes[i] = s?.size ?? 0;
    }
    for (var k = 0; k < 3; k++) {
      params.setVec4('wake_size$k', vm.Vector4(sizes[4 * k], sizes[4 * k + 1],
          sizes[4 * k + 2], sizes[4 * k + 3]));
    }
    params.setVec4('wake_bounds', CloudWakes.bounds(wakes));
  }
}
