import 'package:alas_del_reino/features/combat/domain/bow.dart';
import 'package:alas_del_reino/features/combat/domain/combat_items.dart';
import 'package:alas_del_reino/features/inventory/domain/recipes.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:vector_math/vector_math.dart';

/// Dueño, 2026-12-15: tiers de arco. La salida depende de la tensión ×
/// el tier y la gravedad actúa siempre.
void main() {
  const r = 1000.0;

  /// Hasta dónde llega (u sobre el suelo) un tiro horizontal desde 0,45 u
  /// de alto (los ojos del viajero) o a 30° hacia arriba.
  double reach(BowTier b, double draw, {double up = 0}) {
    final from = Vector3(0, r + 0.45, 0);
    final dir = (Vector3(1, 0, 0) + Vector3(0, up, 0))..normalize();
    final f = ArrowFlight()..shoot(from, dir, draw, bow: b);
    for (var i = 0; i < 60 * 16; i++) {
      final hits = f.step(1 / 60, ground: (_) => r);
      if (hits.isNotEmpty) {
        final at = hits.first.at;
        return Vector3(at.x, 0, at.z).length;
      }
    }
    return double.infinity;
  }

  test('rústico flojo cae casi al frente; a tope llega lejos pero no tanto',
      () {
    expect(reach(BowTiers.rustic, 0.15), lessThan(1.6));
    final full = reach(BowTiers.rustic, 1, up: 0.577);
    final best = reach(BowTiers.composite, 1, up: 0.577);
    expect(full, greaterThan(60));
    expect(full, lessThan(best * 0.45));
  });

  test('el bueno con poca tensión ya sale disparado y a tope llega muy lejos',
      () {
    expect(reach(BowTiers.composite, 0.15), greaterThan(3.5));
    expect(reach(BowTiers.composite, 0.15),
        greaterThan(reach(BowTiers.rustic, 0.15) * 3));
    expect(reach(BowTiers.composite, 1, up: 0.577), greaterThan(300));
  });

  test('cada tier sale más rápido que el anterior a toda tensión', () {
    for (final d in [0.0, 0.3, 0.6, 1.0]) {
      final v = [for (final b in BowTiers.all) BowTiers.speed(b, d)];
      expect(v[0], lessThan(v[1]));
      expect(v[1], lessThan(v[2]));
    }
  });

  test('a tope, aimFor llega a la mira con cualquier tier', () {
    final from = Vector3(0, r + 0.45, 0);
    final target = Vector3(20, r + 0.4, 3);
    for (final b in BowTiers.all) {
      final f = ArrowFlight()
        ..shoot(from, ArrowFlight.aimFor(from, target, 1, bow: b), 1, bow: b);
      ArrowHit? hit;
      for (var i = 0; i < 600 && hit == null; i++) {
        final h = f.step(1 / 60,
            ground: (_) => r,
            targets: [(key: 'x', center: target, radius: 0.3)]);
        if (h.isNotEmpty) hit = h.first;
      }
      expect(hit?.key, 'x', reason: b.name);
      expect(hit!.arrow.power, b.damage);
    }
  });

  test('las mejoras se hacen en el banco con el arco de antes y el lingote',
      () {
    Recipe of(String id) => Recipes.all.firstWhere((x) => x.result == id);
    final cobre = of(CombatItems.arcoCobre);
    expect(cobre.station, Station.workbench);
    expect(cobre.ingredients[CombatItems.arco], 1);
    expect(cobre.learnedBy, contains('lingote_cobre'));
    final hierro = of(CombatItems.arcoHierro);
    expect(hierro.ingredients[CombatItems.arcoCobre], 1);
    expect(hierro.learnedBy, contains('lingote_hierro'));
    expect(BowTiers.isBow(CombatItems.arcoHierro), isTrue);
  });
}
