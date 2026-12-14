import 'dart:math' as math;

import 'package:vector_math/vector_math.dart';

import '../../villages/domain/culture.dart';
import 'codex.dart';
import 'codex_research.dart';
import 'creature_family.dart';
import 'spawn_table.dart';

/// De qué habla una pista (`codice_v2.md` §3).
enum HintKind { species, task, place, legend }

/// Una pista suave del Códice: una línea y, si la hay, dónde.
class CodexHint {
  const CodexHint(this.kind, this.text, [this.at]);
  final HintKind kind;
  final String text;

  /// El punto al que apunta (para la marca del minimapa) o null.
  final Vector3? at;

  @override
  bool operator ==(Object other) =>
      other is CodexHint && other.kind == kind && other.text == text;

  @override
  int get hashCode => Object.hash(kind, text);
}

/// Un lugar que se puede sugerir: santuario dormido, aldea sin visitar o
/// la morada de un legendario.
typedef HintPlace = ({String text, Vector3 at});

/// Las pistas cercanas (`codice_v2.md` §3). Lógica pura y determinista:
/// sale de la posición, el mundo (hábitat y continente en un punto) y lo
/// hecho en el Códice.
abstract final class CodexHints {
  static const max = 3;

  /// Distancias a las que se busca una especie sin ver (u) y rumbos.
  static const rings = [400.0, 900.0, 1500.0];
  static const bearings = 8;

  static const _bearingNames = [
    'al norte',
    'al noreste',
    'al este',
    'al sureste',
    'al sur',
    'al suroeste',
    'al oeste',
    'al noroeste',
  ];

  /// Un punto a [distance] u de [me] por la superficie, hacia el rumbo
  /// [bearing] (0 norte, en octavos de vuelta, el norte es +Y).
  static Vector3 toward(Vector3 me, double distance, int bearing) {
    final r = me.length;
    final up = me / r;
    var north = Vector3(0, 1, 0) - up * up.y;
    if (north.length2 < 1e-8) north = Vector3(0, 0, 1) - up * up.z;
    north.normalize();
    final east = north.cross(up)..normalize();
    final b = bearing * math.pi / 4;
    final a = distance / r;
    final dir =
        up * math.cos(a) +
        (north * math.cos(b) + east * math.sin(b)) * math.sin(a);
    return dir.normalized() * r;
  }

  /// En palabras: «al este» (de [from] hacia [to]).
  static String bearingName(Vector3 from, Vector3 to) {
    final up = from.normalized();
    var north = Vector3(0, 1, 0) - up * up.y;
    if (north.length2 < 1e-8) north = Vector3(0, 0, 1) - up * up.z;
    north.normalize();
    final east = north.cross(up)..normalize();
    final d = to - from;
    final ang = math.atan2(d.dot(east), d.dot(north));
    final i = ((ang / (math.pi / 4)).round() % 8 + 8) % 8;
    return _bearingNames[i];
  }

  /// «~900 u» redondeado a la centena (a la decena si es poco).
  static String distanceLabel(double d) =>
      d < 100 ? '~${(d / 10).round() * 10} u' : '~${(d / 100).round() * 100} u';

  /// La especie sin ver más cercana: el primer anillo y rumbo donde el
  /// hábitat y el continente dan alguna que no viste.
  static CodexHint? unseenSpecies({
    required Vector3 me,
    required Codex codex,
    required Habitat? Function(Vector3 p) habitatAt,
    required CultureId? Function(Vector3 p) cultureAt,
  }) {
    for (final d in rings) {
      for (var b = 0; b < bearings; b++) {
        final p = toward(me, d, b);
        final h = habitatAt(p);
        if (h == null) continue;
        final c = cultureAt(p);
        var night = true;
        var any = false;
        for (final phase in DayPhase.values) {
          for (final (s, w) in SpawnTable.candidates(h, phase, c)) {
            if (w <= 0 || codex.levelOf(s.number) != CodexLevel.unknown) {
              continue;
            }
            any = true;
            if (phase != DayPhase.night) night = false;
          }
        }
        if (!any) continue;
        return CodexHint(
          HintKind.species,
          'Una especie sin ver vive en ${Codex.habitatLabel(h)}, '
          '${_bearingNames[b]} (${distanceLabel(d)})'
          '${night ? ' · sale de noche' : ''}',
          p,
        );
      }
    }
    return null;
  }

  /// Lo fácil primero (§3): con las tuyas, darle su favorita, montarla y
  /// pelear con ella; con las que viste, verla, darle de comer y
  /// vincularla.
  static const _mineOrder = [
    CodexTask.favorite,
    CodexTask.ride,
    CodexTask.fight,
    CodexTask.sight,
  ];
  static const _seenOrder = [
    CodexTask.sight,
    CodexTask.favorite,
    CodexTask.bond,
  ];

  /// Hasta [count] tareas pendientes: de [mine] (las del grupo) primero
  /// y luego de las vistas, la que viste más cerca de [me] primero.
  static List<CodexHint> pendingTasks({
    required Vector3 me,
    required Codex codex,
    required Iterable<int> mine,
    int count = 1,
  }) {
    final out = <CodexHint>[];
    final used = <int>{};
    void add(SpeciesDef s, List<CodexTask> order) {
      if (out.length >= count || !used.add(s.number)) return;
      final ts = CodexResearch.tasksOf(s);
      final e = codex.entry(s.number);
      for (final t in order) {
        if (!ts.contains(t) || e.done(t)) continue;
        final at = e.firstSeenAt;
        out.add(
          CodexHint(
            HintKind.task,
            '${s.name}: ${CodexResearch.label(s, t).toLowerCase()}',
            t == CodexTask.sight && at != null && at.length == 3
                ? Vector3(at[0], at[1], at[2])
                : null,
          ),
        );
        return;
      }
    }

    for (final n in mine) {
      final s = speciesByNumber(n);
      if (s != null) add(s, _mineOrder);
    }
    if (out.length >= count) return out;
    final seen = <(double, SpeciesDef)>[];
    for (final s in codexSpecies) {
      if (codex.levelOf(s.number) == CodexLevel.unknown) continue;
      if (codex.studied(s.number) || used.contains(s.number)) continue;
      final at = codex.entry(s.number).firstSeenAt;
      final d = at == null || at.length != 3
          ? double.infinity
          : Vector3(at[0], at[1], at[2]).distanceTo(me);
      seen.add((d, s));
    }
    seen.sort((a, b) {
      final c = a.$1.compareTo(b.$1);
      return c != 0 ? c : a.$2.number.compareTo(b.$2.number);
    });
    for (final (_, s) in seen) {
      add(s, _seenOrder);
      if (out.length >= count) break;
    }
    return out;
  }

  /// El lugar más cercano de [places] (null si no hay).
  static CodexHint? nearestPlace(
    Vector3 me,
    List<HintPlace> places,
    HintKind kind,
  ) {
    HintPlace? best;
    var bd = double.infinity;
    for (final p in places) {
      final d = p.at.distanceTo(me);
      if (d < bd) {
        bd = d;
        best = p;
      }
    }
    if (best == null) return null;
    return CodexHint(
      kind,
      '${best.text} ${bearingName(me, best.at)} (${distanceLabel(bd)})',
      best.at,
    );
  }

  /// Las 3 pistas (§3): una especie sin ver, una tarea, y el legendario
  /// (con su hito) o un lugar; si falta alguna, se completa con otra
  /// tarea o el lugar. Nunca dos iguales.
  static List<CodexHint> pick({
    required Vector3 me,
    required Codex codex,
    required Iterable<int> mine,
    required Habitat? Function(Vector3 p) habitatAt,
    required CultureId? Function(Vector3 p) cultureAt,
    List<HintPlace> places = const [],
    List<HintPlace> legends = const [],
  }) {
    final species = unseenSpecies(
      me: me,
      codex: codex,
      habitatAt: habitatAt,
      cultureAt: cultureAt,
    );
    final tasks = pendingTasks(me: me, codex: codex, mine: mine, count: 3);
    final legend = codex.hasReward(ResearchReward.legendHint)
        ? nearestPlace(me, legends, HintKind.legend)
        : null;
    final place = nearestPlace(me, places, HintKind.place);
    final order = [
      species,
      if (tasks.isNotEmpty) tasks.first,
      legend ?? place,
      if (legend != null) place,
      ...tasks.skip(1),
    ];
    final out = <CodexHint>[];
    for (final h in order) {
      if (h != null && !out.contains(h)) out.add(h);
      if (out.length == max) break;
    }
    return out;
  }
}
