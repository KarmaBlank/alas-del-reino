import 'dart:math' as math;

import 'package:alas_del_reino/features/combat/domain/bow.dart';
import 'package:alas_del_reino/features/wildlife/domain/animal_hitbox.dart';
import 'package:alas_del_reino/features/wildlife/domain/game_animals.dart';
import 'package:alas_del_reino/features/wildlife/domain/hunt_loot.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:vector_math/vector_math.dart';

/// Dueño, 2026-12-13: «las flechas no les pegan a ciertos animales» y «el
/// loot del animal no queda donde murió». Planeta de prueba de radio
/// 1000, suelo liso.
void main() {
  const r = 1000.0, dt = 1 / 60;
  final feet = Vector3(0, r, 0);
  final heading = Vector3(0, 0, 1);

  /// Una flecha a tope desde 10 u de costado, a la altura de [aim]:
  /// a qué le pega (la clave del blanco o null si pasa).
  String? shoot(List<ArrowTarget> targets, Vector3 aim) {
    final up = aim.normalized();
    final from = aim + Vector3(10, 0, 0) - up * 0.05;
    final f = ArrowFlight()
      ..shoot(from, ArrowFlight.aimFor(from, aim, 1), 1);
    for (var i = 0; i < 3 * 60; i++) {
      final hits = f.step(dt, ground: (_) => r, targets: targets);
      if (hits.isNotEmpty) return hits.first.key;
      if (f.arrows.isEmpty) return null;
    }
    return null;
  }

  /// El centro del torso: el medio de las esferas de la primera pieza del
  /// cuerpo (las de su altura).
  Vector3 torsoOf(List<ArrowTarget> t) {
    final h = t.first.center.y;
    final row = t.where((s) => (s.center.y - h).abs() < 1e-4).toList();
    return row.fold(Vector3.zero(), (a, s) => a + s.center) /
        row.length.toDouble();
  }

  List<ArrowTarget> targetsOf(AnimalDef d) => [
        for (final (c, rad) in AnimalHitbox.spheres(d, d.length, feet, heading))
          (key: d.name, center: c, radius: rad),
      ];

  for (final d in [...Animals.all, ...Animals.farm]) {
    test('${d.name}: una flecha al cuerpo pega; una por encima pasa', () {
      final t = targetsOf(d);
      expect(t, isNotEmpty);
      final torso = torsoOf(t);
      expect(shoot(t, torso), d.name, reason: 'al centro del cuerpo');
      // El borde de arriba del volumen, en el medio del cuerpo.
      var top = 0.0;
      for (final s in t) {
        final dz = (s.center.z - torso.z).abs();
        if (dz > s.radius || s.center.x.abs() > 1e-6) continue;
        final h = s.center.length - r + math.sqrt(s.radius * s.radius - dz * dz);
        top = math.max(top, h);
      }
      final up = feet.normalized();
      final inside = feet + up * (top - d.length * 0.03) + Vector3(0, 0, torso.z);
      final above = feet + up * (top + d.length * 0.08 + 0.01) +
          Vector3(0, 0, torso.z);
      expect(shoot(t, inside), d.name, reason: 'justo dentro del borde');
      expect(shoot(t, above), isNull, reason: 'por encima del lomo');
    });
  }

  test('el ciervo y el uro: la grupa y el pecho también pegan', () {
    for (final d in [Animals.deer, Animals.aurochs]) {
      final t = targetsOf(d);
      final torso = torsoOf(t);
      for (final z in [-0.3, 0.3]) {
        final p = torso + heading * (z * d.length);
        expect(shoot(t, p), d.name, reason: '${d.name} a ${z}L');
      }
    }
  });

  group('el botín cae donde murió (HuntLoot)', () {
    double ground(Vector3 _) => r;

    test('a ≤ 0,3 u del cuerpo y en el suelo, lejos de donde nació', () {
      // Nació en (0, r, 0) y murió 25 u más allá.
      final body = Vector3(0, r, 25).normalized() * r;
      final spots = HuntLoot.spots(body, 3, ground, seed: 7);
      expect(spots, hasLength(3));
      for (final s in spots) {
        expect(s.distanceTo(body), lessThanOrEqualTo(0.3));
        expect(s.length, closeTo(r, 1e-3));
        expect(s.distanceTo(feet), greaterThan(24));
      }
    });

    test('muerto en el aire cae al suelo de abajo; en el agua, flota', () {
      final air = Vector3(0, r + 3, 10);
      for (final s in HuntLoot.spots(air, 2, ground)) {
        expect(s.length, closeTo(r, 1e-3));
        final below = air.normalized() * r;
        expect(s.distanceTo(below), lessThanOrEqualTo(0.3));
      }
      // El suelo del agua es su superficie (`surfaceRadius`): ahí queda.
      const sea = r + 0.4;
      for (final s in HuntLoot.spots(Vector3(0, r + 0.2, 5), 2, (_) => sea)) {
        expect(s.length, closeTo(sea, 1e-3));
      }
    });
  });
}
