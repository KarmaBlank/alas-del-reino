import 'dart:math' as math;

import 'package:flutter_scene/scene.dart';
import 'package:vector_math/vector_math.dart' as vm;

import '../../../app/render_layers.dart';
import '../../creatures/domain/creature_family.dart';
import '../data/zone_wall_mesh.dart';
import '../domain/bow.dart';
import '../domain/fight_zone.dart';

/// Lo que se dibuja de las peleas (`combate.md` §3.5 y §11): pared de cada
/// zona (≤ 2 a la vez, la más cercana primero), marcas en el suelo (1
/// draw), efectos (1 draw) y flechas (1 draw). Sin sombra y fuera del
/// reflejo del agua. Todo nace y se va con fundido.
class FightZoneView {
  FightZoneView() {
    _marks = InstancedMesh(
      geometry: _geo(ZoneWallMesh.disk(20)),
      material: UnlitMaterial()
        ..alphaMode = AlphaMode.blend
        ..baseColorFactor = vm.Vector4(1, 1, 1, 1),
    );
    _sparks = InstancedMesh(
      geometry: SphereGeometry(radius: 1, segments: 6, rings: 4),
      material: UnlitMaterial()
        ..alphaMode = AlphaMode.blend
        ..baseColorFactor = vm.Vector4(1, 1, 1, 1),
    );
    _arrows = InstancedMesh(
      geometry: SphereGeometry(radius: 1, segments: 5, rings: 3),
      material: UnlitMaterial()
        ..baseColorFactor = vm.Vector4(0.45, 0.32, 0.2, 1),
    );
    // Estela clara detrás de cada flecha en vuelo (§17.3).
    _trails = InstancedMesh(
      geometry: SphereGeometry(radius: 1, segments: 5, rings: 3),
      material: UnlitMaterial()
        ..alphaMode = AlphaMode.blend
        ..baseColorFactor = vm.Vector4(1, 1, 1, 1),
    );
    for (var i = 0; i < maxMarks; i++) {
      _marks.addInstance(_zero, color: vm.Vector4.zero());
    }
    for (var i = 0; i < maxSparks; i++) {
      _sparks.addInstance(_zero, color: vm.Vector4.zero());
      _sp.add(_Spark());
    }
    for (var i = 0; i < maxArrows; i++) {
      _arrows.addInstance(_zero, color: vm.Vector4(1, 1, 1, 1));
      _trails.addInstance(_zero, color: vm.Vector4(0.95, 0.95, 0.9, 0.35));
      _ar.add(_Arrow());
    }
    _marksNode = _layer('marcas', _marks);
    _sparksNode = _layer('efectos', _sparks);
    _arrowsNode = _layer('flechas', _arrows);
    _trailsNode = _layer('estelas', _trails);
    root
      ..add(_marksNode)
      ..add(_sparksNode)
      ..add(_arrowsNode)
      ..add(_trailsNode);
  }

  static const maxMarks = 12, maxSparks = 200, maxArrows = 24;
  static const maxWalls = 2;
  static final _zero = vm.Matrix4.zero();

  final Node root = Node(name: 'peleas');
  late final InstancedMesh _marks, _sparks, _arrows, _trails;
  late final Node _marksNode, _sparksNode, _arrowsNode, _trailsNode;
  final Map<int, _Wall> _walls = {};
  final List<_Spark> _sp = [];
  final List<_Arrow> _ar = [];
  int _nextSpark = 0;
  double _time = 0;
  final math.Random _rng = math.Random(11);

  static Node _layer(String name, InstancedMesh m) => Node(name: name)
    ..addComponent(InstancedMeshComponent(m))
    ..shadowCastingMode = ShadowCastingMode.off
    ..layers = RenderLayers.clouds
    ..visible = false;

  static MeshGeometry _geo(WallArrays a) => MeshGeometry.fromArrays(
    positions: a.positions,
    normals: a.normals,
    colors: a.colors,
    indices: a.idx,
    bounds: _bounds(a),
    retainCpuData: false,
  );

  static vm.Aabb3 _bounds(WallArrays a) {
    final min = vm.Vector3.all(double.infinity);
    final max = vm.Vector3.all(-double.infinity);
    for (var i = 0; i < a.pos.length; i += 3) {
      final v = vm.Vector3(a.pos[i], a.pos[i + 1], a.pos[i + 2]);
      min.setValues(
        math.min(min.x, v.x),
        math.min(min.y, v.y),
        math.min(min.z, v.z),
      );
      max.setValues(
        math.max(max.x, v.x),
        math.max(max.y, v.y),
        math.max(max.z, v.z),
      );
    }
    return vm.Aabb3.minMax(min, max);
  }

  /// Gira +Y hacia [up].
  static vm.Quaternion _orient(vm.Vector3 up) =>
      vm.Quaternion.fromTwoVectors(vm.Vector3(0, 1, 0), up.normalized());

  // ── Paredes ──────────────────────────────────────────────────────────

  /// Arma la pared de [z]. [ground]: altura del suelo en 32 puntos del
  /// borde (tierra).
  void addZone(FightZone z, {List<double>? ground}) {
    removeZone(z.id);
    final arrays = switch (z.shape) {
      ZoneShape.ground => ZoneWallMesh.ring(
        z.radius,
        FightZone.wallHeight,
        ground ?? List.filled(ZoneWallMesh.sides, 0),
        seed: z.id,
      ),
      ZoneShape.air => ZoneWallMesh.sphere(z.radius, seed: z.id),
      ZoneShape.water => ZoneWallMesh.cylinder(
        z.radius,
        -(z.waterDepth + 0.5),
        FightZone.waterTop,
        seed: z.id,
      ),
    };
    final tint = switch (z.shape) {
      ZoneShape.ground => vm.Vector3(1.0, 0.82, 0.45),
      ZoneShape.air => vm.Vector3(0.6, 0.85, 1.0),
      ZoneShape.water => vm.Vector3(0.45, 0.95, 0.85),
    };
    final mat = UnlitMaterial()
      ..alphaMode = AlphaMode.blend
      ..baseColorFactor = vm.Vector4(tint.x, tint.y, tint.z, 0);
    final node = Node(name: 'zona-${z.id}', mesh: Mesh(_geo(arrays), mat))
      ..localTransform = vm.Matrix4.compose(
        z.center,
        _orient(z.up),
        vm.Vector3.all(1),
      )
      ..shadowCastingMode = ShadowCastingMode.off
      ..layers = RenderLayers.clouds
      ..visible = false;
    root.add(node);
    _walls[z.id] = _Wall(z, node, mat, tint);
  }

  void removeZone(int id) {
    final w = _walls.remove(id);
    if (w != null) root.remove(w.node);
  }

  // ── Marcas en el suelo (técnicas al jugador, nocturnas) ──────────────

  final List<({vm.Vector3 at, double radius, double fill, vm.Vector3 color})>
  _markList = [];

  /// Esta marca se dibuja en este cuadro ([fill] 0–1: cuánto falta).
  void mark(vm.Vector3 at, double radius, double fill, {vm.Vector3? color}) {
    if (_markList.length * 2 + 2 > maxMarks) return;
    _markList.add((
      at: at,
      radius: radius,
      fill: fill.clamp(0, 1),
      color: color ?? vm.Vector3(1, 0.35, 0.2),
    ));
  }

  // ── Efectos ──────────────────────────────────────────────────────────

  /// Color de cada elemento.
  static vm.Vector3 elementColor(CreatureElement e) => switch (e) {
    CreatureElement.fire => vm.Vector3(2.2, 0.9, 0.3),
    CreatureElement.water => vm.Vector3(0.4, 1.1, 2.0),
    CreatureElement.wind => vm.Vector3(1.4, 1.9, 1.6),
    CreatureElement.plant => vm.Vector3(0.6, 1.8, 0.5),
    CreatureElement.earth => vm.Vector3(1.2, 0.85, 0.5),
    CreatureElement.stone => vm.Vector3(1.1, 1.05, 1.0),
    CreatureElement.light => vm.Vector3(2.2, 2.0, 1.2),
  };

  /// Un proyectil de chispas de [from] a [to] en [time] s.
  void bolt(
    vm.Vector3 from,
    vm.Vector3 to,
    vm.Vector3 color, {
    double time = 0.35,
  }) {
    final v = (to - from) / time;
    for (var i = 0; i < 14; i++) {
      final s = _take();
      s.pos.setFrom(from + _jitter(0.25));
      s.vel.setFrom(v + _jitter(0.6));
      s
        ..life = time + 0.05 * i / 14
        ..age = -0.02 * i
        ..size = 0.09
        ..color.setFrom(color);
    }
  }

  /// Estallido en [at] ([big]: reacción o quiebre).
  void burst(vm.Vector3 at, vm.Vector3 color, {bool big = false}) {
    final n = big ? 40 : 18;
    for (var i = 0; i < n; i++) {
      final s = _take();
      s.pos.setFrom(at);
      s.vel.setFrom(_jitter(big ? 4 : 2.2));
      s
        ..life = big ? 0.9 : 0.55
        ..age = 0
        ..size = big ? 0.13 : 0.08
        ..color.setFrom(color);
    }
  }

  /// La estela de un hechizo en vuelo (§17.6): unas chispas por cuadro.
  void trail(vm.Vector3 at, vm.Vector3 color, {double size = 0.11}) {
    for (var i = 0; i < 3; i++) {
      final s = _take();
      s.pos.setFrom(at + _jitter(0.06));
      s.vel.setFrom(_jitter(0.5));
      s
        ..life = 0.3
        ..age = 0
        ..size = size
        ..color.setFrom(color);
    }
  }

  /// Chispas donde algo choca con la pared (lanzado desde fuera).
  void fizzle(vm.Vector3 at) => burst(at, vm.Vector3(1.6, 1.4, 0.9));

  /// Las flechas en vuelo de este cuadro (`combate.md` §5): se dibujan
  /// donde las deja su física; las clavadas se encogen en 1 s.
  void arrows(List<Arrow> list) {
    for (var i = 0; i < maxArrows; i++) {
      final a = _ar[i];
      if (i >= list.length) {
        a.alive = false;
        continue;
      }
      final f = list[i];
      a.alive = true;
      a.from.setFrom(f.position);
      if (!f.stuck && f.velocity.length2 > 1e-6) {
        a.to.setFrom(f.velocity.normalized());
      }
      a.t = 1 - f.shown;
      a.speed = f.stuck ? 0 : f.velocity.length;
    }
  }

  _Spark _take() {
    final s = _sp[_nextSpark];
    _nextSpark = (_nextSpark + 1) % maxSparks;
    return s;
  }

  vm.Vector3 _jitter(double k) => vm.Vector3(
    _rng.nextDouble() * 2 - 1,
    _rng.nextDouble() * 2 - 1,
    _rng.nextDouble() * 2 - 1,
  )..scale(k);

  // ── Cuadro ───────────────────────────────────────────────────────────

  final vm.Matrix4 _m = vm.Matrix4.zero();
  final vm.Vector4 _c = vm.Vector4.zero();
  final vm.Quaternion _q = vm.Quaternion.identity();

  /// Avanza efectos y fundidos. [camera]: para elegir las paredes que se
  /// dibujan (≤ [maxWalls], las más cercanas).
  void update(double dt, vm.Vector3 camera) {
    _time += dt;
    // Paredes: fundido de la zona y latido suave de las runas.
    final walls = _walls.values.toList()
      ..sort(
        (a, b) => (a.zone.center.distanceTo(camera) - a.zone.radius).compareTo(
          b.zone.center.distanceTo(camera) - b.zone.radius,
        ),
      );
    for (var i = 0; i < walls.length; i++) {
      final w = walls[i];
      // Sin sala (§18.1): la pared solo asoma a < 3 u del borde.
      final edge = (1 -
              (w.zone.radius - w.zone.flatDistance(camera)).abs() / 3)
          .clamp(0.0, 1.0);
      final f = w.zone.fade * edge * 0.7;
      final show = i < maxWalls && f > 0.01;
      w.node.visible = show;
      if (show) {
        final pulse = 0.85 + 0.15 * math.sin(_time * 1.3 + w.zone.id);
        w.mat.baseColorFactor = vm.Vector4(
          w.tint.x,
          w.tint.y,
          w.tint.z,
          f * pulse,
        );
      }
    }
    // Marcas: anillo tenue y disco que se llena.
    var k = 0;
    for (final mk in _markList) {
      final up = mk.at.normalized();
      _q.setFrom(_orient(up));
      final pos = mk.at + up * 0.05;
      _m.setFromTranslationRotationScale(
        pos,
        _q,
        vm.Vector3(mk.radius, 1, mk.radius),
      );
      _marks.setInstanceTransform(k, _m);
      _c.setValues(mk.color.x, mk.color.y, mk.color.z, 0.25);
      _marks.setInstanceColor(k++, _c);
      final r = mk.radius * mk.fill;
      _m.setFromTranslationRotationScale(
        pos + up * 0.01,
        _q,
        vm.Vector3(r, 1, r),
      );
      _marks.setInstanceTransform(k, _m);
      _c.setValues(mk.color.x * 1.4, mk.color.y * 1.4, mk.color.z * 1.4, 0.6);
      _marks.setInstanceColor(k++, _c);
    }
    for (var i = k; i < maxMarks; i++) {
      _marks.setInstanceTransform(i, _zero);
    }
    _marksNode.visible = k > 0;
    _markList.clear();
    // Chispas: nacen y mueren con fundido de tamaño.
    var any = false;
    for (var i = 0; i < maxSparks; i++) {
      final s = _sp[i];
      if (s.life <= 0) continue;
      s.age += dt;
      if (s.age >= s.life) {
        s.life = 0;
        _sparks.setInstanceTransform(i, _zero);
        continue;
      }
      if (s.age < 0) continue;
      any = true;
      s.pos.addScaled(s.vel, dt);
      s.vel.scale(1 - 1.5 * dt);
      final t = s.age / s.life;
      final fade = math.min(1.0, math.min(t * 8, (1 - t) * 3));
      final sz = s.size * fade;
      _m.setFromTranslationRotationScale(
        s.pos,
        vm.Quaternion.identity(),
        vm.Vector3.all(sz),
      );
      _sparks.setInstanceTransform(i, _m);
      _c.setValues(s.color.x, s.color.y, s.color.z, fade);
      _sparks.setInstanceColor(i, _c);
    }
    _sparksNode.visible = any;
    // Flechas.
    var arrows = false, trails = false;
    for (var i = 0; i < maxArrows; i++) {
      final a = _ar[i];
      if (!a.alive || a.to.length2 < 0.5) {
        _arrows.setInstanceTransform(i, _zero);
        _trails.setInstanceTransform(i, _zero);
        continue;
      }
      // La estela: lo que recorrió en los últimos 0,15 s, fina.
      if (a.speed > 1) {
        trails = true;
        final len = math.min(a.speed * 0.15, 5.0);
        _q.setFrom(vm.Quaternion.fromTwoVectors(vm.Vector3(0, 0, 1), a.to));
        _m.setFromTranslationRotationScale(
          a.from - a.to * (0.35 + len / 2),
          _q,
          vm.Vector3(0.012, 0.012, len / 2),
        );
        _trails.setInstanceTransform(i, _m);
      } else {
        _trails.setInstanceTransform(i, _zero);
      }
      arrows = true;
      // `to` guarda la dirección; `t` el encogerse de la clavada.
      final k = 1 - a.t.clamp(0.0, 1.0);
      _q.setFrom(vm.Quaternion.fromTwoVectors(vm.Vector3(0, 0, 1), a.to));
      _m.setFromTranslationRotationScale(
        a.from - a.to * 0.17,
        _q,
        vm.Vector3(0.025 * k, 0.025 * k, 0.35 * k),
      );
      _arrows.setInstanceTransform(i, _m);
    }
    _arrowsNode.visible = arrows;
    _trailsNode.visible = trails;
  }

  /// Draws de este cuadro (para el presupuesto, §11).
  int get draws =>
      _walls.values.where((w) => w.node.visible).length +
      (_marksNode.visible ? 1 : 0) +
      (_sparksNode.visible ? 1 : 0) +
      (_arrowsNode.visible ? 1 : 0) +
      (_trailsNode.visible ? 1 : 0);
}

class _Wall {
  _Wall(this.zone, this.node, this.mat, this.tint);
  final FightZone zone;
  final Node node;
  final UnlitMaterial mat;
  final vm.Vector3 tint;
}

class _Spark {
  final vm.Vector3 pos = vm.Vector3.zero(), vel = vm.Vector3.zero();
  final vm.Vector3 color = vm.Vector3.zero();
  double age = 0, life = 0, size = 0;
}

class _Arrow {
  final vm.Vector3 from = vm.Vector3.zero(), to = vm.Vector3.zero();
  double t = 0, speed = 0;
  bool alive = false;
}
