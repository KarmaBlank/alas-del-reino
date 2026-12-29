/// Reparte tramos de una tira de [capacity] lugares (`rendimiento.md`
/// §10.17): el primero libre donde quepa; al devolverlo se junta con sus
/// vecinos libres.
class SpanAllocator {
  SpanAllocator(int capacity) : _capacity = capacity {
    if (capacity > 0) _free.add((0, capacity));
  }

  int _capacity;
  int get capacity => _capacity;

  /// Tramos libres (desde, cuántos), en orden y sin tocarse.
  final List<(int, int)> _free = [];

  /// Dónde termina lo último ocupado.
  int get end {
    if (_free.isEmpty) return _capacity;
    final (at, n) = _free.last;
    return at + n == _capacity ? at : _capacity;
  }

  /// Desde dónde van [count] lugares, o null si no caben.
  int? take(int count) {
    for (var i = 0; i < _free.length; i++) {
      final (at, n) = _free[i];
      if (n < count) continue;
      if (n == count) {
        _free.removeAt(i);
      } else {
        _free[i] = (at + count, n - count);
      }
      return at;
    }
    return null;
  }

  void give(int at, int count) {
    if (count == 0) return;
    var i = 0;
    while (i < _free.length && _free[i].$1 < at) {
      i++;
    }
    assert(i == 0 || _free[i - 1].$1 + _free[i - 1].$2 <= at);
    assert(i == _free.length || at + count <= _free[i].$1);
    _free.insert(i, (at, count));
    if (i + 1 < _free.length && at + count == _free[i + 1].$1) {
      _free[i] = (at, count + _free[i + 1].$2);
      _free.removeAt(i + 1);
    }
    if (i > 0 && _free[i - 1].$1 + _free[i - 1].$2 == at) {
      _free[i - 1] = (_free[i - 1].$1, _free[i - 1].$2 + _free[i].$2);
      _free.removeAt(i);
    }
  }

  /// Agranda la tira; lo repartido no se mueve.
  void grow(int capacity) {
    final old = _capacity;
    if (capacity <= old) return;
    _capacity = capacity;
    give(old, capacity - old);
  }
}
