import 'dart:math' as math;

import 'folk.dart';

/// La historia de una raza, escrita por la semilla (`aldeas_y_liga.md`
/// §14.3, `mundo_vivo.md` §18.0). Cuatro capítulos: fundación, su época,
/// caída (o cómo viven hoy) y legado.
class FolkChronicle {
  const FolkChronicle({
    required this.folk,
    required this.city,
    required this.founder,
    required this.last,
    required this.founded,
    required this.chapters,
    this.fell,
  });

  final Folk folk;

  /// Su ciudad más vieja (la ciudad muerta, si se extinguió).
  final String city;

  /// Quién la fundó y quién estuvo al final (o guía hoy).
  final String founder, last;

  /// Hace cuántos años se fundó y, si se extinguió, hace cuántos cayó.
  final int founded;
  final int? fell;

  /// Fundación, su época, caída u hoy, y legado.
  final List<String> chapters;

  /// Lo que dice cada una de las tres estelas de una ruina.
  String stele(int k) => chapters[k.clamp(0, chapters.length - 1)];

  static const _falls = [
    'una plaga que secó sus huertos y sus pozos',
    'el despertar de un colosal que cruzó sus valles',
    'el mar, que subió y tapó sus puertos',
    'un invierno que duró cien años',
    'una llamada del cielo: se fueron en sus aves y nunca volvieron',
  ];
  static const _places = {
    FolkHome.plains: 'junto a un río ancho',
    FolkHome.mountains: 'dentro de la montaña',
    FolkHome.forest: 'en las copas del bosque viejo',
    FolkHome.coast: 'sobre los arrecifes',
    FolkHome.peaks: 'en la cumbre más alta',
  };
  static const _keep = [
    ('canciones', 'cantan'),
    ('recetas', 'cocinan'),
    ('juegos', 'juegan'),
    ('cuentos', 'cuentan'),
  ];

  /// La crónica de [folk] en el mundo [seed]. [roster] da los vecinos
  /// (para guerras y legados); [creature] es lo que domaban.
  static FolkChronicle of(
    Folk folk,
    FolkRoster roster,
    int seed, {
    required String creature,
  }) {
    final rng = math.Random(seed * 6421 + folk.id * 331 + 5);
    final city = folk.nameWith(rng, long: true);
    final founder = folk.nameWith(rng);
    final last = folk.nameWith(rng);
    final founded = 300 + rng.nextInt(600);
    final others = [
      for (final f in roster.all)
        if (f.id != folk.id && f.alive) f,
    ];
    final rival = others[rng.nextInt(others.length)];
    final heir = others[rng.nextInt(others.length)];
    final place = _places[folk.home]!;
    final chapters = <String>[
      'Hace $founded años, los ${folk.name} alzaron $city $place. '
          'Su primera guía fue $founder.',
      'Eran ${folk.trait}. Su criatura de siempre: $creature. '
          'Dicen que ${folk.custom}.',
    ];
    int? fell;
    if (folk.fate == FolkFate.extinct) {
      fell = 40 + rng.nextInt(math.max(1, founded - 80));
      final cause = rng.nextDouble() < 0.25
          ? 'la guerra con los ${rival.name}'
          : _falls[rng.nextInt(_falls.length)];
      chapters.add(
        'Hace $fell años llegó $cause. $last selló las puertas de $city '
        'y nadie volvió a abrirlas.',
      );
    } else if (folk.fate == FolkFate.rare) {
      chapters.add(
        'Hoy quedan pocos. Viven en caseríos escondidos y $last cuida '
        'que no se pierda su lengua.',
      );
    } else {
      chapters.add(
        'Hoy siguen vivos y sus pueblos crecen. $last guarda la memoria de '
        '$city.',
      );
    }
    final keep = _keep[rng.nextInt(_keep.length)];
    chapters.add(
      'Sus ${keep.$1} todavía se ${keep.$2} entre los ${heir.name}, '
      'aunque ya nadie recuerda de dónde vienen.',
    );
    return FolkChronicle(
      folk: folk,
      city: city,
      founder: founder,
      last: last,
      founded: founded,
      fell: fell,
      chapters: chapters,
    );
  }
}
