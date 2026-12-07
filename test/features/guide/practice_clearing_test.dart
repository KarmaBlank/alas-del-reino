import 'dart:math' as math;

import 'package:alas_del_reino/features/guide/domain/practice_clearing.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:vector_math/vector_math.dart';

const _r = 12500.0;

/// Distancia por la superficie entre dos puntos (u).
double _arc(Vector3 a, Vector3 b) =>
    math.acos(a.normalized().dot(b.normalized()).clamp(-1.0, 1.0)) * _r;

/// La misma dirección (vector_math es float32: ~1 u a este radio).
bool _same(Vector3 a, Vector3 b) =>
    (a.normalized() - b.normalized()).length < 1e-4;

void main() {
  final start = Vector3(0.3, 0.8, 0.52).normalized() * _r;

  ClearingLayout find(
    int seed, {
    double Function(Vector3)? surface,
    bool Function(Vector3)? water,
  }) =>
      PracticeClearing.find(
        start: start,
        seed: seed,
        surface: surface ?? (_) => _r,
        water: water ?? (_) => false,
      );

  test('la misma semilla da el mismo claro; otra, otro', () {
    final a = find(42).center, b = find(42).center, c = find(7).center;
    expect((a - b).length, lessThan(1e-6));
    expect((a - c).length, greaterThan(1));
  });

  test('entre 12 y 24 u del inicio', () {
    for (var seed = 0; seed < 30; seed++) {
      for (final d in PracticeClearing.candidates(start, seed)) {
        final s = _arc(start, d * _r);
        expect(s, inInclusiveRange(11.5, 24.5));
      }
    }
  });

  test('salta el agua y la pendiente fuerte', () {
    final cands = PracticeClearing.candidates(start, 3);
    final bad = cands.take(5).toList();
    // Los 2 primeros son agua; los 3 siguientes, un montículo empinado.
    final l = find(
      3,
      water: (d) => bad.take(2).any((b) => _same(b, d)),
      surface: (d) =>
          bad.skip(2).any((b) => _arc(b, d) < 1) ? _r + 5 : _r,
    );
    expect(bad.any((b) => _same(b, l.center)), isFalse);
    expect(_same(l.center, cands[5]), isTrue);
  });

  test('prefiere un claro a la vista: una loma en medio lo descarta', () {
    final cands = PracticeClearing.candidates(start, 3);
    final first = cands.first;
    // Una loma de 3 u a mitad de camino hacia el primero.
    final mid = (start.normalized() + first).normalized();
    double hill(Vector3 d) => _arc(mid, d) < 2 ? _r + 3 : _r;
    expect(PracticeClearing.inSight(start, first, hill), isFalse);
    expect(PracticeClearing.inSight(start, first, (_) => _r), isTrue);
    final l = find(3, surface: hill);
    expect(_same(l.center, first), isFalse);
    expect(PracticeClearing.inSight(start, l.center.normalized(), hill),
        isTrue);
    // Si ninguno se ve, el primero en tierra y plano igual.
    final all = find(3, surface: (d) => _arc(start, d) > 1 && _arc(start, d) < 5
        ? _r + 4
        : _r);
    expect(_same(all.center, first), isTrue);
  });

  test('sin candidato bueno, el inicio', () {
    final l = find(1, water: (_) => true);
    expect(_same(l.center, start), isTrue);
  });

  test('elige el más plano (no el primero que sirve)', () {
    final cands = PracticeClearing.candidates(start, 3);
    // Un montículo suave (~10°) en cada candidato, salvo los de la
    // dirección del 7.
    final flat = cands[7];
    final bumps = [
      for (var i = 0; i < cands.length; i++)
        if (i % 8 != 7) cands[i],
    ];
    double slope(Vector3 d) {
      var h = 0.0;
      for (final c in bumps) {
        h = math.max(h, 0.18 * (6 - _arc(c, d)));
      }
      return _r + h;
    }
    final l = find(3, surface: slope);
    // Uno de la dirección plana (el 7 o los de más afuera), no el 0.
    expect(_same(l.center, cands.first), isFalse);
    expect(
        [for (var i = 7; i < cands.length; i += 8) cands[i]]
            .any((c) => _same(c, l.center)),
        isTrue);
    expect(PracticeClearing.slopeAt(flat, slope),
        lessThan(PracticeClearing.slopeAt(cands.first, slope)));
  });

  test('las piezas, juntas: todo a ≤ 6 u del armero, de cara al inicio',
      () {
    final l = find(5);
    final toStart = start - l.center;
    expect(l.forward.dot(toStart.normalized()), greaterThan(0.99));
    expect((l.dummyA - l.rack).length, closeTo(2.5, 1e-3));
    expect((l.dummyB - l.rack).length, closeTo(2.5, 1e-3));
    expect((l.armDummy - l.rack).length, closeTo(3.5, 1e-3));
    expect((l.target - l.rack).length, closeTo(5.5, 1e-3));
    expect(l.forward.dot(l.up).abs(), lessThan(1e-6));
    expect(l.side.dot(l.forward).abs(), lessThan(1e-6));
  });
}
