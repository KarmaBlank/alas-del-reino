import 'race.dart';

/// Los cristales de habilidad (`carreras_tierra_agua.md` §4). El nombre
/// del valor va al guardado: no renombrar.
enum SkillCrystal {
  chispa('Cristal de chispa', 'Largas con una Ráfaga en la mano'),
  escudo('Cristal de escudo', 'Largas con un Escudo de viento'),
  estela('Cristal de estela', 'Rebufo desde 1,5 × más lejos'),
  puerta('Cristal de puerta', '+25 % de impulso en cada puerta'),
  brisa('Cristal de brisa', 'Viento a favor cada 3 puertas'),
  calma('Cristal de calma', 'Los poderes ajenos te frenan la mitad');

  const SkillCrystal(this.label, this.effect);
  final String label, effect;

  static SkillCrystal? byName(Object? name) {
    for (final c in values) {
      if (c.name == name) return c;
    }
    return null;
  }
}

/// Lo que cambia en una carrera con un cristal puesto (§4). Sin cristal,
/// todo neutro.
class RaceEffects {
  const RaceEffects({
    this.startPower,
    this.startShield = false,
    this.draftRange = 1,
    this.ringBoost = 1,
    this.tailwindEvery,
    this.hitTime = 1,
  });

  static const none = RaceEffects();

  factory RaceEffects.of(SkillCrystal? c) => switch (c) {
    null => none,
    SkillCrystal.chispa => const RaceEffects(startPower: RacePower.gust),
    SkillCrystal.escudo => const RaceEffects(startShield: true),
    SkillCrystal.estela => const RaceEffects(draftRange: 1.5),
    SkillCrystal.puerta => const RaceEffects(ringBoost: 1.25),
    SkillCrystal.brisa => const RaceEffects(tailwindEvery: 3),
    SkillCrystal.calma => const RaceEffects(hitTime: 0.5),
  };

  /// Poder en la mano al largar.
  final RacePower? startPower;

  /// Escudo de viento puesto al largar.
  final bool startShield;

  /// Por cuánto se multiplica el alcance del rebufo y el impulso de cada
  /// puerta.
  final double draftRange, ringBoost;

  /// Cada cuántas puertas llega un Viento a favor (null: nunca).
  final int? tailwindEvery;

  /// Por cuánto se multiplica el tiempo que te frena un poder ajeno.
  final double hitTime;
}

/// Lo que el jugador lleva de las carreras (§4, §8): cristales, cuáles
/// van en cada montura, pistas terminadas y mejores tiempos. Dart puro,
/// con JSON de ida y vuelta (`jugador_carreras.json`).
class RaceCrystals {
  /// Repetidos de un mismo cristal, como mucho.
  static const maxEach = 9;

  /// Cada cuántas carreras terminadas llega uno al azar.
  static const everyFinishes = 3;

  /// Clave de montura del ave.
  static const birdKey = 'ave';

  final Map<SkillCrystal, int> owned = {};

  /// Montura ('ave' o el id de la compañera) → cristal puesto.
  final Map<String, SkillCrystal> equipped = {};

  /// Pistas terminadas alguna vez ('semilla:pista').
  final Set<String> finishedTracks = {};

  /// Mejor tiempo por pista ('semilla:pista').
  final Map<String, double> bests = {};

  /// Pistas abiertas por un altar ('semilla:pista').
  final Set<String> opened = {};

  /// Carreras terminadas en total (de cualquier tipo).
  int finishes = 0;

  int count(SkillCrystal c) => owned[c] ?? 0;

  /// El cristal de una pista: siempre el mismo, por su clave.
  static SkillCrystal ofTrack(String trackKey) =>
      SkillCrystal.values[_hash(trackKey) % SkillCrystal.values.length];

  /// Terminaste una carrera en [time] s. [trackKey] es la pista ('semilla:
  /// id'), o null si no es de una pista (santuario, altar). Devuelve los
  /// cristales ganados.
  List<SkillCrystal> finish({String? trackKey, required double time}) {
    final won = <SkillCrystal>[];
    if (trackKey != null) {
      if (finishedTracks.add(trackKey)) won.add(ofTrack(trackKey));
      final best = bests[trackKey];
      if (best == null || time < best) bests[trackKey] = time;
    }
    finishes++;
    if (finishes % everyFinishes == 0) {
      won.add(
        SkillCrystal.values[_hash('carrera:$finishes') %
            SkillCrystal.values.length],
      );
    }
    for (final c in won) {
      owned[c] = (count(c) + 1).clamp(0, maxEach);
    }
    return won;
  }

  /// Pone [c] en la montura [mount], o lo saca si ya estaba. False si no
  /// lo tienes.
  bool toggle(String mount, SkillCrystal c) {
    if (equipped[mount] == c) {
      equipped.remove(mount);
      return true;
    }
    if (count(c) <= 0) return false;
    equipped[mount] = c;
    return true;
  }

  RaceEffects effectsFor(String mount) => RaceEffects.of(equipped[mount]);

  Map<String, Object?> toJson() => {
    'v': 1,
    'tiene': {for (final e in owned.entries) e.key.name: e.value},
    'puestos': {for (final e in equipped.entries) e.key: e.value.name},
    'pistas': finishedTracks.toList()..sort(),
    'mejores': bests,
    'abiertas': opened.toList()..sort(),
    'terminadas': finishes,
  };

  static RaceCrystals fromJson(Object? j) {
    final out = RaceCrystals();
    if (j is! Map) return out;
    final has = j['tiene'];
    if (has is Map) {
      for (final e in has.entries) {
        final c = SkillCrystal.byName(e.key);
        final n = e.value;
        if (c != null && n is num) out.owned[c] = n.toInt().clamp(0, maxEach);
      }
    }
    final eq = j['puestos'];
    if (eq is Map) {
      for (final e in eq.entries) {
        final c = SkillCrystal.byName(e.value);
        if (c != null && e.key is String) out.equipped[e.key as String] = c;
      }
    }
    for (final t in (j['pistas'] as List?) ?? const []) {
      if (t is String) out.finishedTracks.add(t);
    }
    final b = j['mejores'];
    if (b is Map) {
      for (final e in b.entries) {
        if (e.key is String && e.value is num) {
          out.bests[e.key as String] = (e.value as num).toDouble();
        }
      }
    }
    for (final t in (j['abiertas'] as List?) ?? const []) {
      if (t is String) out.opened.add(t);
    }
    final f = j['terminadas'];
    if (f is num) out.finishes = f.toInt();
    return out;
  }

  /// FNV-1a de 32 bits: igual en cualquier máquina.
  static int _hash(String s) {
    var h = 0x811c9dc5;
    for (final c in s.codeUnits) {
      h ^= c;
      h = (h * 0x01000193) & 0xffffffff;
    }
    return h;
  }
}
