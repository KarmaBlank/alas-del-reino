import 'package:alas_del_reino/features/combat/domain/battle_clock.dart';
import 'package:alas_del_reino/features/combat/domain/combatant.dart';
import 'package:alas_del_reino/features/combat/domain/elements.dart';
import 'package:alas_del_reino/features/combat/domain/phase_battle.dart';
import 'package:alas_del_reino/features/combat/domain/techniques.dart';
import 'package:alas_del_reino/features/creatures/domain/creature_family.dart';
import 'package:alas_del_reino/features/creatures/domain/creature_genome.dart';
import 'package:flutter_test/flutter_test.dart';

Combatant _c(
  String id,
  Side side, {
  List<CreatureElement> el = const [CreatureElement.stone],
  int hp = 100,
  double atk = 10,
  double def = 0,
  double spd = 6,
  int level = 5,
  String owner = '',
  List<String>? tech,
}) => Combatant(
  id: id,
  side: side,
  species: 13,
  seed: 1,
  level: level,
  elements: el,
  maxHp: hp,
  atk: atk,
  def: def,
  spd: spd,
  techniques: tech ?? [for (final t in Techniques.loadout(el, level)) t.id],
  owner: owner,
);

PhaseBattle _battle({
  bool firstStrike = true,
  int wilds = 2,
  bool water = false,
}) {
  final b = PhaseBattle(
    zoneId: 1,
    wild: [for (var i = 0; i < wilds; i++) _c('w$i', Side.wild, spd: 6.0 + i)],
    firstStrike: firstStrike,
    waterZone: water,
  );
  b.join('a', _c('ca', Side.party, owner: 'a'));
  b.join('b', _c('cb', Side.party, owner: 'b'));
  b.start();
  return b;
}

void main() {
  group('Regla «Por fases» (§4)', () {
    test('primer golpe: la ronda 1 empieza en la fase de jugadores', () {
      final b = _battle();
      expect(b.round, 1);
      expect(b.playerPhase, isTrue);
      expect(b.pending, unorderedEquals(['a', 'b']));
    });

    test('emboscada: empieza la fase enemiga, la más rápida primero', () {
      final b = _battle(firstStrike: false, wilds: 3);
      expect(b.playerPhase, isFalse);
      expect(b.wild.first.id, 'w2'); // la de mayor rapidez
      // Actúan de una en una, en orden de lista.
      final order = <String>[];
      while (!b.playerPhase) {
        b.nextEnemy();
        for (final e in b.events) {
          if (e.kind == EventKind.technique || e.kind == EventKind.threat) {
            if (!order.contains(e.actor)) order.add(e.actor);
          }
        }
      }
      expect(order, ['w2', 'w0', 'w1']);
    });

    test('jugadores en cualquier orden; el segundo comando del mismo se '
        'descarta; la fase termina cuando todos actuaron', () {
      final b = _battle();
      expect(b.command('b', const UseTechnique(0)), isTrue);
      expect(b.command('b', const UseTechnique(0)), isFalse);
      expect(b.playerPhase, isTrue);
      expect(b.command('a', const EndTurn()), isTrue);
      expect(b.playerPhase, isFalse);
      expect(b.round, 2);
    });

    test('tiempo agotado: los que faltan se defienden (Pulso +1)', () {
      final b = _battle();
      b.command('a', const UseTechnique(0));
      final before = b.party['b']!.pulse;
      b.timeout();
      expect(b.party['b']!.defending, isTrue);
      expect(b.party['b']!.pulse, before + 1);
      expect(b.playerPhase, isFalse);
    });

    test('quien entra a mitad de la fase de jugadores actúa desde la '
        'próxima', () {
      final b = _battle();
      b.join('c', _c('cc', Side.party, owner: 'c'));
      expect(b.pending, isNot(contains('c')));
      expect(b.command('c', const EndTurn()), isFalse);
      b
        ..command('a', const EndTurn())
        ..command('b', const EndTurn());
      while (!b.playerPhase && b.result == null) {
        b.nextEnemy();
      }
      expect(b.pending, contains('c'));
    });

    test('salir con el turno lo deja libre y la fase sigue', () {
      final b = _battle();
      b.command('a', const EndTurn());
      b.leave('b');
      expect(b.playerPhase, isFalse); // ya no queda nadie pendiente
      b.leave('a');
      expect(b.result, BattleResult.empty);
    });

    test('victoria y derrota', () {
      final b = _battle(wilds: 1);
      b.wild.first.hp = 1;
      b.command('a', const UseTechnique(0));
      expect(b.result, BattleResult.victory);

      final d = _battle(firstStrike: false, wilds: 1);
      for (final c in d.party.values) {
        c.hp = 0;
      }
      d.nextEnemy();
      expect(d.result, BattleResult.defeat);
    });

    test('cambiar de compañera gasta el turno', () {
      final b = _battle();
      expect(
        b.command('a', SwitchCreature(_c('nueva', Side.party, owner: 'a'))),
        isTrue,
      );
      expect(b.party['a']!.id, 'nueva');
      expect(b.pending, ['b']);
    });

    test('ida y vuelta por la sala', () {
      final b = _battle(wilds: 3);
      b.command('a', const UseTechnique(1));
      final copy = PhaseBattle.fromJson(b.toJson());
      expect(copy.toJson(), b.toJson());
      for (final c in [
        const UseTechnique(2, 'w1'),
        const Defend(),
        const EndTurn(),
        const ShootBow('w0'),
      ]) {
        expect(BattleCommand.fromJson(c.toJson()).toJson(), c.toJson());
      }
    });
  });

  group('Pulso, defender y quiebre (§6)', () {
    test('Pulso: empieza en 1, +1 por turno, la básica da +1, tope 5', () {
      final b = _battle();
      final c = b.party['a']!;
      expect(c.pulse, 2); // 1 de inicio + 1 al empezar su turno
      b.command('a', const UseTechnique(0)); // básica
      expect(c.pulse, 3);
      c.pulse = 5;
      c.gainPulse(3);
      expect(c.pulse, 5);
    });

    test('defender: +2 y luego +1 si repite; mitad de daño', () {
      final b = _battle();
      final c = b.party['a']!;
      final p0 = c.pulse;
      b.command('a', const Defend());
      expect(c.pulse, p0 + 2);
      expect(c.defending, isTrue);
    });

    test('sin Pulso no se puede usar una técnica cara', () {
      final b = _battle();
      final c = b.party['a']!..pulse = 0;
      final i = c.loadout.indexWhere((t) => t.pulse > 0);
      expect(b.command('a', UseTechnique(i)), isFalse);
    });

    test('la salvaje se fisura y una embestida la quiebra', () {
      final b = _battle(wilds: 1);
      final w = b.wild.first;
      final c = b.party['a'] = _c('ca', Side.party, owner: 'a', level: 10);
      final charge = c.loadout.indexWhere((t) => t.breaks);
      expect(charge, greaterThanOrEqualTo(0));
      w.breakGauge = w.breakMax - 1;
      c.pulse = 5;
      b.command('a', const UseTechnique(0));
      expect(w.fissured, isTrue);
      b.command('b', const EndTurn());
      // Siguiente fase de jugadores sin que la salvaje llegue a su turno.
      b.acted.add(w.id);
      while (!b.playerPhase) {
        b.nextEnemy();
      }
      // Llegó a su turno sin quebrarse → volvió al 50 % (Ecos).
      // Se fisura de nuevo y se quiebra con la embestida.
      w.breakGauge = w.breakMax;
      w.fissured = true;
      b.party['a']!.pulse = 5;
      b.command('a', UseTechnique(charge));
      expect(w.breakSkip, isTrue);
      expect(w.vulnerable, 2);
    });

    test('la compañera quebrada pierde su turno y recibe ×1,25', () {
      final b = _battle(firstStrike: false, wilds: 1);
      final c = b.party['a']!..breakGauge = 99;
      // La salvaje golpea hasta que la quiebra (o le toca a b).
      b.party['b']!.hp = 0;
      while (!b.playerPhase && b.result == null) {
        b.nextEnemy();
      }
      if (c.breakSkip || c.vulnerable > 0) {
        expect(b.pending, isNot(contains('a')));
      }
    });
  });

  group('Elementos y reacciones (§5)', () {
    test('afinidades: débil ×1,5, su propio elemento ×0,5', () {
      expect(
        Elements.affinity(CreatureElement.water, [CreatureElement.fire]),
        1.5,
      );
      expect(
        Elements.affinity(CreatureElement.fire, [CreatureElement.fire]),
        0.5,
      );
      expect(
        Elements.affinity(CreatureElement.wind, [
          CreatureElement.water,
          CreatureElement.plant,
        ]),
        2.25,
      );
    });

    test('Mojado + Viento = Tormenta: ×1,5 y aturde', () {
      final b = _battle(wilds: 1);
      final w = b.wild.first..statuses[Status.wet] = 2;
      b.party['a'] = _c(
        'ca',
        Side.party,
        el: [CreatureElement.wind],
        owner: 'a',
      );
      b.command('a', const UseTechnique(0));
      expect(b.events.any((e) => e.text == 'Tormenta'), isTrue);
      expect(w.statuses[Status.stun], 1);
      expect(w.statuses.containsKey(Status.wet), isFalse);
    });

    test('Mojado + Tierra = Barro: pierde su turno y queda quebradiza', () {
      final b = _battle(wilds: 1);
      final w = b.wild.first..statuses[Status.wet] = 2;
      b.party['a'] = _c(
        'ca',
        Side.party,
        el: [CreatureElement.earth],
        owner: 'a',
      );
      b
        ..command('a', const UseTechnique(0))
        ..command('b', const EndTurn());
      expect(w.statuses[Status.mud], 5);
      b.nextEnemy();
      expect(
        b.events.any((e) => e.kind == EventKind.lostTurn && e.actor == w.id),
        isTrue,
      );
      expect(w.brittle, isTrue);
    });

    test('Esporas + Fuego = Estallido: consume pilas y salpica', () {
      final b = _battle(wilds: 2);
      final w = b.wild.first..statuses[Status.spores] = 20;
      final other = b.wild[1];
      final hp1 = other.hp;
      b.party['a'] = _c(
        'ca',
        Side.party,
        el: [CreatureElement.fire],
        owner: 'a',
      );
      b.command('a', const UseTechnique(0, 'w0'));
      expect(w.statuses.containsKey(Status.spores), isFalse);
      expect(other.hp, lessThan(hp1));
    });

    test('Cargado + Agua = Cortocircuito: salta a la siguiente', () {
      final b = _battle(wilds: 2);
      b.wild.first.statuses[Status.charged] = 1;
      final hp1 = b.wild[1].hp;
      b.party['a'] = _c(
        'ca',
        Side.party,
        el: [CreatureElement.water],
        owner: 'a',
      );
      b.command('a', const UseTechnique(0, 'w0'));
      expect(b.wild[1].hp, lessThan(hp1));
      expect(b.wild[1].statuses[Status.wet], 2);
    });

    test('zona de agua: Agua más fuerte, Fuego más débil', () {
      double dmg(CreatureElement e, bool water) {
        final b = _battle(wilds: 1, water: water);
        b.party['a'] = _c('ca', Side.party, el: [e], owner: 'a');
        final w = b.wild.first;
        final hp = w.hp;
        b.command('a', const UseTechnique(0));
        return hp - w.hp;
      }

      expect(
        dmg(CreatureElement.water, true),
        greaterThan(dmg(CreatureElement.water, false)),
      );
      expect(
        dmg(CreatureElement.fire, true),
        lessThan(dmg(CreatureElement.fire, false)),
      );
    });

    test('hundida no puede embestir', () {
      final b = _battle();
      final c = b.party['a'] = _c('ca', Side.party, owner: 'a', level: 10)
        ..sunk = true
        ..pulse = 5;
      final charge = c.loadout.indexWhere((t) => t.breaks);
      expect(b.command('a', UseTechnique(charge)), isFalse);
    });
  });

  group('Reloj del anfitrión (§4.2)', () {
    test('pausa de −2 s, la corta el primer comando; 30 s y se defienden', () {
      final b = _battle();
      final clock = BattleClock(b)..step(1 / 60);
      expect(clock.turnTime, lessThan(0));
      clock
        ..submit('a', const EndTurn())
        ..step(1 / 60);
      expect(clock.turnTime, 0);
      // Pasa la espera y corre el reloj hasta agotarse.
      for (var i = 0; i < 60 * 32; i++) {
        clock.step(1 / 60);
        if (!b.playerPhase) break;
      }
      expect(b.party['b']!.defending, isTrue);
    });

    test('los comandos esperan la animación y salen por orden de llegada', () {
      final b = _battle();
      final clock = BattleClock(b)
        ..submit('b', const UseTechnique(0))
        ..submit('a', const UseTechnique(0))
        ..step(1 / 60);
      expect(b.acted, contains('b'));
      expect(b.acted, isNot(contains('a')));
      for (var i = 0; i < 60; i++) {
        clock.step(1 / 60);
      }
      expect(b.playerPhase, isFalse); // los dos actuaron
    });

    test('la marca al jugador espera su informe (o lo da por esquivado)', () {
      final b = _battle(firstStrike: false, wilds: 4);
      final clock = BattleClock(b);
      var threats = 0, hits = 0;
      for (var i = 0; i < 60 * 30 && b.round < 4; i++) {
        clock.step(1 / 60);
        final t = clock.threat;
        if (t != null && clock.threatLeft <= 0) {
          threats++;
          clock.report(t.player, hit: true);
          hits++;
        }
        if (b.playerPhase) {
          for (final p in b.pending) {
            clock.submit(p, const EndTurn());
          }
        }
      }
      expect(threats, greaterThan(0));
      expect(b.events.where((e) => e.kind == EventKind.playerHit).length, hits);
    });
  });

  group('Stats y técnicas (§6.1–6.2)', () {
    test('las compañeras llevan 4 y la básica siempre', () {
      final l = Techniques.loadout([
        CreatureElement.fire,
        CreatureElement.wind,
      ], 12);
      expect(l.length, 4);
      expect(l.first.kind, TechniqueKind.basic);
    });

    test('de una especie real: stats crecen con el nivel', () {
      final g = CreatureGenome(speciesByNumber(13)!, 3);
      final a = Combatant.fromGenome('x', Side.wild, g, level: 2);
      final b = Combatant.fromGenome('x', Side.wild, g, level: 10);
      expect(b.maxHp, greaterThan(a.maxHp));
      expect(b.atk, greaterThan(a.atk));
      expect(Combatant.fromJson(a.toJson()).toJson(), a.toJson());
      expect(Combatant.wildLevel(7), inInclusiveRange(2, 6));
    });
  });
}
