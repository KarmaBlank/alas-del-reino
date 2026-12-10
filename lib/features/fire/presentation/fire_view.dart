import 'dart:math' as math;

import 'package:flutter_scene/scene.dart';
import 'package:vector_math/vector_math.dart' as vm;

import '../../../app/render_layers.dart';
import '../data/fire_meshes.dart';
import '../domain/fire_field.dart';

/// Lo que se ve del fuego (`fuego.md` §3): las llamas de las celdas que
/// arden y de las flechas encendidas (1 draw) y las manchas quemadas (1
/// draw). Sin luz, sin sombra y fuera del reflejo del agua. Sin fuego,
/// los nodos se esconden.
class FireView {
  FireView() {
    _flames = InstancedMesh(
      geometry: _geo(FireMeshes.flame()),
      material: UnlitMaterial()
        ..alphaMode = AlphaMode.blend
        ..baseColorFactor = vm.Vector4(1, 1, 1, 1),
    );
    _scorch = InstancedMesh(
      geometry: _geo(FireMeshes.scorch()),
      material: UnlitMaterial()
        ..alphaMode = AlphaMode.blend
        ..baseColorFactor = vm.Vector4(1, 1, 1, 1),
    );
    for (var i = 0; i < maxFlames; i++) {
      _flames.addInstance(_zero, color: vm.Vector4(1, 1, 1, 1));
    }
    for (var i = 0; i < maxScorch; i++) {
      _scorch.addInstance(_zero, color: vm.Vector4.zero());
    }
    _flamesNode = _layer('fuego-llamas', _flames);
    _scorchNode = _layer('fuego-quemado', _scorch);
    root
      ..add(_scorchNode)
      ..add(_flamesNode);
  }

  /// Llamas: las celdas ([FireField.maxActive]) y las flechas encendidas.
  static const maxFlames = FireField.maxActive + 48, maxScorch = 256;
  static final _zero = vm.Matrix4.zero();

  final Node root = Node(name: 'fuego');
  late final InstancedMesh _flames, _scorch;
  late final Node _flamesNode, _scorchNode;
  int _scorchStep = -1;

  static Node _layer(String name, InstancedMesh m) => Node(name: name)
    ..addComponent(InstancedMeshComponent(m))
    ..shadowCastingMode = ShadowCastingMode.off
    ..layers = RenderLayers.clouds
    ..visible = false;

  static MeshGeometry _geo(FireArrays a) => MeshGeometry.fromArrays(
        positions: a.positions,
        normals: a.normals,
        colors: a.colors,
        indices: a.indices,
        retainCpuData: false,
      );

  final vm.Matrix4 _m = vm.Matrix4.zero();
  final vm.Quaternion _q = vm.Quaternion.identity();
  final vm.Vector4 _c = vm.Vector4.zero();
  static final vm.Vector3 _yAxis = vm.Vector3(0, 1, 0);

  /// Alto y ancho de la llama de cada combustible (u).
  static (double, double) size(FireFuel f) => switch (f) {
        FireFuel.grass => (0.45, 0.35),
        FireFuel.dryGrass => (0.8, 0.5),
        FireFuel.tree => (2.2, 0.9),
        FireFuel.none => (0, 0),
      };

  /// Pone las llamas de [field] y de las flechas encendidas [arrows] (sus
  /// puntas), con la hora [time] para el titilar.
  void update(FireField field, Iterable<vm.Vector3> arrows, double time) {
    var i = 0;
    for (final c in field.burning.values) {
      if (i >= maxFlames) break;
      final (h, w) = size(c.fuel);
      // Crece al prender, titila y se achica al apagarse.
      final s = c.strength;
      final grow = math.min(1.0, (c.fuel.burnTime - c.left) / 0.6);
      final k = math.sqrt(s) * (0.35 + 0.65 * grow);
      final flick = 0.85 + 0.15 * math.sin(time * 11 + (c.key % 97));
      _q.setFrom(vm.Quaternion.fromTwoVectors(_yAxis, c.center.normalized()));
      _m.setFromTranslationRotationScale(
          c.center, _q, vm.Vector3(w * k, h * k * flick, w * k));
      _flames.setInstanceTransform(i, _m);
      _c.setValues(1, 0.75 + 0.25 * flick, 0.7, 1);
      _flames.setInstanceColor(i, _c);
      i++;
    }
    for (final p in arrows) {
      if (i >= maxFlames) break;
      final flick = 0.8 + 0.2 * math.sin(time * 17 + i);
      _q.setFrom(vm.Quaternion.fromTwoVectors(_yAxis, p.normalized()));
      _m.setFromTranslationRotationScale(
          p, _q, vm.Vector3(0.05, 0.13 * flick, 0.05));
      _flames.setInstanceTransform(i, _m);
      _c.setValues(1, 1, 1, 1);
      _flames.setInstanceColor(i, _c);
      i++;
    }
    final any = i > 0;
    for (; i < maxFlames; i++) {
      _flames.setInstanceTransform(i, _zero);
    }
    _flamesNode.visible = any;
    // Las manchas cambian solo a cada paso del fuego (4 por segundo).
    if (field.step != _scorchStep) {
      _scorchStep = field.step;
      _scorchAll(field);
    }
  }

  void _scorchAll(FireField field) {
    var i = 0;
    void put(vm.Vector3 at, double dark) {
      final up = at.normalized();
      _q.setFrom(vm.Quaternion.fromTwoVectors(_yAxis, up));
      _m.setFromTranslationRotationScale(
          at + up * 0.02, _q, vm.Vector3.all(FireField.cell * 0.75));
      _scorch.setInstanceTransform(i, _m);
      _c.setValues(0.05, 0.04, 0.035, 0.85 * dark);
      _scorch.setInstanceColor(i, _c);
      i++;
    }

    for (final c in field.burning.values) {
      if (i >= maxScorch) break;
      put(c.center, 1 - 0.6 * c.strength);
    }
    // Las quemadas más nuevas primero (las del final del mapa).
    final burned = field.burned.values.toList();
    for (var k = burned.length - 1; k >= 0 && i < maxScorch; k--) {
      put(burned[k].center, 1 - field.recovered(burned[k]));
    }
    final any = i > 0;
    for (; i < maxScorch; i++) {
      _scorch.setInstanceTransform(i, _zero);
    }
    _scorchNode.visible = any;
  }

  /// Draws de este cuadro (para el presupuesto).
  int get draws => (_flamesNode.visible ? 1 : 0) + (_scorchNode.visible ? 1 : 0);
}
