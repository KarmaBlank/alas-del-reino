import 'package:flutter_scene/scene.dart';
import 'package:vector_math/vector_math.dart' as vm;

import '../domain/cloud_wake.dart';
import 'cel_style.dart';
import 'cloud_pass.dart';

import '../../../app/render_layers.dart';
import '../domain/cloud_field.dart';

/// Dibuja la capa de nubes.
///
/// Normalmente con [CloudPass]: el rayo corre a media resolución en un
/// pase de pantalla y se pega sobre la escena (`clouds.md` §3). Si ese
/// pase no carga, con `assets/materials/clouds.fmat` como antes: una
/// esfera chiquita pegada a la cámara cubre toda la pantalla y el shader
/// recorre el rayo de cada píxel. Va en su propia capa de dibujo para que
/// el espejo del agua no la capture.
class CloudRenderer {
  CloudRenderer._(this.field, this._material, this.root, this._pass);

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
    final pass = await CloudPass.load();
    final renderer = CloudRenderer._(field, material, node, pass);
    if (pass != null) {
      node.visible = false;
      pass.onFailed = renderer._onPassFailed;
      renderer
        .._putInfo(0, renderer._shell)
        .._putInfo(1, vm.Vector4(field.coverageScale, field.shapeScale, 0, 0))
        .._putInfo3(2, CloudField.wind)
        .._putInfo3(3, field.seedOffset)
        // misc: x tiempo, y far_fade (el valor por omisión del material).
        .._putInfo(9, vm.Vector4(0, 1200, 0, 0));
    }
    return renderer;
  }

  vm.Vector4 get _shell => vm.Vector4(
        field.innerRadius,
        field.outerRadius,
        field.seaRadius,
        field.coverage,
      );

  void _putInfo(int slot, vm.Vector4 v) {
    final info = _pass!.info;
    info[slot * 4] = v.x;
    info[slot * 4 + 1] = v.y;
    info[slot * 4 + 2] = v.z;
    info[slot * 4 + 3] = v.w;
  }

  void _putInfo3(int slot, vm.Vector3 v, [double w = 0]) =>
      _putInfo(slot, vm.Vector4(v.x, v.y, v.z, w));

  /// Las pone en la escena (la esfera y, si cargó, el pase).
  void addTo(Scene scene) {
    scene.add(root);
    final pass = _pass;
    if (pass != null) scene.addRenderPass(pass);
  }

  /// Las saca de la escena.
  void removeFrom(Scene scene) {
    scene.remove(root);
    final pass = _pass;
    if (pass != null) scene.removeRenderPass(pass);
  }

  /// Si el pase falló al dibujar, vuelve a la esfera de siempre.
  void _onPassFailed() => root.visible = _visible;

  bool _visible = true;

  /// Si se dibujan (para medir con `WL_SIN=nubes`).
  set visible(bool v) {
    _visible = v;
    if (hasHalfResolution && halfResolution) {
      _pass!.enabled = v;
    } else {
      root.visible = v;
    }
  }

  /// Si el pase de media resolución cargó.
  bool get hasHalfResolution => _pass != null && !_pass.failed;

  /// Si se dibujan con el pase de media resolución (true) o con el
  /// material de siempre (false). F9 lo alterna para comparar.
  bool get halfResolution => hasHalfResolution && _half;
  bool _half = true;
  set halfResolution(bool v) {
    if (!hasHalfResolution) return;
    _half = v;
    _pass!.enabled = v && _visible;
    root.visible = !v && _visible;
  }

  final CloudField field;
  final PreprocessedMaterial _material;
  final CloudPass? _pass;

  /// La esfera de las nubes (se mueve con la cámara).
  final Node root;

  /// Calidad (`render_quality.md`): pasos del rayo más largos (1 = los
  /// de siempre). Va en `scales.z`.
  set stepScale(double v) {
    final scales = vm.Vector4(field.coverageScale, field.shapeScale, v, 0);
    _material.parameters.setVec4('scales', scales);
    if (_pass != null) _putInfo(1, scales);
  }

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
    if (_pass != null) {
      _putInfo3(4, sunDirection);
      _putInfo3(5, sunColor);
      _putInfo3(6, skyTop);
      _putInfo3(7, skyBottom);
      _putInfo3(8, moonDirection ?? _lastMoon, moonGlow);
      if (moonDirection != null) _lastMoon = moonDirection.clone();
      _pass.info[9 * 4] = time;
      _putInfo(10, CelStyle.cloudParams);
      _putInfo(11, CloudWakes.bounds(wakes));
      for (var k = 0; k < 3; k++) {
        _putInfo(12 + k, vm.Vector4(sizes[4 * k], sizes[4 * k + 1],
            sizes[4 * k + 2], sizes[4 * k + 3]));
      }
      for (var i = 0; i < CloudWakes.maxSegments; i++) {
        final s = i < wakes.length ? wakes[i] : null;
        _putInfo(15 + 2 * i, s?.a ?? zero);
        _putInfo(15 + 2 * i + 1, s?.b ?? zero);
      }
    }
  }

  vm.Vector3 _lastMoon = vm.Vector3(0, -1, 0);
}
