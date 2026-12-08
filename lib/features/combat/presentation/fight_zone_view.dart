import 'dart:math' as math;

import 'package:flutter_scene/scene.dart';
import 'package:vector_math/vector_math.dart' as vm;

import '../../../app/render_layers.dart';
import '../../creatures/domain/creature_family.dart';
import '../data/zone_wall_mesh.dart';
import '../domain/bow.dart';
import '../domain/fight_zone.dart';

/// Medidas del muñeco a la vista (§18.5).
abstract final class TrainingDummyLook {
  /// Centro del saco sobre los pies.
  static const sackY = 0.36;
}

/// Las piezas del claro de práctica (`tutorial_combate.md` §2).
enum PropKind { sack, arm, target }

/// Medidas de la diana y del armero a la vista.
abstract final class PropLook {
  /// Centro del disco de la diana sobre los pies y su radio.
  static const targetY = 0.5, targetRadius = 0.32;

  /// Se dibujan a menos de esto de la cámara (§2).
  static const drawRange = 60.0;

  /// El brazo del muñeco de brazo: largo (u) y vaivén en reposo (rad).
  static const armLength = 0.55, armIdle = 0.5;

  /// El estandarte junto al armero (§2.1): alto del poste, tamaño del
  /// banderín y hasta dónde se ve (u).
  static const bannerHeight = 3.2, flagLength = 0.9, flagWidth = 0.5;
  static const bannerRange = 400.0;
}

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
      color: color ?? areaRed,
    ));
  }

  /// El rojo de las áreas (§18.8). Tenue: de pie adentro, en 1.ª persona
  /// el disco llena la mitad de abajo de la pantalla, así que nunca la
  /// tiñe (antes, 0,6 de opacidad ×1,4: un velo naranja).
  static final areaRed = vm.Vector3(1.0, 0.12, 0.08);

  /// Opacidad del área entera y del disco que se llena (§18.8).
  static const areaAlpha = 0.1, areaFillAlpha = 0.22;

  // ── Efectos ──────────────────────────────────────────────────────────

  /// Color de cada elemento.
  /// Saturados, con el canal más fuerte ≤ 1,4 (§18.6: más se lava a
  /// blanco o rosa).
  static vm.Vector3 elementColor(CreatureElement e) => switch (e) {
    CreatureElement.fire => vm.Vector3(1.4, 0.4, 0.06),
    CreatureElement.water => vm.Vector3(0.15, 0.5, 1.35),
    CreatureElement.wind => vm.Vector3(0.6, 1.3, 1.0),
    CreatureElement.plant => vm.Vector3(0.35, 1.25, 0.25),
    CreatureElement.earth => vm.Vector3(0.75, 0.5, 0.25),
    CreatureElement.stone => vm.Vector3(0.8, 0.76, 0.7),
    CreatureElement.light => vm.Vector3(1.4, 1.2, 0.5),
  };

  /// Las chispas se achican y se apagan cerca de la cámara (§18.6):
  /// enteras a [nearFull] u, nada a [nearNone] u.
  static const nearFull = 1.4, nearNone = 0.5;

  /// Un proyectil de chispas de [from] a [to] en [time] s.
  void bolt(
    vm.Vector3 from,
    vm.Vector3 to,
    vm.Vector3 color, {
    double time = 0.35,
  }) {
    // Una bola compacta con estela (§18.8): las de atrás salen después y
    // más chicas, todas llegan juntas al blanco.
    final v = (to - from) / time;
    for (var i = 0; i < 16; i++) {
      final s = _take();
      s.pos.setFrom(from + _jitter(0.05));
      s.vel.setFrom(v + _jitter(0.12));
      s
        ..life = time + 0.04
        ..age = -0.012 * i
        ..size = i == 0 ? 0.16 : 0.11 * (1 - i / 20)
        ..color.setFrom(color);
    }
  }

  /// Estallido en [at] ([big]: reacción o quiebre). [scale] achica el
  /// tamaño y la apertura; [life], la duración (el golpe cuerpo a cuerpo
  /// usa [hitScale] y [hitLife], §18.16).
  void burst(vm.Vector3 at, vm.Vector3 color,
      {bool big = false, double scale = 1, double life = 1}) {
    final n = big ? 40 : 18;
    for (var i = 0; i < n; i++) {
      final s = _take();
      s.pos.setFrom(at);
      s.vel.setFrom(_jitter((big ? 4 : 2.2) * scale));
      s
        ..life = (big ? 0.9 : 0.55) * life
        ..age = 0
        ..size = (big ? 0.13 : 0.08) * scale
        ..color.setFrom(color);
    }
  }

  /// El estallido de un golpe tuyo cuerpo a cuerpo (§18.16): a 1/3 del
  /// tamaño y más breve; de cerca tapaba media pantalla.
  static const hitScale = 1 / 3, hitLife = 0.6;

  /// Un estallido chico y suave (las técnicas de las salvajes, §18.6):
  /// pocas chispas pequeñas que se abren bajo y despacio.
  void soft(vm.Vector3 at, vm.Vector3 color) {
    for (var i = 0; i < 14; i++) {
      final s = _take();
      s.pos.setFrom(at + _jitter(0.15));
      s.vel.setFrom(_jitter(1.2));
      s
        ..life = 0.6
        ..age = -0.01 * i
        ..size = 0.05
        ..color.setFrom(color);
    }
  }

  /// La estela de un hechizo en vuelo (§17.6): unas chispas por cuadro;
  /// con [core], además el núcleo caliente (más grande y claro) donde va
  /// el proyectil, para que se lo vea viajar.
  void trail(vm.Vector3 at, vm.Vector3 color,
      {double size = 0.11, vm.Vector3? core}) {
    if (core != null) {
      final s = _take();
      s.pos.setFrom(at);
      s.vel.setZero();
      s
        ..life = 0.05
        ..age = 0
        ..size = size * 2.2
        ..color.setFrom(core);
    }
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
    s.near = 1;
    return s;
  }

  /// El fundido cercano de la estela del filo: llega más cerca que las
  /// chispas (se ve cruzar la pantalla, §18.10).
  static const edgeNear = 0.4;

  /// Un punto de la estela del filo (§18.10): quieto, fino y breve.
  /// [near]: su fundido cercano (la hoja de la vista, a 0,2–0,6 u del
  /// ojo, usa [bladeNear], §18.16).
  void edge(vm.Vector3 at, vm.Vector3 color,
      {double size = 0.022, double near = edgeNear}) {
    final s = _take();
    s.pos.setFrom(at);
    s.vel.setZero();
    s
      ..life = 0.16
      ..age = 0
      ..size = size
      ..near = near
      ..color.setFrom(color);
  }

  /// El fundido cercano de la estela pegada a la hoja de la vista: nada
  /// a 0,06 u, entera a 0,17 u.
  static const bladeNear = 0.12;

  vm.Vector3 _jitter(double k) => vm.Vector3(
    _rng.nextDouble() * 2 - 1,
    _rng.nextDouble() * 2 - 1,
    _rng.nextDouble() * 2 - 1,
  )..scale(k);

  // ── Muñeco de práctica (§18.5) ──────────────────────────────────────

  Node? _dummyNode;
  final vm.Quaternion _dummyBase = vm.Quaternion.identity();
  final vm.Vector3 _dummySwayAxis = vm.Vector3(1, 0, 0);
  double _dummySway = 0;

  /// Pone el muñeco con los pies en [at] (null lo quita), con la cara
  /// hacia [facing]. Un poste, un travesaño, el saco y la cabeza de paja.
  void dummy(vm.Vector3? at, {vm.Vector3? facing}) {
    final old = _dummyNode;
    if (old != null) root.remove(old);
    _dummyNode = null;
    if (at == null) return;
    PhysicallyBasedMaterial mat(double r, double g, double b) =>
        PhysicallyBasedMaterial()
          ..baseColorFactor = vm.Vector4(r, g, b, 1)
          ..roughnessFactor = 0.95
          ..metallicFactor = 0;
    final wood = mat(0.36, 0.23, 0.13), straw = mat(0.86, 0.72, 0.38);
    final rope = mat(0.55, 0.42, 0.25);
    Node part(Geometry g, Material m, double y) => Node(mesh: Mesh(g, m))
      ..position = vm.Vector3(0, y, 0);
    final n = Node(name: 'muneco')
      ..add(part(CuboidGeometry(vm.Vector3(0.32, 0.03, 0.06)), wood, 0.015))
      ..add(part(CuboidGeometry(vm.Vector3(0.06, 0.03, 0.32)), wood, 0.015))
      ..add(part(
          CylinderGeometry(
              bottomRadius: 0.025, topRadius: 0.022, height: 0.5, radialSegments: 6),
          wood,
          0.25))
      ..add(part(
          CylinderGeometry(
              bottomRadius: 0.12, topRadius: 0.14, height: 0.26, radialSegments: 8),
          straw,
          TrainingDummyLook.sackY))
      ..add(part(
          CylinderGeometry(
              bottomRadius: 0.145, topRadius: 0.145, height: 0.03, radialSegments: 8),
          rope,
          TrainingDummyLook.sackY + 0.06))
      ..add(part(CuboidGeometry(vm.Vector3(0.42, 0.035, 0.035)), wood, 0.44))
      ..add(part(SphereGeometry(radius: 0.08, segments: 8, rings: 6), straw, 0.55));
    final up = at.normalized();
    // De +Y al «arriba» del lugar, y luego girado para mirar a [facing].
    final q = _orient(up);
    if (facing != null) {
      final f = facing - up * facing.dot(up);
      if (f.length2 > 1e-6) {
        final localF = q.conjugated().rotated(f.normalized());
        q.setFrom(q * vm.Quaternion.axisAngle(
            vm.Vector3(0, 1, 0), math.atan2(localF.x, localF.z)));
      }
    }
    _dummyBase.setFrom(q);
    n
      ..position = at
      ..rotation = q;
    _dummyNode = n;
    _dummySway = 0;
    root.add(n);
  }

  /// El muñeco recibió un golpe que viene en [dir] (del jugador al saco):
  /// se mece hacia allá y vuelve.
  void dummyHit(vm.Vector3 dir) {
    final n = _dummyNode;
    if (n == null) return;
    final local = _dummyBase.conjugated().rotated(dir);
    // Eje horizontal perpendicular al golpe (se inclina hacia donde va).
    _dummySwayAxis.setValues(local.z, 0, -local.x);
    if (_dummySwayAxis.length2 < 1e-6) _dummySwayAxis.setValues(1, 0, 0);
    _dummySwayAxis.normalize();
    _dummySway = 1;
  }

  void _tickDummy(double dt) {
    final n = _dummyNode;
    if (n == null || _dummySway <= 0) return;
    _dummySway = math.max(0, _dummySway - dt / 0.8);
    final t = 1 - _dummySway;
    final a = 0.28 * _dummySway * math.sin(t * math.pi * 4);
    n.rotation = _dummyBase * vm.Quaternion.axisAngle(_dummySwayAxis, a);
  }

  // ── Piezas del claro de práctica (`tutorial_combate.md` §2) ─────────

  final Map<String, _PropNode> _propNodes = {};

  static PhysicallyBasedMaterial _mat(double r, double g, double b) =>
      PhysicallyBasedMaterial()
        ..baseColorFactor = vm.Vector4(r, g, b, 1)
        ..roughnessFactor = 0.95
        ..metallicFactor = 0;

  static Node _part(Geometry g, Material m, double x, double y, double z) =>
      Node(mesh: Mesh(g, m))..position = vm.Vector3(x, y, z);

  /// De +Y al «arriba» de [at], girado para que +Z mire a [facing].
  vm.Quaternion _place(vm.Vector3 at, vm.Vector3? facing) {
    final up = at.normalized();
    final q = _orient(up);
    if (facing != null) {
      final f = facing - up * facing.dot(up);
      if (f.length2 > 1e-6) {
        final localF = q.conjugated().rotated(f.normalized());
        q.setFrom(q * vm.Quaternion.axisAngle(
            vm.Vector3(0, 1, 0), math.atan2(localF.x, localF.z)));
      }
    }
    return q;
  }

  /// Pone la pieza [key] de clase [kind] con los pies en [at], de cara a
  /// [facing]; [kind] null la quita.
  void prop(String key, PropKind? kind, {vm.Vector3? at, vm.Vector3? facing}) {
    final old = _propNodes.remove(key);
    if (old != null) root.remove(old.node);
    if (kind == null || at == null) return;
    final wood = _mat(0.36, 0.23, 0.13), straw = _mat(0.86, 0.72, 0.38);
    final n = Node(name: key);
    Node? arm;
    switch (kind) {
      case PropKind.sack:
      case PropKind.arm:
        n
          ..add(_part(CuboidGeometry(vm.Vector3(0.32, 0.03, 0.32)), wood, 0, 0.015, 0))
          ..add(_part(
              CylinderGeometry(
                  bottomRadius: 0.025, topRadius: 0.022, height: 0.5, radialSegments: 6),
              wood, 0, 0.25, 0))
          ..add(_part(
              CylinderGeometry(
                  bottomRadius: 0.12, topRadius: 0.14, height: 0.26, radialSegments: 8),
              straw, 0, TrainingDummyLook.sackY, 0))
          ..add(_part(SphereGeometry(radius: 0.08, segments: 8, rings: 6), straw, 0, 0.55, 0));
        if (kind == PropKind.arm) {
          // El brazo: un listón rojo que gira en el hombro (derecho del
          // muñeco), con una banda roja en el saco: se distingue de los
          // otros muñecos de lejos (§3).
          final paint = _mat(0.78, 0.16, 0.12);
          arm = Node(name: '$key-brazo')..position = vm.Vector3(-0.15, 0.46, 0);
          arm.add(_part(CuboidGeometry(vm.Vector3(0.05, 0.05, PropLook.armLength)),
              paint, 0, 0, PropLook.armLength / 2 - 0.02));
          n
            ..add(arm)
            ..add(_part(
                CylinderGeometry(
                    bottomRadius: 0.15, topRadius: 0.15, height: 0.05, radialSegments: 8),
                paint, 0, TrainingDummyLook.sackY + 0.04, 0));
        }
      case PropKind.target:
        // Un caballete con el disco: paja, anillo rojo y centro.
        n
          ..add(_part(CuboidGeometry(vm.Vector3(0.04, 0.62, 0.04)), wood, -0.22, 0.31, -0.05))
          ..add(_part(CuboidGeometry(vm.Vector3(0.04, 0.62, 0.04)), wood, 0.22, 0.31, -0.05))
          ..add(Node(
              mesh: Mesh(
                  CylinderGeometry(
                      bottomRadius: PropLook.targetRadius,
                      topRadius: PropLook.targetRadius,
                      height: 0.05,
                      radialSegments: 14),
                  straw))
            ..position = vm.Vector3(0, PropLook.targetY, 0)
            ..rotation = vm.Quaternion.axisAngle(vm.Vector3(1, 0, 0), math.pi / 2))
          ..add(Node(
              mesh: Mesh(
                  CylinderGeometry(
                      bottomRadius: 0.16, topRadius: 0.16, height: 0.055, radialSegments: 12),
                  _mat(0.75, 0.18, 0.14)))
            ..position = vm.Vector3(0, PropLook.targetY, 0)
            ..rotation = vm.Quaternion.axisAngle(vm.Vector3(1, 0, 0), math.pi / 2))
          ..add(Node(
              mesh: Mesh(
                  CylinderGeometry(
                      bottomRadius: 0.06, topRadius: 0.06, height: 0.06, radialSegments: 10),
                  _mat(0.95, 0.85, 0.5)))
            ..position = vm.Vector3(0, PropLook.targetY, 0)
            ..rotation = vm.Quaternion.axisAngle(vm.Vector3(1, 0, 0), math.pi / 2));
    }
    final q = _place(at, facing);
    n
      ..position = at
      ..rotation = q;
    root.add(n);
    _propNodes[key] = _PropNode(n, q, arm);
  }

  /// El armero (`tutorial_combate.md` §2): un estante con los 4 estilos
  /// colgados; null lo quita. No se golpea.
  void rack(vm.Vector3? at, {vm.Vector3? facing}) {
    final old = _propNodes.remove(_rackKey);
    if (old != null) root.remove(old.node);
    _bannerAt(at, facing);
    if (at == null) return;
    final wood = _mat(0.36, 0.23, 0.13), steel = _mat(0.62, 0.66, 0.7);
    final n = Node(name: _rackKey)
      ..add(_part(CuboidGeometry(vm.Vector3(0.05, 0.6, 0.05)), wood, -0.38, 0.3, 0))
      ..add(_part(CuboidGeometry(vm.Vector3(0.05, 0.6, 0.05)), wood, 0.38, 0.3, 0))
      ..add(_part(CuboidGeometry(vm.Vector3(0.84, 0.05, 0.06)), wood, 0, 0.56, 0))
      // Espada y escudo, mandoble, arco y bastón (de izquierda a derecha
      // vistos de frente).
      ..add(_part(CuboidGeometry(vm.Vector3(0.03, 0.3, 0.015)), steel, 0.27, 0.38, 0.05))
      ..add(_part(
          CylinderGeometry(bottomRadius: 0.09, topRadius: 0.09, height: 0.03, radialSegments: 10)
            ,
          _mat(0.55, 0.35, 0.2), 0.2, 0.35, 0.06)
        ..rotation = vm.Quaternion.axisAngle(vm.Vector3(1, 0, 0), math.pi / 2))
      ..add(_part(CuboidGeometry(vm.Vector3(0.04, 0.46, 0.015)), steel, 0.07, 0.3, 0.05))
      ..add(_part(CuboidGeometry(vm.Vector3(0.025, 0.44, 0.025)), _mat(0.5, 0.32, 0.16), -0.09, 0.32, 0.05))
      ..add(_part(CuboidGeometry(vm.Vector3(0.025, 0.46, 0.025)), wood, -0.25, 0.3, 0.05))
      ..add(_part(SphereGeometry(radius: 0.045, segments: 8, rings: 6), _mat(0.4, 0.65, 1.0), -0.25, 0.55, 0.05));
    final q = _place(at, facing);
    n
      ..position = at
      ..rotation = q;
    root.add(n);
    _propNodes[_rackKey] = _PropNode(n, q, null);
  }

  static const _rackKey = 'armero';

  // El estandarte del claro (`tutorial_combate.md` §2.1): un poste alto
  // con un banderín que ondea y una luz suave arriba, visible de lejos
  // para encontrar el claro. 3 draws.
  Node? _banner, _flag;
  UnlitMaterial? _flagMat, _lampMat;

  void _bannerAt(vm.Vector3? rackAt, vm.Vector3? facing) {
    final old = _banner;
    if (old != null) root.remove(old);
    _banner = _flag = null;
    if (rackAt == null) return;
    const h = PropLook.bannerHeight;
    final flagMat = _flagMat ??= UnlitMaterial()
      ..baseColorFactor = vm.Vector4(1.0, 0.62, 0.22, 1);
    final lampMat = _lampMat ??= UnlitMaterial()
      ..baseColorFactor = vm.Vector4(1.0, 0.9, 0.6, 1);
    // El banderín cuelga del poste por su borde (+X del nodo).
    final flag = Node()
      ..position = vm.Vector3(0, h - PropLook.flagWidth / 2 - 0.05, 0)
      ..add(_part(
          CuboidGeometry(vm.Vector3(
              PropLook.flagLength, PropLook.flagWidth, 0.02)),
          flagMat,
          PropLook.flagLength / 2,
          0,
          0));
    final q = _place(rackAt, facing);
    final n = Node(name: 'estandarte')
      ..add(_part(
          CylinderGeometry(
              bottomRadius: 0.045, topRadius: 0.035, height: h, radialSegments: 6),
          _mat(0.36, 0.23, 0.13),
          0,
          h / 2,
          0))
      ..add(flag)
      ..add(_part(SphereGeometry(radius: 0.1, segments: 8, rings: 6), lampMat,
          0, h + 0.08, 0))
      // A la izquierda del armero, visto de frente.
      ..position = rackAt + q.rotated(vm.Vector3(-0.9, 0, -0.2))
      ..rotation = q;
    root.add(n);
    _banner = n;
    _flag = flag;
  }

  void _tickBanner() {
    final n = _banner, flag = _flag;
    if (n == null || flag == null) return;
    n.visible = n.position.distanceTo(_camera) < PropLook.bannerRange;
    if (!n.visible) return;
    // Ondea con el viento y la luz late despacio.
    final a = 0.5 * math.sin(_time * 1.7) + 0.18 * math.sin(_time * 4.3);
    flag.rotation = vm.Quaternion.axisAngle(vm.Vector3(0, 1, 0), a);
    final k = 0.85 + 0.15 * math.sin(_time * 2.1);
    _lampMat?.baseColorFactor = vm.Vector4(k, 0.9 * k, 0.6 * k, 1);
  }

  /// La pieza [key] recibió un golpe que viene en [dir]: se mece.
  void propHit(String key, vm.Vector3 dir) {
    final p = _propNodes[key];
    if (p == null) return;
    final local = p.base.conjugated().rotated(dir);
    p.axis.setValues(local.z, 0, -local.x);
    if (p.axis.length2 < 1e-6) p.axis.setValues(1, 0, 0);
    p.axis.normalize();
    p.sway = 1;
  }

  /// El brazo del muñeco [key]: [raise] 0–1 (alzado, brilla en ámbar) y
  /// [swing] 0–1 (el barrido de lado a lado al frente).
  void armPose(String key, double raise, double swing) {
    final arm = _propNodes[key]?.arm;
    if (arm == null) return;
    // Alzado: hacia atrás y arriba; barriendo: de su derecha al frente
    // y a su izquierda.
    // Quieto (lejos o de lado), mece el brazo despacio para que se lea
    // como el muñeco que barre (§3).
    final idle = raise <= 0 && swing <= 0
        ? PropLook.armIdle * math.sin(_time * 2.4)
        : 0.0;
    final yaw = swing > 0 ? -math.pi / 2 + math.pi * swing : -math.pi / 2 + idle;
    final pitch = swing > 0 ? 0.0 : -1.1 * raise;
    arm.rotation = vm.Quaternion.axisAngle(vm.Vector3(0, 1, 0), yaw) *
        vm.Quaternion.axisAngle(vm.Vector3(1, 0, 0), pitch);
    // El destello ámbar del aviso (como la mordida, §3).
    if (raise > 0.6 && _rng.nextDouble() < 0.25) {
      final g = arm.globalTransform;
      trail(vm.Vector3(g[12], g[13], g[14]), vm.Vector3(2.4, 1.6, 0.4), size: 0.03);
    }
  }

  void _tickProps(double dt) {
    for (final p in _propNodes.values) {
      p.node.visible = p.node.position.distanceTo(_camera) < PropLook.drawRange;
      if (p.sway <= 0) continue;
      p.sway = math.max(0, p.sway - dt / 0.8);
      final t = 1 - p.sway;
      final a = 0.28 * p.sway * math.sin(t * math.pi * 4);
      p.node.rotation = p.base * vm.Quaternion.axisAngle(p.axis, a);
    }
  }

  // ── Cuadro ───────────────────────────────────────────────────────────

  final vm.Vector3 _camera = vm.Vector3.zero();
  final vm.Matrix4 _m = vm.Matrix4.zero();
  final vm.Vector4 _c = vm.Vector4.zero();
  final vm.Quaternion _q = vm.Quaternion.identity();

  /// Avanza efectos y fundidos. [camera]: para elegir las paredes que se
  /// dibujan (≤ [maxWalls], las más cercanas).
  void update(double dt, vm.Vector3 camera) {
    _time += dt;
    _camera.setFrom(camera);
    _tickDummy(dt);
    _tickProps(dt);
    _tickBanner();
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
      _c.setValues(mk.color.x, mk.color.y, mk.color.z, areaAlpha);
      _marks.setInstanceColor(k++, _c);
      final r = mk.radius * mk.fill;
      _m.setFromTranslationRotationScale(
        pos + up * 0.01,
        _q,
        vm.Vector3(r, 1, r),
      );
      _marks.setInstanceTransform(k, _m);
      _c.setValues(mk.color.x, mk.color.y, mk.color.z, areaFillAlpha);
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
      // Nunca en la cara de la cámara (§18.6): se achica y se apaga.
      final near = ((s.pos.distanceTo(_camera) - nearNone * s.near) /
              ((nearFull - nearNone) * s.near))
          .clamp(0.0, 1.0);
      final fade = math.min(1.0, math.min(t * 8, (1 - t) * 3)) * near;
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

  /// Escala de la distancia del fundido cercano (1: chispas; la estela
  /// del filo puede ir más cerca, [FightZoneView.edgeNear]).
  double near = 1;
}

class _Arrow {
  final vm.Vector3 from = vm.Vector3.zero(), to = vm.Vector3.zero();
  double t = 0, speed = 0;
  bool alive = false;
}

/// Una pieza del claro a la vista: su nodo, su giro de base, el brazo (si
/// tiene) y el mecerse tras un golpe.
class _PropNode {
  _PropNode(this.node, this.base, this.arm);
  final Node node;
  final vm.Quaternion base;
  final Node? arm;
  final vm.Vector3 axis = vm.Vector3(1, 0, 0);
  double sway = 0;
}
