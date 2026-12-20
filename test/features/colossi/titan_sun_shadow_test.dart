import 'dart:math' as math;

import 'package:alas_del_reino/features/colossi/domain/titan_sun_shadow.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:vector_math/vector_math.dart';

const _r = 12500.0;
double _flat(Vector3 _) => _r;

/// `colosales.md` §12.3 (dueño, 2026-12-18: «el titán no genera sombra…
/// deja pasar el sol»): la mancha va donde el sol proyecta el cuerpo, y
/// quien ve el sol detrás del titán queda en su sombra.
void main() {
  final up = Vector3(0, 1, 0);
  // El de cielo: 450 u sobre el suelo.
  final body = up * (_r + 450);
  const radius = 500.0;
  final forward = Vector3(0, 0, 1);

  /// El sol a [deg] grados sobre el horizonte, del lado +x.
  Vector3 sun(double deg) {
    final a = deg * math.pi / 180;
    return Vector3(math.cos(a), math.sin(a), 0);
  }

  test('con el sol a 50° la mancha cae ~380 u del lado opuesto al sol', () {
    final g = TitanSunShadow.groundPoint(body, sun(50), _flat);
    final shift = (g * _r - up * _r);
    // ignore: avoid_print
    print(
      'corrimiento: ${shift.length.toStringAsFixed(0)} u, '
      'x ${shift.x.toStringAsFixed(0)}',
    );
    expect(shift.length, closeTo(450 / math.tan(50 * math.pi / 180), 3));
    expect(shift.x, lessThan(0));
  });

  test('con el sol en lo alto, justo debajo', () {
    final g = TitanSunShadow.groundPoint(body, up, _flat);
    expect(g.angleTo(up) * _r, lessThan(0.01));
  });

  test('con el sol bajo, el corrimiento se topa y la mancha se funde', () {
    final g = TitanSunShadow.groundPoint(body, sun(2), _flat);
    expect(g.angleTo(up) * _r, closeTo(450 * TitanSunShadow.maxShift, 20));
    expect(TitanSunShadow.sunFade(math.sin(2 * math.pi / 180)), 0);
    expect(TitanSunShadow.sunFade(math.sin(30 * math.pi / 180)), 1);
    // De noche: debajo (y sin fuerza).
    final night = TitanSunShadow.groundPoint(body, -up, _flat);
    expect(night.angleTo(up), lessThan(1e-9));
  });

  test('quien ve el sol detrás del cuerpo está en la sombra; antes no', () {
    for (final deg in [35.0, 50.0, 70.0]) {
      final s = sun(deg);
      // El viajero en el suelo, mirando al sol a través del centro del
      // cuerpo: donde el rayo del sol por el centro toca el suelo.
      final g = TitanSunShadow.groundPoint(body, s, _flat);
      final me = g * (_r + 1.8);
      // El rayo de la cámara al sol pasa por el cuerpo.
      final toBody = (body - me).normalized();
      expect(toBody.angleTo(s), lessThan(0.02));
      final now = TitanSunShadow.amount(me, g, radius, forward, 1);
      // Antes: justo debajo y con el perfil viejo, `(1 − ρ²)^1,25`.
      final n = me.normalized();
      final t = (n - up * n.dot(up)) * me.length;
      final x = t.dot(up.cross(forward)) / radius;
      final z = t.dot(forward) / (radius * 1.25);
      final q = math.max(1.0 - (x * x + z * z), 0.0);
      final before = q * math.sqrt(math.sqrt(q));
      // ignore: avoid_print
      print(
        'sol a ${deg.toStringAsFixed(0)}°: sombra en el viajero '
        'ahora ${now.toStringAsFixed(2)}, antes ${before.toStringAsFixed(2)}',
      );
      expect(now, closeTo(1, 1e-6));
      if (deg <= 50) expect(before, lessThan(0.5));
    }
  });

  test('núcleo lleno hasta el 80 % del radio y borde suave', () {
    Vector3 at(double f) =>
        Vector3(math.sin(f * radius / _r), math.cos(f * radius / _r), 0) * _r;
    expect(TitanSunShadow.amount(at(0.5), up, radius, forward, 1), 1);
    expect(TitanSunShadow.amount(at(0.79), up, radius, forward, 1),
        closeTo(1, 0.02));
    final edge = TitanSunShadow.amount(at(0.9), up, radius, forward, 1);
    expect(edge, inInclusiveRange(0.2, 0.8));
    expect(TitanSunShadow.amount(at(1.01), up, radius, forward, 1), 0);
  });

  test('la elipse es la de los .fmat: 1 en el centro, 0 en el borde', () {
    final at = up * _r;
    expect(TitanSunShadow.amount(at, up, radius, forward, 1), 1);
    final side = Vector3(math.sin(radius / _r), math.cos(radius / _r), 0);
    expect(
      TitanSunShadow.amount(side * _r, up, radius, forward, 1),
      lessThan(1e-3),
    );
    final long = Vector3(0, math.cos(radius / _r), math.sin(radius / _r));
    expect(
      TitanSunShadow.amount(long * _r, up, radius, forward, 1),
      greaterThan(0.2),
    );
  });
}
