import 'package:vector_math/vector_math.dart';

/// Quién pelea del otro lado (`aldeas_y_liga.md` §8).
enum DuelKind {
  trainer,
  master,
  council,
  champion,
  guardian,

  /// El guardián de la arena de una aldea (`carreras_tierra_agua.md` §6).
  arena,
}

/// Una criatura del equipo rival: número del Códice, nivel y semilla del
/// individuo (para su cuerpo y sus colores).
class DuelCreature {
  const DuelCreature(this.species, this.level, this.seed);
  final int species;
  final int level;
  final int seed;

  Map<String, Object?> toJson() => {'s': species, 'l': level, 'k': seed};

  @override
  String toString() => '#$species Nv $level';
}

/// Lo que se le pide al combate (fase 6): abrir una zona en [center] con
/// radio [zoneRadius] y pelear contra [team] con la regla «Por fases».
class DuelRequest {
  const DuelRequest({
    required this.id,
    required this.kind,
    required this.title,
    required this.center,
    required this.zoneRadius,
    required this.team,
    this.coop = true,
  });

  /// Estable (para el estado y el coop): «maestro:3», «entrenador:12:1».
  final String id;
  final DuelKind kind;

  /// Lo que se muestra: «Maestra Shiraki (agua)».
  final String title;
  final Vector3 center;
  final double zoneRadius;
  final List<DuelCreature> team;

  /// Si otros jugadores pueden entrar (los maestros y guardianes, sí).
  final bool coop;
}

/// Cómo terminó: si ganamos y quiénes estaban dentro (en coop, la
/// insignia es para todos ellos).
class DuelOutcome {
  const DuelOutcome({required this.won, this.playersInside = const {}});
  final bool won;
  final Set<String> playersInside;
}

/// El enganche con el combate. Lo implementa la fase 6 (`combate.md`);
/// hasta entonces se usa [PendingDuelHost].
abstract interface class DuelHost {
  /// Hay una pelea en curso (no se aceptan otras).
  bool get busy;

  /// Abre la pelea; [onEnd] se llama una vez al terminar.
  void requestDuel(DuelRequest request, void Function(DuelOutcome) onEnd);
}

/// Mientras no hay combate: no pelea, solo avisa (y no da premios).
class PendingDuelHost implements DuelHost {
  PendingDuelHost(this.notice);

  /// Muestra el aviso en el HUD.
  final void Function(String line) notice;

  @override
  bool get busy => false;

  @override
  void requestDuel(DuelRequest request, void Function(DuelOutcome) onEnd) {
    notice('${request.title}: los duelos llegan con el combate (fase 6)');
  }
}
