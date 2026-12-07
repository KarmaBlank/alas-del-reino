import 'trust.dart';

/// Lo que se le sube a una compañera (`criaturas.md` §17.6).
enum CreatureStat {
  /// Aguante en pelea y estamina de montura.
  vigor,

  /// Daño de sus técnicas.
  strength,

  /// Resta daño recibido.
  guard,

  /// Rapidez al correr y montada, y la carga de la habilidad.
  speed,
}

/// Rangos por stat (0–5) y sus reglas. Serializable.
class CreatureUpgrades {
  CreatureUpgrades([Map<CreatureStat, int>? ranks]) : _ranks = {...?ranks};

  static const maxRank = 5;

  /// Cuánto suma cada rango.
  static const perRank = 0.05;

  final Map<CreatureStat, int> _ranks;

  int rank(CreatureStat s) => _ranks[s] ?? 0;

  /// Puntos gastados en total.
  int get spent => _ranks.values.fold(0, (a, b) => a + b);

  /// Puntos que da [level] (uno por nivel desde el 2).
  static int pointsAt(int level) => level < 1 ? 0 : level - 1;

  /// Puntos libres a [level].
  int points(int level) => pointsAt(level) - spent;

  /// Hasta qué rango puede subir con [bond] (los corazones, mínimo 1).
  static int capFor(double bond) => Hearts.of(bond).clamp(1, maxRank);

  /// Si [s] puede subir un rango a [level] con [bond].
  bool canRaise(CreatureStat s, int level, double bond) =>
      points(level) > 0 && rank(s) < capFor(bond);

  /// Sube [s] un rango. Devuelve si se pudo.
  bool raise(CreatureStat s, int level, double bond) {
    if (!canRaise(s, level, bond)) return false;
    _ranks[s] = rank(s) + 1;
    return true;
  }

  /// Nombre y qué sube, para el menú.
  static String label(CreatureStat s) => switch (s) {
    CreatureStat.vigor => 'Vida',
    CreatureStat.strength => 'Fuerza',
    CreatureStat.guard => 'Defensa',
    CreatureStat.speed => 'Rapidez',
  };

  static String describe(CreatureStat s) => switch (s) {
    CreatureStat.vigor => 'Aguante en pelea y estamina montada',
    CreatureStat.strength => 'Daño de sus técnicas',
    CreatureStat.guard => 'Recibe menos daño',
    CreatureStat.speed => 'Corre más y carga antes la habilidad',
  };

  Map<String, Object> toJson() => {
    for (final e in _ranks.entries)
      if (e.value > 0) e.key.name: e.value,
  };

  factory CreatureUpgrades.fromJson(Map<String, Object?>? j) {
    final out = CreatureUpgrades();
    if (j == null) return out;
    for (final s in CreatureStat.values) {
      final v = j[s.name];
      if (v is num) out._ranks[s] = v.toInt().clamp(0, maxRank);
    }
    return out;
  }
}
