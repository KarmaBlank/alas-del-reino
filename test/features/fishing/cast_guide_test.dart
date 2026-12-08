import 'package:alas_del_reino/features/fishing/domain/cast_guide.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:vector_math/vector_math.dart' as vm;

/// Apuntar el lance y sus avisos (`pesca_y_cocina.md` §4.2.6).
void main() {
  final up = vm.Vector3(0, 1, 0);

  test('el lance sale hacia la cámara aplanada, no hacia el cuerpo', () {
    final out = vm.Vector3.zero();
    // La cámara mira a la derecha y un poco abajo; el cuerpo, adelante.
    CastGuide.direction(vm.Vector3(1, -0.4, 0).normalized(),
        vm.Vector3(0, 0, 1), up, out);
    expect(out.x, closeTo(1, 1e-9));
    expect(out.y, closeTo(0, 1e-9));
    expect(out.length, closeTo(1, 1e-9));
  });

  test('mirando recto abajo usa el adelante del cuerpo', () {
    final out = vm.Vector3.zero();
    CastGuide.direction(vm.Vector3(0.01, -1, 0).normalized(),
        vm.Vector3(0, 0, 1), up, out);
    expect(out.z, closeTo(1, 1e-9));
  });

  test('el anillo de dónde caerá crece con la carga', () {
    expect(CastGuide.ringRadius(0), CastGuide.ringBase);
    expect(CastGuide.ringRadius(1), CastGuide.ringBase + CastGuide.ringGrow);
    expect(CastGuide.ringRadius(0.5), greaterThan(CastGuide.ringRadius(0.2)));
    expect(CastGuide.ringRadius(3), CastGuide.ringRadius(1));
  });

  test('el corcho nunca se achica y crece de lejos', () {
    expect(CastGuide.bobberScale(0.5), 1);
    expect(CastGuide.bobberScale(6), closeTo(1.8, 1e-9));
    expect(CastGuide.bobberScale(8), greaterThan(CastGuide.bobberScale(6)));
  });

  test('los anillos de agua se abren y se desvanecen', () {
    final (r0, a0) = CastGuide.splashRing(0);
    final (r1, a1) = CastGuide.splashRing(CastGuide.splashSec);
    expect(r0, CastGuide.splashFrom);
    expect(a0, 1);
    expect(r1, closeTo(CastGuide.splashTo, 1e-9));
    expect(a1, closeTo(0, 1e-9));
    // El chico de la espera no sale mientras se ve el de caída.
    expect(CastGuide.idleRing(0.3).$2, 0);
    final (ri, ai) = CastGuide.idleRing(
        CastGuide.splashSec + CastGuide.idleEvery * 0.5);
    expect(ri, greaterThan(CastGuide.splashFrom));
    expect(ri, lessThan(CastGuide.idleTo));
    expect(ai, closeTo(0.5, 1e-9));
  });

  test('cada final tiene su cartel', () {
    expect(CastGuide.lostNotice('Cayó en tierra'), CastGuide.landText);
    expect(CastGuide.lostNotice('Se fue sin picar'), CastGuide.escapedText);
    expect(CastGuide.lostNotice('Se rompió el sedal'), 'Se rompió el sedal');
  });
}
