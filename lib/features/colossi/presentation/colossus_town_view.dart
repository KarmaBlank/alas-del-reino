import 'dart:math' as math;

import 'package:flutter_scene/scene.dart';
import 'package:vector_math/vector_math.dart' as vm;

import '../../../app/render_layers.dart';
import '../../interaction/domain/interact_target.dart';
import '../../scenery/domain/scenery_obstacles.dart';
import '../../villages/data/person_mesh.dart';
import '../../villages/data/village_mesh_builder.dart' show VillageMesh;
import '../../villages/domain/village.dart';
import '../data/colossus_town_mesh.dart';
import '../../scenery/data/mesh_arrays.dart';
import '../domain/colossus_collider.dart';
import '../domain/colossus_town.dart';

/// El pueblo del lomo dibujado (`colosales.md` §10.2): un nodo con la
/// pose del colosal y, adentro, la plaza (el campamento, sus faroles y la
/// gente instanciada). Pocos dibujos; solo el campamento da sombra.
class ColossusTownView {
  ColossusTownView(this.town, ColossusTownMeshes meshes) {
    _plaza.position = vm.Vector3(0, town.deck, 0);
    for (final (m, mat) in [
      for (final m in meshes.solid) (m, _solid),
      for (final m in meshes.lamps) (m, _windows),
    ]) {
      if (m.indices.isEmpty) continue;
      _plaza.add(
        Node(name: 'pueblo-malla', mesh: Mesh(_geoOf(m), mat))
          ..shadowCastingMode = identical(mat, _solid)
              ? ShadowCastingMode.on
              : ShadowCastingMode.off
          ..layers = RenderLayers.clouds,
      );
    }
    final (body, head) = PersonMesh.build();
    _bodies = _people(body);
    _heads = _people(head);
    final people = town.village.people;
    for (var i = 0; i < people.length; i++) {
      final c = _linear(people[i].tint);
      _bodies.addInstance(_zero, color: vm.Vector4(c.x, c.y, c.z, 1));
      _heads.addInstance(_zero);
      _mats.add(vm.Matrix4.zero());
      _at.add(vm.Vector3.zero());
      _phase.add(i * 1.7);
    }
    for (final (mesh, name) in [
      (_bodies, 'pueblo-gente'),
      (_heads, 'pueblo-cabezas'),
    ]) {
      _plaza.add(
        Node(name: name)
          ..addComponent(InstancedMeshComponent(mesh))
          ..shadowCastingMode = ShadowCastingMode.off
          ..layers = RenderLayers.clouds,
      );
    }
    _plaza.scale = vm.Vector3.all(0.001);
    _plaza.visible = false;
    root.add(_plaza);
  }

  /// Se ve a ≤ esto del viajero (u) y la gente a ≤ [peopleReach].
  static const showReach = 400.0, peopleReach = 120.0;

  /// Hasta dónde llega la E para hablar (u), como en las aldeas.
  static const talkReach = 1.2;

  static const _fadeTime = 0.6;
  static final _zero = vm.Matrix4.zero();

  final ColossusTown town;
  final Node root = Node(name: 'pueblo-lomo');
  final Node _plaza = Node(name: 'pueblo-plaza');
  late final InstancedMesh _bodies, _heads;
  final List<vm.Matrix4> _mats = [];

  /// Dónde está cada aldeano en el marco del cuerpo (pies).
  final List<vm.Vector3> _at = [];
  final List<double> _phase = [];
  final TownPose _pose = TownPose();
  double _fade = 0, _peopleFade = 0, _clock = 0;
  ColossusPose? _last;

  final _solid = PhysicallyBasedMaterial()
    ..baseColorFactor = vm.Vector4(1, 1, 1, 1)
    ..vertexColorWeight = 1
    ..emissiveFactor = vm.Vector4(0.03, 0.028, 0.025, 1)
    ..roughnessFactor = 0.9;
  final _windows = PhysicallyBasedMaterial()
    ..baseColorFactor = vm.Vector4(1, 1, 1, 1)
    ..vertexColorWeight = 1
    ..roughnessFactor = 0.6;

  /// Dibujos ahora (para el presupuesto).
  int get drawCost => _plaza.visible ? _plaza.children.length : 0;

  static MeshGeometry _geo(VillageMesh m) => MeshGeometry.fromMeshData(
    MeshData.build(
      positions: m.positions,
      normals: m.normals,
      colors: m.colors,
      texCoords: m.uvs,
      indices: m.indices,
    ),
  );

  static MeshGeometry _geoOf(MeshArrays m) => MeshGeometry.fromMeshData(
    MeshData.build(
      positions: m.positions,
      normals: m.normals,
      colors: m.colors,
      texCoords: m.uvs,
      indices: m.indices,
    ),
  );

  static InstancedMesh _people(VillageMesh m) => InstancedMesh(
    geometry: _geo(m),
    material: PhysicallyBasedMaterial()
      ..baseColorFactor = vm.Vector4(1, 1, 1, 1)
      ..vertexColorWeight = 1
      ..emissiveFactor = vm.Vector4(0.04, 0.035, 0.03, 1)
      ..roughnessFactor = 0.85,
    // Las matrices van en el marco de la plaza: sin recorte por instancia.
    cullInstances: false,
  );

  static vm.Vector3 _linear(int hex) {
    double lin(int c) => math.pow(c / 255, 2.2).toDouble();
    return vm.Vector3(
      lin((hex >> 16) & 255),
      lin((hex >> 8) & 255),
      lin(hex & 255),
    );
  }

  /// Ventanas: 0 de día, 1 de noche, con fundido (como las aldeas).
  static vm.Vector4 windowGlow(double hour) {
    final dusk = ((hour - 17.5) / 1.5).clamp(0.0, 1.0);
    final dawn = ((6.5 - hour) / 1.5).clamp(0.0, 1.0);
    final n = math.max(dusk, hour < 12 ? dawn : 0.0);
    return vm.Vector4(1.4 * n, 0.72 * 1.4 * n, 0.38 * 1.4 * n, 1);
  }

  /// Cada cuadro: sigue la pose del colosal, funde según la distancia del
  /// viajero [me] y mueve a la gente.
  void update(double dt, ColossusPose pose, vm.Vector3 me, double hour) {
    _last = pose;
    _clock += dt;
    final m = vm.Matrix4.identity()
      ..setColumn(0, vm.Vector4(pose.right.x, pose.right.y, pose.right.z, 0))
      ..setColumn(1, vm.Vector4(pose.up.x, pose.up.y, pose.up.z, 0))
      ..setColumn(
        2,
        vm.Vector4(pose.forward.x, pose.forward.y, pose.forward.z, 0),
      )
      ..setColumn(
        3,
        vm.Vector4(pose.origin.x, pose.origin.y, pose.origin.z, 1),
      );
    root.localTransform = m;
    final local = pose.toLocal(me)..y -= town.deck;
    final d = local.length;
    final step = dt / _fadeTime;
    _fade = (_fade + (d < showReach ? step : -step)).clamp(0.0, 1.0);
    _peopleFade = (_peopleFade + (d < peopleReach ? step : -step)).clamp(
      0.0,
      1.0,
    );
    final k = _fade * _fade * (3 - 2 * _fade);
    _plaza
      ..visible = k > 0.001
      ..scale = vm.Vector3.all(math.max(k, 0.001));
    if (!_plaza.visible) return;
    _windows.emissiveFactor = windowGlow(hour);
    _stepPeople(dt, local);
  }

  void _stepPeople(double dt, vm.Vector3 me) {
    final kp = _peopleFade * _peopleFade * (3 - 2 * _peopleFade);
    for (var i = 0; i < _mats.length; i++) {
      town.pose(i, _clock, _pose);
      final at = _at[i]..setValues(_pose.x, _pose.y, _pose.z);
      final mat = _mats[i];
      if (kp <= 0) {
        mat.setZero();
        continue;
      }
      var h = _pose.heading;
      // Quieto y cerca: te mira.
      final dx = me.x - at.x, dz = me.z - at.z;
      if (!_pose.moving && dx * dx + dz * dz < 9) h = math.atan2(dz, dx);
      _phase[i] += dt * (_pose.moving ? 9 : 0.8);
      if (!_pose.moving) h += math.sin(_phase[i]) * 0.12;
      final bob = _pose.moving ? math.sin(_phase[i]).abs() * 0.008 : 0.0;
      // Frente (cos h, 0, sin h); derecha = arriba × frente.
      final fx = math.cos(h), fz = math.sin(h);
      final st = mat.storage;
      st[0] = fz * kp;
      st[1] = 0;
      st[2] = -fx * kp;
      st[3] = 0;
      st[4] = 0;
      st[5] = kp;
      st[6] = 0;
      st[7] = 0;
      st[8] = fx * kp;
      st[9] = 0;
      st[10] = fz * kp;
      st[11] = 0;
      st[12] = at.x;
      st[13] = at.y + bob;
      st[14] = at.z;
      st[15] = 1;
    }
    void copy(List<vm.Matrix4> out) {
      for (var i = 0; i < out.length && i < _mats.length; i++) {
        out[i].setFrom(_mats[i]);
      }
    }

    _bodies.updateInstanceTransforms(copy, recomputeWinding: false);
    _heads.updateInstanceTransforms(copy, recomputeWinding: false);
  }

  /// La gente a la que la E puede hablarle (`recursos.md` §5.1).
  Iterable<InteractOffer> offers(
    vm.Vector3 me,
    void Function(Village v, Villager p) talk,
  ) sync* {
    final pose = _last;
    if (pose == null || _peopleFade < 0.9) return;
    final people = town.village.people;
    for (var i = 0; i < people.length; i++) {
      final at = _at[i];
      final world = pose.toWorld(vm.Vector3(at.x, town.deck + at.y, at.z));
      if (world.distanceTo(me) > InteractPicker.maxRange + 1) continue;
      final p = people[i];
      yield InteractOffer(
        key: ('aldeano', p.id),
        point: world + pose.up * 0.11,
        radius: 0.08,
        reach: talkReach,
        label: 'E  Hablar con ${p.name}',
        name: p.name,
        act: () {
          talk(town.village, p);
          return true;
        },
      );
    }
  }

  /// Lo sólido del campamento en el mundo (§10.4), para sumar a las formas
  /// del colosal.
  void obstacles(ColossusPose pose, List<double> out) {
    final s = ColossusTownMesh.solids;
    final o = pose.origin, x = pose.right, y = pose.up, z = pose.forward;
    for (var i = 0; i < s.length; i += Obstacle.stride) {
      final a = s[i], b = s[i + 1] + town.deck, c = s[i + 2];
      final d = s[i + 3], e = s[i + 4], f = s[i + 5];
      out
        ..add(o.x + x.x * a + y.x * b + z.x * c)
        ..add(o.y + x.y * a + y.y * b + z.y * c)
        ..add(o.z + x.z * a + y.z * b + z.z * c)
        ..add(x.x * d + y.x * e + z.x * f)
        ..add(x.y * d + y.y * e + z.y * f)
        ..add(x.z * d + y.z * e + z.z * f)
        ..add(s[i + 6])
        ..add(s[i + 7])
        ..add(s[i + 8]);
    }
  }

  /// Si [p] (mundo) está sobre el campamento, y si cae en un techo.
  bool holds(ColossusPose pose, vm.Vector3 p) {
    final l = pose.toLocal(p);
    return ColossusTown.over(l.x, l.z, l.y - town.deck, margin: 0.3);
  }

  bool inRoof(ColossusPose pose, vm.Vector3 p) {
    final l = pose.toLocal(p);
    return ColossusTown.inRoof(l.x, l.z, l.y - town.deck);
  }

  /// El alto (radio del mundo) de lo que se pisa en la dirección [d], para
  /// unos pies a [feet] del piso de la plaza; null si no hay nada.
  double? floorRadius(ColossusPose pose, vm.Vector3 d, double r, double feet) {
    final l = pose.toLocal(d * r);
    final top = ColossusTown.walkway.floorAt(l.x, l.z, feet);
    return top == null
        ? null
        : pose.toWorld(vm.Vector3(l.x, town.deck + top, l.z)).length;
  }

  void dispose() {
    root.parent?.remove(root);
  }
}
