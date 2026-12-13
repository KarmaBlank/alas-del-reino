import 'dart:math' as math;
import 'dart:typed_data';

import 'package:flutter_scene/scene.dart' hide ParticleSystem;
import 'package:vector_math/vector_math.dart' as vm;

import '../../../app/render_layers.dart';
import '../../camp/domain/local_lights.dart';
import '../data/cavern_meshes.dart';
import '../domain/cavern_decor.dart';
import '../domain/dig_ops.dart';

/// La poza, la cascada y la luz de las cavernas (`picar.md` §15.3). Las
/// salas salen de las cuevas cercanas ([DigOps.natural]); se arman a
/// menos de [buildRange] u y se sueltan pasando [dropRange]. Si el
/// jugador pica la sala, el agua se encoge en [fadeTime] s y no vuelve.
class CavernView {
  CavernView() {
    // Agua clara con luz propia (`cave_pool.fmat`): la de `liquid.fmat`
    // es lit y en la cueva sin sol se veía azul marino.
    loadFmatMaterial('assets/materials/cave_pool.fmat').then((m) {
      m.parameters.setVec3('glow', vm.Vector3(0.55, 0.5, 1));
      _pool = m;
      _warm('caverna-poza-calentar', m);
    });
    loadFmatMaterial('assets/materials/waterfall.fmat').then((m) {
      // En la cueva no hay sol: luz azul tenue de arriba.
      m.parameters
        ..setFloat('daylight', 0.7)
        ..setVec3('sun_color', vm.Vector3(0.62, 0.78, 0.95))
        ..setVec3('shade_color', vm.Vector3(0.36, 0.42, 0.62));
      _fall = m;
      _warm('caverna-cascada-calentar', m);
    });
    // El rayo de sol de los pozos (`picar.md` §16): la columna de luz de
    // los santuarios, cálida y tenue, con motas que suben.
    loadFmatMaterial('assets/materials/beam.fmat').then((m) {
      m.parameters.setVec4('tint', vm.Vector4(1, 0.86, 0.58, 0));
      _beam = m;
      final node = Node(
          name: 'pozo-rayo-calentar', mesh: Mesh(_beamGeometry, m))
        ..scale = vm.Vector3.all(1e-4);
      warmNodes.add(node);
      _warmInto?.add(node);
    });
  }

  /// Un cilindro abierto de radio 1 y alto 1 (de −0,5 a 0,5 en Y).
  static final _beamGeometry = CylinderGeometry(
      bottomRadius: 1,
      topRadius: 1,
      height: 1,
      radialSegments: 14,
      bottomCap: false,
      topCap: false);

  /// Los pozos de las redes cercanas (`picar.md` §16): por cada uno, un
  /// rayo de sol del pasto al piso de la caverna y una luz cálida donde
  /// pega. Los pone quien arma las cuevas.
  List<({vm.Vector3 top, vm.Vector3 foot, double radius})> shafts = const [];

  /// Opacidad del rayo a pleno día y su luz en el piso.
  /// (Con 0,2 y el ancho del pozo se leía como una columna de niebla.)
  static const beamAlpha = 0.07, beamLight = 3.2, beamLightRange = 6.0;

  /// Los nodos para precompilar en la pantalla de carga (`warmUpExtras`
  /// del juego, `picar.md` §15.3): la poza y la cascada solo salen bajo
  /// tierra y su shader se compilaba al entrar a la primera caverna (un
  /// cuadro de ~55 ms).
  final List<Node> warmNodes = [];
  List<Node>? _warmInto;

  /// Que los nodos de precompilar vayan (ya y al cargar cada material) a
  /// [extras].
  void warmInto(List<Node> extras) {
    _warmInto = extras..addAll(warmNodes);
  }

  void _warm(String name, PreprocessedMaterial m) {
    // Un triángulo sin área con los mismos atributos que las mallas de
    // verdad (mismo pipeline).
    final tri = CavernMesh(
      vm.Vector3.zero(),
      Float32List(9),
      Float32List.fromList([0, 1, 0, 0, 1, 0, 0, 1, 0]),
      Float32List(12),
      Float32List(6),
      Uint32List.fromList([0, 1, 2]),
    );
    final node = _Hall._node(name, tri, m);
    warmNodes.add(node);
    _warmInto?.add(node);
  }

  static const buildRange = 60.0, dropRange = 75.0;
  static const fadeTime = 0.6;

  /// Distancia hasta la que una sala con flores pide su luz.
  static const lightRange = 25.0;

  final Node root = Node(name: 'cavernas');
  PreprocessedMaterial? _pool, _fall, _beam;
  final Map<vm.Vector3, _Beam> _beams = {};
  double _day = 1;

  final Map<DigOp, _Hall> _halls = {};

  /// Salas que el jugador ya picó (su agua no vuelve hasta recargar).
  final Set<DigOp> _dry = {};
  int _opsVersion = -1;
  double _clock = 0, _scanAt = -10;

  /// Las salas armadas (para la foto y las pruebas).
  Iterable<CavernDecor> get halls => _halls.values.map((h) => h.decor);

  /// [day]: cuánto sol hay (0 de noche, 1 de día): el rayo se apaga de
  /// noche.
  void update(double dt, DigOps ops, vm.Vector3 camera, {double day = 1}) {
    _clock += dt;
    _day = day;
    _updateBeams(dt, camera);
    final pool = _pool, fall = _fall;
    if (pool == null || fall == null) return;
    pool.parameters
      ..setFloat('time', _clock % 1000)
      ..setVec3('camera', camera);
    fall.parameters
      ..setFloat('time', _clock % 1000)
      ..setVec3('sun_dir', camera.normalized());
    final changed = ops.version != _opsVersion;
    if (changed || _clock - _scanAt > 0.5) {
      _scanAt = _clock;
      _opsVersion = ops.version;
      _scan(ops, camera, pool, fall, changed);
    }
    for (final h in _halls.values.toList()) {
      h.step(dt);
      if (h.gone) {
        h.detach(root);
        _halls.remove(h.decor.hall);
      }
    }
  }

  void _scan(
    DigOps ops,
    vm.Vector3 camera,
    PreprocessedMaterial pool,
    PreprocessedMaterial fall,
    bool changed,
  ) {
    final want = <DigOp>{};
    var built = 0;
    final done = changed ? ops.done : const <DigOp>[];
    for (final op in ops.natural) {
      if (!CavernDecor.isHall(op)) continue;
      final d = op.center.distanceTo(camera);
      final have = _halls[op];
      if (have != null && d < dropRange) {
        want.add(op);
        if (changed && !_dry.contains(op) && have.decor.touchedBy(done)) {
          _dry.add(op);
          have.dry();
        }
        continue;
      }
      if (d > buildRange || built >= 1) continue;
      final decor = CavernDecor.of(op,
          entrance: CavernDecor.entranceOf(ops.natural, op),
          shape: CavernDecor.shapeOf(ops.natural, op));
      if (decor.pool == null && decor.flowers.isEmpty) continue;
      if (decor.touchedBy(ops.done)) _dry.add(op);
      built++;
      want.add(op);
      _halls[op] = _Hall(decor, root, pool, fall, wet: !_dry.contains(op));
    }
    for (final k in _halls.keys.toList()) {
      if (want.contains(k)) continue;
      _halls.remove(k)!.detach(root);
    }
  }

  /// Los rayos de los pozos a menos de [buildRange] u; se sueltan pasando
  /// [dropRange]. Entran y salen con fundido (crecen de ancho).
  void _updateBeams(double dt, vm.Vector3 camera) {
    final m = _beam;
    if (m == null) return;
    m.parameters
      ..setFloat('time', _clock % 1000)
      ..setVec3('camera', camera)
      ..setVec4('tint', vm.Vector4(1, 0.86, 0.58, beamAlpha * _day));
    for (final s in shafts) {
      if (_beams.containsKey(s.top)) continue;
      if (s.foot.distanceTo(camera) > buildRange) continue;
      final b = _Beam(s.top, s.foot, s.radius * 0.5, m);
      _beams[s.top] = b;
      root.add(b.node);
    }
    final keep = {for (final s in shafts) s.top};
    for (final e in _beams.entries.toList()) {
      final b = e.value;
      final far = b.foot.distanceTo(camera) > dropRange || !keep.contains(e.key);
      b.step(dt / fadeTime, out: far);
      if (far && b.fade <= 0) {
        root.remove(b.node);
        _beams.remove(e.key);
      }
    }
  }

  /// La luz de las salas cercanas (azul violeta, 2,2 × el radio de la
  /// sala y al menos 5 u, sobre la poza), entre las 4
  /// locales (`camp.lightHooks`), y la del sol de los pozos donde pega.
  void lights(LocalLightPicker lights, vm.Vector3 camera) {
    if (_day > 0.02) {
      for (final b in _beams.values) {
        if (b.foot.distanceTo(camera) > lightRange) continue;
        lights.ask(b)
          ..position.setFrom(b.foot + b.foot.normalized() * 0.6)
          ..range = beamLightRange
          ..color.setValues(1, 0.9, 0.72)
          ..intensity = beamLight * _day * b.fade;
      }
    }
    for (final h in _halls.values) {
      final c = h.decor.hall;
      if (c.center.distanceTo(camera) > lightRange) continue;
      final up = c.center.normalized();
      // Sobre la poza, a media altura (la cascada y el agua se ven
      // encendidas); sin poza, en la parte baja.
      final pool = h.decor.pool;
      final at = pool != null
          ? pool.center + up * (c.rise * 0.45)
          : c.center - up * (c.rise * 0.35);
      lights.ask(h)
        ..position.setFrom(at)
        ..range = math.max(5.0, c.radius * 2.2)
        ..color.setValues(0.68, 0.62, 1)
        ..intensity = 3.4;
    }
  }
}

class _Hall {
  _Hall(
    this.decor,
    Node root,
    PreprocessedMaterial pool,
    PreprocessedMaterial fall, {
    required bool wet,
  }) {
    if (!wet || decor.pool == null) return;
    final p = CavernMeshes.pool(decor);
    _poolNode = _node('caverna-poza', p, pool);
    root.add(_poolNode!);
    if (decor.fall.isNotEmpty) {
      _fallNode = _node('caverna-cascada', CavernMeshes.fall(decor), fall);
      root.add(_fallNode!);
    }
  }

  final CavernDecor decor;
  Node? _poolNode, _fallNode;
  double _drying = -1;
  bool gone = false;

  static Node _node(String name, CavernMesh m, PreprocessedMaterial mat) {
    final data = MeshData.build(
      positions: m.positions,
      normals: m.normals,
      colors: m.colors,
      texCoords: m.uvs,
      indices: m.indices,
    );
    return Node(name: name, mesh: Mesh(MeshGeometry.fromMeshData(data), mat))
      ..shadowCastingMode = ShadowCastingMode.off
      ..layers = RenderLayers.clouds
      ..position = m.origin;
  }

  void dry() {
    if (_poolNode != null && _drying < 0) _drying = 0;
  }

  void step(double dt) {
    if (_drying < 0) return;
    _drying += dt;
    final k = (1 - _drying / CavernView.fadeTime).clamp(0.0, 1.0);
    _poolNode?.scale = vm.Vector3.all(k);
    _fallNode?.scale = vm.Vector3(k, k, k);
    if (k == 0) {
      _poolNode?.visible = false;
      _fallNode?.visible = false;
      _drying = -1;
    }
  }

  void detach(Node root) {
    if (_poolNode != null) root.remove(_poolNode!);
    if (_fallNode != null) root.remove(_fallNode!);
  }
}

/// El rayo de sol de un pozo (`picar.md` §16): un cilindro de [top] (el
/// pasto) a [foot] (el piso de la caverna).
class _Beam {
  _Beam(this.top, this.foot, double radius, PreprocessedMaterial m)
      : _radius = radius,
        node = Node(name: 'pozo-rayo', mesh: Mesh(CavernView._beamGeometry, m))
          ..shadowCastingMode = ShadowCastingMode.off
          ..layers = RenderLayers.clouds {
    final up = top - foot;
    final len = up.length;
    up.scale(1 / len);
    node
      ..position = foot + up * (len * 0.5)
      ..rotation = vm.Quaternion.fromTwoVectors(vm.Vector3(0, 1, 0), up)
      ..scale = vm.Vector3(0, len, 0);
    _len = len;
  }

  final vm.Vector3 top, foot;
  final Node node;
  final double _radius;
  late final double _len;

  /// 0..1: al nacer crece de ancho y al irse se angosta.
  double fade = 0;

  void step(double k, {required bool out}) {
    fade = (fade + (out ? -k : k)).clamp(0.0, 1.0);
    final w = _radius * fade;
    node.scale = vm.Vector3(w, _len, w);
  }
}
