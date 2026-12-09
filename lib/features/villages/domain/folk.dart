import 'dart:math' as math;

/// Dónde le gusta vivir a una raza (`aldeas_y_liga.md` §14.2).
enum FolkHome { plains, mountains, forest, coast, peaks }

/// Viva y común, rara (pocos caseríos) o extinta (solo ruinas) (§14.1).
enum FolkFate { living, rare, extinct }

/// Una raza: todas originales. Cambia el cuerpo de su gente (escala y
/// tinte de la instancia), la escala de sus casas y lo que cuentan.
class Folk {
  const Folk({
    required this.id,
    required this.name,
    required this.home,
    required this.fate,
    required this.height,
    required this.girth,
    required this.skin,
    required this.trait,
    required this.custom,
    required this.syllables,
    this.houseScale = 1,
    this.base = false,
  });

  /// Índice en [FolkRoster.all].
  final int id;

  /// En plural: «Roqueños».
  final String name;
  final FolkHome home;
  final FolkFate fate;

  /// Escala del cuerpo: alto (0,78–1,3) y ancho (0,8–1,3).
  final double height, girth;

  /// Color de la piel (0xRRGGBB): tiñe la cabeza.
  final int skin;

  /// Qué eran o qué son: «herreros que tallan la roca».
  final String trait;

  /// Una costumbre: «cantan a la luna antes de dormir».
  final String custom;

  /// Sílabas para nombres de sus héroes y ciudades viejas.
  final (List<String>, List<String>) syllables;

  /// Escala de sus casas (Roqueños más bajas, Celestes más altas).
  final double houseScale;

  /// Una de las cinco de siempre (`mundo_vivo.md` §6.1).
  final bool base;

  bool get alive => fate != FolkFate.extinct;

  /// «de los Roqueños».
  String get ofThem => 'de los $name';

  /// Un nombre con sus sílabas («Odrenal»).
  String nameWith(math.Random rng, {bool long = false}) {
    final (a, b) = syllables;
    final s = StringBuffer(a[rng.nextInt(a.length)]);
    if (long || rng.nextBool()) s.write(a[rng.nextInt(a.length)]);
    s.write(b[rng.nextInt(b.length)]);
    final t = s.toString();
    return t[0].toUpperCase() + t.substring(1);
  }
}

/// Las razas de un mundo, por semilla (§14.1).
class FolkRoster {
  FolkRoster._(this.all);

  final List<Folk> all;

  static final Map<int, FolkRoster> _cache = {};

  /// Siempre la misma lista para la misma semilla.
  static FolkRoster of(int seed) {
    final hit = _cache[seed];
    if (hit != null) return hit;
    if (_cache.length > 8) _cache.clear();
    return _cache[seed] = _build(seed);
  }

  Folk operator [](int id) => all[id.clamp(0, all.length - 1)];

  Iterable<Folk> get living => all.where((f) => f.fate == FolkFate.living);
  Iterable<Folk> get rare => all.where((f) => f.fate == FolkFate.rare);
  Iterable<Folk> get extinct => all.where((f) => f.fate == FolkFate.extinct);

  /// La raza común de [home] (puede estar extinta: entonces no hay nadie).
  Folk commonOf(FolkHome home) =>
      all.firstWhere((f) => f.base && f.home == home);

  /// Las raras que viven en [home] (o todas las raras si ninguna).
  List<Folk> rareOf(FolkHome home) {
    final r = rare.toList();
    final here = [
      for (final f in r)
        if (f.home == home) f,
    ];
    return here.isEmpty ? r : here;
  }

  // ---------------------------------------------------------------------

  static const _baseFolk = [
    (
      'Llaneros',
      FolkHome.plains,
      1.0,
      1.0,
      0xdcb08e,
      'granjeros y jinetes de las praderas',
      'celebran la siega con una feria de tres días',
      (['al', 'bren', 'cor', 'den', 'mar', 'tal'], ['ric', 'wen', 'dor', 'ane']),
      1.0,
    ),
    (
      'Roqueños',
      FolkHome.mountains,
      0.82,
      1.25,
      0xb89478,
      'herreros que tallan ciudades en la roca',
      'escuchan la montaña con la oreja en la piedra',
      (['dur', 'kar', 'gor', 'bal', 'dun', 'thor'], ['ak', 'grim', 'dun', 'or']),
      0.85,
    ),
    (
      'Silvanos',
      FolkHome.forest,
      1.15,
      0.85,
      0xc8b88e,
      'cuidadores y sanadores de criaturas, con casas en los árboles',
      'plantan un árbol por cada niño que nace',
      (['ae', 'lin', 'syl', 'thi', 'el', 'ny'], ['wen', 'thil', 'ra', 'lis']),
      1.0,
    ),
    (
      'Mareños',
      FolkHome.coast,
      0.95,
      1.1,
      0x8fb7a8,
      'pescadores y jinetes de las criaturas del mar',
      'cantan para llamar a las mantas al amanecer',
      (['ma', 'cor', 'nau', 'pel', 'sa', 'ola'], ['ril', 'mo', 'ena', 'ua']),
      1.0,
    ),
    (
      'Celestes',
      FolkHome.peaks,
      1.1,
      0.9,
      0xeadfd6,
      'jinetes de aves que guardan los santuarios del cielo',
      'dejan una pluma en cada cumbre que visitan',
      (['ai', 'ze', 'cie', 'lu', 'vá', 'pir'], ['ra', 'lio', 'nae', 'el']),
      1.1,
    ),
  ];

  static const _starts = [
    'mus', 'tej', 'orn', 'vel', 'qui', 'za', 'ilv', 'bru', 'nim', 'to',
    'fen', 'cal', 'ub', 'yel',
  ];
  static const _mids = ['e', 'a', 'i', 'o', 'al', 'ur', 'en'];
  static const _ends = [
    'garros', 'luces', 'vanos', 'ditas', 'mires', 'olos', 'ninos',
    'dalos', 'quenos', 'barios', 'rines',
  ];
  static const _nameEnds = ['an', 'el', 'or', 'ith', 'un', 'ar', 'is', 'ova'];
  static const _oldEnds = ['eldos', 'arcos', 'imos', 'antes', 'ores'];

  static const _traits = [
    'tejedores que hilan seda de luciérnaga',
    'pastores de caracoles gigantes',
    'cantores que hablan con el viento',
    'alfareros del barro que respira',
    'guardianes de los hongos que brillan',
    'nómadas que siguen a las nubes bajas',
    'carpinteros de raíces vivas',
    'astrónomos que leen las estrellas en el agua',
  ];
  static const _customs = [
    'se saludan tocándose la frente',
    'nunca cortan una flor sin pedir permiso',
    'guardan silencio la primera hora del día',
    'pintan sus puertas con el color de su criatura',
    'cuentan los años por las lunas llenas',
    'regalan una piedra lisa a quien llega',
  ];
  static const _oldTraits = [
    'constructores de torres que tocaban las nubes',
    'sabios que escribían en piedra todo lo que veían',
    'domadores de colosales',
    'músicos que hacían cantar a las montañas',
  ];
  static const _skins = [
    0xc9a78a, 0x8fb39a, 0xb7a3c9, 0xd9c27a, 0x9fb6c9, 0x7d5d4a, 0xe3d2c3,
  ];

  static FolkRoster _build(int seed) {
    final rng = math.Random(seed * 8053 + 29);
    final out = <Folk>[];
    // Con 35 %, una de las cinco (nunca los Llaneros) ya no existe.
    final goneBase = rng.nextDouble() < 0.35 ? 1 + rng.nextInt(4) : -1;
    for (var i = 0; i < _baseFolk.length; i++) {
      final b = _baseFolk[i];
      out.add(
        Folk(
          id: i,
          name: b.$1,
          home: b.$2,
          fate: i == goneBase ? FolkFate.extinct : FolkFate.living,
          height: b.$3,
          girth: b.$4,
          skin: b.$5,
          trait: b.$6,
          custom: b.$7,
          syllables: b.$8,
          houseScale: b.$9,
          base: true,
        ),
      );
    }
    final used = <String>{};
    String invent(List<String> ends) {
      for (;;) {
        final s = StringBuffer(_starts[rng.nextInt(_starts.length)]);
        if (rng.nextBool()) s.write(_mids[rng.nextInt(_mids.length)]);
        s.write(ends[rng.nextInt(ends.length)]);
        final t = s.toString();
        final n = t[0].toUpperCase() + t.substring(1);
        if (used.add(n)) return n;
      }
    }

    (List<String>, List<String>) syllables() {
      final a = [for (var k = 0; k < 5; k++) _starts[rng.nextInt(_starts.length)]];
      final b = [for (var k = 0; k < 3; k++) _nameEnds[rng.nextInt(_nameEnds.length)]];
      return (a, b);
    }

    // Razas nuevas y raras: 2 o 3.
    final rareCount = 2 + rng.nextInt(2);
    final traits = [..._traits]..shuffle(rng);
    final customs = [..._customs]..shuffle(rng);
    for (var k = 0; k < rareCount; k++) {
      out.add(
        Folk(
          id: out.length,
          name: invent(_ends),
          home: FolkHome.values[rng.nextInt(FolkHome.values.length)],
          fate: FolkFate.rare,
          height: 0.78 + rng.nextDouble() * 0.52,
          girth: 0.8 + rng.nextDouble() * 0.5,
          skin: _skins[rng.nextInt(_skins.length)],
          trait: traits[k % traits.length],
          custom: customs[k % customs.length],
          syllables: syllables(),
          houseScale: 0.85 + rng.nextDouble() * 0.3,
        ),
      );
    }
    // La raza antigua que existió y ya no está.
    out.add(
      Folk(
        id: out.length,
        name: invent(_oldEnds),
        home: FolkHome.values[rng.nextInt(FolkHome.values.length)],
        fate: FolkFate.extinct,
        height: 1.0 + rng.nextDouble() * 0.3,
        girth: 0.85 + rng.nextDouble() * 0.3,
        skin: _skins[rng.nextInt(_skins.length)],
        trait: _oldTraits[rng.nextInt(_oldTraits.length)],
        custom: customs[(rareCount + 1) % customs.length],
        syllables: syllables(),
        houseScale: 1.2,
      ),
    );
    return FolkRoster._(out);
  }
}
