import 'dart:math' as math;

import 'package:alas_del_reino/features/colossi/domain/colossus_kinds.dart';
import 'package:alas_del_reino/features/colossi/domain/colossus_pathfinder.dart';
import 'package:alas_del_reino/features/colossi/domain/colossus_plan.dart';
import 'package:alas_del_reino/features/colossi/domain/colossus_walker.dart';
import 'package:alas_del_reino/features/colossi/domain/titan_forms.dart';
import 'package:alas_del_reino/features/creatures/domain/planet_names.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:vector_math/vector_math.dart';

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
            // Sin patas, angosta hacia las puntas y con su meseta.
            expect(f.segments, greaterThan(4));
            expect(f.dims.legless, isTrue);
            expect(f.shellL / f.shellW, greaterThan(2.5));
            expect(f.widthAt(f.shellL * 0.95), lessThan(0.6));
            expect(f.walkable, lessThan(f.dims.waveStill));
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

  test('la serpiente ondula en S al andar y la meseta no se mueve', () {
    final f = _first(TitanArchetype.mountainSerpent);
    final d = f.dims;
    final w = _walk(
      (r) => ColossusWalker(r, (_) => _r, scale: f.scale, dims: d),
    );
    // Cada vértebra, corrida de costado respecto del cuerpo.
    double side(int j) {
      final o = j * 12, b = ColossusShape.body * 12;
      final p = Vector3(w.frames[o], w.frames[o + 1], w.frames[o + 2]);
      final c = Vector3(w.frames[b], w.frames[b + 1], w.frames[b + 2]);
      final x = Vector3(w.frames[b + 3], w.frames[b + 4], w.frames[b + 5])
        ..normalize();
      return (p - c).dot(x);
    }

    final tips = [side(4), side(11)];
    expect(tips.map((v) => v.abs()).reduce(math.max), greaterThan(5));
    // Las del medio no salen de la meseta.
    for (var i = 0; i < 8; i++) {
      if (d.spineZ(i).abs() <= d.waveStill * d.spineL) {
        expect(side(4 + i).abs(), lessThan(1e-3));
      }
    }
    // Y la piel de la meseta va con el cuerpo.
    expect(d.spineJoint(0), 0);
    expect(d.spineJoint(f.shellL * 0.95), isNot(0));
  });

  test('las aletas de la ballena nunca bajan de −30°', () {
    final f = _first(TitanArchetype.cloudWhale);
    final w = ColossusFloater(
      ColossusPlan.skyLine(
        Vector3(0, 1, 0),
        Vector3(math.sin(3000 / _r), math.cos(3000 / _r), 0),
        _r,
      ),
      (_) => _r - 300,
      flies: true,
      seaRadius: _r - 10,
      scale: f.scale,
      dims: f.dims,
      flyHeight: f.flyHeight ?? ColossusFloater.skyHeight,
    );
    Vector3 axis(int j, int a) => Vector3(
      w.frames[j * 12 + a * 3],
      w.frames[j * 12 + a * 3 + 1],
      w.frames[j * 12 + a * 3 + 2],
    )..normalize();
    for (var i = 0; i < 600; i++) {
      w.update(1 / 30);
      final up = axis(ColossusShape.body, 2);
      for (final leg in [0, 1]) {
        final along = axis(ColossusShape.thigh(leg) + 1, 2);
        final deg = math.asin(along.dot(up).clamp(-1.0, 1.0)) * 180 / math.pi;
        expect(deg, greaterThan(-30));
      }
    }
  });
}

const _r = 12500.0;

/// La primera forma de [a] en las semillas 1…200.
TitanForm _first(TitanArchetype a) {
  for (var seed = 1; seed <= 200; seed++) {
    for (final f in TitanForms.generate(seed).values) {
      if (f.archetype == a) return f;
    }
  }
  throw StateError('sin $a');
}

/// Hace andar a [make] ~40 s por una ruta recta.
ColossusWalker _walk(ColossusWalker Function(ColossusRoute) make) {
  final route = ColossusPlan.skyLine(
    Vector3(0, 1, 0),
    Vector3(math.sin(6000 / _r), math.cos(6000 / _r), 0),
    _r,
  );
  final w = make(route);
  for (var i = 0; i < 1200; i++) {
    w.update(1 / 30);
  }
  return w;
}
