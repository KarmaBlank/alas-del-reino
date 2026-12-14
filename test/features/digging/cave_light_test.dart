import 'dart:math' as math;

import 'package:alas_del_reino/features/digging/data/cave_light.dart';
import 'package:flutter_test/flutter_test.dart';

/// Luz horneada (`cuevas_v2.md` §13): el llenado de cielo y de bloque.
void main() {
  // Un mundo de prueba: roca bajo z = 0; un pozo de 3 u de ancho baja de
  // la superficie hasta z = −12 y sigue en un túnel horizontal por x
  // hasta x = 60 (lejos de la boca, a oscuras). [dug]: un hueco extra.
  // A 1000 u del centro (el «abajo» de la rejilla es −z, como en el
  // planeta).
  const cell = CaveLight.cell, z0 = 1000.0;
  double world(double x, double y, double zw, {bool dug = false}) {
    final z = zw - z0;
    if (z > 0) return -1;
    final shaft = math.max(x.abs(), y.abs()) - 1.5;
    final tunnel = math.max(math.max(y.abs(), (z + 12).abs()) - 1.5,
        math.max(-x - 1.5, x - 60));
    var d = (shaft <= 0 && z > -13.5) || tunnel <= 0 ? -1.0 : 1.0;
    if (dug && (x - 30).abs() < 1.5 && y.abs() < 1.5 && z > -12 && z < 0) {
      d = -1;
    }
    return d;
  }

  CaveLight bake(double x0, double x1, {bool dug = false}) => CaveLight.bake(
        x0, -3, z0 - 15, x1, 3, z0 + 3,
        density: (x, y, z) => world(x, y, z, dug: dug),
        open: (x, y, z) => z > z0,
      );

  int at(CaveLight l, double x, double y, double z) {
    final (i, j, k) = CaveLight.cellOf(x, y, z + z0);
    return l.lightAt(i, j, k);
  }

  test('el cielo da 15 en la boca y 0 en lo hondo sin fuentes', () {
    final l = bake(-5, 65);
    expect(at(l, 0, 0, 0.5), CaveLight.full, reason: 'sobre la boca');
    // El pozo abierto, entero hasta el fondo (el cielo baja derecho).
    expect(at(l, 0, 0, -11), CaveLight.full);
    // Al doblar por el túnel, 2 menos por celda.
    expect(at(l, 3 * cell, 0, -12), CaveLight.full - 3 * CaveLight.fall);
    // Al fondo del túnel, lejos: nada.
    expect(at(l, 55, 0, -12), 0);
    // La roca maciza: sin luz propia (la de sus vecinas solo en el borde).
    expect(at(l, 30, 0, -6), 0);
  });

  test('un hongo ilumina en un radio de glow / fall celdas', () {
    final (si, sj, sk) = CaveLight.cellOf(45, 0, z0 - 12);
    final l = CaveLight.bake(-5, -3, z0 - 15, 65, 3, z0 + 3,
        density: (x, y, z) => world(x, y, z),
        open: (x, y, z) => z > z0,
        emitters: (_) => [(si, sj, sk)]);
    expect(l.lightAt(si, sj, sk), CaveLight.glow);
    for (var d = 1; d <= 7; d++) {
      final want = math.max(0, CaveLight.glow - CaveLight.fall * d);
      expect(l.lightAt(si + d, sj, sk), want, reason: 'a $d celdas');
    }
    expect(CaveLight.reach(CaveLight.glow), 4);
  });

  test('picar y re-hornear da lo mismo que hornear de cero', () {
    // Antes de picar, en x = 30 hay roca; después, un pozo nuevo con
    // cielo. Hornear la caja otra vez (lo que hace re-mallar
    // la sección) es igual a hornear el mundo picado de cero.
    final before = bake(20, 40);
    expect(at(before, 30, 0, -4.5), 0);
    final again = bake(20, 40, dug: true);
    final fresh = CaveLight.bake(20, -3, z0 - 15, 40, 3, z0 + 3,
        density: (x, y, z) => world(x, y, z, dug: true),
        open: (x, y, z) => z > z0);
    expect(again.sky, fresh.sky);
    expect(again.block, fresh.block);
    // El pozo nuevo, iluminado hasta el fondo, y el túnel a su lado.
    expect(at(again, 30, 0, -4.5), CaveLight.full);
    expect(at(again, 30 + 2 * cell, 0, -12), greaterThan(0));
  });

  test('dos cajas que se pisan ven lo mismo en lo común (las costuras)', () {
    final a = bake(-5, 10), b = bake(5, 20);
    for (var x = 6.0; x < 9; x += cell) {
      for (var z = -14.0; z < 1; z += cell) {
        expect(at(a, x, 0, z), at(b, x, 0, z), reason: 'en ($x, 0, $z)');
      }
    }
  });

  test('el canal del vértice: cielo y bloque de 0 a 1, por el AO', () {
    final l = bake(-5, 65);
    // En la boca, al aire: cielo entero, sin bloque.
    final (s, b) = l.vertex(0, 0, z0 + 0.5, 0, 0, 1);
    expect(s, closeTo(1, 1e-9));
    expect(b, 0);
    // Contra la pared del túnel (la normal hacia la roca): el AO baja.
    final open = l.ao(1, 0, z0 - 12, 0, 0, 1);
    final wall = l.ao(1, 0, z0 - 13.4, 0, 0, -1);
    expect(wall, lessThan(open));
    expect(wall, greaterThanOrEqualTo(CaveLight.aoFloor));
  });
}
