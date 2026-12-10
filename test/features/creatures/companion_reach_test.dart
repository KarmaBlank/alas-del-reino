import 'package:alas_del_reino/features/creatures/domain/companion_reach.dart';
import 'package:alas_del_reino/features/creatures/domain/creature_family.dart';
import 'package:flutter_test/flutter_test.dart';

/// `criaturas.md` §7.3.9: la que no puede seguirte por donde vas vuelve
/// a descansar sola al pasar su radio; las de medio mixto te siguen.
void main() {
  final all = codexSpecies.where((s) => s.implemented).toList();
  SpeciesDef first(CompanionMedium m) =>
      all.firstWhere((s) => CompanionReach.mediumOf(s) == m);

  test('cada medio tiene especies', () {
    for (final m in CompanionMedium.values) {
      expect(first(m), isNotNull, reason: m.name);
    }
    // Las de agua montables son de agua; las anfibias te siguen.
    for (final s in all) {
      if (s.mount == MountKind.water) {
        expect(CompanionReach.mediumOf(s), CompanionMedium.water);
      }
      if (s.mount == MountKind.amphibious) {
        expect(CompanionReach.mediumOf(s), CompanionMedium.any);
      }
    }
  });

  test('la acuática se guarda si te vas por tierra, no antes', () {
    final s = first(CompanionMedium.water);
    const far = CompanionReach.restAfter + 1;
    expect(CompanionReach.rests(s, overWater: false, dist: far), isTrue);
    expect(CompanionReach.rests(s, overWater: false, dist: 10), isFalse);
    expect(CompanionReach.rests(s, overWater: true, dist: far), isFalse);
  });

  test('la terrestre se guarda si cruzas agua lejos de ella', () {
    final s = first(CompanionMedium.land);
    const far = CompanionReach.restAfter + 1;
    expect(CompanionReach.rests(s, overWater: true, dist: far), isTrue);
    expect(CompanionReach.rests(s, overWater: true, dist: 10), isFalse);
    expect(CompanionReach.rests(s, overWater: false, dist: far), isFalse);
  });

  test('las de medio mixto nunca se guardan solas', () {
    final s = first(CompanionMedium.any);
    for (final water in [false, true]) {
      expect(CompanionReach.rests(s, overWater: water, dist: 500), isFalse);
    }
  });
}
