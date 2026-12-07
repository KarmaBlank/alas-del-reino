import 'dart:math' as math;

import 'package:alas_del_reino/features/building/domain/base_grid.dart';
import 'package:alas_del_reino/features/building/domain/build_authority.dart';
import 'package:alas_del_reino/features/building/domain/build_state.dart';
import 'package:alas_del_reino/features/building/domain/pieces.dart';
import 'package:alas_del_reino/features/farm/domain/farm_animals.dart';
import 'package:alas_del_reino/features/farm/domain/farm_authority.dart';
import 'package:alas_del_reino/features/farm/domain/farm_state.dart';
import 'package:alas_del_reino/features/farm/domain/pens.dart';
import 'package:alas_del_reino/features/farm/domain/plots.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:vector_math/vector_math.dart';

BuildState _build() {
  final b = BuildState();
  b.bases[1] = BuildBase(1, Vector3(0, 100, 0), Vector3(0, 1, 0), 'Prueba');
  // Un corral girado 90° en (0,8; 0,8) y un cofre para que la base viva.
  b.apply({'k': 'construida', 'i': 20, 'b': 1, 'o': Pieces.corral,
      'x': 0.8, 'z': 0.8, 'h': 0, 'g': math.pi / 2, 'e': 21});
  b.apply({'k': 'construida', 'i': 22, 'b': 1, 'o': Pieces.cofre,
      'x': -2.0, 'z': -2.0, 'h': 0, 'g': 0, 'e': 23});
  return b;
}

void main() {
  group('pieza', () {
    test('el corral es la última pieza, de esquina y de uso corral', () {
      final d = Pieces.of(Pieces.corral)!;
      expect(Pieces.all.last, same(d));
      expect(d.snap, Snap.vertex);
      expect(d.use, PieceUse.pen);
      expect(d.cost, {'madera': 4, 'palo': 12, 'fibra': 4});
    });

    test('de la grilla al corral y de vuelta', () {
      final pen = _build().pieces[20]!;
      for (final (x, z) in [(0.0, 0.0), (1.1, 0.3), (-0.4, 2.0)]) {
        final q = PenRules.toPen(pen, x, z);
        final g = PenRules.toBase(pen, q.x, q.z);
        expect(g.x, closeTo(x, 1e-9));
        expect(g.z, closeTo(z, 1e-9));
      }
      // Girado 90°: su +x local es el +z de la base.
      final q = PenRules.toPen(pen, 0.8, 1.3);
      expect(q.x, closeTo(0.5, 1e-9));
      expect(q.z, closeTo(0, 1e-9));
      expect(PenRules.inside(q.x, q.z), isTrue);
      expect(PenRules.inside(0.9, 0), isFalse);
    });
  });

  group('paseo', () {
    test('no sale de la cerca, es determinista y de noche duerme', () {
      final a = PenWalker(7, walkSpeed: 0.45);
      final b = PenWalker(7, walkSpeed: 0.45);
      var walked = 0.0;
      for (var i = 0; i < 30 * 120; i++) {
        final x0 = a.x, z0 = a.z;
        a.advance(0);
        b.advance(0);
        walked += math.sqrt(math.pow(a.x - x0, 2) + math.pow(a.z - z0, 2));
        expect(a.x.abs(), lessThanOrEqualTo(PenRules.roam + 1e-9));
        expect(a.z.abs(), lessThanOrEqualTo(PenRules.roam + 1e-9));
      }
      expect(a.x, b.x);
      expect(a.z, b.z);
      expect(walked, greaterThan(2));
      for (var i = 0; i < 30 * 5; i++) {
        a.advance(1);
      }
      expect(a.move, PenMove.sleep);
      expect(a.sleepK, greaterThan(0.9));
    });
  });

  group('autoridad', () {
    late BuildState build;
    late FarmState state;
    late FarmAuthority host;
    setUp(() {
      build = _build();
      state = FarmState();
      host = FarmAuthority(state, () => build);
    });

    Map<String, Object?> soltar(String sp, double now) =>
        host.decide({'k': 'soltar', 'pen': 20, 'sp': sp}, now: now, who: 'yo')!;

    test('soltar gasta el animal de la mano y entra al corral', () {
      final fx = state.apply(soltar('oveja', 5), me: 'yo');
      expect(fx.spent, {'animal_oveja': 1});
      final a = state.penAnimals(20).values.single;
      expect(a.species, FarmAnimals.sheep);
      expect(state.pens[20]!.base, 1);
      // En un cofre no se suelta.
      expect(host.decide({'k': 'soltar', 'pen': 22, 'sp': 'oveja'},
          now: 6, who: 'yo'), isNull);
    });

    test('tope de 8 y sacar lo devuelve a la mano', () {
      for (var i = 0; i < PenRules.capacity; i++) {
        state.apply(soltar('gallina', i.toDouble()));
      }
      expect(host.decide({'k': 'soltar', 'pen': 20, 'sp': 'gallina'},
          now: 9, who: 'yo'), isNull);
      final id = state.penAnimals(20).keys.first;
      final fx = state.apply(
          host.decide({'k': 'sacar', 'pen': 20, 'a': id}, now: 10, who: 'yo')!,
          me: 'yo');
      expect(fx.gained, {'animal_gallina': 1});
      expect(state.penAnimals(20).length, PenRules.capacity - 1);
    });

    test('encerrar al que seguía: gasta la comida y se va del mundo', () {
      final r = {'k': 'encerrar', 'pen': 20, 'i': 77, 'sp': 'cerdo', 'f': 'baya'};
      final fx = state.apply(host.decide(r, now: 3, who: 'yo')!, me: 'yo');
      expect(fx.spent, {'baya': 1});
      expect(state.alive(77, 100), isFalse);
      expect(host.decide(r, now: 4, who: 'yo'), isNull);
      // La oveja no come bayas.
      expect(host.decide({...r, 'i': 78, 'sp': 'oveja'}, now: 5, who: 'yo'),
          isNull);
    });

    test('no se desarma con animales; borrar el corral lo limpia', () {
      state.apply(soltar('cabra', 1));
      expect(FarmGuards.dismantle(state, build.pieces[20]!), isNotNull);
      final ba = BuildAuthority(build, campfireAt: (_) => null);
      expect(ba.handle({'k': 'desarmar', 'i': 20, 'j': 'yo'}, 2), isNotEmpty);
      build.dismantleGuard = (p) => FarmGuards.dismantle(state, p);
      expect(ba.handle({'k': 'desarmar', 'i': 20, 'j': 'yo'}, 2), isEmpty);
      build.pieces.remove(20);
      final c = host.cleanup(3)!;
      state.apply(c);
      expect(state.pens, isEmpty);
      expect(host.cleanup(4), isNull);
    });

    test('ni suelo sobre la huerta ni cuatro corrales de más; JSON', () {
      state.apply(host.decide({'k': 'arar', 'b': 1, 'c': [PlotRules.key(-3, 0)]},
          now: 0, who: 'yo')!);
      final (cx, cz) = PlotRules.center(-3, 0);
      final floor = Pieces.of(Pieces.suelo)!;
      expect(FarmGuards.place(state, build, 1, floor, cx, cz), 'Ahí hay huerta');
      expect(FarmGuards.place(state, build, 1, floor, cx + 0.4, cz), isNull);
      final pen = Pieces.of(Pieces.corral)!;
      expect(FarmGuards.place(state, build, 1, pen, cx, cz), 'Ahí hay huerta');
      for (var k = 0; k < 3; k++) {
        build.apply({'k': 'construida', 'i': 30 + k, 'b': 1,
            'o': Pieces.corral, 'x': -2.0 + 2 * k, 'z': 3.2, 'h': 0,
            'g': 0, 'e': 40 + k});
      }
      expect(FarmGuards.place(state, build, 1, pen, 3, -3), isNotNull);
      state.apply(soltar('oveja', 1));
      final copy = FarmState()..loadJson(state.toJson());
      expect(copy.toJson().toString(), state.toJson().toString());
      expect(copy.nextId, state.nextId);
    });
  });

  test('el corral cabe en 4×4 celdas', () {
    expect(PenRules.half * 2, lessThan(4 * BaseRules.cell));
  });
}
