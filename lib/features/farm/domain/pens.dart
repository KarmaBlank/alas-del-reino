import 'dart:math' as math;

import '../../building/domain/base_grid.dart';
import '../../building/domain/build_state.dart';
import '../../building/domain/pieces.dart';
import 'farm_animals.dart';
import 'farm_solids.dart';
import 'farm_state.dart';
import 'plots.dart';

/// Números del corral (`granja.md` §6). Dart puro.
abstract final class PenRules {
  /// Mitad del lado de la cerca (4×4 celdas, menos el grueso del poste),
  /// igual que la malla del corral, que se arma a la escala del modelo y
  /// se agranda ×[BaseRules.scale] (`construccion.md` §3.1): 1,35 u.
  static const half = (2 * BaseRules.modelCell - 0.03) * BaseRules.scale;

  /// Hasta dónde pasean adentro (a ≥ 0,15 u de la cerca).
  static const roam = half - 0.15;

  /// Lo que se mantiene F para faenar (s, `fauna_por_planeta.md` §3) y a
  /// cuánto del animal.
  static const butcherSec = 1.2, butcherReach = 1.2;

  /// Animales por corral (adultos y crías) y corrales por base.
  static const capacity = 8;
  static const perBase = 4;

  /// Se suelta o se encierra a ≤ esta distancia del centro del corral
  /// (adentro, o justo en la tranquera).
  static const enterReach = half + 0.25;

  /// El punto local (x, z) del corral [pen] (sin giro) que corresponde al
  /// punto (x, z) de la grilla de su base.
  static ({double x, double z}) toPen(PieceRecord pen, double x, double z) {
    final dx = x - pen.x, dz = z - pen.z;
    final c = math.cos(pen.yaw), s = math.sin(pen.yaw);
    return (x: dx * c + dz * s, z: -dx * s + dz * c);
  }

  /// Al revés: del punto local del corral a la grilla de la base.
  static ({double x, double z}) toBase(PieceRecord pen, double px, double pz) {
    final c = math.cos(pen.yaw), s = math.sin(pen.yaw);
    return (x: pen.x + px * c - pz * s, z: pen.z + px * s + pz * c);
  }

  /// Si el punto local está adentro de la cerca.
  static bool inside(double px, double pz) =>
      px.abs() < half - 0.04 && pz.abs() < half - 0.04;

  /// Los corrales de [base].
  static Iterable<PieceRecord> of(BuildState b, int base) =>
      b.piecesOf(base).where((p) => p.def.use == PieceUse.pen);
}

/// Crianza como Minecraft (`granja.md` §7).
abstract final class BreedRules {
  static const loveSec = 30.0, coolSec = 600.0, growSec = 1200.0;
  static const feedCut = 120.0, babySize = 0.55;
}

/// Productos del corral (`granja.md` §8): salen de la hora.
abstract final class ProductRules {
  static const maxStored = 3;

  /// Cuántos productos tiene listos [a] a la hora [now] (0 si es cría o
  /// si no da nada vivo).
  static int ready(PenAnimal a, double now) =>
      _count(a, now, a.species.product, a.species.every);

  static int _count(PenAnimal a, double now, String? item, double every) {
    if (item == null || item.isEmpty || every <= 0 || !a.adult(now)) return 0;
    final from = math.max(a.since, a.adultAt);
    final n = ((now - from) / every).floor();
    return n.clamp(0, maxStored);
  }

  /// Todo lo listo de [a]: el producto y el segundo (las plumas de la
  /// gallina, `fauna_por_planeta.md` §3).
  static Map<String, int> lootOf(PenAnimal a, double now) {
    final s = a.species;
    final n = ready(a, now);
    final x = _count(a, now, s.extra, s.extraEvery);
    return {
      if (n > 0) s.product: n,
      if (x > 0) s.extra!: x,
    };
  }

  /// Lo listo de todo un corral: producto → cantidad.
  static Map<String, int> of(Iterable<PenAnimal> all, double now) {
    final out = <String, int>{};
    for (final a in all) {
      for (final e in lootOf(a, now).entries) {
        out[e.key] = (out[e.key] ?? 0) + e.value;
      }
    }
    return out;
  }
}

/// Lo que la granja le prohíbe a la construcción (`construccion.md`
/// §16). Lo consulta `BuildState` (anfitrión y avisos).
abstract final class FarmGuards {
  /// Por qué no se puede poner [def] en (x, z) de [base], o null.
  static String? place(FarmState farm, BuildState build, int base,
      PieceDef def, double x, double z) {
    if (def.use == PieceUse.pen &&
        PenRules.of(build, base).length >= PenRules.perBase) {
      return 'Ya hay ${PenRules.perBase} corrales en esta base';
    }
    final tilled = farm.plotsOf(base);
    if (tilled.isEmpty) return null;
    if (def.snap == Snap.cell) {
      if (def.layer != CellLayer.floor && def.layer != CellLayer.block) {
        return null;
      }
      final (i, j) = PlotRules.cellOf(x, z);
      return tilled.containsKey(PlotRules.key(i, j)) ? 'Ahí hay huerta' : null;
    }
    if (def.snap == Snap.edge) return null;
    // Libres y de esquina: un círculo contra el cuadrado de cada celda.
    const h = BaseRules.cell / 2;
    for (final k in tilled.keys) {
      final (i, j) = PlotRules.unkey(k);
      final (cx, cz) = PlotRules.center(i, j);
      final dx = math.max((x - cx).abs() - h, 0.0);
      final dz = math.max((z - cz).abs() - h, 0.0);
      if (dx * dx + dz * dz < def.radius * def.radius) return 'Ahí hay huerta';
    }
    return null;
  }

  /// Por qué no se puede desarmar [p], o null.
  static String? dismantle(FarmState farm, PieceRecord p) =>
      p.def.use == PieceUse.pen && farm.penAnimals(p.id).isNotEmpty
          ? 'Saca a los animales primero'
          : null;
}

/// Un animal del corral (`granja.md` §6–§8). Lo que se comparte es solo
/// quién es y sus horas; dónde pasea se calcula en cada PC.
class PenAnimal {
  PenAnimal({
    required this.id,
    required this.species,
    required this.seed,
    required this.born,
    required this.since,
  });

  final int id;
  final FarmSpecies species;
  final int seed;

  /// Hora del mundo en que nació en el corral (crías); los que se
  /// encierran ya grandes nacen «antes del mundo» (adultos).
  final double born;

  /// Desde cuándo junta su producto (§8).
  double since;

  /// Enamorado hasta y sin poder criar hasta (§7).
  double loveUntil = 0, coolUntil = 0;

  /// Segundos que le quitó la comida a su crecer (crías, §7).
  double fed = 0;

  /// Hora en que es (o fue) adulto.
  double get adultAt => born + BreedRules.growSec - fed;
  bool adult(double now) => now >= adultAt;

  /// Tamaño: la cría nace a 0,55 y llega a 1 al hacerse adulta.
  double size(double now) {
    if (adult(now)) return 1;
    final k = ((now - born) / (adultAt - born)).clamp(0.0, 1.0);
    return BreedRules.babySize + (1 - BreedRules.babySize) * k;
  }

  bool inLove(double now) => loveUntil > now;

  /// Si come [food] ahora: crías siempre; adultos si no están
  /// enamorados ni en su enfriamiento.
  bool wants(String food, double now) {
    if (!species.eats(food)) return false;
    if (!adult(now)) return true;
    return !inLove(now) && now >= coolUntil;
  }

  Map<String, Object?> toJson() => {
        'i': id,
        'sp': species.id,
        'sd': seed,
        'n': born,
        'd': since,
        if (loveUntil > 0) 'am': loveUntil,
        if (coolUntil > 0) 'en': coolUntil,
        if (fed > 0) 'co': fed,
      };

  static PenAnimal? fromJson(Object? j) {
    if (j is! Map) return null;
    final sp = FarmAnimals.of(j['sp'] as String? ?? '');
    if (sp == null) return null;
    return PenAnimal(
      id: (j['i'] as num?)?.toInt() ?? 0,
      species: sp,
      seed: (j['sd'] as num?)?.toInt() ?? 0,
      born: (j['n'] as num?)?.toDouble() ?? -1e9,
      since: (j['d'] as num?)?.toDouble() ?? 0,
    )
      ..loveUntil = (j['am'] as num?)?.toDouble() ?? 0
      ..coolUntil = (j['en'] as num?)?.toDouble() ?? 0
      ..fed = (j['co'] as num?)?.toDouble() ?? 0;
  }
}

/// Un corral con sus animales, por id de la pieza.
class PenState {
  PenState(this.base);

  final int base;
  final Map<int, PenAnimal> animals = {};

  bool get full => animals.length >= PenRules.capacity;

  Map<String, Object?> toJson() => {
        'b': base,
        'a': [for (final a in animals.values) a.toJson()],
      };

  static PenState? fromJson(Object? j) {
    if (j is! Map) return null;
    final p = PenState((j['b'] as num?)?.toInt() ?? 0);
    for (final a in (j['a'] as List?) ?? const []) {
      final x = PenAnimal.fromJson(a);
      if (x != null) p.animals[x.id] = x;
    }
    return p;
  }
}

enum PenMove { stand, walk, graze, sleep }

/// El paseo de un animal dentro del corral (`granja.md` §6): elige un
/// punto al azar a ≥ 0,15 u de la cerca, camina, pasta 2–6 s y de noche
/// duerme. Paso fijo de 30 Hz, determinista por su semilla. Coordenadas
/// locales del corral (x, z).
class PenWalker {
  PenWalker(int seed, {required this.walkSpeed})
      : _rng = math.Random(seed) {
    x = (_rng.nextDouble() * 2 - 1) * PenRules.roam;
    z = (_rng.nextDouble() * 2 - 1) * PenRules.roam;
    heading = _rng.nextDouble() * 2 * math.pi;
    _timer = 0.5 + _rng.nextDouble() * 2;
  }

  static const step = 1 / 30;

  final math.Random _rng;
  final double walkSpeed;

  double x = 0, z = 0, heading = 0, speed = 0;
  double _tx = 0, _tz = 0, _timer = 0;
  PenMove move = PenMove.stand;

  /// 0 despierto … 1 dormido (se echa de a poco).
  double sleepK = 0;

  /// Un paso fijo; [night] 0 día … 1 noche.
  void advance(double night) {
    const dt = step;
    final sleepy = night > 0.6;
    sleepK += ((sleepy ? 1.0 : 0.0) - sleepK) * (1 - math.exp(-dt / 0.8));
    if (sleepy) {
      move = PenMove.sleep;
      speed = 0;
      return;
    }
    if (move == PenMove.sleep) {
      move = PenMove.stand;
      _timer = 1;
    }
    _timer -= dt;
    switch (move) {
      case PenMove.walk:
        final dx = _tx - x, dz = _tz - z;
        final d = math.sqrt(dx * dx + dz * dz);
        if (d < 0.04 || _timer <= 0) {
          move = PenMove.graze;
          _timer = 2 + _rng.nextDouble() * 4;
          speed = 0;
          break;
        }
        final want = math.atan2(dz, dx);
        var turn = want - heading;
        while (turn > math.pi) {
          turn -= 2 * math.pi;
        }
        while (turn < -math.pi) {
          turn += 2 * math.pi;
        }
        heading += turn.clamp(-3 * dt, 3 * dt);
        speed += (walkSpeed - speed) * (1 - math.exp(-dt / 0.3));
        x += math.cos(heading) * speed * dt;
        z += math.sin(heading) * speed * dt;
        x = x.clamp(-PenRules.roam, PenRules.roam);
        z = z.clamp(-PenRules.roam, PenRules.roam);
        // Rodea el comedero y el bebedero (§6.1).
        final out = FarmSolids.outOfTroughs(x, z, 0.08);
        x = out.$1;
        z = out.$2;
      case PenMove.graze:
      case PenMove.stand:
      case PenMove.sleep:
        speed *= math.exp(-dt / 0.2);
        if (_timer <= 0) {
          if (_rng.nextDouble() < 0.7) {
            _tx = (_rng.nextDouble() * 2 - 1) * PenRules.roam;
            _tz = (_rng.nextDouble() * 2 - 1) * PenRules.roam;
            move = PenMove.walk;
            _timer = 8;
          } else {
            move = PenMove.stand;
            _timer = 1 + _rng.nextDouble() * 2;
          }
        }
    }
  }
}
