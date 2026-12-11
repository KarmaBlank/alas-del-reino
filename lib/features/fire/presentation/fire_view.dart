import 'dart:math' as math;

import 'package:flutter_scene/scene.dart';
import 'package:vector_math/vector_math.dart' as vm;

import '../../../app/render_layers.dart';
import '../data/fire_meshes.dart';
import '../domain/fire_field.dart';

/// Lo que se ve del fuego (`fuego.md` §3): las llamas de las celdas que
/// arden y de las flechas encendidas (1 draw), el humo (1 draw) y las
/// manchas quemadas (1 draw). Sin luz, sin sombra y fuera del reflejo del
/// agua. Sin fuego, los nodos se esconden.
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
    _smoke = InstancedMesh(
      geometry: _geo(FireMeshes.smoke()),
      material: UnlitMaterial()
        ..alphaMode = AlphaMode.blend
        ..baseColorFactor = vm.Vector4(1, 1, 1, 1),
    );
    for (var i = 0; i < maxSmoke; i++) {
      _smoke.addInstance(_zero, color: vm.Vector4.zero());
    }
    _flamesNode = _layer('fuego-llamas', _flames);
    _scorchNode = _layer('fuego-quemado', _scorch);
    _smokeNode = _layer('fuego-humo', _smoke);
    root
      ..add(_scorchNode)
      ..add(_flamesNode)
      ..add(_smokeNode);
  }

  /// Llamas: las celdas ([FireField.maxActive]) y las flechas encendidas.
  static const maxFlames = FireField.maxActive * 2 + 48, maxScorch = 256;

  /// Bocanadas de humo: una por cada celda que arde, hasta 48 (§18.32).
  static const maxSmoke = 48;
  static final _zero = vm.Matrix4.zero();

  final Node root = Node(name: 'fuego');
  late final InstancedMesh _flames, _scorch, _smoke;
  late final Node _flamesNode, _scorchNode, _smokeNode;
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
  static final vm.Vector3 _yAxis = vm.Vector3(0, 1, 0),
      _xAxis = vm.Vector3(1, 0, 0);

  /// Alto y ancho de la llama de cada combustible (u; el viajero mide
  /// ~0,5 u). Algo más grandes que al principio, para que se lean entre
  /// el pasto (`combate.md` §18.32).
  static (double, double) size(FireFuel f) => switch (f) {
        FireFuel.grass => (0.6, 0.45),
        FireFuel.dryGrass => (0.95, 0.6),
        FireFuel.tree => (2.6, 1.0),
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
      final tree = c.fuel == FireFuel.tree;
      // El árbol, más naranja: a pleno sol la llama grande se leía como
      // un parche amarillo pálido (§7.1).
      if (tree) {
        _c.setValues(1, 0.5 + 0.15 * flick, 0.22, 1);
      } else {
        _c.setValues(1, 0.75 + 0.25 * flick, 0.7, 1);
      }
      _flames.setInstanceColor(i, _c);
      i++;
      if (tree) i = _treeTongues(c, k, time, i);
    }
    for (final p in arrows) {
      if (i >= maxFlames) break;
      final flick = 0.8 + 0.2 * math.sin(time * 17 + i);
      _q.setFrom(vm.Quaternion.fromTwoVectors(_yAxis, p.normalized()));
      _m.setFromTranslationRotationScale(
          p, _q, vm.Vector3(0.07, 0.18 * flick, 0.07));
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
    _smokeAll(field, time);
    // Las manchas cambian solo a cada paso del fuego (4 por segundo).
    if (field.step != _scorchStep) {
      _scorchStep = field.step;
      _scorchAll(field);
    }
  }

  /// Lenguas y chispas de un árbol que arde (§7.1): dos lenguas más
  /// chicas a los lados del tronco, rojizas, y [treeSparks] chispas que
  /// suben y se apagan. Todo en el mismo draw de las llamas.
  int _treeTongues(FireCell c, double k, double time, int i) {
    const tongues = 2;
    final up = c.center.normalized();
    final side = up.cross(up.x.abs() < 0.9 ? _xAxis : _yAxis)..normalize();
    final side2 = up.cross(side)..normalize();
    final (h, w) = size(c.fuel);
    for (var t = 0; t < tongues && i < maxFlames; t++) {
      final a = (c.key % 31) * 0.7 + t * math.pi;
      final off = (side * math.cos(a) + side2 * math.sin(a)) * (w * 0.35 * k);
      final flick = 0.75 + 0.25 * math.sin(time * 13 + t * 2.1 + c.key % 17);
      _m.setFromTranslationRotationScale(c.center + off, _q,
          vm.Vector3(w * 0.5 * k, h * 0.6 * k * flick, w * 0.5 * k));
      _flames.setInstanceTransform(i, _m);
      _c.setValues(1, 0.35 + 0.1 * flick, 0.12, 1);
      _flames.setInstanceColor(i, _c);
      i++;
    }
    for (var s = 0; s < treeSparks && i < maxFlames; s++) {
      final phase = (time * 0.9 + s / treeSparks + (c.key % 13) / 13) % 1;
      final a = s * 2.4 + c.key;
      final drift = (side * math.cos(a) + side2 * math.sin(a)) *
          (w * (0.2 + 0.5 * phase));
      final p = c.center + up * (h * k * (0.4 + 1.1 * phase)) + drift;
      final r = 0.05 * (1 - phase);
      _m.setFromTranslationRotationScale(p, _q, vm.Vector3(r, r * 2, r));
      _flames.setInstanceTransform(i, _m);
      _c.setValues(1, 0.6, 0.15, 1);
      _flames.setInstanceColor(i, _c);
      i++;
    }
    return i;
  }

  static const treeSparks = 6;

  /// El humo: de cada celda que arde (hasta [maxSmoke]) sube una
  /// bocanada que crece y se desvanece, cada una con su fase.
  void _smokeAll(FireField field, double time) {
    var i = 0;
    for (final c in field.burning.values) {
      if (i >= maxSmoke) break;
      final (h, _) = size(c.fuel);
      final up = c.center.normalized();
      final phase = (time * 0.45 + (c.key % 101) / 101) % 1;
      final rise = h * (0.9 + phase * 2.6);
      final r = h * (0.18 + 0.4 * phase);
      _q.setFrom(vm.Quaternion.fromTwoVectors(_yAxis, up));
      _m.setFromTranslationRotationScale(
          c.center + up * rise, _q, vm.Vector3.all(r));
      _smoke.setInstanceTransform(i, _m);
      final a = math.sqrt(c.strength) * (1 - phase) * math.min(1.0, phase * 6);
      _c.setValues(0.32, 0.31, 0.3, 0.55 * a);
      _smoke.setInstanceColor(i, _c);
      i++;
    }
    final any = i > 0;
    for (; i < maxSmoke; i++) {
      _smoke.setInstanceTransform(i, _zero);
    }
    _smokeNode.visible = any;
  }

  void _scorchAll(FireField field) {
    var i = 0;
    void put(vm.Vector3 at, double dark) {
      final up = at.normalized();
      _q.setFrom(vm.Quaternion.fromTwoVectors(_yAxis, up));
      _m.setFromTranslationRotationScale(
          at + up * 0.03, _q, vm.Vector3.all(FireField.cell * 0.95));
      _scorch.setInstanceTransform(i, _m);
      _c.setValues(0.04, 0.035, 0.03, 0.95 * dark);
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
  int get draws =>
      (_flamesNode.visible ? 1 : 0) +
      (_scorchNode.visible ? 1 : 0) +
      (_smokeNode.visible ? 1 : 0);
}
