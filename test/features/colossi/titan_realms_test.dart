import 'dart:math' as math;

import 'package:alas_del_reino/features/colossi/data/colossus_mesh.dart';
import 'package:alas_del_reino/features/colossi/domain/colossus_kinds.dart';
import 'package:alas_del_reino/features/colossi/domain/colossus_plan.dart';
import 'package:alas_del_reino/features/colossi/domain/colossus_walker.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:vector_math/vector_math.dart';

/// Titanes de mar y de cielo (`colosales.md` §12).
void main() {
  const r = 12500.0;
  final from = Vector3(0, 1, 0);
  final to = Vector3(math.sin(6000 / r), math.cos(6000 / r), 0);
  final line = ColossusPlan.skyLine(from, to, r);

  double plazaRadius(ColossusWalker w, ColossusKind k) =>
      (w.center + w.up * ((k.plazaY - ColossusShape.hipHeight) * k.scale))
          .length;

  test('tres reinos y especies de siluetas distintas', () {
    for (final realm in TitanRealm.values) {
      expect(ColossusKind.of(realm).length, greaterThanOrEqualTo(2));
    }
    expect(ColossusKind.of(TitanRealm.tierra).length, 5);
    for (final k in ColossusKind.values) {
      expect(k.fins, k.realm != TitanRealm.tierra, reason: k.name);
      expect(k.plaza, greaterThan(0), reason: k.name);
    }
    // El cono de la caracola sube más que la cúpula a la misma altura.
    expect(
      ColossusKind.caracola.profile(0.5),
      lessThan(math.sqrt(1 - 0.25)),
    );
  });

  test('nada: la plaza 5 u sobre el agua, sin hundirse', () {
    final k = ColossusKind.isla;
    final w = ColossusFloater(
      line,
      (_) => r - 300,
      flies: false,
      seaRadius: r,
      waterY: k.plazaY * k.scale - 5,
      scale: k.scale,
    );
    for (var t = 0; t < 120 * 30; t++) {
      w.update(1 / 30);
      if (t % 30 == 0) {
        expect(plazaRadius(w, k), closeTo(r + 5, 3));
      }
    }
    expect(w.distance, greaterThan(200));
    expect(w.footfalls, isEmpty);
  });

  test('vuela: 700 u sobre el mar y ≥ 450 u sobre una loma', () {
    final k = ColossusKind.manta;
    // Una loma de 600 u de alto en medio de la ruta, suave.
    double ground(Vector3 d) {
      final a = math.acos(d.normalized().dot(from).clamp(-1.0, 1.0)) * r;
      return r - 50 + 650 * math.exp(-math.pow((a - 3000) / 900, 2));
    }

    final w = ColossusFloater(
      line,
      ground,
      flies: true,
      seaRadius: r,
      scale: k.scale,
    );
    var low = double.infinity;
    for (var t = 0; t < 2600 * 30; t++) {
      w.update(1 / 30);
      final body = w.center.length - ColossusShape.hipHeight * k.scale;
      low = math.min(low, body - ground(w.direction));
      if (w.atEnd) break;
    }
    expect(low, greaterThanOrEqualTo(ColossusFloater.skyClear));
    expect(w.atEnd, isTrue);
    expect(
      w.center.length - ColossusShape.hipHeight * k.scale,
      closeTo(r + ColossusFloater.skyHeight, 12),
    );
  });

  test('barato: 60 s de avance barato = 60 s caminando (±1 u)', () {
    ColossusWalker make() => ColossusWalker(line, (_) => r, scale: 1);
    final a = make(), b = make();
    for (var t = 0; t < 30 * 30; t++) {
      a.update(1 / 30);
      b.update(1 / 30);
    }
    for (var t = 0; t < 60 * 30; t++) {
      a.update(1 / 30);
      b.coast(1 / 30);
    }
    expect(b.distance, closeTo(a.distance, 1));
    expect(b.center.distanceTo(a.center), lessThan(5));
    // Al volver acomoda los pies y sigue.
    b.update(1 / 30);
    expect(b.distance, closeTo(a.distance, 1.2));
  });

  test('vuelos del cielo: en línea, 2–8 km, deterministas', () {
    for (var leg = 0; leg < 10; leg++) {
      final route = ColossusPlan.skyNext(from, 42, leg, r);
      expect(route.length, inInclusiveRange(1990, 8010));
      expect(ColossusPlan.skyNext(from, 42, leg, r).points.last,
          route.points.last);
    }
  });

  test('mallas de cada especie: dentro del presupuesto', () {
    for (final k in ColossusKind.values) {
      final near = ColossusMesh(kind: k);
      final far = ColossusMesh(kind: k, reduced: true);
      // ignore: avoid_print
      print(
        '${k.name}: ${near.arrays.triangleCount} cerca, '
        '${far.arrays.triangleCount} lejos',
      );
      // Las de aletas no llevan pies ni garras: algo menos.
      expect(
        near.arrays.triangleCount,
        inInclusiveRange(k.fins ? 3000 : 4000, 20000),
      );
      expect(far.arrays.triangleCount, lessThan(2000));
    }
  });
}
