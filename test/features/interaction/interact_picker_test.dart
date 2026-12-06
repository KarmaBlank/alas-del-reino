import 'dart:math' as math;

import 'package:alas_del_reino/features/interaction/domain/interact_target.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:vector_math/vector_math.dart';

InteractOffer offer(String key, Vector3 at,
        {double radius = 0.05, double reach = 0.35}) =>
    InteractOffer(
      key: key,
      point: at,
      radius: radius,
      reach: reach,
      label: 'E  $key',
      name: key,
      act: () => true,
    );

void main() {
  // Cámara en el origen mirando a +x; el viajero un poco delante.
  final eye = Vector3.zero(), fwd = Vector3(1, 0, 0);
  final me = Vector3(0.3, 0, 0);

  InteractOffer? pick(List<InteractOffer> o, {Object? previous}) =>
      InteractPicker.pick(o,
          eye: eye, forward: fwd, traveler: me, previous: previous);

  test('gana el más centrado, no el más cercano', () {
    final near = offer('cerca', Vector3(0.6, 0.06, 0)); // ~5,7° fuera
    final far = offer('lejos', Vector3(2, 0.01, 0)); // casi al centro
    expect(pick([near, far])?.key, 'lejos');
  });

  test('fuera del cono angosto no hay objetivo', () {
    final side = offer('lado', Vector3(1, 0.3, 0), radius: 0.01); // ~16,7°
    expect(pick([side]), isNull);
  });

  test('el tamaño cuenta: algo grande se toma por el borde', () {
    final ang = 10 * math.pi / 180;
    final at = Vector3(math.cos(ang), math.sin(ang), 0) * 1.5;
    expect(pick([offer('chico', at, radius: 0.01)]), isNull);
    expect(pick([offer('grande', at, radius: 0.2)])?.key, 'grande');
  });

  test('más de 3,5 u del viajero no entra', () {
    expect(pick([offer('lejísimos', Vector3(4.2, 0, 0))]), isNull);
    expect(pick([offer('justo', Vector3(3.7, 0, 0))])?.key, 'justo');
  });

  test('detrás de la cámara no entra', () {
    expect(pick([offer('atrás', Vector3(-0.2, 0, 0))]), isNull);
  });

  test('dos en el centro: gana el más cercano a la cámara', () {
    final a = offer('a', Vector3(1, 0, 0)), b = offer('b', Vector3(2, 0, 0));
    expect(pick([b, a])?.key, 'a');
  });

  test('el objetivo de antes se queda si está casi igual de centrado', () {
    final ang = 0.5 * math.pi / 180;
    final prev = offer('antes',
        Vector3(math.cos(ang * 4), math.sin(ang * 4), 0) * 2, radius: 0.001);
    final now = offer('ahora',
        Vector3(math.cos(ang * 3), math.sin(ang * 3), 0) * 2, radius: 0.001);
    expect(pick([prev, now])?.key, 'ahora');
    expect(pick([prev, now], previous: 'antes')?.key, 'antes');
  });

  test('alcance: el borde a ≤ reach del viajero', () {
    final o = offer('rama', Vector3(0.66, 0, 0), radius: 0.05, reach: 0.35);
    expect(o.inReach(me), isTrue);
    final far = offer('rama', Vector3(1.5, 0, 0), radius: 0.05, reach: 0.35);
    expect(far.inReach(me), isFalse);
  });

  test('sin números raros', () {
    final bad = offer('nan', Vector3(double.nan, 0, 0));
    expect(pick([bad]), isNull);
  });
}
