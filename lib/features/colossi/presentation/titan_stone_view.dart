import 'dart:math' as math;

import 'package:flutter_scene/scene.dart';
import 'package:vector_math/vector_math.dart' as vm;

import '../../../app/render_layers.dart';
import '../../villages/data/village_mesh_builder.dart';
import '../data/titan_stone_mesh.dart';
import '../domain/colossus_collider.dart';
import '../domain/colossus_kinds.dart';

/// La piedra del lomo dibujada (`colosales.md` §11.2): un nodo con la
/// pose del titán y, adentro, el menhir y sus runas (2 dibujos), que
/// aparecen con fundido a ≤ [showReach] u del viajero. Las runas: azul
/// tenue salvaje, latiendo durante la calma, doradas domado.
class TitanStoneView {
  TitanStoneView(this.kind) {
    final (:stone, :runes) = _meshes;
    _stone.position = kind.stone;
    _stone
      ..add(
        Node(name: 'piedra', mesh: Mesh(_geo(stone), _rock))
          ..shadowCastingMode = ShadowCastingMode.off
          ..layers = RenderLayers.clouds,
      )
      ..add(
        Node(name: 'runas', mesh: Mesh(_geo(runes), _glow))
          ..shadowCastingMode = ShadowCastingMode.off
          ..layers = RenderLayers.clouds,
      )
      ..scale = vm.Vector3.all(0.001)
      ..visible = false;
    root.add(_stone);
  }

  static final _meshes = TitanStoneMesh.build();
  static const showReach = 1500.0, _fadeTime = 0.8;

  final ColossusKind kind;
  final Node root = Node(name: 'piedra-lomo');
  final Node _stone = Node(name: 'piedra-nodo');
  double _fade = 0, _clock = 0, _glowK = 0;

  final _rock = PhysicallyBasedMaterial()
    ..baseColorFactor = vm.Vector4(1, 1, 1, 1)
    ..vertexColorWeight = 1
    ..emissiveFactor = vm.Vector4(0.02, 0.02, 0.02, 1)
    ..roughnessFactor = 0.95;
  final _glow = PhysicallyBasedMaterial()
    ..baseColorFactor = vm.Vector4(0.2, 0.3, 0.45, 1)
    ..vertexColorWeight = 0
    ..roughnessFactor = 0.5;

  static MeshGeometry _geo(VillageMesh m) => MeshGeometry.fromMeshData(
    MeshData.build(
      positions: m.positions,
      normals: m.normals,
      colors: m.colors,
      texCoords: m.uvs,
      indices: m.indices,
    ),
  );

  /// Cada cuadro: sigue la [pose], funde por la distancia del viajero
  /// [me] y pinta las runas ([calm]: 0–1 de la calma, o null).
  void update(
    double dt,
    ColossusPose pose,
    vm.Vector3 me, {
    required bool tamed,
    double? calm,
  }) {
    _clock += dt;
    root.localTransform = vm.Matrix4.columns(
      vm.Vector4(pose.right.x, pose.right.y, pose.right.z, 0),
      vm.Vector4(pose.up.x, pose.up.y, pose.up.z, 0),
      vm.Vector4(pose.forward.x, pose.forward.y, pose.forward.z, 0),
      vm.Vector4(pose.origin.x, pose.origin.y, pose.origin.z, 1),
    );
    final d = pose.toWorld(kind.stone).distanceTo(me);
    final step = dt / _fadeTime;
    _fade = (_fade + (d < showReach ? step : -step)).clamp(0.0, 1.0);
    final k = _fade * _fade * (3 - 2 * _fade);
    _stone
      ..visible = k > 0.001
      ..scale = vm.Vector3.all(math.max(k, 0.001));
    if (!_stone.visible) return;
    // Dorado domado; durante la calma late y va de azul a dorado.
    final want = tamed ? 1.0 : (calm ?? 0) * 0.8;
    _glowK += (want - _glowK) * (1 - math.exp(-3 * dt));
    final pulse = calm != null ? 0.35 * (0.5 + 0.5 * math.sin(_clock * 6)) : 0;
    final blue = vm.Vector3(0.12, 0.3, 0.55), gold = vm.Vector3(1.3, 0.9, 0.35);
    final c = blue * (1 - _glowK) + gold * _glowK;
    final e = 1 + pulse;
    _glow.emissiveFactor = vm.Vector4(c.x * e, c.y * e, c.z * e, 1);
  }

  void dispose() {
    root.parent?.remove(root);
  }
}
