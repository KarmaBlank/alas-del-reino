import 'dart:math' as math;

import 'package:vector_math/vector_math.dart';

import 'animal_agent.dart';

/// Una mariposa o una luciérnaga (`pesca_y_cocina.md` §13.2).
class Insect {
  final Vector3 position = Vector3.zero(), velocity = Vector3.zero();

  /// Hacia dónde mira (tangente), para la mariposa posada.
  final Vector3 heading = Vector3(1, 0, 0);

  /// Luciérnaga: punto del suelo donde nació y su otra tangente. Es una
  /// partícula: su lugar sale de una fórmula sobre ese punto, sin
  /// integrar velocidad ni consultar el suelo (§13.6).
  final Vector3 anchor = Vector3.zero(), side = Vector3.zero();
  double phase = 0, seed = 0, fade = 0;

  /// Alto buscado sobre el suelo (u) y radio del suelo debajo.
  double height = 0.5, groundR = 0;

  /// Mariposa: posada (s que le quedan, −1 volando) y aleteo (fase).
  double restFor = -1, restIn = 5, flap = 0;

  /// Luciérnaga: brillo de este cuadro (0–1).
  double glow = 0;

  /// Color (RGB hex) de las alas.
  int color = 0xffffff;

  bool alive = false, leaving = false;
  double _groundT = 0;
}

/// Las mariposas de día y las luciérnagas de noche alrededor del jugador
/// (§13.2). Son partículas: no se guardan ni se sincronizan. Nacen y se
/// van con fundido; solo viven a ≤ [range] u.
class Insects {
  Insects(int seed) : _rand = math.Random(seed);

  /// Luciérnagas: pocas y sueltas por un área amplia (pedido del dueño,
  /// 2026-12-13; antes 40 a ≤ 16 u). La luz de verdad la dan los
  /// enjambres (`lighting.md`, «Luz de verdad»); estas brillan solas.
  static const maxButterflies = 14, maxFireflies = 12;
  static const butterflyRange = 14.0, fireflyRange = 22.0;

  /// Cuánto se alejan de donde nacieron (u).
  static const fireflyRoam = 2.4;

  static const _wings = [0xf2c94c, 0xf2f0e8, 0xe58a3a, 0x7fb3e0, 0xd27ab8];

  final math.Random _rand;
  final List<Insect> butterflies =
      List.generate(maxButterflies, (_) => Insect());
  final List<Insect> fireflies = List.generate(maxFireflies, (_) => Insect());
  double _clock = 0, _spawnT = 0;
  final Vector3 _up = Vector3.zero(),
      _tmp = Vector3.zero(),
      _want = Vector3.zero(),
      _side = Vector3.zero();
  static final Vector3 _xAxis = Vector3(1, 0, 0), _zAxis = Vector3(0, 0, 1);

  /// Cuántas de cada una quiere la hora: de día mariposas, de noche
  /// luciérnagas, con fundido entre medio.
  static double butterflyShare(double night) =>
      1 - _smooth(0.3, 0.5, night);
  static double fireflyShare(double night) => _smooth(0.4, 0.7, night);

  /// [spawnAt]: un punto del suelo a la distancia y dirección pedidas
  /// donde puede vivir una mariposa (`butterfly` true) o una luciérnaga,
  /// o null.
  void step(double dt, Vector3 player, double night, AnimalGround g,
      Vector3? Function(Vector3 around, double dist, double angle,
              bool butterfly)
          spawnAt) {
    _clock += dt;
    final wantB = (maxButterflies * butterflyShare(night)).round();
    final wantF = (maxFireflies * fireflyShare(night)).round();
    // Nacen de a pocos (no todas de golpe).
    _spawnT -= dt;
    if (_spawnT <= 0) {
      _spawnT = 0.25;
      _spawnOne(butterflies, wantB, player, spawnAt, true);
      _spawnOne(fireflies, wantF, player, spawnAt, false);
    }
    _cull(butterflies, wantB, player, butterflyRange);
    _cull(fireflies, wantF, player, fireflyRange);
    for (final b in butterflies) {
      if (b.alive) _stepButterfly(b, dt, player, g);
    }
    for (final f in fireflies) {
      if (f.alive) _stepFirefly(f, dt);
    }
  }

  void _spawnOne(List<Insect> list, int want, Vector3 player,
      Vector3? Function(Vector3, double, double, bool) spawnAt, bool bfly) {
    final alive = list.where((i) => i.alive && !i.leaving).length;
    if (alive >= want) return;
    final slot = list.where((i) => !i.alive).firstOrNull;
    if (slot == null) return;
    final range = bfly ? butterflyRange : fireflyRange;
    final p = spawnAt(player, 3 + (range - 4) * math.sqrt(_rand.nextDouble()),
        _rand.nextDouble() * 2 * math.pi, bfly);
    if (p == null) return;
    slot
      ..alive = true
      ..leaving = false
      ..fade = 0
      ..seed = _rand.nextDouble() * 100
      ..phase = _rand.nextDouble() * 10
      ..height = bfly
          ? 0.2 + 0.8 * _rand.nextDouble()
          : 0.1 + 1.1 * _rand.nextDouble()
      ..restFor = -1
      ..restIn = 3 + 6 * _rand.nextDouble()
      ..color = _wings[_rand.nextInt(_wings.length)]
      ..groundR = p.length;
    slot.position
      ..setFrom(p)
      ..scale((p.length + slot.height) / p.length);
    slot.velocity.setZero();
    if (!bfly) {
      slot.anchor.setFrom(p);
      _up
        ..setFrom(p)
        ..normalize();
      _anyTangent(_up, slot.heading);
      _up.crossInto(slot.heading, slot.side);
    }
  }

  void _cull(List<Insect> list, int want, Vector3 player, double range) {
    var alive = list.where((i) => i.alive && !i.leaving).length;
    for (final i in list) {
      if (!i.alive || i.leaving) continue;
      if (i.position.distanceTo(player) > range + 2 || alive > want) {
        i.leaving = true;
        alive--;
      }
    }
  }

  void _fadeStep(Insect i, double dt) {
    if (i.leaving) {
      i.fade -= dt / 1.0;
      if (i.fade <= 0) i.alive = false;
    } else {
      i.fade = math.min(1, i.fade + dt / 1.0);
    }
  }

  /// El suelo bajo la mariposa, a 1 Hz (cada consulta es ruido
  /// completo).
  void _ground(Insect i, double dt, AnimalGround g) {
    i._groundT -= dt;
    if (i._groundT > 0 && i.groundR > 0) return;
    i._groundT = 1.0;
    _tmp
      ..setFrom(i.position)
      ..normalize();
    final r = g.floorRadius(_tmp);
    if (r.isFinite && r > 0) i.groundR = r;
  }

  /// Revolotea en curvas con ruido; a ratos se posa y abre y cierra las
  /// alas despacio; si pasas muy cerca, se aparta.
  void _stepButterfly(Insect b, double dt, Vector3 player, AnimalGround g) {
    _fadeStep(b, dt);
    _ground(b, dt, g);
    _up
      ..setFrom(b.position)
      ..normalize();
    final dp = b.position.distanceTo(player);
    if (b.restFor >= 0) {
      b.restFor -= dt;
      b.flap += dt * 0.5;
      if (b.restFor < 0 || dp < 0.8) {
        b.restFor = -1;
        b.restIn = 3 + 6 * _rand.nextDouble();
        b.velocity.setFrom(_up);
      }
      return;
    }
    b.restIn -= dt;
    final t = _clock + b.phase;
    // Rumbo con ruido: suma de senos por mariposa, en el plano del suelo.
    _anyTangent(_up, _tmp);
    _up.crossInto(_tmp, _side);
    final a = math.sin(t * 0.7 + b.seed) * 2.2 + math.sin(t * 1.9 + b.seed * 3);
    _want
      ..setFrom(_tmp)
      ..scale(math.cos(a))
      ..addScaled(_side, math.sin(a))
      ..scale(0.6);
    // Alto: sube y baja en saltos cortos; al posarse baja al suelo.
    final landing = b.restIn <= 0;
    final targetH = landing
        ? 0.0
        : b.height + 0.15 * math.sin(t * 5 + b.seed);
    final h = b.position.length - b.groundR;
    _want.addScaled(_up, (targetH - h) * (landing ? 1.5 : 2.5));
    if (dp < 0.8) {
      // Se aparta hacia arriba y lejos.
      _tmp
        ..setFrom(b.position)
        ..sub(player)
        ..normalize();
      _want
        ..addScaled(_tmp, 1.5)
        ..addScaled(_up, 0.8);
    }
    final k = 1 - math.exp(-4 * dt);
    b.velocity.addScaled(_want..sub(b.velocity), k);
    b.position.addScaled(b.velocity, dt);
    // Bate rápido (con sacudidas que suben y bajan el cuerpo).
    b.flap += dt * 11;
    _tmp.setFrom(b.velocity);
    _tmp.addScaled(_up, -_tmp.dot(_up));
    if (_tmp.length2 > 1e-8) b.heading.setFrom(_tmp.normalized());
    if (landing && h < 0.02) {
      b.restFor = 2 + 3 * _rand.nextDouble();
      b.velocity.setZero();
      b.position.scale((b.groundR + 0.005) / b.position.length);
    }
    if (b.position.length < b.groundR) {
      b.position.scale((b.groundR + 0.005) / b.position.length);
    }
  }

  /// Flota lento a poca altura y parpadea: deriva en curvas suaves
  /// (≤ [fireflyRoam] u) alrededor de donde nació, sin lógica propia.
  void _stepFirefly(Insect f, double dt) {
    _fadeStep(f, dt);
    final t = _clock + f.phase;
    final a = (math.sin(t * 0.17 + f.seed) * 0.7 +
            math.sin(t * 0.41 + f.seed * 3) * 0.3) *
        fireflyRoam;
    final b = (math.sin(t * 0.21 + f.seed * 2) * 0.7 +
            math.sin(t * 0.37 + f.seed * 5) * 0.3) *
        fireflyRoam;
    final h = f.height + 0.2 * math.sin(t * 0.8 + f.seed);
    final p = f.position
      ..setFrom(f.anchor)
      ..addScaled(f.heading, a)
      ..addScaled(f.side, b);
    p.scale((f.groundR + h) / p.length);
    // Parpadeo: un pulso cada 1–3 s, con ratos largos apagada.
    final period = 1 + 2 * ((f.seed * 7.3) % 1);
    final pulse = math.max(0.0, math.sin(t * 2 * math.pi / period));
    final on = _smooth(-0.6, -0.2, math.sin(t * 0.21 + f.seed * 5));
    f.glow = pulse * pulse * pulse * on;
  }

  static void _anyTangent(Vector3 up, Vector3 out) {
    up.crossInto(up.x.abs() < 0.9 ? _xAxis : _zAxis, out);
    out.normalize();
  }

  static double _smooth(double a, double b, double x) {
    final t = ((x - a) / (b - a)).clamp(0.0, 1.0);
    return t * t * (3 - 2 * t);
  }
}
