import 'dart:math' as math;

/// Los tirones de una salvaje montada (`doma_ganada.md` §2).
enum Buck {
  /// Dobla de golpe a la izquierda: te inclinas a la izquierda (A).
  left(-1, 0),

  /// Dobla de golpe a la derecha (D).
  right(1, 0),

  /// Frena y corcovea (la de agua se hunde, la que vuela pica): atrás (S).
  stop(0, -1);

  const Buck(this.x, this.y);

  /// Hacia dónde hay que inclinarse (x derecha, y adelante).
  final double x, y;
}

/// Cómo tira cada quien (`progreso_doma.md` §7): cuánto dura el tirón y
/// el descanso, y qué parte de los tirones son «frena» (null: los tres por
/// igual).
class BuckStyle {
  const BuckStyle({this.pull = 1, this.rest = 1, this.stops});
  final double pull, rest;
  final double? stops;
}

/// En qué va el tirón.
enum BuckPhase { rest, tell, pull }

/// Cómo terminó la prueba.
enum HoldResult { going, tamed, thrown }

/// Aguantar encima de una salvaje (`doma_ganada.md` §2): da tirones, los
/// avisa y te inclinas con ella. Dart puro, a paso fijo, y la misma
/// semilla da los mismos tirones.
class HoldOn {
  HoldOn({
    required int seed,
    double difficulty = 0,
    this.style = const BuckStyle(),
    this.missing = 0,
  })
    : difficulty = difficulty.clamp(0.0, 1.0),
      _rng = math.Random(seed ^ 0x40a1) {
    _left = firstRest;
  }

  static const firstRest = 1.5;
  static const tellTime = 0.55, pullTime = 0.9;
  static const slip = 0.75, slipWrong = 1.1, regrip = 0.1;

  /// Mal aguantada se alborota: lo que pierde de calma (por s).
  static const rile = 0.18;

  /// Coseno mínimo entre lo que te inclinas y lo que pide el tirón.
  static const goodLean = 0.8;
  static const _step = 1 / 60;

  final double difficulty;
  final BuckStyle style;

  /// Clases que les faltan a tus riendas (`progreso_doma.md` §3): se te
  /// resbalan las manos y no se llega nunca.
  final int missing;

  /// Lo que se va solo por segundo con 1, 2 o 3 clases de menos.
  static const drains = [0.0, 0.12, 0.25, 0.5];
  final math.Random _rng;

  /// 1 bien agarrado, 0 te tira.
  double grip = 1;

  /// 0 recién montada, 1 es tuya.
  double calm = 0;

  BuckPhase phase = BuckPhase.rest;

  /// El tirón de ahora o el que avisa (null en el descanso).
  Buck? buck;
  Buck? _last;

  /// Tirones ya dados.
  int bucks = 0;
  double _left = 0, _acc = 0;

  /// En un tirón y mal aguantado (la cámara y el cuerpo lo muestran).
  bool slipping = false;

  HoldResult get result => grip <= 0
      ? HoldResult.thrown
      : calm >= 1
      ? HoldResult.tamed
      : HoldResult.going;

  /// Segundos que hay que aguantar sin errores.
  double get needed => 9 + 6 * difficulty;

  /// Qué tan difícil es una criatura (§2).
  static double difficultyOf({
    required double size,
    bool picky = false,
    bool flies = false,
  }) =>
      (0.5 * (size - 0.8) / 1.7 + (picky ? 0.3 : 0) + (flies ? 0.2 : 0))
          .clamp(0.0, 1.0);

  /// Cuánto coincide la inclinación (x, y) con la del tirón [b]: 1 justa,
  /// −1 al revés, 0 sin inclinarse.
  static double match(Buck b, double x, double y) {
    final n = math.sqrt(x * x + y * y);
    return n < 0.3 ? 0 : (x * b.x + y * b.y) / n;
  }

  /// Avanza [dt] s con el viajero inclinado a (x, y).
  void step(double dt, double x, double y) {
    _acc += dt;
    while (_acc >= _step - 1e-9 && result == HoldResult.going) {
      _acc -= _step;
      _tick(x, y);
    }
  }

  void _tick(double x, double y) {
    _left -= _step;
    if (_left <= 0) _next();
    slipping = false;
    if (phase == BuckPhase.pull) {
      final m = match(buck!, x, y);
      if (m < goodLean) {
        slipping = true;
        grip -=
            (m < 0 ? slipWrong : slip) * (1 + 0.3 * difficulty) * _step;
      }
    } else if (missing == 0) {
      grip += regrip * _step;
    }
    if (missing > 0) grip -= drains[missing.clamp(0, 3)] * _step;
    grip = grip.clamp(0.0, 1.0);
    calm = (calm + (slipping ? -rile : 1 / needed) * _step).clamp(0.0, 1.0);
  }

  void _next() {
    switch (phase) {
      case BuckPhase.rest:
        phase = BuckPhase.tell;
        buck = _last = _draw();
        _left += tellTime;
      case BuckPhase.tell:
        phase = BuckPhase.pull;
        _left += pullTime * style.pull;
      case BuckPhase.pull:
        phase = BuckPhase.rest;
        buck = null;
        bucks++;
        _left += (0.9 + 0.7 * _rng.nextDouble()) * (1 - 0.3 * difficulty) * style.rest;
    }
  }

  /// Los tres por tandas barajadas: en cada tanda salen todos, y nunca dos
  /// iguales seguidos. Siempre hay que mirarla.
  final List<Buck> _bag = [];
  int _stops = 0;
  Buck _draw() {
    final share = style.stops;
    if (share != null) {
      // Nunca tres «frena» seguidos; los lados, uno y otro barajados.
      if (_stops < 2 && _rng.nextDouble() < share) {
        _stops++;
        return Buck.stop;
      }
      _stops = 0;
      if (_bag.isEmpty) {
        _bag.addAll([Buck.left, Buck.right]..shuffle(_rng));
      }
      return _bag.removeLast();
    }
    if (_bag.isEmpty) {
      _bag.addAll(Buck.values.toList()..shuffle(_rng));
      if (_bag.last == _last) _bag.insert(0, _bag.removeLast());
    }
    return _bag.removeLast();
  }
}
