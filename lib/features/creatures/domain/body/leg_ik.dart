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
  double _t = 0, _duration = 0.2, _arc = 0.1;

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
  void lift(Vector3 target, double duration, double arc) {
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
    if (!_swinging) return;
    _t += dt / _duration;
    if (_t >= 1) {
      planted.setFrom(to);
      _swinging = false;
      return;
    }
    // Suave al despegar y al llegar; arco senoidal.
    final s = _t * _t * (3 - 2 * _t);
    _swingPos
      ..setFrom(from)
      ..scale(1 - s)
      ..addScaled(to, s)
      ..addScaled(up, math.sin(_t * math.pi) * _arc);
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

  /// Largo de paso con el que un pie levanta.
  double strideFor(double speed) =>
      legLength * (0.45 + 0.25 * math.min(speed / legLength, 3.0));

  /// Tiempo en el aire de un paso: baja con la velocidad y crece con el
  /// largo de la pata (un animal grande mueve las patas más despacio, con
  /// peso; si no, la pata «salta» de un cuadro a otro al galope).
  double swingTimeFor(double speed) =>
      (0.32 - 0.05 * math.min(speed / legLength, 3.0)).clamp(0.12, 0.32) *
      math.sqrt(legLength / 0.6).clamp(1.0, 1.6);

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
  }) {
    gait = gaitFor(speed, legLength, gait);
    final stride = strideFor(speed);
    final swing = swingTimeFor(speed);
    for (var i = 0; i < feet.length; i++) {
      feet[i].advance(dt, up);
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
      final far = f.planted.distanceTo(ideal[i]);
      if (far < stride) continue;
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

  /// Cuántos pies van en el aire.
  static int airborne(List<FootState> feet) =>
      feet.where((f) => f.swinging).length;
}
