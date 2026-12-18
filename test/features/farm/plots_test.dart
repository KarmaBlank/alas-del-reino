import 'dart:math' as math;

import 'package:alas_del_reino/features/building/domain/base_grid.dart';
import 'package:alas_del_reino/features/building/domain/build_state.dart';
import 'package:alas_del_reino/features/building/domain/pieces.dart';
import 'package:alas_del_reino/features/building/domain/plants.dart';
import 'package:alas_del_reino/features/digging/domain/dig_materials.dart';
import 'package:alas_del_reino/features/digging/domain/dig_ops.dart';
import 'package:alas_del_reino/features/farm/domain/farm_authority.dart';
import 'package:alas_del_reino/features/planet/domain/biome.dart';
import 'package:alas_del_reino/features/planet/domain/planet_config.dart';
import 'package:alas_del_reino/features/planet/domain/terrain_sampler.dart';
import 'package:alas_del_reino/features/farm/domain/farm_items.dart';
import 'package:alas_del_reino/features/farm/domain/farm_state.dart';
import 'package:alas_del_reino/features/farm/domain/plots.dart';
import 'package:alas_del_reino/features/inventory/domain/item_catalog.dart';
import 'package:alas_del_reino/features/inventory/domain/recipes.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:vector_math/vector_math.dart';

BuildState _build() {
  final b = BuildState();
  b.bases[1] = BuildBase(1, Vector3(0, 100, 0), Vector3(0, 1, 0), 'Prueba');
  return b;
}

void main() {
  group('rectángulo y celdas', () {
    test('la azada marca un rectángulo hasta 6 × 6 desde la esquina', () {
      expect(PlotRules.rect((0, 0), (2, 1)).length, 6);
      expect(PlotRules.rect((2, 1), (0, 0)).length, 6);
      final big = PlotRules.rect((0, 0), (20, -20));
      expect(big.length, 36);
      expect(big.any((c) => c == (5, -5)), isTrue);
      expect(big.any((c) => c == (6, 0)), isFalse);
    });

    test('la regadera moja 3 × 3', () {
      final s = PlotRules.waterSquare((4, 4));
      expect(s.length, 9);
      expect(s, contains((3, 5)));
    });

    test('clave de celda de ida y vuelta', () {
      for (final c in [(0, 0), (-50, 99), (100, -100)]) {
        expect(PlotRules.unkey(PlotRules.key(c.$1, c.$2)), c);
      }
    });

    test('no se ara bajo un suelo ni bajo una pieza libre ni afuera', () {
      final b = _build();
      expect(PlotRules.blocked(b, 1, 0, 0), isNull);
      b.apply({'k': 'construida', 'i': 5, 'b': 1, 'o': Pieces.suelo,
          'x': 0.2, 'z': 0.2, 'h': 0, 'g': 0, 'e': 6});
      expect(PlotRules.blocked(b, 1, 0, 0), 'Ahí hay un suelo');
      b.apply({'k': 'construida', 'i': 7, 'b': 1, 'o': Pieces.cofre,
          'x': 2.0, 'z': 2.0, 'h': 0, 'g': 0, 'e': 8});
      final (ci, cj) = PlotRules.cellOf(2.0, 2.0);
      expect(PlotRules.blocked(b, 1, ci, cj), isNotNull);
      // Sin zonas (`construccion_v3.md` §6): hasta donde llega la grilla.
      expect(PlotRules.blocked(b, 1, 100, 0), contains('no llega'));
      expect(PlotRules.blocked(b, 9, 0, 0), isNotNull);
    });
  });

  group('crecer', () {
    final nabo = Plants.of('nabo_claro')!; // 150 s

    test('seca crece a 0,35 y mojada a 1', () {
      final p = PlotState()..sow(nabo.id, 0);
      expect(p.growth(100), closeTo(35 / 150, 1e-9));
      final q = PlotState()..sow(nabo.id, 0);
      q.water(0); // 240 s mojada
      expect(q.growth(100), closeTo(100 / 150, 1e-9));
      expect(q.ripe(150), isTrue);
      expect(p.ripe(150), isFalse);
      expect(p.ripe(150 / 0.35 + 1), isTrue);
    });

    test('etapas de brote a madura', () {
      final p = PlotState()..sow(nabo.id, 0);
      p.water(0);
      expect(p.stage(0), 0);
      expect(p.stage(60), 1);
      expect(p.stage(110), 2);
      expect(p.stage(150), 3);
      expect(PlotState().stage(0), -1);
    });

    test('regar dos veces junta el rato', () {
      final p = PlotState()..sow(nabo.id, 0);
      p.water(0);
      p.water(100);
      expect(p.wet.length, 1);
      expect(p.wet.single.$2, 340);
      expect(p.wetAt(300), isTrue);
      expect(p.wetAt(400), isFalse);
    });

    test('mojada antes de sembrar sigue mojando', () {
      final p = PlotState()..water(0);
      p.sow(nabo.id, 100);
      expect(p.wetAt(200), isTrue);
      // 140 s mojada (100–240) y después seca.
      expect(p.growth(240), closeTo(140 / 150, 1e-9));
    });

    test('JSON de ida y vuelta', () {
      final p = PlotState(tilledAt: 3)..sow(nabo.id, 10);
      p.water(20);
      final q = PlotState.fromJson(p.toJson());
      expect(q.plant, nabo.id);
      expect(q.growth(200), p.growth(200));
      expect(PlotState.fromJson({'p': 'no_existe'}).plant, isNull);
    });
  });

  test('una celda arada esconde la tesela de hierba donde está', () {
    final k = PlotRules.key(3, -2);
    final (cx, cz) = PlotRules.center(3, -2);
    // Teselas de ~1,2 u con la celda en cualquier lugar adentro.
    for (final (dx, dz) in [(0.0, 0.0), (0.55, 0.5), (-0.5, 0.3)]) {
      expect(PlotRules.coversTile([k], cx + dx, cz + dz), isTrue);
    }
    // La celda de 0,7 u tapa también la tesela que pisa por el borde.
    expect(PlotRules.coversTile([k], cx + 0.8, cz), isTrue);
    expect(PlotRules.coversTile([k], cx + 0.9, cz), isFalse);
    expect(PlotRules.coversTile(const [], cx, cz), isFalse);
  });

  group('autoridad y estado', () {
    test('el cambio decidido es nuevo para quien lo aplica (seq)', () {
      final build = BuildState();
      build.bases[1] =
          BuildBase(1, Vector3(0, 100, 0), Vector3(0, 1, 0), 'Prueba');
      final state = FarmState();
      final host = FarmAuthority(state, () => build);
      for (var k = 0; k < 3; k++) {
        final c = host.decide(
            {'k': 'arar', 'b': 1, 'c': [PlotRules.key(k, 0)]},
            now: 0, who: 'yo')!;
        // Lo que hace `FarmController._applyAll`: descarta lo viejo.
        expect((c['s'] as int) > state.seq, isTrue);
        state.apply(c);
      }
      expect(state.tilledIn(1), 3);
    });

    late BuildState build;
    late FarmState state;
    late FarmAuthority host;
    setUp(() {
      build = _build();
      state = FarmState();
      host = FarmAuthority(state, () => build);
    });

    Map<String, Object?> keys(List<(int, int)> cs) =>
        {'c': [for (final c in cs) PlotRules.key(c.$1, c.$2)]};

    test('arar, sembrar en fila, regar y cosechar', () {
      final row = PlotRules.rect((0, 0), (3, 0));
      final a = host.decide({'k': 'arar', 'b': 1, ...keys(row)},
          now: 0, who: 'yo')!;
      state.apply(a, me: 'yo');
      expect(state.tilledIn(1), 4);
      // Ya aradas: nada nuevo.
      expect(host.decide({'k': 'arar', 'b': 1, ...keys(row)},
          now: 1, who: 'yo'), isNull);
      final s = host.decide(
          {'k': 'sembrar', 'b': 1, 'p': 'nabo_claro', 'n': 3, ...keys(row)},
          now: 10, who: 'yo')!;
      final fx = state.apply(s, me: 'yo');
      expect(fx.spent, {'semilla_nabo_claro': 3});
      expect(state.plotsOf(1).values.where((p) => p.plant != null).length, 3);
      state.apply(host.decide({'k': 'regar', 'b': 1, ...keys(row)},
          now: 10, who: 'yo')!);
      expect(host.decide({'k': 'cosechar', 'b': 1, ...keys(row)},
          now: 50, who: 'yo'), isNull);
      final h = host.decide({'k': 'cosechar', 'b': 1, ...keys(row)},
          now: 200, who: 'yo')!;
      final got = state.apply(h, me: 'yo');
      expect(got.gained['nabo_claro'], 6);
      expect(got.gained['semilla_nabo_claro'], inInclusiveRange(3, 6));
      // Quedan aradas y vacías.
      expect(state.tilledIn(1), 4);
      expect(state.plotsOf(1).values.every((p) => p.plant == null), isTrue);
    });

    test('lo que gana otro no entra a mi inventario', () {
      state.apply(host.decide({'k': 'arar', 'b': 1, ...keys([(0, 0)])},
          now: 0, who: 'otro')!);
      final fx = state.apply(
          host.decide({'k': 'sembrar', 'b': 1, 'p': 'nabo_claro', 'n': 1,
              ...keys([(0, 0)])}, now: 0, who: 'otro')!,
          me: 'yo');
      expect(fx.isEmpty, isTrue);
    });

    test('tope de 96 por base', () {
      final many = <(int, int)>[
        for (var i = -10; i < 10; i++)
          for (var j = -6; j < 6; j++) (i, j),
      ];
      state.apply(host.decide({'k': 'arar', 'b': 1, ...keys(many)},
          now: 0, who: 'yo')!);
      expect(state.tilledIn(1), PlotRules.maxPerBase);
    });

    test('desarar solo lo vacío', () {
      state.apply(host.decide({'k': 'arar', 'b': 1, ...keys([(0, 0), (1, 0)])},
          now: 0, who: 'yo')!);
      state.apply(host.decide({'k': 'sembrar', 'b': 1, 'p': 'nabo_claro',
          'n': 1, ...keys([(0, 0)])}, now: 0, who: 'yo')!);
      final d = host.decide({'k': 'desarar', 'b': 1, ...keys([(0, 0), (1, 0)])},
          now: 1, who: 'yo')!;
      state.apply(d);
      expect(state.tilledIn(1), 1);
    });

    test('la lluvia moja lo sembrado', () {
      state.apply(host.decide({'k': 'arar', 'b': 1, ...keys([(0, 0)])},
          now: 0, who: 'yo')!);
      state.apply(host.decide({'k': 'sembrar', 'b': 1, 'p': 'nabo_claro',
          'n': 1, ...keys([(0, 0)])}, now: 0, who: 'yo')!);
      state.apply(host.rain(1, 5)!);
      expect(state.plot(1, 0, 0)!.wetAt(100), isTrue);
    });

    test('dos PCs aplicando los mismos cambios quedan iguales', () {
      final other = FarmState();
      final reqs = [
        ({'k': 'arar', 'b': 1, ...keys(PlotRules.rect((0, 0), (2, 2)))}, 'a'),
        ({'k': 'sembrar', 'b': 1, 'p': 'trigo_dorado', 'n': 9,
            ...keys(PlotRules.rect((0, 0), (2, 2)))}, 'a'),
        ({'k': 'regar', 'b': 1, ...keys(PlotRules.waterSquare((1, 1)))}, 'b'),
      ];
      var t = 0.0;
      for (final (r, who) in reqs) {
        final c = host.decide(r, now: t += 3, who: who)!;
        state.apply(c);
        other.apply(c);
      }
      expect(other.toJson().toString(), state.toJson().toString());
      final loaded = FarmState()..loadJson(state.toJson());
      expect(loaded.toJson().toString(), state.toJson().toString());
    });
  });

  test('azada, regadera, jaula y dardos están en el catálogo y se fabrican', () {
    for (final id in [FarmItems.azada, FarmItems.regadera, FarmItems.jaula,
        FarmItems.dardo, FarmItems.lana, FarmItems.leche, FarmItems.trufa]) {
      expect(Items.isKnown(id), isTrue, reason: id);
    }
    expect(Items.of(FarmItems.azada).isTool, isTrue);
    for (final id in [FarmItems.azada, FarmItems.regadera, FarmItems.jaula,
        FarmItems.dardo]) {
      expect(Recipes.all.any((r) => r.result == id), isTrue, reason: id);
    }
  });

  test('guardia del pico: nada a menos de 0,3 u de una celda arada', () {
    final keys = [PlotRules.key(0, 0)];
    const c = BaseRules.cell;
    // Dentro de la celda, y al lado hasta 0,3 u de su borde.
    expect(PlotRules.near(keys, c / 2, c / 2, 0.3), isTrue);
    expect(PlotRules.near(keys, c + 0.29, c / 2, 0.3), isTrue);
    expect(PlotRules.near(keys, c + 0.31, c / 2, 0.3), isFalse);
    // En diagonal mide a la esquina.
    expect(PlotRules.near(keys, c + 0.2, c + 0.2, 0.3), isTrue);
    expect(PlotRules.near(keys, c + 0.25, c + 0.25, 0.3), isFalse);
    expect(PlotRules.near(const [], 0, 0, 5), isFalse);
  });

  test('arena y nieve piden tierra encima; lo demás se ara', () {
    expect(PlotRules.groundProblem(DigMaterial.sand),
        'Arena: pon tierra para arar');
    expect(PlotRules.groundProblem(DigMaterial.snow),
        'Nieve: pon tierra para arar');
    // El fondo de un hoyo en la piedra (`picar.md` §3.1).
    expect(PlotRules.groundProblem(DigMaterial.stone),
        'Piedra: pon tierra para arar');
    for (final m in [DigMaterial.sod, DigMaterial.soil, DigMaterial.mud]) {
      expect(PlotRules.groundProblem(m), isNull, reason: '$m');
    }
  });

  test('arena y nieve como se ven, con puntos reales del mundo 1', () {
    final s = TerrainSampler(const PlanetConfig(seed: 1));
    (Biome, DigMaterial) at(double x, double y, double z) {
      final t = s.sample(x, y, z);
      return (t.biome, DigRules.top(t.biome, t.color));
    }

    // Duna del interior: meseta a 18 u sobre el mar, pintada de arena.
    final dune = at(0.9199986211338924, -0.28552634096712354,
        -0.2684720576254864);
    expect(dune, (Biome.plateau, DigMaterial.sand));
    expect(PlotRules.groundProblem(dune.$2), 'Arena: pon tierra para arar');
    // Cima nevada de un bosque frío (no es el bioma nieve).
    final peak = at(0.18619088286524016, 0.945119589389709,
        0.2684807570193628);
    expect(peak, (Biome.coldForest, DigMaterial.snow));
    expect(PlotRules.groundProblem(peak.$2), 'Nieve: pon tierra para arar');
    // Playa y pasto.
    expect(at(-0.4256575264797093, 0.6146101236136682, 0.6641310609381006),
        (Biome.beach, DigMaterial.sand));
    final grass = at(0.3947314081317339, 0.38877905614279956,
        0.8324890155065425);
    expect(grass, (Biome.meadow, DigMaterial.sod));
    expect(PlotRules.groundProblem(grass.$2), isNull);
    // La roca y los acantilados grises no son arena.
    expect(
        DigRules.top(Biome.cliffs, BiomePalette.cliffs), DigMaterial.stone);
  });

  test('el pico suelta arena donde se ve arena; la tierra la tapa', () {
    final s = TerrainSampler(const PlanetConfig(seed: 1));
    final t = s.sample(0.9199986211338924, -0.28552634096712354,
        -0.2684720576254864);
    // La duna: arena arriba y unas capas más, aunque el bioma sea meseta.
    expect(DigRules.layer(t.biome, t.color, 0), DigMaterial.sand);
    expect(DigRules.layer(t.biome, t.color, 3), DigMaterial.sand);
    expect(DigRules.layer(t.biome, t.color, 9),
        DigRules.natural(t.biome, 9));
    // El pasto sigue igual.
    final g = s.sample(0.3947314081317339, 0.38877905614279956,
        0.8324890155065425);
    expect(DigRules.layer(g.biome, g.color, 0), DigMaterial.sod);
    // Una capa de tierra en el centro de la celda: arriba es tierra en el
    // centro y hasta el medio del borde (más de 0,03 u sobre el suelo).
    const br = 12500.0;
    final op = DigOp.add(Vector3(0, br, 0), DigMaterial.soil,
        radius: PlotRules.soilRadius, amount: PlotRules.soilAmount);
    double surface(double x) {
      var lo = br - 0.5, hi = br + 0.5;
      for (var k = 0; k < 40; k++) {
        final m = (lo + hi) / 2;
        if (DigOps.densityWith(br, x, m, 0, [op]) > 0) {
          lo = m;
        } else {
          hi = m;
        }
      }
      return lo - br;
    }

    expect(surface(0), closeTo(PlotRules.soilAmount, 0.01));
    expect(surface(BaseRules.cell / 2), greaterThan(0.03));
    expect(DigOps.addedAt(0, br + 0.06, 0, [op]), DigMaterial.soil);
  });

  test('pendiente: se ara en loma suave, no en fuerte ni torcida (§4.2)', () {
    const c = BaseRules.cell;
    // Plano.
    expect(PlotRules.tooSteep(0, 0, 0, 0), isFalse);
    // Loma suave de 10° hacia el este.
    final s10 = c * math.tan(10 * math.pi / 180);
    expect(PlotRules.tooSteep(0, s10, 0, s10), isFalse);
    // Fuerte: 20°.
    final s20 = c * math.tan(20 * math.pi / 180);
    expect(PlotRules.tooSteep(0, s20, 0, s20), isTrue);
    // Torcida: una esquina 0,15 u más alta que el plano de las otras.
    expect(PlotRules.tooSteep(0, 0, 0, 0.15), isTrue);
    expect(PlotRules.tooSteep(0, 0, 0, 0.08), isFalse);
  });
}
