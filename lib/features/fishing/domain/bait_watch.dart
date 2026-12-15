import 'package:vector_math/vector_math.dart';

/// Lo que pasa en el corcho en un paso de [BaitWatch].
enum BaitEvent { none, nibble, bite }

/// Un pez a la vista que puede ver el corcho: su id y dónde está.
typedef BaitCandidate = ({int id, Vector3 position});

/// Hacia dónde nada un pez que mira el corcho, y a qué velocidad (u/s).
class BaitGoal {
  final Vector3 at = Vector3.zero();
  double speed = 0;

  /// Sube cerca de la superficie (va al corcho): se lee desde la orilla.
  bool rise = false;
}

class _Watcher {
  _Watcher(this.noticeIn, this.ring, this.side);
  double noticeIn;
  bool interested = false;
  final double ring, side;
  final BaitGoal goal = BaitGoal();
}

class _Flee {
  _Flee(this.until);
  final double until;
  final BaitGoal goal = BaitGoal();
}

/// Los peces que se ven y el corcho (`pesca_y_cocina.md` §4.2.15): los que
/// están a ≤ [range] u lo notan (o no), se acercan y el primero que llega
/// hace 0–3 señuelos y pica. Sin peces cerca no pica nada. Puro: la vista
/// le pasa los peces a la vista y lee [goalOf] para moverlos.
class BaitWatch {
  BaitWatch(this._rand);

  final double Function() _rand;

  /// Hasta dónde lo ven (u, en el plano del agua).
  static const range = 4.0;

  /// Lo notan tras [noticeBase] + [noticePerU]·distancia + 0..[noticeRand] s.
  static const noticeBase = 0.4, noticePerU = 0.5, noticeRand = 1.5;

  /// Parte que no se interesa; lo vuelven a pensar a los [rethinkSec] s.
  static const ignoreChance = 0.25, rethinkSec = 4.0;

  /// Velocidad al ir al corcho (u/s) y a qué distancia ya «llegó».
  static const swimSpeed = 0.45, arrive = 0.35;

  /// Los que esperan su turno rondan a esta distancia del corcho (u).
  static const ringMin = 0.6, ringMax = 1.2;

  /// Señuelos antes de picar (0..[nibblesMax]), cada [nibbleMin]..
  /// [nibbleMax] s.
  static const nibblesMax = 3, nibbleMin = 0.6, nibbleMax = 1.6;

  /// Sin que ninguno lo note en este tiempo, se avisa (s).
  static const quietSec = 12.0;

  /// Un pez perdido huye [fleeDist] u a [fleeSpeed] u/s durante [fleeSec]
  /// s y no vuelve a picar en [spookSec] s.
  static const fleeDist = 2.0, fleeSpeed = 1.2, fleeSec = 2.0, spookSec = 30.0;

  final Map<int, _Watcher> _watch = {};
  final Map<int, _Flee> _flee = {};
  final Map<int, double> _spooked = {};
  final Vector3 _bait = Vector3.zero(), _up = Vector3.zero();
  final Vector3 _tmp = Vector3.zero();

  bool _active = false;
  double _clock = 0;

  /// Mirando un corcho en el agua.
  bool get active => _active;

  /// Segundos desde que cayó el corcho.
  double time = 0;

  /// Alguno lo notó en este lance.
  bool noticedAny = false;

  /// El pez que va (o está) en el corcho: el que pica.
  int? biter;

  /// Ya picó (espera que la vista clave o lo pierda).
  bool bitten = false;

  bool _arrived = false;
  int _nibblesLeft = 0;
  double _nextIn = 0;

  /// Nadie lo notó en [quietSec] s.
  bool get quiet => _active && !noticedAny && time >= quietSec;

  /// Empieza a mirar el corcho en [bait] (un punto de la superficie).
  void start(Vector3 bait) {
    _active = true;
    _bait.setFrom(bait);
    _up
      ..setFrom(bait)
      ..normalize();
    time = 0;
    noticedAny = false;
    biter = null;
    bitten = false;
    _arrived = false;
    _watch.clear();
  }

  /// Ya no hay corcho: todos vuelven a lo suyo (los que huyen siguen).
  void stop() {
    _active = false;
    biter = null;
    bitten = false;
    _arrived = false;
    _watch.clear();
  }

  /// El pez [id] en [from] se perdió: huye y no pica por [spookSec] s.
  void spook(int id, Vector3 from) {
    _watch.remove(id);
    if (biter == id) {
      biter = null;
      bitten = false;
      _arrived = false;
    }
    _spooked[id] = _clock + spookSec;
    final f = _flee[id] = _Flee(_clock + fleeSec);
    _flatFrom(from, _bait, _tmp);
    if (_tmp.length2 < 1e-8) _anyTangent(from.normalized(), _tmp);
    _tmp.normalize();
    f.goal
      ..at.setFrom(from)
      ..at.addScaled(_tmp, fleeDist)
      ..speed = fleeSpeed;
  }

  /// Puede picar ahora (no se asustó hace poco).
  bool calm(int id) => (_spooked[id] ?? -1) <= _clock;

  /// Hacia dónde nada [id] ahora, o null (anda a lo suyo).
  BaitGoal? goalOf(int id) {
    final f = _flee[id];
    if (f != null) return f.goal;
    final w = _watch[id];
    if (w == null || !w.interested) return null;
    return w.goal;
  }

  /// Avanza [dt] s con los peces a la vista [fish].
  BaitEvent step(double dt, List<BaitCandidate> fish) {
    _clock += dt;
    _flee.removeWhere((_, f) => f.until <= _clock);
    _spooked.removeWhere((_, u) => u <= _clock);
    if (!_active) return BaitEvent.none;
    time += dt;
    if (bitten) return BaitEvent.none;

    // El que iba se fue (lejos, comido o escondido): sigue el próximo.
    if (biter != null && !fish.any((f) => f.id == biter)) {
      _watch.remove(biter);
      biter = null;
      _arrived = false;
    }

    for (final f in fish) {
      if (_flee.containsKey(f.id) || !calm(f.id)) continue;
      _flatFrom(f.position, _bait, _tmp);
      final d = _tmp.length;
      var w = _watch[f.id];
      if (w == null) {
        if (d > range) continue;
        w = _watch[f.id] = _Watcher(
          noticeBase + noticePerU * d + noticeRand * _rand(),
          ringMin + (ringMax - ringMin) * _rand(),
          _rand() < 0.5 ? -1 : 1,
        );
      }
      if (!w.interested) {
        // Solo cuenta mientras está cerca.
        if (d > range) continue;
        w.noticeIn -= dt;
        if (w.noticeIn > 0) continue;
        if (_rand() < ignoreChance) {
          w.noticeIn = rethinkSec;
          continue;
        }
        w.interested = true;
        noticedAny = true;
      }
      // El primero que llega es el que pica; los demás rondan.
      if (biter == null && d <= arrive) biter = f.id;
      final g = w.goal;
      if (biter == null || biter == f.id) {
        g
          ..at.setFrom(_bait)
          ..speed = swimSpeed
          ..rise = true;
      } else {
        // Un punto del anillo de espera, de su lado, que gira despacio.
        if (_tmp.length2 < 1e-8) _anyTangent(_up, _tmp);
        _tmp.normalize();
        final side = _tmp.cross(_up)..scale(0.35 * w.side);
        g
          ..at.setFrom(_bait)
          ..at.addScaled(_tmp, w.ring)
          ..at.add(side)
          ..speed = swimSpeed * 0.6
          ..rise = false;
      }
    }

    final b = biter;
    if (b == null) return BaitEvent.none;
    if (!_arrived) {
      _arrived = true;
      _nibblesLeft = (_rand() * (nibblesMax + 1)).floor().clamp(0, nibblesMax);
      _nextIn = nibbleMin + (nibbleMax - nibbleMin) * _rand();
      return BaitEvent.none;
    }
    _nextIn -= dt;
    if (_nextIn > 0) return BaitEvent.none;
    if (_nibblesLeft > 0) {
      _nibblesLeft--;
      _nextIn = nibbleMin + (nibbleMax - nibbleMin) * _rand();
      return BaitEvent.nibble;
    }
    bitten = true;
    return BaitEvent.bite;
  }

  /// [p] − [bait] en el plano del agua (sin lo de arriba).
  void _flatFrom(Vector3 p, Vector3 bait, Vector3 out) {
    out
      ..setFrom(p)
      ..sub(bait);
    out.addScaled(_up, -out.dot(_up));
  }

  static void _anyTangent(Vector3 up, Vector3 out) {
    up.crossInto(up.x.abs() < 0.9 ? Vector3(1, 0, 0) : Vector3(0, 0, 1), out);
    if (out.length2 < 1e-12) out.setValues(1, 0, 0);
    out.normalize();
  }

  /// Para las pruebas: cuántos lo están mirando.
  int get watching => _watch.values.where((w) => w.interested).length;

  /// Para las pruebas: tiempo propio.
  double get clock => _clock;
}
