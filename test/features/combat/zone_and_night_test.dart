import 'package:alas_del_reino/features/combat/domain/combat_net.dart';
import 'package:alas_del_reino/features/combat/domain/fight_zone.dart';
import 'package:alas_del_reino/features/combat/domain/night_stalker.dart';
import 'package:alas_del_reino/features/creatures/domain/creature_state_codec.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:vector_math/vector_math.dart';

void main() {
  final center = Vector3(0, 12500, 0);

  group('Zona de pelea (§3)', () {
    test('radio: 12 + 2 por combatiente, tope 24', () {
      expect(FightZone.radiusFor(2), 16);
      expect(FightZone.radiusFor(10), 24);
    });

    test('dentro y fuera en las tres formas', () {
      final g = FightZone(
        id: 1,
        center: center,
        shape: ZoneShape.ground,
        radius: 16,
      );
      expect(g.contains(center + Vector3(10, 2, 0)), isTrue);
      expect(g.contains(center + Vector3(17, 0, 0)), isFalse);
      expect(g.contains(center + Vector3(0, 9, 0)), isFalse);

      final a = FightZone(
        id: 2,
        center: center,
        shape: ZoneShape.air,
        radius: 16,
      );
      expect(a.contains(center + Vector3(0, 15, 0)), isTrue);
      expect(a.contains(center + Vector3(12, 12, 0)), isFalse);

      final w = FightZone(
        id: 3,
        center: center,
        shape: ZoneShape.water,
        radius: 16,
        waterDepth: 10,
      );
      expect(w.contains(center + Vector3(0, -10, 0)), isTrue);
      expect(w.contains(center + Vector3(0, 7, 0)), isFalse);
    });

    test('una nueva no se abre a menos de 30 u de otra; fundido 0,6 s', () {
      final zones = FightZones();
      final z = zones.open(center, ZoneShape.ground, 16)!;
      expect(
        zones.open(center + Vector3(50, 0, 0), ZoneShape.ground, 16),
        isNull,
      );
      expect(
        zones.open(center + Vector3(70, 0, 0), ZoneShape.ground, 16),
        isNotNull,
      );
      zones.step(0.3);
      expect(z.fade, closeTo(0.5, 1e-9));
      zones.step(0.4);
      expect(z.fade, 1);
      z.opening = false;
      zones.step(0.7);
      expect(zones.byId(z.id), isNull);
      expect(FightZone.fromJson(z.toJson()).toJson(), z.toJson());
    });
  });

  group('Nocturnas (§9)', () {
    test('se acerca, marca 1 s y el tajo cae; esquivar lo evita', () {
      final s = NightStalker('n');
      final me = Vector3(10, 0, 0), player = Vector3.zero();
      var struck = false;
      for (var i = 0; i < 600 && !struck; i++) {
        struck = s.step(1 / 60, me, player, 4, const []);
        me.addScaled(s.desired, 1 / 60);
      }
      expect(struck, isTrue);
      expect(s.hits(player, dodging: false, airborne: false), isTrue);
      expect(s.hits(player, dodging: true, airborne: false), isFalse);
      expect(
        s.hits(player + Vector3(3, 0, 0), dodging: false, airborne: false),
        isFalse,
      );
    });

    test('la luz la mantiene lejos', () {
      final s = NightStalker('n');
      final me = Vector3(10, 0, 0), player = Vector3.zero();
      final lights = [(Vector3.zero(), NightStalker.campfireLight)];
      for (var i = 0; i < 60 * 10; i++) {
        expect(s.step(1 / 60, me, player, 4, lights), isFalse);
        me.addScaled(s.desired, 1 / 60);
      }
      expect(me.length, greaterThan(NightStalker.campfireLight));
    });

    test('la espada la ahuyenta 12 s; lejos te pierde', () {
      final s = NightStalker('n');
      expect(
        s.slash(Vector3(0, 0, 2), Vector3.zero(), Vector3(0, 0, 1)),
        isTrue,
      );
      expect(s.phase, StalkPhase.scared);
      final far = NightStalker('m');
      far.step(1 / 60, Vector3(40, 0, 0), Vector3.zero(), 4, const []);
      expect(far.phase, StalkPhase.lost);
    });
  });

  group('Sala (§10)', () {
    test('salvajes y compañera: ida y vuelta', () {
      final st = WildCreatureState(
        id: 7,
        x: 1.5,
        y: -2,
        z: 3,
        heading: 0.5,
        speed: 2,
        brainState: 3,
        lookTarget: 0,
        topTrust: 40,
        flags: 2,
      );
      final msg = CombatNet.wilds(
        [1, 2, 3],
        [(key: '12:0', species: 13, seed: 99, state: st)],
      );
      final (origin, list) = CombatNet.readWilds(msg);
      expect(origin, [1, 2, 3]);
      expect(list.single.key, '12:0');
      expect(list.single.species, 13);
      expect(list.single.state.x, closeTo(1.5, 1 / 64));
      final c = CompanionSnapshot(
        species: 13,
        seed: 5,
        mode: 1,
        dx: 1,
        dy: 0,
        dz: -2,
        heading: 0,
      );
      expect(CombatNet.readCompanion(CombatNet.companion(c)).seed, 5);
    });
  });
}
