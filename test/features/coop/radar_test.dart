import 'package:alas_del_reino/features/coop/domain/radar.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:vector_math/vector_math.dart';

void main() {
  // Parado en el "polo" (0, 0, 2500), mirando hacia +x.
  final me = Vector3(0, 0, 2500);
  final heading = Vector3(1, 0, 0);

  Vector3 onSurface(double ax, double ay, {double r = 2500}) {
    // Un punto a ax (hacia +x) y ay (hacia +y) de arco desde el polo.
    final d = Vector3(ax / 2500, ay / 2500, 1)..normalize();
    return d * r;
  }

  RadarBlip one(Vector3 at) => Radar.blips(
      me: me,
      heading: heading,
      others: [(id: 1, name: 'Ana', at: at)]).single;

  test('adelante queda arriba, a la mitad del alcance', () {
    final b = one(onSurface(300, 0));
    expect(b.y, closeTo(0.5, 0.01));
    expect(b.x, closeTo(0, 1e-6));
    expect(b.edge, isFalse);
    expect(b.distance, closeTo(300, 2)); // arco, no recta
  });

  test('derecha y atrás según la cámara', () {
    // Como en la cámara: derecha = arriba × adelante = z × x = +y.
    final r = one(onSurface(0, 150));
    expect(r.x, closeTo(0.25, 0.01));
    expect(r.y, closeTo(0, 1e-6));
    final back = one(onSurface(-60, 0));
    expect(back.y, closeTo(-0.1, 0.01));
  });

  test('lejos: pegado al borde en su dirección', () {
    final b = one(onSurface(5000, 0));
    expect(b.edge, isTrue);
    expect(b.y, closeTo(1, 1e-6));
    expect(b.distance, greaterThan(Radar.range));
  });

  test('altura: ▲ y ▼ pasado el umbral', () {
    expect(one(onSurface(100, 0, r: 2540)).height, 1);
    expect(one(onSurface(100, 0, r: 2460)).height, -1);
    expect(one(onSurface(100, 0, r: 2505)).height, 0);
  });

  test('distancias en metros', () {
    expect(Radar.formatDistance(10), '90 m');
    expect(Radar.formatDistance(400), '3,4 km');
    expect(Radar.formatDistance(2000), '17 km');
  });
}
