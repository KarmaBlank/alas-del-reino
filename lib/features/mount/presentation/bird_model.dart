import 'dart:math' as math;

import 'package:flutter_scene/scene.dart';
import 'package:vector_math/vector_math.dart' as vm;

import '../../flight/domain/flight_state.dart';
import '../data/bird_mesh.dart';
import '../data/mesh_arrays.dart';
import '../domain/bird.dart';
import '../domain/bird_genome.dart';
import 'wing_spring.dart';

/// Un ave mítica (`mount.md` §13.2) dibujada desde su genoma: plumas en
/// capas, facetadas, con color por vértice. Pocas mallas (una por parte
/// que se mueve), así que son pocas llamadas de dibujo.
///
/// Toda la animación sale del estado y de fórmulas: aleteo con la mano
/// retrasada al brazo, alas que el aire barre hacia atrás en picada,
/// alas plegadas de canto a los costados en el suelo, patas recogidas al
/// volar, cola que se abre e inclina, cabeza nivelada en vuelo; y en el
/// suelo respira, mira alrededor, se acicala y da pasitos.
///
/// Convención del motor: +Z adelante, +Y arriba, +X derecha.
class BirdModel {
  BirdModel(this.genome) : _random = math.Random(genome.seed) {
    final mesh = BirdMesh(genome);
    final body = PhysicallyBasedMaterial()
      ..baseColorFactor = vm.Vector4(1, 1, 1, 1)
      ..vertexColorWeight = 1
      // Un poco de luz propia: con solo PBR, a contraluz se veía gris.
      ..emissiveFactor = vm.Vector4(0.03, 0.028, 0.025, 1)
      ..roughnessFactor = 0.8;
    final tip = genome.tint(genome.palette.tip);
    final glow = PhysicallyBasedMaterial()
      ..baseColorFactor = vm.Vector4(1, 1, 1, 1)
      ..vertexColorWeight = 1
      ..emissiveFactor = vm.Vector4(tip.x * 0.55, tip.y * 0.55, tip.z * 0.55, 1)
      ..roughnessFactor = 0.6;

    Node partNode(String name, BirdPart part) {
      final node = Node(name: name)
        ..position = part.pivot
        ..rotation = part.rest;
      for (final (arrays, material) in [(part.main, body), (part.glow, glow)]) {
        if (arrays.triangleCount == 0) continue;
        node.add(Node(mesh: Mesh(_geometry(arrays), material)));
      }
      return node;
    }

    _body = partNode('bird-body', mesh.body);
    _neck = partNode('bird-neck', mesh.neck);
    _head = partNode('bird-head', mesh.head)..position = mesh.headPivot;
    _headTop = math.max(mesh.head.main.maxY, mesh.head.glow.maxY);
    _neck.add(_head);
    _tail = partNode('bird-tail', mesh.tail);
    // Cintas y llamas de la cola: cadenas de tramos (§14.3).
    for (final chain in mesh.ribbons) {
      var parent = _tail;
      final nodes = <Node>[];
      for (final part in chain) {
        final node = partNode('bird-ribbon', part);
        parent.add(node);
        parent = node;
        nodes.add(node);
        _ribbonRest.add(part.rest);
      }
      _ribbons.add(nodes);
    }
    for (var i = 0; i < 2; i++) {
      final arm = partNode('bird-arm', mesh.arms[i]);
      final hand = partNode('bird-hand', mesh.hands[i]);
      arm.add(hand);
      _arms.add(arm);
      _hands.add(hand);
      _legs.add(partNode('bird-leg', mesh.legs[i]));
    }
    root = Node(name: 'bird')
      ..add(_body)
      ..add(_neck)
      ..add(_tail);
    for (final n in [..._arms, ..._legs]) {
      root.add(n);
    }
  }

  final BirdGenome genome;

  static MeshGeometry _geometry(MeshArrays m) => MeshGeometry.fromArrays(
    positions: m.positions,
    normals: m.normals,
    colors: m.colors,
    indices: m.indices,
    bounds: m.bounds,
    retainCpuData: false,
  );

  late final Node root;
  late final Node _body, _neck, _head, _tail;
  late final double _headTop;

  /// Lo más alto de la cabeza (con la cresta), en el mundo: en primera
  /// persona montado, los ojos van por encima (`mount.md`).
  vm.Vector3 headTop(vm.Vector3 up) {
    final m = _head.globalTransform;
    final scale = m.getColumn(1).xyz.length;
    return m.getTranslation() + up * (_headTop * scale);
  }
  final List<Node> _arms = [], _hands = [], _legs = [];
  final List<List<Node>> _ribbons = [];
  final List<vm.Quaternion> _ribbonRest = [];

  final math.Random _random;

  /// 0 en el suelo, 1 volando (suave).
  double _air = 0;

  /// Altura sobre el suelo (u), si el mundo la da: bajando cerca del
  /// suelo las patas se estiran antes de tocar.
  double? altitude;

  /// 1 recogidas hacia atrás, 0 abajo.
  double _legTuck = 0;

  /// Balanceo de las patas por la inercia (resorte amortiguado).
  final WingSpring _legSway = WingSpring(stiffness: 60, damping: 0.5);
  double _clock = 0;

  /// El aire barre las alas hacia atrás en picada (`mount.md` §4).
  final WingSpring _sweep = WingSpring(stiffness: 40, damping: 0.55);

  // Gestos en el suelo: a dónde quiere mirar la cabeza y cuánto falta.
  double _gestureLeft = 1.5;
  _Gesture _gesture = _Gesture.idle;
  double _headYaw = 0, _headPitch = 0;
  double _wantYaw = 0, _wantPitch = 0;

  static final _x = vm.Vector3(1, 0, 0);
  static final _y = vm.Vector3(0, 1, 0);
  static final _z = vm.Vector3(0, 0, 1);

  void update(BirdState bird, double dt) {
    final s = bird.body;
    _clock += dt;
    final grounded = s.isGrounded;
    _air += ((grounded ? 0.0 : 1.0) - _air) * (1 - math.exp(-6 * dt));
    _place(s, grounded);

    // Barrido: la presión del aire (∝ v²) empuja las alas hacia atrás, más
    // si va de picada; al salir, el resorte las vuelve a abrir.
    final v = s.speed.abs();
    final pressure = ((v * v) / (22 * 22)).clamp(0.0, 1.0);
    final dive = (-s.pitchAngle / 1.1).clamp(0.0, 1.0);
    _sweep.step(1.0 * pressure * (0.25 + 0.75 * dive) * _air, dt);
    final sweep = _sweep.value;

    final fold = 1 - _air;
    // Aleteo: amplitud según el empuje; ondulación suave al planear.
    final strength = (s.lift / 3.5).clamp(0.0, 1.0);
    final amp = (0.1 + 0.75 * strength) * (1 - sweep * 0.7) * _air;
    final inner = math.sin(s.wingPhase) * amp + 0.08 * _air;
    final outer = math.sin(s.wingPhase - 0.8) * amp * 0.9 - 0.04 * _air;
    for (var i = 0; i < 2; i++) {
      final side = i == 0 ? -1.0 : 1.0;
      // Plegada: el ala gira hacia atrás y queda de canto a los costados,
      // con las plumas hacia abajo y atrás.
      final back = sweep + fold * 1.4;
      _arms[i].rotation = vm.Quaternion.axisAngle(_y, side * back) *
          vm.Quaternion.axisAngle(_x, -1.3 * fold) *
          vm.Quaternion.axisAngle(_z, side * (inner - fold * 0.1));
      _hands[i].rotation = vm.Quaternion.axisAngle(
            _y,
            side * (0.45 * sweep + fold * 0.2),
          ) *
          vm.Quaternion.axisAngle(_z, side * outer);
      // Plegada, la mano se recoge contra el brazo (si no, las primarias
      // quedaban como un palo largo hasta el suelo).
      _hands[i].scale = vm.Vector3(1 - 0.6 * fold, 1, 1 - 0.4 * fold);
    }

    // Respira (más lento y hondo en el suelo).
    final breath = math.sin(_clock * (grounded ? 1.6 : 3.2));
    _body.scale = vm.Vector3(1, 1 + 0.02 * breath, 1);

    // Patas (`criaturas.md` §4.3.3): abajo en el suelo, con pasitos; al
    // despegar se recogen hacia atrás (~0,3 s) y en vuelo quedan quietas,
    // con un balanceo de pocos grados por la inercia del aleteo y del
    // alabeo. Bajando cerca del suelo se estiran hacia él antes de tocar.
    final stepping =
        grounded && (_gesture == _Gesture.step || s.speed.abs() > 0.2);
    final stride = stepping ? math.sin(_clock * 8) * 0.3 : 0.0;
    final alt = altitude;
    final sink = math.max(0.0, -s.velocity.dot(s.up));
    final reach = !grounded && alt != null && alt < 0.6 + sink * 0.4;
    final tuckWant = grounded || reach ? 0.0 : 1.0;
    _legTuck += (tuckWant - _legTuck) * (1 - math.exp(-10 * dt));
    _legSway.step((s.lift / 3.5).clamp(0.0, 1.0) * 0.5 + s.bank * 0.3, dt);
    final sway = (_legSway.value * 0.06 * _air).clamp(-0.04, 0.04);
    for (var i = 0; i < 2; i++) {
      final swing = i == 0 ? stride : -stride;
      _legs[i].rotation = vm.Quaternion.axisAngle(
        _x,
        1.3 * _legTuck + (reach ? 0.2 : 0) * _air + swing + sway,
      );
    }

    // Cola: se abre al subir o frenar, se inclina con el alabeo.
    final spread = 1 + 0.25 * (s.climb > 0 ? 1 : 0) * _air;
    _tail.scale = vm.Vector3(spread, 1, 1);
    _tail.rotation = vm.Quaternion.axisAngle(_z, -s.bank * 0.4) *
        vm.Quaternion.axisAngle(
          _x,
          -0.1 + 0.15 * breath * (1 - _air) + s.pitchAngle * 0.25,
        );

    _animateRibbons(s, v);
    _keepTailFromCamera(dt, spread);
    _animateHead(s, grounded, dt);
  }

  /// Dónde está la cámara (en el mundo), o null. Con la cámara pegada a
  /// la cola (girando en 3.ª persona), las cintas y la cola se recogen
  /// hacia su base con fundido, en vez de cruzar la pantalla como barras
  /// de colores (`mount.md` §14.3).
  vm.Vector3? camera;

  /// 0..1 por cinta y para la cola: 1 enteras, 0 recogidas.
  final List<double> _ribbonFade = [];
  double _tailFade = 1;

  /// Cerca de la cámara (× tamaño del ave): por debajo de [tailHideNear]
  /// la cinta se recoge del todo; desde [tailHideFar], entera.
  static const tailHideNear = 0.18, tailHideFar = 0.5;

  // De trabajo (sin reservas por cuadro).
  final vm.Vector3 _a = vm.Vector3.zero(), _b = vm.Vector3.zero();

  void _keepTailFromCamera(double dt, double spread) {
    final cam = camera;
    if (cam == null) return;
    final k = genome.size;
    final follow = 1 - math.exp(-12 * dt);
    double fadeFor(double d) =>
        ((d / k - tailHideNear) / (tailHideFar - tailHideNear))
            .clamp(0.0, 1.0);
    // La base de la cola (de este cuadro de la pose anterior: basta).
    _at(_tail, _a);
    var tailTarget = fadeFor(_a.distanceTo(cam));
    while (_ribbonFade.length < _ribbons.length) {
      _ribbonFade.add(1);
    }
    for (var j = 0; j < _ribbons.length; j++) {
      final chain = _ribbons[j];
      // Lo más cerca de la cámara de la cinta: el tramo de su base a la
      // punta.
      _at(chain.first, _a);
      _at(chain.last, _b);
      final target = fadeFor(_segmentDistance(cam, _a, _b));
      tailTarget = math.min(tailTarget, 0.4 + 0.6 * target);
      final f = _ribbonFade[j] += (target - _ribbonFade[j]) * follow;
      final first = chain.first;
      first.visible = f > 0.02;
      first.scale = vm.Vector3.all(math.max(f, 0.02));
    }
    // La cola se acorta (no desaparece): hasta un 40 % de su largo.
    _tailFade += (tailTarget - _tailFade) * follow;
    final len = 0.4 + 0.6 * _tailFade;
    _tail.scale = vm.Vector3(spread * len, len, len);
  }

  static void _at(Node n, vm.Vector3 out) {
    final m = n.globalTransform;
    out.setValues(m[12], m[13], m[14]);
  }

  /// Distancia de [p] al tramo [a]–[b].
  static double _segmentDistance(vm.Vector3 p, vm.Vector3 a, vm.Vector3 b) {
    final abx = b.x - a.x, aby = b.y - a.y, abz = b.z - a.z;
    final apx = p.x - a.x, apy = p.y - a.y, apz = p.z - a.z;
    final len2 = abx * abx + aby * aby + abz * abz;
    final t = len2 < 1e-12
        ? 0.0
        : ((apx * abx + apy * aby + apz * abz) / len2).clamp(0.0, 1.0);
    final dx = apx - abx * t, dy = apy - aby * t, dz = apz - abz * t;
    return math.sqrt(dx * dx + dy * dy + dz * dz);
  }

  /// Las cintas ondean (`mount.md` §14.3): una onda de la base a la punta,
  /// más fuerte y rápida cuanto más rápido vuela; al subir se arquean
  /// hacia abajo y al bajar hacia arriba; al girar se abren hacia afuera.
  /// En el suelo apenas se mecen y caen un poco.
  void _animateRibbons(FlightState s, double speed) {
    if (_ribbons.isEmpty) return;
    final fast = (speed / 15).clamp(0.0, 1.0) * _air;
    final freq = 1.6 + 4.5 * fast;
    final amp = 0.05 + 0.2 * fast;
    final ground = 1 - _air;
    var r = 0;
    for (var j = 0; j < _ribbons.length; j++) {
      final chain = _ribbons[j];
      for (var k = 0; k < chain.length; k++) {
        final phase = _clock * freq - k * 0.9 - j * 1.7;
        final grow = 0.6 + 0.4 * k / (chain.length - 1);
        final pitch = amp * grow * math.sin(phase) -
            s.pitchAngle * 0.12 * _air +
            ground * (k == 0 ? -0.18 : 0.04);
        final yaw = amp * 0.5 * grow * math.cos(phase * 0.8 + j) +
            s.bank * 0.12 * _air;
        chain[k].rotation = _ribbonRest[r++] *
            vm.Quaternion.axisAngle(_y, yaw) *
            vm.Quaternion.axisAngle(_x, pitch);
      }
    }
  }

  void _place(FlightState s, bool grounded) {
    final up = s.up;
    final right = s.right;
    final pitch = grounded ? 0.0 : s.pitchAngle;
    final cp = math.cos(pitch), sp = math.sin(pitch);
    final fwd = s.forward * cp + up * sp;
    final pitchedUp = up * cp - s.forward * sp;
    final cb = math.cos(s.bank), sb = math.sin(s.bank);
    final k = genome.size;
    final r = (right * cb - pitchedUp * sb) * k;
    final u = (pitchedUp * cb + right * sb) * k;
    final f = fwd * k;
    // Un saltito al dar pasos.
    final hop = grounded && _gesture == _Gesture.step
        ? math.sin(_clock * 8).abs() * 0.03 * k
        : 0.0;
    final p = s.position + up * hop;
    root.localTransform = vm.Matrix4(
      r.x, r.y, r.z, 0, //
      u.x, u.y, u.z, 0,
      f.x, f.y, f.z, 0,
      p.x, p.y, p.z, 1,
    );
  }

  void _animateHead(FlightState s, bool grounded, double dt) {
    if (grounded) {
      _gestureLeft -= dt;
      if (_gestureLeft <= 0) _nextGesture();
      if (_gesture == _Gesture.preen) {
        // Picotea el ala: pequeños toques.
        _wantPitch = 0.6 + 0.12 * math.sin(_clock * 14);
      }
    } else {
      // Volando: mira hacia donde gira y mantiene la cabeza nivelada.
      _gesture = _Gesture.idle;
      _wantYaw = s.bank * 0.6;
      _wantPitch = s.pitchAngle * 0.6;
    }
    final k = 1 - math.exp(-(grounded ? 5 : 8) * dt);
    _headYaw += (_wantYaw - _headYaw) * k;
    _headPitch += (_wantPitch - _headPitch) * k;
    _neck.rotation = vm.Quaternion.axisAngle(_y, _headYaw * 0.5) *
        vm.Quaternion.axisAngle(_x, _headPitch * 0.4);
    _head.rotation = vm.Quaternion.axisAngle(_y, _headYaw * 0.5) *
        vm.Quaternion.axisAngle(_x, _headPitch * 0.6);
  }

  void _nextGesture() {
    final roll = _random.nextDouble();
    if (roll < 0.5) {
      _gesture = _Gesture.idle;
      _wantYaw = (_random.nextDouble() * 2 - 1) * 0.9;
      _wantPitch = (_random.nextDouble() * 2 - 1) * 0.3;
      _gestureLeft = 1.5 + _random.nextDouble() * 2.5;
    } else if (roll < 0.75) {
      _gesture = _Gesture.preen;
      _wantYaw = (_random.nextBool() ? 1 : -1) * 2.0;
      _gestureLeft = 1.2 + _random.nextDouble();
    } else {
      _gesture = _Gesture.step;
      _wantYaw = 0;
      _wantPitch = 0.1;
      _gestureLeft = 0.7;
    }
  }
}

enum _Gesture { idle, preen, step }
