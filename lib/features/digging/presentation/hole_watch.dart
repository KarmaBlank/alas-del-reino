part of 'dig_controller.dart';

/// Con `--foto-cueva`: cuenta, cuadro por cuadro, los trozos con el terreno
/// abierto y sin una malla entera encima (`cuevas_v2.md` §13.12). Tiene que
/// dar 0. `ALAS_RELEVO_VIEJO=1` vuelve a soltar la malla sin esperar al
/// terreno, para comparar.
class _HoleWatch {
  _HoleWatch(this.c);
  final DigController c;

  static final old = Platform.environment['ALAS_RELEVO_VIEJO'] == '1';

  /// `ALAS_FOTO_HUECOS=1` (con `ALAS_FOTO_BOCAS=1`): solo esta medida, un
  /// minuto volando ida y vuelta frente a una boca.
  static final wanted = Platform.environment['ALAS_FOTO_HUECOS'] == '1';

  /// Los trozos con el terreno abierto y sus secciones.
  final Map<int, Set<int>> _open = {};
  int chunkFrames = 0, frames = 0, seen = 0, worst = 0;
  double seconds = 0;

  void tick(double dt) {
    final terrain = c.game.terrain;
    if (terrain == null) return;
    frames++;
    for (final k in terrain.sinks) {
      // Abierto recién cuando el parche ya se rehízo.
      if (!_open.containsKey(k) && !terrain.sinkApplied(k)) continue;
      final secs = (c._chunks[k] ?? c._closing[k])?.secs;
      if (secs == null) continue;
      if (!_open.containsKey(k)) seen++;
      _open[k] = secs;
    }
    _open.removeWhere(
        (k, _) => !terrain.sinks.contains(k) && terrain.sinkApplied(k));
    var bad = 0;
    for (final secs in _open.values) {
      if (secs.any((k) {
        final s = c._secs[k];
        return s == null || !s.built || c._fadingIn.containsKey(s.node);
      })) {
        bad++;
      }
    }
    if (bad > 0) seconds += dt;
    chunkFrames += bad;
    worst = math.max(worst, bad);
  }

  String get report => 'Huecos del relevo${old ? ' (sin el arreglo)' : ''}: '
      '$chunkFrames trozos-cuadro en ${seconds.toStringAsFixed(1)} s con '
      'alguno, a lo sumo $worst a la vez; $seen trozos abiertos, $frames '
      'cuadros';
}
