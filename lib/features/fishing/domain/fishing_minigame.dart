import 'dart:math' as math;

import 'fish_catalog.dart';

/// Fases del minijuego (`pesca_y_cocina.md` §4.2): lance, espera con el
/// pez a la vista, picada y pelea por lados.
enum FishPhase {
  /// Listo para lanzar.
  idle,

  /// Manteniendo: carga la distancia del lance.
  charging,

  /// La boya vuela.
  flying,

  /// Boya en el agua: el pez se acerca, señuelos hasta la picada real.
  waiting,

  /// Picada real: hay que clavar dentro de la ventana.
  bite,

  /// Pelea: el pez tira de lado o descansa cansado (§4.2.2).
  fight,

  /// Sacado.
  won,

  /// Se perdió (antes de tiempo, tarde, sedal roto, se lo llevó o cayó
  /// en tierra).
  lost,
}

/// Qué hace el pez en la pelea.
enum FishMood {
  /// Nada hacia su lado ([FishingMinigame.fishSide]).
  run,

  /// Quieto: se deja recoger.
  tired,
}

/// Lo que hace el jugador contra el lado del pez (§4.2.2).
enum PullKind { counter, none, follow }

/// Números del minijuego (§4.2).
abstract final class FishingTuning {
  // Lance y espera (§4.1, §4.2.1).
  static const chargeSec = 1.2;
  static const flySec = 0.5;
  static const biteMinSec = 2.5, biteMaxSec = 7.0;
  static const biteWindowSec = 1.1;
  static const nibblesMax = 3;
  static const nibbleSec = 0.25;
  static const fishShowSec = 0.6, fishFadeSec = 0.8;

  // Pelea (§4.2.2).
  static const step = 1 / 60;
  static const pullDeadzone = 0.35;
  static const mousePerPx = 0.01, mouseReturn = 2.5;
  static const tensionRate = 1.4;
  static const reelTensionAdd = 0.45;
  static const tiredTension = 0.15, tiredReelTension = 0.35;
  static const followTension = 0.15;
  static const breakHoldSec = 0.4;
  static const reelSpeed = 2.0;

  /// Recoger mientras contrarrestas un tirón acerca el pez (u/s, §4.2.8).
  static const counterReelSpeed = 0.5;
  static const landDist = 0.7;
  static const lineExtra = 6.0, lineMax = 20.0;
  static const warnSec = 0.45, graceSec = 0.35, hookGraceSec = 0.6;
  static const recoverDecay = 0.8, recoverMin = 0.35;
  static const jumpSec = 0.6;

  static double difficulty(FishRarity r) => switch (r) {
        FishRarity.common => 0.6,
        FishRarity.rare => 0.9,
        FishRarity.epic => 1.25,
        FishRarity.legendary => 1.6,
      };

  /// Lo que dura un tirón contrarrestado a la perfección (s).
  static double runSec(double d) => 2.5 + 2.5 * d;

  /// Lo que dura el descanso del pez cansado (s).
  static double tiredSec(double d) => 3.0 - 0.8 * d;

  /// Cuánto se aleja por s según lo que hace el jugador.
  static double outSpeed(PullKind k, double d) => switch (k) {
        PullKind.counter => 0.08 * d,
        PullKind.none => 0.45 * d,
        PullKind.follow => 0.9 * d,
      };

  /// Fuerza que gana por s (negativo: la pierde), en unidades de tirón.
  static double staminaRate(PullKind k) => switch (k) {
        PullKind.counter => -1.0,
        PullKind.none => 0.0,
        PullKind.follow => 0.25,
      };

  /// Tensión hacia la que va mientras tira.
  static double runTension(PullKind k, double d) => switch (k) {
        PullKind.counter => 0.35 + 0.1 * d,
        PullKind.none => 0.55 + 0.15 * d,
        PullKind.follow => followTension,
      };

  /// Cada cuánto cambia de lado (mínimo y máximo, s).
  static double switchMin(double d) => 2.2 - 0.6 * d;
  static double switchMax(double d) => 3.4 - 0.8 * d;

  /// Velocidad de lado (u/s).
  static double sideSpeed(double d) => 0.5 + 0.3 * d;

  /// Alto del salto (u).
  static double jumpHeight(double d) => 0.15 + 0.1 * d;
}

/// Minijuego de pesca, **puro** y local de cada jugador (§2.3). La vista
/// llama [press] / [release], [steerKeys] / [steerMouse] y [tick], y lee
/// el estado para dibujar el pez, la boya, el sedal y la guía. La lógica
/// corre a paso fijo ([FishingTuning.step]).
class FishingMinigame {
  FishingMinigame(this._rand);

  final double Function() _rand;

  /// La fase (§4.2). Cada cambio avisa a [onPhase].
  FishPhase get phase => _phase;
  set phase(FishPhase v) {
    if (v == _phase) return;
    final from = _phase;
    _phase = v;
    onPhase?.call(from, v);
  }

  FishPhase _phase = FishPhase.idle;

  /// Avisa cada cambio de fase de la pesca del jugador (los sonidos del
  /// lance y del corcho, `audio.md` §10.9.3). Lo pone el audio.
  static void Function(FishPhase from, FishPhase to)? onPhase;

  /// Cuánto más dura la ventana de clavar (la compañera que pesca,
  /// `granja.md` §9.2): 1 normal.
  double Function()? windowScale;

  /// La picada la deciden los peces a la vista (`BaitWatch`, §4.2.15):
  /// al caer el corcho no hay tiempo de picada ni señuelos; la vista
  /// llama [nibbleNow] y [biteNow]. Falso: el tiempo al azar de antes.
  bool driven = false;

  /// Por qué se perdió (para el aviso).
  String? lostReason;

  /// Carga del lance 0..1 (distancia).
  double power = 0;

  /// Distancia del lance (u) que da la carga (§4.1).
  double get castDistance => 1.5 + 4.5 * power;

  /// Tiempo en la fase actual.
  double phaseTime = 0;

  /// Picada real y los señuelos antes (s desde que cayó la boya).
  double biteAt = 0;
  final List<double> nibbles = [];

  /// Hay un señuelo ahora (el pez toca la boya, pero no es la picada).
  bool get nibbling =>
      phase == FishPhase.waiting &&
      nibbles.any((n) => phaseTime >= n && phaseTime < n + FishingTuning.nibbleSec);

  /// Cuánto se acercó el pez a la boya en la espera (0 lejos, 1 encima).
  double get approach =>
      phase != FishPhase.waiting
          ? 1
          : (biteAt.isFinite ? phaseTime / biteAt : 0.0).clamp(0.0, 1.0);

  /// Pez en juego: lo pone la vista al caer la boya (se ve el que pica).
  FishCatch? fish;

  double get _d => FishingTuning.difficulty(fish?.def.rarity ?? FishRarity.common);

  // ── Pelea ──────────────────────────────────────────────────────────

  FishMood mood = FishMood.run;

  /// Lado al que nada: −1 izquierda, +1 derecha (visto desde el jugador).
  int fishSide = 1;

  /// Fuerza del tirón actual (0..[staminaCap]).
  double stamina = 1;
  double staminaCap = 1;

  /// Descansos que lleva.
  int rests = 0;

  /// Tensión del sedal 0..1.
  double tension = 0;

  /// Distancia del pez al jugador (u) y tope del sedal.
  double distance = 0;
  double lineMax = 0;

  /// Corrimiento de lado del pez (u, + derecha).
  double lateral = 0;

  /// La vista dice si el pez cabe en (distancia, corrimiento): agua de
  /// verdad, más honda que su cuerpo (§4.2.15). null: todo es agua.
  bool Function(double distance, double lateral)? canSwim;

  /// Sin salida a ningún lado (poza chica o rincón): tira hacia el fondo
  /// y hacia el jugador, nunca a través del suelo.
  bool cornered = false;

  /// Lo que mira de lado antes de elegir rumbo (u), de a [roomStep], y lo
  /// menos que tiene que haber para ir hacia ese lado.
  static const roomLook = 2.0, roomStep = 0.25, roomMin = 0.6;

  /// Lo que se agrega al tirón largo hacia el agua abierta al alejarse
  /// de la orilla (s).
  static const fleeSec = 3.0;

  bool _ok(double d, double l) => canSwim == null || canSwim!(d, l);

  /// Cuánta agua hay hacia [side] desde donde está (u, hasta [roomLook]).
  double room(int side) {
    for (var k = 1; k * roomStep <= roomLook + 1e-9; k++) {
      if (!_ok(distance, lateral + side * roomStep * k)) {
        return roomStep * (k - 1);
      }
    }
    return roomLook;
  }

  /// Recogiendo (clic mantenido).
  bool get reeling => _holding && phase == FishPhase.fight;

  /// Lo que hace el jugador ahora contra el lado del pez.
  PullKind pullKind = PullKind.none;

  /// Va a cambiar de lado (aviso de [FishingTuning.warnSec]).
  bool get warning => mood == FishMood.run && _switchIn <= FishingTuning.warnSec;

  /// Lado al que hay que jalar (−1 / +1): contrario al pez; durante el
  /// aviso, el del lado nuevo.
  int get pullHint => warning ? fishSide : -fishSide;

  /// Salto en curso: 0..1, o −1 si no salta.
  double jumpT = -1;
  double get jumpHeight => FishingTuning.jumpHeight(_d);

  /// Tiempo que lleva la tensión en 1.
  double breakHold = 0;

  /// Jalar: suma de teclas y ratón, −1..1.
  double get pull => (_pullKeys + _pullMouse).clamp(-1.0, 1.0);
  double _pullKeys = 0, _pullMouse = 0;

  double _switchIn = 0, _grace = 0, _tiredLeft = 0, _jumpIn = 0;
  double _acc = 0;
  bool _holding = false;

  /// Hay una línea afuera (boya volando o en el agua, o pez peleando).
  bool get active =>
      phase != FishPhase.idle &&
      phase != FishPhase.won &&
      phase != FishPhase.lost;

  bool get fighting => phase == FishPhase.fight;

  /// Mantener: cargar el lance o recoger el sedal.
  void press() {
    _holding = true;
    switch (phase) {
      case FishPhase.idle || FishPhase.won || FishPhase.lost:
        _go(FishPhase.charging);
        power = 0;
        fish = null;
        lostReason = null;
      case FishPhase.waiting:
        // Reaccionar antes de la picada real: se pierde.
        _lose('Tiraste antes de tiempo');
      default:
        break;
    }
  }

  void release() {
    _holding = false;
    if (phase == FishPhase.charging) _go(FishPhase.flying);
  }

  /// A/D o el stick: −1..1 (se mantiene hasta la próxima llamada).
  void steerKeys(double v) => _pullKeys = v.clamp(-1.0, 1.0);

  /// El ratón se movió [dx] píxeles de lado.
  void steerMouse(double dx) => _pullMouse =
      (_pullMouse + dx * FishingTuning.mousePerPx).clamp(-1.0, 1.0);

  /// La picada se clavó: empieza la pelea con [c] (por defecto, el pez
  /// que ya estaba a la vista) a [at] u del jugador (por defecto, la del
  /// lance; nunca menos de 1,5).
  void hook([FishCatch? c, double? at]) {
    if (phase != FishPhase.bite) return;
    fish = c ?? fish;
    if (fish == null) return;
    // El clic que clavó no recoge: hay que volver a apretar.
    _holding = false;
    mood = FishMood.run;
    fishSide = _rand() < 0.5 ? -1 : 1;
    stamina = staminaCap = 1;
    rests = 0;
    tension = 0.3;
    breakHold = 0;
    distance = math.max(1.5, at ?? castDistance);
    lineMax = math.min(distance + FishingTuning.lineExtra, FishingTuning.lineMax);
    cornered = false;
    lateral = 0;
    jumpT = -1;
    _grace = FishingTuning.hookGraceSec;
    _newSwitch();
    _newJump();
    _go(FishPhase.fight);
  }

  /// Soltar la línea (clic derecho): vuelve a esperar sin aviso.
  void reelIn() {
    _holding = false;
    _go(FishPhase.idle);
  }

  /// Un pez toca el corcho ahora (señuelo, solo esperando).
  void nibbleNow() {
    if (phase == FishPhase.waiting) nibbles.add(phaseTime);
  }

  /// El pez pica ahora (solo esperando).
  void biteNow() {
    if (phase == FishPhase.waiting) _go(FishPhase.bite);
  }

  /// Se pierde el lance por [why] (p. ej. la boya cayó en tierra).
  void fail(String why) => _lose(why);

  /// Avanza [dt] s a paso fijo (como mucho 10 s de una vez).
  void tick(double dt) {
    _acc = math.min(_acc + dt, 10.0);
    const h = FishingTuning.step;
    while (_acc >= h - 1e-9) {
      _acc -= h;
      _step(h);
    }
  }

  void _step(double dt) {
    // Con un poco de holgura: 30 pasos de 1/60 suman 0,4999….
    phaseTime += dt + 1e-9;
    // El ratón vuelve solo a 0.
    _pullMouse *= math.exp(-FishingTuning.mouseReturn * dt);
    switch (phase) {
      case FishPhase.charging:
        power = math.min(1, power + dt / FishingTuning.chargeSec);
      case FishPhase.flying:
        if (phaseTime >= FishingTuning.flySec) _land();
      case FishPhase.waiting:
        if (phaseTime >= biteAt) _go(FishPhase.bite);
      case FishPhase.bite:
        if (phaseTime >=
            FishingTuning.biteWindowSec * (windowScale?.call() ?? 1)) {
          _lose('Se fue sin picar');
        }
      case FishPhase.fight:
        _fight(dt);
      default:
        break;
    }
  }

  void _land() {
    _go(FishPhase.waiting);
    nibbles.clear();
    if (driven) {
      biteAt = double.infinity;
      return;
    }
    biteAt = FishingTuning.biteMinSec +
        (FishingTuning.biteMaxSec - FishingTuning.biteMinSec) * _rand();
    nibbles.clear();
    final n = (_rand() * (FishingTuning.nibblesMax + 1)).floor();
    for (var i = 0; i < n; i++) {
      nibbles.add(biteAt * (0.15 + 0.7 * _rand()));
    }
    nibbles.sort();
  }

  void _fight(double dt) {
    final d = _d;
    final d0 = distance, l0 = lateral;
    final p = pull * fishSide;
    pullKind = p <= -FishingTuning.pullDeadzone
        ? PullKind.counter
        : (p >= FishingTuning.pullDeadzone ? PullKind.follow : PullKind.none);
    _grace = math.max(0, _grace - dt);

    double target;
    if (mood == FishMood.run) {
      // En la gracia (recién clavado o recién cambiado) y durante el
      // aviso, seguirlo no castiga: cuenta como no hacer nada. Así se
      // puede cambiar de lado con la guía, antes que el pez.
      final k = (_grace > 0 || warning) && pullKind == PullKind.follow
          ? PullKind.none
          : pullKind;
      stamina = math.min(staminaCap,
          stamina + FishingTuning.staminaRate(k) / FishingTuning.runSec(d) * dt);
      distance += FishingTuning.outSpeed(k, d) * dt;
      // Recoger contrarrestando lo acerca un poco (§4.2.8).
      if (_holding && k == PullKind.counter) {
        distance -= FishingTuning.counterReelSpeed * dt;
      }
      target = FishingTuning.runTension(k, d) +
          (_holding ? FishingTuning.reelTensionAdd : 0);
      // Solo por agua de verdad (§4.2.15): si su lado se acaba, tira largo
      // hacia el otro, al agua abierta; si no hay a dónde, hacia el fondo
      // y hacia el jugador.
      cornered = false;
      if (canSwim != null && room(fishSide) < roomMin) {
        if (room(-fishSide) >= roomMin) {
          fishSide = -fishSide;
          _grace = FishingTuning.graceSec;
          _newSwitch();
          _switchIn += fleeSec;
        } else {
          cornered = true;
        }
      }
      if (cornered) {
        distance = math.max(
            FishingTuning.landDist + 0.5, math.min(distance, d0) - 0.2 * dt);
      } else if (!_ok(distance, lateral)) {
        // Más lejos hay tierra: no sigue por ahí.
        distance = math.min(distance, d0);
      }
      // De lado, sin pasarse del ancho que permite el sedal.
      final lim = 0.5 + 0.35 * distance;
      final l = (lateral + fishSide * FishingTuning.sideSpeed(d) * dt)
          .clamp(-lim, lim);
      if (!cornered && _ok(distance, l)) lateral = l;
      // Cambio de lado (si del otro lado hay agua).
      _switchIn -= dt;
      if (_switchIn <= 0) {
        if (canSwim == null || room(-fishSide) >= roomMin) {
          fishSide = -fishSide;
          _grace = FishingTuning.graceSec;
        }
        _newSwitch();
      }
      // Saltos (solo para verlo).
      if (jumpT >= 0) {
        jumpT += dt / FishingTuning.jumpSec;
        if (jumpT >= 1) jumpT = -1;
      } else {
        _jumpIn -= dt;
        if (_jumpIn <= 0) {
          jumpT = 0;
          _newJump();
        }
      }
      if (stamina <= 0) {
        stamina = 0;
        mood = FishMood.tired;
        _tiredLeft = FishingTuning.tiredSec(d);
        jumpT = -1;
      }
    } else {
      if (_holding) distance -= FishingTuning.reelSpeed * dt;
      target = _holding
          ? FishingTuning.tiredReelTension
          : FishingTuning.tiredTension;
      // Se alinea con el sedal (si hay agua por ahí).
      cornered = false;
      final l = lateral - lateral * math.min(1, 1.5 * dt);
      if (_ok(distance, l)) lateral = l;
      _tiredLeft -= dt;
      if (_tiredLeft <= 0) {
        rests++;
        mood = FishMood.run;
        staminaCap = math.max(FishingTuning.recoverMin,
            math.pow(FishingTuning.recoverDecay, rests).toDouble());
        stamina = staminaCap;
        fishSide = _rand() < 0.5 ? -1 : 1;
        _grace = FishingTuning.graceSec;
        _newSwitch();
        _newJump();
      }
    }

    // Nunca a través del suelo: si quedó en tierra (y venía del agua),
    // vuelve; acercarse al jugador sí se puede (así se lo saca).
    if (!_ok(distance, lateral) && _ok(d0, l0)) {
      lateral = l0;
      if (!_ok(distance, lateral) && distance > d0) distance = d0;
    }

    // Tensión: va hacia su objetivo sin saltar.
    final step = FishingTuning.tensionRate * dt;
    tension = (tension + (target - tension).clamp(-step, step)).clamp(0.0, 1.0);
    if (tension >= 1) {
      breakHold += dt;
    } else {
      breakHold = 0;
    }

    if (distance <= FishingTuning.landDist) {
      distance = FishingTuning.landDist;
      _holding = false;
      _go(FishPhase.won);
    } else if (breakHold >= FishingTuning.breakHoldSec) {
      _lose('Se rompió el sedal');
    } else if (distance >= lineMax) {
      _lose('Se llevó todo el sedal');
    }
  }

  void _newSwitch() {
    final d = _d;
    final lo = FishingTuning.switchMin(d), hi = FishingTuning.switchMax(d);
    _switchIn = lo + (hi - lo) * _rand();
  }

  void _newJump() => _jumpIn = (3 + 3 * _rand()) / (0.6 + 0.4 * _d);

  void _lose(String why) {
    lostReason = why;
    _holding = false;
    _go(FishPhase.lost);
  }

  void _go(FishPhase p) {
    phase = p;
    phaseTime = 0;
  }
}
