import 'dart:math' as math;

/// La fonotáctica de una cultura (`fauna_por_planeta.md` §6): qué
/// sílabas suenan en una región de un planeta. Sale de la semilla, así
/// cada planeta (y cada región) tiene su propio «idioma» de nombres.
/// Dart puro y determinista.
class Phonotactics {
  Phonotactics._(
    this.onsets,
    this.vowels,
    this.codas,
    this.minSyllables,
    this.maxSyllables,
    this.codaChance,
    this.endings,
  );

  final List<String> onsets, vowels, codas, endings;
  final int minSyllables, maxSyllables;
  final double codaChance;

  // Todo lo que se puede elegir, legible en español.
  static const _allOnsets = [
    'b', 'c', 'd', 'f', 'g', 'h', 'j', 'k', 'l', 'm', 'n', 'p', 'r', 's', //
    't', 'v', 'z', 'ch', 'll', 'ñ', 'y', 'w', 'x', //
    'br', 'dr', 'gr', 'kr', 'tr', 'pl', 'gl', 'fl', 'th', 'sh', 'ts', 'qu',
  ];
  static const _allVowels = [
    'a',
    'e',
    'i',
    'o',
    'u',
    'ai',
    'au',
    'ei',
    'ia',
    'io',
    'ua',
    'ue',
    'oa',
  ];
  static const _allCodas = ['n', 'l', 'r', 's', 'm', 'x', 'k', 'th'];
  static const _allEndings = [
    '', '', '', 'a', 'o', 'i', 'n', 'r', 'l', 's', //
  ];

  /// La de la región [region] del planeta [planetSeed].
  factory Phonotactics.of(int planetSeed, int region) {
    final r = math.Random(_mix(planetSeed, 0x5a11ab + region * 7919));
    List<String> pick(List<String> from, int n) =>
        ([...from]..shuffle(r)).take(n).toList();
    final onsets = pick(_allOnsets, 7 + r.nextInt(6));
    // Siempre alguna vocal simple, para que se pueda leer.
    final vowels = {
      ...pick(const ['a', 'e', 'i', 'o', 'u'], 2 + r.nextInt(2)),
      ...pick(_allVowels, 1 + r.nextInt(3)),
    }.toList();
    final codas = pick(_allCodas, r.nextInt(4));
    final min = 2;
    final max = 2 + r.nextInt(2);
    return Phonotactics._(
      onsets,
      vowels,
      codas,
      min,
      max,
      codas.isEmpty ? 0 : 0.15 + 0.35 * r.nextDouble(),
      pick(_allEndings, 3),
    );
  }

  /// Un nombre nuevo con [r]. Nunca el de un animal real.
  String name(math.Random r) {
    for (var tries = 0; tries < 300; tries++) {
      final n = minSyllables + r.nextInt(maxSyllables - minSyllables + 1);
      final b = StringBuffer();
      for (var i = 0; i < n; i++) {
        // A veces la primera sílaba empieza en vocal.
        // Tras una coda, solo un comienzo simple: se lee de corrido.
        final afterCoda =
            b.isNotEmpty && !_isVowel(b.toString().codeUnitAt(b.length - 1));
        if (!(i == 0 && r.nextDouble() < 0.15)) {
          final pool = afterCoda
              ? onsets
                    .where((o) => o.length == 1 && o != 'ñ' && o != 'h')
                    .toList()
              : onsets;
          if (pool.isNotEmpty) b.write(pool[r.nextInt(pool.length)]);
        }
        b.write(vowels[r.nextInt(vowels.length)]);
        if (i < n - 1 && codas.isNotEmpty && r.nextDouble() < codaChance) {
          b.write(codas[r.nextInt(codas.length)]);
        }
      }
      b.write(endings[r.nextInt(endings.length)]);
      var s = _tidy(b.toString());
      // Final legible: sin dos consonantes al cierre.
      if (s.length > 2 &&
          !_isVowel(s.codeUnitAt(s.length - 1)) &&
          !_isVowel(s.codeUnitAt(s.length - 2))) {
        s = s.substring(0, s.length - 1);
      }
      // Ni «hh», «thh», «shh»: la h detrás de consonante no se lee.
      if (RegExp('[^aeiouc]h').hasMatch(s.replaceAll(RegExp('th|sh'), 'T'))) {
        continue;
      }
      if (s.length < 4 || s.length > 10) continue;
      if (!pronounceable(s)) continue;
      if (RealAnimals.matches(s)) continue;
      return '${s[0].toUpperCase()}${s.substring(1)}';
    }
    return 'Sinnombre';
  }

  /// El filtro de pronunciación (`fauna_por_planeta.md` §6): 2 o 3
  /// sílabas, nunca más de 2 consonantes seguidas ni 3 vocales, y a lo más
  /// un par de consonantes juntas (las sílabas cerradas no se siguen).
  static bool pronounceable(String name) {
    final s = name.toLowerCase();
    if (RegExp('[^aeiou]{3,}').hasMatch(s)) return false;
    if (RegExp('[aeiou]{3,}').hasMatch(s)) return false;
    if (RegExp('([aeiou])\\1').hasMatch(s)) return false;
    final syllables = RegExp('[aeiou]+').allMatches(s).length;
    if (syllables < 2 || syllables > 3) return false;
    if (RegExp('[^aeiou]{2}').allMatches(s).length > 1) return false;
    // Diptongo y consonante doble juntos se traban («Theithdei»).
    if (RegExp('[aeiou]{2}[^aeiou]{2}').hasMatch(s)) return false;
    return true;
  }

  static bool _isVowel(int c) => 'aeiou'.codeUnits.contains(c);

  /// Quita las letras triples y las vocales cuádruples.
  static String _tidy(String s) => s
      .replaceAllMapped(RegExp(r'(.)\1\1+'), (m) => '${m[1]}${m[1]}')
      .replaceAllMapped(RegExp('[aeiou]{3,}'), (m) => m[0]!.substring(0, 2));
}

/// Nombres de animales reales: ninguna especie inventada se llama así
/// (`fauna_por_planeta.md` §6).
abstract final class RealAnimals {
  static const words = {
    // Español.
    'perro', 'gato', 'lobo', 'oso', 'zorro', 'ciervo', 'vaca', 'toro',
    'buey', 'cerdo', 'oveja', 'cabra', 'gallina', 'pato', 'ganso',
    'caballo', 'burro', 'mula', 'llama', 'alpaca', 'camello', 'tigre',
    'leon', 'puma', 'jaguar', 'pantera', 'lince', 'mono', 'rata', 'raton',
    'conejo', 'liebre', 'ardilla', 'castor', 'nutria', 'foca', 'morsa',
    'ballena', 'delfin', 'tiburon', 'atun', 'salmon', 'trucha', 'carpa',
    'raya', 'manta', 'pulpo', 'calamar', 'cangrejo', 'rana', 'sapo',
    'tortuga', 'lagarto', 'iguana', 'serpiente', 'boa', 'cobra', 'vibora',
    'piton', 'aguila', 'halcon', 'buho', 'loro', 'cuervo', 'paloma',
    'cisne', 'garza', 'grulla', 'pavo', 'faisan', 'emu', 'kiwi', 'koala',
    'panda', 'canguro', 'tapir', 'hiena', 'chacal', 'bisonte', 'alce',
    'reno', 'yak', 'gacela', 'cebra', 'jirafa', 'topo', 'erizo', 'abeja',
    'avispa', 'hormiga', 'mosca', 'gamo', 'corzo', 'lama', 'vicuna',
    'guanaco', 'coati', 'tejon', 'marta', 'visón', 'vison', 'gorila',
    'orca', 'nandu', 'ibis', 'gnu', 'okapi', 'ocelote', 'yegua', 'potro',
    // Inglés.
    'wolf', 'bear', 'fox', 'deer', 'cow', 'bull', 'pig', 'sheep', 'goat',
    'hen', 'duck', 'horse', 'lion', 'tiger', 'cat', 'dog', 'rat', 'mouse',
    'lynx', 'mole', 'seal', 'eel', 'ray', 'koi', 'moose', 'elk', 'boar',
    'hare', 'otter', 'swan', 'crow', 'owl', 'hawk', 'eagle', 'shark',
    'whale', 'snake', 'frog', 'toad', 'newt', 'crab', 'squid', 'zebra',
  };

  /// [name] es (o contiene, si la palabra es larga) un animal real.
  static bool matches(String name) {
    final n = _plain(name);
    for (final w in words) {
      if (n == w) return true;
      if (w.length >= 4 && n.contains(w)) return true;
    }
    return false;
  }

  static String _plain(String s) => s
      .toLowerCase()
      .replaceAll(RegExp('[áà]'), 'a')
      .replaceAll(RegExp('[éè]'), 'e')
      .replaceAll(RegExp('[íì]'), 'i')
      .replaceAll(RegExp('[óò]'), 'o')
      .replaceAll(RegExp('[úù]'), 'u');
}

/// Mezcla dos enteros en una semilla (32 bits, igual en toda máquina).
int _mix(int a, int b) {
  var h = (a * 0x27d4eb2d) ^ (b * 0x165667b1);
  h = (h ^ (h >> 15)) & 0x7fffffff;
  h = (h * 0x2c1b3c6d) & 0x7fffffff;
  return h ^ (h >> 12);
}

/// Para los otros generadores.
int mixSeed(int a, int b) => _mix(a, b);
