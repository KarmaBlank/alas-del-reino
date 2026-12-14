import 'dart:math' as math;

import 'package:vector_math/vector_math.dart';

import '../../villages/domain/culture.dart';
import 'creature_family.dart';
import 'creature_genome.dart' show mixSeed;
import 'spawn_table.dart';

/// El nombre del planeta (`codice_v2.md` §4): dos o tres sílabas
/// inventadas que salen de la semilla, siempre las mismas.
abstract final class PlanetNames {
  static const _start = [
    'Al', 'Bre', 'Ca', 'Del', 'E', 'Fa', 'Gal', 'Il', //
    'Lu', 'Mi', 'Nor', 'O', 'Pe', 'Ri', 'Sa', 'Tue', 'Va', 'Ye',
  ];
  static const _middle = [
    'bo',
    'ra',
    'le',
    'mi',
    'na',
    'ro',
    'si',
    'ta',
    'vi',
    'lo',
    'de',
    'ne',
  ];
  static const _end = [
    'ra',
    'nia',
    'mar',
    'dor',
    'lis',
    'ven',
    'ria',
    'tal',
    'lun',
    'sa',
    'nel',
    'via',
  ];

  static String of(int seed) {
    final r = math.Random(mixSeed(seed, 0x9a3e, 0x17));
    final a = _start[r.nextInt(_start.length)];
    final mid = r.nextInt(3) == 0 ? _middle[r.nextInt(_middle.length)] : '';
    final b = _end[r.nextInt(_end.length)];
    return '$a$mid$b';
  }
}

/// Qué especies pueden vivir en este planeta (`codice_v2.md` §4): se
/// muestrea la esfera poco a poco ([step], fuera del cuadro) mirando qué
/// hábitats y continentes hay; con eso, `SpawnTable.candidates` dice las
/// especies, más sus etapas (cría y adulta) y las aves de esos hábitats.
class PlanetSurvey {
  PlanetSurvey({this.samples = 1024});

  final int samples;
  int _done = 0;
  final Set<(Habitat, CultureId?)> _pairs = {};
  Set<int>? _possible;

  bool get finished => _done >= samples;
  double get progress => _done / samples;

  /// Mira [count] puntos más. Devuelve si terminó.
  bool step(
    int count, {
    required Habitat? Function(Vector3 p) habitatAt,
    required CultureId? Function(Vector3 p) cultureAt,
  }) {
    final end = math.min(samples, _done + count);
    for (; _done < end; _done++) {
      final p = fibonacci(_done, samples);
      final h = habitatAt(p);
      if (h != null) _pairs.add((h, cultureAt(p)));
    }
    if (finished) _possible ??= _species();
    return finished;
  }

  /// Los puntos repartidos parejo en la esfera unidad (espiral de
  /// Fibonacci).
  static Vector3 fibonacci(int i, int n) {
    final y = 1 - 2 * (i + 0.5) / n;
    final r = math.sqrt(math.max(0, 1 - y * y));
    final a = i * math.pi * (3 - math.sqrt(5));
    return Vector3(math.cos(a) * r, y, math.sin(a) * r);
  }

  /// Los números de las especies posibles (null hasta terminar).
  Set<int>? get possible => _possible;

  Set<int> _species() {
    final out = <int>{};
    final habitats = {for (final (h, _) in _pairs) h};
    for (final (h, c) in _pairs) {
      for (final phase in DayPhase.values) {
        for (final (s, w) in SpawnTable.candidates(h, phase, c)) {
          if (w > 0) out.add(s.number);
        }
      }
    }
    // Las aves no salen de la tabla: cuentan si hay su hábitat.
    for (final s in codexSpecies) {
      if (s.implemented &&
          s.plan == BodyPlan.bird &&
          s.habitats.any(habitats.contains)) {
        out.add(s.number);
      }
    }
    // Sus etapas: la adulta de una cría y la cría de una adulta.
    var grew = true;
    while (grew) {
      grew = false;
      for (final s in codexSpecies) {
        final a = s.adult;
        if (a == null) continue;
        if (out.contains(s.number) && out.add(a)) grew = true;
        if (out.contains(a) && out.add(s.number)) grew = true;
      }
    }
    return out;
  }
}

/// Lo que muestra la página «Diario» del libro (`codice_v2.md` §4).
typedef PlanetDiaryData = ({
  int seed,
  String name,
  Set<int>? possible,
  double surveyProgress,
  int exploredCells,
  int totalCells,
  int shrinesAwake,
  int villagesVisited,
  int villagesTotal,
  int legendsSeen,
  int legendsDefeated,
  int legendsTotal,

  /// Con el hito de los legendarios: «Nombre · al noreste (~3200 u)».
  List<String> legendHomes,
});
