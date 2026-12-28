import 'dart:io';

import 'package:alas_del_reino/features/loop/data/progress_store.dart';
import 'package:alas_del_reino/features/loop/domain/feather_field.dart';
import 'package:alas_del_reino/features/loop/domain/flight_progress.dart';
import 'package:alas_del_reino/features/loop/domain/shrine_field.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:vector_math/vector_math.dart';

void main() {
  const sea = 12500.0;
  // Suelo de prueba: lomas suaves según la dirección.
  double ground(Vector3 d) => sea - 5 + 60 * (d.x * 3).abs() % 40;

  group('FeatherField', () {
    FeatherField field(int seed) => FeatherField(
      seed: seed,
      seaRadius: sea,
      surfaceRadius: ground,
      cloudBottom: sea + 50,
      cloudTop: sea + 170,
    );
    final here = Vector3(0, sea, 0);

    test('misma semilla, mismas plumas; otra semilla, otras', () {
      final a = field(7).near(here, 900);
      final b = field(7).near(here, 900);
      final c = field(8).near(here, 900);
      expect(a.length, greaterThan(10));
      expect([for (final f in a) f.id], [for (final f in b) f.id]);
      expect([for (final f in a) f.id], isNot([for (final f in c) f.id]));
    });

    test('números únicos y cerca del suelo o en las nubes', () {
      final all = field(3).near(here, 1500);
      expect({for (final f in all) f.id}.length, all.length);
      for (final f in all) {
        final h = f.position.length - sea;
        if (f.kind == FeatherKind.cloud) {
          expect(h, inInclusiveRange(50, 170));
        } else {
          final floor = ground(f.position.normalized());
          expect(
            f.position.length - (floor > sea ? floor : sea),
            inInclusiveRange(2, 6),
          );
        }
      }
    });
  });

  test('niveles por plumas', () {
    expect(const FlightProgress(0).level, 1);
    expect(const FlightProgress(9).toNext, 1);
    expect(const FlightProgress(10).level, 2);
    expect(const FlightProgress(60).level, 4);
    expect(const FlightProgress(150).level, 5);
    expect(const FlightProgress(150).toNext, 0);
    expect(const FlightProgress(30).boostScale, closeTo(1.4, 1e-9));
  });

  group('Santuarios', () {
    final shrines = ShrineField(seed: 5, seaRadius: sea, surfaceRadius: ground);

    test('hay santuarios, en tierra, con sus faroles', () {
      final list = shrines.near(Vector3(0, sea, 0), 4000);
      expect(list, isNotEmpty);
      for (final s in list) {
        expect(shrines.byId(s.id), same(s));
        // Los de vuelo, a más de 6 u sobre el mar; los de tierra, a más
        // de 3 (`coop_loop.md` §4.1).
        expect(
          s.position.length,
          greaterThan(sea + (s.kind == ShrineKind.vuelo ? 6 : 3)),
        );
        expect(s.lanterns.length, 3);
        for (final l in s.lanterns) {
          expect(l.distanceTo(s.position), lessThan(60));
        }
      }
    });

    test('faroles: todos casi al mismo tiempo', () {
      final r = LanternRules(3);
      expect(r.light(0, 0), isFalse);
      expect(r.light(1, 2), isFalse);
      expect(r.light(2, 6), isFalse); // el primero ya se apagó
      expect(r.light(0, 7), isTrue);
    });
  });

  test('progreso guardado por planeta', () {
    final dir = Directory.systemTemp.createTempSync('progreso');
    final store = ProgressStore(file: File('${dir.path}/p.json'));
    final p = store.load(42)
      ..feathers.addAll([3, 9])
      ..shrines.add(77)
      ..bonus = 5;
    store.save(42, p);
    final back = store.load(42);
    expect(back.feathers, {3, 9});
    expect(back.shrines, {77});
    expect(back.total, 7);
    expect(store.load(43).total, 0);
    dir.deleteSync(recursive: true);
  });
}
