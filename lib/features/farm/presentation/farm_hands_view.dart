import 'dart:math' as math;

import 'package:flutter_scene/scene.dart';
import 'package:vector_math/vector_math.dart' as vm;

import '../../../app/render_layers.dart';
import '../../villages/data/person_mesh.dart';
import '../../villages/data/village_mesh_builder.dart';
import '../../villages/domain/recruit.dart';
import '../../villages/domain/village.dart' show VillageScale;
import '../domain/farm_hands.dart';

/// Una persona contratada que camina por la base.
class _Hand {
  _Hand(this.hand, this.at);

  FarmHand hand;
  final vm.Vector3 at;
  vm.Vector3? goal;

  /// Adónde mira mientras trabaja parada (su puesto).
  vm.Vector3? face;
  bool working = false;
  double rest = 0, phase = 0, fade = 0, goalT = 0, bend = 0;
  bool leaving = false;
}

/// La gente contratada de las bases cercanas (`granja.md` §9.3): se
/// dibuja como los aldeanos (`PersonMesh`, un `InstancedMesh` para el
/// cuerpo teñido con su ropa y otro para la cabeza), camina a su trabajo
/// a 0,5 u/s, se agacha 4–8 s ahí y sigue. Cada PC la mueve a su manera
/// (como los animales del corral); lo que hace llega por la granja.
class FarmHandsView {
  FarmHandsView(this.scene, this.ground) {
    final (body, head) = PersonMesh.build();
    _bodies = _make(body);
    _heads = _make(head);
    final (handle, blade) = PersonMesh.axe();
    _handles = _make(handle);
    _blades = _make(blade);
    for (final (mesh, name) in [
      (_bodies, 'peones'),
      (_heads, 'peones-cabezas'),
      (_handles, 'peones-mangos'),
      (_blades, 'peones-hachas'),
    ]) {
      _root.add(Node(name: name)
        ..addComponent(InstancedMeshComponent(mesh))
        ..shadowCastingMode = ShadowCastingMode.off
        ..layers = RenderLayers.clouds);
    }
    scene.add(_root);
  }

  final Scene scene;

  /// El punto del suelo bajo [p] (la física del mundo).
  final vm.Vector3 Function(vm.Vector3 p) ground;

  final Node _root = Node(name: 'granja-gente');
  late final InstancedMesh _bodies, _heads, _handles, _blades;

  /// El hacha que lleva cada una (null: ninguna) y si está leñando
  /// (`progresion_y_automatizacion.md` §4.1). Lo engancha la granja.
  ({String axe, bool chopping})? Function(FarmHand h)? tool;

  /// El color de la cabeza del hacha por id (el tier).
  static vm.Vector4 axeTint(String id) => switch (id) {
        'hacha_cobre' => vm.Vector4(0.85, 0.48, 0.28, 1),
        'hacha_hierro' => vm.Vector4(0.62, 0.64, 0.68, 1),
        'hacha_roca' => vm.Vector4(0.5, 0.48, 0.45, 1),
        _ => vm.Vector4(0.36, 0.36, 0.4, 1),
      };

  final List<String?> _axes = [];
  final List<vm.Matrix4> _axeMats = [];
  final Map<int, _Hand> _live = {};
  final List<int> _order = [];
  final List<vm.Matrix4> _mats = [];

  static const speed = 0.5, showReach = 60.0, fadeTime = 0.6;

  static InstancedMesh _make(VillageMesh m) => InstancedMesh(
        geometry: MeshGeometry.fromMeshData(MeshData.build(
          positions: m.positions,
          normals: m.normals,
          colors: m.colors,
          texCoords: m.uvs,
          indices: m.indices,
        )),
        material: PhysicallyBasedMaterial()
          ..baseColorFactor = vm.Vector4(1, 1, 1, 1)
          ..vertexColorWeight = 1
          ..emissiveFactor = vm.Vector4(0.04, 0.035, 0.03, 1)
          ..roughnessFactor = 0.85,
        cullInstances: true,
      );

  /// Las que se ven ahora y dónde están (para asignarles tarea con E).
  Iterable<({FarmHand h, vm.Vector3 at})> get shown sync* {
    for (final w in _live.values) {
      if (!w.leaving && w.fade > 0.5) yield (h: w.hand, at: w.at.clone());
    }
  }

  int get count => _live.length;

  /// [hands]: la gente de las bases cerca de [camera], con su casa
  /// ([home]: el establo o el centro de la base). [work] da adónde va a
  /// trabajar (null: pasea cerca de casa); [onWork] avisa que llegó.
  /// De noche se queda quieta junto a casa.
  void update(
    double dt,
    Iterable<FarmHand> hands,
    vm.Vector3 camera, {
    required vm.Vector3 Function(FarmHand h) home,
    required vm.Vector3? Function(FarmHand h) work,
    required void Function(FarmHand h, vm.Vector3 at) onWork,
    required bool night,
  }) {
    final want = <int>{};
    for (final h in hands) {
      final at = home(h);
      if (at.distanceTo(camera) > showReach) continue;
      want.add(h.id);
      final w = _live[h.id];
      if (w == null) {
        final r = math.Random(h.id);
        final up = at.normalized();
        final start = ground(at + _tangent(up, r.nextDouble() * 6.3) * 1.2);
        _live[h.id] = _Hand(h, start);
      } else {
        w
          ..hand = h
          ..leaving = false;
      }
    }
    for (final e in _live.entries) {
      if (!want.contains(e.key)) e.value.leaving = true;
    }
    _live.removeWhere((_, w) => w.leaving && w.fade <= 0);
    for (final w in _live.values) {
      _tick(w, dt, home(w.hand), work, onWork, night);
    }
    _draw();
  }

  void _tick(
    _Hand w,
    double dt,
    vm.Vector3 home,
    vm.Vector3? Function(FarmHand h) work,
    void Function(FarmHand h, vm.Vector3 at) onWork,
    bool night,
  ) {
    w.fade = (w.fade + (w.leaving ? -dt : dt) / fadeTime).clamp(0.0, 1.0);
    w.phase += dt;
    final bendTo = w.working && w.rest > 0 ? 1.0 : 0.0;
    w.bend += (bendTo - w.bend) * (1 - math.exp(-6 * dt));
    if (w.rest > 0) {
      w.rest -= dt;
      if (w.rest <= 0) w.working = false;
      return;
    }
    var goal = w.goal;
    if (goal == null) {
      final up = home.normalized();
      final seed = w.hand.id * 7919 + (w.phase * 3).floor();
      if (night) {
        goal = ground(home + _tangent(up, (w.hand.id % 7) * 0.9) * 0.9);
        w.working = false;
      } else {
        final job = work(w.hand);
        w.working = job != null;
        goal = job != null
            ? ground(job)
            : ground(home + _tangent(up, (seed % 628) / 100) *
                (1 + (seed ~/ 7 % 100) / 100 * 2.5));
      }
      w.goal = goal;
      w.goalT = 0;
    }
    final to = goal - w.at;
    final d = to.length;
    w.goalT += dt;
    if (d < 0.15 || w.goalT > 30) {
      if (w.working && d < 0.6) onWork(w.hand, goal);
      // Se para entre su puesto y el centro de la base (`FarmCrafting`):
      // el puesto queda del lado contrario a casa.
      w.face = w.working ? goal + (goal - home) : null;
      w.rest = night ? 3.0 : (w.working ? 4.0 : 2.0) + (w.hand.id + w.phase.floor()) % 5;
      w.goal = null;
      return;
    }
    final step = math.min(d, speed * dt);
    w.at.setFrom(ground(w.at + to * (step / d)));
  }

  final vm.Vector3 _up = vm.Vector3.zero(),
      _fwd = vm.Vector3.zero(),
      _side = vm.Vector3.zero();

  void _draw() {
    final ids = _live.keys.toList()..sort();
    final axes = [
      for (final id in ids) tool?.call(_live[id]!.hand),
    ];
    final axeIds = [for (final a in axes) a?.axe];
    var sameAxes = axeIds.length == _axes.length;
    for (var i = 0; sameAxes && i < axeIds.length; i++) {
      sameAxes = axeIds[i] == _axes[i];
    }
    if (!sameAxes || !_sameOrder(ids)) {
      _axes
        ..clear()
        ..addAll(axeIds);
      _handles.clearInstances();
      _blades.clearInstances();
      _axeMats.clear();
      final zero = vm.Matrix4.zero();
      for (final a in axeIds) {
        if (a == null) continue;
        _handles.addInstance(zero);
        _blades.addInstance(zero, color: axeTint(a));
        _axeMats.add(vm.Matrix4.zero());
      }
    }
    if (!_sameOrder(ids)) {
      _order
        ..clear()
        ..addAll(ids);
      _bodies.clearInstances();
      _heads.clearInstances();
      final zero = vm.Matrix4.zero();
      for (final id in ids) {
        final h = _live[id]!.hand;
        final c = _linear(h.tint);
        _bodies.addInstance(zero, color: vm.Vector4(c.x, c.y, c.z, 1));
        // La piel de su raza (`aldeas_y_liga.md` §15.4).
        final skin = h.skin;
        if (skin == null) {
          _heads.addInstance(zero);
        } else {
          final (r, g, b) = RecruitLook.headTint(skin);
          _heads.addInstance(zero, color: vm.Vector4(r, g, b, 1));
        }
      }
      while (_mats.length < ids.length) {
        _mats.add(vm.Matrix4.zero());
      }
    }
    for (var i = 0; i < _order.length; i++) {
      final w = _live[_order[i]]!;
      final m = _mats[i];
      if (w.fade <= 0) {
        m.setZero();
        continue;
      }
      _up
        ..setFrom(w.at)
        ..normalize();
      final g = w.goal;
      // Trabajando parada mira su puesto; si no, hacia adonde va.
      final look = g ?? (w.working ? w.face : null);
      _fwd.setFrom(
          look != null ? look - w.at : _tangent(_up, w.hand.id * 1.3));
      _fwd.addScaled(_up, -_fwd.dot(_up));
      if (_fwd.length2 < 1e-10) _fwd.setFrom(_tangent(_up, 0));
      _fwd.normalize();
      _side
        ..setFrom(_up)
        ..crossInto(_fwd, _side);
      // Agachada trabajando: se inclina hacia adelante (con el hacha, casi
      // derecha: el que se mueve es el hacha).
      final a = (axes[i] != null ? 0.12 : 0.55) * w.bend;
      final up = _up * math.cos(a) + _fwd * math.sin(a);
      final fwd = _fwd * math.cos(a) - _up * math.sin(a);
      final moving = g != null && w.rest <= 0;
      final bob = moving
          ? math.sin(w.phase * 9).abs() * 0.008 * VillageScale.k
          : 0.0;
      final k = w.fade * w.fade * (3 - 2 * w.fade);
      // A la escala de la gente de las aldeas (al lado del viajero de
      // ~0,49 u) y con el cuerpo de su raza, relativo a `PersonMesh`.
      final kw = k * VillageScale.k * w.hand.wide,
          kt = k * VillageScale.k * w.hand.tall;
      final st = m.storage;
      st[0] = _side.x * kw;
      st[1] = _side.y * kw;
      st[2] = _side.z * kw;
      st[3] = 0;
      st[4] = up.x * kt;
      st[5] = up.y * kt;
      st[6] = up.z * kt;
      st[7] = 0;
      st[8] = fwd.x * kw;
      st[9] = fwd.y * kw;
      st[10] = fwd.z * kw;
      st[11] = 0;
      st[12] = w.at.x + _up.x * bob;
      st[13] = w.at.y + _up.y * bob;
      st[14] = w.at.z + _up.z * bob;
      st[15] = 1;
    }
    // El hacha en la mano derecha: quieta un poco adelante o, leñando,
    // sube y baja sobre el tajo.
    var n = 0;
    for (var i = 0; i < _order.length && n < _axeMats.length; i++) {
      final a = axes[i];
      if (a == null) continue;
      final w = _live[_order[i]]!;
      // Leña parada junto al tajo, no caminando hacia él.
      final chop = a.chopping && w.rest > 0;
      final swing = chop
          ? 0.45 + 1.15 * math.sin(w.phase * 4.2 + w.hand.id)
          : 0.35;
      final lift = chop
          ? 0.02 * math.max(0, -math.sin(w.phase * 4.2 + w.hand.id))
          : 0.0;
      _axeMats[n++]
        ..setFrom(_mats[i])
        ..translateByDouble(0.044, 0.09 + lift, 0.012, 1)
        ..rotateX(swing);
    }
    void copyAxes(List<vm.Matrix4> out) {
      for (var i = 0; i < out.length && i < _axeMats.length; i++) {
        out[i].setFrom(_axeMats[i]);
      }
    }

    if (_axeMats.isNotEmpty) {
      _handles.updateInstanceTransforms(copyAxes, recomputeWinding: false);
      _blades.updateInstanceTransforms(copyAxes, recomputeWinding: false);
    }
    void copy(List<vm.Matrix4> out) {
      for (var i = 0; i < out.length && i < _mats.length; i++) {
        out[i].setFrom(_mats[i]);
      }
    }

    if (_order.isNotEmpty) {
      _bodies.updateInstanceTransforms(copy, recomputeWinding: false);
      _heads.updateInstanceTransforms(copy, recomputeWinding: false);
    }
  }

  bool _sameOrder(List<int> ids) {
    if (ids.length != _order.length) return false;
    for (var i = 0; i < ids.length; i++) {
      if (ids[i] != _order[i]) return false;
    }
    return true;
  }

  static vm.Vector3 _linear(int hex) {
    double lin(int c) => math.pow(c / 255, 2.2).toDouble();
    return vm.Vector3(
        lin((hex >> 16) & 255), lin((hex >> 8) & 255), lin(hex & 255));
  }

  static vm.Vector3 _tangent(vm.Vector3 up, double angle) {
    final ref = up.y.abs() < 0.9 ? vm.Vector3(0, 1, 0) : vm.Vector3(1, 0, 0);
    final t1 = up.cross(ref)..normalize();
    final t2 = up.cross(t1)..normalize();
    return t1 * math.cos(angle) + t2 * math.sin(angle);
  }

  void dispose() => _root.parent?.remove(_root);
}
