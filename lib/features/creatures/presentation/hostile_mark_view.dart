import 'dart:math' as math;

import 'package:flutter_scene/scene.dart';
import 'package:vector_math/vector_math.dart' as vm;

import '../../../app/render_layers.dart';
import '../domain/hostile_mark.dart';

/// Las marcas de las que te pueden atacar (`criaturas.md` §5.2.3): un
/// rombo facetado chico sobre la cabeza, sin sombra, que gira despacio.
/// Un solo draw instanciado, hasta [HostileMark.maxShown].
class HostileMarkView {
  HostileMarkView() {
    _mesh = InstancedMesh(
      // Ocho caras: un rombo de pocas facetas, como el resto del mundo.
      geometry: SphereGeometry(radius: 1, segments: 4, rings: 2),
      material: UnlitMaterial()
        ..alphaMode = AlphaMode.blend
        ..baseColorFactor = vm.Vector4(1, 1, 1, 1),
    );
    for (var i = 0; i < HostileMark.maxShown; i++) {
      _mesh.addInstance(_zero, color: vm.Vector4.zero());
    }
    root = Node(name: 'marcas-hostiles')
      ..addComponent(InstancedMeshComponent(_mesh))
      ..shadowCastingMode = ShadowCastingMode.off
      ..layers = RenderLayers.clouds
      ..visible = false;
  }

  late final InstancedMesh _mesh;
  late final Node root;
  static final _zero = vm.Matrix4.zero();
  final _m = vm.Matrix4.identity();
  final _q = vm.Quaternion.identity();
  final _turn = vm.Quaternion.identity();
  static final _y = vm.Vector3(0, 1, 0);
  final _c = vm.Vector4.zero();
  double _spin = 0;

  /// Dibuja [marks] (cabeza, arriba, tamaño de la criatura y cuánto se
  /// ve), las más cercanas primero.
  void update(
    double dt,
    List<({vm.Vector3 head, vm.Vector3 up, double size, double alpha})> marks,
  ) {
    _spin += dt * 0.8;
    var k = 0;
    final (r, g, b) = HostileMark.color;
    for (final mk in marks) {
      if (k >= HostileMark.maxShown) break;
      if (mk.alpha < 0.01) continue;
      final s = HostileMark.side(mk.size);
      final bob = math.sin(_spin * 2.2 + k) * s * 0.25;
      final at = mk.head + mk.up * (HostileMark.lift(mk.size) + bob);
      // Su Y local al arriba del planeta, girando despacio sobre él;
      // alargado en vertical (rombo).
      _turn.setAxisAngle(_y, _spin);
      _q
        ..setFromTwoVectors(_y, mk.up)
        ..setFrom(_q * _turn);
      _m.setFromTranslationRotationScale(at, _q, vm.Vector3(s, s * 1.6, s));
      _mesh.setInstanceTransform(k, _m);
      _c.setValues(r, g, b, HostileMark.opacity * mk.alpha);
      _mesh.setInstanceColor(k, _c);
      k++;
    }
    for (var i = k; i < HostileMark.maxShown; i++) {
      _mesh.setInstanceTransform(i, _zero);
    }
    root.visible = k > 0;
  }
}
