import 'dart:math' as math;

import 'package:vector_math/vector_math.dart';

import '../../villages/domain/culture.dart';
import 'creature_family.dart';
import 'creature_genome.dart';
import 'creature_regions.dart';
import 'planet_codex.dart';

/// Un huevo: la especie (siempre la primera etapa de su línea) y la
/// semilla del individuo que va a nacer (`criaturas.md` §16.5).
class CreatureEgg {
  const CreatureEgg(this.species, this.seed);
  final int species;
  final int seed;

  SpeciesDef get def => speciesByNumber(species)!;

  Map<String, Object> toJson() => {'n': species, 's': seed};

  factory CreatureEgg.fromJson(Map<String, Object?> j) =>
      CreatureEgg((j['n'] as num).toInt(), (j['s'] as num).toInt());
}

/// Un nido salvaje con un huevo, cerca de un sitio del atlas.
class EggNest {
  EggNest(this.id, this.direction, this.egg);

  /// Id de 32 bits (sitio y ciclo): cualquier PC lo reconstruye.
  final int id;

  /// Dirección unitaria del nido (el que llama lo baja al suelo).
  final Vector3 direction;
  final CreatureEgg egg;
}

/// Un sitio del atlas donde puede haber nidos (santuario, nido, árbol
/// gigante o ruina): dirección unitaria y radio (u).
typedef NestSite = ({int index, Vector3 direction, double radius});

/// Nidos deterministas (§16.5): cada sitio del atlas tiene un nido con
/// huevo 1 de cada 3 ciclos de 20 min, a unos pasos del borde del sitio.
abstract final class EggNests {
  /// Cada cuánto cambian (s de juego): como las ranuras (§5.1).
  static const cycleSeconds = 20 * 60.0;

  /// A qué distancia del jugador se buscan (u).
  static const reach = 600.0;

  /// Las especies que salen de un huevo: la primera etapa de cada línea
  /// (las que crecen hacia otra y nadie crece hacia ellas) y las que no
  /// tienen etapas.
  static List<SpeciesDef> get hatchable {
    if (_hatchGen != PlanetCodex.generation) {
      _hatchable = _hatchableNow();
      _hatchGen = PlanetCodex.generation;
    }
    return _hatchable;
  }

  static List<SpeciesDef> _hatchable = const [];
  static int _hatchGen = -1;

  static List<SpeciesDef> _hatchableNow() {
    final grownInto = {
      for (final s in codexSpecies)
        if (s.adult != null) s.adult!,
    };
    return [
      for (final s in codexSpecies)
        if (s.implemented &&
            s.plan != BodyPlan.bird &&
            !grownInto.contains(s.number) &&
            s.maxSize < 2.2)
          s,
    ];
  }

  static int cycleAt(double worldSeconds) =>
      (worldSeconds / cycleSeconds).floor();

  /// Los nidos con huevo cerca de [me] en este ciclo. [habitatAt] y
  /// [cultureAt] dicen qué especies pueden salir ahí; [taken], los ids de
  /// los que ya se llevaron.
  static List<EggNest> near({
    required int planetSeed,
    required Iterable<NestSite> sites,
    required Vector3 me,
    required double planetRadius,
    required int cycle,
    required Habitat? Function(Vector3 p) habitatAt,
    CultureId? Function(Vector3 p)? cultureAt,
    Set<int> taken = const {},
  }) {
    final out = <EggNest>[];
    final here = me.normalized();
    for (final s in sites) {
      final d =
          math.acos(s.direction.dot(here).clamp(-1.0, 1.0)) * planetRadius;
      if (d > reach + s.radius) continue;
      final seed = mixSeed(planetSeed, s.index, cycle, 0xe66);
      if (seed % 3 != 0) continue;
      final id = idFor(s.index, cycle);
      if (taken.contains(id)) continue;
      final r = math.Random(seed);
      // A unos pasos del borde del sitio, en una dirección al azar.
      final dir = _offset(
        s.direction,
        (s.radius + 15 + r.nextDouble() * 25) / planetRadius,
        r.nextDouble() * 2 * math.pi,
      );
      if (dir.distanceTo(here) * planetRadius > reach) continue;
      final p = dir * planetRadius;
      final habitat = habitatAt(p);
      if (habitat == null) continue;
      final culture = cultureAt?.call(p);
      final pick = _pick(r, habitat, culture);
      if (pick == null) continue;
      out.add(EggNest(id, dir, CreatureEgg(pick.number, r.nextInt(1 << 31))));
    }
    return out;
  }

  static SpeciesDef? _pick(math.Random r, Habitat habitat, CultureId? c) {
    var total = 0.0;
    final options = <(SpeciesDef, double)>[];
    for (final s in hatchable) {
      if (!s.habitats.contains(habitat)) continue;
      final w = PlanetCodex.active.isClassic
          ? CreatureRegions.weight(s.family, c)
          : 1.0;
      options.add((s, w));
      total += w;
    }
    if (options.isEmpty) return null;
    var x = r.nextDouble() * total;
    for (final o in options) {
      x -= o.$2;
      if (x <= 0) return o.$1;
    }
    return options.last.$1;
  }

  /// Id compacto: 26 bits de sitio y 5 de ciclo.
  static int idFor(int site, int cycle) =>
      ((site & 0x3ffffff) << 5) | (cycle & 31);

  /// [dir] corrido [angle] rad sobre la esfera, hacia el rumbo [bearing].
  static Vector3 _offset(Vector3 dir, double angle, double bearing) {
    var t = dir.cross(Vector3(0, 1, 0));
    if (t.length2 < 1e-9) t = dir.cross(Vector3(1, 0, 0));
    t.normalize();
    final b = dir.cross(t)..normalize();
    final way = t * math.cos(bearing) + b * math.sin(bearing);
    return (dir * math.cos(angle) + way * math.sin(angle))..normalize();
  }
}

/// Un huevo que se incuba (§16.5): dónde y desde cuándo (s de juego).
class IncubatingEgg {
  IncubatingEgg(this.egg, this.place, this.startedAt, [this.at]);
  final CreatureEgg egg;

  /// `nido:<id de pieza>` o `fogata:<id>`.
  final String place;
  double startedAt;

  /// Dónde se dibuja (punto del mundo), si se sabe.
  final Vector3? at;

  /// Lo que tarda en nacer (s de juego).
  static const hatchSeconds = 15 * 60.0;

  double progress(double now) =>
      ((now - startedAt) / hatchSeconds).clamp(0.0, 1.0);
  bool ready(double now) => now - startedAt >= hatchSeconds;

  Map<String, Object> toJson() => {
    ...egg.toJson(),
    'p': place,
    't': startedAt,
    if (at != null) 'at': [at!.x, at!.y, at!.z],
  };

  factory IncubatingEgg.fromJson(Map<String, Object?> j) => IncubatingEgg(
    CreatureEgg.fromJson(j),
    j['p'] as String? ?? 'fogata',
    (j['t'] as num?)?.toDouble() ?? 0,
    switch (j['at']) {
      [final num x, final num y, final num z] => Vector3(
        x.toDouble(),
        y.toDouble(),
        z.toDouble(),
      ),
      _ => null,
    },
  );
}

/// Los huevos del jugador (§16.5): los que lleva, los que se incuban y
/// los nidos de este ciclo que ya vació. Se guarda con las criaturas.
class EggState {
  final List<CreatureEgg> carried = [];
  final List<IncubatingEgg> incubating = [];
  final Set<int> taken = {};
  int cycle = -1;

  /// Cuántos huevos puede llevar encima.
  static const maxCarried = 3;

  /// Cambió el ciclo de los nidos: los vaciados vuelven a contar.
  void enterCycle(int c) {
    if (c == cycle) return;
    cycle = c;
    taken.clear();
  }

  /// Toma el huevo de [nest]. false si ya lleva demasiados.
  bool take(EggNest nest) {
    if (carried.length >= maxCarried || taken.contains(nest.id)) return false;
    carried.add(nest.egg);
    taken.add(nest.id);
    return true;
  }

  /// Lo que se incuba en [place], o null.
  IncubatingEgg? at(String place) {
    for (final e in incubating) {
      if (e.place == place) return e;
    }
    return null;
  }

  /// Pone a incubar el primer huevo que lleva en [place] (uno por lugar).
  IncubatingEgg? incubate(String place, double now, [Vector3? where]) {
    if (carried.isEmpty || at(place) != null) return null;
    final e = IncubatingEgg(carried.removeAt(0), place, now, where);
    incubating.add(e);
    return e;
  }

  /// Saca los que ya nacen a [now]. Si el reloj volvió atrás (otra
  /// partida), el huevo sigue desde ahí sin perder lo que llevaba.
  List<IncubatingEgg> hatch(double now) {
    final out = <IncubatingEgg>[];
    incubating.removeWhere((e) {
      if (now < e.startedAt) e.startedAt = now;
      if (!e.ready(now)) return false;
      out.add(e);
      return true;
    });
    return out;
  }

  Map<String, Object> toJson() => {
    'llevas': [for (final e in carried) e.toJson()],
    'incuban': [for (final e in incubating) e.toJson()],
    'tomados': taken.toList()..sort(),
    'ciclo': cycle,
  };

  factory EggState.fromJson(Map<String, Object?> j) {
    final s = EggState()..cycle = (j['ciclo'] as num?)?.toInt() ?? -1;
    Map<String, Object?> m(Object? o) => (o as Map).cast<String, Object?>();
    for (final e in (j['llevas'] as List? ?? const [])) {
      s.carried.add(CreatureEgg.fromJson(m(e)));
    }
    for (final e in (j['incuban'] as List? ?? const [])) {
      s.incubating.add(IncubatingEgg.fromJson(m(e)));
    }
    for (final t in (j['tomados'] as List? ?? const [])) {
      s.taken.add((t as num).toInt());
    }
    return s;
  }

  EggState();
}

/// Cómo crece una cría (§16.5): cría → joven a los 30 min y joven →
/// adulta a los 90, de 40 % a 100 % del tamaño. Se agranda en pasos de
/// 5 % (se rearma la malla) para que no se note.
abstract final class Growth {
  static const youngAt = 30 * 60.0, adultAt = 90 * 60.0;
  static const hatchScale = 0.4, youngScale = 0.7;

  /// Variante rara de una cría (más que en la salvaje).
  static const rareChance = 1 / 64;

  /// Escala (0,4–1) a [age] s de vida.
  static double scale(double age) {
    if (age >= adultAt) return 1;
    if (age >= youngAt) {
      return youngScale +
          (1 - youngScale) * (age - youngAt) / (adultAt - youngAt);
    }
    return hatchScale +
        (youngScale - hatchScale) * math.max(0.0, age) / youngAt;
  }

  /// La escala redondeada al paso de 5 % (la que se dibuja).
  static double step(double age) => (scale(age) * 20).floorToDouble() / 20;

  static String stage(double age) => age >= adultAt
      ? 'adulta'
      : age >= youngAt
      ? 'joven'
      : 'cría';
}
