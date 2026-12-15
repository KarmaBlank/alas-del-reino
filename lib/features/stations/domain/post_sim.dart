import 'dart:math' as math;

import '../../building/domain/build_state.dart';
import '../../inventory/domain/recipes.dart';
import 'station_authority.dart';
import 'station_state.dart';

/// Quién atendía un puesto al dormirse la base y quiénes calentaban con
/// su llama.
typedef PostCrew = ({Set<String> workers, Set<String> flames});

/// La base dormida (`progresion_y_automatizacion.md` §4.4): lejos de su
/// dueño nadie la ve, pero se sigue trabajando **por tasas**. Al volver se
/// cuenta el tiempo que pasó con las mismas ayudantes que atendían cada
/// puesto al dormirse, saltando de un hecho al siguiente (una unidad que
/// termina, una vuelta de acarreo, la llama que junta calor) en vez de
/// segundo a segundo. Dart puro: lo corre el anfitrión y reparte los
/// cambios como siempre.
abstract final class PostSim {
  /// Lo más que se cuenta de una vez (s de mundo).
  static const maxSeconds = 2 * 3600.0;

  /// Tope de pasos (por si algo no avanza).
  static const maxSteps = 20000;

  /// El paso más corto (s): los hechos del mismo instante van juntos.
  static const minStep = 0.05;

  /// Quién atiende cada puesto de [base] ahora (solo ayudantes) y
  /// cuáles calientan con su llama: lo que se guarda al dormirse.
  static Map<int, PostCrew> crewOf(
    StationState state,
    BuildState build,
    int base,
  ) => {
    for (final q in state.queues.values)
      if (build.pieces[q.id]?.base == base)
        if (q.workers.where(StationRules.isHelper).toSet() case final w
            when w.isNotEmpty)
          q.id: (workers: w, flames: q.flames.intersection(w)),
  };

  /// Lo que hizo la base en una cuenta (para el aviso): de [changes], lo
  /// que salió de los puestos y lo que se acarreó.
  static ({Map<String, int> made, int hauled}) summary(
    Iterable<Map<String, Object?>> changes,
  ) {
    final made = <String, int>{};
    var hauled = 0;
    for (final c in changes) {
      if (c['k'] == 'est_hecho' && c['item'] is String) {
        final id = c['item'] as String;
        made[id] = (made[id] ?? 0) + ((c['n'] as num?)?.toInt() ?? 0);
      } else if (c['k'] == 'est_acarreo' && c['o'] is Map) {
        for (final v in (c['o'] as Map).values) {
          hauled += (v as num).toInt();
        }
      }
    }
    return (made: made, hauled: hauled);
  }

  /// Cuenta [seconds] de la base [base] (las ayudantes ya atienden: lo
  /// pidió quien llama). [apply] aplica y reparte cada cambio. Devuelve
  /// los segundos contados.
  static double catchUp(
    StationAuthority host,
    int base,
    double seconds, {
    required void Function(Map<String, Object?> change) apply,
  }) {
    var left = math.min(seconds, maxSeconds);
    var steps = 0;
    // Lo que empieza ya (unidades, el hacha) antes de contar.
    for (final c in host.tick(0, base: base)) {
      apply(c);
    }
    while (left > 1e-9 && steps++ < maxSteps) {
      final next = _nextEvent(host, base);
      if (next == null) {
        // Nada corre: quizá algo empieza ahora (otra unidad, el hacha).
        final now = host.tick(0, base: base);
        if (now.isEmpty) break;
        now.forEach(apply);
        continue;
      }
      final dt = math.min(left, math.max(minStep, next));
      for (final c in host.tick(dt, base: base)) {
        apply(c);
      }
      left -= dt;
    }
    if (steps >= maxSteps) left = 0;
    return math.min(seconds, maxSeconds) - left;
  }

  /// Los segundos hasta el próximo hecho en [base] (null: nada se mueve).
  static double? _nextEvent(StationAuthority host, int base) {
    double? best;
    void take(double t) {
      if (t.isFinite && t >= 0) best = best == null ? t : math.min(best!, t);
    }

    final state = host.state;
    for (final id in host.queuesOf(base)) {
      final q = state.queues[id]!;
      final speed = q.speed;
      if (q.unit case final u?) {
        if (speed > 0) take(u.left / speed);
        continue;
      }
      if (PostRules.haulTarget(host.build, id) != null) {
        if (speed > 0 && q.workers.isNotEmpty) take(host.haulLeft(id) / speed);
        continue;
      }
      // Un horno que espera calor de la llama.
      if (q.flames.isNotEmpty && q.heat < 1) {
        final kind = StationState.stationOf(host.build, id);
        if (kind == Station.kiln) {
          take((1 - q.heat) / (PostRules.flameHeat * q.flames.length));
        }
      }
    }
    return best;
  }
}
