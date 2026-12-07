import 'package:alas_del_reino/features/building/domain/build_state.dart';
import 'package:alas_del_reino/features/building/domain/plants.dart';
import 'package:alas_del_reino/features/creatures/domain/creature_family.dart';
import 'package:alas_del_reino/features/farm/domain/farm_authority.dart';
import 'package:alas_del_reino/features/farm/domain/farm_state.dart';
import 'package:alas_del_reino/features/farm/domain/helper_jobs.dart';
import 'package:alas_del_reino/features/farm/domain/plots.dart';
import 'package:alas_del_reino/features/fishing/domain/fish_catalog.dart';
import 'package:alas_del_reino/features/inventory/domain/item_catalog.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:vector_math/vector_math.dart';

void main() {
  group('oficios (§9.1)', () {
    test('salen del elemento y la forma; puede haber dos', () {
      expect(
          HelperJobs.of(
              elements: [CreatureElement.water],
              mount: MountKind.water,
              aquatic: true,
              size: 0.3),
          {FarmJob.water, FarmJob.fish});
      expect(
          HelperJobs.of(
              elements: [CreatureElement.plant, CreatureElement.stone],
              mount: MountKind.none,
              aquatic: false,
              size: 0.2),
          {FarmJob.cultivate, FarmJob.mine});
      // Las grandes cargan aunque no se monten; el ave no.
      expect(
          HelperJobs.of(
              elements: [CreatureElement.fire],
              mount: MountKind.none,
              aquatic: false,
              size: 0.8),
          {FarmJob.carry});
      expect(
          HelperJobs.of(
              elements: [CreatureElement.wind],
              mount: MountKind.air,
              aquatic: false,
              size: 0.4),
          isEmpty);
      expect(HelperJobs.describe({FarmJob.fish, FarmJob.water}).map((d) => d.job),
          ['Regar', 'Pescar']);
    });

    test('el nivel rinde más y el vínculo da tiradas extra', () {
      expect(HelperJobs.scale(1), 1);
      expect(HelperJobs.scale(50), closeTo(1.98, 1e-9));
      var low = 0, high = 0, glassLow = 0, glassHigh = 0;
      for (var r = 0; r < 600; r++) {
        final a = HelperJobs.mineTrip(1, 0, r * 7919);
        final b = HelperJobs.mineTrip(50, 5, r * 7919);
        low += a['piedra']!;
        high += b['piedra']!;
        expect(a['piedra'], inInclusiveRange(2, 4));
        glassLow += a['cristal'] ?? 0;
        glassHigh += b['cristal'] ?? 0;
        for (final k in b.keys) {
          expect(Items.isKnown(k), isTrue, reason: k);
        }
      }
      expect(high / low, closeTo(1.98, 0.05));
      expect(glassHigh, greaterThan(glassLow));
      // ~1 de cada 3 vueltas trae cristal.
      expect(glassLow / 600, closeTo(1 / 3, 0.08));
    });

    test('pescar: un pez del agua de la base, nada sin agua', () {
      expect(HelperJobs.fishTrip(null, 1, 5, night: false), isEmpty);
      final f = HelperJobs.fishTrip(FishWater.bay, 1, 12345, night: false);
      expect(f.values.single, 1);
      expect(FishCatalog.isFish(f.keys.single), isTrue);
      expect(Items.isKnown(f.keys.single), isTrue);
    });

    test('vínculo: +1 cada 10 vueltas', () {
      expect(HelperJobs.bondFrom(0, 9), 0);
      expect(HelperJobs.bondFrom(9, 10), 1);
      expect(HelperJobs.bondFrom(5, 31), 3);
    });
  });

  group('en la base', () {
    late BuildState build;
    late FarmState state;
    late FarmAuthority host;
    setUp(() {
      build = BuildState();
      build.bases[1] =
          BuildBase(1, Vector3(0, 100, 0), Vector3(0, 1, 0), 'Prueba');
      state = FarmState();
      host = FarmAuthority(state, () => build);
      final keys = [for (var i = 0; i < 3; i++) PlotRules.key(i, 0)];
      state.apply(host.decide({'k': 'arar', 'b': 1, 'c': keys},
          now: 0, who: 'yo')!);
      state.apply(host.decide(
          {'k': 'sembrar', 'b': 1, 'c': keys, 'p': 'nabo_claro', 'n': 3},
          now: 0, who: 'yo')!);
    });

    test('riega lo sembrado y no hace nada si no toca', () {
      expect(host.decide({'k': 'ayudar', 'b': 1}, now: 10, who: 'yo'), isNull);
      final c = host.decide({'k': 'ayudar', 'b': 1, 'regar': true},
          now: 10, who: 'yo')!;
      state.apply(c);
      for (final p in state.plotsOf(1).values) {
        expect(p.wetAt(20), isTrue);
      }
    });

    test('cultiva: cosecha, vuelve a sembrar y lo demás es de quien pide', () {
      final ripe = Plants.of('nabo_claro')!.growSec * 4;
      final c = host.decide({'k': 'ayudar', 'b': 1, 'cultivar': 1},
          now: ripe, who: 'yo')!;
      final fx = state.apply(c, me: 'yo');
      expect(fx.gained, isNotEmpty);
      for (final p in state.plotsOf(1).values) {
        expect(p.plant, 'nabo_claro');
        expect(p.ripe(ripe + 1), isFalse);
      }
      final copy = FarmState()..loadJson(state.toJson());
      expect(copy.toJson().toString(), state.toJson().toString());
    });
  });
}
