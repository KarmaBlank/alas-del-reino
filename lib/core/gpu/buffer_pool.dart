/// Un pool de buffers reutilizables (`rendimiento.md` §7.2).
///
/// En Windows, flutter_scene no puede soltar un `DeviceBuffer`: la memoria
/// nativa queda hasta que el GC de Dart finaliza su objeto, y el GC no la
/// ve. Rehacer mallas (el picado, el terreno) pedía buffers nuevos sin
/// parar y la memoria privada llegaba a 5,2 GB. Con el pool, una malla
/// rehecha usa un buffer que otra soltó.
///
/// - Las capacidades van en clases desde [minBytes] ([capacityFor]): un
///   buffer sirve para cualquier malla de su clase.
/// - Lo soltado espera [holdFrames] cuadros antes de volver a darse: la
///   GPU puede estar leyéndolo todavía (el motor tiene hasta 4 cuadros en
///   vuelo).
/// - Lo libre no pasa de [maxFreeBytes]; lo que sobra se deja al GC.
///
/// Dart puro y genérico en [T] (el buffer), para probarse sin GPU.
class BufferPool<T> {
  BufferPool(this._create,
      {this.minBytes = 64 * 1024,
      this.holdFrames = 4,
      this.maxFreeBytes = 192 << 20});

  final T Function(int bytes) _create;
  final int minBytes, holdFrames, maxFreeBytes;

  final Map<int, List<T>> _free = {};
  final List<(T, int, int)> _held = [];
  int _frame = 0;

  /// Bytes en uso, libres y esperando; buffers creados, reusados y dejados
  /// al GC (para medir).
  int liveBytes = 0, freeBytes = 0, heldBytes = 0;
  int created = 0, reused = 0, dropped = 0;

  /// La capacidad que se usa para [bytes]: la potencia de 2 que alcanza,
  /// en pasos de un octavo de la anterior (se desperdicia ≤ 12,5 %; con
  /// potencias de 2 justas, un parche de 6 MB ocupaba 8).
  int capacityFor(int bytes) {
    if (bytes <= minBytes) return minBytes;
    var c = minBytes;
    while (c < bytes) {
      c <<= 1;
    }
    final step = c >> 4;
    return ((bytes + step - 1) ~/ step) * step;
  }

  /// Un buffer de al menos [bytes] y su capacidad.
  (T, int) acquire(int bytes) {
    final cap = capacityFor(bytes);
    liveBytes += cap;
    final list = _free[cap];
    if (list != null && list.isNotEmpty) {
      freeBytes -= cap;
      reused++;
      return (list.removeLast(), cap);
    }
    created++;
    return (_create(cap), cap);
  }

  /// Devuelve [buffer] (de capacidad [cap]); se puede volver a dar en
  /// [holdFrames] cuadros.
  void release(T buffer, int cap) {
    liveBytes -= cap;
    heldBytes += cap;
    _held.add((buffer, cap, _frame));
  }

  /// Fin del cuadro: lo que ya esperó pasa a libre.
  void endFrame() {
    _frame++;
    if (_held.isEmpty) return;
    var k = 0;
    while (k < _held.length && _frame - _held[k].$3 >= holdFrames) {
      final (b, cap, _) = _held[k];
      heldBytes -= cap;
      if (freeBytes + cap > maxFreeBytes) {
        dropped++;
      } else {
        (_free[cap] ??= <T>[]).add(b);
        freeBytes += cap;
      }
      k++;
    }
    if (k > 0) _held.removeRange(0, k);
  }
}
