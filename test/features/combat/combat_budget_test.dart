import 'package:alas_del_reino/features/combat/data/zone_wall_mesh.dart';
import 'package:alas_del_reino/features/combat/domain/battle_clock.dart';
import 'package:alas_del_reino/features/combat/domain/combat_items.dart';
import 'package:alas_del_reino/features/combat/domain/combatant.dart';
import 'package:alas_del_reino/features/combat/domain/phase_battle.dart';
import 'package:alas_del_reino/features/creatures/domain/creature_family.dart';
import 'package:alas_del_reino/features/creatures/domain/creature_genome.dart';
import 'package:alas_del_reino/features/inventory/domain/item_catalog.dart';
import 'package:alas_del_reino/features/inventory/domain/recipes.dart';
import 'package:flutter_test/flutter_test.dart';

/// Presupuesto de las peleas (`combate.md` §11): la lógica de 3 zonas con
/// 4 salvajes cada una cabe de sobra; la pared es una malla chica.
void main() {
  test('3 zonas × 4 salvajes: el reloj y la regla < 0,05 ms por cuadro', () {
    const numbers = [12, 13, 15, 16, 17, 23, 24, 25, 26, 27];
    final clocks = <BattleClock>[];
    for (var z = 0; z < 3; z++) {
      final wild = [
        for (var i = 0; i < 4; i++)
          Combatant.fromGenome(
            'w$z$i',
            Side.wild,
            CreatureGenome(speciesByNumber(numbers[(z * 4 + i) % 10])!, i + 1),
            level: 4,
          ),
      ];
      final b = PhaseBattle(zoneId: z, wild: wild, firstStrike: z.isEven);
      for (var p = 0; p < 3; p++) {
        b.join(
          'j$p',
          Combatant.fromGenome(
            'c$z$p',
            Side.party,
            CreatureGenome(speciesByNumber(numbers[p])!, 50 + p),
            level: 8,
            owner: 'j$p',
          ),
        );
      }
      b.start();
      clocks.add(BattleClock(b));
    }
    void frame(int f) {
      for (final c in clocks) {
        c.step(1 / 60);
        final t = c.threat;
        if (t != null && c.threatLeft <= 0) c.report(t.player, hit: f.isEven);
        final b = c.battle;
        if (b.playerPhase) {
          for (final p in b.pending) {
            c.submit(p, f % 3 == 0 ? const Defend() : UseTechnique(f % 4));
          }
        }
        b.events.clear();
      }
    }

    for (var f = 0; f < 600; f++) {
      frame(f);
    }
    final sw = Stopwatch();
    final times = <int>[];
    for (var f = 600; f < 4200; f++) {
      sw
        ..reset()
        ..start();
      frame(f);
      sw.stop();
      times.add(sw.elapsedMicroseconds);
    }
    times.sort();
    final median = times[times.length ~/ 2] / 1000;
    expect(median, lessThan(0.05), reason: 'mediana $median ms');
  });

  test('la pared es chica: ≤ 2 000 triángulos', () {
    final ring = ZoneWallMesh.ring(24, 8, List.filled(32, 0));
    expect(ring.triangles, lessThanOrEqualTo(2000));
    expect(ZoneWallMesh.sphere(24).triangles, lessThanOrEqualTo(2000));
  });

  test('recetas de la mesa: espada, arco y flechas', () {
    for (final id in [CombatItems.espada, CombatItems.arco, CombatItems.flecha]) {
      final r = Recipes.byId(id)!;
      expect(r.station, Station.workbench);
      expect(Items.isKnown(id), isTrue);
    }
    final c = Crafting()..learnFrom(Items.cuerda);
    expect(c.known, containsAll([CombatItems.espada, CombatItems.arco]));
    expect(c.learnFrom(CombatItems.arco).map((r) => r.id), contains(CombatItems.flecha));
  });
}
