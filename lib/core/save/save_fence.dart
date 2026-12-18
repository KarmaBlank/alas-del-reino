/// Los guardados que todavía escriben (`mundos.md` §8.3). La mayoría de los
/// guardados son sincrónicos, pero alguno arma la ruta después de un
/// `await` (el mapa espera a su hilo); si en medio se cambia de mundo, el
/// archivo del mundo viejo caería en la carpeta del nuevo. El cambio de
/// mundo espera a [drain] antes de apuntar [SavePaths] a otra carpeta.
abstract final class SaveFence {
  static final Set<Future<void>> _pending = {};

  /// Anota [save] hasta que termine (con error o sin él).
  static Future<void> track(Future<void> save) {
    _pending.add(save);
    save.whenComplete(() => _pending.remove(save)).ignore();
    return save;
  }

  /// Cuántos guardados siguen escribiendo.
  static int get pending => _pending.length;

  /// Espera a que terminen todos los que están escribiendo (los que se
  /// anoten mientras tanto también), hasta [limit] como mucho.
  static Future<void> drain(
      {Duration limit = const Duration(seconds: 10)}) async {
    final until = DateTime.now().add(limit);
    while (_pending.isNotEmpty && DateTime.now().isBefore(until)) {
      try {
        await Future.wait(_pending.toList())
            .timeout(until.difference(DateTime.now()));
      } catch (_) {
        // Un guardado que falla ya avisó por su cuenta; uno que tarda de
        // más no traba el cambio de mundo.
      }
    }
  }
}
