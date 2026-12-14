import 'dart:async';

import 'package:flutter/foundation.dart';
import 'package:vector_math/vector_math.dart' as vm;

import '../domain/codex_hints.dart';
import '../domain/planet_diary.dart';
import 'creature_controller.dart';

/// Las pistas cercanas del Códice (`codice_v2.md` §3): cuando la guía ya
/// terminó, la tarjeta de arriba a la derecha muestra hasta 3 objetivos
/// suaves. Se recalculan cada [every] fuera del cuadro y solo cambia
/// [view] si cambia el texto: nada se rearma por cuadro.
class CodexHintsController {
  CodexHintsController({
    required this.creatures,
    required this.me,
    required this.enabled,
    required this.places,
    required this.legends,
    required this.seed,
  }) {
    _timer = Timer.periodic(const Duration(seconds: 1), (_) => _tick());
  }

  final CreatureController creatures;

  /// Dónde está el jugador (null: todavía no hay planeta).
  final vm.Vector3? Function() me;

  /// Si toca mostrarlas (la guía terminó y no está oculta).
  final bool Function() enabled;

  /// Santuarios dormidos y aldeas sin visitar cerca de un punto.
  final List<HintPlace> Function(vm.Vector3 me) places;

  /// Las moradas de los legendarios sin vencer.
  final List<HintPlace> Function() legends;

  /// La semilla del planeta (null antes de tener uno).
  final int? Function() seed;

  /// Las especies posibles de este planeta (§4), muestreadas de a
  /// [surveyPerTick] puntos por segundo (~1,5 ms) para no trabar nada.
  PlanetSurvey? get survey => _survey;
  PlanetSurvey? _survey;
  int? _surveySeed;
  static const surveyPerTick = 24;

  static const every = 5;

  final ValueNotifier<List<CodexHint>?> view = ValueNotifier(null);

  Timer? _timer;
  int _since = every;
  int _research = -1;

  /// Recalcula ya (F2, o algo cambió).
  void refresh() {
    _since = every;
    _tick();
  }

  void _tick() {
    final p = me();
    final world = creatures.creatureWorld;
    _surveyTick();
    if (!enabled() || p == null || world == null) {
      view.value = null;
      _since = every;
      return;
    }
    // Una tarea recién cumplida se nota enseguida; si no, cada 5 s.
    final r = creatures.research.value;
    if (++_since < every && r == _research) return;
    _since = 0;
    _research = r;
    final got = CodexHints.pick(
      me: p,
      codex: creatures.codex,
      mine: [for (final c in creatures.party.party) c.species.number],
      habitatAt: world.habitatAt,
      cultureAt: world.cultureAt,
      places: places(p),
      legends: legends(),
    );
    final old = view.value;
    if (old != null && listEquals(old, got)) return;
    view.value = got;
  }

  void _surveyTick() {
    final s = seed(), world = creatures.creatureWorld;
    if (s == null || world == null) return;
    if (s != _surveySeed) {
      _surveySeed = s;
      _survey = PlanetSurvey();
    }
    final v = _survey!;
    if (!v.finished) {
      v.step(
        surveyPerTick,
        habitatAt: world.habitatAt,
        cultureAt: world.cultureAt,
      );
    }
  }

  /// Termina el muestreo de una vez (solo `--foto-codice`).
  void finishSurvey() {
    for (var i = 0; i < 100 && !(_survey?.finished ?? true); i++) {
      _surveyTick();
    }
  }

  /// La marca del minimapa (§3): un rombo en la primera pista con lugar.
  List<({int id, String name, vm.Vector3 at})> radarBlips() {
    final v = view.value;
    if (v == null) return const [];
    for (final h in v) {
      final at = h.at;
      if (at != null) return [(id: radarId, name: 'Pista', at: at)];
    }
    return const [];
  }

  /// El rombo del minimapa (el mismo del claro de práctica, que nunca
  /// está a la vez: la guía ya terminó).
  static const radarId = -2;

  void dispose() {
    _timer?.cancel();
    view.dispose();
  }
}
