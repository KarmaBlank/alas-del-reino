/// La carga de hechizo de los demás en el coop (`combate.md` §18.33): quien
/// carga manda `f7carga` con el hechizo y cuánto lleva (a 5 Hz) y uno sin
/// hechizo al soltar o cancelar. Los demás ven las motas que se juntan en
/// su mano. Si deja de llegar (se cortó la sala), se apaga sola. Dart puro.
class RemoteCharges {
  /// Cada cuánto manda quien carga (s).
  static const sendEvery = 0.2;

  /// Sin mensajes por este tiempo, la carga se apaga (s).
  static const stale = 0.7;

  final Map<int, ({String spell, double charge, double seen})> _by = {};

  /// El mensaje de quien carga [spell] con [charge] (0–1); sin [spell],
  /// que ya no carga.
  static Map<String, Object?> message(String? spell, double charge) => {
        'k': 'f7carga',
        's': ?spell,
        if (spell != null)
          'c': double.parse(charge.clamp(0.0, 1.0).toStringAsFixed(2)),
      };

  /// Aplica el mensaje [d] de [from] a la hora [now] (s).
  void apply(int from, Map<String, Object?> d, double now) {
    final s = d['s'];
    if (s is! String) {
      _by.remove(from);
      return;
    }
    final c = ((d['c'] as num?) ?? 0).toDouble().clamp(0.0, 1.0);
    _by[from] = (spell: s, charge: c, seen: now);
  }

  /// Se fue de la sala.
  void forget(int from) => _by.remove(from);

  /// Las cargas vivas a la hora [now] (y olvida las viejas).
  Iterable<({int from, String spell, double charge})> active(double now) {
    _by.removeWhere((_, v) => now - v.seen > stale);
    return [
      for (final MapEntry(key: k, value: v) in _by.entries)
        (from: k, spell: v.spell, charge: v.charge),
    ];
  }
}

/// Quien carga: decide cuándo mandar (Dart puro).
class ChargeSender {
  double _acc = 0;
  String? _sent;

  /// Con [spell] cargando (null: no carga) y [charge], tras [dt] s: el
  /// mensaje a mandar ahora o null.
  Map<String, Object?>? tick(double dt, String? spell, double charge) {
    if (spell == null) {
      if (_sent == null) return null;
      _sent = null;
      _acc = 0;
      return RemoteCharges.message(null, 0);
    }
    _acc += dt;
    if (_sent == spell && _acc < RemoteCharges.sendEvery) return null;
    _sent = spell;
    _acc = 0;
    return RemoteCharges.message(spell, charge);
  }
}
