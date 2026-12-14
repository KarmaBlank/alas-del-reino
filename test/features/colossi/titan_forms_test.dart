import 'dart:math' as math;

import 'package:alas_del_reino/features/colossi/domain/colossus_kinds.dart';
import 'package:alas_del_reino/features/colossi/domain/colossus_plan.dart';
import 'package:alas_del_reino/features/colossi/domain/colossus_walker.dart';
import 'package:alas_del_reino/features/colossi/domain/titan_forms.dart';
import 'package:alas_del_reino/features/creatures/domain/planet_names.dart';
import 'package:flutter_test/flutter_test.dart';

/// `fauna_por_planeta.md` §7: titanes por planeta.
void main() {
  tearDown(() => TitanForms.active = null);

  test('cada planeta tiene de 4 a 6 titanes con los 4 roles', () {
    for (var seed = 1; seed <= 200; seed++) {
      final forms = TitanForms.generate(seed * 7919);
      expect(forms.length, inInclusiveRange(4, 6), reason: 'semilla $seed');
      final roles = {for (final f in forms.values) f.archetype.role};
      expect(roles, TitanRole.values.toSet(), reason: 'semilla $seed');
      // El del pueblo (la ranura del inicio) siempre está y camina.
      expect(forms[ColossusKind.tortuga]?.archetype.role, TitanRole.walker);
      for (final f in forms.values) {
        expect(f.slot.realm, f.look.realm);
        expect(Phonotactics.pronounceable(f.name), isTrue, reason: f.name);
        expect(f.speedScale, inInclusiveRange(0.5, 1.0));
      }
    }
  });

  test('no son todos tortugas: varían los esqueletos entre planetas', () {
    final starts = {
      for (var seed = 1; seed <= 60; seed++)
        TitanForms.generate(seed)[ColossusKind.tortuga]!.archetype,
    };
    expect(starts.length, greaterThanOrEqualTo(3));
    final all = {
      for (var seed = 1; seed <= 60; seed++)
        ...TitanForms.generate(seed).values.map((f) => f.archetype),
    };
    expect(all, TitanArchetype.values.toSet());
  });

  test('determinista por semilla', () {
    final a = TitanForms.generate(424242), b = TitanForms.generate(424242);
    expect(a.keys, b.keys);
    for (final k in a.keys) {
      expect(a[k]!.name, b[k]!.name);
      expect(a[k]!.archetype, b[k]!.archetype);
      expect(a[k]!.dims, b[k]!.dims);
    }
  });

  test('modo clásico: los titanes de siempre', () {
    TitanForms.use(99, classic: true);
    expect(TitanForms.active, isNull);
    for (final k in ColossusKind.values) {
      expect(k.dims, ColossusDims.classic);
      expect(k.scale, k.baseScale);
      expect(k.shellW, k.baseShellW);
      expect(k.label, k.baseLabel);
    }
    expect(ColossusKind.of(TitanRealm.mar), [
      ColossusKind.isla,
      ColossusKind.caracola,
    ]);
    expect(ColossusPlan.landKindsNow, ColossusPlan.landKinds);
  });

  test('en un planeta generado el enum lee la forma del planeta', () {
    TitanForms.use(777001, classic: false);
    final forms = TitanForms.active!;
    for (final k in forms.keys) {
      expect(k.label, forms[k]!.name);
      expect(k.dims, forms[k]!.dims);
    }
    for (final r in TitanRealm.values) {
      expect(ColossusKind.of(r).toSet(), {
        for (final k in forms.keys)
          if (k.realm == r) k,
      });
    }
    expect(ColossusPlan.landKindsNow, isNot(contains(ColossusKind.tortuga)));
  });

  test('cada esqueleto camina con números finitos y pasos lentos', () {
    for (final seed in [1, 2, 3, 777001, 20261214]) {
      for (final f in TitanForms.generate(seed).values) {
        final rest = ColossusWalker.restFrames(f.dims);
        expect(rest.every((v) => v.isFinite), isTrue, reason: f.name);
        // Patas más largas, zancada más larga (y el mismo ritmo pesado).
        expect(f.dims.legScale, greaterThan(0.3));
      }
    }
  });

  test('el lomo que se camina es el que se dibuja (lomos chatos y '
      'segmentados)', () {
    for (final seed in [1, 2, 3, 777001, 20261214]) {
      TitanForms.use(seed, classic: false);
      for (final k in TitanForms.active!.keys) {
        for (var th = 0.1; th < 1.2; th += 0.13) {
          for (var ph = 0.0; ph < 6.2; ph += 0.7) {
            final p = k.domeAt(th, ph);
            final u = k.radial(p.x, p.z);
            expect(u, closeTo(math.sin(th), 1e-4), reason: k.label);
            if (u >= 1 || u <= k.plaza) continue;
            expect(
              k.shellTop(p.x, p.z),
              closeTo(p.y, 1e-3),
              reason: '${k.label} θ $th φ $ph',
            );
          }
        }
      }
    }
  });

  test('modo clásico: cuello, rodillas y lomo de siempre', () {
    expect(ColossusDims.classic.neckPitch, 0.34);
    expect(ColossusDims.classic.kneeOut, 1);
    for (final k in ColossusKind.values) {
      final f = k.form;
      expect(f.generated, isFalse);
      expect(f.backPower, 2);
      expect(f.segments, 0);
      expect(f.flyHeight, isNull);
      expect(f.widthAt(37), 1);
    }
  });

  test('cada esqueleto con su lomo y su postura (no todos tortugas)', () {
    for (var seed = 1; seed <= 80; seed++) {
      for (final f in TitanForms.generate(seed).values) {
        switch (f.archetype) {
          case TitanArchetype.forestBearer:
            // Patas de columna bajo la cadera, cuello alto, lomo chato.
            expect(f.dims.kneeOut, lessThan(0.5));
            expect(f.dims.footX, lessThan(f.dims.hipX * 1.2));
            expect(f.dims.neckPitch, greaterThan(0.6));
            expect(f.backPower, greaterThan(3));
          case TitanArchetype.mountainSerpent:
            expect(f.segments, greaterThan(4));
            expect(f.shellL / f.shellW, greaterThan(2.5));
          case TitanArchetype.digger:
            expect(f.dims.neckPitch, lessThan(0.2));
          case TitanArchetype.cloudWhale || TitanArchetype.skyRay:
            // Bajo las nubes altas.
            expect(f.flyHeight, inInclusiveRange(150, 300));
          case TitanArchetype.conch:
            expect(f.plaza, greaterThan(0.5));
          default:
        }
      }
    }
  });
}
