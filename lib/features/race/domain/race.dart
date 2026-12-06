import 'dart:math' as math;

import 'package:vector_math/vector_math.dart';

/// Un aro de viento (`coop_loop.md` §3): se pasa cruzando su plano por
/// dentro.
class RaceRing {
  RaceRing(this.center, this.normal);

  final Vector3 center;

  /// Hacia dónde se cruza (sentido de la carrera).
  final Vector3 normal;

  /// Radio del aro. Generoso: el ave mide 2–4 u de punta a punta.
  static const radius = 4.5;
}

/// Un circuito cerrado de aros alrededor de un punto de salida. Sale solo
/// de la salida, el frente y el terreno: con el mismo planeta, todos
/// arman el mismo circuito.
class RaceCourse {
  RaceCourse._(this.rings, this.start, this.forward);

  /// Un circuito ya armado (las carreras de tierra y agua,
  /// `carreras_tierra_agua.md` §2).
  RaceCourse.custom(this.rings, this.start, this.forward);

  final List<RaceRing> rings;

  /// Centro de la línea de salida (en el aire) y hacia dónde se sale.
  final Vector3 start;
  final Vector3 forward;

  static const ringCount = 10;

  /// Largo del circuito: un óvalo de ~600 × 350 u con curvas en S, a
  /// 12–24 u sobre el suelo: ~150 u entre aros y algo más de un minuto
  /// volando. Con 150 × 90 las carreras eran muy cortas (pedido del dueño).
  static const length = 600.0, width = 350.0;

  /// Qué tan arriba va cada aro (0 abajo, 1 en las nubes); el 0 es la
  /// salida. Sube, cruza las nubes, picada; otra vez; y baja a la meta.
  static const climb = [0.0, 0.0, 0.5, 1.0, 1.0, 0.0, 0.0, 1.0, 1.0, 0.4, 0.0];

  /// Altura de la salida sobre el suelo.
  static const startHeight = 14.0;

  /// [groundRadius]: distancia del centro del planeta al suelo en esa
  /// dirección (normalizada).
  factory RaceCourse.around({
    required Vector3 position,
    required Vector3 forward,
    required double Function(Vector3 dir) groundRadius,
    double? cloudRadius,
  }) {
    final up = position.normalized();
    final f = (forward - up * forward.dot(up)).normalized();
    final r = up.cross(f)..normalize();
    final base = position.length;

    // Un punto del óvalo en el plano tangente: a = 0 es la salida.
    // Sale hacia adelante (la tangente en a = 0 es [f]) y el óvalo se
    // abre hacia la derecha.
    Vector3 flat(double a) =>
        up * base +
        f * (width / 2 * math.sin(a) + 60 * math.sin(3 * a)) +
        r * (length / 2 * (1 - math.cos(a)));

    // Lo sube sobre el suelo más alto de alrededor (sin aros en la roca).
    Vector3 lift(Vector3 p, double height) {
      final dir = p.normalized();
      final side = dir.cross(f).normalized();
      var ground = groundRadius(dir);
      for (final o in [f * 8, f * -8, side * 8, side * -8]) {
        ground = math.max(ground, groundRadius((p + o).normalized()));
      }
      return dir * (ground + height);
    }

    double heightAt(double a) => 18 + 6 * math.sin(2 * a + 1);

    // Montaña rusa (pedido del dueño): con nubes, el circuito sube a la
    // capa de nubes, la cruza y baja en picada, dos veces.
    double level(double a) {
      final u = (a / (2 * math.pi) * ringCount).clamp(0.0, ringCount * 1.0);
      final i = u.floor().clamp(0, ringCount - 1);
      final k = u - i;
      final s = k * k * (3 - 2 * k);
      return climb[i] * (1 - s) + climb[i + 1] * s;
    }

    Vector3 at(double a) {
      final low = lift(flat(a), heightAt(a));
      final cloud = cloudRadius;
      if (cloud == null) return low;
      final l = level(a);
      if (l <= 0) return low;
      final high = math.max(cloud, low.length + 30);
      return low.normalized() * (low.length + (high - low.length) * l);
    }

    final rings = <RaceRing>[];
    for (var k = 1; k <= ringCount; k++) {
      final a = 2 * math.pi * k / ringCount;
      final c = at(a);
      final tangent = (at(a + 0.02) - at(a - 0.02))..normalize();
      rings.add(RaceRing(c, tangent));
    }
    final start = lift(flat(0), startHeight);
    return RaceCourse._(rings, start, f);
  }

  /// Dónde va el jugador [slot] en la línea de salida (de a dos, uno al
  /// lado del otro, detrás de la línea).
  Vector3 slot(int slot) {
    final up = start.normalized();
    final r = up.cross(forward)..normalize();
    final side = (slot.isEven ? -1 : 1) * 3.0;
    final back = 4.0 + 5.0 * (slot ~/ 2);
    return start + r * side - forward * back;
  }

  /// Si ir de [from] a [to] cruza el plano del aro [i] por dentro (en
  /// cualquier sentido: volver a pasarlo no cuesta nada y así nunca se
  /// pierde un aro bien pasado). Con un margen de 30 % sobre el radio,
  /// porque el ave es ancha.
  bool crosses(int i, Vector3 from, Vector3 to) {
    final ring = rings[i];
    final s0 = (from - ring.center).dot(ring.normal);
    final s1 = (to - ring.center).dot(ring.normal);
    if (s0 == s1 || (s0 > 0) == (s1 > 0) && s0 != 0 && s1 != 0) return false;
    final t = s0 / (s0 - s1);
    final hit = from + (to - from) * t;
    return hit.distanceTo(ring.center) <= RaceRing.radius * 1.3;
  }
}

/// El avance de un jugador: qué aro le toca y sus tiempos.
class RaceProgress {
  RaceProgress(this.course);

  final RaceCourse course;

  /// El próximo aro (== cantidad de aros: terminó).
  int next = 0;

  /// Tiempo al pasar cada aro (segundos desde la largada).
  final List<double> splits = [];

  bool get finished => next >= course.rings.length;
  double? get finishTime => finished ? splits.last : null;

  /// Se movió de [from] a [to] en el tiempo [time] de carrera. Devuelve
  /// el aro que pasó, o `null`. Saltarse un aro no descalifica: hay que
  /// volver a él (los de más adelante no cuentan).
  int? advance(Vector3 from, Vector3 to, double time) {
    if (finished) return null;
    if (!course.crosses(next, from, to)) return null;
    splits.add(time);
    return next++;
  }

  /// Distancia al próximo aro (para ordenar a los que van en el mismo).
  double distanceToNext(Vector3 at) =>
      finished ? 0 : at.distanceTo(course.rings[next].center);
}

/// Reglas de la carrera (`coop_loop.md` §3): impulso al pasar un aro, más
/// para el último (ayuda suave), y rebufo detrás de otro.
abstract final class RaceRules {
  /// Rapidez que da pasar un aro (u/s).
  static const ringBoost = 4.0;

  /// Extra para el que va último (si hay más de uno corriendo).
  static const lastBoost = 2.5;

  static double boostFor({required int place, required int racers}) =>
      ringBoost + (racers > 1 && place == racers ? lastBoost : 0);

  /// Rebufo: hasta este largo detrás de otro.
  static const draftRange = 14.0;

  /// Aceleración máxima del rebufo (u/s²), pegado detrás.
  static const draftAccel = 4.0;

  /// Aceleración por ir detrás de alguno de [others], volando hacia
  /// [forward] desde [me]: más fuerte cuanto más cerca y más alineado.
  static double draft(Vector3 me, Vector3 forward, Iterable<Vector3> others) {
    var best = 0.0;
    for (final o in others) {
      final d = o - me;
      final dist = d.length;
      if (dist < 1.5 || dist > draftRange) continue;
      final align = d.dot(forward) / dist;
      if (align < 0.85) continue;
      final strength = (1 - dist / draftRange) * (align - 0.85) / 0.15;
      best = math.max(best, strength);
    }
    return draftAccel * best.clamp(0.0, 1.0);
  }

  /// El lugar (1 = primero) de quien lleva [next] aros y está a [dist] del
  /// próximo, entre [others] (aros, distancia). Los que terminaron se
  /// ordenan aparte por tiempo.
  /// Segundos que se espera a los demás después de que llega el primero
  /// (pedido del dueño): después quedan en el lugar que iban.
  static const cutoff = 20.0;

  /// El orden final: los que llegaron por tiempo y detrás los que no,
  /// por aros pasados y distancia al siguiente. Devuelve los índices.
  static List<int> standings(
      List<({double? time, int next, double dist})> racers) {
    final order = List.generate(racers.length, (i) => i);
    order.sort((ia, ib) {
      final a = racers[ia], b = racers[ib];
      final ta = a.time, tb = b.time;
      if (ta != null && tb != null) return ta.compareTo(tb);
      if (ta != null) return -1;
      if (tb != null) return 1;
      if (a.next != b.next) return b.next.compareTo(a.next);
      return a.dist.compareTo(b.dist);
    });
    return order;
  }

  static int placeOf(
    ({int next, double dist}) me,
    Iterable<({int next, double dist})> others,
  ) {
    var place = 1;
    for (final o in others) {
      if (o.next > me.next || (o.next == me.next && o.dist < me.dist)) {
        place++;
      }
    }
    return place;
  }
}

/// Cuenta regresiva: «3», «2», «1», «¡Ya!» (y nada después de 1 s).
String? countdownLabel(double secondsToStart) {
  if (secondsToStart > 3) return null;
  if (secondsToStart > 0) return '${secondsToStart.ceil()}';
  if (secondsToStart > -1) return '¡Ya!';
  return null;
}

/// «1:05,3»
String formatRaceTime(double seconds) {
  final s = math.max(0.0, seconds);
  final m = s ~/ 60;
  final rest = s - m * 60;
  final whole = rest.floor();
  final tenth = ((rest - whole) * 10).floor();
  return '$m:${whole.toString().padLeft(2, '0')},$tenth';
}

/// Poderes de las plumas (`coop_loop.md` §3). En broma: nada te tira del
/// ave ni te hace perder aros.
enum RacePower {
  /// Soplo hacia adelante: empuja de lado al primero que alcanza.
  gust('Ráfaga'),

  /// Una nube detrás: quien la cruza va más lento y ve borroso.
  fog('Neblina'),

  /// Un remolino al que va justo adelante: lo hace girar y frena un poco.
  whirl('Remolino'),

  /// Te protege del siguiente poder o aletazo.
  shield('Escudo de viento'),

  /// Un impulso para ti.
  tailwind('Viento a favor');

  const RacePower(this.label);
  final String label;
}

/// Plumas de poder y efectos (`coop_loop.md` §3).
abstract final class RacePowers {
  /// Cuánto frena un golpe como máximo (fracción de la rapidez) y cuánto
  /// dura la neblina.
  static const slowdown = 0.3;
  static const fogSeconds = 1.5;
  static const fogRadius = 5.0;
  static const fogLife = 8.0;

  /// Empujón de lado (u/s al empezar; se apaga en ~0,5 s).
  /// Empujón inicial (u/s) y cuánto se apaga por segundo: corre ~8 u de
  /// lado (antes 1,5 u: casi no se notaba).
  static const pushSpeed = 24.0, pushDecay = 3.0;

  /// Impulso del viento a favor (u/s).
  static const tailwindBoost = 6.0;

  /// Giro del remolino (rad).
  static const whirlTurn = 0.7;

  /// Alcance de la ráfaga y del aletazo.
  // Más alcance (pedido del dueño: «no le alcanza»): a la velocidad de
  // carrera 40 u era menos de 2 s y la posición del otro llega atrasada.
  static const gustRange = 120.0;
  // 14 u: la posición del otro llega atrasada por el ping, y «pegados» en
  // una pantalla son varios metros en la otra (pedido del dueño).
  static const slapRange = 14.0;
  static const slapCooldown = 6.0;

  /// Radio para tomar una pluma.
  static const pickRadius = 6.0;

  /// Si al ir de [from] a [to] en un cuadro pasaste a menos de
  /// [pickRadius] de la pluma [at] (a toda velocidad un cuadro salta
  /// metros: no basta con mirar dónde quedaste).
  static bool passes(Vector3 at, Vector3 from, Vector3 to) {
    final d = to - from;
    final len2 = d.length2;
    final t = len2 < 1e-9 ? 0.0 : ((at - from).dot(d) / len2).clamp(0.0, 1.0);
    return (from + d * t).distanceTo(at) <= pickRadius;
  }

  /// Separación de las plumas de una fila.
  static const featherGap = 7.0;

  /// Las plumas del circuito: una entre cada par de aros, corrida a un
  /// costado de la línea (hay que desviarse un poco para tomarla).
  static List<Vector3> feathersOf(RaceCourse course) {
    final out = <Vector3>[];
    final rings = course.rings;
    for (var i = 1; i < rings.length; i++) {
      final a = rings[i - 1].center, b = rings[i].center;
      final mid = (a + b) * 0.5;
      final up = mid.normalized();
      final along = (b - a).normalized();
      final side = up.cross(along)..normalize();
      // Una fila de tres cruzando la ruta (como una puerta): pasando
      // derecho al próximo aro siempre tomas una.
      for (final k in const [-1, 0, 1]) {
        out.add(mid + side * (k * featherGap));
      }
    }
    return out;
  }

  /// Qué poder te toca según tu lugar (`coop_loop.md` §3, «justo»): el
  /// primero saca más escudos, el último más impulsos. [roll] en [0, 1).
  static RacePower draw({
    required int place,
    required int racers,
    required double roll,
  }) {
    // 0 = va primero, 1 = va último.
    final behind = racers <= 1 ? 0.5 : (place - 1) / (racers - 1);
    final weights = <RacePower, double>{
      RacePower.gust: 1.0,
      RacePower.fog: 1.0,
      RacePower.whirl: 0.4 + 0.8 * behind,
      RacePower.shield: 1.6 - 1.2 * behind,
      RacePower.tailwind: 0.4 + 1.6 * behind,
    };
    final total = weights.values.fold(0.0, (a, b) => a + b);
    var x = roll.clamp(0.0, 0.999999) * total;
    for (final e in weights.entries) {
      if (x < e.value) return e.key;
      x -= e.value;
    }
    return RacePower.tailwind;
  }

  /// El primero de [others] (id, posición) que alcanza una ráfaga lanzada
  /// desde [me] hacia [forward]: adelante, en un cono, el más cercano.
  static int? gustTarget(
    Vector3 me,
    Vector3 forward,
    Iterable<(int, Vector3)> others,
  ) {
    int? best;
    var bestDist = double.infinity;
    for (final (id, at) in others) {
      final d = at - me;
      final dist = d.length;
      if (dist < 0.5 || dist > gustRange) continue;
      if (d.dot(forward) / dist < 0.4) continue;
      if (dist < bestDist) {
        bestDist = dist;
        best = id;
      }
    }
    return best;
  }

  /// El más cercano a menos de [slapRange] (aletazo).
  static int? slapTarget(Vector3 me, Iterable<(int, Vector3)> others) {
    int? best;
    var bestDist = slapRange;
    for (final (id, at) in others) {
      final dist = at.distanceTo(me);
      if (dist < bestDist) {
        bestDist = dist;
        best = id;
      }
    }
    return best;
  }

  /// Hacia dónde empujar a quien está en [target] desde [from]: de lado
  /// (en el plano del suelo), alejándolo.
  static Vector3 pushDirection(Vector3 from, Vector3 target) {
    final up = target.normalized();
    final d = target - from;
    final flat = d - up * d.dot(up);
    return flat.length2 < 1e-6 ? Vector3.zero() : flat.normalized();
  }
}

/// La vuelta grabada para el fantasma (`coop_loop.md` §3): dónde iba el
/// ave y hacia dónde miraba cada [step] segundos desde la largada.
class RaceGhost {
  RaceGhost();

  static const step = 0.1;

  final List<Vector3> _at = [];
  final List<Vector3> _forward = [];

  /// Tiempo final de la vuelta (null mientras se graba).
  double? time;

  bool get isEmpty => _at.isEmpty;
  double get duration => (_at.length - 1).clamp(0, 1 << 30) * step;

  /// Graba hasta [t] (s desde la largada), repitiendo la última posición
  /// si un cuadro largo se saltó muestras.
  void record(double t, Vector3 at, Vector3 forward) {
    while (_at.length * step <= t) {
      _at.add(at.clone());
      _forward.add(forward.clone());
    }
  }

  /// Dónde iba en [t]: interpola entre muestras; null si no hay vuelta.
  ({Vector3 at, Vector3 forward})? sample(double t) {
    if (_at.isEmpty) return null;
    final x = (t / step).clamp(0.0, (_at.length - 1).toDouble());
    final i = x.floor(), j = math.min(i + 1, _at.length - 1);
    final k = x - i;
    final f = _forward[i] * (1 - k) + _forward[j] * k;
    return (
      at: _at[i] * (1 - k) + _at[j] * k,
      forward: f.length2 > 1e-8 ? f.normalized() : _forward[i].clone(),
    );
  }
}
