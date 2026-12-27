/// De quién es el mundo cargado (`coop.md` §9): el de un amigo nunca se
/// escribe sobre el propio, aunque tengan la misma semilla y aunque ya se
/// haya salido de la sala.
class WorldGate {
  int? _guestSeed;
  (int?, Map<WorldOwner, bool>)? _before;
  final List<WorldOwner> _owners = [];

  /// Antes de entrar a la sala de otro, con el mundo propio todavía
  /// entero: cada parte guarda lo suyo y desde ahí no escribe más.
  void enterAsGuest(int seed) {
    _before = (_guestSeed, {for (final o in _owners) o: o._mine});
    for (final o in _owners) {
      o._lend();
    }
    _guestSeed = seed;
  }

  /// No se llegó a entrar y sigue cargado el mundo de antes: vuelve a ser
  /// de quien era.
  void cancel() {
    final b = _before;
    if (b == null) return;
    _before = null;
    _guestSeed = b.$1;
    b.$2.forEach((o, mine) => o._mine = mine);
  }

  /// Si el mundo de semilla [seed] es el de la sala a la que se entró.
  bool isGuestWorld(int? seed) => _guestSeed != null && seed == _guestSeed;
}

/// Una parte del mundo (obra, huerta, terreno…) que se guarda sola.
class WorldOwner {
  WorldOwner(this._gate, this._save) {
    _gate._owners.add(this);
  }

  final WorldGate _gate;

  /// Guarda lo pendiente de esta parte.
  final void Function() _save;
  bool _mine = true;

  /// Si lo cargado es del jugador: solo entonces se escribe.
  bool get mine => _mine;

  void _lend() {
    if (_mine) _save();
    _mine = false;
  }

  /// Se cargó el mundo de semilla [seed] (después de guardar el anterior).
  void loaded(int seed) => _mine = !_gate.isGuestWorld(seed);

  void dispose() => _gate._owners.remove(this);
}
