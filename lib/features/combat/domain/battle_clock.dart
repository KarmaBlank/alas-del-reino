import 'phase_battle.dart';

/// El reloj del anfitrión (`combate.md` §4.2, el `session_engine` de
/// Ecos): pausa de planificación, tiempo de turno, esperas de animación,
/// cola por orden de llegada y la marca de 1 s de las técnicas al
/// jugador. Dart puro: avanza con [step].
class BattleClock {
  BattleClock(this.battle);

  final PhaseBattle battle;

  static const turnLimit = 30.0, planPause = 2.0;
  static const actionWait = 0.8, markTime = 1.0;

  /// Cuánto espera el resultado de una marca de otro jugador (red).
  static const reportGrace = 0.6;

  /// Reloj del turno (arranca en −[planPause] al abrir la fase).
  double turnTime = 0;

  /// Espera de animación en curso.
  double wait = 0;

  /// Comandos por orden de llegada.
  final List<(String, BattleCommand)> _queue = [];

  /// La amenaza en curso y cuánto falta para el golpe.
  Threat? threat;
  double threatLeft = 0;
  bool? _report;

  /// Cambió algo que la sala debe saber (el anfitrión manda el estado).
  bool dirty = true;

  bool _wasPlayerPhase = false;

  /// Un comando llega (de cualquier jugador). Se ejecuta al terminar la
  /// animación en curso, por orden de llegada.
  void submit(String player, BattleCommand cmd) => _queue.add((player, cmd));

  /// La PC del jugador dice si la marca le pegó (o si esquivó).
  void report(String player, {required bool hit}) {
    final t = threat;
    if (t == null || t.player != player) return;
    _report = hit;
  }

  /// Segundos que le quedan al turno (para el HUD).
  double get turnLeft => (turnLimit - turnTime).clamp(0, turnLimit);

  /// Avanza [dt] segundos.
  void step(double dt) {
    final b = battle;
    if (b.result != null) return;
    // Al abrir la fase de jugadores: pausa de planificación.
    if (b.playerPhase && !_wasPlayerPhase) {
      turnTime = -planPause;
      dirty = true;
    }
    _wasPlayerPhase = b.playerPhase;

    final t = threat;
    if (t != null) {
      threatLeft -= dt;
      if (threatLeft > 0) return;
      if (_report == null && threatLeft > -reportGrace) return;
      b.resolveThreat(t, hit: _report ?? false);
      threat = null;
      _report = null;
      wait = actionWait;
      dirty = true;
      return;
    }
    if (wait > 0) {
      wait -= dt;
      if (wait > 0) {
        if (b.playerPhase) turnTime += dt;
        return;
      }
    }
    if (b.playerPhase) {
      while (_queue.isNotEmpty) {
        final (p, cmd) = _queue.removeAt(0);
        if (b.command(p, cmd)) {
          turnTime = 0;
          wait = actionWait;
          dirty = true;
          _wasPlayerPhase = b.playerPhase;
          return;
        }
      }
      turnTime += dt;
      if (turnTime >= turnLimit) {
        b.timeout();
        wait = actionWait;
        dirty = true;
      }
      _wasPlayerPhase = b.playerPhase;
      return;
    }
    // Fase enemiga: lo que llegue de los jugadores se descarta (no es su
    // turno), como en Ecos.
    _queue.clear();
    final th = b.nextEnemy();
    dirty = true;
    if (th != null) {
      threat = th;
      threatLeft = markTime;
      _report = null;
      return;
    }
    if (!b.playerPhase) wait = actionWait;
  }
}
