/// La memoria nueva de Dart, donde nace todo objeto (`rendimiento.md` §10.21).
///
/// Todos los isolates la comparten: cada vez que se llena, Dart frena a
/// **todos** los hilos para limpiarla (~2 ms), también al que dibuja. Ya
/// corre en su tope: lo único que baja las pausas es dejar menos basura.
abstract final class YoungHeap {
  static WeakReference<Object>? _witness;

  /// Solo pruebas: si hubo una limpieza desde la última pregunta. Nadie más
  /// guarda al testigo, así que la primera se lo lleva.
  static bool swept() {
    final gone = _witness != null && _witness!.target == null;
    if (gone || _witness == null) _witness = WeakReference(Object());
    return gone;
  }
}
