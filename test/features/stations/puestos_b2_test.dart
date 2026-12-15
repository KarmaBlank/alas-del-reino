import 'package:alas_del_reino/features/building/domain/build_authority.dart';
import 'package:alas_del_reino/features/building/domain/build_state.dart';
import 'package:alas_del_reino/features/farm/domain/craft_trips.dart';
import 'package:alas_del_reino/features/farm/domain/helper_jobs.dart';
import 'package:alas_del_reino/features/inventory/domain/recipes.dart';
import 'package:alas_del_reino/features/stations/domain/post_sim.dart';
import 'package:alas_del_reino/features/stations/domain/station_authority.dart';
import 'package:alas_del_reino/features/stations/domain/station_state.dart';
import 'package:alas_del_reino/features/storage/domain/chest_rules.dart';
import 'package:flutter_test/flutter_test.dart';

// Fase B2 de `progresion_y_automatizacion.md` (§4.2, §4.4, §4.6): filtros
// de cofre, el cofre de acarreo y la base dormida que se cuenta por tasas.

const _lenera = 20, _horno = 21;
const _cofre = 30, _lejos = 31, _otraIsla = 32;

/// Una base con leñera y horno junto a un cofre, un cofre lejos (a 20 u)
/// y otro cofre del otro lado (a 30 u): dos islas de trabajo.
BuildState _base() {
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
  put(_horno, 'horno', 0.5);
  put(_cofre, 'cofre', 0, 1.5);
  put(_lejos, 'cofre', 20);
  put(_otraIsla, 'cofre', -30);
  return b;
}

class _Post {
  final BuildState build = _base();
  final state = StationState();
  late final host = StationAuthority(state, build, host: '0');
  late final builder = BuildAuthority(build, campfireAt: (_) => null);

  void ask(Map<String, Object?> r) {
    for (final c in host.handle(r)) {
      state.apply(c, build, me: '0');
    }
  }

  void askBuild(Map<String, Object?> r) {
    for (final c in builder.handle({...r, 'j': '0'}, 0)) {
      build.apply(c, me: '0');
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

  void attend(int station, String who, {bool fire = false, bool on = true}) =>
      ask(CraftTrips.attend(station, who, on, fire: fire)..['j'] = '0');

  int count(int chest, String id) => build.chests[chest]!.count(id);
}

void main() {
  group('filtros del cofre (§4.2, regla 3)', () {
    test('solo combustible, solo menas, todo', () {
      expect(PostRules.passes(ChestFilter.fuel, 'carbon'), isTrue);
      expect(PostRules.passes(ChestFilter.fuel, 'madera'), isTrue);
      expect(PostRules.passes(ChestFilter.fuel, 'mena_hierro'), isFalse);
      expect(PostRules.passes(ChestFilter.ores, 'mena_cobre'), isTrue);
      expect(PostRules.passes(ChestFilter.ores, 'carbon'), isFalse);
      expect(PostRules.passes(ChestFilter.all, 'lingote_hierro'), isTrue);
    });

    test('el pedido del jugador lo cambia y se guarda', () {
      final p = _Post();
      p.askBuild({'k': 'cofre_filtro', 'c': _cofre, 'f': 'fuel'});
      expect(p.build.metaOf(_cofre).filter, ChestFilter.fuel);
      final copy = BuildState()..loadJson(p.build.toJson());
      expect(copy.metaOf(_cofre).filter, ChestFilter.fuel);
    });

    test('un cofre «solo combustible» no recibe la leña de otro puesto', () {
      final p = _Post();
      // El de al lado solo menas: la madera de la leñera no entra ahí.
      p.askBuild({'k': 'cofre_filtro', 'c': _cofre, 'f': 'ores'});
      expect(PostRules.accepts(p.build, _cofre, 'madera'), isFalse);
      p.order(_lenera, 'lena');
      p.attend(_lenera, 'c:7');
      p.run(25);
      // Sin otro cofre al lado, queda en el que hay (el jugador manda).
      expect(
        p.count(_cofre, 'madera') +
            (p.state.queues[_lenera]!.tray['madera'] ?? 0),
        1,
      );
    });
  });

  group('cofre de acarreo (§4.2)', () {
    test('se marca a otro cofre de la misma base; a sí mismo no', () {
      final p = _Post();
      p.askBuild({'k': 'cofre_acarreo', 'c': _cofre, 'a': _cofre});
      expect(p.build.metaOf(_cofre).haul, isNull);
      p.askBuild({'k': 'cofre_acarreo', 'c': _cofre, 'a': _otraIsla});
      expect(PostRules.haulTarget(p.build, _cofre), _otraIsla);
      final copy = BuildState()..loadJson(p.build.toJson());
      expect(copy.metaOf(_cofre).haul, _otraIsla);
      // Se desmarca.
      p.askBuild({'k': 'cofre_acarreo', 'c': _cofre, 'a': null});
      expect(PostRules.haulTarget(p.build, _cofre), isNull);
    });

    test('quien lo atiende lleva vueltas de 8, solo lo que acepta el otro', () {
      final p = _Post();
      p.build.chests[_cofre]!
        ..add('madera', 10)
        ..add('carbon', 4)
        ..add('mena_hierro', 3);
      p.askBuild({'k': 'cofre_filtro', 'c': _otraIsla, 'f': 'fuel'});
      p.askBuild({'k': 'cofre_acarreo', 'c': _cofre, 'a': _otraIsla});
      p.attend(_cofre, 'c:5');
      // 12 s por vuelta a ×0,75: 16 s.
      p.run(16.5);
      expect(p.count(_otraIsla, 'madera'), 8);
      p.run(16);
      expect(p.count(_otraIsla, 'madera'), 10);
      expect(p.count(_otraIsla, 'carbon'), 4);
      // Las menas no pasan el filtro: quedan.
      expect(p.count(_cofre, 'mena_hierro'), 3);
      expect(p.count(_otraIsla, 'mena_hierro'), 0);
    });

    test('sin nadie que lo atienda no se mueve nada', () {
      final p = _Post();
      p.build.chests[_cofre]!.add('madera', 10);
      p.askBuild({'k': 'cofre_acarreo', 'c': _cofre, 'a': _lejos});
      p.run(60);
      expect(p.count(_lejos, 'madera'), 0);
    });

    test('aparece en los trabajos de la base con lo que lleva', () {
      final p = _Post();
      p.build.chests[_cofre]!.add('carbon', 5);
      p.askBuild({'k': 'cofre_acarreo', 'c': _cofre, 'a': _lejos});
      final jobs = p.state.openJobs(p.build, 1);
      final haul = jobs.where((j) => j.kind == Station.haul).single;
      expect(haul.station, _cofre);
      expect(haul.recipe, 'carbon');
    });

    test('el puente entre islas: leña de un lado, horno del otro', () {
      final p = _Post();
      // Isla 1: leñera y su cofre. Isla 2: un horno con su cofre de menas.
      p.order(_lenera, 'lena', keep: 99);
      p.attend(_lenera, 'c:3');
      p.askBuild({'k': 'cofre_acarreo', 'c': _cofre, 'a': _otraIsla});
      p.attend(_cofre, 'c:8');
      p.run(200);
      expect(p.count(_otraIsla, 'madera'), greaterThan(0));
    });

    test('quién acarrea: Viento, las que cargan y la gente de campo', () {
      expect(HelperJobs.trade(HandTrade.campo), contains(FarmJob.haul));
      expect(HelperJobs.stationOf(FarmJob.haul), CraftStation.haul);
    });
  });

  group('la base dormida se cuenta por tasas (§4.4)', () {
    test('cuenta lo mismo que segundo a segundo', () {
      final a = _Post(), b = _Post();
      for (final p in [a, b]) {
        p.order(_lenera, 'lena', n: 20);
        p.attend(_lenera, 'c:3');
      }
      a.run(300);
      final done = PostSim.catchUp(
        b.host,
        1,
        300,
        apply: (c) => b.state.apply(c, b.build, me: '0'),
      );
      expect(done, closeTo(300, 1e-6));
      // Segundo a segundo se pierde un tick entre unidades: ±1.
      expect(
        (b.count(_cofre, 'madera') - a.count(_cofre, 'madera')).abs(),
        lessThanOrEqualTo(1),
      );
      expect(b.count(_cofre, 'madera'), 15);
    });

    test('la cadena entera en dos horas, en pocos pasos', () {
      final p = _Post();
      p.build.chests[_cofre]!.add('mena_hierro', 40);
      p.order(_lenera, 'lena', keep: 30);
      p.order(_horno, 'lingote_hierro', n: 20);
      p.attend(_lenera, 'c:3');
      p.attend(_horno, 'c:9', fire: true);
      var changes = 0;
      final sw = Stopwatch()..start();
      PostSim.catchUp(
        p.host,
        1,
        2 * 3600,
        apply: (c) {
          changes++;
          p.state.apply(c, p.build, me: '0');
        },
      );
      sw.stop();
      expect(p.count(_cofre, 'lingote_hierro'), 20);
      expect(p.count(_cofre, 'mena_hierro'), 0);
      expect(changes, lessThan(400));
      expect(sw.elapsedMilliseconds, lessThan(500));
    });

    test('nunca más de 2 horas de una vez; sin nadie, nada', () {
      final p = _Post();
      p.order(_lenera, 'lena', keep: 999);
      p.attend(_lenera, 'c:3');
      final done = PostSim.catchUp(
        p.host,
        1,
        10 * 3600,
        apply: (c) => p.state.apply(c, p.build, me: '0'),
      );
      expect(done, lessThanOrEqualTo(PostSim.maxSeconds));
      final q = _Post()..order(_lenera, 'lena', keep: 999);
      PostSim.catchUp(
        q.host,
        1,
        3600,
        apply: (c) => q.state.apply(c, q.build, me: '0'),
      );
      expect(q.count(_cofre, 'madera'), 0);
    });

    test('al dormirse se guarda quién atendía cada puesto', () {
      final p = _Post();
      p.attend(_lenera, 'c:3');
      p.attend(_horno, 'h:1');
      p.attend(_horno, '0'); // el viajero no cuenta
      final crew = PostSim.crewOf(p.state, p.build, 1);
      expect(crew.keys.toSet(), {_lenera, _horno});
      expect(crew[_lenera]!.workers, {'c:3'});
      expect(crew[_horno]!.workers, {'h:1'});
    });
  });

  test('tope de 8 animados: los más cercanos a la cámara (§4.4)', () {
    final people = [for (var i = 0; i < 6; i++) i];
    // Con 4 criaturas paseando, caben 4 personas: las más cercanas.
    expect(HelperJobs.animated(people, (i) => (5 - i).toDouble(), 4), [
      5,
      4,
      3,
      2,
    ]);
    expect(HelperJobs.animated(people, (i) => i.toDouble(), 0), people);
    expect(HelperJobs.animated(people, (i) => i.toDouble(), 9), isEmpty);
  });
}
