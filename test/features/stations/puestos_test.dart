import 'dart:math' as math;

import 'package:alas_del_reino/features/building/domain/build_state.dart';
import 'package:alas_del_reino/features/creatures/domain/creature_family.dart';
import 'package:alas_del_reino/features/farm/domain/craft_trips.dart';
import 'package:alas_del_reino/features/farm/domain/helper_jobs.dart';
import 'package:alas_del_reino/features/inventory/domain/recipes.dart';
import 'package:alas_del_reino/features/stations/domain/station_authority.dart';
import 'package:alas_del_reino/features/stations/domain/station_state.dart';
import 'package:alas_del_reino/features/stations/domain/tool_tiers.dart';
import 'package:alas_del_reino/features/storage/domain/chest_rules.dart';
import 'package:alas_del_reino/features/storage/domain/storage_category.dart';
import 'package:flutter_test/flutter_test.dart';

// Fase B de `progresion_y_automatizacion.md` (§4): puestos, leñera y
// logística agnóstica.

const _lenera = 20, _hornoA = 21, _hornoB = 22;
const _cofre = 30, _cofreLejos = 31, _cofreHerr = 32;

/// Una base con leñera, dos hornos y tres cofres: uno al lado de todo,
/// uno lejos (a 20 u) y otro de tipo Herramientas junto a la leñera.
BuildState _base({bool tools = false}) {
  final b = BuildState();
  b.apply({
    'k': 'fundada',
    'b': 1,
    'c': [0.0, 100.0, 0.0],
    'u': [0.0, 1.0, 0.0],
    's': 1,
  }, me: '0');
  var s = 1;
  void put(int id, String type, double x, [double z = 0]) => b.apply({
    'k': 'construida',
    'i': id,
    'b': 1,
    'o': type,
    'x': x,
    'z': z,
    'h': 0.0,
    'g': 0.0,
    'l': true,
    's': ++s,
  }, me: '0');
  put(_lenera, 'lenera', -2);
  put(_hornoA, 'horno', 0.5);
  put(_hornoB, 'horno', 2);
  put(_cofre, 'cofre', 0, 1.5);
  put(_cofreLejos, 'cofre', 20);
  if (tools) {
    put(_cofreHerr, 'cofre', -2.5, 0.5);
    b.metaOf(_cofreHerr).tag = StorageCategory.tools;
  }
  return b;
}

class _Post {
  _Post({bool tools = false}) : build = _base(tools: tools);

  final BuildState build;
  final state = StationState();
  late final host = StationAuthority(state, build, host: '0');

  void ask(Map<String, Object?> r) {
    for (final c in host.handle(r)) {
      state.apply(c, build, me: '0');
    }
  }

  void run(double seconds) {
    for (var t = 0.0; t < seconds - 1e-9; t += 0.1) {
      for (final c in host.tick(0.1)) {
        state.apply(c, build, me: '0');
      }
    }
  }

  void order(int station, String recipe, {int n = 1, int? keep}) => ask({
    'k': 'est_pedir',
    'i': station,
    'r': recipe,
    'n': n,
    'm': ?keep,
    'j': '0',
  });

  void attend(int station, String who, {bool fire = false}) =>
      ask(CraftTrips.attend(station, who, true, fire: fire)..['j'] = '0');

  int count(int chest, String id) => build.chests[chest]!.count(id);
}

void main() {
  group('las estaciones que duermen (`rendimiento.md` §10.12)', () {
    test('hacen lo mismo que si preguntaran en cada paso', () {
      // Dos mundos iguales con lo mismo al azar: en uno nadie duerme.
      final a = _Post(tools: true), b = _Post(tools: true);
      final r = math.Random(11);
      const items = ['madera', 'mena_hierro', 'carbon', 'palo', 'hacha_piedra'];
      var slept = 0, changes = 0;
      for (var k = 0; k < 4000; k++) {
        final roll = r.nextInt(100), station = 20 + r.nextInt(3);
        final chest = 30 + r.nextInt(3), n = 1 + r.nextInt(4);
        final item = items[r.nextInt(items.length)];
        final who = ['h:1', 'c:7', 'h:2'][r.nextInt(3)];
        final on = r.nextBool();
        for (final p in [a, b]) {
          if (roll < 6) {
            p.order(station, station == _lenera ? 'lena' : 'lingote_hierro',
                n: n, keep: on ? n : null);
          } else if (roll < 12) {
            p.ask(CraftTrips.attend(station, who, on, fire: who == 'c:7')
              ..['j'] = '0');
          } else if (roll < 18) {
            on
                ? p.build.chests[chest]?.add(item, n)
                : p.build.chests[chest]?.remove(item, n);
          } else if (roll == 18) {
            final c = p.build.chests[chest];
            if (c != null) {
              p.build.chests[chest] = ChestRules.resize(c, c.size + 1);
            }
          } else if (roll == 19 && k > 3000) {
            p.build.pieces.remove(_cofreHerr);
            p.build.chests.remove(_cofreHerr);
          }
        }
        for (final q in b.state.queues.values) {
          q.revision++;
        }
        slept += a.state.queues.values.where((q) => q.asleep(a.build)).length;
        final ca = a.host.tick(0.5), cb = b.host.tick(0.5);
        expect('$ca', '$cb', reason: 'paso $k');
        changes += ca.length;
        for (final c in ca) {
          a.state.apply(c, a.build, me: '0');
        }
        for (final c in cb) {
          b.state.apply(c, b.build, me: '0');
        }
      }
      expect(changes, greaterThan(50));
      expect(slept, greaterThan(500));
      expect('${a.state.toJson()}', '${b.state.toJson()}');
    });
  });

  group('logística agnóstica (§4.2)', () {
    test('la estación solo conoce los cofres a ≤ 8 u, del más cercano', () {
      final p = _Post();
      final near = PostRules.chestsFor(p.build, _hornoA);
      expect([for (final (id, _) in near) id], [_cofre]);
    });

    test('sin cofres al lado, usa los de la base (como antes)', () {
      final p = _Post();
      // La leñera mueve: el cofre de al lado se desarma.
      p.build.chests.remove(_cofre);
      p.build.pieces.remove(_cofre);
      final all = PostRules.chestsFor(p.build, _hornoA);
      expect([for (final (id, _) in all) id], [_cofreLejos]);
    });

    test('los materiales del cofre lejano no llegan al horno', () {
      final p = _Post();
      p.build.chests[_cofreLejos]!
        ..add('mena_hierro', 4)
        ..add('carbon', 4);
      p.order(_hornoB, 'lingote_hierro');
      p.attend(_hornoB, 'h:1');
      p.run(30);
      expect(p.count(_cofreLejos, 'mena_hierro'), 4);
      expect(p.count(_cofre, 'lingote_hierro'), 0);
    });

    test('el producto va al cofre de al lado que lo acepta (su tipo)', () {
      final p = _Post(tools: true);
      p.order(_lenera, 'lena');
      p.attend(_lenera, 'c:7');
      p.run(25);
      // El de herramientas está más cerca, pero la madera no es de ahí.
      expect(p.count(_cofreHerr, 'madera'), 0);
      expect(p.count(_cofre, 'madera'), 1);
    });
  });

  group('la leñera (§4.1)', () {
    test('una criatura leña sin herramienta', () {
      final p = _Post();
      p.order(_lenera, 'lena', n: 3);
      p.attend(_lenera, 'c:7');
      // 15 s por unidad a ×0,75: 20 s cada una.
      p.run(61);
      expect(p.count(_cofre, 'madera'), 3);
    });

    test('la gente sin hacha no leña', () {
      final p = _Post();
      p.order(_lenera, 'lena', n: 3);
      p.attend(_lenera, 'h:1');
      p.run(60);
      expect(p.count(_cofre, 'madera'), 0);
      expect(p.state.queues[_lenera]!.speed, 0);
    });

    test('la gente toma el mejor hacha del cofre de al lado', () {
      final p = _Post();
      p.build.chests[_cofre]!
        ..add(ToolTiers.hachaRoca, 1)
        ..add(ToolTiers.hachaHierro, 1);
      p.order(_lenera, 'lena', keep: 50);
      p.attend(_lenera, 'h:1');
      p.run(1);
      final q = p.state.queues[_lenera]!;
      expect(q.axe, ToolTiers.hachaHierro);
      expect(q.axeLeft, PostRules.axeUses);
      expect(p.count(_cofre, ToolTiers.hachaHierro), 0);
      expect(p.count(_cofre, ToolTiers.hachaRoca), 1);
      // Hierro ×2: 0,75 · 2 = 1,5.
      expect(q.speed, closeTo(1.5, 1e-9));
    });

    test('el tier del hacha manda: hierro rinde más que piedra', () {
      int woodWith(String axe) {
        final p = _Post();
        p.build.chests[_cofre]!.add(axe, 1);
        p.order(_lenera, 'lena', keep: 99);
        p.attend(_lenera, 'h:1');
        p.run(120);
        return p.count(_cofre, 'madera');
      }

      expect(
        woodWith(ToolTiers.hachaHierro),
        greaterThan(woodWith(ToolTiers.hachaRoca)),
      );
    });

    test('el hacha se gasta con las unidades y se acaba', () {
      final p = _Post();
      p.build.chests[_cofre]!.add(ToolTiers.hachaHierro, 1);
      p.order(_lenera, 'lena', keep: 99);
      p.attend(_lenera, 'h:1');
      p.run(10.5 * 10);
      final q = p.state.queues[_lenera]!;
      final made = p.count(_cofre, 'madera');
      expect(made, greaterThanOrEqualTo(9));
      expect(q.axeLeft, PostRules.axeUses - made);
      // Hasta gastarla del todo: sin hacha y sin otra, para.
      p.run(10.0 * (PostRules.axeUses - made) + 12);
      expect(p.count(_cofre, 'madera'), PostRules.axeUses);
      expect(q.hasAxe, isFalse);
      expect(q.speed, 0);
    });

    test('el hacha se guarda con la cola y vuelve si se desarma', () {
      final p = _Post();
      p.build.chests[_cofre]!.add(ToolTiers.hachaCobre, 1);
      p.order(_lenera, 'lena', keep: 99);
      p.attend(_lenera, 'h:1');
      p.run(1);
      final copy = StationState()..loadJson(p.state.toJson());
      expect(copy.queues[_lenera]!.axe, ToolTiers.hachaCobre);
      expect(copy.queues[_lenera]!.axeLeft, PostRules.axeUses);
      // Se desarma la leñera: el hacha vuelve a un cofre.
      p.build.pieces.remove(_lenera);
      p.run(0.2);
      expect(p.count(_cofre, ToolTiers.hachaCobre), 1);
    });
  });

  group('la llama de las criaturas de fuego (§4.1)', () {
    test('un lingote sin combustible en los cofres', () {
      final p = _Post();
      p.build.chests[_cofre]!.add('mena_hierro', 2);
      p.order(_hornoB, 'lingote_hierro');
      p.attend(_hornoB, 'c:9', fire: true);
      // Una madera de calor cada 30 s, y 12 s de unidad a ×0,75.
      p.run(48);
      expect(p.count(_cofre, 'lingote_hierro'), 1);
    });

    test('sin llama ni combustible, el horno espera', () {
      final p = _Post();
      p.build.chests[_cofre]!.add('mena_hierro', 2);
      p.order(_hornoB, 'lingote_hierro');
      p.attend(_hornoB, 'c:9');
      p.run(60);
      expect(p.count(_cofre, 'lingote_hierro'), 0);
    });

    test('la llama solo calienta un horno', () {
      final p = _Post();
      p.order(_lenera, 'lena');
      p.attend(_lenera, 'c:9', fire: true);
      expect(p.state.queues[_lenera]!.flames, isEmpty);
    });
  });

  test('la cadena: leña → carbón vegetal → horno → lingote (§4)', () {
    final p = _Post();
    p.build.chests[_cofre]!.add('mena_hierro', 6);
    p.order(_lenera, 'lena', keep: 30);
    p.order(_hornoA, 'carbon', keep: 4);
    p.order(_hornoB, 'lingote_hierro', n: 3);
    // Una criatura de tierra leña; una persona atiende cada horno.
    p.attend(_lenera, 'c:3');
    p.attend(_hornoA, 'h:1');
    p.attend(_hornoB, 'h:2');
    p.run(400);
    expect(p.count(_cofre, 'lingote_hierro'), 3);
    expect(p.count(_cofre, 'mena_hierro'), 0);
    // Nadie llevó combustible: salió de la leñera.
    expect(p.count(_cofreLejos, 'madera'), 0);
  });

  group('quién leña (§4.1)', () {
    test('Tierra, Piedra o grande; la gente de campo y carpintería', () {
      Set<FarmJob> of(List<CreatureElement> e, double size) => HelperJobs.of(
        elements: e,
        mount: MountKind.none,
        aquatic: false,
        size: size,
      );
      expect(of([CreatureElement.earth], 0.3), contains(FarmJob.chop));
      expect(of([CreatureElement.stone], 0.3), contains(FarmJob.chop));
      expect(of([CreatureElement.fire], 0.3), isNot(contains(FarmJob.chop)));
      expect(of([CreatureElement.wind], 0.9), contains(FarmJob.chop));
      expect(HelperJobs.trade(HandTrade.campo), contains(FarmJob.chop));
      expect(HelperJobs.trade(HandTrade.carpinteria), contains(FarmJob.chop));
      expect(HelperJobs.trade(HandTrade.tejido), isNot(contains(FarmJob.chop)));
      expect(HelperJobs.stationOf(FarmJob.chop), CraftStation.woodpile);
    });

    test('la leñera es una estación con su receta de leña', () {
      expect(StationRules.ofPiece('lenera'), Station.woodpile);
      final r = Recipes.byId('lena')!;
      expect(r.station, Station.woodpile);
      expect(r.ingredients, isEmpty);
      expect(r.result, 'madera');
      expect(ChestRules.maxLevel, greaterThan(0));
    });
  });
}
