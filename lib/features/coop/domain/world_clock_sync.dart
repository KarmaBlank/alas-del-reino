/// Lleva la hora del mundo de un invitado hacia la del anfitrión sin
/// saltos (`coop.md` §2): la diferencia se come de a poco. Solo al entrar,
/// o con más de [snapAbove] segundos de diferencia, se pone de una vez.
class WorldClockSync {
  WorldClockSync({this.rate = 0.5, this.snapAbove = 60});

  /// Fracción de la diferencia que se corrige por segundo.
  final double rate;
  final double snapAbove;

  double? _target;
  double _targetAge = 0;

  /// Llegó la hora del anfitrión.
  void receive(double worldTime) {
    _target = worldTime;
    _targetAge = 0;
  }

  /// La hora local tras avanzar [dt] segundos.
  double advance(double local, double dt) {
    var next = local + dt;
    final target = _target;
    if (target == null) return next;
    _targetAge += dt;
    final want = target + _targetAge;
    final diff = want - next;
    if (diff.abs() > snapAbove) return want;
    next += diff * (rate * dt).clamp(0.0, 1.0);
    return next;
  }
}
