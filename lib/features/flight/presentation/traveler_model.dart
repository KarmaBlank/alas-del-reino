import 'dart:math' as math;
import 'dart:typed_data';

import 'package:flutter_scene/gpu.dart' as gpu;
import 'package:flutter_scene/scene.dart';
// Las primitivas como arreglos (para hornearlas en la malla con skinning).
// ignore: implementation_imports
import 'package:flutter_scene/src/geometry/primitives.dart'
    show
        PrimitiveArrays,
        buildCapsuleArrays,
        buildCuboidArrays,
        buildSphereArrays,
        buildTorusArrays;
import 'package:vector_math/vector_math.dart' as vm;

import '../../combat/domain/gear_look.dart';
import '../../mount/presentation/wing_spring.dart';
import '../../player/domain/gait.dart';
import '../../player/domain/roll_pose.dart';
import '../../player/domain/swim_pose.dart';
import '../../player/domain/traveler_body.dart';
import '../domain/fall_pose.dart';
import '../domain/flight_physics.dart';
import '../domain/flight_state.dart';

/// El viajero: una persona con piernas, brazos y coleta, armada con
/// primitivas (`mount.md` §13.1). Mide ~0,28 u. No tiene alas.
///
/// Toda la animación es procedural, desde el estado de la física:
/// caminar y correr (zancada según la rapidez), salto y caída normal
/// (brazos un poco abiertos, piernas que se preparan, aterrizaje con las
/// rodillas), caída libre como paracaidista solo desde más de 3 u
/// (`loop_criaturas.md` §14), rodada y paso atrás de la esquiva, picada con los brazos que el
/// aire lleva hacia atrás (resorte ∝ v²), agachado sobre el ave, voltereta,
/// nadar y bucear. La coleta es un resorte que el viento empuja.
///
/// Convención: +Z hacia donde mira el pecho, +Y hacia la cabeza.
class TravelerModel {
  TravelerModel() {
    PhysicallyBasedMaterial mat(double r, double g, double b) =>
        PhysicallyBasedMaterial()
          ..baseColorFactor = vm.Vector4(r, g, b, 1)
          ..emissiveFactor = vm.Vector4(r * 0.12, g * 0.12, b * 0.12, 1)
          ..roughnessFactor = 0.85;
    final skin = mat(0.96, 0.78, 0.62);
    final hair = mat(0.42, 0.22, 0.12);
    final tunic = mat(0.16, 0.3, 0.58);
    final pants = mat(0.26, 0.24, 0.32);
    final boots = mat(0.36, 0.22, 0.12);
    final scarf = mat(0.86, 0.3, 0.22);

    // La ropa y el cuerpo se hornean en una malla con skinning (ver el
    // final); lo puesto, que cambia de color, queda en mallas aparte.
    final arraysOf = <Mesh, PrimitiveArrays>{};
    Mesh capsule(double r, double h, Material m) {
      final mesh = Mesh(CapsuleGeometry(radius: r, height: h, radialSegments: 8, capRings: 3), m);
      arraysOf[mesh] = buildCapsuleArrays(radius: r, height: h, radialSegments: 8, capRings: 3);
      return mesh;
    }
    Mesh sphere(double r, Material m) {
      final mesh = Mesh(SphereGeometry(radius: r, segments: 10, rings: 7), m);
      arraysOf[mesh] = buildSphereArrays(radius: r, segments: 10, rings: 7);
      return mesh;
    }
    Mesh torus(double r, double t, int radial, int tubular, Material m) {
      final mesh = Mesh(
          TorusGeometry(radius: r, tubeRadius: t, radialSegments: radial, tubularSegments: tubular),
          m);
      arraysOf[mesh] = buildTorusArrays(
          radius: r, tubeRadius: t, radialSegments: radial, tubularSegments: tubular);
      return mesh;
    }
    Mesh box(double x, double y, double z, Material m) {
      final mesh = Mesh(CuboidGeometry(vm.Vector3(x, y, z)), m);
      arraysOf[mesh] = buildCuboidArrays(vm.Vector3(x, y, z));
      return mesh;
    }

    // Tronco: pelvis, pecho, bufanda.
    _torso = Node(name: 'torso')
      ..add(Node(mesh: box(0.062, 0.03, 0.04, pants))
        ..position = vm.Vector3(0, -0.004, 0))
      ..add(Node(mesh: capsule(0.03, 0.04, tunic))
        ..position = vm.Vector3(0, 0.045, 0)
        ..scale = vm.Vector3(1.1, 1, 0.8))
      ..add(Node(mesh: torus(0.022, 0.008, 6, 10, scarf))
        ..position = vm.Vector3(0, 0.086, 0)
        ..rotation = vm.Quaternion.axisAngle(vm.Vector3(1, 0, 0), math.pi / 2));

    // Cabeza, pelo y coleta.
    _head = Node(name: 'head')..position = vm.Vector3(0, 0.098, 0);
    _head
      ..add(Node(mesh: sphere(0.03, skin))..position = vm.Vector3(0, 0.024, 0))
      ..add(Node(mesh: sphere(0.032, hair))
        ..position = vm.Vector3(0, 0.03, -0.006)
        ..scale = vm.Vector3(1, 0.92, 1));
    Node? parent = _head;
    var at = vm.Vector3(0, 0.045, -0.028);
    for (var k = 0; k < 3; k++) {
      final seg = Node(name: 'tail$k')..position = at;
      seg.add(Node(mesh: capsule(0.011 - k * 0.002, 0.02, hair))
        ..position = vm.Vector3(0, -0.016, 0));
      parent!.add(seg);
      _ponytail.add(seg);
      parent = seg;
      at = vm.Vector3(0, -0.032, 0);
    }
    _torso.add(_head);

    // Brazos y piernas: hombro/codo, cadera/rodilla.
    for (final side in [-1.0, 1.0]) {
      final shoulder = Node()..position = vm.Vector3(side * 0.04, 0.072, 0);
      shoulder.add(Node(mesh: capsule(0.011, 0.026, tunic))
        ..position = vm.Vector3(0, -0.022, 0));
      final elbow = Node()..position = vm.Vector3(0, -0.044, 0);
      elbow
        ..add(Node(mesh: capsule(0.0095, 0.026, skin))
          ..position = vm.Vector3(0, -0.02, 0))
        ..add(Node(mesh: sphere(0.011, skin))..position = vm.Vector3(0, -0.044, 0));
      shoulder.add(elbow);
      _torso.add(shoulder);
      _shoulders.add(shoulder);
      _elbows.add(elbow);

      final hip = Node()..position = vm.Vector3(side * 0.019, -0.012, 0);
      hip.add(Node(mesh: capsule(0.014, 0.03, pants))
        ..position = vm.Vector3(0, -0.027, 0));
      final knee = Node()..position = vm.Vector3(0, -0.054, 0);
      knee
        ..add(Node(mesh: capsule(0.012, 0.03, boots))
          ..position = vm.Vector3(0, -0.026, 0))
        ..add(Node(mesh: box(0.024, 0.012, 0.04, boots))
          ..position = vm.Vector3(0, -0.054, 0.009));
      hip.add(knee);
      _torso.add(hip);
      _hips.add(hip);
      _knees.add(knee);
    }

    // Lo puesto (`combate.md` §18.34): escondido hasta [setGear].
    _gearMat = mat(1, 1, 1);
    _trimMat = mat(1, 1, 1);
    final gold = mat(0.95, 0.72, 0.25)
      ..emissiveFactor = vm.Vector4(0.35, 0.25, 0.06, 1);
    _shell = Node(name: 'peto', mesh: capsule(0.0335, 0.041, _gearMat))
      ..position = vm.Vector3(0, 0.046, 0.001)
      ..scale = vm.Vector3(1.13, 1, 0.88)
      ..visible = false;
    for (final side in [-1.0, 1.0]) {
      _pauldrons.add(Node(name: 'hombrera', mesh: sphere(0.0145, _trimMat))
        ..position = vm.Vector3(side * 0.042, 0.075, 0)
        ..scale = vm.Vector3(1.15, 0.7, 1.1)
        ..visible = false);
    }
    _belt = Node(
        name: 'cinturon',
        mesh: Mesh(
            TorusGeometry(
                radius: 0.031,
                tubeRadius: 0.0055,
                radialSegments: 5,
                tubularSegments: 10),
            _trimMat))
      ..position = vm.Vector3(0, 0.014, 0)
      ..rotation = vm.Quaternion.axisAngle(vm.Vector3(1, 0, 0), math.pi / 2)
      ..scale = vm.Vector3(1.05, 0.85, 1)
      ..visible = false;
    // La capa cuelga de los hombros por la espalda, abierta abajo.
    _cape = Node(name: 'capa')
      ..position = vm.Vector3(0, 0.08, -0.028)
      ..rotation = vm.Quaternion.axisAngle(vm.Vector3(1, 0, 0), -0.18)
      ..visible = false;
    _cape.add(Node(mesh: box(0.072, 0.088, 0.005, _trimMat))
      ..position = vm.Vector3(0, -0.044, 0));
    _pendant = Node(name: 'dije', mesh: sphere(0.0065, gold))
      ..position = vm.Vector3(0, 0.074, 0.028)
      ..visible = false;
    _torso
      ..add(_shell)
      ..add(_belt)
      ..add(_cape)
      ..add(_pendant);
    for (final p in _pauldrons) {
      _torso.add(p);
    }

    root = Node(name: 'traveler')..add(_torso);

    // Skinning (`rendimiento.md` §4.5): cada pieza del cuerpo se hornea
    // en una sola malla, atada a su articulación (el nodo del que
    // colgaba), que la animación sigue moviendo igual. 1 dibujo por pase
    // en vez de ~20. Los colores planos de cada pieza van por vértice y
    // su luz propia (12 % del color) en una paleta de 8 × 1.
    final palette = [skin, hair, tunic, pants, boots, scarf];
    final joints = <Node>[];
    final pieces = <(Node, PrimitiveArrays, int, int)>[];
    void collect(Node n) {
      for (final c in [...n.children]) {
        final mesh = c.mesh;
        final arrays = mesh == null ? null : arraysOf[mesh];
        final color = mesh == null
            ? -1
            : palette.indexOf(mesh.primitives.first.material as PhysicallyBasedMaterial);
        if (arrays != null && color >= 0 && c.children.isEmpty) {
          var j = joints.indexOf(n);
          if (j < 0) {
            j = joints.length;
            joints.add(n);
          }
          pieces.add((c, arrays, j, color));
          n.remove(c);
        } else {
          collect(c);
        }
      }
    }

    collect(root);
    final bones = Skin();
    for (final j in joints) {
      bones.joints.add(j);
      bones.inverseBindMatrices.add(vm.Matrix4.inverted(j.globalTransform));
    }
    final texels = Uint8List(8 * 4);
    for (var i = 0; i < palette.length; i++) {
      final c = palette[i].baseColorFactor;
      for (var k = 0; k < 3; k++) {
        texels[i * 4 + k] = (_linearToSrgb(c[k]) * 255).round();
      }
      texels[i * 4 + 3] = 255;
    }
    final glow = PhysicallyBasedMaterial()
      ..baseColorFactor = vm.Vector4(1, 1, 1, 1)
      ..vertexColorWeight = 1
      ..emissiveFactor = vm.Vector4(0.12, 0.12, 0.12, 1)
      ..emissiveTexture = Texture2D.fromPixels(texels, 8, 1,
          content: TextureContent.data,
          sampling: const TextureSampling(
            mipmaps: false,
            minFilter: gpu.MinMagFilter.nearest,
            magFilter: gpu.MinMagFilter.nearest,
            addressMode: gpu.SamplerAddressMode.clampToEdge,
          ))
      ..roughnessFactor = 0.85;
    root.add(Node(name: 'traveler-skin')
      ..mesh = Mesh(_skinned(pieces, bones, palette), glow)
      ..skin = bones);
    // Lo puesto no da sombra (como antes).
    void quiet(Node n) {
      if (n.mesh != null) n.shadowCastingMode = ShadowCastingMode.off;
      for (final c in n.children) {
        quiet(c);
      }
    }

    quiet(_torso);
  }

  /// Lineal a sRGB (la inversa de la que usa el sombreador).
  static double _linearToSrgb(double c) => c <= 0.0031308
      ? c * 12.92
      : 1.055 * math.pow(c, 1 / 2.4) - 0.055;

  /// Las piezas en una malla con skinning: cada vértice pasa al marco de
  /// la raíz (el reposo de su articulación) y va entero a ella. Formato de
  /// `SkinnedGeometry` (26 floats: posición, normal, uv, uv1, color,
  /// tangente, articulaciones, pesos).
  static SkinnedGeometry _skinned(
    List<(Node, PrimitiveArrays, int, int)> pieces,
    Skin bones,
    List<PhysicallyBasedMaterial> palette,
  ) {
    var count = 0;
    for (final (_, a, _, _) in pieces) {
      count += a.positions.length ~/ 3;
    }
    final out = Float32List(count * 26);
    final idx = <int>[];
    var base = 0;
    final v = vm.Vector3.zero();
    for (final (node, a, j, color) in pieces) {
      final m = vm.Matrix4.inverted(bones.inverseBindMatrices[j])
        ..multiply(node.localTransform);
      final normal = m.getNormalMatrix();
      final rgb = palette[color].baseColorFactor;
      final n = a.positions.length ~/ 3;
      for (var k = 0; k < n; k++) {
        final o = (base + k) * 26;
        v.setValues(a.positions[k * 3], a.positions[k * 3 + 1], a.positions[k * 3 + 2]);
        m.transform3(v);
        out[o] = v.x;
        out[o + 1] = v.y;
        out[o + 2] = v.z;
        final nn = a.normals!;
        v.setValues(nn[k * 3], nn[k * 3 + 1], nn[k * 3 + 2]);
        normal.transform(v);
        v.normalize();
        out[o + 3] = v.x;
        out[o + 4] = v.y;
        out[o + 5] = v.z;
        out[o + 6] = (color + 0.5) / 8;
        out[o + 7] = 0.5;
        out[o + 10] = rgb.x;
        out[o + 11] = rgb.y;
        out[o + 12] = rgb.z;
        out[o + 13] = 1;
        out[o + 14] = 1; // tangente cualquiera (sin mapas de normales)
        out[o + 17] = 1;
        out[o + 18] = j.toDouble();
        out[o + 22] = 1; // un solo peso
      }
      for (final i in a.indices) {
        idx.add(base + i);
      }
      base += n;
    }
    return SkinnedGeometry()
      ..uploadVertexData(
        out,
        count,
        count < 65536 ? Uint16List.fromList(idx) : Uint32List.fromList(idx),
        indexType: count < 65536 ? gpu.IndexType.int16 : gpu.IndexType.int32,
      );
  }

  late final PhysicallyBasedMaterial _gearMat, _trimMat;
  late final Node _shell, _belt, _cape, _pendant;
  final List<Node> _pauldrons = [];
  GearLook _gear = GearLook.none;

  /// Lo puesto se ve encima de la ropa (`combate.md` §18.34).
  void setGear(GearLook g) {
    if (g == _gear) return;
    _gear = g;
    void tint(PhysicallyBasedMaterial m, (double, double, double)? c) {
      if (c == null) return;
      final (r, gg, b) = c;
      m
        ..baseColorFactor = vm.Vector4(r, gg, b, 1)
        ..emissiveFactor = vm.Vector4(r * 0.12, gg * 0.12, b * 0.12, 1);
    }

    tint(_gearMat, g.tone);
    tint(_trimMat, g.trim);
    _shell.visible = g.tone != null;
    for (final p in _pauldrons) {
      p.visible = g.pauldrons;
    }
    _belt.visible = g.belt;
    _cape.visible = g.cape;
    _pendant.visible = g.pendant;
  }

  /// Lo puesto que se ve ahora (para las pruebas).
  GearLook get gear => _gear;

  late final Node root;
  late final Node _torso, _head;

  /// Para poses de fuera (talar, recoger, antorcha, sentarse:
  /// `recursos.md` §5.2): se aplican después de [update]. Índice 0, el
  /// lado derecho; 1, el izquierdo. La mano queda a 0,044 bajo el codo.
  Node get torso => _torso;

  /// La cabeza (para medir la línea del agua, `--foto-nado`).
  Node get head => _head;
  List<Node> get shoulders => _shoulders;
  List<Node> get elbows => _elbows;
  List<Node> get hips => _hips;
  List<Node> get knees => _knees;
  final List<Node> _ponytail = [];
  final List<Node> _shoulders = [], _elbows = [], _hips = [], _knees = [];

  double _clock = 0;

  /// Cuánto lleva el aire los brazos hacia atrás en picada.
  final WingSpring _sweep = WingSpring(stiffness: 45, damping: 0.5);

  /// Mezcla de cada pose (0..1), suavizadas.
  double _fall = 0, _ride = 0, _swim = 0, _under = 0, _tuck = 0;

  /// Buceando a pie: inclinación de la velocidad (+ sube, − baja),
  /// suavizada (`pesca_y_cocina.md` §5.5).
  double _diveTilt = 0;

  /// Nadar (`pesca_y_cocina.md` §5.4.1): fase de la brazada (rad), y
  /// cuánto avanza (0..1) en la superficie y bajo el agua, suavizados.
  double _swimPhase = 0, _swimMove = 0, _underMove = 0;

  /// Las manos del crol al entrar al agua (puntos del mundo) desde el
  /// último cuadro: el juego las vacía y hace una salpicadura en cada una.
  final List<vm.Vector3> handSplashes = [];

  /// Caída normal (salto, bajar una loma) y paso atrás de la esquiva.
  double _hop = 0, _back = 0;

  /// Flexión de rodillas al aterrizar: 1 al tocar el suelo, se apaga sola.
  double _land = 0;
  bool _wasFalling = false;

  /// Agachado 0..1 (`primera_persona.md` §10): rodillas dobladas, el
  /// torso adelante y la raíz más baja. Lo pone el juego cada cuadro.
  double crouch = 0;

  /// Los hilos (`santuarios_y_mazmorras.md` §3): brazos arriba sosteniendo
  /// la tela, y el izquierdo hacia donde tira el gancho.
  double _cloth = 0, _hang = 0;

  /// Hacia dónde tira el hilo (mundo, unitario); null sin gancho. Lo pone
  /// el telar cada cuadro.
  vm.Vector3? threadPull;

  /// Deslizándose (`flight.md` «Deslizarse con C»): cuerpo bajo y echado
  /// atrás, una pierna adelante. Mientras, no se dibuja agachado.
  double _slide = 0, _crouchShown = 0;

  /// Paracaídas o caída normal, según cuánto lleva cayendo.
  final FallPose _fallPose = FallPose();

  static final _dodgeTime = const FlightTuning().dodgeTime;

  /// La coleta: ángulo hacia atrás (resorte) y vaivén.
  final WingSpring _hair = WingSpring(stiffness: 30, damping: 0.35);

  static final _x = vm.Vector3(1, 0, 0);
  static final _y = vm.Vector3(0, 1, 0);
  static final _z = vm.Vector3(0, 0, 1);

  /// Rumbo que se dibuja a pie: sigue al de la física con un resorte, para
  /// que el cuerpo gire en curva y no de golpe (`flight.md`, «Caminar con
  /// peso»).
  final vm.Vector3 _fwd = vm.Vector3.zero();

  /// Fase del paso (una vuelta = dos pasos), inclinación en las curvas y
  /// al acelerar, y la rapidez anterior.
  double _gait = 0, _turnLean = 0, _accLean = 0, _lastSpeed = 0;

  /// Grosor del lomo de la criatura montada (u; 0 en el ave o a pie).
  double rideGirth = 0;

  /// El corte del cuerpo bajo la silla (vacío en el ave o a pie): con él,
  /// las piernas a horcajadas salen por geometría (`criaturas.md` §7.3.7).
  List<(double, double, double)> rideSection = const [];
  List<(double, double, double)>? _legsFor;
  List<RideLeg>? _rideLegs;

  /// Las dos piernas a horcajadas para [rideSection] (se calculan una vez
  /// por montura). Índice como [hips]: lado −1 y +1.
  List<RideLeg>? get _straddle {
    final sec = rideSection;
    if (sec.isEmpty) return null;
    if (!identical(sec, _legsFor)) {
      final right = TravelerBody.rideLeg(sec);
      _rideLegs = [right.mirror, right];
      _legsFor = sec;
    }
    return _rideLegs;
  }

  static vm.Quaternion _nlerp(vm.Quaternion a, vm.Quaternion b, double t) {
    final s = a.x * b.x + a.y * b.y + a.z * b.z + a.w * b.w < 0 ? -1.0 : 1.0;
    return vm.Quaternion(
      a.x + (b.x * s - a.x) * t,
      a.y + (b.y * s - a.y) * t,
      a.z + (b.z * s - a.z) * t,
      a.w + (b.w * s - a.w) * t,
    )..normalize();
  }
  double _walkAmt = 0, _runAmt = 0;

  /// [riding]: va sobre el ave (agachado). [birdSpeed]: para inclinarse.
  void update(
    FlightState s,
    double dt, {
    bool riding = false,
    double birdSpeed = 0,
  }) {
    _clock += dt;
    final falling = s.isFalling && !riding;
    double ease(double cur, double target, double rate) =>
        cur + (target - cur) * (1 - math.exp(-rate * dt));
    // Paracaidista solo si ya cayó más de 3 u; si no, caída normal.
    _fallPose.update(s, riding: riding);
    final threads = s.gliding || s.hooked || s.fling;
    final skydiving = _fallPose.skydiving && !threads;
    _cloth = ease(_cloth, s.gliding && !riding ? 1 : 0, 9);
    _hang = ease(_hang, threadPull != null && !riding ? 1 : 0, 14);
    // Al tocar el suelo después de caer, las rodillas absorben el golpe
    // (más fuerte cuanto más rápido bajaba).
    if (_wasFalling && s.isGrounded && !riding) {
      _land = math.max(_land, 0.6 + 0.4 * _hop);
    }
    _wasFalling = falling;
    _land *= math.exp(-6 * dt);
    final rolling = s.dodge > 0 && s.speed > 0;
    final stepping = s.dodge > 0 && s.speed < 0;

    // Rumbo visual: a pie gira con un resorte (no de golpe); en el aire o
    // montado, el de la física tal cual.
    final onFoot = s.isGrounded && !riding;
    final upV = s.up;
    var yawRate = 0.0;
    final flat = _fwd - upV * _fwd.dot(upV);
    final want = s.forward - upV * s.forward.dot(upV);
    if (!onFoot || flat.length2 < 1e-8 || want.length2 < 1e-8 || dt <= 0) {
      _fwd.setFrom(s.forward);
    } else {
      flat.normalize();
      want.normalize();
      final angle =
          math.atan2(flat.cross(want).dot(upV), flat.dot(want));
      final turn = angle * (1 - math.exp(-(s.dodge > 0 ? 30 : 14) * dt));
      yawRate = turn / dt;
      final side = upV.cross(flat);
      _fwd.setFrom(flat * math.cos(turn) + side * math.sin(turn));
      _fwd.normalize();
    }
    final speedAbs = s.speed.abs();
    // Paso: cadencia que sube poco con la rapidez (1,7 vueltas/s
    // caminando, 2,1 corriendo): correr alarga la zancada (`Gait`).
    if (onFoot) _gait += dt * 2 * math.pi * Gait.cycles(speedAbs);
    _walkAmt = ease(_walkAmt, onFoot ? (speedAbs / 2.2).clamp(0.0, 1.0) : 0, 12);
    _runAmt = ease(_runAmt, onFoot ? ((speedAbs - 2.2) / 2).clamp(0.0, 1.0) : 0, 8);
    // Se inclina hacia dentro de la curva y hacia adelante al arrancar.
    _turnLean = ease(
        _turnLean,
        onFoot ? (yawRate * 0.05 * (0.3 + _runAmt)).clamp(-0.3, 0.3) : 0,
        10);
    final accel = dt > 0 ? (speedAbs - _lastSpeed) / dt : 0.0;
    _lastSpeed = speedAbs;
    _accLean = ease(
        _accLean, onFoot && s.dodge <= 0 ? (accel * 0.025).clamp(-0.12, 0.15) : 0, 8);
    _fall = ease(_fall, skydiving ? 1 : 0, 6);
    _hop = ease(_hop, falling && !skydiving ? 1 : 0, 10);
    _ride = ease(_ride, riding ? 1 : 0, 10);
    // Nada solo flotando; vadeando camina (`pesca_y_cocina.md` §5.4).
    _swim = ease(_swim, s.isGrounded && s.afloat && !riding ? 1 : 0, 6);
    _diveTilt = ease(_diveTilt,
        math.atan2(s.climb, math.max(s.speed.abs(), 0.05)), 4);
    _under = ease(_under, s.isDiving ? 1 : 0, 6);
    // Brazada: la fase avanza según lo que nada (§5.4.1).
    _swimMove = ease(
        _swimMove, (s.speed.abs() / SwimPose.fullSpeed).clamp(0.0, 1.0), 3);
    _underMove = ease(
        _underMove,
        (math.sqrt(s.speed * s.speed + s.climb * s.climb) / 1.4)
            .clamp(0.0, 1.0),
        3);
    final before = _swimPhase;
    _swimPhase += dt *
        _mix(SwimPose.phaseRate(_swimMove),
            SwimPose.phaseRate(_underMove, under: true), _under);
    final swimLean = SwimPose.surfaceLean(_swimMove);
    _tuck = ease(_tuck, (s.tumble > 0 || rolling) ? 1 : 0, rolling ? 28 : 16);
    _back = ease(_back, stepping ? 1 : 0, 16);
    _slide = ease(_slide, s.sliding && s.isGrounded && !riding ? 1 : 0, 12);
    _crouchShown = crouch * (1 - _slide);

    // Picada: la presión (∝ v²) y qué tan de cabeza va llevan los brazos
    // hacia atrás.
    final v2 = s.speed * s.speed + s.climb * s.climb;
    final pressure = (v2 / (24 * 24)).clamp(0.0, 1.0);
    final headDown = (-s.pitchAngle / 1.3).clamp(0.0, 1.0);
    _sweep.step(falling ? pressure * (0.2 + 0.8 * headDown) : 0, dt);
    final sweep = _sweep.value.clamp(0.0, 1.2);
    final brake = falling && s.pitchAngle > 0.05 ? 1.0 : 0.0;

    // ── Postura del cuerpo: inclinación β hacia adelante ──────────────
    final speed01 = (s.speed.abs() / 4.2).clamp(0.0, 1.0);
    var lean = (0.06 + 0.16 * speed01 * (1 - _fall)) * (1 - _swim);
    lean += _fall * (math.pi / 2 + 1.15 * headDown);
    lean += _ride * (0.75 + 0.25 * (birdSpeed / 20).clamp(0.0, 1.0));
    // Bajo el agua, horizontal (a pie, inclinado lo que sube o baja).
    lean += _under *
        (riding
            ? math.pi / 2 - s.pitchAngle
            : SwimPose.underLean(_diveTilt, _underMove));
    // Flotando: casi derecho, pataleando; con crol, hasta ~40°.
    lean += _swim * swimLean;
    // Hecha bolita, rodando sobre su centro (`RollPose`): la voltereta al
    // caer fuerte (una vuelta) y la rodada de la esquiva (dos).
    if (s.tumble > 0) {
      lean += RollPose.spin(1 - s.tumble / 0.9, RollPose.tumbleTurns);
    }
    if (rolling) {
      lean += RollPose.spin(1 - s.dodge / _dodgeTime, RollPose.dodgeTurns);
    }
    // Paso atrás: el cuerpo se echa un poco hacia atrás.
    lean -= 0.3 * _back;
    // Caída normal: casi derecho, un poco adelante; al aterrizar, se dobla.
    lean += 0.1 * _hop + 0.3 * _land + 0.35 * _crouchShown;
    // Deslizando, echado atrás.
    lean -= 0.55 * _slide;
    lean += _accLean;
    _place(s, riding ? s.pitchAngle - lean : -lean, riding);

    // ── Extremidades ───────────────────────────────────────────────────
    // Caminar/correr: zancada desde la fase de pasos de la física.
    final ground = (1 - _fall) *
        (1 - _ride) *
        (1 - _swim) *
        (1 - _under) *
        (1 - _slide);
    final phase = _gait;
    final run = _runAmt;
    // La zancada crece con el largo del paso (0,45 rad caminando, ~0,9
    // corriendo).
    final stride = (speedAbs > Gait.walkSpeed ? Gait.swing(speedAbs) : 0.45) *
        _walkAmt *
        ground;
    final breath = math.sin(_clock * 2.2) * 0.04 * (1 - speed01);

    for (var i = 0; i < 2; i++) {
      final side = i == 0 ? -1.0 : 1.0;
      final opp = i == 0 ? 1.0 : -1.0; // pierna izquierda adelante = brazo derecho
      final sin = math.sin(phase) * opp;

      // Brazos: (abrir hacia el costado, balanceo adelante(−)/atrás(+),
      // codo hacia la cabeza, codo hacia adelante).
      var abduct = 0.12 + breath + 0.1 * run * ground;
      var swing = -sin * stride * (0.75 + 0.35 * run);
      var elbowUp = 0.0;
      // El codo se dobla más al correr y en el vaivén hacia adelante.
      var elbowFwd = 0.3 +
          (0.25 + 1.0 * run) * ground * _walkAmt +
          0.25 * math.max(0.0, sin) * stride;
      // Paracaidista: brazos abiertos y doblados hacia la cabeza…
      final sky = _fall * (1 - sweep.clamp(0.0, 1.0));
      abduct = _mix(abduct, 1.35 + 0.25 * brake, sky);
      swing = _mix(swing, -0.15, sky);
      elbowUp = _mix(elbowUp, 1.1 - 0.4 * brake, sky);
      elbowFwd = _mix(elbowFwd, 0.0, sky);
      // …y en picada el aire los lleva atrás, pegados al cuerpo.
      final back = _fall * sweep.clamp(0.0, 1.0);
      abduct = _mix(abduct, 0.18, back);
      swing = _mix(swing, 0.35, back);
      elbowUp = _mix(elbowUp, 0.0, back);
      elbowFwd = _mix(elbowFwd, 0.0, back);
      // Agachado en el ave: manos en las plumas, adelante.
      abduct = _mix(abduct, 0.35, _ride);
      swing = _mix(swing, -1.1, _ride);
      elbowFwd = _mix(elbowFwd, 0.9, _ride);
      // Nadando: pataleo quieto o crol (§5.4.1); buceando, braza; montado
      // buceando, brazos adelante.
      final sa = SwimPose.surfaceArm(i, _swimPhase, _swimMove, swimLean);
      abduct = _mix(abduct, sa.abduct, _swim);
      swing = _mix(swing, sa.swing, _swim);
      elbowUp = _mix(elbowUp, sa.elbowUp, _swim);
      elbowFwd = _mix(elbowFwd, sa.elbowFwd, _swim);
      final ua = riding
          ? (abduct: 0.2, swing: -2.9, elbowUp: 0.0, elbowFwd: elbowFwd)
          : SwimPose.underArm(i, _swimPhase, _underMove);
      abduct = _mix(abduct, ua.abduct, _under);
      swing = _mix(swing, ua.swing, _under);
      elbowUp = _mix(elbowUp, ua.elbowUp, _under);
      elbowFwd = _mix(elbowFwd, ua.elbowFwd, _under);
      // Caída normal: brazos un poco abiertos y adelante, para el
      // equilibrio.
      abduct = _mix(abduct, 0.55, _hop);
      swing = _mix(swing, -0.35, _hop);
      elbowFwd = _mix(elbowFwd, 0.5, _hop);
      // Paso atrás: brazos adelante, como frenando.
      swing = _mix(swing, -0.7, _back);
      // Bolita (voltereta, rodada): brazos abrazando las rodillas.
      swing = _mix(swing, -1.3, _tuck * (1 - _fall));
      elbowFwd = _mix(elbowFwd, 1.4, _tuck * (1 - _fall));
      // Deslizando: brazos abiertos para el equilibrio, uno adelante.
      abduct = _mix(abduct, 0.75, _slide);
      swing = _mix(swing, i == 0 ? -0.5 : 0.25, _slide);
      elbowFwd = _mix(elbowFwd, 0.3, _slide);

      // La tela: brazos en alto, abiertos, y se mecen con el aire.
      abduct = _mix(abduct, 0.35, _cloth);
      swing = _mix(swing, -2.75 + 0.05 * math.sin(_clock * 3 + i), _cloth);
      elbowUp = _mix(elbowUp, 0.0, _cloth);
      elbowFwd = _mix(elbowFwd, 0.25, _cloth);

      _shoulders[i].rotation = vm.Quaternion.axisAngle(_z, side * abduct) *
          vm.Quaternion.axisAngle(_x, swing);
      // El brazo izquierdo apunta por el hilo (en el marco del tronco).
      final pull = threadPull;
      if (i == 0 && pull != null && _hang > 0.001) {
        final m = root.globalTransform;
        double along(int c) =>
            (pull.x * m[c] + pull.y * m[c + 1] + pull.z * m[c + 2]) /
            TravelerBody.scale;
        // El brazo cuelga por −Y: ese eje va a la dirección del hilo.
        final aim = vm.Vector3(along(0), along(4), along(8));
        if (aim.length2 > 1e-6) {
          final c = vm.Vector3(0, -1, 0).cross(aim..normalize());
          final q = vm.Quaternion(c.x, c.y, c.z, 1 - aim.y);
          if (q.length2 > 1e-6) {
            _shoulders[i].rotation = _nlerp(
                _shoulders[i].rotation, q..normalize(), _hang);
          }
        }
        elbowFwd = _mix(elbowFwd, 0.05, _hang);
        elbowUp = _mix(elbowUp, 0.0, _hang);
      }
      _elbows[i].rotation = vm.Quaternion.axisAngle(_z, side * elbowUp) *
          vm.Quaternion.axisAngle(_x, -elbowFwd);

      // Piernas: (abrir, adelante(−)/atrás(+), rodilla).
      var spread = 0.03;
      var legSwing = sin * stride;
      // La rodilla se dobla cuando la pierna va por el aire hacia adelante
      // (la cadera avanza: el balanceo decrece), y apenas al apoyar.
      final lift = math.max(0.0, -math.cos(phase) * opp);
      var knee = stride * (0.25 + 0.3 * run) +
          stride * (1.6 + 1.2 * run) * lift * lift;
      spread = _mix(spread, 0.38 + 0.2 * brake, _fall * (1 - sweep * 0.8));
      knee = _mix(knee, 1.2, _fall * (1 - sweep * 0.8));
      legSwing = _mix(legSwing, 0.1, _fall);
      // A horcajadas: en el ave, agachado con los muslos adelante; en un
      // lomo ancho, abiertos por encima del costado (`criaturas.md` §7.3.1).
      final legs = TravelerBody.rideLegs(rideGirth);
      spread = _mix(spread, legs.spread, _ride);
      legSwing = _mix(legSwing, legs.swing, _ride);
      knee = _mix(knee, legs.knee, _ride);
      // Nadar: bicicleta quieto, patada corta en el crol (siempre bajo el
      // agua); bucear: patada de rana con la braza.
      final sl = SwimPose.surfaceLeg(i, _swimPhase, _swimMove);
      spread = _mix(spread, sl.spread, _swim);
      legSwing = _mix(legSwing, sl.swing, _swim);
      knee = _mix(knee, sl.knee, _swim);
      if (!riding) {
        final ul = SwimPose.underLeg(i, _swimPhase, _underMove);
        spread = _mix(spread, ul.spread, _under);
        legSwing = _mix(legSwing, ul.swing, _under);
        knee = _mix(knee, ul.knee, _under);
      } else {
        legSwing = _mix(
            legSwing, 0.15 * math.sin(_clock * 6 + i * math.pi), _under);
      }
      // Caída normal: una pierna un poco adelante, rodillas que se
      // preparan para el suelo.
      legSwing = _mix(legSwing, i == 0 ? -0.4 : 0.15, _hop);
      knee = _mix(knee, 0.6, _hop);
      // Aterrizaje: muslos adelante y rodillas dobladas que se estiran.
      legSwing += -0.6 * _land - 0.7 * _crouchShown;
      knee += 1.1 * _land + 1.3 * _crouchShown;
      // Paso atrás: piernas un poco dobladas.
      knee = _mix(knee, 0.5, _back);
      // Bolita.
      legSwing = _mix(legSwing, -1.7, _tuck * (1 - _fall));
      knee = _mix(knee, 2.3, _tuck * (1 - _fall));
      // Deslizando: la izquierda estirada adelante, la derecha doblada
      // debajo.
      legSwing = _mix(legSwing, i == 0 ? -1.4 : -0.1, _slide);
      knee = _mix(knee, i == 0 ? 0.15 : 1.9, _slide);

      var hipQ = vm.Quaternion.axisAngle(_z, side * spread) *
          vm.Quaternion.axisAngle(_x, legSwing);
      // Sobre una criatura: la pierna sale del corte del cuerpo bajo la
      // silla (§7.3.7): muslo por el flanco, rodilla afuera y la caña que
      // cuelga, desde cualquier ángulo.
      final straddle = _straddle;
      if (straddle != null && _ride > 0) {
        final leg = straddle[i];
        hipQ = _nlerp(hipQ, leg.hip, _ride);
        knee = _mix(knee, leg.knee, _ride);
      }
      _hips[i].rotation = hipQ;
      _knees[i].rotation = vm.Quaternion.axisAngle(_x, knee);
    }

    // Tronco: los hombros giran con los brazos, el peso pasa de una
    // pierna a otra y, quieto, se mece apenas.
    final twist = math.sin(phase) * 0.14 * stride;
    final sway = math.cos(phase) * 0.05 * stride * (1 - run) +
        math.sin(_clock * 0.7) * 0.015 * (1 - _walkAmt) * ground;
    // En el crol el tronco rueda hacia el brazo que tira.
    final roll = _swim * SwimPose.surfaceRoll(_swimPhase, _swimMove);
    _torso.rotation = vm.Quaternion.axisAngle(_y, twist) *
        vm.Quaternion.axisAngle(_z, sway + roll);

    // Cabeza: en caída mira hacia adelante (arqueada); montado, al frente.
    // A pie compensa el giro del tronco y mira al frente.
    _head.rotation = vm.Quaternion.axisAngle(_y, -twist * 0.8) *
        vm.Quaternion.axisAngle(
          _x,
          -0.9 * _fall * (1 - headDown) -
              0.5 * _ride -
              0.9 * _under +
              _swim * SwimPose.surfaceHead(swimLean) +
              RollPose.chin * _tuck * (1 - _fall),
        );
    _handEntries(before);

    // Coleta: el aire la lleva hacia atrás según la rapidez, y ondea.
    final wind = math.sqrt(v2) + (riding ? birdSpeed : 0);
    final wind01 = (wind / 16).clamp(0.0, 1.0);
    _hair.step(0.2 + 1.3 * wind01, dt);
    for (var k = 0; k < _ponytail.length; k++) {
      final wave = math.sin(_clock * (6 + 10 * wind01) - k * 0.9) *
          (0.08 + 0.25 * wind01);
      _ponytail[k].rotation = vm.Quaternion.axisAngle(
            _x,
            k == 0 ? -_hair.value : -0.15 * wind01,
          ) *
          vm.Quaternion.axisAngle(_z, wave);
    }
  }

  void _place(FlightState s, double pitch, bool riding) {
    final up = s.up;
    // A pie, el rumbo suavizado (gira en curva); si no, el de la física.
    final heading = _fwd.length2 > 0.5 ? _fwd : s.forward;
    final right = up.cross(heading)..normalize();
    final cp = math.cos(pitch), sp = math.sin(pitch);
    // "Adelante" del pecho y "arriba" de la cabeza tras inclinarse.
    final fwd = heading * cp + up * sp;
    final pitchedUp = up * cp - heading * sp;
    final bank = (riding ? s.bank : s.bank * 0.5) + _turnLean;
    final cb = math.cos(bank), sb = math.sin(bank);
    final r = right * cb - pitchedUp * sb;
    final u = pitchedUp * cb + right * sb;
    // Rebote suave de los pasos: caminando sube al pasar sobre la pierna
    // de apoyo; corriendo es al revés (vuela entre pasos). Dos por vuelta.
    final c2 = math.cos(2 * _gait);
    final bob = s.isGrounded && !riding
        ? _walkAmt * (0.003 * (1 - _runAmt) * c2 - 0.006 * _runAmt * c2)
        : 0.0;
    // Al aterrizar baja un poco (las rodillas se doblan). Se dibuja × 1,8
    // desde los pies (`primera_persona.md` §2): la raíz sube para que no
    // se hundan; montado no sube (la pelvis queda en la montura).
    const k = TravelerBody.scale;
    var p = s.position +
        up *
            (bob -
                0.035 * _ride -
                0.025 * _land -
                0.05 * _crouchShown -
                0.07 * _slide) +
        u * TravelerBody.rootLift(_ride);
    // Hecha bolita: el centro de la bolita apoyado en el suelo y el cuerpo
    // girando alrededor de él (no de la pelvis, `RollPose`).
    final ball = _tuck * (1 - _fall) * (1 - _ride);
    if (ball > 0.001) {
      final center = s.position +
          up * (RollPose.radius - TravelerBody.feetBelowCenter);
      final rooted = center -
          (u * RollPose.centerUp + fwd * RollPose.centerFwd) * k;
      p = p + (rooted - p) * ball;
    }
    root.localTransform = vm.Matrix4(
      r.x * k, r.y * k, r.z * k, 0, //
      u.x * k, u.y * k, u.z * k, 0,
      fwd.x * k, fwd.y * k, fwd.z * k, 0,
      p.x, p.y, p.z, 1,
    );
  }

  /// Cada mano del crol que vuelve a entrar al agua (fin del recobro)
  /// deja su punto en [handSplashes].
  void _handEntries(double before) {
    if (_swim < 0.6 || SwimPose.crawlWeight(_swimMove) < 0.5) return;
    const turn = 2 * math.pi;
    for (var i = 0; i < 2; i++) {
      final off = i == 0 ? 0.0 : math.pi;
      // El tirón empieza cuando la fase del brazo pasa por 0 (2π).
      if (((before + off) / turn).floor() != ((_swimPhase + off) / turn).floor()) {
        handSplashes.add(
            _elbows[i].globalTransform.transformed3(vm.Vector3(0, -0.044, 0)));
      }
    }
    if (handSplashes.length > 8) handSplashes.removeRange(0, handSplashes.length - 8);
  }

  static double _mix(double a, double b, double t) => a + (b - a) * t;
}
