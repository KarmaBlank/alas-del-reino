/// Lo que pasó con cada mordida de la salvaje de ritmo (F8, `combate.md`
/// §18.10).
enum RhythmResult {
  blocked('bloqueado'),
  parried('parry'),
  dodged('esquivado'),
  hit('recibido'),
  missed('fuera de alcance');

  const RhythmResult(this.label);
  final String label;
}

/// El registro de la salvaje de ritmo (`prueba_ritmo.log`). Dart puro.
abstract final class RhythmLog {
  static const fileName = 'prueba_ritmo.log';

  /// «golpe t=… → resultado, daño, estamina antes → después».
  static String line({
    required double t,
    required RhythmResult result,
    required double damage,
    required double staminaBefore,
    required double staminaAfter,
  }) =>
      'golpe t=${t.toStringAsFixed(2)} s → ${result.label}, '
      'daño ${damage.toStringAsFixed(1)}, '
      'estamina ${staminaBefore.round()} → ${staminaAfter.round()}';
}
