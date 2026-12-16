import 'package:alas_del_reino/features/vegetation/domain/grass_burial.dart';
import 'package:flutter_test/flutter_test.dart';

/// La hierba bajo tierra (`grass_v2.md`, «Bajo tierra»): desde una cueva no
/// se ve el prado de arriba a través de la roca (pasto flotando,
/// 2026-12-16).
void main() {
  test('al aire libre la hierba está entera', () {
    expect(grassBuried(deep: 0, cover: 0, depth: -1.7), 0);
    expect(grassBuried(deep: 0, cover: 0, depth: 0), 0);
  });

  test('hondo en la cueva no queda ninguna brizna', () {
    expect(grassBuried(deep: 1, cover: 1, depth: 30), 1);
    // Bajo una entrada (cueva a 8 u, la cáscara aún apagada): igual.
    expect(grassBuried(deep: 0, cover: 1, depth: 8), 1);
  });

  test('en el fondo de un pozo natural, sin techo, tampoco', () {
    expect(grassBuried(deep: 0, cover: 0, depth: 20), 1);
  });

  test('un hoyo del pico o un túnel poco hondo conservan la de afuera', () {
    // El hoyo más hondo del pico (12 u), a cielo abierto.
    expect(grassBuried(deep: 0, cover: 0, depth: 12), 0);
    // Un túnel a 2 u bajo el suelo.
    expect(grassBuried(deep: 0, cover: 1, depth: 2), 0);
  });

  test('se funde: entre los bordes va de 0 a 1 sin saltos', () {
    var last = 0.0;
    for (var d = 0.0; d <= 20; d += 0.25) {
      final k = grassBuried(deep: 0, cover: 1, depth: d);
      expect(k, greaterThanOrEqualTo(last));
      expect(k - last, lessThan(0.2), reason: 'salto a $d u');
      last = k;
    }
  });
}
