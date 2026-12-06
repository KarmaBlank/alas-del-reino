import 'package:alas_del_reino/features/creatures/domain/companion.dart';
import 'package:alas_del_reino/features/creatures/domain/creature_family.dart';
import 'package:alas_del_reino/features/creatures/domain/creature_genome.dart';
import 'package:alas_del_reino/features/creatures/domain/eggs.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:vector_math/vector_math.dart';

/// `criaturas.md` §16.5: huevos, incubación y crías que crecen.
void main() {
  const r = 12500.0;
  final sites = [
    for (var i = 0; i < 40; i++)
      (
        index: i,
        direction: (Vector3(1, 0.002 * i, 0.003 * (i % 7))..normalize()),
        radius: 30.0,
      ),
  ];
  final me = Vector3(r, 0, 0);

  List<EggNest> nests(int cycle, {Set<int> taken = const {}}) => EggNests.near(
    planetSeed: 42,
    sites: sites,
    me: me,
    planetRadius: r,
    cycle: cycle,
    habitatAt: (_) => Habitat.forest,
    taken: taken,
  );

  test('nidos deterministas: 1 de cada 3 sitios por ciclo, y cambian', () {
    final a = nests(0), b = nests(0), c = nests(1);
    expect(a.map((n) => n.id), b.map((n) => n.id));
    expect(a.length, inInclusiveRange(4, 24));
    expect(
      c.map((n) => n.id).toSet().intersection(a.map((n) => n.id).toSet()),
      isEmpty,
    );
    for (final n in a) {
      final s = n.egg.def;
      expect(s.habitats, contains(Habitat.forest));
      // Del huevo nace la primera etapa (nadie crece hacia ella).
      expect(codexSpecies.any((o) => o.adult == s.number), isFalse);
      expect(n.direction.distanceTo(me.normalized()) * r, lessThan(700));
    }
  });

  test('un nido que te llevaste no vuelve en ese ciclo', () {
    final a = nests(3);
    final gone = nests(3, taken: {a.first.id});
    expect(gone.map((n) => n.id), isNot(contains(a.first.id)));
  });

  test('incuba 15 min de juego', () {
    final e = IncubatingEgg(const CreatureEgg(34, 7), 'fogata', 100);
    expect(e.ready(100 + 899), isFalse);
    expect(e.ready(100 + 900), isTrue);
    expect(e.progress(100 + 450), closeTo(0.5, 1e-9));
    final back = IncubatingEgg.fromJson(e.toJson());
    expect(back.egg.species, 34);
    expect(back.startedAt, 100);
  });

  test(
    'llevar, incubar y nacer; se guarda y el reloj hacia atrás no rompe',
    () {
      final st = EggState()..enterCycle(3);
      final a = nests(3);
      expect(st.take(a.first), isTrue);
      expect(st.take(a.first), isFalse, reason: 'el mismo nido, dos veces');
      for (final n in a.skip(1).take(EggState.maxCarried + 1)) {
        st.take(n);
      }
      expect(st.carried.length, EggState.maxCarried);
      final e = st.incubate('nido:7', 1000, Vector3(1, 2, 3))!;
      expect(st.incubate('nido:7', 1000), isNull, reason: 'uno por lugar');
      expect(st.carried.length, EggState.maxCarried - 1);
      final back = EggState.fromJson(st.toJson());
      expect(back.carried.length, st.carried.length);
      expect(back.taken, st.taken);
      expect(back.at('nido:7')!.at, Vector3(1, 2, 3));
      // Otra partida con el reloj en 10: sigue desde ahí.
      expect(back.hatch(10), isEmpty);
      expect(
        back.hatch(10 + IncubatingEgg.hatchSeconds).single.egg.species,
        e.egg.species,
      );
      expect(back.incubating, isEmpty);
      // Ciclo nuevo: los nidos vaciados vuelven.
      back.enterCycle(4);
      expect(back.taken, isEmpty);
    },
  );

  test('la cría crece: 40 % → 70 % a los 30 min → 100 % a los 90', () {
    expect(Growth.scale(0), closeTo(0.4, 1e-9));
    expect(Growth.scale(Growth.youngAt), closeTo(0.7, 1e-9));
    expect(Growth.scale(Growth.adultAt), 1);
    expect(Growth.step(60), 0.4);
    expect(Growth.stage(0), 'cría');
    expect(Growth.stage(Growth.adultAt + 1), 'adulta');
  });

  test('una cría de Copito nace chica, no se monta y crece a lobo', () {
    final c = Companion.hatch(const CreatureEgg(34, 9), name: 'Copito');
    expect(c.isYoung, isTrue);
    expect(
      c.genome.size,
      closeTo(CreatureGenome(speciesByNumber(34)!, 9).size * 0.4, 1e-9),
    );
    expect(c.canRide, isFalse);
    // Crece sola con el tiempo.
    var grew = false;
    for (var t = 0; t < 100; t++) {
      if (c.grow(60)) grew = true;
    }
    expect(grew, isTrue);
    expect(c.isYoung, isFalse);
    expect(c.species.number, 35, reason: 'Copito → Lobo de ventisca');
    expect(c.genome.size, greaterThanOrEqualTo(speciesByNumber(35)!.minSize));
    // Se guarda y vuelve igual.
    final back = Companion.fromJson(c.toJson());
    expect(back.species.number, 35);
    expect(back.age, c.age);
  });
}
