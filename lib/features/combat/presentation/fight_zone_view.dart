import 'dart:math' as math;

import 'package:flutter_scene/scene.dart';
import 'package:vector_math/vector_math.dart' as vm;

import '../../../app/render_layers.dart';
import '../../creatures/domain/creature_family.dart';
import '../../mount/data/mesh_arrays.dart';
import '../data/arrow_mesh.dart';
import '../data/practice_prop_meshes.dart';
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

  /// El brazo del muñeco de brazo: largo (u).
  static const armLength = 0.55;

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
    // La flecha de verdad (§18.17): astil, punta y plumas, con luz.
    final arrow = ArrowMesh.build();
    _arrows = InstancedMesh(
      geometry: MeshGeometry.fromArrays(
        positions: arrow.positions,
        normals: arrow.normals,
        colors: arrow.colors,
        indices: arrow.indices,
        bounds: arrow.bounds,
        retainCpuData: false,
      ),
      material: PhysicallyBasedMaterial()
        ..baseColorFactor = vm.Vector4(1, 1, 1, 1)
        ..roughnessFactor = 0.8
        ..metallicFactor = 0,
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
    // Anillos del impacto de los hechizos (§18.31).
    _rings = InstancedMesh(
      geometry: _geo(ZoneWallMesh.flatRing(28, 0.72)),
      material: UnlitMaterial()
        ..alphaMode = AlphaMode.blend
        ..baseColorFactor = vm.Vector4(1, 1, 1, 1),
    );
    for (var i = 0; i < maxRings; i++) {
      _rings.addInstance(_zero, color: vm.Vector4.zero());
      _rg.add(_Ring());
    }
    // Cúpulas del impacto de los hechizos (§18.32): una media esfera que
    // se infla y se apaga, del color del elemento.
    _domes = InstancedMesh(
      geometry: SphereGeometry(radius: 1, segments: 10, rings: 6),
      material: UnlitMaterial()
        ..alphaMode = AlphaMode.blend
        ..baseColorFactor = vm.Vector4(1, 1, 1, 1),
    );
    for (var i = 0; i < maxDomes; i++) {
      _domes.addInstance(_zero, color: vm.Vector4.zero());
      _dm.add(_Ring());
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
    _ringsNode = _layer('anillos', _rings);
    _domesNode = _layer('cupulas', _domes);
    root
      ..add(_marksNode)
      ..add(_ringsNode)
      ..add(_domesNode)
      ..add(_sparksNode)
      ..add(_arrowsNode)
      ..add(_trailsNode);
  }

  static const maxMarks = 12, maxSparks = 200, maxArrows = ArrowFlight.maxArrows;
  static const maxRings = 8, maxDomes = 4;
  static const maxWalls = 2;
  static final _zero = vm.Matrix4.zero();

  final Node root = Node(name: 'peleas');
  late final InstancedMesh _marks, _sparks, _arrows, _trails, _rings, _domes;
  late final Node _marksNode, _sparksNode, _arrowsNode, _trailsNode,
      _ringsNode, _domesNode;
  final List<_Ring> _rg = [], _dm = [];
  int _nextRing = 0, _nextDome = 0;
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

  static final vm.Vector3 _yUp = vm.Vector3(0, 1, 0);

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
      {bool big = false, double scale = 1, double life = 1, int? count}) {
    final n = count ?? (big ? 40 : 18);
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

  /// Un punto de luz quieto por este cuadro (la marca de un golpe).
  void glow(vm.Vector3 at, vm.Vector3 color, double size) {
    final s = _take();
    s.pos.setFrom(at);
    s.vel.setZero();
    s
      ..life = 0.03
      ..age = 0
      ..size = size
      ..color.setFrom(color);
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

  /// El anillo de un hechizo (§18.31): se abre plano en [at] (sobre el
  /// suelo de normal [up]) hasta [radius] u en [time] s y se apaga.
  void ring(vm.Vector3 at, vm.Vector3 up, vm.Vector3 color,
      {double radius = 1, double time = 0.45}) {
    final r = _rg[_nextRing];
    _nextRing = (_nextRing + 1) % maxRings;
    r.pos.setFrom(at);
    r.up.setFrom(up.normalized());
    r.color.setFrom(color);
    r
      ..radius = radius
      ..life = time
      ..age = 0;
  }

  /// La carga (§18.31): [n] motas nacen a [reach] u de [to] y se cierran
  /// hacia ella en [time] s (llegan apenas antes de apagarse).
  void gather(vm.Vector3 to, vm.Vector3 color,
      {int n = 1, double reach = 0.4, double time = 0.35, double size = 0.03}) {
    for (var i = 0; i < n; i++) {
      final s = _take();
      final off = _jitter(1);
      if (off.length2 < 1e-4) off.setValues(0, 1, 0);
      off
        ..normalize()
        ..scale(reach);
      s.pos.setFrom(to + off);
      // Con el freno del aire (×(1 − 1,5·dt)) llega cerca del centro.
      s.vel.setFrom(off * (-1.35 / time));
      s
        ..life = time
        ..age = 0
        ..size = size
        ..near = 0.3
        ..color.setFrom(color);
    }
  }

  /// Motas que suben de [at] por [up] (§18.31): curación, brasas, polvo.
  /// [fall] > 0: además caen (gotas).
  void rise(vm.Vector3 at, vm.Vector3 up, vm.Vector3 color,
      {int n = 12,
      double spread = 0.5,
      double speed = 1.2,
      double fall = 0,
      double life = 0.9,
      double size = 0.05}) {
    final u = up.normalized();
    for (var i = 0; i < n; i++) {
      final s = _take();
      final side = _jitter(spread);
      side.addScaled(u, -side.dot(u));
      s.pos.setFrom(at + side * 0.6);
      s.vel
        ..setFrom(side)
        ..addScaled(u, speed * (0.6 + 0.4 * _rng.nextDouble()));
      s.acc.setFrom(u * -fall);
      s
        ..life = life * (0.7 + 0.3 * _rng.nextDouble())
        ..age = -0.015 * i
        ..size = size
        ..color.setFrom(color);
    }
  }

  /// Un destello breve y grande en [at] (al soltar un hechizo, §18.31).
  void flash(vm.Vector3 at, vm.Vector3 color, {double size = 0.3}) {
    final s = _take();
    s.pos.setFrom(at);
    s.vel.setZero();
    s
      ..life = 0.12
      ..age = 0
      ..size = size
      ..near = 0.6
      ..color.setFrom(color);
  }

  /// La cúpula de un impacto (§18.32): media esfera en [at] (suelo de
  /// normal [up]) que se infla hasta [radius] u en [time] s, achatada
  /// × [squash] en su alto, y se apaga.
  void dome(vm.Vector3 at, vm.Vector3 up, vm.Vector3 color,
      {double radius = 1, double time = 0.4, double squash = 0.7}) {
    final d = _dm[_nextDome];
    _nextDome = (_nextDome + 1) % maxDomes;
    d.pos.setFrom(at);
    d.up.setFrom(up.normalized());
    d.color.setFrom(color);
    d
      ..radius = radius
      ..life = time
      ..age = 0
      ..squash = squash;
  }

  /// Chispas alargadas que salen de [at] en abanico (§18.32): brasas,
  /// gotas, astillas. Se estiran × [stretch] por donde van; [lift] las
  /// abre hacia [up] (0: en todas direcciones).
  void streaks(vm.Vector3 at, vm.Vector3 up, vm.Vector3 color,
      {int n = 12,
      double speed = 2.5,
      double lift = 0.6,
      double fall = 0,
      double life = 0.6,
      double size = 0.035,
      double stretch = 3}) {
    final u = up.normalized();
    for (var i = 0; i < n; i++) {
      final s = _take();
      final dir = _jitter(1);
      if (dir.length2 < 1e-4) dir.setFrom(u);
      dir
        ..normalize()
        ..addScaled(u, lift);
      if (dir.dot(u) < 0.05) dir.addScaled(u, 0.05 - dir.dot(u));
      dir.normalize();
      s.pos.setFrom(at + dir * 0.05);
      s.vel.setFrom(dir * speed * (0.6 + 0.4 * _rng.nextDouble()));
      s.acc.setFrom(u * -fall);
      s
        ..life = life * (0.75 + 0.25 * _rng.nextDouble())
        ..age = 0
        ..size = size
        ..stretch = stretch
        ..color.setFrom(color);
    }
  }

  /// Astillas quietas que brotan de [at] (el hielo, §18.32): [n] puntas
  /// de [length] u, hacia arriba y abiertas, que crecen y se quedan
  /// [life] s.
  void spikes(vm.Vector3 at, vm.Vector3 up, vm.Vector3 color,
      {int n = 7, double length = 0.5, double life = 1.0, double size = 0.05}) {
    final u = up.normalized();
    final (t, b) = _tangents(u);
    for (var i = 0; i < n; i++) {
      final s = _take();
      final a = i * 2 * math.pi / n + _rng.nextDouble() * 0.5;
      final open = 0.35 + 0.4 * _rng.nextDouble();
      final dir = (u + (t * math.cos(a) + b * math.sin(a)) * open)
        ..normalize();
      final len = length * (0.6 + 0.4 * _rng.nextDouble());
      s.pos.setFrom(at + dir * (len / 2));
      s.vel.setZero();
      s.axis.setFrom(dir);
      s
        ..life = life
        ..age = 0
        ..size = size
        ..stretch = len / (2 * size)
        ..color.setFrom(color);
    }
  }

  /// Un rayo que cae de [from] a [to] (§18.32): un zigzag de [segments]
  /// tramos finos y claros, breve, con una rama.
  void lightning(vm.Vector3 from, vm.Vector3 to, vm.Vector3 color,
      {int segments = 7, double width = 0.025, double life = 0.22}) {
    final along = to - from;
    final len = along.length;
    if (len < 1e-4) return;
    final dir = along / len;
    final (t, b) = _tangents(dir);
    final pts = <vm.Vector3>[from.clone()];
    for (var i = 1; i < segments; i++) {
      final k = i / segments;
      final off = (t * (_rng.nextDouble() * 2 - 1) +
              b * (_rng.nextDouble() * 2 - 1)) *
          (len * 0.06);
      pts.add(from + along * k + off);
    }
    pts.add(to.clone());
    void seg(vm.Vector3 a, vm.Vector3 c, double w) {
      final d = c - a;
      final l = d.length;
      if (l < 1e-4) return;
      final s = _take();
      s.pos.setFrom((a + c) * 0.5);
      s.vel.setZero();
      s.axis.setFrom(d / l);
      s
        ..life = life
        ..age = 0
        ..size = w
        ..stretch = l / (2 * w)
        ..near = 0.3
        ..color.setFrom(color);
    }

    for (var i = 0; i < pts.length - 1; i++) {
      seg(pts[i], pts[i + 1], width);
    }
    // Una rama corta desde el medio.
    final mid = pts[segments ~/ 2];
    seg(mid, mid + (dir + t * 0.8).normalized() * (len * 0.18), width * 0.7);
  }

  /// Dos tangentes de [n] (unitario).
  static (vm.Vector3, vm.Vector3) _tangents(vm.Vector3 n) {
    final a = n.x.abs() < 0.9 ? vm.Vector3(1, 0, 0) : vm.Vector3(0, 1, 0);
    final t = n.cross(a)..normalize();
    return (t, n.cross(t)..normalize());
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
      // Siempre la de su velocidad (la clavada guarda la del impacto): el
      // lugar de la lista cambia cuando se va otra, y una clavada se
      // quedaba con la dirección de la que estaba antes en ese lugar.
      if (f.velocity.length2 > 1e-6) {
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
    s.stretch = 1;
    s.acc.setZero();
    s.axis.setZero();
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
    // Una sola malla (1 draw, `tutorial_combate.md` §2).
    final n = Node(
      name: 'muneco',
      mesh: Mesh(
        _dummyGeo ??= _meshGeo(PracticePropMeshes.sack(
          sackAt: TrainingDummyLook.sackY,
          crossbar: true,
          rope: true,
        )),
        _propMat,
      ),
    );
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

  static Node _part(Geometry g, Material m, double x, double y, double z) =>
      Node(mesh: Mesh(g, m))..position = vm.Vector3(x, y, z);

  /// Las piezas del claro van en **una malla cada una** con colores por
  /// vértice (§2: ≤ 12 draws; antes eran 31): muñecos 1 y 2, el de brazo
  /// (cuerpo y brazo), la diana y el armero = 6, más el estandarte (3).
  static final PhysicallyBasedMaterial _propMat = PhysicallyBasedMaterial()
    ..baseColorFactor = vm.Vector4(1, 1, 1, 1)
    ..roughnessFactor = 0.95
    ..metallicFactor = 0;

  static MeshGeometry _meshGeo(MeshArrays m) => MeshGeometry.fromArrays(
    positions: m.positions,
    normals: m.normals,
    colors: m.colors,
    indices: m.indices,
    bounds: m.bounds,
    retainCpuData: false,
  );

  // Hechas una vez y compartidas (los dos muñecos usan la misma).
  static MeshGeometry? _sackGeo, _armBodyGeo, _armGeo, _targetGeo, _rackGeo,
      _dummyGeo;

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
    Node? arm;
    final Node n;
    switch (kind) {
      case PropKind.sack:
        n = Node(
          name: key,
          mesh: Mesh(
            _sackGeo ??= _meshGeo(PracticePropMeshes.sack(
                sackAt: TrainingDummyLook.sackY, cross: false)),
            _propMat,
          ),
        );
      case PropKind.arm:
        // El brazo: un listón rojo que gira en el hombro (derecho del
        // muñeco), y la diana de frente en el pecho: se distingue de los
        // otros muñecos de lejos y se sabe dónde pegar (§3). Cuerpo y
        // brazo: 2 draws.
        n = Node(
          name: key,
          mesh: Mesh(
            _armBodyGeo ??= _meshGeo(PracticePropMeshes.sack(
                sackAt: TrainingDummyLook.sackY, cross: false, diana: true)),
            _propMat,
          ),
        );
        arm = Node(
          name: '$key-brazo',
          mesh: Mesh(
            _armGeo ??= _meshGeo(PracticePropMeshes.arm(PropLook.armLength)),
            _propMat,
          ),
        )..position = vm.Vector3(-0.15, 0.46, 0);
        n.add(arm);
      case PropKind.target:
        // Un caballete con el disco: paja, anillo rojo y centro.
        n = Node(
          name: key,
          mesh: Mesh(
            _targetGeo ??= _meshGeo(PracticePropMeshes.target(
                radius: PropLook.targetRadius, y: PropLook.targetY)),
            _propMat,
          ),
        );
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
    // Espada y escudo, mandoble, arco y bastón: 1 draw.
    final n = Node(
      name: _rackKey,
      mesh: Mesh(_rackGeo ??= _meshGeo(PracticePropMeshes.rack()), _propMat),
    );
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
      ..add(Node(
          mesh: Mesh(_meshGeo(PracticePropMeshes.bannerPole(h)), _propMat)))
      ..add(flag)
      ..add(_part(SphereGeometry(radius: 0.1, segments: 8, rings: 6), lampMat,
          0, h + 0.08, 0))
      // A la izquierda del armero, visto de frente.
      ..position = rackAt + q.rotated(vm.Vector3(-1.05, 0, -0.2))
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

  /// El brazo del muñeco [key] (§3, dueño 2026-12-15: legible):
  /// - quieto, **cuelga** al costado sin moverse;
  /// - en el aviso ([warning] > 0) se **alza** por el costado ([raise]),
  ///   **tiembla** y **brilla** en ámbar;
  /// - [swing] 0–1: un barrido horizontal de su derecha, por el frente, a
  ///   su izquierda.
  void armPose(String key, double raise, double swing, {double warning = 0}) {
    final arm = _propNodes[key]?.arm;
    if (arm == null) return;
    final double yaw, pitch;
    if (swing > 0) {
      // Suave al salir y al llegar: se lee el recorrido entero.
      final e = swing * swing * (3 - 2 * swing);
      yaw = -math.pi / 2 + math.pi * e;
      pitch = 0;
    } else {
      // Colgando (pitch +0,95: abajo y afuera, la punta sin tocar el
      // suelo) → alzado (−1,2: arriba), siempre por su costado.
      final shake = warning > 0 ? 0.09 * math.sin(_time * 45) : 0.0;
      yaw = -math.pi / 2 + shake;
      pitch = 0.95 - 2.15 * raise + shake;
    }
    arm.rotation = vm.Quaternion.axisAngle(vm.Vector3(0, 1, 0), yaw) *
        vm.Quaternion.axisAngle(vm.Vector3(1, 0, 0), pitch);
    // El brillo ámbar del aviso, en todo el listón (como la mordida).
    if (warning > 0 || (swing > 0 && swing < 0.5)) {
      final g = arm.globalTransform;
      final o = vm.Vector3(g[12], g[13], g[14]);
      final dir = vm.Vector3(g[8], g[9], g[10])..normalize();
      for (var i = 0; i < 2; i++) {
        final along = PropLook.armLength * (0.3 + 0.7 * _rng.nextDouble());
        trail(o + dir * along, vm.Vector3(3.0, 1.9, 0.4), size: 0.045);
      }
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
    _tickRings(dt);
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
      s.vel
        ..scale(1 - 1.5 * dt)
        ..addScaled(s.acc, dt);
      final t = s.age / s.life;
      // Nunca en la cara de la cámara (§18.6): se achica y se apaga.
      final near = ((s.pos.distanceTo(_camera) - nearNone * s.near) /
              ((nearFull - nearNone) * s.near))
          .clamp(0.0, 1.0);
      final fade = math.min(1.0, math.min(t * 8, (1 - t) * 3)) * near;
      final sz = s.size * fade;
      if (s.stretch > 1) {
        // Alargada por donde va (o por su eje, las quietas, §18.32).
        final ax = s.axis.length2 > 0.5 ? s.axis : s.vel;
        if (ax.length2 > 1e-8) {
          _q.setFrom(vm.Quaternion.fromTwoVectors(_yUp, ax.normalized()));
        } else {
          _q.setValues(0, 0, 0, 1);
        }
        _m.setFromTranslationRotationScale(
          s.pos,
          _q,
          vm.Vector3(sz, sz * s.stretch, sz),
        );
      } else {
        _m.setFromTranslationRotationScale(
          s.pos,
          vm.Quaternion.identity(),
          vm.Vector3.all(sz),
        );
      }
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
      // La estela: corta y fina detrás de las plumas (lo de 0,03 s, tope
      // 0,9 u). Antes medía hasta 5 u y la flecha se veía como una línea
      // (§18.30).
      if (a.speed > 1) {
        trails = true;
        final len = math.min(a.speed * 0.03, 0.9);
        _q.setFrom(vm.Quaternion.fromTwoVectors(vm.Vector3(0, 0, 1), a.to));
        _m.setFromTranslationRotationScale(
          a.from - a.to * (ArrowMesh.length + len / 2),
          _q,
          vm.Vector3(0.005, 0.005, len / 2),
        );
        _trails.setInstanceTransform(i, _m);
      } else {
        _trails.setInstanceTransform(i, _zero);
      }
      arrows = true;
      // `to` guarda la dirección; `t` el encogerse de la clavada. La
      // malla tiene la punta en el origen: en vuelo, en la posición; la
      // clavada entra [buried] u (la punta y un poco de astil).
      // La quieta (clavada o tirada) se dibuja [restScale] veces más
      // grande: a tamaño real la tapaba el pasto (§18.32).
      final rest = a.speed > 0 ? 1.0 : restScale;
      final k = (1 - a.t.clamp(0.0, 1.0)) * rest;
      _q.setFrom(ArrowPose.rotation(a.to, a.from));
      _m.setFromTranslationRotationScale(
        a.speed > 0 ? a.from : a.from + a.to * (buried * rest),
        _q,
        vm.Vector3.all(k),
      );
      _arrows.setInstanceTransform(i, _m);
    }
    _arrowsNode.visible = arrows;
    _trailsNode.visible = trails;
  }

  /// Los anillos (§18.31): se abren rápido al principio y se apagan.
  void _tickRings(double dt) {
    var any = false;
    for (var i = 0; i < maxRings; i++) {
      final r = _rg[i];
      if (r.life <= 0) continue;
      r.age += dt;
      if (r.age >= r.life) {
        r.life = 0;
        _rings.setInstanceTransform(i, _zero);
        continue;
      }
      any = true;
      final t = r.age / r.life;
      final open = 1 - (1 - t) * (1 - t) * (1 - t);
      final rad = math.max(0.02, r.radius * (0.15 + 0.85 * open));
      _q.setFrom(_orient(r.up));
      _m.setFromTranslationRotationScale(
        r.pos + r.up * 0.04,
        _q,
        vm.Vector3(rad, 1, rad),
      );
      _rings.setInstanceTransform(i, _m);
      _c.setValues(r.color.x, r.color.y, r.color.z, 0.85 * (1 - t));
      _rings.setInstanceColor(i, _c);
    }
    _ringsNode.visible = any;
    var domes = false;
    for (var i = 0; i < maxDomes; i++) {
      final d = _dm[i];
      if (d.life <= 0) continue;
      d.age += dt;
      if (d.age >= d.life) {
        d.life = 0;
        _domes.setInstanceTransform(i, _zero);
        continue;
      }
      domes = true;
      final t = d.age / d.life;
      final open = 1 - (1 - t) * (1 - t);
      final rad = math.max(0.02, d.radius * (0.35 + 0.65 * open));
      _q.setFrom(_orient(d.up));
      _m.setFromTranslationRotationScale(
        d.pos,
        _q,
        vm.Vector3(rad, rad * d.squash, rad),
      );
      _domes.setInstanceTransform(i, _m);
      // Translúcida: se lee el borde que se infla sin tapar el blanco.
      final a = 0.45 * (1 - t * t);
      _domes.setInstanceColor(
          i, _c..setValues(d.color.x, d.color.y, d.color.z, a));
    }
    _domesNode.visible = domes;
  }

  /// Cuánto entra en lo que la clava (u, §18.17).
  static const buried = 0.04;

  /// Cuánto más grande se ve la flecha quieta.
  static const restScale = 1.5;

  /// Draws de este cuadro (para el presupuesto, §11).
  int get draws =>
      _walls.values.where((w) => w.node.visible).length +
      (_marksNode.visible ? 1 : 0) +
      (_sparksNode.visible ? 1 : 0) +
      (_arrowsNode.visible ? 1 : 0) +
      (_trailsNode.visible ? 1 : 0) +
      (_ringsNode.visible ? 1 : 0) +
      (_domesNode.visible ? 1 : 0);
}

class _Wall {
  _Wall(this.zone, this.node, this.mat, this.tint);
  final FightZone zone;
  final Node node;
  final UnlitMaterial mat;
  final vm.Vector3 tint;
}

class _Ring {
  final vm.Vector3 pos = vm.Vector3.zero(), up = vm.Vector3(0, 1, 0);
  final vm.Vector3 color = vm.Vector3.zero();
  double age = 0, life = 0, radius = 1;

  /// Las cúpulas: cuánto se achatan en su alto.
  double squash = 1;
}

class _Spark {
  final vm.Vector3 pos = vm.Vector3.zero(), vel = vm.Vector3.zero();

  /// Aceleración propia (las gotas que caen, §18.31); cero casi siempre.
  final vm.Vector3 acc = vm.Vector3.zero();

  /// El eje de las alargadas quietas (astillas, rayo; cero: por donde va).
  final vm.Vector3 axis = vm.Vector3.zero();

  /// Cuánto se alarga por su eje (1: redonda, §18.32).
  double stretch = 1;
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
