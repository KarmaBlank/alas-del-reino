import 'dart:math' as math;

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

  group('el corcho cae donde apunta la mira (§4.2.7)', () {
    // Suelo plano y = 1000 (radio por dirección); el viajero encima.
    double surface(vm.Vector3 d) => 1000 / d.y;
    final from = vm.Vector3(0, 1000.12, 0);
    final eye = vm.Vector3(0, 1000.3, 0);
    final body = vm.Vector3(0, 0, 1);
    double flat(vm.Vector3 p) => math.sqrt(p.x * p.x + p.z * p.z);
    vm.Vector3 lookDown(double rad) =>
        vm.Vector3(0, -math.sin(rad), math.cos(rad));

    test('pega donde mira si la carga alcanza', () {
      final out = vm.Vector3.zero();
      // Baja 0,3 u en ~6 u: ~2,86°.
      final look = lookDown(math.atan(0.3 / 6));
      CastGuide.target(eye, look, from, body, up, 1, surface, out);
      expect(flat(out), closeTo(6, 0.05));
      expect(out.z, greaterThan(0));
    });

    test('a 12 u también (antes el tope era 6)', () {
      final out = vm.Vector3.zero();
      CastGuide.target(eye, lookDown(math.atan(0.3 / 12)), from, body, up, 1,
          surface, out);
      expect(flat(out), closeTo(12, 0.1));
    });

    test('si la carga no alcanza, cae al alcance', () {
      final out = vm.Vector3.zero();
      CastGuide.target(eye, lookDown(math.atan(0.3 / 12)), from, body, up,
          0.2, surface, out);
      expect(flat(out), closeTo(CastGuide.reach(0.2), 1e-6));
    });

    test('mirando al cielo cae al alcance hacia la mira', () {
      final out = vm.Vector3.zero();
      final look = vm.Vector3(1, 0.5, 0).normalized();
      CastGuide.target(eye, look, from, body, up, 1, surface, out);
      expect(flat(out), closeTo(CastGuide.maxReach, 1e-6));
      expect(out.x, closeTo(CastGuide.maxReach, 1e-6));
    });

    test('mirando agua a 25 u: cae al alcance y no avisa (ui.md §12)',
        () {
      final out = vm.Vector3.zero(), hit = vm.Vector3.zero();
      final d = CastGuide.target(eye, lookDown(math.atan(0.3 / 25)), from,
          body, up, 1, surface, out,
          aimHit: hit);
      expect(flat(out), closeTo(CastGuide.maxReach, 1e-6));
      expect(d, closeTo(25, 0.3));
      expect(flat(hit), closeTo(25, 0.3));
      expect(
          CastGuide.aimHint(landingWater: false, aimWater: true, aimDist: d),
          isNull);
    });

    test('mirando agua a 10 u con poca carga dice «Carga más»', () {
      final out = vm.Vector3.zero();
      final d = CastGuide.target(eye, lookDown(math.atan(0.3 / 10)), from,
          body, up, 0.1, surface, out);
      expect(d, closeTo(10, 0.1));
      expect(
          CastGuide.aimHint(landingWater: false, aimWater: true, aimDist: d),
          CastGuide.moreText);
      expect(
          CastGuide.aimHint(landingWater: false, aimWater: false, aimDist: d),
          CastGuide.landText);
      expect(
          CastGuide.aimHint(landingWater: true, aimWater: true, aimDist: d),
          isNull);
    });

    test('mirando al cielo no pega', () {
      final out = vm.Vector3.zero();
      final d = CastGuide.target(eye, vm.Vector3(0, 0.5, 1).normalized(),
          from, body, up, 1, surface, out);
      expect(d, lessThan(0));
    });

    test('mirando a los pies cae a 1,5 u', () {
      final out = vm.Vector3.zero();
      CastGuide.target(eye, lookDown(1.3), from, body, up, 1, surface, out);
      expect(flat(out), closeTo(CastGuide.minReach, 1e-6));
    });
  });

  test('se pesca parado en agua bajita, no flotando ni montado', () {
    bool can({bool foot = true, bool ground = true, bool water = false,
            double depth = 0}) =>
        CastGuide.canFish(
            onFoot: foot, grounded: ground, inWater: water, depth: depth);
    expect(can(), isTrue);
    expect(can(water: true, depth: 0.05), isTrue);
    expect(can(water: true, depth: CastGuide.wadeMaxDepth), isTrue);
    expect(can(water: true, depth: 0.5), isFalse);
    expect(can(ground: false), isFalse);
    expect(can(foot: false), isFalse);
  });

  test('montado en una de agua: quieta o lenta en la superficie (§4.2.11)',
      () {
    bool can(
            {bool water = true,
            bool diving = false,
            double speed = 0,
            bool lineOut = false}) =>
        CastGuide.canFishMounted(
            inWater: water, diving: diving, speed: speed, lineOut: lineOut);
    expect(can(), isTrue);
    expect(can(speed: 0.5), isTrue);
    // Avanzando: guarda la caña.
    expect(can(speed: 1.2), isFalse);
    // Con la línea afuera tolera el vaivén, no nadar.
    expect(can(speed: 0.8), isFalse);
    expect(can(speed: 0.8, lineOut: true), isTrue);
    expect(can(speed: 1.5, lineOut: true), isFalse);
    // Buceando o fuera del agua, no.
    expect(can(diving: true), isFalse);
    expect(can(water: false), isFalse);
  });

  test('peleando montado la caña se lee: más alta, más gruesa y la cámara '
      'más al hombro que a pie (§4.2.13)', () {
    expect(CastGuide.mountedLift, inInclusiveRange(0.3, 0.8));
    expect(CastGuide.mountedLine, greaterThan(1.0));
    expect(CastGuide.mountedShoulder, greaterThan(0.6));
    expect(CastGuide.mountedShoulder, lessThanOrEqualTo(1.0));
  });
}
