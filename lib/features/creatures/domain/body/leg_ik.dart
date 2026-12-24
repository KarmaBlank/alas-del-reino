import 'dart:math' as math;

import 'package:vector_math/vector_math.dart';

/// IK analítica de dos huesos (`criaturas.md` §4.3), ley del coseno.
///
/// Dada la cadera, el objetivo del pie, el largo del muslo [upper] y de la
/// pierna [lower], devuelve la rodilla. La rodilla queda en el plano que
/// contiene [pole] (hacia dónde dobla: adelante en las traseras, atrás en
/// las delanteras de un cuadrúpedo). Si el objetivo no alcanza, la pata
/// se estira recta hacia él. Nunca devuelve NaN.
Vector3 solveTwoBone(
  Vector3 hip,
  Vector3 target,
  double upper,
  double lower,
  Vector3 pole, [
  Vector3? out,
]) {
  // Todo en escalares: sin Vector3 nuevos por paso (§10, sin basura).
  var dx = target.x - hip.x, dy = target.y - hip.y, dz = target.z - hip.z;
  var dist = math.sqrt(dx * dx + dy * dy + dz * dz);
  if (dist > 1e-9) {
    dx /= dist;
    dy /= dist;
    dz /= dist;
  } else {
    dx = 0;
    dy = -1;
    dz = 0;
  }
  final reach = upper + lower;
  dist = dist.clamp(math.max(1e-6, (upper - lower).abs() + 1e-6), reach);
  // Ángulo en la cadera entre la dirección al pie y el muslo.
  final cosA =
      ((upper * upper + dist * dist - lower * lower) / (2 * upper * dist))
          .clamp(-1.0, 1.0);
  final sinA = math.sqrt(1 - cosA * cosA);
  // Dirección hacia la que dobla: el polo sin su parte a lo largo de dir.
  final pd = pole.x * dx + pole.y * dy + pole.z * dz;
  var bx = pole.x - dx * pd, by = pole.y - dy * pd, bz = pole.z - dz * pd;
  var bl = bx * bx + by * by + bz * bz;
  if (bl < 1e-12) {
    // El polo es paralelo: cualquier perpendicular sirve.
    if (dx.abs() < 0.9) {
      bx = 0;
      by = dz;
      bz = -dy; // dir × (1, 0, 0)
    } else {
      bx = dy;
      by = -dx;
      bz = 0; // dir × (0, 0, 1)
    }
    bl = bx * bx + by * by + bz * bz;
  }
  bl = math.sqrt(bl);
  bx /= bl;
  by /= bl;
  bz /= bl;
  final o = out ?? Vector3.zero();
  return o..setValues(
    hip.x + (dx * cosA + bx * sinA) * upper,
    hip.y + (dy * cosA + by * sinA) * upper,
    hip.z + (dz * cosA + bz * sinA) * upper,
  );
}

/// Estado de un pie (`criaturas.md` §4.3): apoyado (quieto en el suelo) o
/// en vuelo de un apoyo al siguiente en un arco.
class FootState {
  FootState(Vector3 at)
    : planted = at.clone(),
      from = at.clone(),
      to = at.clone();

  /// Dónde está el pie ahora.
  Vector3 get position => _swinging ? _swingPos : planted;

  /// Último apoyo firme.
  final Vector3 planted;
  final Vector3 from, to;
  final Vector3 _swingPos = Vector3.zero();
  bool _swinging = false;
  double _t = 0, _duration = 0.2, _arc = 0.1, _soft = 1;

  /// Segundos apoyado desde el último paso.
  double resting = 0;

  /// Si el paso en curso es largo (trote o galope).
  bool climb = false;

  /// Apoyos desde que se armó (cada vez que el pie toca el suelo).
  int touchdowns = 0;

  bool get swinging => _swinging;

  /// Avance del paso en curso (0–1); 0 si está apoyado.
  double get swingProgress => _swinging ? _t.clamp(0.0, 1.0) : 0;

  /// Lo corre todo [d] (lo lleva el suelo que se mueve).
  void shift(Vector3 d) {
    planted.add(d);
    from.add(d);
    to.add(d);
    _swingPos.add(d);
  }

  /// Empieza un paso hacia [target].
  /// [climb]: paso largo de trote o galope; en vuelo no baja del suelo
  /// (`StepPlanner.update`).
  /// [soft]: cuánto se suaviza el despegue y la llegada (1 del todo, 0
  /// avance parejo). Suavizado, el pie se atrasa de la cadera hasta un
  /// 9,6 % de la zancada: en una larga eso pasa el largo de la pata y la
  /// despegaba del cuerpo (`criaturas.md` §5.2.5).
  void lift(
    Vector3 target,
    double duration,
    double arc, {
    bool climb = false,
    double soft = 1,
  }) {
    this.climb = climb;
    _soft = soft;
    from.setFrom(planted);
    to.setFrom(target);
    _swingPos.setFrom(planted);
    _t = 0;
    _duration = math.max(0.05, duration);
    _arc = arc;
    _swinging = true;
  }

  /// Avanza el vuelo del pie; [up] es la normal del suelo.
  void advance(double dt, Vector3 up) {
    if (!_swinging) {
      resting += dt;
      return;
    }
    _t += dt / _duration;
    if (_t >= 1) {
      planted.setFrom(to);
      _swinging = false;
      touchdowns++;
      resting = 0;
      return;
    }
    // Suave al despegar y al llegar; arco senoidal.
    final s = _t + (_t * _t * (3 - 2 * _t) - _t) * _soft;
    _swingPos
      ..setFrom(from)
      ..scale(1 - s)
      ..addScaled(to, s)
      ..addScaled(up, math.sin(_t * math.pi) * _arc);
  }

  /// Sube el pie en vuelo [dh] a lo largo de [up] (pasa por encima de
  /// una loma entre apoyos).
  void raise(double dh, Vector3 up) {
    if (_swinging) _swingPos.addScaled(up, dh);
  }

  /// Pone el pie en [p] sin paso (al armar el cuerpo o al teletransportar).
  void snap(Vector3 p) {
    planted.setFrom(p);
    _swinging = false;
  }
}

/// Andares que salen solos de la regla de coordinación (§4.3).
enum Gait { walk, trot, gallop }

/// Planifica los pasos de un juego de patas (`criaturas.md` §4.3).
///
/// Cada pie tiene un punto ideal (bajo su cadera, adelantado según la
/// velocidad). Si el apoyado queda más lejos que el largo de paso, levanta,
/// siempre que su pareja (diagonal al trote y al paso, la del mismo par al
/// galope) no esté en el aire. El andar sale de la velocidad relativa al
/// largo de la pata.
class StepPlanner {
  StepPlanner({
    required this.legCount,
    required this.legLength,
    this.bounds = false,
  });

  final int legCount;
  final double legLength;

  /// Anda a saltos (`criaturas.md` §16.3): al trotar también van juntas
  /// las delanteras y juntas las traseras (liebres, ranas, gacelas).
  final bool bounds;

  /// Andar actual según la última velocidad.
  Gait gait = Gait.walk;

  static Gait gaitFor(double speed, double legLength, [Gait? current]) {
    final r = speed / math.max(1e-6, legLength);
    // Histéresis del 12 %: cerca del borde no salta de un andar a otro
    // en cada paso (las transiciones se ven suaves).
    final up = current == null ? 1.0 : 1.06,
        down = current == null ? 1.0 : 0.94;
    double edge(double e, Gait above) =>
        current != null && current.index >= above.index ? e * down : e * up;
    if (r > edge(1.8, Gait.gallop)) return Gait.gallop;
    if (r > edge(0.8, Gait.trot)) return Gait.trot;
    return Gait.walk;
  }

  /// Velocidad relativa (1/s) donde termina el paso y empieza el trote.
  static const trotEdge = 0.8;

  /// Ciclos de zancada por segundo de cada pata (§4.3.1, dueño
  /// 2026-12-09: «que sea la velocidad, no que entre más rápido sean los
  /// pasitos»). Al paso, como siempre; más rápido crece con la potencia
  /// 0,32 de la rapidez (al doble, × 1,25) y la rapidez sale de una
  /// zancada más larga con fase en el aire.
  double cyclesFor(double speed) {
    final r = speed.abs() / math.max(1e-6, legLength);
    if (r <= trotEdge) return r / (0.45 + 0.25 * r);
    return trotEdge /
        (0.45 + 0.25 * trotEdge) *
        math.pow(r / trotEdge, 0.32).toDouble();
  }

  /// Lo que avanza cada pata en un ciclo (u): la zancada entera.
  double strideFor(double speed) {
    final r = speed.abs() / math.max(1e-6, legLength);
    if (r <= trotEdge) return legLength * (0.45 + 0.25 * r);
    return speed.abs() / cyclesFor(speed);
  }

  /// Parte del ciclo con el pie apoyado: 0,65 al paso, 0,4 al galope, y
  /// nunca un apoyo más largo que [contactMax] (la pata no alcanza).
  double dutyFor(double speed) {
    final r = speed.abs() / math.max(1e-6, legLength);
    final base = r <= trotEdge
        ? 0.65
        : (0.65 - 0.25 * ((r - trotEdge) / (1.8 - trotEdge))).clamp(0.4, 0.65);
    final d = strideFor(speed);
    return d <= 0 ? base : math.min(base, contactMax * legLength / d);
  }

  /// Lo más que el pie en vuelo se atrasa de la cadera por suavizar su
  /// salida, en largos de pata (`criaturas.md` §5.2.5).
  static const swingLag = 0.12;

  /// La mayor distancia entre la curva suave 3t² − 2t³ y la recta (√3/18).
  static const _smoothGap = 0.0962;

  /// Cuánto se puede suavizar un paso de [far] u (0–1) sin pasar
  /// [swingLag].
  double softFor(double far) => far <= 0
      ? 1
      : math.min(1.0, swingLag * legLength / (_smoothGap * far));

  /// El largo más grande de un apoyo, en largos de pata (§4.3.1).
  static const contactMax = 0.9;

  /// Cuánto se mezcla la zancada nueva: 0 al paso, 1 desde un trote
  /// franco (sin saltos en el borde).
  double fastness(double speed) {
    final r = speed.abs() / math.max(1e-6, legLength);
    final t = ((r - trotEdge) / 0.4).clamp(0.0, 1.0);
    return t * t * (3 - 2 * t);
  }

  /// Tiempo en el aire de un paso. Al paso baja con la velocidad y crece
  /// con el largo de la pata (un animal grande mueve las patas más
  /// despacio, con peso). Más rápido, lo que queda del ciclo fuera del
  /// apoyo: así la zancada larga se vuela, no se arrastra.
  double swingTimeFor(double speed) {
    final walk = walkSwingTimeFor(speed);
    final k = fastness(speed);
    if (k <= 0) return walk;
    final run = math.max(0.12, (1 - dutyFor(speed)) / cyclesFor(speed));
    return walk + (run - walk) * k;
  }

  /// El tiempo de vuelo del paso (también volando y nadando, donde las
  /// patas no galopan).
  double walkSwingTimeFor(double speed) =>
      (0.32 - 0.05 * math.min(speed / legLength, 3.0)).clamp(0.12, 0.32) *
      math.sqrt(legLength / 0.6).clamp(1.0, 1.6);

  /// Cuánto se adelanta el punto ideal de un pie (s × velocidad): lo que
  /// dura el vuelo y, corriendo, medio apoyo más (el pie pisa adelante de
  /// la cadera y despega atrás, parejo).
  double leadFor(double speed) {
    final ts = swingTimeFor(speed);
    final v = speed.abs();
    if (v < 1e-6) return ts;
    final half = 0.5 * dutyFor(speed) * strideFor(speed) / v;
    return ts + half * fastness(speed);
  }

  /// Momento del ciclo (0–1) en que pisa cada pata, por andar
  /// (§4.3.1). Patas: 0 delantera izq., 1 delantera der., 2 trasera
  /// izq., 3 trasera der.
  double touchAt(int leg) {
    if (legCount == 2) return leg == 0 ? 0 : 0.5;
    if (legCount != 4) return leg.isOdd ? 0.5 : 0;
    switch (gait) {
      case Gait.walk:
        return const [0.25, 0.75, 0.0, 0.5][leg];
      case Gait.trot when bounds:
      case Gait.gallop when bounds:
        // A saltos: las traseras juntas, después las delanteras.
        return const [0.45, 0.5, 0.0, 0.05][leg];
      case Gait.trot:
        return const [0.0, 0.5, 0.5, 0.0][leg];
      case Gait.gallop:
        // Tres tiempos, «ta-ta-tam»: una trasera, la otra trasera con la
        // delantera opuesta y la delantera que guía; después, en el aire.
        return const [0.2, 0.4, 0.0, 0.2][leg];
    }
  }

  /// Fase del ciclo (0–1) de los andares rápidos.
  double phase = 0;

  /// Apoyos de todas las patas desde que se armó.
  int get touchdowns {
    var n = 0;
    for (final f in _feet) {
      n += f.touchdowns;
    }
    return n;
  }

  List<FootState> _feet = const [];

  /// Pata que tiene que estar apoyada para que [leg] pueda levantar.
  /// Patas en orden: 0 delantera izq., 1 delantera der., 2 trasera izq.,
  /// 3 trasera der. (las bípedas solo 0 y 1).
  List<int> blockers(int leg) {
    if (legCount == 2) return _pair[leg & 1];
    if (legCount != 4) {
      // Muchas patas: los vecinos.
      return [(leg + 1) % legCount, (leg + legCount - 1) % legCount];
    }
    switch (gait) {
      case Gait.walk:
        // De a una: ninguna otra puede estar en el aire.
        return _walk[leg];
      case Gait.trot when bounds:
        return leg < 2 ? const [2, 3] : const [0, 1];
      case Gait.trot:
        // En diagonal: 0 con 3 y 1 con 2. Bloquean las de la otra diagonal.
        return leg == 0 || leg == 3 ? const [1, 2] : const [0, 3];
      case Gait.gallop:
        // Delanteras juntas y traseras juntas.
        return leg < 2 ? const [2, 3] : const [0, 1];
    }
  }

  static const _pair = [
    [1],
    [0],
  ];
  static const _walk = [
    [1, 2, 3],
    [0, 2, 3],
    [0, 1, 3],
    [0, 1, 2],
  ];
  final List<int> _order = [];

  /// Decide qué pies levantan este paso. [ideal] es el punto ideal de cada
  /// pie ya proyectado al suelo; [pickTarget] elige el apoyo final (puede
  /// corregirlo para evitar agua honda o rocas).
  void update(
    double dt,
    List<FootState> feet,
    List<Vector3> ideal,
    double speed,
    Vector3 up, {
    Vector3 Function(int leg, Vector3 ideal)? pickTarget,
    bool phased = true,
    double Function(Vector3 p)? heightOf,
  }) {
    _feet = feet;
    gait = gaitFor(speed, legLength, gait);
    final stride = strideFor(speed);
    final swing = phased ? swingTimeFor(speed) : walkSwingTimeFor(speed);
    for (var i = 0; i < feet.length; i++) {
      final f = feet[i]..advance(dt, up);
      // En vuelo, nunca bajo el suelo: la zancada larga pasa sobre lomas.
      if (heightOf != null && f.swinging && f.climb) {
        final h = heightOf(f.position);
        if (h < 0.01) f.raise(0.01 - h, up);
      }
    }
    // Trote y galope (§4.3.1): cada pata despega a su hora del ciclo, para
    // pisar en su tiempo. El paso sigue siendo por distancia.
    final was = phase;
    phase = (phase + cyclesFor(speed) * dt) % 1.0;
    if (phased && gait != Gait.walk) {
      final away = 1 - dutyFor(speed);
      // Más alto con la zancada, pero nunca más de 0,3 × la pata: más
      // arriba el pie llega a la cadera y la rodilla se dobla de golpe.
      final arc = math.min(legLength * 0.3, legLength * 0.18 + stride * 0.15);
      var any = false;
      for (var i = 0; i < feet.length; i++) {
        final f = feet[i];
        if (f.swinging) continue;
        final far = _flat(f.planted, ideal[i], up);
        final lift = (touchAt(i) - away) % 1.0;
        final crossed = was <= phase
            ? (lift > was && lift <= phase)
            : (lift > was || lift <= phase);
        // Sin moverse (gira en el lugar) no pisa por la hora: por distancia.
        if (!(crossed && far > 0.25 * stride * dutyFor(speed)) &&
            far < stride * 2.2) {
          continue;
        }
        final target = pickTarget?.call(i, ideal[i]) ?? ideal[i];
        f.lift(
          target,
          swing,
          arc,
          climb: true,
          soft: softFor(target.distanceTo(f.planted)),
        );
        any = true;
      }
      if (any || speed.abs() > 0.3 * legLength) return;
    }
    // El pie más atrasado respecto de su ideal elige primero.
    // (Orden por inserción sobre una lista fija: sin basura por paso.)
    final order = _order;
    if (order.length != feet.length) {
      order
        ..clear()
        ..addAll(List<int>.generate(feet.length, (i) => i));
    }
    for (var k = 0; k < order.length; k++) {
      order[k] = k;
    }
    for (var k = 1; k < order.length; k++) {
      final v = order[k];
      final dv = feet[v].planted.distanceToSquared(ideal[v]);
      var m = k - 1;
      while (m >= 0 &&
          feet[order[m]].planted.distanceToSquared(ideal[order[m]]) < dv) {
        order[m + 1] = order[m];
        m--;
      }
      order[m + 1] = v;
    }
    for (final i in order) {
      final f = feet[i];
      if (f.swinging) continue;
      final far = _flat(f.planted, ideal[i], up);
      // Quieta pide más: el cuerpo se mece con cada paso y, en una loma,
      // eso volvía a mover el ideal y daba pasos en el lugar sin fin.
      final still = speed.abs() < 0.05 * legLength;
      if (far < stride * (still ? 1.6 : 1)) continue;
      if (still && f.resting < 1.0) continue;
      var blocked = false;
      for (final b in blockers(i)) {
        if (b < feet.length && feet[b].swinging) {
          blocked = true;
          break;
        }
      }
      // Si se quedó muy atrás (un tirón), levanta igual: nunca arrastra.
      if (blocked && far < stride * 2.2) continue;
      final target = pickTarget?.call(i, ideal[i]) ?? ideal[i];
      f.lift(target, swing, legLength * 0.18 + far * 0.15);
    }
  }

  /// Distancia en planta de [a] a [b]: la altura del ideal es la del
  /// plano aproximado del suelo y en una loma no coincide con la real;
  /// contarla hacía dar pasos en el lugar, uno tras otro.
  static double _flat(Vector3 a, Vector3 b, Vector3 up) {
    final dx = a.x - b.x, dy = a.y - b.y, dz = a.z - b.z;
    final v = dx * up.x + dy * up.y + dz * up.z;
    return math.sqrt(math.max(0.0, dx * dx + dy * dy + dz * dz - v * v));
  }

  /// Cuántos pies van en el aire.
  static int airborne(List<FootState> feet) =>
      feet.where((f) => f.swinging).length;
}
