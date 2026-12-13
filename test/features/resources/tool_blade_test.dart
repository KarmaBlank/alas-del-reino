import 'package:alas_del_reino/features/player/domain/traveler_body.dart';
import 'package:alas_del_reino/features/resources/domain/chop_swing.dart';
import 'package:alas_del_reino/features/resources/domain/tool_blade.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:vector_math/vector_math.dart';

/// `recursos.md` §5.14, `combate.md` §19: la hoja del hacha es un volumen
/// que sigue el barrido de la animación y pega solo donde toca.
void main() {
  // Pies en el origen, mirando a +z; la derecha del viajero es +x
  // (arriba × adelante, como la cámara).
  final center = Vector3(0, TravelerBody.feetBelowCenter, 0);
  final up = Vector3(0, 1, 0), forward = Vector3(0, 0, 1);
  ChopBlade blade(double height) =>
      ChopBlade(center: center, up: up, forward: forward, height: height);
  BladeTarget trunk(double x, double z, {double r = 0.06}) =>
      (a: Vector3(x, 0, z), b: Vector3(x, 3, z), radius: r);
  final from = ChopSwing.sweepAt(ChopSwing.cutFrom);
  final to = ChopSwing.sweepAt(ChopSwing.cutTo);

  test('el barrido del tajo va de atrás a la derecha a la izquierda', () {
    expect(from, greaterThan(1));
    expect(to, lessThan(-0.5));
    final (a, b) = blade(0.3).segment(0);
    expect(a.z, closeTo(ChopBlade.inner, 1e-6));
    expect(b.z, closeTo(ChopBlade.outer, 1e-6));
    expect(a.y, closeTo(0.3, 1e-6), reason: 'a la altura de la hoja');
    // Con barrido + la hoja está a la derecha (+x).
    expect(blade(0.3).segment(0.5).$2.x, greaterThan(0));
  });

  test('pega en el tronco del frente, a la altura y del lado del filo', () {
    final h = blade(0.35).sweepTo(from, to, trunk(0, 0.55))!;
    // A la altura de la hoja sobre la base.
    expect(h.along, closeTo(0.35, 1e-6));
    // La hoja viene de la derecha: entra por el lado derecho (+x) del
    // tronco, no por el que mira al viajero.
    final side = h.point - Vector3(0, h.point.y, 0.55);
    expect(side.x, greaterThan(0));
    expect(side.length, closeTo(0.06, 1e-3));
    // Toca antes de llegar al frente (barrido > 0).
    expect(h.sweep, greaterThan(0));
  });

  test('la altura de la hoja decide la de la muesca', () {
    final low = blade(0.08).sweepTo(from, to, trunk(0, 0.5))!;
    final high = blade(0.5).sweepTo(from, to, trunk(0, 0.5))!;
    expect(low.along, closeTo(0.08, 1e-6));
    expect(high.along, closeTo(0.5, 1e-6));
  });

  test('lejos, detrás o por debajo de la hoja no pega', () {
    expect(blade(0.3).sweepTo(from, to, trunk(0, 0.95)), isNull,
        reason: 'fuera del alcance del filo');
    expect(blade(0.3).sweepTo(from, to, trunk(-0.2, -0.5)), isNull,
        reason: 'detrás');
    // Una mata de 0,15 u con la hoja a 0,3 u: pasa por encima.
    final grass = (a: Vector3(0, 0, 0.5), b: Vector3(0, 0.15, 0.5), radius: 0.08);
    expect(blade(0.3).sweepTo(from, to, grass), isNull);
    expect(blade(0.1).sweepTo(from, to, grass), isNotNull);
  });

  test('un tajo rápido no atraviesa un tronco fino (barrido entre pasos)',
      () {
    // Todo el tajo en un solo paso: de +70° a −70°. Un tronco fino
    // (radio 0,02) a la izquierda del frente.
    final thin = trunk(-0.2, 0.55, r: 0.02);
    final b = blade(0.3);
    final swept = b.sweepTo(from, to, thin);
    expect(swept, isNotNull);
    // Mirando solo el comienzo y el final del paso, no lo vería.
    expect(b.sweepTo(from, from, thin), isNull);
    expect(b.sweepTo(to, to, thin), isNull);
  });

  test('de dos troncos, pega primero en el que la hoja encuentra antes', () {
    final b = blade(0.3);
    final right = b.sweepTo(from, to, trunk(0.35, 0.45))!;
    final left = b.sweepTo(from, to, trunk(-0.35, 0.45))!;
    expect(right.k, lessThan(left.k));
  });

  test('la animación se queda donde tocó la hoja y rebota desde ahí', () {
    final p = ChopPose();
    // Sin decir cuándo, como antes: en el impacto, al frente.
    ChopSwing.pose(ChopSwing.impactAt, true, p);
    expect(p.sweep, closeTo(0, 1e-6));
    // Tocó antes (a la derecha): en ese instante, el barrido de entonces.
    const at = 0.31;
    ChopSwing.pose(at, true, p, hitAt: at);
    expect(p.sweep, closeTo(ChopSwing.sweepAt(at), 1e-9));
    expect(p.sweep, greaterThan(0));
    // Y no sigue de largo.
    ChopSwing.pose(at + 0.03, true, p, hitAt: at);
    expect(p.sweep, greaterThan(ChopSwing.sweepAt(at + 0.03)));
  });

  test('segmentos: puntos más cercanos', () {
    final (p, q, along) = ChopBlade.closestSegments(Vector3(-1, 1, 0),
        Vector3(1, 1, 0), Vector3(0, 0, -1), Vector3(0, 0, 1));
    expect(p.distanceTo(Vector3(0, 1, 0)), lessThan(1e-6));
    expect(q.distanceTo(Vector3(0, 0, 0)), lessThan(1e-6));
    expect(along, closeTo(1, 1e-6));
  });
}
