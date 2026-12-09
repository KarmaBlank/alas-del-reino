/// El registro de la pelea montada en `--prueba` (`prueba_montura.log`,
/// `combate.md` §9.2): cada clic montado y cada golpe que da o recibe la
/// montura, para verlo sin abrir el juego. Dart puro.
abstract final class MountLog {
  static const fileName = 'prueba_montura.log';

  /// «clic t=… básico: a 3 u del ave, 1 al alcance (2,4 u), 1 en la mira
  /// → usado» o el motivo por el que no salió.
  static String click({
    required double t,
    required String move,
    required double nearest,
    required double reach,
    required int inReach,
    required int aimed,
    required String result,
  }) =>
      'clic t=${t.toStringAsFixed(2)} s $move: '
      'la más cerca a ${nearest.isFinite ? '${nearest.toStringAsFixed(1)} u' : '—'} '
      'de la montura, $inReach al alcance '
      '(${reach.toStringAsFixed(1)} u), $aimed en la mira → $result';

  /// «golpe t=… Tu ave → Lobo de ventisca: daño 7,2, aguante 52 → 45».
  static String hit({
    required double t,
    required String from,
    required String to,
    required double damage,
    required double hpAfter,
    required double maxHp,
  }) =>
      'golpe t=${t.toStringAsFixed(2)} s $from → $to: '
      'daño ${damage.toStringAsFixed(1)}, '
      'aguante ${(hpAfter + damage).clamp(0, maxHp).round()} → '
      '${hpAfter.round()} de ${maxHp.round()}';
}
