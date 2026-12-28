import 'dart:math' as math;

import 'package:flutter/foundation.dart' show visibleForTesting;
import 'package:flutter_scene/scene.dart';
import 'package:vector_math/vector_math.dart' as vm;

import '../../../app/render_layers.dart';
import '../../combat/domain/spell_look.dart';
import '../../combat/domain/weapon_pose.dart';
import '../../resources/domain/chop_swing.dart';
import '../../resources/domain/pickup_feedback.dart';
import '../../digging/data/dig_meshes.dart';
import '../../mount/data/mesh_arrays.dart';
import '../../resources/data/resource_meshes.dart';
import '../data/hand_mesh.dart';
import '../domain/hand_sway.dart';
import '../domain/hang_pose.dart';
import '../domain/traveler_body.dart';
import '../domain/view_tuck.dart';

/// Qué hace la mano izquierda de la vista (`combate.md` §17.1).
enum OffHand {
  /// Lo de siempre: la antorcha si está en [HandView.leftItem].
  free,

  /// El escudo ([HandView.leftItem]); sube con [WeaponPose.off].
  shield,

  /// Sobre el pomo del arma de la derecha (el mandoble).
  twoHand,

  /// El arco ([HandView.leftItem]) al centro; la derecha tira la cuerda
  /// con [WeaponPose.off] (la tensión).
  bow,

  /// La mano de hechizos (bastón o varita, §17.4): la palma abierta con
  /// la luz ([HandView.leftItem]) que crece con [WeaponPose.off] (la
  /// carga); con [HandView.barrier], al frente y aplastada (la Barrera).
  spell,
}

/// Las manos a la vista en 1.ª persona (`primera_persona.md` §4): dos
/// antebrazos con manga y puño pegados a la cámara, con lo que llevas en
/// cada mano. Se mueven con fórmulas ([HandSway], [ChopSwing]). Fuera de
/// la 1.ª persona bajan por debajo de la vista (no desaparecen de golpe).
/// Sin reservas de memoria por cuadro.
class HandView {
  HandView(Node parent) {
    final skin = _material(_skinColor, 0.85);
    // Los dedos un poco más oscuros: se lee la mano cerrada (no un bulto).
    final fingers = _material(_fingerColor, 0.85);
    const s = TravelerBody.scale;
    Node part(Geometry g, Material m) => Node(mesh: Mesh(g, m))
      ..shadowCastingMode = ShadowCastingMode.off
      ..layers = RenderLayers.clouds;
    // Las manos con su luz horneada (§18.24): puño con dedos que cierran
    // el agarre, pulgar, brazal de cuero y un antebrazo corto y fino.
    MeshGeometry baked(MeshArrays m) => MeshGeometry.fromArrays(
          positions: m.positions,
          normals: m.normals,
          colors: m.colors,
          indices: m.indices,
          bounds: m.bounds,
          retainCpuData: false,
        );
    final fistGeo = baked(HandMesh.fist(_v3(_skinColor), _v3(_fingerColor)));
    final thumbGeo = baked(HandMesh.thumb(_v3(_skinColor)));
    final armGeo = baked(HandMesh.forearm(
        _v3(_leatherColor), _v3(_strapColor), _v3(_sleeveColor)));
    // La izquierda con la manga larga: con el arco tensado llega del borde
    // de abajo a la izquierda hasta la empuñadura, cerca del centro
    // (§18.26); con lo demás la manga extra queda fuera de cuadro.
    final longArmGeo = baked(HandMesh.forearm(
        _v3(_leatherColor), _v3(_strapColor), _v3(_sleeveColor),
        length: bowSleeve));
    for (var i = 0; i < 2; i++) {
      final arm = Node(name: i == 0 ? 'mano-der' : 'mano-izq')
        ..visible = false
        ..scale = vm.Vector3.all(handScale);
      final thumb = part(thumbGeo, _baked)
        ..position = vm.Vector3(-0.0105 * s, 0.002 * s, 0.006 * s)
        ..scale = vm.Vector3.all(s);
      _thumbs.add(thumb);
      // Los dedos se cierran alrededor del eje Y del brazo, por donde pasa
      // el mango (§18.25): el mango sale por arriba y por abajo del puño.
      final fist = Node(name: 'puño')
        ..rotation = fistTurn(i == 0 ? 1 : -1)
        ..add(part(fistGeo, _baked)..scale = vm.Vector3.all(s))
        ..add(thumb);
      _fists.add(fist);
      arm
        ..add(part(i == 0 ? armGeo : longArmGeo, _baked)
          ..scale = vm.Vector3.all(s))
        ..add(fist);
      final item = Node(name: 'objeto');
      arm.add(item);
      if (i == 1) {
        arm
          ..add(_buildBow(part))
          ..add(_buildOpenHand(part, skin, fingers));
      }
      _arms.add(arm);
      _items.add(item);
      _view.add(arm);
    }
    // Lo de la derecha, más grande y grueso que en la mano del cuerpo
    // (`combate.md` §18.23).
    _items[0].scale = viewItemScale;
    parent.add(_view);
  }

  /// Las manos y lo que llevan cuelgan de acá: la cámara con su propio
  /// campo de visión ([viewFov], `combate.md` §18.23). Sus hijos van en
  /// los ejes de la cámara (x derecha, y arriba, z adelante); el nodo
  /// estira x e y en `tan(fov/2)/tan(viewFov/2)`, así se proyectan como
  /// con [viewFov] sea cual sea el campo de visión del mundo, sin
  /// acercarse al plano cercano.
  final Node _view = Node(name: 'vista-manos');

  /// El largo del brazo izquierdo (malla): con el arco alzado llega del
  /// borde de abajo a la izquierda hasta la empuñadura (§18.26).
  static const bowSleeve = 0.4;
  final vm.Vector3 _viewStretch = vm.Vector3.all(1);
  double _stretch = 1, _tuck = 1;

  /// Las tomas verticales (`trailer.md` §6.2.1) la corren hacia el centro,
  /// en partes de [holdZ]: en 9:16 la herramienta quedaba fuera del cuadro.
  static double shotShift = 0;

  /// Cuánto está encogida la vista hacia los ojos (1: nada), §18.27.
  double get tuck => _tuck;

  /// Las puntas del arco en la vista (para [tuckAway]).
  final List<vm.Vector3> _bowTips = [vm.Vector3.zero(), vm.Vector3.zero()];

  /// Puntos de lo que lleva cada mano (en la malla, antes de
  /// [TravelerBody.scale]): a lo largo del mango hasta más allá de la
  /// punta del mandoble y los dos lados de una cabeza (§18.27). Si sobran
  /// en algo corto, solo se encoge un poco antes: en pantalla no cambia
  /// nada.
  static final List<vm.Vector3> _itemSamples = [
    for (final (x, y) in const [
      (0.0, 0.03),
      (0.0, -0.05),
      (0.0, -0.11),
      (0.0, -0.17),
      (0.035, -0.1),
      (-0.035, -0.1),
    ])
      vm.Vector3(x, y, 0)..scale(TravelerBody.scale),
  ];
  final List<vm.Vector3> _tuckPoints = [];

  /// Encoge la vista hacia los ojos lo justo para que nada de las manos
  /// quede dentro de algo sólido ([solid]: suelo, paredes, piedras), §18.27.
  /// En pantalla se ve igual (cada punto sigue en su rayo); solo queda más
  /// cerca que el mundo. Se llama después de [update]. Devuelve el factor.
  double tuckAway(bool Function(vm.Vector3 p) solid,
      {double Function(vm.Vector3 p)? ground}) {
    _tuck = 1;
    if (_shown < 0.002) return 1;
    final pts = _tuckPoints..clear();
    final m = vm.Matrix4.zero();
    void add(vm.Vector3 local) {
      // De la vista (sin encoger) al mundo.
      final c = vm.Vector3(local.x * _stretch, local.y * _stretch, local.z)
        ..applyQuaternion(_camRot)
        ..add(_eye);
      pts.add(c);
    }

    for (var i = 0; i < 2; i++) {
      final arm = _arms[i];
      if (!arm.visible) continue;
      add(arm.position);
      final item = _items[i];
      if (item.visible && item.children.isNotEmpty) {
        m
          ..setFrom(arm.localTransform)
          ..multiply(item.localTransform);
        for (final q in _itemSamples) {
          add(m.transformed3(q));
        }
      }
    }
    if (_bowRig.visible) {
      for (final t in _bowTips) {
        add(t);
      }
    }
    if (pts.isEmpty) return 1;
    _tuck = ViewTuck.solve(_eye, pts, solid, ground: ground);
    if (_tuck < 1) {
      _viewStretch.setValues(_stretch * _tuck, _stretch * _tuck, _tuck);
      _view.mutateLocalTransform(_setView);
    }
    return _tuck;
  }
  late final void Function(vm.Matrix4) _setView = _poseView;

  void _poseView(vm.Matrix4 m) =>
      m.setFromTranslationRotationScale(_eye, _camRot, _viewStretch);

  /// El campo de visión propio de las manos y las armas (vertical): con
  /// el del mundo en 100° todo se achicaba y se estiraba (§18.23).
  static const viewFov = 65 * math.pi / 180;

  /// Cuánto se estiran x e y de la vista con el campo de visión [fovY]
  /// del mundo para verse como con [viewFov].
  static double viewStretch(double fovY) =>
      math.tan(fovY / 2) / math.tan(viewFov / 2);

  // ── La mano de hechizos abierta (§17.4) ──
  // Palma plana hacia arriba (+Y), cuatro dedos hacia adelante (+Z) un
  // poco abiertos y curvados, y el pulgar afuera: se lee como una mano que
  // sostiene la luz, no como un puño.
  final Node _openHand = Node(name: 'mano-abierta')..visible = false;

  Node _buildOpenHand(
      Node Function(Geometry, Material) part, Material skin, Material fingers) {
    const s = TravelerBody.scale;
    _openHand.add(part(CuboidGeometry(vm.Vector3(0.02, 0.006, 0.02) * s), skin));
    for (var k = 0; k < 4; k++) {
      final x = (-0.0072 + k * 0.0048) * s;
      final len = (k == 0 || k == 3 ? 0.012 : 0.015) * s;
      _openHand.add(part(
          CapsuleGeometry(
              radius: 0.0021 * s, height: len, radialSegments: 5, capRings: 1),
          k.isEven ? skin : fingers)
        ..position = vm.Vector3(x * 1.1, 0.0018 * s, 0.01 * s + len / 2)
        // Acostados hacia adelante, apenas curvados hacia arriba y en
        // abanico.
        ..rotation = vm.Quaternion.axisAngle(_y, (k - 1.5) * 0.12) *
            vm.Quaternion.axisAngle(_x, math.pi / 2 - 0.25));
    }
    _openHand.add(part(
        CapsuleGeometry(
            radius: 0.0025 * s, height: 0.01 * s, radialSegments: 5, capRings: 1),
        skin)
      ..position = vm.Vector3(0.0125 * s, 0.001 * s, 0.002 * s)
      ..rotation = vm.Quaternion.axisAngle(_y, 0.7) *
          vm.Quaternion.axisAngle(_x, math.pi / 2 - 0.2));
    return _openHand;
  }

  // ── El arco de la vista (§17.3, §18.18) ──
  // Lo arma la mano y no la malla fija: una duela recurva de 5 tramos por
  // brazo (madera clara y puntas oscuras) que se dobla con la tensión, el
  // agarre forrado, la cuerda de las puntas a la mano derecha y la flecha
  // encordada desde que tomas el arco. Ejes del arco = ejes de la cámara
  // (x derecha, y arriba, z adelante); el agarre en el puño izquierdo.
  final Node _bowRig = Node(name: 'arco-vista')..visible = false;
  final List<Node> _bowLimbs = [], _bowString = [];
  late final Node _arrow, _bowGrip;

  /// Tramos de cada brazo del arco (y puntos: uno más).
  static const bowSegments = 5;

  /// Radio de cada tramo, del agarre a la punta (× [TravelerBody.scale] ×
  /// [handScale] ≈ ×1,75 en el mundo: ~14 px en el agarre a 0,4 u del
  /// ojo con 50°, ~6 en la punta).
  static const _limbRadius = [0.0042, 0.0037, 0.0032, 0.0026, 0.002];

  Node _buildBow(Node Function(Geometry, Material) part) {
    const s = TravelerBody.scale;
    // Colores en lineal (lo que espera el motor; en sRGB salían lavados).
    // Sin luz del mundo (§18.24): colores claros que se leen.
    final wood = _material(vm.Vector4(0.66, 0.4, 0.17, 1), 0.6);
    final horn = _material(vm.Vector4(0.3, 0.17, 0.08, 1), 0.5);
    final grip = _material(vm.Vector4(0.36, 0.2, 0.1, 1), 0.9);
    final string = _material(vm.Vector4(0.92, 0.88, 0.74, 1), 0.9);
    final shaft = _material(vm.Vector4(0.86, 0.68, 0.42, 1), 0.8);
    final tip = _material(vm.Vector4(0.72, 0.74, 0.78, 1), 0.45);
    final feather = _material(vm.Vector4(0.85, 0.12, 0.06, 1), 0.9);
    final featherB = _material(vm.Vector4(0.95, 0.93, 0.88, 1), 0.9);
    Node seg(double r0, double r1, Material m) {
      final n = Node(name: 'tramo')
        ..add(part(
            CylinderGeometry(
                bottomRadius: r0 * s,
                topRadius: r1 * s,
                height: 1,
                radialSegments: 6),
            m));
      _bowRig.add(n);
      return n;
    }
    // El agarre forrado (cuero oscuro) a lo largo del eje del arco.
    _bowGrip = seg(0.0036, 0.0036, grip);
    for (var side = 0; side < 2; side++) {
      for (var k = 0; k < bowSegments; k++) {
        final r0 = _limbRadius[k],
            r1 = k + 1 < bowSegments ? _limbRadius[k + 1] : _limbRadius[k] * 0.8;
        // La última, la punta recurva, oscura (2 tonos).
        _bowLimbs.add(seg(r0, r1, k == bowSegments - 1 ? horn : wood));
      }
    }
    // Cuerda de ~1,5 px a 0,4 u (cruda, no blanca).
    for (var k = 0; k < 2; k++) {
      _bowString.add(seg(0.0006, 0.0006, string));
    }
    // Gruesa y clara, con plumas roja y blanca (§18.24).
    _arrow = seg(0.0026, 0.0026, shaft);
    // La punta y las plumas, en el espacio de la flecha (y de −0,5 a 0,5
    // a lo largo; las escala [_segment] con el largo, así que el alto va
    // dividido por él): punta de ~0,02 u en rombo y plumas de ~0,05 u.
    const headLen = 0.04, featherLen = 0.1;
    _arrow
      ..add(part(CuboidGeometry(vm.Vector3(0.009, headLen, 0.009) * s), tip)
        ..position = vm.Vector3(0, 0.5 - headLen * s / 2, 0)
        ..rotation = vm.Quaternion.axisAngle(_y, math.pi / 4))
      ..add(part(
          CuboidGeometry(vm.Vector3(0.0008, featherLen, 0.012) * s), feather)
        ..position = vm.Vector3(0, -0.5 + featherLen * s / 2 + 0.03, 0))
      ..add(part(
          CuboidGeometry(vm.Vector3(0.012, featherLen, 0.0008) * s), featherB)
        ..position = vm.Vector3(0, -0.5 + featherLen * s / 2 + 0.03, 0));
    return _bowRig;
  }

  /// Pone el tramo [n] (un cilindro de alto 1 a lo largo de Y) de [a] a [b].
  static void _segment(Node n, vm.Vector3 a, vm.Vector3 b) {
    final dx = b.x - a.x, dy = b.y - a.y, dz = b.z - a.z;
    final len = math.sqrt(dx * dx + dy * dy + dz * dz);
    if (len < 1e-6) {
      n.visible = false;
      return;
    }
    n.visible = true;
    final ux = dx / len, uy = dy / len, uz = dz / len;
    // De +Y a la dirección: eje Y×u, w = 1 + u·Y.
    final q = vm.Quaternion(uz, 0, -ux, 1 + uy);
    if (q.length2 < 1e-9) q.setValues(1, 0, 0, 0);
    q.normalize();
    n
      ..position = vm.Vector3((a.x + b.x) / 2, (a.y + b.y) / 2, (a.z + b.z) / 2)
      ..rotation = q
      ..scale = vm.Vector3(1, len, 1);
  }

  // ── El arco en la vista (`combate.md` §18.9, §18.21, §18.23) ──────────
  // Todo en los ejes de la cámara (x derecha, y arriba, z adelante), en u,
  // sin vaivén. Campo de visión vertical de 50° (con otro, [bowForFov]).
  // - **En reposo** (§18.21, aprobado): en la izquierda, abajo a la
  //   izquierda y casi vertical, de perfil (dos palas curvas, la
  //   empuñadura y la cuerda recta), sin flecha; la derecha fuera de
  //   cuadro.
  // - **Tensado** (§18.23, como la referencia del dueño): el arco grande,
  //   **casi acostado**, cruza la parte de abajo de la pantalla (la pala
  //   de arriba hacia la derecha); la izquierda en la empuñadura, abajo
  //   y apenas a la izquierda de la mira; la flecha sale de la derecha,
  //   abajo al centro y cerca de la cámara, y apunta derecho a la mira;
  //   la cuerda en V de las dos puntas a esa mano.
  // El arco es una pieza rígida (más la curva de las palas): se pasa de
  // un marco al otro con [raise] (0 reposo, 1 alzado).

  /// Inclinación del arco en el marco con que se arma (el del reposo
  /// aprobado): la punta de arriba hacia la izquierda.
  static const bowCant = 12 * math.pi / 180;

  /// Cuánto gira el arco sobre su eje para verse de perfil en reposo.
  static const bowTwist = 75 * math.pi / 180;

  /// El puño en reposo (el aprobado, §18.21).
  ///
  /// §18.25: a la izquierda (~27 % del ancho), lejos de la mira.
  static final bowRestFist = vm.Vector3(-0.29, -0.12, 0.58);

  /// Inclinación del arco tensado desde la vertical: casi acostado, la
  /// pala de arriba hacia la derecha (sube ~7° hacia la derecha).
  static const bowDrawCant = 83 * math.pi / 180;

  /// La empuñadura tensando: abajo y apenas a la izquierda de la mira.
  // §18.26: más lejos (en la vista a 65° queda a z ≈ 0,38) y apenas bajo
  // la mira: el arco entra en ~60 % del ancho y la flecha llega justo
  // debajo de la mira.
  static final bowFist = vm.Vector3(-0.012, -0.045, 0.52);

  /// Dónde descansa la flecha: arriba del puño. La flecha pasa por acá.
  static final vm.Vector3 _rest = bowFist + vm.Vector3(0.008, 0.016, 0);

  /// La derecha a tope: abajo al centro, cerca de la cámara, justo
  /// detrás de la flecha (que va derecho a la mira).
  // §18.26: la mano abajo al centro, en la línea que va del descanso a
  // la mira (la flecha se ve paralela a la vista, hacia la mira).
  static final bowAnchor = vm.Vector3(-0.0025, -0.105, 0.3);

  /// La parte del tensado en que la derecha trae la flecha y la encaja en
  /// la cuerda (el resto es tirar).
  static const bowNockPart = 0.15;

  /// Hasta dónde apunta la flecha: la mira, a esta distancia (u).
  static const bowAimDistance = 8.0;

  /// La derecha sin flecha en la cuerda: abajo a la derecha, fuera de
  /// cuadro.
  static final bowIdleHand = vm.Vector3(0.07, -0.16, 0.22);

  /// Medio arco (u, del puño a la punta).
  static const bowHalfView = 0.15;

  /// Media empuñadura (u): de ahí salen las palas.
  static const bowGripHalf = 0.018;

  /// La curva de las palas hacia la cuerda (u, en la punta), en reposo y
  /// cuánto más a tope; y la recurva de las puntas (hacia afuera), que se
  /// abre la mitad a tope.
  static const bowBend = 0.045, bowFlex = 0.03, bowRecurve = 0.02;

  /// Largo de la flecha en la vista (u): a tope asoma ~0,08 u delante
  /// del arco.
  static final arrowLength = bowAnchor.distanceTo(_rest) + 0.08;

  /// La línea de la flecha (derecho adelante) y dónde la encaja la
  /// derecha, apenas detrás del arco.
  static final vm.Vector3 _arrowDir = (_rest - bowAnchor)..normalize();
  static final vm.Vector3 _pullStart = _rest - _arrowDir * 0.03;

  /// La pose de reposo: cuánto más se inclina a la izquierda (rad).
  // §18.25: la punta de arriba apenas hacia la derecha (−22° deshace los
  // 12° de [bowCant] y deja ~10° hacia la derecha).
  static const bowLowRoll = -22 * math.pi / 180;

  /// Hacia atrás del arco en el marco de armado (el de §18.21).
  static final vm.Vector3 _bowBack =
      vm.Vector3(0.01378, 0.02192, -0.3)..normalize();

  /// El eje del arco en el marco de armado.
  static final vm.Vector3 _bowUp = () {
    final u = vm.Vector3(-math.sin(bowCant), math.cos(bowCant), 0);
    return (u - _bowBack * u.dot(_bowBack))..normalize();
  }();

  /// Hacia dónde se curvan las palas (y queda la cuerda) en el marco de
  /// armado.
  static final vm.Vector3 _bowCurve = () {
    final right = _bowBack.cross(_bowUp)..normalize();
    return (_bowBack * math.cos(bowTwist) - right * math.sin(bowTwist))
      ..normalize();
  }();

  /// El eje del arco tensado (en la cámara).
  static final vm.Vector3 bowDrawUp =
      vm.Vector3(math.sin(bowDrawCant), math.cos(bowDrawCant), 0);

  /// Giros del marco de armado al reposo y al tensado: en reposo, el
  /// aprobado (10° más a la izquierda); tensado, el eje a [bowDrawUp] y
  /// la curva hacia la cámara (la cuerda hacia la derecha que tira).
  static final vm.Quaternion _restTurn = vm.Quaternion.axisAngle(_z, bowLowRoll);
  static final vm.Quaternion _drawTurn = () {
    final from = vm.Matrix3.columns(
        _bowUp, _bowCurve, _bowUp.cross(_bowCurve)..normalize());
    final c = vm.Vector3(0, 0, -1);
    final to = vm.Matrix3.columns(
        bowDrawUp, c, bowDrawUp.cross(c)..normalize());
    return vm.Quaternion.fromRotation(to * from.transposed())..normalize();
  }();

  /// Una pala del arco ([side] 1 arriba, −1 abajo) con la tensión [d]:
  /// [bowSegments] + 1 puntos de la empuñadura a la punta, en el marco de
  /// armado y desde su puño.
  static List<vm.Vector3> _limb(double side, double d) {
    final bend = bowBend + bowFlex * d, recurve = bowRecurve * (1 - 0.5 * d);
    final tipY = bowHalfView * (1 - 0.05 * d);
    return [
      for (var k = 0; k <= bowSegments; k++)
        () {
          final u = k / bowSegments;
          final r = ((u - 0.72) / 0.28).clamp(0.0, 1.0);
          return _bowUp * (side * (bowGripHalf + (tipY - bowGripHalf) * u)) +
              _bowCurve * (bend * u * u - recurve * r * r);
        }(),
    ];
  }

  /// Dónde va cada cosa del arco con la tensión [d] (0–1), el tirón de
  /// soltar [release] (1 → 0), si quedan flechas ([loaded]) y cuánto
  /// está alzado ([raise], 0 en reposo – 1 alzado; por omisión alzado si
  /// tensa o acaba de soltar):
  /// - en reposo la cuerda va **recta** y no hay flecha; la derecha,
  ///   fuera de cuadro;
  /// - al tensar, el primer [bowNockPart] la derecha trae la flecha a la
  ///   cuerda; luego la tira hasta [bowAnchor] (rápido al principio, lento
  ///   al final) y las palas se doblan;
  /// - al soltar la mano sigue atrás y baja; la cuerda vuelve y vibra.
  static BowLayout bowLayout(double d,
      {double release = 0, bool loaded = true, double? raise}) {
    d = d.clamp(0.0, 1.0);
    release = d > 0 ? 0.0 : release.clamp(0.0, 1.0);
    raise = (raise ?? (d > 0 || release > 0 ? 1.0 : 0.0)).clamp(0.0, 1.0);
    final pull = loaded && d > bowNockPart
        ? (d - bowNockPart) / (1 - bowNockPart)
        : 0.0;
    double ease(double k) => k * k * (3 - 2 * k);
    // El marco de ahora: del reposo al tensado.
    final e = ease(raise);
    final at = bowRestFist + (bowFist - bowRestFist) * e;
    final turn = vm.Quaternion.copy(_restTurn);
    _slerp(turn, _drawTurn, e);
    vm.Vector3 frame(vm.Vector3 local) => local.clone()
      ..applyQuaternion(turn)
      ..add(at);
    // Un punto puesto en la cámara para el arco tensado, movido con él.
    final back = _drawTurn.conjugated();
    vm.Vector3 drawn(vm.Vector3 p) => frame((p - bowFist)..applyQuaternion(back));
    final up = [for (final p in _limb(1, pull)) frame(p)],
        down = [for (final p in _limb(-1, pull)) frame(p)];
    final restNock = (up.last + down.last)..scale(0.5);
    var hand = bowIdleHand.clone();
    var onString = false;
    if (release > 0) {
      // El primer 25 %: de la mejilla a [bowFollow]; luego baja.
      final t = 1 - release;
      hand = t < 0.25
          ? drawn(bowAnchor + (bowFollow - bowAnchor) * ease(t / 0.25))
          : drawn(bowFollow) +
              (bowIdleHand - drawn(bowFollow)) * ease((t - 0.25) / 0.75);
    } else if (loaded && d > 0) {
      if (d < bowNockPart) {
        // Trae la flecha desde abajo hasta la cuerda.
        hand = bowIdleHand +
            (drawn(_pullStart) - bowIdleHand) * ease(d / bowNockPart);
      } else {
        // Tira por la línea de la flecha: siempre pasa por la empuñadura.
        final k = 1 - (1 - pull) * (1 - pull);
        hand = drawn(_pullStart + (bowAnchor - _pullStart) * k);
        onString = true;
      }
    }
    // La flecha se ve desde que la mano llega cerca de la cuerda.
    final withArrow = loaded && d > bowNockPart * 0.5 && release <= 0;
    // La cuerda suelta vibra un instante (3 vaivenes que se apagan).
    final shake = 0.006 * release * math.sin(release * math.pi * 6);
    final nock = onString
        ? hand.clone()
        : (restNock + (vm.Vector3(0, 0, -1)..applyQuaternion(turn)) * shake);
    final dir = _arrowDir.clone()..applyQuaternion(turn * back);
    return BowLayout(
      fist: at.clone(),
      hand: hand,
      limbUp: up,
      limbDown: down,
      nock: nock,
      arrowTail: withArrow ? hand.clone() : null,
      arrowTip: withArrow ? hand + dir * arrowLength : null,
    );
  }

  /// Dónde queda la derecha justo después de soltar: un poco atrás, abajo
  /// y afuera de [bowAnchor], siguiendo el tiro.
  static final bowFollow = bowAnchor + vm.Vector3(0.02, -0.02, -0.01);

  /// Hacia dónde va cada codo con el arco alzado (ejes de la cámara): el
  /// izquierdo entra por abajo a la **izquierda** y el derecho baja por
  /// abajo al centro, atrás.
  static final vm.Vector3 bowLeftElbow = vm.Vector3(-0.35, -0.8, -0.5)
    ..normalize();
  static final vm.Vector3 bowRightElbow = vm.Vector3(0.3, -0.6, -0.75)
    ..normalize();
  static final vm.Quaternion _bowLeftArm = _fromYZ(bowDrawUp, -bowLeftElbow);
  static final vm.Quaternion _bowRightArm =
      _fromYZ(vm.Vector3(0, 1, 0), -bowRightElbow);

  /// El campo de visión con el que se diseñó la vista del arco (50°).
  static const designFov = 50 * math.pi / 180;

  /// La vista del arco con otro campo de visión [fovY] (`combate.md`
  /// §18.9): cada punto se acerca a la cámara en `tan(25°)/tan(fov/2)`
  /// sin moverse de lado, así se proyecta igual que con 50°. Lo que
  /// quedaría más cerca que [minDepth] (el plano cercano corta) se aleja
  /// sobre su mismo rayo.
  static BowLayout bowForFov(BowLayout l, double fovY) {
    final c = math.tan(designFov / 2) / math.tan(fovY / 2);
    vm.Vector3 f(vm.Vector3 p) {
      final q = vm.Vector3(p.x, p.y, p.z * c);
      if (q.z < minDepth) q.scale(minDepth / q.z);
      return q;
    }

    return BowLayout(
      fist: f(l.fist),
      hand: f(l.hand),
      limbUp: [for (final p in l.limbUp) f(p)],
      limbDown: [for (final p in l.limbDown) f(p)],
      nock: f(l.nock),
      arrowTail: l.arrowTail == null ? null : f(l.arrowTail!),
      arrowTip: l.arrowTip == null ? null : f(l.arrowTip!),
    );
  }

  /// Nada de la vista del arco más cerca que esto (u): el plano cercano
  /// de la cámara es 0,1 y la manga sale hacia atrás desde el puño.
  static const minDepth = 0.16;

  /// Arma el arco de [l] en los ejes del arco (los de la cámara, desde el
  /// puño y a la escala del brazo).
  void _poseBow(BowLayout l) {
    vm.Vector3 rig(vm.Vector3 p) => (p - l.fist)..scale(1 / handScale);
    for (var k = 0; k < bowSegments; k++) {
      _segment(_bowLimbs[k], rig(l.limbUp[k]), rig(l.limbUp[k + 1]));
      _segment(_bowLimbs[bowSegments + k], rig(l.limbDown[k]),
          rig(l.limbDown[k + 1]));
    }
    _segment(_bowGrip, rig(l.limbDown.first), rig(l.limbUp.first));
    _segment(_bowString[0], rig(l.tipUp), rig(l.nock));
    _segment(_bowString[1], rig(l.tipDown), rig(l.nock));
    if (l.arrowTail case final tail?) {
      _segment(_arrow, rig(tail), rig(l.arrowTip!));
    } else {
      _arrow.visible = false;
    }
  }

  /// La escala de lo que lleva la derecha en la vista (ejes del objeto:
  /// x el ancho del filo, y el largo, z el grosor): más grande y más
  /// grueso que en el cuerpo, para que se lea contra el pasto (§18.23).
  static final vm.Vector3 viewItemScale = vm.Vector3(1.4, 1.1, 1.6);

  /// Cuánto se acorta o alarga en la vista (por el nombre del nodo de
  /// vista): el mandoble y la lanza, para que la punta no pase por el
  /// círculo de la mira (§18.25); las herramientas, para que la cabeza
  /// quede bajo la mitad de la vista (§18.29).
  static const viewFit = {
    'vista-mandoble': 0.75,
    'vista-lanza': 0.8,
    // Las herramientas, a la orilla y con la cabeza bajo la mitad de la
    // vista (§18.29; antes se alargaban hasta la mira, §18.26).
    'vista-azada': 1.1,
    'pico-vista': 0.9,
  };

  /// Dónde va cada cosa de la derecha sin vaivén, con la pose del arma
  /// [w] (ejes de la cámara): el puño, el giro del antebrazo (con la
  /// manga en su cono, §18.7) y el del objeto dentro del puño.
  /// Con [tool], la guardia de las herramientas de trabajo (§18.29).
  static ({vm.Vector3 at, vm.Quaternion arm, vm.Quaternion item}) rightPlace(
      WeaponPose w,
      {bool tool = false}) {
    final arm = weaponArm(w, tool: tool);
    final fixed = sleeveFix(arm) * arm;
    return (
      at: vm.Vector3(holdX + w.x * depth, holdY + w.y * depth,
          holdZ + w.z * depth),
      arm: fixed,
      item: fixed.conjugated() * arm * (tool ? _toolInFist : _itemInFist),
    );
  }

  /// Cuánto más lejos de la cámara va todo (posición y tamaño juntos: en
  /// pantalla se ve igual). Así la manga sale por el borde antes de
  /// llegar al plano cercano de la cámara (0,1 u), que la cortaba.
  static const depth = 1.35;

  /// Tamaño de los brazos de la vista (y de lo que llevan): chicos y
  /// abajo, como en los juegos de 1.ª persona (§4).
  static const handScale = 0.72 * depth;

  /// Largo de la manga (en el espacio del brazo, × [TravelerBody.scale]):
  /// llega fuera de la pantalla con cualquier campo de visión (≤ 116°).
  static const sleeveLength = 0.26;

  /// Dónde va la mano que lleva algo, en el espacio de la cámara (x a la
  /// derecha, y arriba, z adelante): abajo a la derecha, en el tercio de
  /// abajo de la vista y medio fuera del borde.
  /// Encuadre del reposo (§18.25): el puño al ~80 % del ancho y ~95 % del
  /// alto (casi en la esquina de abajo a la derecha) con la vista a 65°.
  static const double holdX = 0.151 * depth,
      holdY = -0.127 * depth,
      holdZ = 0.222 * depth;

  // Los colores van en **lineal** (lo que espera el motor): escritos en
  // sRGB, al sol la piel salía casi blanca (§4, «mano blanca»; lo mismo
  // que la tierra arada, `granja.md`). × 0,8 porque la luz al sol aclara.
  // Sin luz del mundo (§18.24) van enteros: la ganancia [viewGain] los
  // pone como una cara al sol.
  static final vm.Vector4 _skinColor = _linear(0xd9a27e, 1),
      _fingerColor = _linear(0xc48a66, 1),
      _sleeveColor = _linear(0x6a8fcc, 1),
      _cuffColor = _linear(0x4a6aa0, 1),
      _leatherColor = _linear(0x9a6638, 1),
      _strapColor = _linear(0xe0bc84, 1);

  static vm.Vector3 _v3(vm.Vector4 c) => vm.Vector3(c.x, c.y, c.z);

  /// Cuánto más claro va lo de la vista que su color (sin luz): ~ una
  /// cara de frente al sol del mundo (5,8 × coseno / π, exposición
  /// 0,72), así la vista se ve como el mundo de día pero nunca a
  /// contraluz ni a la sombra (§18.24).
  static const viewGain = 1.0;

  /// Lo de la vista con la luz horneada en el color de cada vértice: las
  /// manos y lo que llevan (sus mallas ya traen caras claras y oscuras).
  final UnlitMaterial _baked = UnlitMaterial()..vertexColorWeight = 1;

  /// Hacia dónde está la luz clave de la vista (ejes de la cámara):
  /// arriba, a la izquierda y del lado de la cámara (§18.26).
  static final vm.Vector3 keyLight = vm.Vector3(-0.45, 0.75, -0.5)
    ..normalize();

  /// La malla de lo que se lleva, por el nombre del nodo de vista (para
  /// hornearle la luz; null si no se conoce y queda con sus colores).
  static MeshArrays? bakeSource(String name) => switch (name) {
        'hacha-vista' => ResourceMeshes.axe(),
        'antorcha-vista' => ResourceMeshes.torch(),
        'escudo-vista' => ResourceMeshes.shield(),
        'pico-vista' => DigMeshes.pick(),
        _ when name.startsWith('vista-') =>
          ResourceMeshes.held(name.substring(6)),
        _ => null,
      };

  /// Las mallas que ya pasaron a [_baked] (lo que llevan las manos lo
  /// arma otro y viene con su luz del mundo).
  final Set<Node> _adopted = {};

  /// Pasa [n] y sus hijos a la luz propia de la vista: cada parte con
  /// material iluminado se dibuja con [_baked] (sus colores por vértice).
  void _adopt(Node n, int hand) {
    if (!_adopted.add(n)) return;
    final mesh = n.mesh;
    // Con su malla conocida: la luz clave horneada desde arriba a la
    // izquierda, con un lado en sombra (§18.26).
    final src = bakeSource(n.name);
    if (src != null) {
      final q = hand == 0
          ? (() {
              final r = rightPlace(WeaponPose.rest,
                  tool: toolViews.contains(n.name));
              return r.arm * r.item;
            })()
          : (() {
              final r = shieldPlace(0, 0);
              return r.arm * r.item;
            })();
      final local = vm.Vector3.copy(keyLight)..applyQuaternion(q.conjugated());
      final m = HandMesh.relit(src, local);
      n.mesh = Mesh(
        MeshGeometry.fromArrays(
          positions: m.positions,
          normals: m.normals,
          colors: m.colors,
          indices: m.indices,
          bounds: m.bounds,
          retainCpuData: false,
        ),
        _baked,
      );
    } else if (mesh != null &&
        mesh.primitives.any((p) => p.material is PhysicallyBasedMaterial)) {
      n.mesh = Mesh.primitives(primitives: [
        for (final p in mesh.primitives)
          MeshPrimitive(
              p.geometry,
              p.material is PhysicallyBasedMaterial ? _baked : p.material),
      ]);
    }
    for (final c in n.children) {
      _adopt(c, hand);
    }
  }

  /// Un color sRGB #rrggbb pasado a lineal, por [tone].
  static vm.Vector4 _linear(int hex, double tone) {
    double c(int shift) =>
        math.pow(((hex >> shift) & 0xff) / 255, 2.2).toDouble() * tone;
    return vm.Vector4(c(16), c(8), c(0), 1);
  }

  /// Los colores de la piel y la manga (lineales), para los tests.
  @visibleForTesting
  static List<vm.Vector4> get armColors =>
      [_skinColor, _fingerColor, _sleeveColor, _cuffColor];
  final List<(UnlitMaterial, vm.Vector4)> _materials = [];

  /// Un color liso de la vista, sin luz del mundo (§18.24). [rough] queda
  /// por compatibilidad de las llamadas.
  UnlitMaterial _material(vm.Vector4 color, double rough) {
    final m = UnlitMaterial()
      ..vertexColorWeight = 0
      ..baseColorFactor = vm.Vector4.copy(color);
    _materials.add((m, color));
    return m;
  }

  /// Cuánta luz del mundo reciben los brazos (0–1): la pone el campamento
  /// con la hora (de noche, a la sombra de la noche); nunca más claros que
  /// el entorno (§4).
  double light = 1;

  /// Con el arco: si quedan flechas (`combate.md` §18.18). Con flechas la
  /// derecha lleva una encordada desde que tomas el arco.
  bool bowLoaded = true;
  double _shownLight = -1;

  static final vm.Vector3 _x = vm.Vector3(1, 0, 0),
      _y = vm.Vector3(0, 1, 0),
      _z = vm.Vector3(0, 0, 1);
  final vm.Vector3 _eye = vm.Vector3.zero();

  final List<Node> _arms = [];
  final List<Node> _items = [];
  final List<Node> _fists = [];
  final List<Node> _thumbs = [];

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

  /// La pose del arma (`combate.md` §4.6): la pone el combate cada cuadro
  /// con espada, lanza, maza o arco en la mano; sin tajo de herramienta
  /// manda ella (desplazamiento y giro sobre la guardia).
  WeaponPose weapon = WeaponPose.rest;

  /// La mano izquierda (§17.1).
  OffHand offHand = OffHand.free;

  /// La Barrera está arriba (§17.4, con [OffHand.spell]).
  bool barrier = false;
  double _barrierUp = 0;

  /// Cuánto está arriba el escudo (suavizado, 0–1).
  double _shieldUp = 0;

  /// Los hilos (`santuarios_y_mazmorras.md` §3): [clothHeld] con las dos
  /// manos en alto sosteniendo la tela de luz; [threadPull] (mundo,
  /// unitario) la izquierda estirada hacia donde tira el gancho. [bodyFwd]
  /// es hacia dónde va el cuerpo: las manos van con él, no con la vista.
  bool clothHeld = false;
  vm.Vector3? threadPull;

  /// Lo que agarra la izquierda (mundo): el puño va justo ahí, no solo
  /// hacia allá (la espadilla, `balsa_y_viento.md` §4).
  vm.Vector3? gripAt;
  final vm.Vector3 _gripPos = vm.Vector3.zero();
  bool _gripping = false;
  final vm.Vector3 bodyFwd = vm.Vector3(0, 0, 1);
  double _clothK = 0, _pullK = 0;
  final vm.Vector3 _pullDir = vm.Vector3(0, 0, 1);

  /// Dónde está el puño [hand] (0 derecha, 1 izquierda) en el mundo; vale
  /// tras [update] con la 1.ª persona a la vista.
  vm.Vector3 fistAt(int hand) =>
      _arms[hand].globalTransform.getTranslation();

  /// Las manos de los hilos, encima de la pose de siempre.
  void _threadHands(double dt, double hide) {
    double to(double now, bool on) =>
        now + ((on ? 1.0 : 0.0) - now) * (1 - math.exp(-11 * dt));
    _clothK = to(_clothK, clothHeld);
    final pull = threadPull;
    _pullK = to(_pullK, pull != null);
    if (pull != null) {
      _pullDir.setFrom(pull);
      _gripping = gripAt != null;
    }
    if (gripAt case final g?) _gripPos.setFrom(g);
    // Una dirección del mundo en los ejes de la vista.
    vm.Vector3 view(vm.Vector3 w) =>
        vm.Vector3(w.dot(_r), w.dot(_u), w.dot(_f));
    void pose(int i, vm.Vector3 at, vm.Vector3 fore, double k) {
      final arm = _arms[i];
      final low = at.clone()..y = -0.3 * depth;
      final from = arm.visible ? arm.position.clone() : low;
      final turn = _fromYZ(vm.Vector3(i == 0 ? -0.4 : 0.4, 0.3, -0.9), fore);
      final was = arm.visible ? arm.rotation.clone() : turn;
      arm
        ..visible = true
        ..position = from + (at - from) * k
        ..rotation = _slerpish(was, turn, k);
    }

    if (_pullK > 0.004) {
      final k = _pullK * _pullK * (3 - 2 * _pullK);
      final d = view(_pullDir);
      if (_gripping) {
        final at = view(_gripPos - _eye);
        // Las manos se dibujan con su propio campo de visión ([viewFov]):
        // se deshace para que el puño caiga sobre lo del mundo.
        at
          ..x /= _stretch
          ..y /= _stretch;
        // Del hombro (abajo a la izquierda del ojo) al puño.
        final shoulder = view(_eye.normalized() * -0.12)..x -= 0.12;
        pose(1, at * 1.12, at - shoulder, k);
      }
      // Casi al frente, inclinada hacia el ancla: siempre a la vista.
      final reach = vm.Vector3(d.x * 0.5 - 0.35, d.y * 0.5 - 0.28,
          math.max(0.55, d.z))
        ..normalize();
      if (!_gripping) {
        pose(1, reach * (0.27 * depth)..y -= hide,
          vm.Vector3(d.x + 0.35, d.y + 0.45, math.max(0.4, d.z)), k);
      }
    }
    if (_clothK > 0.004) {
      final k = _clothK * _clothK * (3 - 2 * _clothK);
      final up = _eye.normalized();
      final fwd = bodyFwd - up * bodyFwd.dot(up);
      if (fwd.length2 < 1e-6) return;
      fwd.normalize();
      final side = up.cross(fwd);
      for (var i = 0; i < 2; i++) {
        final s = i == 0 ? 1.0 : -1.0;
        final sag = 0.004 * math.sin(_spellT * 3 + i * 1.3);
        final at = fwd * 0.27 + up * (0.15 + sag) + side * (0.215 * s);
        // El antebrazo sube hacia la tela, un poco hacia adentro.
        final fore = up * 0.9 + fwd * 0.55 - side * (0.05 * s);
        pose(i, view(at) * depth, view(fore), k);
      }
    }
  }

  static vm.Quaternion _slerpish(vm.Quaternion a, vm.Quaternion b, double t) {
    final s = a.x * b.x + a.y * b.y + a.z * b.z + a.w * b.w < 0 ? -1.0 : 1.0;
    return vm.Quaternion(
      a.x + (b.x * s - a.x) * t,
      a.y + (b.y * s - a.y) * t,
      a.z + (b.z * s - a.z) * t,
      a.w + (b.w * s - a.w) * t,
    )..normalize();
  }

  /// Mostrar la mano derecha aunque vaya vacía (al recoger).
  bool rightBare = false;

  /// El golpe va de arriba abajo (el pico, `picar.md` §6) en vez de
  /// horizontal.
  bool overhead = false;

  /// Cuánto se inclina lo que cuelga del asa al echar el agua (rad,
  /// `HangPose.tilt`; `combate.md` §18.28).
  double hangTilt = 0;

  /// La derecha lleva algo colgado del asa (el balde): nivelado con el
  /// mundo, no fijo en el puño.
  bool get _hangs => _hanging(_shownRight);

  static bool _hanging(Node? item) {
    final n = item?.name;
    return n != null && n.startsWith('vista-') && HangPose.hangs(n.substring(6));
  }

  /// El antebrazo con el balde: el puño de lado (el asa cruza de
  /// derecha a izquierda por los dedos), con la manga en su cono.
  static final vm.Quaternion _carryArm = (() {
    final a = _fromYZ(vm.Vector3(-0.9, 0.2, 0.35), -_toElbow);
    return sleeveFix(a) * a;
  })();

  /// Cuánto sube, entra y se aleja el puño con el balde (u, ejes de la
  /// cámara): con la guardia de siempre el balde quedaba fuera de cuadro,
  /// debajo del puño, y tan cerca que tapaba media vista.
  static const carryLift = 0.11 * depth,
      carryIn = 0.03 * depth,
      carryOut = 0.09 * depth;

  /// Cuánto se adelanta el puño al echar, con la inclinación a tope.
  static const pourReach = 0.05 * depth;

  /// Cuánto se ve (0 escondidas abajo, 1 a la vista): sigue a la 1.ª
  /// persona con fundido.
  double _shown = 0;

  // De trabajo.
  final vm.Vector3 _r = vm.Vector3.zero(),
      _u = vm.Vector3.zero(),
      _f = vm.Vector3.zero(),
      _local = vm.Vector3.zero(),
      _pivot = vm.Vector3.zero(),
      _prevF = vm.Vector3.zero();
  final vm.Quaternion _camRot = vm.Quaternion.identity(),
      _q = vm.Quaternion.identity(),
      _q2 = vm.Quaternion.identity(),
      _q3 = vm.Quaternion.identity(),
      _q4 = vm.Quaternion.identity();

  // Poses, en el espacio de la vista: x a la DERECHA de la pantalla, y
  // arriba, z adelante (el eje X del nodo de la cámara de flutter_scene es
  // la derecha). La malla del brazo tiene el antebrazo en −Z desde el puño;
  // las herramientas, el mango en −Y desde la mano (la cabeza en −Y) y el
  // filo en +X.

  /// Del puño hacia el codo en guardia: atrás, abajo y a la derecha (sale
  /// por la esquina de abajo a la derecha, en diagonal). Más de lado que
  /// hacia atrás: la manga cruza el borde de la pantalla antes del plano
  /// cercano de la cámara.
  static final vm.Vector3 _toElbow = vm.Vector3(0.35, -0.55, -0.75);

  /// Hacia dónde apunta la cabeza de la herramienta en guardia: arriba,
  /// adelante y apenas hacia adentro (como en Minecraft/Skyrim).
  ///
  /// §18.25: inclinada ~35° hacia el centro y la punta algo adelante; la
  /// punta o la cabeza queda al ~62 % del ancho, a la altura de la mira,
  /// fuera del círculo de la mira.
  static final vm.Vector3 _headUp = vm.Vector3(-0.38, 0.8, 0.45);

  /// El brazo en guardia (mano derecha).
  static final vm.Quaternion _armGuard =
      _fromYZ(_headUp, -_toElbow);

  /// La herramienta en guardia: cabeza arriba y el filo hacia adentro,
  /// de perfil a la cámara (se lee qué es).
  static final vm.Quaternion _itemGuard =
      // El filo al frente y a la izquierda (§18.25): la hoja muestra su
      // cara plana casi de frente y la cabeza de las herramientas se ve
      // de tres cuartos.
      _fromXY(vm.Vector3(-0.85, -0.35, 0.25), -_headUp);

  /// La herramienta dentro del puño (fija respecto del brazo).
  static final vm.Quaternion _itemInFist = _armGuard.conjugated() * _itemGuard;

  /// Tajo: mango adelante, filo hacia la izquierda (hacia donde barre).
  static final vm.Quaternion _armStrike =
      _fromXY(vm.Vector3(-1, 0, 0), vm.Vector3(0, 0, -1)) *
          _itemInFist.conjugated();

  /// De arriba abajo: mango adelante y la cabeza (+X) hacia abajo.
  static final vm.Quaternion _armStrikeDown =
      _fromXY(vm.Vector3(0, -1, 0), vm.Vector3(0, 0, -1)) *
          _itemInFist.conjugated();

  // Las herramientas de trabajo (§18.29): su propia guardia, más a la
  // orilla de la vista que la de las armas. El mango casi derecho (~25°
  // hacia adentro, apenas adelante) y el filo del hacha o la punta del
  // pico al frente, girado ~25° hacia adentro para que se lea la silueta.
  // Las armas siguen con [_armGuard]: sus tajos están medidos desde ella.

  /// Hacia dónde apunta la cabeza de la herramienta en guardia.
  static final vm.Vector3 _toolHeadUp = vm.Vector3(-0.3, 0.92, 0.18);

  /// Hacia dónde mira el filo en guardia: al frente y un poco adentro.
  static final vm.Vector3 _toolEdge = vm.Vector3(-0.45, 0, 0.9);

  static final vm.Quaternion _toolArmGuard = _fromYZ(_toolHeadUp, -_toElbow);
  static final vm.Quaternion _toolInFist = _toolArmGuard.conjugated() *
      _fromXY(_toolEdge, -_toolHeadUp);

  /// Los golpes de la herramienta: la misma herramienta en el mundo que
  /// con [_armStrike] y [_armStrikeDown] (el golpe no cambia).
  static final vm.Quaternion _toolStrike =
      _fromXY(vm.Vector3(-1, 0, 0), vm.Vector3(0, 0, -1)) *
          _toolInFist.conjugated();
  static final vm.Quaternion _toolStrikeDown =
      _fromXY(vm.Vector3(0, -1, 0), vm.Vector3(0, 0, -1)) *
          _toolInFist.conjugated();
  static final vm.Quaternion _toolGuardBase =
      vm.Quaternion.axisAngle(_y, -ChopSwing.guard * 0.8) * _toolArmGuard;

  /// Los nodos de vista de las herramientas de trabajo (§18.29).
  static const toolViews = {
    'hacha-vista',
    'pico-vista',
    'martillo-vista',
    'vista-azada',
    'vista-regadera',
  };

  /// La derecha lleva una herramienta de trabajo (no un arma).
  bool get _tool => toolViews.contains(_shownRight?.name);

  /// Las poses de guardia de las herramientas, para los tests: (brazo,
  /// herramienta en el puño).
  @visibleForTesting
  static (vm.Quaternion, vm.Quaternion) get toolGuard =>
      (_toolArmGuard, _toolInFist);

  /// La antorcha dentro del puño: el palo arriba (la llama en −Y de la
  /// malla), inclinada hacia adelante y apenas hacia afuera.
  static final vm.Quaternion _torchInFist = _armGuard.conjugated() *
      _fromXY(vm.Vector3(1, 0, 0), -vm.Vector3(0.12, 0.85, 0.5));

  /// La base ortonormal con [y] y [z] (z manda) como rotación.
  static vm.Quaternion _fromYZ(vm.Vector3 y, vm.Vector3 z) {
    final zz = z.normalized();
    final yy = (y - zz * y.dot(zz))..normalize();
    final xx = yy.cross(zz)..normalize();
    return vm.Quaternion.fromRotation(vm.Matrix3.columns(xx, yy, zz))
      ..normalize();
  }

  /// La base ortonormal con [x] e [y] (y manda) como rotación.
  static vm.Quaternion _fromXY(vm.Vector3 x, vm.Vector3 y) {
    final yy = y.normalized();
    final xx = (x - yy * x.dot(yy))..normalize();
    final zz = xx.cross(yy)..normalize();
    return vm.Quaternion.fromRotation(vm.Matrix3.columns(xx, yy, zz))
      ..normalize();
  }

  /// La guardia antes del giro del barrido en reposo (el barrido la
  /// devuelve a [_armGuard]).
  static final vm.Quaternion _guardBase =
      vm.Quaternion.axisAngle(_y, -ChopSwing.guard * 0.8) * _armGuard;

  /// El pulgar del lado de adentro: [side] 1 con la pose de la derecha,
  /// −1 en espejo.
  void _thumbInside(int hand, double side) {
    final t = _thumbs[hand];
    final x = -side * 0.0105 * TravelerBody.scale;
    if (t.position.x != x) {
      t.position = vm.Vector3(x, t.position.y, t.position.z);
      // El pulgar cruza hacia el centro del puño: del otro lado, girado.
      t.rotation = side > 0
          ? vm.Quaternion.identity()
          : vm.Quaternion.axisAngle(_z, math.pi);
    }
  }

  /// Las poses de guardia, para los tests: (brazo, herramienta en el puño,
  /// antorcha en el puño).
  @visibleForTesting
  static (vm.Quaternion, vm.Quaternion, vm.Quaternion) get guardPoses =>
      (_armGuard, _itemInFist, _torchInFist);

  /// Las poses del tajo y del golpe de arriba abajo (brazo), para tests.
  @visibleForTesting
  static (vm.Quaternion, vm.Quaternion) get strikePoses =>
      (_armStrike, _armStrikeDown);

  /// El brazo derecho con la pose del arma [w] (sin el giro de la vista):
  /// de la guardia al tajo según [WeaponPose.extend] y luego girado
  /// (giro + a la izquierda, cabeceo + abajo, alabeo + a la izquierda).
  static vm.Quaternion weaponArm(WeaponPose w, {bool tool = false}) {
    final q = vm.Quaternion.copy(tool ? _toolArmGuard : _armGuard);
    _slerp(q, tool ? _toolStrike : _armStrike, w.extend.clamp(0.0, 1.0));
    return vm.Quaternion.axisAngle(_y, -w.yaw) *
        vm.Quaternion.axisAngle(_x, w.pitch) *
        vm.Quaternion.axisAngle(_z, w.roll) *
        q;
  }

  /// El brazo derecho en el golpe de trabajo (sin la manga corregida):
  /// de la guardia al golpe según [raise], girado por el barrido [yaw] y,
  /// de arriba abajo, cabeceado por [pitch].
  static vm.Quaternion swingArm(double raise, double pitch, double yaw,
      {bool overhead = false, bool tool = false}) {
    final q = vm.Quaternion.copy(tool ? _toolGuardBase : _guardBase);
    _slerp(
        q,
        overhead
            ? (tool ? _toolStrikeDown : _armStrikeDown)
            : (tool ? _toolStrike : _armStrike),
        raise);
    final turn = vm.Quaternion.axisAngle(_y, yaw);
    return overhead
        ? turn * vm.Quaternion.axisAngle(_x, -pitch) * q
        : turn * q;
  }

  /// El filo del hacha en su malla (`ResourceMeshes.axe`), de arriba a
  /// abajo de la cabeza.
  static final vm.Vector3 _filoTop = vm.Vector3(0.035, -0.053, 0),
      _filoBottom = vm.Vector3(0.03, -0.092, 0);

  /// El cabeceo y el giro del golpe con la pose [p]: de lado o, con
  /// [overhead], de arriba abajo.
  static (double, double) _chopTurn(ChopPose p, bool overhead) => overhead
      ? ((p.sweep - ChopSwing.guard) * 0.9, ChopSwing.guard * 0.8)
      : (0, p.sweep * 0.8);

  /// El puño derecho en el golpe, sin vaivén (ejes de la cámara).
  static vm.Vector3 _chopFist(ChopPose p, bool overhead) {
    const reach = 0.14 * depth, g = ChopSwing.guard * 0.8;
    final (pitch, yaw) = _chopTurn(p, overhead);
    final cp = math.cos(pitch);
    return vm.Vector3(
        holdX + (math.sin(yaw) * cp - math.sin(g)) * reach,
        holdY + 0.04 * p.raise + math.sin(pitch) * reach,
        holdZ + (math.cos(yaw) * cp - math.cos(g)) * reach);
  }

  /// Dónde está el filo del hacha que se ve con la pose [p] (ejes de la
  /// cámara: derecha, arriba, adelante; `recursos.md` §5.18). [shift]: lo
  /// que se guía la mano hacia el blanco; [stretch]: [viewStretch]. La
  /// misma cuenta que dibuja [update]: con esto pega el tajo.
  static (vm.Vector3, vm.Vector3) axeEdge(ChopPose p,
      {vm.Vector3? shift, double stretch = 1, bool overhead = false}) {
    final fist = _chopFist(p, overhead);
    final (pitch, yaw) = _chopTurn(p, overhead);
    if (shift != null) fist.addScaled(shift, p.raise);
    final q =
        swingArm(p.raise, pitch, yaw, overhead: overhead, tool: true) *
            _toolInFist;
    vm.Vector3 at(vm.Vector3 v) {
      final e = vm.Vector3(v.x * viewItemScale.x, v.y * viewItemScale.y,
          v.z * viewItemScale.z)
        ..scale(TravelerBody.scale * handScale)
        ..applyQuaternion(q)
        ..add(fist);
      return vm.Vector3(e.x * stretch, e.y * stretch, e.z);
    }

    return (at(_filoTop), at(_filoBottom));
  }

  /// El filo dibujado ahora, leído de los nodos (en el mundo), para medir.
  (vm.Vector3, vm.Vector3)? axeEdgeWorld() {
    if (_shown < 0.5 || _shownRight?.name != 'hacha-vista') return null;
    final g = _shownRight!.globalTransform;
    return (g.transformed3(_filoTop.clone()),
        g.transformed3(_filoBottom.clone()));
  }

  /// La herramienta de trabajo dentro del puño (para tests).
  @visibleForTesting
  static vm.Quaternion get toolInFist => _toolInFist;

  /// Largo visible de la hoja en la vista (u, ejes de la cámara).
  // La espada de la vista (0,113 de malla × 1,8 × handScale × 1,1, §18.26).
  static const viewBlade = 0.16 * depth;

  /// La hoja que se ve ahora en el mundo (`combate.md` §18.16): del puño
  /// a la punta ([viewBlade] por el −Y del arma de la derecha). null si
  /// la mano no está a la vista (3.ª persona, montado).
  /// La punta de la flecha montada en el arco de la vista, en el mundo
  /// (`combate.md` §18.17): de ahí sale la que vuela. null si no se ve.
  vm.Vector3? arrowTipWorld() {
    if (_shown < 0.5 || !_bowRig.visible || !_arrow.visible) return null;
    return _arrow.globalTransform.transformed3(vm.Vector3(0, 0.5, 0));
  }

  (vm.Vector3, vm.Vector3)? bladeWorld() {
    if (_shown < 0.5 || !_arms[0].visible || !_items[0].visible) return null;
    final g = _items[0].globalTransform;
    final grip = g.getTranslation();
    final dir = vm.Vector3(-g[4], -g[5], -g[6]);
    if (dir.length2 < 1e-12) return null;
    dir.normalize();
    return (grip, grip + dir * viewBlade);
  }

  /// La boca del balde colgado en la vista (mundo) y su radio (u), para
  /// el chorro (`water.md` §12.12); null si no cuelga nada a la vista.
  ({vm.Vector3 at, double r})? hangMouthWorld() {
    if (_shown < 0.5 || !_hangs || !_arms[0].visible) return null;
    final slot = _items[0];
    if (slot.children.isEmpty) return null;
    final g = slot.children.first.globalTransform;
    final at = g.transformed3(vm.Vector3(0, -ResourceMeshes.bucketRim, 0));
    final rim = g.transformed3(vm.Vector3(0.02, -ResourceMeshes.bucketRim, 0));
    return (at: at, r: rim.distanceTo(at));
  }

  /// La hoja como se ve con la pose [w] (§18.8): las direcciones desde el
  /// ojo (ejes de la cámara: x derecha, y arriba, z adelante) de la mano
  /// y de la punta. La mano sigue la guardia más la pose (sin vaivén).
  /// Para el cuerpo en 3.ª persona (`combate.md` §17.9): cuánto se movió
  /// la mano desde su guardia y hacia dónde va la hoja (ejes de la
  /// cámara, sin normalizar la mano).
  // La vista adelanta la mano en los tajos (§18.24) para que la hoja
  // cruce la pantalla; el cuerpo no tiene ese brazo: al frente, a lo más
  // [bodyReachZ].
  static const bodyReachZ = 0.2;

  /// Lo más que se aparta la mano del cuerpo a los lados o en alto.
  static const bodyReach = 0.1;

  static (vm.Vector3, vm.Vector3) bladeForBody(WeaponPose w) => (
        vm.Vector3(w.x.clamp(-bodyReach, bodyReach) * depth,
            w.y.clamp(-bodyReach, bodyReach) * depth,
            math.min(w.z, bodyReachZ) * depth),
        vm.Vector3(0, -1, 0)..applyQuaternion(weaponArm(w) * _itemInFist),
      );

  static (vm.Vector3, vm.Vector3) bladeInView(WeaponPose w) {
    final (hand, tip) = bladeInEye(w, viewBlade);
    return (hand..normalize(), tip..normalize());
  }

  /// La hoja de verdad (`golpes_reales.md` §3.1): el puño y la punta de un
  /// arma de [length] u, en u desde el ojo (ejes de la cámara).
  static (vm.Vector3, vm.Vector3) bladeInEye(WeaponPose w, double length) {
    final hand = vm.Vector3(
      holdX + w.x * depth,
      holdY + w.y * depth,
      holdZ + w.z * depth,
    );
    final dir = vm.Vector3(0, -1, 0)
      ..applyQuaternion(weaponArm(w) * _itemInFist);
    return (hand, hand + dir * length);
  }

  /// Cuánto le falta al codo (la manga, −Z del brazo) para quedar en su
  /// cono (§18.7): a la derecha (x ≥ 0,2), abajo (y ≤ −0,25) y sin ir
  /// hacia adelante (z ≤ 0,2). ≥ 0: dentro; así la manga sale por abajo a
  /// la derecha y nunca cruza la vista ni el plano cercano.
  static double sleeveMargin(vm.Vector3 e) =>
      math.min(e.x - 0.2, math.min(-0.25 - e.y, 0.2 - e.z));

  static final vm.Vector3 _elbow = vm.Vector3.zero(), _cone = vm.Vector3.zero();

  /// El giro mínimo que lleva el codo de [arm] a su cono (identidad si ya
  /// está). Se aplica al antebrazo (con la manga) y el arma recibe el
  /// inverso en el puño: la muñeca se dobla y la punta y el barrido del
  /// golpe no cambian.
  static vm.Quaternion sleeveFix(vm.Quaternion arm) {
    _elbow
      ..setValues(0, 0, -1)
      ..applyQuaternion(arm);
    if (sleeveMargin(_elbow) >= 0) return vm.Quaternion.identity();
    // El punto del cono más cercano: recortar y normalizar converge.
    _cone.setFrom(_elbow);
    for (var i = 0; i < 32 && sleeveMargin(_cone) < 0; i++) {
      _cone
        ..x = math.max(_cone.x, 0.2 + 0.01)
        ..y = math.min(_cone.y, -0.25 - 0.01)
        ..z = math.min(_cone.z, 0.2 - 0.01)
        ..normalize();
    }
    // Medio ángulo (eje e×c, w = 1 + e·c): exacto también en giros chicos
    // (`Quaternion.fromTwoVectors` toma < 2° como cero).
    final c = _elbow.cross(_cone);
    return vm.Quaternion(c.x, c.y, c.z, 1 + _elbow.dot(_cone))..normalize();
  }

  /// La herramienta dentro del puño, para medir la punta en los tests.
  @visibleForTesting
  static vm.Quaternion get itemInFist => _itemInFist;

  /// [q] en espejo (izquierda ↔ derecha de la vista).
  static void _mirror(vm.Quaternion q) =>
      q.setValues(q.x, -q.y, -q.z, q.w);

  final vm.Matrix3 _m3 = vm.Matrix3.zero();
  bool _hasPrev = false;
  double _prevRadius = 0;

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
    bool sliding = false,
    double swingT = -1,
    bool swingHit = false,
    double swingHitAt = ChopSwing.impactAt,
    vm.Vector3? chopShift,
    double fovY = designFov,
  }) {
    // Cámara: derecha, arriba, adelante (el motor mira por −Z de la
    // matriz de vista; el nodo de la cámara apunta con +Z, como
    // `CampController`).
    _f.setValues(cam[8], cam[9], cam[10]);
    _u.setValues(cam[4], cam[5], cam[6]);
    if (_f.length2 < 1e-12 || _u.length2 < 1e-12) return;
    _f.normalize();
    _u.normalize();
    // La derecha de la pantalla: el eje X del nodo de la cámara
    // (arriba × adelante en flutter_scene). Antes se usaba adelante ×
    // arriba, que es la izquierda: la mano salía del lado contrario.
    _u.crossInto(_f, _r);
    _r.normalize();

    // Giro de la vista para la inercia.
    var yawRate = 0.0, pitchRate = 0.0;
    if (_hasPrev && dt > 0) {
      // Girar a la derecha: positivo (la mano se queda a la izquierda).
      yawRate = -_prevF.dot(_r) / dt;
      pitchRate = -_prevF.dot(_u) / dt;
    }
    // Subir o caer (u/s): el planeta está centrado en el origen, así que
    // es cuánto cambió la distancia del ojo al centro.
    final radius = math.sqrt(
        cam[12] * cam[12] + cam[13] * cam[13] + cam[14] * cam[14]);
    final climb =
        _hasPrev && dt > 0 ? (radius - _prevRadius) / dt : 0.0;
    _prevRadius = radius;
    _prevF.setFrom(_f);
    _hasPrev = true;

    _spellT += dt;
    if (_castT >= 0) {
      _castT += dt;
      if (_castT >= SpellLook.flashTime) _castT = -1;
    }
    if (_grabT >= 0) {
      _grabT += dt;
      if (_grabT >= GrabGesture.duration) _grabT = -1;
    }
    final grabReach = GrabGesture.reach(_grabT);
    final grabClose = GrabGesture.close(_grabT);

    // Cambio de lo que llevas: baja, cambia y sube.
    if (!identical(rightItem, _shownRight) && !sway.swapping) {
      // El balde vacío y lleno son el mismo: cambia sin bajar la mano,
      // así se ve inclinarse al echar (§18.28).
      if (_hanging(rightItem) && _hanging(_shownRight)) {
        _setItem(0, rightItem);
        _shownRight = rightItem;
      } else {
        sway.startSwap();
      }
    }
    final swapNow = sway.step(dt,
        gait: gait,
        walk: walk,
        run: run,
        grounded: grounded,
        sliding: sliding,
        yawRate: yawRate,
        pitchRate: pitchRate,
        climb: climb);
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
    // Rotación de la cámara (columnas: derecha, arriba, adelante).
    _m3.setValues(_r.x, _r.y, _r.z, _u.x, _u.y, _u.z, _f.x, _f.y, _f.z);
    _camRot.setFromRotation(_m3);
    final eye = _eye..setValues(cam[12], cam[13], cam[14]);
    if (shotShift != 0) {
      // En el tajo, más: que el golpe no salga por el borde.
      final chop = swingT < 0
          ? 0.0
          : math.sin(math.pi * math.min(1, swingT / ChopSwing.duration));
      eye.addScaled(_r, -(shotShift + 0.3 * chop) * holdZ);
    }
    final k = _stretch = viewStretch(fovY);
    // Se posa a tamaño completo; [tuckAway] la encoge después (§18.27).
    _tuck = 1;
    _viewStretch.setValues(k, k, 1);
    _view.mutateLocalTransform(_setView);
    final hide = (1 - _shown) * 0.12 * depth;
    if (light != _shownLight) {
      _shownLight = light;
      final k = light.clamp(0.0, 1.0);
      final g = k * viewGain;
      for (final (m, c) in _materials) {
        m.baseColorFactor.setValues(c.x * g, c.y * g, c.z * g, 1);
      }
      _baked.baseColorFactor.setValues(g, g, g, 1);
    }

    // Derecha: con el tajo, gira alrededor del hombro.
    final right = _arms[0];
    final grabRight = _grabT >= 0 && _grabHand == 0;
    right.visible = _shownRight != null || rightBare || grabRight;
    if (right.visible) {
      ChopSwing.pose(swingT, swingHit, _chop, hitAt: swingHitAt);
      final active = swingT >= 0;
      final sweep = active ? _chop.sweep : ChopSwing.guard;
      final raise = active ? _chop.raise : 0.0;
      // De arriba abajo: el barrido se vuelve cabeceo (la carga, arriba).
      final pitch = overhead ? (sweep - ChopSwing.guard) * 0.9 : 0.0;
      // En el tajo guiado (§5.18) el vaivén se apaga: el filo va adonde
      // dice [axeEdge].
      final calm = active && chopShift != null ? 1 - raise : 1.0;
      final yaw =
          (overhead ? ChopSwing.guard : sweep) * 0.8 + sway.lagYaw * calm;
      // Hombro (en el espacio de la cámara: x derecha, y arriba, z
      // adelante) y la mano a 0,14 u de él, girada por el barrido: en
      // guardia queda en [holdX], [holdY], [holdZ].
      const reach = 0.14 * depth;
      _pivot.setValues(
          holdX - math.sin(ChopSwing.guard * 0.8) * reach,
          holdY + 0.04 * raise,
          holdZ - math.cos(ChopSwing.guard * 0.8) * reach);
      final cp = math.cos(pitch);
      _local.setValues(
          _pivot.x + math.sin(yaw) * reach * cp + sway.x * depth * calm,
          _pivot.y +
              math.sin(pitch) * reach +
              sway.y * depth * calm -
              hide -
              0.1 * depth * sway.lower * calm +
              sway.lagPitch * 0.1 * depth * calm,
          _pivot.z + math.cos(yaw) * reach * cp + sway.z * depth * calm);
      if (active && chopShift != null) _local.addScaled(chopShift, raise);
      // Con un arma (sin tajo de herramienta) la mano sigue la pose del
      // combate: se suma a la guardia (`combate.md` §4.6).
      final w = weapon;
      if (!active) {
        _local
          ..x += w.x * depth
          ..y += w.y * depth
          ..z += w.z * depth;
        // Bloqueando con escudo, la espada baja detrás de él (§18.24).
        if (offHand == OffHand.shield) {
          _local.y -= shieldSwordDrop * _shieldUp;
        }
        // El balde, más arriba para que se vea; al echar, adelante.
        if (_hangs) _local.add(carryShift(hangTilt));
      }
      if (grabRight) _reachOut(_local, grabReach, 0.02 * depth);
      _place(right, eye, _local);
      // Brazo: de la guardia (antebrazo en diagonal hacia la esquina,
      // cabeza arriba) al tajo (mango adelante, filo hacia la izquierda),
      // girado con el barrido. La herramienta va fija en el puño.
      final tool = _tool;
      final inFist = tool ? _toolInFist : _itemInFist;
      _items[0].rotation = inFist;
      _thumbInside(0, 1);
      if (!active) {
        // Guardia o pose del arma (en reposo es la misma guardia).
        _q2.setAxisAngle(_y, sway.lagYaw);
        _q3.setAxisAngle(_z, sway.roll);
        // La manga en su cono (§18.7): el antebrazo se corrige y el
        // arma, con el inverso en el puño, sigue apuntando igual.
        final arm = weaponArm(w, tool: tool);
        final fixed = sleeveFix(arm) * arm;
        right.rotation = _q3 * _q2 * fixed;
        _items[0].rotation = fixed.conjugated() * arm * inFist;
        if (_hangs) _hang(right, eye);
      } else {
        // El golpe de la herramienta, también con la manga en su cono
        // (§18.32): sin esto, el martillo y el pico alzados llevaban el
        // codo arriba y la manga tapaba media vista.
        final arm = swingArm(raise, pitch, yaw, overhead: overhead, tool: tool);
        final fixed = sleeveFix(arm) * arm;
        right.rotation = fixed;
        _items[0].rotation = fixed.conjugated() * arm * inFist;
      }
    }

    // Izquierda: la antorcha. Con la derecha libre va abajo a la derecha
    // (donde iría una herramienta); si la derecha lleva algo, abajo a la
    // izquierda, en espejo. Con escudo o a dos manos, §17.
    final left = _arms[1];
    final grabLeft = _grabT >= 0 && _grabHand == 1;
    final up = (offHand == OffHand.shield ? weapon.off : 0.0).clamp(0.0, 1.0);
    _shieldUp += (up - _shieldUp) * (1 - math.exp(-22 * dt));
    _barrierUp += ((barrier ? 1.0 : 0.0) - _barrierUp) * (1 - math.exp(-18 * dt));
    final casting = offHand == OffHand.spell && _shownLeft != null && !grabLeft;
    final bowing = offHand == OffHand.bow && _shownLeft != null && !grabLeft;
    // Con el arco se ve el armado de la mano y no la malla fija.
    _bowRig.visible = bowing;
    // La derecha tira cerca de la cámara: más chica, no tapa el arco.
    if (bowing != _smallFist) {
      _smallFist = bowing;
      _fists[0].scale = vm.Vector3.all(bowing ? bowFistScale : 1);
    }
    _items[1].visible = !bowing;
    if (casting) {
      left.visible = true;
      _spell(left, eye, hide);
    } else if (offHand == OffHand.bow && _shownLeft != null && !grabLeft) {
      left.visible = true;
      right.visible = true;
      _bow(dt, left, right, eye, hide);
    } else if (offHand == OffHand.twoHand && right.visible && !grabLeft) {
      left.visible = true;
      _twoHands(left, right);
    } else if (offHand == OffHand.shield && _shownLeft != null && !grabLeft) {
      left.visible = true;
      _shield(left, eye, hide);
    } else {
      left.visible = _shownLeft != null || grabLeft;
    }
    if (left.visible &&
        !casting &&
        !(offHand == OffHand.bow && _shownLeft != null && !grabLeft) &&
        !(offHand == OffHand.twoHand && right.visible && !grabLeft) &&
        !(offHand == OffHand.shield && _shownLeft != null && !grabLeft)) {
      final torchRight = _shownLeft != null && !right.visible;
      final side = torchRight ? 1.0 : -1.0;
      _local.setValues(
          side * holdX - (sway.x * 0.7 + sway.lagYaw * 0.1) * depth,
          holdY + (sway.y * 0.8 + sway.lagPitch * 0.1) * depth - hide,
          holdZ + sway.z * depth);
      // Sin antorcha la izquierda solo sale a agarrar: sube desde abajo.
      if (grabLeft && _shownLeft == null) {
        _local.y -= 0.1 * depth * (1 - grabReach);
      }
      if (grabLeft) _reachOut(_local, grabReach, -0.02 * depth);
      _place(left, eye, _local);
      // La pose de guardia de la derecha; a la izquierda, en espejo (brazo
      // y antorcha).
      _q4.setFrom(_armGuard);
      _q.setFrom(_torchInFist);
      if (!torchRight) {
        _mirror(_q4);
        _mirror(_q);
      }
      left.rotation = _q4;
      _items[1].rotation = _q;
      _thumbInside(1, side);
      // La llama: el extremo del palo (−Y en la malla), que queda arriba.
      // (En el mundo: pasa por el nodo de la vista.)
      flameAt.setValues(0, -flameOffset, 0);
      _items[1].globalTransform.transform3(flameAt);
    }
    _threadHands(dt, hide);
    _fistPose(grabReach, grabClose);
    // La izquierda que lanza va abierta (la palma con la luz); los dedos
    // se abren más al cargar y al sostener la Barrera.
    _fists[1].visible = !casting;
    _openHand.visible = casting;
    if (casting) {
      final o = math.max(weapon.off.clamp(0.0, 1.0), _barrierUp);
      _openHand.scale = vm.Vector3(1 + 0.18 * o, 1, 1 + 0.08 * o);
    }
    grabAt.setValues(0, 0, 0);
    _arms[_grabHand].globalTransform.transform3(grabAt);
  }

  /// La mano de hechizos (§17.4): abajo a la izquierda con una luz
  /// chica; al cargar sube al frente y la luz crece y titila; con la
  /// Barrera, al centro y la luz se aplasta en un escudo de frente.
  void _spell(Node left, vm.Vector3 eye, double hide) {
    final c = weapon.off.clamp(0.0, 1.0);
    final b = _barrierUp;
    final k = math.max(c * 0.7, b);
    _local.setValues(
        -holdX * 0.95 +
            holdX * 0.75 * k -
            (sway.x * 0.7 + sway.lagYaw * 0.1) * depth,
        holdY +
            (0.01 + 0.035 * c + 0.05 * b) * depth +
            (sway.y * 0.8 + sway.lagPitch * 0.1) * depth -
            hide,
        holdZ + (0.01 + 0.03 * k + sway.z) * depth);
    _place(left, eye, _local);
    _q4.setFrom(_armGuard);
    _mirror(_q4);
    left.rotation = _q4;
    // La luz va en los ejes de la cámara (para aplastarla de frente),
    // delante de la palma.
    _items[1].rotation = _q4.conjugated();
    _thumbInside(1, -1);
    final orb = _shownLeft!;
    const s = TravelerBody.scale;
    final flicker = 1 + 0.08 * math.sin(_spellT * 31) * c;
    // A carga plena late (§18.31); al soltar, se infla un instante.
    final full = c >= 0.999 ? 1 + 0.18 * math.sin(_spellT * 12) : 1.0;
    final g = (0.75 + 1.3 * c) * flicker * full +
        1.6 * SpellLook.flashScale(_castT);
    orb
      ..position = vm.Vector3(0, (0.012 + 0.01 * b) * s, (0.02 + 0.01 * c) * s)
      ..scale = vm.Vector3(
          s * (g + 3.2 * b), s * (g + 3.2 * b), s * (g * (1 - b) + 0.35 * b));
    _orbMotes(orb, c * (1 - b), g);
  }

  double _spellT = 0;

  /// Desde que salió el último hechizo (s; −1: nada), para el destello.
  double _castT = -1;

  /// Salió un hechizo (§18.31): la luz de la mano se infla 0,2 s.
  void castFlash() => _castT = 0;

  /// Las motas de la carga (§18.31): giran alrededor de la luz de la mano
  /// y se cierran hacia ella con la carga [c]. Usan la malla de la luz
  /// (su mismo color). [g]: la escala de la luz, para que la órbita no
  /// crezca con ella.
  final List<Node> _motes = [];
  Node? _motesOn;

  @visibleForTesting
  static const moteCount = 5;

  /// El radio de la órbita de las motas (u del cuerpo, antes de la escala
  /// del modelo) con la carga [c]: de 0,045 a 0,016.
  static double moteOrbit(double c) => 0.045 - 0.029 * c.clamp(0.0, 1.0);

  void _orbMotes(Node orb, double c, double g) {
    if (!identical(_motesOn, orb)) {
      for (final m in _motes) {
        m.parent?.remove(m);
      }
      _motes.clear();
      for (var i = 0; i < moteCount; i++) {
        final m = Node(name: 'mota', mesh: orb.mesh)
          ..shadowCastingMode = ShadowCastingMode.off
          ..layers = orb.layers;
        _motes.add(m);
        orb.add(m);
      }
      _motesOn = orb;
    }
    final on = c > 0.02;
    final r = moteOrbit(c) / math.max(0.3, g);
    final spin = _spellT * (3 + 9 * c);
    for (var i = 0; i < _motes.length; i++) {
      final m = _motes[i]..visible = on;
      if (!on) continue;
      final a = spin + i * 2 * math.pi / _motes.length;
      final tilt = math.sin(a * 0.5 + i) * 0.6;
      m
        ..position = vm.Vector3(math.cos(a) * r, math.sin(tilt) * r * 0.5,
            math.sin(a) * r)
        ..scale = vm.Vector3.all((0.22 + 0.12 * c) / math.max(0.3, g));
    }
  }

  /// La izquierda sobre el pomo del arma de la derecha (el mandoble,
  /// §17.2): misma orientación, un poco más atrás en el mango.
  void _twoHands(Node left, Node right) {
    final p = twoHandLeft(right.position, right.rotation, _items[0].rotation);
    left
      ..rotation = p.arm
      ..position = p.at;
    _items[1].rotation = p.item;
    _thumbInside(1, 1);
  }

  /// La izquierda en el mango del arma a dos manos que la derecha lleva
  /// en [at] con el antebrazo [arm] y el arma [item] en el puño.
  static ({vm.Vector3 at, vm.Quaternion arm, vm.Quaternion item}) twoHandLeft(
      vm.Vector3 at, vm.Quaternion arm, vm.Quaternion item) {
    // Con la muñeca de la manga (§18.7): por el mango, no el antebrazo.
    final off = vm.Vector3(0, pommelOffset * handScale * viewItemScale.y, 0)
      ..applyQuaternion(arm * item);
    return (at: at + off, arm: arm.clone(), item: item.clone());
  }

  /// El arco (§17.3, §18.9): la izquierda tendida al frente con el arco,
  /// quieta; la derecha lleva la flecha a la cuerda y tira hasta bajo el
  /// ojo (casi fuera de cuadro); al soltar, un tirón. Ver [bowLayout].
  void _bow(double dt, Node left, Node right, vm.Vector3 eye, double hide) {
    final d = weapon.off.clamp(0.0, 1.0);
    // Alzado mientras tensa y un rato después de soltar; sube rápido y
    // baja tranquilo (§18.20).
    if (d > 0 || weapon.extend > 0) {
      _bowUpLeft = bowStayUp;
    } else {
      _bowUpLeft = math.max(0, _bowUpLeft - dt);
    }
    final want = _bowUpLeft > 0 ? 1.0 : 0.0;
    _bowRaise += (want - _bowRaise) *
        (1 - math.exp(-(want > _bowRaise ? 14 : 5) * dt));
    // A tope mucho rato, el pulso tiembla apenas (§18.20).
    _bowHeld = d >= 0.99 ? _bowHeld + dt : 0;
    _bowClock += dt;
    final (tx, ty) = bowTremor(_bowHeld, _bowClock);
    final sx = (sway.x * 0.6 + sway.lagYaw * 0.1) * depth + tx;
    final sy = (sway.y * 0.7 + sway.lagPitch * 0.1) * depth - hide + ty;
    final l = bowForFov(
        bowLayout(d,
            release: weapon.extend, loaded: bowLoaded, raise: _bowRaise),
        viewFov);
    _local.setValues(l.fist.x - sx, l.fist.y + sy, l.fist.z);
    _place(left, eye, _local);
    // En reposo, la guardia de siempre (aprobada); alzado, cada codo a
    // su costado (§18.22).
    final (la, ra) = bowArms(_bowRaise);
    _q4.setFrom(la);
    left.rotation = _q4;
    _items[1].rotation = _q4.conjugated() * _bowUpright;
    _bowRig.rotation = _q4.conjugated();
    _thumbInside(1, -1);
    // El puño debajo de la flecha (la cola encima de los nudillos): no la
    // tapa (§18.24).
    _local.setValues(l.hand.x - sx, l.hand.y + sy - bowFistDrop, l.hand.z);
    _place(right, eye, _local);
    right.rotation = ra;
    _thumbInside(0, 1);
    _poseBow(l);
    _bowTips[0].setFrom(l.limbUp.last);
    _bowTips[1].setFrom(l.limbDown.last);
  }

  /// Los antebrazos con el arco (izquierdo, derecho) según cuánto está
  /// alzado [raise]: en reposo, la guardia de siempre; alzado, cada codo
  /// a su costado.
  static (vm.Quaternion, vm.Quaternion) bowArms(double raise) {
    final l = vm.Quaternion.copy(_armGuard);
    _mirror(l);
    _slerp(l, _bowLeftArm, raise);
    final r = vm.Quaternion.copy(_armGuard);
    _slerp(r, _bowRightArm, raise);
    return (l, r);
  }

  /// Alzado (1) o en reposo (0) con la tensión [d], sin el suavizado.
  @visibleForTesting
  static double bowRaisedFor(double d) => d > 0 ? 1 : 0;

  /// Cuánto sigue alzado el arco después de soltar (s), por si tiras
  /// otra.
  static const bowStayUp = 0.6;

  double _bowRaise = 0, _bowUpLeft = 0, _bowHeld = 0, _bowClock = 0;

  /// El puño derecho con el arco (cerca de la cámara se veía enorme y
  /// tapaba medio arco).
  static const bowFistScale = 0.65;

  /// Cuánto baja el puño derecho bajo la flecha con el arco (u).
  static const bowFistDrop = 0.012;
  bool _smallFist = false;

  /// El temblor del pulso con el arco a tope hace [held] s (u, x e y):
  /// nada los primeros 1,5 s; luego crece hasta ~1,5 mm en otro 1,5 s.
  /// Solo se ve (la flecha sale igual a la mira).
  static (double, double) bowTremor(double held, double t) {
    final a = 0.0015 * ((held - 1.5) / 1.5).clamp(0.0, 1.0);
    if (a <= 0) return (0, 0);
    return (
      a * (math.sin(t * 11) + 0.5 * math.sin(t * 17.3 + 1)) / 1.5,
      a * (math.sin(t * 9.1 + 2) + 0.5 * math.sin(t * 15.7)) / 1.5,
    );
  }

  /// El arco en la vista: los brazos arriba y abajo, la curva adelante,
  /// apenas inclinado.
  static final vm.Quaternion _bowUpright =
      vm.Quaternion.axisAngle(_z, 0.15) *
          _fromXY(vm.Vector3(0, 0, 1), vm.Vector3(0, 1, 0));

  /// Del agarre al lugar de la izquierda en el mango del mandoble.
  static const pommelOffset = 0.03 * TravelerBody.scale;

  /// El escudo en la izquierda (§17.2): abajo a la izquierda en guardia,
  /// al centro y de frente al bloquear.
  void _shield(Node left, vm.Vector3 eye, double hide) {
    final k = _shieldUp * _shieldUp * (3 - 2 * _shieldUp);
    final p = shieldPlace(k, weapon.z);
    _local.setValues(
        p.at.x - (sway.x * 0.7 + sway.lagYaw * 0.1) * depth,
        p.at.y + (sway.y * 0.8 + sway.lagPitch * 0.1) * depth - hide,
        p.at.z + sway.z * depth);
    _place(left, eye, _local);
    left.rotation = p.arm;
    _items[1].rotation = p.item;
    _thumbInside(1, -1);
  }

  /// El giro de la malla del puño (dedos a lo largo de X) para que cierre
  /// alrededor del mango (eje Y del brazo): el dorso hacia afuera
  /// ([side] 1 derecha, −1 izquierda).
  static vm.Quaternion fistTurn(double side) =>
      vm.Quaternion.axisAngle(_z, -side * math.pi / 2);

  /// Cuánto baja la derecha al bloquear con escudo (u): sale de cuadro.
  static const shieldSwordDrop = 0.3;

  /// El escudo sin vaivén con la subida [k] (0–1) y el empujón [wz] de
  /// la pose (ejes de la cámara): el puño, el antebrazo y el escudo en
  /// el puño.
  /// Dónde se arma el escudo (el encuadre aprobado de §18.23; el reposo
  /// de la derecha se alejó en §18.25 y el escudo no).
  static const double _shieldX = 0.09 * depth,
      _shieldY = -0.078 * depth,
      _shieldZ = 0.15 * depth;

  static ({vm.Vector3 at, vm.Quaternion arm, vm.Quaternion item}) shieldPlace(
      double k, double wz) {
    final arm = vm.Quaternion.copy(_armGuard);
    _mirror(arm);
    return (
      at: vm.Vector3(
          // En reposo más a la orilla y abajo, lejos de la mira (§18.25).
          -_shieldX * 1.12 + _shieldX * 1.42 * k,
          // Al bloquear no sube: se adelanta al centro y el borde de
          // arriba queda justo bajo la mira (tapa la mitad de abajo).
          _shieldY + 0.006 * depth - 0.015 * depth * (1 - k),
          _shieldZ + (0.01 + 0.06 * k + wz * k) * depth),
      arm: arm,
      item: shieldInFist(k),
    );
  }

  /// El escudo dentro del puño izquierdo con la subida [k] (0–1): la
  /// cara (+Z del escudo) hacia adelante, girada hacia afuera en guardia.
  static vm.Quaternion shieldInFist(double k) {
    final arm = vm.Quaternion.copy(_armGuard);
    _mirror(arm);
    final want = vm.Quaternion.axisAngle(_y, 0.3 * (1 - k)) *
        vm.Quaternion.axisAngle(_x, -0.15 * (1 - k));
    return arm.conjugated() * want;
  }

  /// Lleva [local] hacia adelante y abajo, a lo que se agarra ([k] 0..1;
  /// [x] el lado de la mano).
  static void _reachOut(vm.Vector3 local, double k, double x) {
    local
      ..x += (x - local.x) * k
      ..y += (-0.1 * depth - local.y) * k
      ..z += (0.21 * depth - local.z) * k;
  }

  /// Pone [arm] en [eye] + el punto [local] del espacio de la cámara.
  void _place(Node arm, vm.Vector3 eye, vm.Vector3 local) {
    // Los brazos cuelgan de [_view]: ya están en los ejes de la cámara.
    arm.position = local;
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

  /// El balde colgado del asa (§18.28): el brazo de lado y el balde con
  /// la boca arriba en el mundo, inclinado [hangTilt] al echar.
  void _hang(Node right, vm.Vector3 eye) {
    right.rotation = _q3 * _q2 * _carryArm;
    // El arriba del mundo en los ejes de la cámara (columnas: _r, _u, _f).
    final up = eye.normalized();
    _hangUp.setValues(up.dot(_r), up.dot(_u), up.dot(_f));
    _items[0].rotation = hangInFist(right.rotation, _hangUp, hangTilt);
  }

  /// Cuánto se mueve el puño con el balde desde la guardia (ejes de la
  /// cámara) con la inclinación [tilt].
  static vm.Vector3 carryShift(double tilt) {
    final p = (tilt / HangPose.pourAngle).clamp(0.0, 1.0);
    return vm.Vector3(
        -carryIn, carryLift + 0.3 * pourReach * p, carryOut + pourReach * p);
  }

  /// El giro del balde dentro del puño con el antebrazo [arm], el arriba
  /// del mundo [up] (ejes de la cámara) y la inclinación [tilt].
  static vm.Quaternion hangInFist(vm.Quaternion arm, vm.Vector3 up, double tilt) {
    final grip = arm.asRotationMatrix().transformed(vm.Vector3(0, 1, 0));
    return arm.conjugated() *
        HangPose.level(up, grip, _hangFwd, tiltAngle: tilt);
  }

  /// Dónde va la derecha con el balde, sin vaivén (como [rightPlace]).
  static ({vm.Vector3 at, vm.Quaternion arm, vm.Quaternion item}) carryPlace(
          vm.Vector3 up, double tilt) =>
      (
        at: vm.Vector3(holdX, holdY, holdZ) + carryShift(tilt),
        arm: _carryArm.clone(),
        item: hangInFist(_carryArm, up, tilt),
      );

  static final vm.Vector3 _hangFwd = vm.Vector3(0, 0, 1);
  final vm.Vector3 _hangUp = vm.Vector3.zero();

  void _setItem(int hand, Node? item) {
    final slot = _items[hand];
    for (final c in slot.children.toList()) {
      slot.remove(c);
    }
    if (item != null) {
      _adopt(item, hand);
      slot.add(item);
    }
    // Lo largo se acorta en la vista para que la punta no pase por la
    // mira (§18.25).
    if (hand == 0) {
      final fit = viewFit[item?.name] ?? 1;
      _items[0].scale = vm.Vector3(viewItemScale.x, viewItemScale.y * fit,
          viewItemScale.z);
    }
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

/// Los puntos del arco en la vista (ejes de la cámara, u; `combate.md`
/// §18.9). La flecha solo existe mientras se tira de la cuerda.
class BowLayout {
  const BowLayout({
    required this.fist,
    required this.hand,
    required this.limbUp,
    required this.limbDown,
    required this.nock,
    this.arrowTail,
    this.arrowTip,
  });

  final vm.Vector3 fist, hand, nock;

  /// Los brazos del arco, del agarre a la punta (arriba y abajo).
  final List<vm.Vector3> limbUp, limbDown;
  final vm.Vector3? arrowTail, arrowTip;

  vm.Vector3 get tipUp => limbUp.last;
  vm.Vector3 get tipDown => limbDown.last;
}
