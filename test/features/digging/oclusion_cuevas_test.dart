import 'dart:typed_data';

import 'package:alas_del_reino/features/digging/data/dig_chunk_mesher.dart';
import 'package:flutter_test/flutter_test.dart';

/// La oclusión por conectividad (`cuevas_v2.md` §5): qué lados de una
/// sección se unen por aire.
void main() {
  // Una rejilla de 6 × 6 × 6 puntos, toda de roca, y un túnel a mano.
  const n = 6;
  Float64List rock() => Float64List(n * n * n)..fillRange(0, n * n * n, 1);
  void air(Float64List f, int p, int q, int l) => f[(l * n + q) * n + p] = -1;
  int linksOf(Float64List f) => DigLinks.of(f, n, 0, n - 1, 0, n - 1, 0, n - 1);

  test('toda roca: nada se une', () {
    expect(linksOf(rock()), DigLinks.none);
  });

  test('toda aire: todo se une con todo', () {
    final f = Float64List(n * n * n)..fillRange(0, n * n * n, -1);
    expect(linksOf(f), DigLinks.all);
  });

  test('un túnel recto en i une lowI con highI y con nada más', () {
    final f = rock();
    for (var p = 0; p < n; p++) {
      air(f, p, 2, 2);
    }
    final links = linksOf(f);
    expect(DigLinks.joins(links, 0, 1), isTrue);
    expect(DigLinks.joins(links, 1, 0), isTrue);
    for (var b = 2; b < 6; b++) {
      expect(DigLinks.joins(links, 0, b), isFalse, reason: 'lado $b');
    }
  });

  test('un codo une el lado de abajo con highJ', () {
    final f = rock();
    for (var l = 0; l <= 3; l++) {
      air(f, 2, 2, l);
    }
    for (var q = 2; q < n; q++) {
      air(f, 2, q, 3);
    }
    final links = linksOf(f);
    expect(DigLinks.joins(links, 4, 3), isTrue);
    expect(DigLinks.joins(links, 4, 5), isFalse);
    expect(DigLinks.joins(links, 0, 1), isFalse);
  });

  test('dos bolsas separadas no se unen entre sí', () {
    final f = rock();
    for (var p = 0; p < 2; p++) {
      air(f, p, 1, 1); // toca lowI
    }
    for (var p = 4; p < n; p++) {
      air(f, p, 4, 4); // toca highI
    }
    final links = linksOf(f);
    expect(DigLinks.joins(links, 0, 1), isFalse);
  });

  test('cada bolsa que toca un lado lo une consigo mismo', () {
    final f = rock();
    air(f, 0, 3, 3);
    expect(DigLinks.joins(linksOf(f), 0, 0), isTrue);
  });
}
