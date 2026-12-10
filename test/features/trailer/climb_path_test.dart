import 'package:alas_del_reino/features/trailer/domain/climb_path.dart';
import 'package:alas_del_reino/features/trailer/domain/trailer_plan.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:vector_math/vector_math.dart' as vm;

// La subida del tráiler v2 (`trailer.md` §3): tierra adentro, por las
// nubes, y en la cima mirando de vuelta al lago.
void main() {
  const radius = 12500.0;
  final up = vm.Vector3(0, 1, 0);
  final start = up * (radius + 2);
  final look = vm.Vector3(1, 0, 0); // el lago
  final cloudAt = vm.Vector3(-80, 0, 40); // una nube tierra adentro

  double low(vm.Vector3 p, double t) {
    final h = p.length - radius;
    if (h < 50 || h > 170) return 0;
    final flat = (p.normalized() * radius) - up * radius;
    return flat.distanceTo(cloudAt) < 60 ? 1 : 0;
  }

  test('cruza la nube, sube a la cima y vuelve mirando al lago', () {
    final r = ClimbPath.plan(
      start: start,
      away: -look,
      sunFlat: -look,
      radius: radius,
      seconds: 11,
      low: low,
      high: (_, _) => 0,
    );
    final path = r.path;
    expect(r.clouds, greaterThan(0));
    expect(path.altitude(0), closeTo(2, 1e-6));
    expect(path.altitude(1), TrailerPlan.releaseAboveSea);
    // Sale tierra adentro…
    expect(path.heading(0.05).dot(-look), greaterThan(0.3));
    // …y en la cima va de vuelta hacia el lago.
    expect(path.heading(0.99).dot(look), greaterThan(0.3));
    // Sin saltos: menos de 2,5 u por cuadro a 60 FPS.
    var prev = path.at(0);
    for (var i = 1; i <= 660; i++) {
      final p = path.at(i / 660);
      expect(p.distanceTo(prev), lessThan(2.5));
      prev = p;
    }
  });
}
