import 'dart:math' as math;

import 'package:alas_del_reino/features/player/domain/swim_pose.dart';
import 'package:alas_del_reino/features/player/domain/traveler_body.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:vector_math/vector_math.dart';

/// Cinemática directa del viajero (las mismas medidas que
/// `TravelerModel`: hombro, codo, mano, cadera, rodilla, pie y cabeza)
/// para ver dónde queda cada parte respecto al agua al nadar
/// (`pesca_y_cocina.md` §5.4.1).
class _Rig {
  _Rig(this.lean, this.roll, {required this.rootAboveWater});

  final double lean, roll, rootAboveWater;

  static final _x = Vector3(1, 0, 0), _z = Vector3(0, 0, 1);

  Quaternion get _torso => Quaternion.axisAngle(_z, roll);

  /// Alto sobre el agua (u) de un punto del modelo (sin escalar).
  double height(Vector3 p) {
    const k = TravelerBody.scale;
    return rootAboveWater + k * (p.y * math.cos(lean) - p.z * math.sin(lean));
  }

  Vector3 hand(int i, ArmAngles a) {
    final side = i == 0 ? -1.0 : 1.0;
    final t = _torso;
    final shoulder = _rot(t, Vector3(side * 0.04, 0.072, 0));
    final qs = t *
        Quaternion.axisAngle(_z, side * a.abduct) *
        Quaternion.axisAngle(_x, a.swing);
    final elbow = shoulder + _rot(qs, Vector3(0, -0.044, 0));
    final qe = qs *
        Quaternion.axisAngle(_z, side * a.elbowUp) *
        Quaternion.axisAngle(_x, -a.elbowFwd);
    return elbow + _rot(qe, Vector3(0, -0.044, 0));
  }

  /// Punta y talón del pie.
  List<Vector3> foot(int i, LegAngles l) {
    final side = i == 0 ? -1.0 : 1.0;
    final t = _torso;
    final hip = _rot(t, Vector3(side * 0.019, -0.012, 0));
    final qh = t *
        Quaternion.axisAngle(_z, side * l.spread) *
        Quaternion.axisAngle(_x, l.swing);
    final knee = hip + _rot(qh, Vector3(0, -0.054, 0));
    final qk = qh * Quaternion.axisAngle(_x, l.knee);
    return [
      knee + _rot(qk, Vector3(0, -0.06, 0.029)),
      knee + _rot(qk, Vector3(0, -0.06, -0.011)),
    ];
  }

  Vector3 get headCenter => _torso.rotated(Vector3(0, 0.122, 0));
  Vector3 get shoulders => _torso.rotated(Vector3(0, 0.072, 0));
  Vector3 get chest => _torso.rotated(Vector3(0, 0.045, 0));
}

/// Como la escena: la rotación pasa a matriz con `Matrix4.compose`.
Vector3 _rot(Quaternion q, Vector3 v) =>
    Matrix4.compose(Vector3.zero(), q, Vector3.all(1)).transformed3(v);

/// La raíz del modelo flotando: pies a 0,30 u bajo el agua (centro a
/// 0,18) más lo que sube la raíz (§5.4).
final _root = -0.3 + TravelerBody.feetBelowCenter + TravelerBody.rootLift(0);

typedef _Stats = ({
  double handMax,
  double handMin,
  double handOutShare,
  double footMax,
  double headMin,
  double shoulderMax,
});

_Stats _surface(double move) {
  final lean = SwimPose.surfaceLean(move);
  var handMax = -9.0, handMin = 9.0, footMax = -9.0, headMin = 9.0;
  var shoulderMax = -9.0;
  var out = 0, n = 0;
  const steps = 240;
  for (var k = 0; k < steps; k++) {
    final phase = 2 * math.pi * k / steps;
    final rig = _Rig(lean, SwimPose.surfaceRoll(phase, move),
        rootAboveWater: _root);
    for (var i = 0; i < 2; i++) {
      final h = rig.height(rig.hand(i, SwimPose.surfaceArm(i, phase, move, lean)));
      handMax = math.max(handMax, h);
      handMin = math.min(handMin, h);
      if (h > 0.01) out++;
      n++;
      for (final f in rig.foot(i, SwimPose.surfaceLeg(i, phase, move))) {
        footMax = math.max(footMax, rig.height(f));
      }
    }
    headMin = math.min(headMin, rig.height(rig.headCenter));
    shoulderMax = math.max(shoulderMax, rig.height(rig.shoulders));
  }
  return (
    handMax: handMax,
    handMin: handMin,
    handOutShare: out / n,
    footMax: footMax,
    headMin: headMin,
    shoulderMax: shoulderMax,
  );
}

void main() {
  test('crol: inclinado 30–45°, brazos que salen del agua y pies abajo', () {
    final lean = SwimPose.surfaceLean(1);
    expect(lean, inInclusiveRange(30 * math.pi / 180, 45 * math.pi / 180));
    final s = _surface(1);
    // ignore: avoid_print
    print('crol $s');
    // Cada mano sale del agua en el recobro (un buen rato) y se hunde al
    // tirar.
    expect(s.handMax, greaterThan(0.06));
    expect(s.handMin, lessThan(-0.12));
    expect(s.handOutShare, inInclusiveRange(0.2, 0.55));
    // La patada nunca asoma.
    expect(s.footMax, lessThan(-0.03));
    // La cabeza siempre afuera.
    expect(s.headMin, greaterThan(0.05));
  });

  test('quieto: casi derecho, pataleo y manos bajo el agua', () {
    expect(SwimPose.surfaceLean(0), lessThan(0.15));
    final s = _surface(0);
    // ignore: avoid_print
    print('quieto $s');
    expect(s.handMax, lessThan(0));
    expect(s.footMax, lessThan(-0.1));
    expect(s.headMin, greaterThan(0.1));
    // El agua al pecho: hombros afuera.
    expect(s.shoulderMax, greaterThan(0));
  });

  test('a media velocidad tampoco asoman los pies', () {
    for (final m in [0.2, 0.35, 0.5, 0.75]) {
      final s = _surface(m);
      expect(s.footMax, lessThan(-0.03), reason: 'move $m');
      expect(s.headMin, greaterThan(0.04), reason: 'move $m');
    }
  });

  test('bajo el agua: horizontal quieto y avanzando', () {
    expect(SwimPose.underLean(0, 0), closeTo(math.pi / 2, 0.25));
    expect(SwimPose.underLean(0, 1), closeTo(math.pi / 2, 0.01));
    // Subiendo despacio sin moverse no se pone vertical.
    expect(SwimPose.underLean(1.25, 0.1), greaterThan(math.pi / 2 - 0.45));
    // Avanzando en subida, inclinado hacia arriba hasta 0,7.
    expect(SwimPose.underLean(1.25, 1), closeTo(math.pi / 2 - 0.7, 0.01));
  });

  test('la brazada avanza más rápido a toda velocidad', () {
    expect(SwimPose.phaseRate(1), greaterThan(SwimPose.phaseRate(0.3)));
    expect(SwimPose.phaseRate(1, under: true),
        greaterThan(SwimPose.phaseRate(0, under: true)));
  });
}
