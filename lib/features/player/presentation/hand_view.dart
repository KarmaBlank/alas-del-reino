import 'dart:math' as math;

import 'package:flutter_scene/scene.dart';
import 'package:vector_math/vector_math.dart' as vm;

import '../../../app/render_layers.dart';
import '../../resources/domain/chop_swing.dart';
import '../../resources/domain/pickup_feedback.dart';
import '../domain/hand_sway.dart';
import '../domain/traveler_body.dart';

/// Las manos a la vista en 1.ª persona (`primera_persona.md` §4): dos
/// antebrazos con manga y puño pegados a la cámara, con lo que llevas en
/// cada mano. Se mueven con fórmulas ([HandSway], [ChopSwing]). Fuera de
/// la 1.ª persona bajan por debajo de la vista (no desaparecen de golpe).
/// Sin reservas de memoria por cuadro.
class HandView {
  HandView(Node parent) {
    final skin = PhysicallyBasedMaterial()
      ..baseColorFactor = vm.Vector4(0.86, 0.66, 0.52, 1)
      ..roughnessFactor = 0.85;
    // Los dedos un poco más oscuros: se lee la mano cerrada (no un bulto).
    final fingers = PhysicallyBasedMaterial()
      ..baseColorFactor = vm.Vector4(0.78, 0.57, 0.44, 1)
      ..roughnessFactor = 0.85;
    final sleeve = PhysicallyBasedMaterial()
      ..baseColorFactor = vm.Vector4(0.16, 0.3, 0.58, 1)
      ..roughnessFactor = 0.9;
    const s = TravelerBody.scale;
    Node part(Geometry g, Material m) => Node(mesh: Mesh(g, m))
      ..shadowCastingMode = ShadowCastingMode.off
      ..layers = RenderLayers.clouds;
    for (var i = 0; i < 2; i++) {
      final arm = Node(name: i == 0 ? 'mano-der' : 'mano-izq')
        ..visible = false
        ..scale = vm.Vector3.all(handScale);
      // Mano cerrada facetada (§4): palma, dedos doblados al frente y el
      // pulgar por el lado de adentro (+X es la izquierda en la mano).
      final thumbSide = i == 0 ? 1.0 : -1.0;
      final fist = Node(name: 'puño')
        ..add(part(CuboidGeometry(vm.Vector3(0.018, 0.02, 0.02) * s), skin))
        ..add(part(CuboidGeometry(vm.Vector3(0.019, 0.011, 0.009) * s),
            fingers)
          ..position = vm.Vector3(0, 0.003 * s, 0.012 * s))
        ..add(part(
            CapsuleGeometry(
                radius: 0.0042 * s,
                height: 0.011 * s,
                radialSegments: 6,
                capRings: 1),
            skin)
          ..position = vm.Vector3(thumbSide * 0.0105 * s, 0.002 * s, 0.006 * s)
          ..rotation = vm.Quaternion.axisAngle(_x, math.pi / 2 - 0.4));
      _fists.add(fist);
      // El antebrazo va del puño (origen) hacia atrás (−Z), hacia el codo.
      arm
        ..add(part(
            CapsuleGeometry(
                radius: 0.0085 * s,
                height: 0.03 * s,
                radialSegments: 8,
                capRings: 2),
            skin)
          ..position = vm.Vector3(0, 0, -0.028 * s)
          ..rotation = vm.Quaternion.axisAngle(_x, math.pi / 2))
        ..add(part(
            CapsuleGeometry(
                radius: 0.0125 * s,
                height: 0.03 * s,
                radialSegments: 8,
                capRings: 2),
            sleeve)
          ..position = vm.Vector3(0, -0.002 * s, -0.065 * s)
          ..rotation = vm.Quaternion.axisAngle(_x, math.pi / 2))
        ..add(fist);
      final item = Node(name: 'objeto');
      arm.add(item);
      _arms.add(arm);
      _items.add(item);
      parent.add(arm);
    }
  }

  /// Tamaño de los brazos de la vista (y de lo que llevan): chicos y
  /// abajo, como en los juegos de 1.ª persona (§4).
  static const handScale = 0.72;

  /// Dónde va la mano que lleva algo, en el espacio de la cámara (x a la
  /// derecha, y arriba, z adelante): abajo a la derecha, en el tercio de
  /// abajo de la vista y medio fuera del borde.
  static const double holdX = 0.085, holdY = -0.092, holdZ = 0.15;

  static final vm.Vector3 _x = vm.Vector3(1, 0, 0),
      _y = vm.Vector3(0, 1, 0),
      _z = vm.Vector3(0, 0, 1);
  final vm.Vector3 _eye = vm.Vector3.zero();

  final List<Node> _arms = [];
  final List<Node> _items = [];
  final List<Node> _fists = [];

  /// Gesto de agarrar (`primera_persona.md` §11): tiempo (−1 sin gesto)
  /// y con qué mano (0 derecha, 1 izquierda).
  double _grabT = -1;
  int _grabHand = 0;

  /// Dónde está la mano que agarra (en el mundo): a dónde vuela lo
  /// recogido. Vale tras [update] con la 1.ª persona a la vista.
  final vm.Vector3 grabAt = vm.Vector3.zero();

  /// Empieza el gesto: agarra con la izquierda si va libre (sin
  /// antorcha), si no con la derecha.
  void grab() {
    _grabT = 0;
    _grabHand = leftItem == null ? 1 : 0;
  }

  /// La mano está a la vista (1.ª persona): [grabAt] vale.
  bool get showing => _shown > 0.5;
  final HandSway sway = HandSway();
  final ChopPose _chop = ChopPose();

  /// Lo que se ve en cada mano (un nodo con su malla, en el espacio de la
  /// mano: el mango a lo largo de −Y como las herramientas de
  /// `ResourceMeshes`). null: la mano no se ve. El combate puede poner el
  /// arma en la derecha (`combate.md`).
  Node? rightItem, leftItem;
  Node? _shownRight, _shownLeft;

  /// Mostrar la mano derecha aunque vaya vacía (al recoger).
  bool rightBare = false;

  /// El golpe va de arriba abajo (el pico, `picar.md` §6) en vez de
  /// horizontal.
  bool overhead = false;

  /// Cuánto se ve (0 escondidas abajo, 1 a la vista): sigue a la 1.ª
  /// persona con fundido.
  double _shown = 0;

  // De trabajo.
  final vm.Vector3 _p = vm.Vector3.zero(),
      _r = vm.Vector3.zero(),
      _u = vm.Vector3.zero(),
      _f = vm.Vector3.zero(),
      _local = vm.Vector3.zero(),
      _pivot = vm.Vector3.zero(),
      _prevF = vm.Vector3.zero();
  final vm.Quaternion _camRot = vm.Quaternion.identity(),
      _q = vm.Quaternion.identity(),
      _q2 = vm.Quaternion.identity(),
      _q3 = vm.Quaternion.identity(),
      // En el espacio de la vista +X es la izquierda (columnas −derecha,
      // arriba, adelante). Las herramientas traen el mango en −Y y el filo
      // en +X. Guardia: mango arriba, filo adelante, la punta hacia
      // adelante. Tajo: mango adelante, filo a la izquierda (hacia donde
      // barre).
      // (Guardia inclinada 0,75 rad: la cabeza no tapa el centro.)
      _guard = vm.Quaternion.axisAngle(_x, 0.75) *
          vm.Quaternion.axisAngle(_y, -math.pi / 2) *
          vm.Quaternion.axisAngle(_x, math.pi),
      _strike = vm.Quaternion.axisAngle(_x, -math.pi / 2),
      // Golpe de arriba abajo: mango adelante y la cabeza (+X) abajo.
      _strikeDown = vm.Quaternion.axisAngle(_x, -math.pi / 2) *
          vm.Quaternion.axisAngle(_y, math.pi / 2),
      // Antorcha: el palo arriba (la llama en +Y), inclinada hacia
      // adelante y hacia afuera; en la izquierda o en la derecha.
      _torchLeft = vm.Quaternion.axisAngle(_z, -0.25) *
          vm.Quaternion.axisAngle(_x, math.pi + 0.6),
      _torchRight = vm.Quaternion.axisAngle(_z, 0.25) *
          vm.Quaternion.axisAngle(_x, math.pi + 0.6);
  final vm.Matrix3 _m3 = vm.Matrix3.zero();
  bool _hasPrev = false;

  /// El punto de la llama de la antorcha de la izquierda (en el mundo),
  /// para su luz. Vale lo de [leftItem] + [flameOffset].
  final vm.Vector3 flameAt = vm.Vector3.zero();
  static const flameOffset = 0.085 * TravelerBody.scale;

  /// Avanza y ubica las manos. [cam]: transformación de la cámara;
  /// [firstPerson] 0–1; [gait] fase del paso del cuerpo; [walk], [run]
  /// 0–1; [swingT] tiempo del tajo (−1 sin tajo) y si pegó.
  void update(
    double dt,
    vm.Matrix4 cam,
    double firstPerson, {
    double gait = 0,
    double walk = 0,
    double run = 0,
    bool grounded = true,
    double swingT = -1,
    bool swingHit = false,
  }) {
    // Cámara: derecha, arriba, adelante (el motor mira por −Z de la
    // matriz de vista; el nodo de la cámara apunta con +Z, como
    // `CampController`).
    _f.setValues(cam[8], cam[9], cam[10]);
    _u.setValues(cam[4], cam[5], cam[6]);
    if (_f.length2 < 1e-12 || _u.length2 < 1e-12) return;
    _f.normalize();
    _u.normalize();
    _f.crossInto(_u, _r);
    _r.normalize();

    // Giro de la vista para la inercia.
    var yawRate = 0.0, pitchRate = 0.0;
    if (_hasPrev && dt > 0) {
      yawRate = _prevF.dot(_r) / dt;
      pitchRate = -_prevF.dot(_u) / dt;
    }
    _prevF.setFrom(_f);
    _hasPrev = true;

    if (_grabT >= 0) {
      _grabT += dt;
      if (_grabT >= GrabGesture.duration) _grabT = -1;
    }
    final grabReach = GrabGesture.reach(_grabT);
    final grabClose = GrabGesture.close(_grabT);

    // Cambio de lo que llevas: baja, cambia y sube.
    if (!identical(rightItem, _shownRight) && !sway.swapping) {
      sway.startSwap();
    }
    final swapNow = sway.step(dt,
        gait: gait,
        walk: walk,
        run: run,
        grounded: grounded,
        yawRate: yawRate,
        pitchRate: pitchRate);
    if (swapNow || (_shown < 0.01 && !identical(rightItem, _shownRight))) {
      _setItem(0, rightItem);
      _shownRight = rightItem;
    }
    if (!identical(leftItem, _shownLeft)) {
      _setItem(1, leftItem);
      _shownLeft = leftItem;
    }

    _shown += ((firstPerson > 0.5 ? 1.0 : 0.0) - _shown) *
        (1 - math.exp(-14 * dt));
    if (_shown < 0.002) {
      for (final a in _arms) {
        if (a.visible) a.visible = false;
      }
      return;
    }
    // Rotación de la cámara (columnas: −derecha, arriba, adelante, como
    // la vista de la antorcha de hoy).
    _m3.setValues(-_r.x, -_r.y, -_r.z, _u.x, _u.y, _u.z, _f.x, _f.y, _f.z);
    _camRot.setFromRotation(_m3);
    final eye = _eye..setValues(cam[12], cam[13], cam[14]);
    final hide = (1 - _shown) * 0.12;

    // Derecha: con el tajo, gira alrededor del hombro.
    final right = _arms[0];
    final grabRight = _grabT >= 0 && _grabHand == 0;
    right.visible = _shownRight != null || rightBare || grabRight;
    if (right.visible) {
      ChopSwing.pose(swingT, swingHit, _chop);
      final active = swingT >= 0;
      final sweep = active ? _chop.sweep : ChopSwing.guard;
      final raise = active ? _chop.raise : 0.0;
      // De arriba abajo: el barrido se vuelve cabeceo (la carga, arriba).
      final pitch = overhead ? (sweep - ChopSwing.guard) * 0.9 : 0.0;
      final yaw = (overhead ? ChopSwing.guard : sweep) * 0.8 + sway.lagYaw;
      // Hombro (en el espacio de la cámara: x derecha, y arriba, z
      // adelante) y la mano a 0,14 u de él, girada por el barrido: en
      // guardia queda en [holdX], [holdY], [holdZ].
      const reach = 0.14;
      _pivot.setValues(
          holdX - math.sin(ChopSwing.guard * 0.8) * reach,
          holdY + 0.04 * raise,
          holdZ - math.cos(ChopSwing.guard * 0.8) * reach);
      final cp = math.cos(pitch);
      _local.setValues(
          _pivot.x + math.sin(yaw) * reach * cp + sway.x,
          _pivot.y +
              math.sin(pitch) * reach +
              sway.y -
              hide -
              0.1 * sway.lower +
              sway.lagPitch * 0.1,
          _pivot.z + math.cos(yaw) * reach * cp);
      if (grabRight) _reachOut(_local, grabReach, 0.02);
      _place(right, eye, _local);
      // Objeto: de la guardia (mango arriba) al tajo (mango adelante,
      // filo hacia la izquierda), girado con el barrido.
      _q.setFrom(_guard);
      _slerp(_q, overhead ? _strikeDown : _strike, raise);
      _q2.setAxisAngle(_y, -yaw);
      if (overhead) {
        _q3.setAxisAngle(_x, -pitch);
        right.rotation = _camRot * _q2 * _q3 * _q;
      } else {
        right.rotation = _camRot * _q2 * _q;
      }
    }

    // Izquierda: la antorcha. Con la derecha libre va abajo a la derecha
    // (donde iría una herramienta); si la derecha lleva algo, abajo a la
    // izquierda, en espejo.
    final left = _arms[1];
    final grabLeft = _grabT >= 0 && _grabHand == 1;
    left.visible = _shownLeft != null || grabLeft;
    if (left.visible) {
      final torchRight = _shownLeft != null && !right.visible;
      final side = torchRight ? 1.0 : -1.0;
      _local.setValues(side * holdX - sway.x * 0.7 - sway.lagYaw * 0.1,
          holdY + sway.y * 0.8 - hide, holdZ);
      // Sin antorcha la izquierda solo sale a agarrar: sube desde abajo.
      if (grabLeft && _shownLeft == null) {
        _local.y -= 0.1 * (1 - grabReach);
      }
      if (grabLeft) _reachOut(_local, grabReach, -0.02);
      _place(left, eye, _local);
      final rot = _camRot * (torchRight ? _torchRight : _torchLeft);
      left.rotation = rot;
      // La llama: el extremo del palo (−Y en la malla), que queda arriba.
      flameAt
        ..setValues(0, -flameOffset * handScale, 0)
        ..applyQuaternion(rot)
        ..add(left.position);
    }
    _fistPose(grabReach, grabClose);
    grabAt.setFrom(_arms[_grabHand].position);
  }

  /// Lleva [local] hacia adelante y abajo, a lo que se agarra ([k] 0..1;
  /// [x] el lado de la mano).
  static void _reachOut(vm.Vector3 local, double k, double x) {
    local
      ..x += (x - local.x) * k
      ..y += (-0.1 - local.y) * k
      ..z += (0.21 - local.z) * k;
  }

  /// Pone [arm] en [eye] + el punto [local] del espacio de la cámara.
  void _place(Node arm, vm.Vector3 eye, vm.Vector3 local) {
    _p
      ..setFrom(eye)
      ..addScaled(_r, local.x)
      ..addScaled(_u, local.y)
      ..addScaled(_f, local.z);
    arm.position = _p;
  }

  /// Puño: abierto (más plano y ancho) al estirarse, cerrado al tomar.
  void _fistPose(double reach, double close) {
    for (var i = 0; i < 2; i++) {
      final mine = _grabT >= 0 && _grabHand == i;
      final open = mine ? reach * (1 - close) : 0.0;
      final shut = mine ? close : 0.0;
      _fists[i].scale = vm.Vector3(1 + 0.25 * open - 0.12 * shut,
          1 - 0.3 * open - 0.08 * shut, 1 + 0.2 * open - 0.15 * shut);
    }
  }

  void _setItem(int hand, Node? item) {
    final slot = _items[hand];
    for (final c in slot.children.toList()) {
      slot.remove(c);
    }
    if (item != null) slot.add(item);
  }

  /// [a] ← slerp(a, b, t), sin reservar.
  static void _slerp(vm.Quaternion a, vm.Quaternion b, double t) {
    if (t <= 0) return;
    var bx = b.x, by = b.y, bz = b.z, bw = b.w;
    var d = a.x * bx + a.y * by + a.z * bz + a.w * bw;
    if (d < 0) {
      d = -d;
      bx = -bx;
      by = -by;
      bz = -bz;
      bw = -bw;
    }
    double ka, kb;
    if (d > 0.9995) {
      ka = 1 - t;
      kb = t;
    } else {
      final th = math.acos(d.clamp(-1.0, 1.0));
      final sn = math.sin(th);
      ka = math.sin((1 - t) * th) / sn;
      kb = math.sin(t * th) / sn;
    }
    a.setValues(a.x * ka + bx * kb, a.y * ka + by * kb, a.z * ka + bz * kb,
        a.w * ka + bw * kb);
    a.normalize();
  }
}
