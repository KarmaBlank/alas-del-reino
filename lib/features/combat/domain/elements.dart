import '../../creatures/domain/creature_family.dart';

/// Estados que dejan los elementos (`combate.md` §5.1, portados de Ecos).
enum Status {
  /// Fuego: acumula; 1 de daño por pila al empezar su turno.
  burn,

  /// Agua: dura 2 turnos (se renueva, no acumula).
  wet,

  /// Viento: dura 1 turno (se renueva).
  charged,

  /// Planta: acumula; 1 de daño por pila al empezar su turno.
  spores,

  /// Tierra: acumula hasta 5 (−6 % rapidez, +10 % quiebre por pila).
  mud,

  /// Luz: acumula hasta 9; cura al aliado que la lleva.
  light,

  /// Aturdida: pierde su próximo turno.
  stun,
}

/// Reacciones (`combate.md` §5.2). Una por golpe, antes del daño.
enum Reaction {
  storm('Tormenta'),
  blast('Estallido'),
  mudlock('Barro'),
  bake('Cocer'),
  shortCircuit('Cortocircuito'),
  combustion('Combustión');

  const Reaction(this.label);
  final String label;

  bool get isConvergence => this == blast || this == combustion;
}

/// Tablas de elementos: estado, tipo, afinidades y reacciones.
abstract final class Elements {
  /// Estado que deja cada elemento (null: ninguno).
  static Status? statusOf(CreatureElement e) => switch (e) {
    CreatureElement.fire => Status.burn,
    CreatureElement.water => Status.wet,
    CreatureElement.wind => Status.charged,
    CreatureElement.plant => Status.spores,
    CreatureElement.earth => Status.mud,
    CreatureElement.stone => null,
    CreatureElement.light => Status.light,
  };

  /// Físico (tierra y piedra) o mágico.
  static bool isPhysical(CreatureElement e) =>
      e == CreatureElement.earth || e == CreatureElement.stone;

  /// Tope de pilas (los «de turnos» guardan turnos).
  static int cap(Status s) => switch (s) {
    Status.burn || Status.spores => 30,
    Status.mud => 5,
    Status.light => 9,
    Status.wet => 2,
    Status.charged => 1,
    Status.stun => 1,
  };

  /// Si el estado guarda turnos (se renueva) en vez de pilas.
  static bool timed(Status s) =>
      s == Status.wet || s == Status.charged || s == Status.stun;

  /// A qué es débil cada elemento (§5.3).
  static const weakTo = <CreatureElement, Set<CreatureElement>>{
    CreatureElement.fire: {CreatureElement.water, CreatureElement.stone},
    CreatureElement.water: {CreatureElement.plant, CreatureElement.wind},
    CreatureElement.plant: {CreatureElement.fire, CreatureElement.wind},
    CreatureElement.wind: {CreatureElement.stone},
    CreatureElement.earth: {CreatureElement.water, CreatureElement.plant},
    CreatureElement.stone: {CreatureElement.earth, CreatureElement.water},
    CreatureElement.light: {},
  };

  /// Multiplicador de afinidad de un golpe de [attack] contra una criatura
  /// de [defense] (débil ×1,5, su propio elemento ×0,5; se multiplican).
  static double affinity(
    CreatureElement attack,
    List<CreatureElement> defense,
  ) {
    var m = 1.0;
    for (final d in defense) {
      if (weakTo[d]!.contains(attack)) m *= 1.5;
      if (d == attack) m *= 0.5;
    }
    return m;
  }

  /// La reacción que dispara un golpe de [hit] sobre estos [statuses]
  /// (en orden de prioridad, como `kReactionTable` de Ecos).
  static Reaction? reaction(CreatureElement hit, Map<Status, int> statuses) {
    bool has(Status s) => (statuses[s] ?? 0) > 0;
    if (has(Status.wet) && hit == CreatureElement.wind) return Reaction.storm;
    if (has(Status.spores) && hit == CreatureElement.fire) {
      return Reaction.blast;
    }
    if (has(Status.wet) && hit == CreatureElement.earth) {
      return Reaction.mudlock;
    }
    if (has(Status.mud) && hit == CreatureElement.fire) return Reaction.bake;
    if (has(Status.charged) && hit == CreatureElement.water) {
      return Reaction.shortCircuit;
    }
    if (has(Status.burn) && hit == CreatureElement.plant) {
      return Reaction.combustion;
    }
    return null;
  }

  static String label(CreatureElement e) => switch (e) {
    CreatureElement.fire => 'Fuego',
    CreatureElement.water => 'Agua',
    CreatureElement.wind => 'Viento',
    CreatureElement.plant => 'Planta',
    CreatureElement.earth => 'Tierra',
    CreatureElement.stone => 'Piedra',
    CreatureElement.light => 'Luz',
  };
}
