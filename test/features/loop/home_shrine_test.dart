import 'package:alas_del_reino/features/guide/data/practice_site.dart';
import 'package:alas_del_reino/features/loop/data/home_shrine.dart';
import 'package:alas_del_reino/features/loop/domain/shrine_field.dart';
import 'package:alas_del_reino/features/planet/domain/planet_config.dart';
import 'package:alas_del_reino/features/planet/domain/terrain_sampler.dart';
import 'package:flutter_test/flutter_test.dart';

/// El santuario del inicio (`santuarios_y_mazmorras.md` §1.1).
void main() {
  for (final seed in [42, 7, 1234, 99, 2026]) {
    test('semilla $seed: a ~1 min del inicio, en llano y a la vista', () {
      final s = TerrainSampler(PlanetConfig(seed: seed));
      double ground(d) => s.surfaceRadius(d.x, d.y, d.z);
      PracticeSite.of(s);
      final watch = Stopwatch()..start();
      final at = HomeShrine.of(s);
      final ms = watch.elapsedMilliseconds;
      expect(at, isNotNull);
      final start = PracticeSite.startOf(s);
      final far = at!.distanceTo(start);
      expect(far, inInclusiveRange(140, 330));

      final field = ShrineField(
        seed: seed,
        seaRadius: s.config.radius,
        surfaceRadius: ground,
        homeSpot: at,
      );
      final first = field.near(start, 300).firstWhere((x) => x.position == at);
      expect(first.kind, ShrineKind.tierra);
      // Se encuentra por su id (coop y guardado).
      final c = ShrineField.homeCell;
      expect(first.id, ShrineField.idOf(c, c, c));
      expect(field.at(c, c, c), same(first));
      expect(field.byId(first.id), same(first));

      final up = start.normalized();
      final eye = start + up * 0.3;
      final top = at + at.normalized() * ShrineRings.height;
      var hidden = 0;
      for (var i = 1; i < 60; i++) {
        final q = eye + (top - eye) * (i / 60);
        if (ground(q.normalized()) > q.length) hidden++;
      }
      expect(hidden, 0, reason: 'un cerro tapa los anillos');
      // ignore: avoid_print
      print(
        'semilla $seed: ${far.toStringAsFixed(0)} u, '
        '${(far / 4.2).toStringAsFixed(0)} s corriendo, buscarlo $ms ms',
      );
    });
  }
}
