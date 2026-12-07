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

  /// «golpe t=… → resultado, daño, estamina antes → después» y, si se
  /// pasa [guard], cuánto hacía que alzaste el escudo al contacto (s de
  /// juego; null: abajo) y si el parry estaba armado (§18.15).
  static String line({
    required double t,
    required RhythmResult result,
    required double damage,
    required double staminaBefore,
    required double staminaAfter,
    double? guard,
    bool armed = false,
    bool withGuard = false,
  }) =>
      'golpe t=${t.toStringAsFixed(2)} s → ${result.label}, '
      'daño ${damage.toStringAsFixed(1)}, '
      'estamina ${staminaBefore.round()} → ${staminaAfter.round()}'
      '${!withGuard ? '' : guard == null ? ', escudo abajo' : ', escudo arriba hace ${guard.toStringAsFixed(2)} s (parry ${armed ? 'armado' : 'sin armar'})'}';
}
