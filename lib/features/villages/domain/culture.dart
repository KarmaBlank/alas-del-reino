import 'dart:math' as math;

import '../../planet/domain/worldgen/continents.dart';

/// Forma del techo de las casas de una cultura (`aldeas_y_liga.md` §3).
enum RoofStyle { gable, hip, flat, dome, pagoda, cone, stilts }

/// Pieza del centro de la plaza.
enum PlazaPiece { well, totem, obelisk, menhir, fountain }

/// Las 13 inspiraciones de `mundo_vivo.md` §6.0. Los ids son internos:
/// en el juego solo se ven los nombres inventados que salen de [Culture].
enum CultureId {
  westEurope,
  china,
  japan,
  norse,
  celtic,
  greek,
  egypt,
  persia,
  india,
  mesoamerica,
  andes,
  westAfrica,
  polynesia,
}

/// Datos de una cultura: todo lo procedural de una aldea sale de aquí.
/// Agregar una cultura es agregar una fila.
class Culture {
  const Culture({
    required this.id,
    required this.starts,
    required this.middles,
    required this.ends,
    required this.wall,
    required this.roof,
    required this.trim,
    required this.cloth,
    required this.roofStyle,
    required this.plaza,
    required this.trades,
    required this.teachings,
  });

  final CultureId id;

  /// Sílabas del generador de nombres (inventadas).
  final List<String> starts, middles, ends;

  /// Colores (0xRRGGBB): paredes, techos, adornos y ropa.
  final int wall, roof, trim;
  final List<int> cloth;
  final RoofStyle roofStyle;
  final PlazaPiece plaza;

  /// Trueques típicos: (das, cuántos, recibes, cuántos).
  final List<(String, int, String, int)> trades;

  /// Lo que enseñan sus sabios (ids de piezas y recetas; los lee la
  /// fase 9).
  final List<String> teachings;

  static Culture of(CultureId id) => cultures[id.index];

  /// Culturas posibles por carácter del continente (§3).
  static const byCharacter = {
    ContinentCharacter.meadows: [CultureId.westEurope, CultureId.celtic],
    ContinentCharacter.highlands: [
      CultureId.andes,
      CultureId.china,
      CultureId.norse,
    ],
    ContinentCharacter.archipelago: [
      CultureId.polynesia,
      CultureId.japan,
      CultureId.greek,
    ],
    ContinentCharacter.volcanic: [CultureId.japan, CultureId.mesoamerica],
    ContinentCharacter.mesas: [
      CultureId.egypt,
      CultureId.persia,
      CultureId.westAfrica,
    ],
    ContinentCharacter.fjords: [CultureId.norse, CultureId.celtic],
    ContinentCharacter.openSea: [CultureId.polynesia],
  };

  /// La cultura de un continente (determinista por semilla).
  static CultureId forContinent(Continent c, int seed) {
    final options = byCharacter[c.character]!;
    final h = (seed * 92821 + c.id * 6151) & 0x7fffffff;
    return options[h % options.length];
  }

  /// La de la ciudad de la liga: mezcla, india o persa.
  static CultureId forCity(int seed) =>
      seed.isEven ? CultureId.india : CultureId.persia;
}

/// Nombres inventados con las sílabas de una cultura.
class NameGen {
  NameGen(this.culture, int seed) : _rng = math.Random(seed);

  final Culture culture;
  final math.Random _rng;

  String _pick(List<String> l) => l[_rng.nextInt(l.length)];

  /// Un nombre de 2 o 3 sílabas, con mayúscula.
  String name({bool long = false}) {
    final b = StringBuffer(_pick(culture.starts));
    if (long || _rng.nextDouble() < 0.45) b.write(_pick(culture.middles));
    b.write(_pick(culture.ends));
    final s = b.toString();
    return s[0].toUpperCase() + s.substring(1);
  }
}

const _wood = 'madera', _leaf = 'hoja', _fiber = 'fibra';
const _stone = 'piedra', _flint = 'pedernal', _resin = 'resina';
const _rope = 'cuerda', _berry = 'baya', _feather = 'pluma';
const _scale = 'escama', _shell = 'concha', _crystal = 'cristal';

/// Una fila por [CultureId], en el mismo orden.
const cultures = [
  Culture(
    id: CultureId.westEurope,
    starts: ['val', 'bel', 'ros', 'mar', 'and', 'cor', 'lis', 'ber'],
    middles: ['en', 'a', 'el', 'or'],
    ends: ['dor', 'mont', 'ville', 'ric', 'ane', 'old', 'ette', 'wyn'],
    wall: 0xe8dcc4,
    roof: 0x8a4a32,
    trim: 0x5a3a24,
    cloth: [0x3a5a9a, 0x9a3a3a, 0x5a7a3a, 0xc8a040],
    roofStyle: RoofStyle.gable,
    plaza: PlazaPiece.well,
    trades: [
      (_wood, 6, _rope, 2),
      (_berry, 5, _resin, 2),
      (_stone, 4, _crystal, 1),
    ],
    teachings: ['pieza_entramado', 'receta_pan_de_bayas'],
  ),
  Culture(
    id: CultureId.china,
    starts: ['lian', 'shu', 'mei', 'tao', 'han', 'qin', 'yue', 'zhao'],
    middles: ['he', 'lo', 'an', 'yi'],
    ends: ['lan', 'shan', 'ming', 'feng', 'ting', 'hua', 'jun', 'wei'],
    wall: 0xe0d4b8,
    roof: 0x2f5a4a,
    trim: 0xa8322a,
    cloth: [0xa8322a, 0x2f5a8a, 0xd8b040, 0x4a7a5a],
    roofStyle: RoofStyle.pagoda,
    plaza: PlazaPiece.fountain,
    trades: [
      (_leaf, 8, _fiber, 4),
      (_stone, 5, _crystal, 1),
      (_wood, 6, _feather, 2),
    ],
    teachings: ['pieza_techo_curvo', 'receta_te_de_hojas'],
  ),
  Culture(
    id: CultureId.japan,
    starts: ['hoshi', 'aki', 'mi', 'tsu', 'ka', 'yo', 'sora', 'ren'],
    middles: ['ka', 'no', 'ri', 'shi'],
    ends: ['kawa', 'mura', 'ko', 'ta', 'ne', 'ru', 'hana', 'ji'],
    wall: 0xf0e6d4,
    roof: 0x3a3a44,
    trim: 0x8a2a24,
    cloth: [0x2a3a6a, 0x8a2a24, 0xe0d0b0, 0x4a6a4a],
    roofStyle: RoofStyle.hip,
    plaza: PlazaPiece.totem,
    trades: [
      (_wood, 5, _resin, 2),
      (_berry, 6, _shell, 2),
      (_fiber, 6, _rope, 2),
    ],
    teachings: ['pieza_portico_rojo', 'receta_arroz_de_bayas'],
  ),
  Culture(
    id: CultureId.norse,
    starts: ['skar', 'thor', 'hal', 'sig', 'rag', 'ulf', 'bjor', 'eir'],
    middles: ['n', 'gr', 'a', 'ul'],
    ends: ['heim', 'vik', 'dal', 'rik', 'gard', 'stad', 'run', 'fjell'],
    wall: 0x7a5a3a,
    roof: 0x5a6a3a,
    trim: 0x3a2a1a,
    cloth: [0x6a7a8a, 0x8a4a2a, 0xd0c8b0, 0x3a4a5a],
    roofStyle: RoofStyle.gable,
    plaza: PlazaPiece.menhir,
    trades: [
      (_wood, 8, _rope, 3),
      (_flint, 3, _scale, 2),
      (_stone, 6, _crystal, 1),
    ],
    teachings: ['pieza_casa_larga', 'receta_caldo_de_pescado'],
  ),
  Culture(
    id: CultureId.celtic,
    starts: ['bru', 'gle', 'mor', 'aer', 'cai', 'fen', 'dun', 'tal'],
    middles: ['ma', 'an', 'eg', 'ol'],
    ends: ['glen', 'wen', 'dha', 'mor', 'rach', 'lin', 'bryn', 'ach'],
    wall: 0xc8c0a8,
    roof: 0xb8a060,
    trim: 0x4a5a3a,
    cloth: [0x3a6a3a, 0x8a5a2a, 0x5a4a7a, 0xc8b890],
    roofStyle: RoofStyle.cone,
    plaza: PlazaPiece.menhir,
    trades: [
      (_leaf, 10, _berry, 4),
      (_fiber, 5, _rope, 2),
      (_stone, 4, _shell, 2),
    ],
    teachings: ['pieza_casa_redonda', 'receta_guiso_de_hongos'],
  ),
  Culture(
    id: CultureId.greek,
    starts: ['thal', 'ker', 'del', 'ari', 'nik', 'pyr', 'mel', 'theo'],
    middles: ['as', 'o', 'i', 'an'],
    ends: ['sos', 'ia', 'ene', 'os', 'ope', 'ikos', 'ion', 'ara'],
    wall: 0xf4f0e8,
    roof: 0xc86a40,
    trim: 0x3a6aa8,
    cloth: [0xf0ece0, 0x3a6aa8, 0xc86a40, 0x8a8a5a],
    roofStyle: RoofStyle.flat,
    plaza: PlazaPiece.fountain,
    trades: [
      (_berry, 6, _shell, 2),
      (_stone, 5, _crystal, 1),
      (_wood, 5, _rope, 2),
    ],
    teachings: ['pieza_columna', 'receta_aceitunas_de_bayas'],
  ),
  Culture(
    id: CultureId.egypt,
    starts: ['kem', 'ne', 'ra', 'sut', 'ta', 'hor', 'mer', 'akh'],
    middles: ['et', 'a', 'en', 'u'],
    ends: ['eth', 'ra', 'mose', 'ten', 'hep', 'ka', 'nefer', 'tari'],
    wall: 0xe0c898,
    roof: 0xd8bc88,
    trim: 0x2a6a8a,
    cloth: [0xf0e8d0, 0x2a6a8a, 0xc89a30, 0x8a3a2a],
    roofStyle: RoofStyle.flat,
    plaza: PlazaPiece.obelisk,
    trades: [
      (_stone, 6, _crystal, 2),
      (_fiber, 6, _rope, 2),
      (_resin, 3, _scale, 2),
    ],
    teachings: ['pieza_obelisco', 'receta_pan_de_semillas'],
  ),
  Culture(
    id: CultureId.persia,
    starts: ['zar', 'dar', 'shir', 'par', 'nav', 'kav', 'ros', 'mah'],
    middles: ['a', 'an', 'i', 'ar'],
    ends: ['vand', 'zad', 'iya', 'dokht', 'ran', 'ush', 'esh', 'naz'],
    wall: 0xe8d8b8,
    roof: 0x3a8a9a,
    trim: 0xc8a040,
    cloth: [0x3a8a9a, 0xa83a5a, 0xe0c060, 0x4a4a8a],
    roofStyle: RoofStyle.dome,
    plaza: PlazaPiece.fountain,
    trades: [
      (_berry, 6, _feather, 2),
      (_stone, 5, _crystal, 1),
      (_fiber, 6, _rope, 3),
    ],
    teachings: ['pieza_cupula', 'receta_jardin_de_bayas'],
  ),
  Culture(
    id: CultureId.india,
    starts: ['var', 'dev', 'ran', 'sha', 'ind', 'kam', 'pad', 'vi'],
    middles: ['u', 'a', 'an', 'i'],
    ends: ['nesh', 'ra', 'ani', 'pur', 'esh', 'mala', 'ita', 'deva'],
    wall: 0xe8c8a0,
    roof: 0xa84a3a,
    trim: 0xd8a030,
    cloth: [0xd8a030, 0xa83a6a, 0x3a8a6a, 0xe86a30],
    roofStyle: RoofStyle.dome,
    plaza: PlazaPiece.fountain,
    trades: [
      (_leaf, 8, _berry, 4),
      (_wood, 5, _feather, 2),
      (_stone, 5, _crystal, 1),
    ],
    teachings: ['pieza_arco_tallado', 'receta_curry_de_bayas'],
  ),
  Culture(
    id: CultureId.mesoamerica,
    starts: ['itz', 'xo', 'tla', 'que', 'ix', 'cha', 'toh', 'yax'],
    middles: ['al', 'a', 'ch', 'tl'],
    ends: ['lan', 'tl', 'kin', 'coatl', 'ek', 'mal', 'chi', 'uk'],
    wall: 0xd8c8a0,
    roof: 0x5a7a3a,
    trim: 0x2a8a7a,
    cloth: [0x2a8a7a, 0xd84a2a, 0xe8c040, 0xf0e8d8],
    roofStyle: RoofStyle.flat,
    plaza: PlazaPiece.totem,
    trades: [
      (_berry, 5, _feather, 2),
      (_stone, 6, _crystal, 2),
      (_leaf, 8, _fiber, 4),
    ],
    teachings: ['pieza_escalon_de_piedra', 'receta_tortilla_de_semillas'],
  ),
  Culture(
    id: CultureId.andes,
    starts: ['wan', 'ka', 'inti', 'qo', 'pa', 'su', 'ya', 'mach'],
    middles: ['a', 'ri', 'ch', 'ma'],
    ends: ['kara', 'pa', 'chu', 'yaq', 'nay', 'wasi', 'cha', 'ta'],
    wall: 0x9a8a78,
    roof: 0xc8b070,
    trim: 0xc83a3a,
    cloth: [0xc83a3a, 0xe8a030, 0x3a5a9a, 0x2a7a5a],
    roofStyle: RoofStyle.cone,
    plaza: PlazaPiece.well,
    trades: [
      (_stone, 5, _crystal, 1),
      (_fiber, 5, _rope, 2),
      (_berry, 6, _scale, 2),
    ],
    teachings: ['pieza_muro_encajado', 'receta_papas_al_rescoldo'],
  ),
  Culture(
    id: CultureId.westAfrica,
    starts: ['mal', 'ko', 'ba', 'sun', 'ade', 'fa', 'ny', 'oba'],
    middles: ['in', 'a', 'om', 'e'],
    ends: ['de', 'ra', 'ko', 'ba', 'ni', 'ye', 'tou', 'mba'],
    wall: 0xc89a68,
    roof: 0x8a6a3a,
    trim: 0xe8d8b0,
    cloth: [0xe86a2a, 0x2a6a3a, 0xe8c040, 0x3a3a8a],
    roofStyle: RoofStyle.cone,
    plaza: PlazaPiece.totem,
    trades: [
      (_wood, 6, _rope, 2),
      (_leaf, 8, _berry, 4),
      (_resin, 3, _scale, 2),
    ],
    teachings: ['pieza_muro_de_barro', 'receta_guiso_de_mani'],
  ),
  Culture(
    id: CultureId.polynesia,
    starts: ['moa', 'ta', 'ke', 'hiti', 'ma', 'rua', 'nui', 'awa'],
    middles: ['na', 'i', 'ka', 'o'],
    ends: ['iti', 'roa', 'lani', 'moe', 'hau', 'tai', 'ana', 'nui'],
    wall: 0xc8a878,
    roof: 0xb89a58,
    trim: 0x2a6a7a,
    cloth: [0xe8e0c8, 0x2a8aa8, 0xd8603a, 0x4a8a3a],
    roofStyle: RoofStyle.stilts,
    plaza: PlazaPiece.totem,
    trades: [
      (_fiber, 6, _shell, 3),
      (_wood, 5, _scale, 2),
      (_berry, 6, _feather, 2),
    ],
    teachings: ['pieza_palafito', 'receta_pescado_en_hoja'],
  ),
];
