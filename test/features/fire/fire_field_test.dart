import 'package:alas_del_reino/features/fire/domain/fire_field.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:vector_math/vector_math.dart';

/// `fuego.md` §7: el fuego por celdas, en un planeta de prueba de radio
/// 1000 (cerca del polo +Y el suelo es casi un plano XZ).
void main() {
  const r = 1000.0;
  Vector3 toGround(Vector3 p) => p.normalized()..scale(r);
  final origin = Vector3(0, r, 0);

  FireField field(FireFuel Function(Vector3 g) fuel, {int seed = 7}) =>
      FireField(seed: seed, fuelAt: fuel, toGround: toGround);

  /// Cuántas celdas ardieron en total (quemadas + ardiendo) tras [secs].
  int burn(FireField f, double secs, {double rain = 0}) {
    for (var t = 0.0; t < secs; t += 0.1) {
      f.update(0.1, rain: rain);
      expect(f.burning.length, lessThanOrEqualTo(FireField.maxActive));
    }
    return f.burned.length + f.burning.length;
  }

  test('el pasto verde se apaga a pocos saltos', () {
    for (final seed in [1, 2, 3, 4, 5]) {
      final f = field((_) => FireFuel.grass, seed: seed);
      expect(f.ignite(origin), isTrue);
      final n = burn(f, 60);
      expect(f.active, isFalse, reason: 'semilla $seed');
      expect(n, lessThan(40), reason: 'semilla $seed');
      // Nada a más de 3 saltos (más la diagonal) del origen.
      for (final b in f.burned.values) {
        expect(b.center.distanceTo(origin),
            lessThan(FireField.cell * 1.42 * (FireField.grassHops + 0.5)));
      }
    }
  });

  test('el pasto seco se propaga mucho más que el verde', () {
    var green = 0, dry = 0;
    for (final seed in [1, 2, 3]) {
      final g = field((_) => FireFuel.grass, seed: seed)..ignite(origin);
      final d = field((_) => FireFuel.dryGrass, seed: seed)..ignite(origin);
      green += burn(g, 40);
      dry += burn(d, 40);
    }
    expect(dry, greaterThan(green * 4));
  });

  test('un árbol arde más que el pasto', () {
    final f = field((g) =>
        g.distanceTo(origin) < 0.3 ? FireFuel.tree : FireFuel.none)
      ..ignite(origin);
    burn(f, 13);
    expect(f.active, isTrue);
    burn(f, 2);
    expect(f.active, isFalse);
    final g = field((g) =>
        g.distanceTo(origin) < 0.3 ? FireFuel.grass : FireFuel.none)
      ..ignite(origin);
    burn(g, 3.2);
    expect(g.active, isFalse);
  });

  test('no cruza el agua', () {
    // Pasto seco, una franja de agua de 3 u y más pasto seco del otro lado.
    final f = field((g) => g.x > 3 && g.x < 6 ? FireFuel.none : FireFuel.dryGrass)
      ..ignite(origin);
    burn(f, 120);
    for (final b in [...f.burned.values.map((b) => b.center),
      ...f.burning.values.map((c) => c.center)]) {
      expect(b.x, lessThan(6));
    }
  });

  test('la lluvia lo frena y, fuerte, no deja prender', () {
    var dry = 0, wet = 0;
    for (final seed in [1, 2, 3]) {
      dry += burn(field((_) => FireFuel.dryGrass, seed: seed)..ignite(origin), 30);
      final w = field((_) => FireFuel.dryGrass, seed: seed)
        ..ignite(origin, rain: 0.5);
      wet += burn(w, 30, rain: 0.5);
    }
    expect(wet * 3, lessThan(dry));
    final f = field((_) => FireFuel.dryGrass);
    expect(f.ignite(origin, rain: 0.7), isFalse);
  });

  test('el tope de celdas que arden se respeta', () {
    final f = field((_) => FireFuel.dryGrass)..ignite(origin);
    burn(f, 90);
    expect(f.burned.length, lessThanOrEqualTo(FireField.maxBurned));
  });

  test('lo quemado no vuelve a prender hasta recuperarse', () {
    final f = field((g) =>
        g.distanceTo(origin) < 0.3 ? FireFuel.grass : FireFuel.none)
      ..ignite(origin);
    burn(f, 5);
    expect(f.active, isFalse);
    expect(f.ignite(origin), isFalse);
    burn(f, FireField.recover - 10);
    expect(f.ignite(origin), isFalse);
    burn(f, 15);
    expect(f.burned, isEmpty);
    expect(f.ignite(origin), isTrue);
  });

  test('la misma semilla da el mismo fuego; toJson lo reproduce', () {
    final a = field((_) => FireFuel.dryGrass, seed: 11)..ignite(origin);
    final b = field((_) => FireFuel.dryGrass, seed: 11)..ignite(origin);
    burn(a, 12);
    burn(b, 12);
    expect(a.toJson().toString(), b.toJson().toString());
    // A medio fuego: se guarda, se carga en otro y siguen igual.
    final c = field((_) => FireFuel.dryGrass, seed: 11)
      ..loadJson(a.toJson());
    burn(a, 10);
    burn(c, 10);
    expect(c.toJson().toString(), a.toJson().toString());
  });

  test('es barato: un paso con el tope lleno', () {
    final f = field((_) => FireFuel.dryGrass)..ignite(origin);
    while (f.burning.length < FireField.maxActive) {
      f.update(FireField.tick);
    }
    final sw = Stopwatch()..start();
    for (var i = 0; i < 200; i++) {
      f.update(FireField.tick);
    }
    sw.stop();
    // `fuego.md` §3: < 0,1 ms por paso (margen por la carga de la PC).
    expect(sw.elapsedMicroseconds / 200, lessThan(500));
  });
}
