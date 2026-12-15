import 'dart:math' as math;

import 'package:vector_math/vector_math.dart';

import 'animal_agent.dart';
import 'sparrow_flock.dart' show SmallSpring;

/// El agua para los patos y los peces que saltan: también sabe dónde está
/// la superficie (`pesca_y_cocina.md` §13.2).
abstract interface class WaterGround implements AnimalGround {
  /// Radio de la superficie del agua en la dirección unitaria [d].
  double surfaceRadius(Vector3 d);
}

/// Qué hace un pato (§13.2).
enum DuckState { paddle, dabble, swimAway, fly, sleep }

/// Un pato que nada en la superficie: cabecea, se zambulle con la cola
/// arriba, se aleja nadando o despega si lo asustan, y de noche duerme
/// flotando con la cabeza bajo el ala.
class Duck {
  Duck({
    required this.id,
    required this.home,
    required int seed,
    this.length = Duck.size,
  }) : _rand = math.Random(seed) {
    position.setFrom(home);
    _goal.setFrom(home);
    _anyTangent(home.normalized(), heading);
    sleepThreshold = 0.4 + 0.25 * _rand.nextDouble();
    _dabbleIn = 4 + _rand.nextDouble() * 10;
    _stateT = _rand.nextDouble() * 3;
    shade = 0.92 + 0.16 * _rand.nextDouble();
    drake = _rand.nextDouble() < 0.5;
  }

  /// Escala del pato (u): el cuerpo que se ve mide de pico a
  /// cola, ~1 × esto: un ánade real de ~58 cm junto al viajero de 0,49 u
  /// (~1,7 m; `pesca_y_cocina.md` §13.2). Antes 0,09 (~28 cm): medio
  /// pato, «muy chiquitos».
  static const size = 0.17;

  final int id;

  /// Casa sobre la superficie del agua.
  final Vector3 home;
  final double length;
  final math.Random _rand;
  late final double sleepThreshold, shade;

  /// Macho (cabeza verde) o hembra (parda).
  late final bool drake;

  final Vector3 position = Vector3.zero(), heading = Vector3(1, 0, 0);
  DuckState state = DuckState.paddle;
  double speed = 0, fade = 0;

  /// Alto sobre el agua al volar (u), zambullida (0–1), dormido (0–1),
  /// paleo (fase) y giro (rad/s).
  double height = 0, dabbleK = 0, sleepK = 0, paddle = 0, turnRate = 0;

  /// Un pez a la vista que caza (`pesca_y_cocina.md` §13.2.1): nada
  /// hacia él y se zambulle encima. La misma instancia que mueve el pez,
  /// así lo sigue. null: nada lo tienta.
  Vector3? prey;

  /// Se zambulló sobre [prey] (lo lee y lo apaga quien lo puso).
  bool caught = false;

  /// Alas (resorte), fase del aleteo y cuánto bate.
  final SmallSpring wing = SmallSpring(700, 0.4);
  double flap = 0, beat = 0;

  double _stateT = 0, _dabbleIn = 0, _surfaceT = 0, _surface = 0;
  double _flyT = 0, _flyTime = 2.5;
  final Vector3 _goal = Vector3.zero(),
      _flyFrom = Vector3.zero(),
      _flyTo = Vector3.zero(),
      _up = Vector3.zero(),
      _want = Vector3.zero(),
      _tmp = Vector3.zero(),
      _prev = Vector3.zero();
  static final Vector3 _xAxis = Vector3(1, 0, 0), _zAxis = Vector3(0, 0, 1);

  void step(double dt, Vector3 player, double playerSpeed, Vector3? bird,
      double birdSpeed, double night, WaterGround g,
      {bool mounted = false}) {
    fade = math.min(1, fade + dt / 0.8);
    _up
      ..setFrom(position)
      ..normalize();
    _prev.setFrom(heading);
    final dp = mounted ? double.infinity : position.distanceTo(player);
    final db = bird == null ? double.infinity : position.distanceTo(bird);
    final near = math.min(dp, db);
    final from = dp <= db ? player : bird!;
    _stateT -= dt;

    switch (state) {
      case DuckState.paddle:
      case DuckState.dabble:
        if ((dp < 2.5 && playerSpeed > 3) || db < 2.5) {
          _takeOff(from, g);
        } else if (near < 3) {
          state = DuckState.swimAway;
          _stateT = 3;
        } else if (night > sleepThreshold) {
          state = DuckState.sleep;
        } else if (state == DuckState.dabble) {
          speed = _ease(speed, 0, 3, dt);
          if (_stateT <= 0) {
            state = DuckState.paddle;
            _dabbleIn = 6 + _rand.nextDouble() * 9;
          }
        } else if (prey != null) {
          // Caza: más rápido hacia el pez y, encima, se zambulle.
          _want
            ..setFrom(prey!)
            ..sub(position);
          _want.addScaled(_up, -_want.dot(_up));
          if (_want.length < 0.18) {
            state = DuckState.dabble;
            _stateT = 1.5;
            caught = true;
            prey = null;
          } else {
            speed = _ease(speed, 0.5, 2, dt);
            _turnToward(_want, 3, dt);
          }
        } else {
          _dabbleIn -= dt;
          if (_dabbleIn <= 0) {
            state = DuckState.dabble;
            _stateT = 1.5;
          } else {
            _want
              ..setFrom(_goal)
              ..sub(position);
            if (_want.length < 0.1 || _stateT <= 0) {
              _pickGoal();
              _stateT = 4 + _rand.nextDouble() * 4;
            }
            speed = _ease(speed, 0.22, 2, dt);
            _turnToward(_want, 1.5, dt);
          }
        }
      case DuckState.swimAway:
        if ((dp < 2.5 && playerSpeed > 3) || db < 2.5) {
          _takeOff(from, g);
        } else {
          speed = _ease(speed, 0.8, 3, dt);
          _want
            ..setFrom(position)
            ..sub(from);
          _turnToward(_want, 4, dt);
          if (near > 5 && _stateT <= 0) state = DuckState.paddle;
        }
      case DuckState.fly:
        _flyT += dt;
        final u = (_flyT / _flyTime).clamp(0.0, 1.0);
        // Corre sobre el agua aleteando, sube, planea y se posa patinando.
        height = math.sin(math.pi * u) * 1.4 * math.min(1, _flyT / 0.6);
        _want
          ..setFrom(_flyTo)
          ..sub(position);
        _turnToward(_want, 5, dt);
        speed = _ease(speed, u < 0.9 ? 4.5 : 1.0, 3, dt);
        if (u >= 1) {
          height = 0;
          state = DuckState.paddle;
          _goal.setFrom(position);
          _stateT = 2;
        }
      case DuckState.sleep:
        speed = _ease(speed, 0.02, 1, dt); // deriva despacio
        if (near < 1.5) {
          state = DuckState.swimAway;
          _stateT = 3;
        } else if (night < sleepThreshold - 0.05) {
          state = DuckState.paddle;
        }
    }

    dabbleK = _ease(dabbleK, state == DuckState.dabble ? 1.0 : 0.0, 5, dt);
    sleepK = _ease(sleepK, state == DuckState.sleep ? 1.0 : 0.0, 1.5, dt);
    paddle += dt * (2 + speed * 10);

    // Alas: plegadas nadando; al volar baten y al final planean.
    final flying = state == DuckState.fly;
    final u = flying ? _flyT / _flyTime : 1.0;
    beat = _ease(beat, flying ? (u < 0.6 ? 1.0 : 0.2) : 0.0, 5, dt);
    flap += dt * 9 * beat;
    final open = flying
        ? 0.55 + 0.45 * math.sin(flap * 2 * math.pi) * beat + (1 - beat) * 0.4
        : 0.0;
    wing.step(open, dt);

    // Avanza; en el agua no sale a la orilla. El suelo se consulta a
    // 5 Hz (cada consulta es ruido completo, §13.6): nadando va a ≤ 0,8
    // u/s, así que en 0,2 s no pasa de los 0,3 u que mira adelante.
    _surfaceT -= dt;
    final probe = _surfaceT <= 0 || _surface == 0;
    if (speed > 1e-4) {
      if (probe && !flying) {
        _tmp
          ..setFrom(position)
          ..addScaled(heading, 0.3)
          ..normalize();
        if (!g.isWater(_tmp)) {
          heading.negate();
          _pickGoal();
        }
      }
      position.addScaled(heading, speed * dt);
    }
    if (probe) {
      _surfaceT = 0.2;
      _tmp
        ..setFrom(position)
        ..normalize();
      final r = g.surfaceRadius(_tmp);
      if (r.isFinite && r > 0) _surface = r;
    }
    final len = position.length;
    if (len > 0 && _surface > 0) {
      position.scale((_surface + height) / len);
    }
    _up
      ..setFrom(position)
      ..normalize();
    heading.addScaled(_up, -heading.dot(_up));
    if (heading.length2 > 1e-12) heading.normalize();
    if (dt > 0) {
      _prev.crossInto(heading, _tmp);
      final rate = math.asin(_tmp.dot(_up).clamp(-1.0, 1.0)) / dt;
      turnRate = _ease(turnRate, rate.clamp(-5.0, 5.0), 5, dt);
    }
    if (!position.x.isFinite || !position.y.isFinite || !position.z.isFinite) {
      position.setFrom(home);
      speed = 0;
      height = 0;
      state = DuckState.paddle;
    }
  }

  void _takeOff(Vector3 from, WaterGround g) {
    state = DuckState.fly;
    _flyT = 0;
    _flyFrom.setFrom(position);
    _want
      ..setFrom(position)
      ..sub(from);
    _want.addScaled(_up, -_want.dot(_up));
    if (_want.length2 < 1e-8) _want.setFrom(heading);
    _want.normalize();
    // A ~10 u, en agua; si no hay, de vuelta a la casa.
    _flyTo
      ..setFrom(position)
      ..addScaled(_want, 10);
    _tmp
      ..setFrom(_flyTo)
      ..normalize();
    if (!g.isWater(_tmp)) _flyTo.setFrom(home);
    final d = _flyTo.distanceTo(position);
    _flyTime = (d / 4).clamp(1.5, 3.5);
    heading.setFrom(_want);
  }

  void _pickGoal() {
    final up = home.normalized();
    _anyTangent(up, _tmp);
    up.crossInto(_tmp, _want);
    final a = _rand.nextDouble() * 2 * math.pi;
    final r = 2.5 * math.sqrt(_rand.nextDouble());
    _goal
      ..setFrom(home)
      ..addScaled(_tmp, math.cos(a) * r)
      ..addScaled(_want, math.sin(a) * r);
  }

  void _turnToward(Vector3 want, double rate, double dt) {
    want.addScaled(_up, -want.dot(_up));
    if (want.length2 < 1e-10) return;
    want.normalize();
    final k = 1 - math.exp(-rate * dt);
    heading
      ..scale(1 - k)
      ..addScaled(want, k);
    if (heading.length2 < 1e-10) heading.setFrom(want);
    heading.normalize();
  }

  static void _anyTangent(Vector3 up, Vector3 out) {
    up.crossInto(up.x.abs() < 0.9 ? _xAxis : _zAxis, out);
    out.normalize();
  }

  static double _ease(double v, double to, double rate, double dt) =>
      v + (to - v) * (1 - math.exp(-rate * dt));
}

/// Un pez de la población que se puede ver (`pesca_y_cocina.md` §4.2.15):
/// lo arma `WildController` con `FishStock`. [home] es un punto de la
/// superficie del agua.
class ShadowSpec {
  const ShadowSpec(this.id, this.home, this.length, this.color);
  final int id;
  final Vector3 home;
  final double length;
  final int color;
}

/// Un pez que se ve desde arriba (§13.2.1, §4.2.15): uno de la población
/// que nada despacio bajo la superficie, cerca de su casa, o va al corcho.
class ShadowFish {
  ShadowFish(this.id);

  /// El id del pez en la población (`StockFish.id`).
  final int id;
  final Vector3 position = Vector3.zero(),
      heading = Vector3(1, 0, 0),
      home = Vector3.zero();
  double fade = 0, phase = 0, length = 0.1, depth = 0.35, riseIn = 4;
  int color = FishShadows.shade;
  bool active = false, eaten = false;

  /// Escondido tras un pato: s que quedan para volver (§4.2.15).
  double hideFor = 0;

  /// Lo tiene el sedal: es el pez de la pelea, no se mueve ni se dibuja.
  bool held = false;

  /// Hacia dónde va (el corcho o su ronda) y a qué velocidad; null: a lo
  /// suyo. [goalRise]: sube cerca de la superficie.
  Vector3? goal;
  double goalSpeed = 0;
  bool goalRise = false;

  double _surface = 0, _probeT = 0, _wander = 0, _baseDepth = 0.3;
}

/// Los peces a la vista (`pesca_y_cocina.md` §13.2.1 y §4.2.15): los de la
/// población a ≤ [range] u del jugador (o cerca del corcho), los [count]
/// más cerca, a 0,2–0,35 u bajo el agua; cada 5–13 s uno sube a picar y
/// deja un anillo ([onRise]). Entran y salen con fundido; si un pato «se
/// come» uno, se esconde [hideSec] s (la población no cambia).
class FishShadows {
  FishShadows(int seed) : _rand = math.Random(seed);

  static const count = 10, range = 20.0, leave = 26.0;

  /// Cerca del corcho se ven aunque estén más lejos del jugador (u).
  static const focusRange = 6.0;

  /// Qué tan lejos de su casa nada (u), y a qué velocidad (u/s).
  static const roam = 2.5, cruise = 0.25;

  /// Lo que dura escondido tras un pato (s).
  static const hideSec = 60.0;

  /// El color de la sombra (el agua la tiñe y la tuerce como al fondo).
  static const shade = 0x22303a;

  /// La sombra con un 25 % del color de la especie.
  static int tint(int species) {
    int mix(int s) {
      final a = (shade >> s) & 0xff, b = (species >> s) & 0xff;
      return ((a * 0.75 + b * 0.25).round() & 0xff) << s;
    }

    return mix(16) | mix(8) | mix(0);
  }

  final math.Random _rand;

  /// Los que se ven (o se van, o esperan tras un pato).
  final List<ShadowFish> fish = [];
  final Map<int, ShadowFish> _byId = {};
  final List<(double, ShadowSpec)> _ranked = [];
  final Set<int> _wanted = {};
  final List<ShadowFish> _gone = [];
  final Vector3 _tmp = Vector3.zero(), _up = Vector3.zero();

  /// El pez [id] si se ve ahora.
  ShadowFish? byId(int id) => _byId[id];

  /// [specs]: los peces vivos de la población cerca; [focus]: el corcho
  /// (null sin lance); [onRise]: dónde sube uno a picar (la superficie).
  void step(double dt, Vector3 player, Vector3? focus, List<ShadowSpec> specs,
      WaterGround g, void Function(Vector3 at)? onRise) {
    // Cuáles se ven: los más cerca del jugador o del corcho.
    _ranked.clear();
    for (final s in specs) {
      final dp = s.home.distanceTo(player);
      final df = focus == null ? double.infinity : s.home.distanceTo(focus);
      if (dp > range && df > focusRange) continue;
      _ranked.add((math.min(dp, df), s));
    }
    _ranked.sort((a, b) => a.$1.compareTo(b.$1));
    _wanted.clear();
    for (var i = 0; i < _ranked.length && i < count; i++) {
      final s = _ranked[i].$2;
      _wanted.add(s.id);
      if (_byId.containsKey(s.id)) continue;
      final f = ShadowFish(s.id)
        ..active = true
        ..phase = _rand.nextDouble() * 6
        ..length = s.length
        ..color = s.color
        ..riseIn = 2 + 8 * _rand.nextDouble()
        .._baseDepth = 0.2 + 0.15 * _rand.nextDouble()
        .._wander = _rand.nextDouble() * 6;
      f.depth = f._baseDepth;
      f._surface = s.home.length;
      f.home.setFrom(s.home);
      // Nace en un punto cerca de su casa (no todos en el mismo lugar).
      _up
        ..setFrom(s.home)
        ..normalize();
      _anyTangent(_up, f.heading);
      final a = _rand.nextDouble() * 2 * math.pi;
      _up.crossInto(f.heading, _tmp);
      f.position
        ..setFrom(s.home)
        ..addScaled(f.heading, math.cos(a) * roam * 0.5 * _rand.nextDouble())
        ..addScaled(_tmp, math.sin(a) * roam * 0.5 * _rand.nextDouble());
      _up
        ..setFrom(f.position)
        ..normalize();
      if (!g.isWater(_up)) f.position.setFrom(s.home);
      f.position.scale((f._surface - f.depth) / f.position.length);
      _byId[s.id] = f;
      fish.add(f);
    }

    _gone.clear();
    for (final f in fish) {
      if (!_wanted.contains(f.id)) {
        // Sacado (o lejos): el del sedal se va ya; los demás con fundido.
        f.fade -= dt;
        if (f.held || f.fade <= 0) _gone.add(f);
        continue;
      }
      if (f.held) continue;
      if (f.hideFor > 0) {
        f.hideFor -= dt;
        if (f.hideFor <= 0) {
          // Vuelve a su casa, con fundido.
          f
            ..active = true
            ..eaten = false
            ..fade = 0
            ..goal = null;
          _up
            ..setFrom(f.home)
            ..normalize();
          f.position.setFrom(_up * (f._surface - f.depth));
        }
        continue;
      }
      if (f.eaten) {
        f.fade -= dt / 0.4;
        if (f.fade <= 0) {
          f
            ..fade = 0
            ..active = false
            ..hideFor = hideSec;
        }
        continue;
      }
      if (focus == null && f.position.distanceTo(player) > leave) {
        f.fade -= dt;
        if (f.fade <= 0) _gone.add(f);
        continue;
      }
      f.fade = math.min(1, f.fade + dt / 1.2);
      _swim(f, dt, g);
      f.riseIn -= dt;
      if (f.riseIn <= 0) {
        f.riseIn = 5 + 8 * _rand.nextDouble();
        if (f.goal == null) {
          _tmp
            ..setFrom(f.position)
            ..normalize()
            ..scale(f._surface);
          onRise?.call(_tmp);
        }
      }
    }
    for (final f in _gone) {
      fish.remove(f);
      _byId.remove(f.id);
    }
  }

  /// La sombra viva más cerca de [p] a menos de [within] u, o null.
  ShadowFish? nearest(Vector3 p, double within) {
    ShadowFish? best;
    var bd = within;
    for (final f in fish) {
      if (!f.active || f.eaten || f.held || f.fade < 0.5) continue;
      final d = f.position.distanceTo(p);
      if (d < bd) {
        bd = d;
        best = f;
      }
    }
    return best;
  }

  void _swim(ShadowFish f, double dt, WaterGround g) {
    _up
      ..setFrom(f.position)
      ..normalize();
    f.phase += dt * 5;
    final goal = f.goal;
    var speed = cruise;
    var stop = false;
    if (goal != null) {
      // Va a su meta (el corcho o su ronda), girando rápido.
      _tmp
        ..setFrom(goal)
        ..sub(f.position);
      _tmp.addScaled(_up, -_tmp.dot(_up));
      final d = _tmp.length;
      if (d > 0.05) {
        _tmp.scale(1 / d);
        f.heading.addScaled(_tmp, math.min(1, 4 * dt));
      }
      speed = math.min(f.goalSpeed, d / math.max(dt, 1e-3));
      stop = d <= 0.05;
      f.phase += dt * 4 * f.goalSpeed;
      final want = f.goalRise ? 0.1 : f._baseDepth;
      f.depth += (want - f.depth) * math.min(1, 2 * dt);
    } else {
      f._wander += dt * 0.7;
      // Deambula: gira suave a un lado y al otro; lejos de casa, vuelve.
      _up.crossInto(f.heading, _tmp);
      f.heading.addScaled(_tmp, math.sin(f._wander) * 0.6 * dt);
      _tmp
        ..setFrom(f.home)
        ..sub(f.position);
      _tmp.addScaled(_up, -_tmp.dot(_up));
      if (_tmp.length > roam) {
        _tmp.normalize();
        f.heading.addScaled(_tmp, 1.5 * dt);
      }
      f.depth += (f._baseDepth - f.depth) * math.min(1, dt);
    }
    f.heading.addScaled(_up, -f.heading.dot(_up));
    if (f.heading.length2 < 1e-12) _anyTangent(_up, f.heading);
    f.heading.normalize();
    // El agua se consulta a 4 Hz: a 0,25 u/s no llega a la orilla.
    f._probeT -= dt;
    if (f._probeT <= 0) {
      f._probeT = 0.25;
      _tmp
        ..setFrom(f.position)
        ..addScaled(f.heading, 0.4)
        ..normalize();
      if (!g.isWater(_tmp)) {
        // Con meta se queda (no da media vuelta contra la orilla).
        if (goal == null) {
          f.heading.negate();
        } else {
          stop = true;
        }
      }
      _tmp
        ..setFrom(f.position)
        ..normalize();
      final r = g.surfaceRadius(_tmp);
      if (r.isFinite && r > 0) f._surface = r;
    }
    if (!stop) f.position.addScaled(f.heading, speed * dt);
    final len = f.position.length;
    if (len > 0) f.position.scale((f._surface - f.depth) / len);
  }

  static void _anyTangent(Vector3 up, Vector3 out) {
    up.crossInto(
        up.x.abs() < 0.9 ? Vector3(1, 0, 0) : Vector3(0, 0, 1), out);
    out.normalize();
  }
}

/// Un salto de pez (§13.2): un arco sobre el agua.
class FishJump {
  final Vector3 from = Vector3.zero(), dir = Vector3.zero(), up = Vector3.zero();
  double t = 0, duration = 0.45, height = 0.25, reach = 0.4, length = 0.1;
  int color = 0x9aa8a0;
  bool active = false;

  /// Avance 0–1.
  double get u => (t / duration).clamp(0.0, 1.0);

  /// Dónde está a [u] (0–1) y hacia dónde apunta (tangente del arco).
  void at(double u, Vector3 out, Vector3 forward) {
    out
      ..setFrom(from)
      ..addScaled(dir, reach * u)
      ..addScaled(up, 4 * height * u * (1 - u));
    forward
      ..setFrom(dir)
      ..scale(reach)
      ..addScaled(up, 4 * height * (1 - 2 * u));
    forward.normalize();
  }
}

/// Una salpicadura: un anillo que crece y se hunde, y unas gotas.
class Splash {
  final Vector3 at = Vector3.zero(), up = Vector3.zero();
  double t = 0, size = 1;
  bool active = false;
  static const duration = 0.6;
}

/// Los peces que saltan cerca del jugador (§13.2): uno cada 2–6 s (más
/// seguido al amanecer y al atardecer), hasta 3 a la vez, cada uno con su
/// salpicadura al salir y al caer.
class FishJumps {
  FishJumps(int seed) : _rand = math.Random(seed);

  /// Cada salpicadura (para su «plop», `audio.md` §10.9.5).
  void Function(Vector3 at, double size)? onSplash;

  final math.Random _rand;
  final List<FishJump> jumps = List.generate(3, (_) => FishJump());
  final List<Splash> splashes = List.generate(6, (_) => Splash());
  double _next = 2;
  final Vector3 _tmp = Vector3.zero(), _fwd = Vector3.zero();

  /// [pick]: un punto de la superficie (agua dulce o bahía, a 6–25 u del
  /// jugador) o null si no hay; [dusk]: 0–1, cuánto es amanecer o
  /// atardecer.
  void step(double dt, Vector3? Function(math.Random r) pick, double dusk) {
    for (final j in jumps) {
      if (!j.active) continue;
      j.t += dt;
      if (j.t >= j.duration) {
        j.active = false;
        j.at(1, _tmp, _fwd);
        splash(_tmp, j.up, 1);
      }
    }
    for (final s in splashes) {
      if (!s.active) continue;
      s.t += dt;
      if (s.t >= Splash.duration) s.active = false;
    }
    _next -= dt * (1 + 1.5 * dusk);
    if (_next > 0) return;
    _next = 2 + 4 * _rand.nextDouble();
    final free = jumps.where((j) => !j.active).firstOrNull;
    if (free == null) return;
    final p = pick(_rand);
    if (p == null) return;
    free
      ..active = true
      ..t = 0
      ..height = 0.15 + 0.2 * _rand.nextDouble()
      ..reach = 0.3 + 0.3 * _rand.nextDouble()
      ..length = 0.06 + 0.06 * _rand.nextDouble()
      ..color = const [0x9aa8a0, 0xb8a27a, 0x8fa6b8][_rand.nextInt(3)];
    free.duration = 0.3 + 0.35 * math.sqrt(free.height / 0.35);
    free.from.setFrom(p);
    free.up
      ..setFrom(p)
      ..normalize();
    final up = free.up;
    up.crossInto(up.x.abs() < 0.9 ? Vector3(1, 0, 0) : Vector3(0, 0, 1),
        free.dir);
    free.dir.normalize();
    final a = _rand.nextDouble() * 2 * math.pi;
    up.crossInto(free.dir, _tmp);
    free.dir
      ..scale(math.cos(a))
      ..addScaled(_tmp, math.sin(a))
      ..normalize();
    splash(p, up, 0.8);
  }

  /// Una salpicadura en [at] (también la usa la pesca,
  /// `pesca_y_cocina.md` §4.2.3); si no hay libre, reusa la más vieja.
  void splash(Vector3 at, Vector3 up, double size) {
    onSplash?.call(at, size);
    final s = splashes.where((s) => !s.active).firstOrNull ??
        (splashes.toList()..sort((a, b) => b.t.compareTo(a.t))).first;
    s
      ..active = true
      ..t = 0
      ..size = size;
    s.at.setFrom(at);
    s.up.setFrom(up);
  }
}
