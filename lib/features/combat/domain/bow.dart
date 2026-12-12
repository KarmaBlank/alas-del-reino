import 'dart:math' as math;

import 'package:vector_math/vector_math.dart';

import 'posture.dart';

/// Tensar y soltar el arco (`combate.md` §5). Dart puro, a paso fijo.
class BowDraw {
  static const fullTime = 0.8, minShot = 0.2;

  /// Tensión 0–1.
  double draw = 0;
  bool drawing = false;
  bool _was = false;

  /// Avanza [dt]. [attack]: clic izquierdo mantenido; [cancel]: clic
  /// derecho. [quick]: Ojo de halcón (tensa 30 % más rápido). Devuelve la
  /// tensión del tiro si en este paso se soltó con ≥ [minShot] (gasta una
  /// flecha); null si no.
  double? step(
    double dt, {
    required bool attack,
    bool cancel = false,
    bool hasArrows = true,
    bool quick = false,
    PlayerStamina? stamina,
  }) {
    final pressed = attack && !_was;
    final released = !attack && _was;
    _was = attack;
    if (cancel && drawing) {
      drawing = false;
      draw = 0;
      return null;
    }
    // Sin estamina no se empieza a tensar (§4.1).
    if (pressed && hasArrows && (stamina?.canAct ?? true)) {
      drawing = true;
      draw = 0;
    }
    if (drawing && attack) {
      // Tensar gasta mientras; agotado, la tensión baja sola.
      stamina?.drain(PlayerStamina.bowHold, dt);
      if (stamina != null && stamina.exhausted) {
        draw = math.max(0, draw - tiredSag * dt);
      } else {
        final full = quick ? fullTime * 0.7 : fullTime;
        draw = math.min(1, draw + dt / full);
      }
    }
    if (released && drawing) {
      drawing = false;
      final d = draw;
      draw = 0;
      if (d >= minShot) {
        stamina?.spend(PlayerStamina.bowRelease);
        return d;
      }
    }
    return null;
  }

  /// Cuánto baja la tensión por segundo, agotado (§4.1).
  static const tiredSag = 1.2;

  /// Lo más que se tuerce la flecha agotado (rad, §4.1).
  static const tiredSpread = 0.04;

  /// Cuánto camina tensando (55 %).
  double get moveFactor => drawing ? 0.55 : 1;
}

/// Dónde cae una flecha (`combate.md` §18.30): qué le pasa depende de
/// lo que toca.
enum ArrowSurface {
  /// Árboles, troncos y construcciones: se clava y se puede recoger.
  wood,

  /// Piedra o roca: se rompe en astillas y desaparece.
  stone,

  /// Tierra, arena o pasto: cae y queda tirada (se recoge).
  soil,

  /// Agua: se hunde.
  water,
}

/// Una flecha en vuelo.
class Arrow {
  Arrow(this.id, this.owner, this.position, this.velocity, this.draw, this.gravity);

  final int id;

  /// Quién la disparó ('' para la PC local).
  final String owner;

  /// La posición de la punta y la velocidad (al clavarse queda la
  /// dirección con la que entró).
  final Vector3 position, velocity;
  final double draw, gravity;
  double age = 0;

  /// Clavada en madera del mundo (se recoge, `combate.md` §18.30) o en
  /// una criatura ([stuckTo], 3 s, §17.3).
  bool stuck = false;

  /// Pasó por fuego y lleva la punta encendida (`fuego.md` §1).
  bool burning = false;

  /// La criatura donde quedó clavada (null: la madera o en vuelo).
  String? stuckTo;

  /// Dónde, respecto del centro de esa criatura (lo sigue).
  final Vector3 stuckOffset = Vector3.zero();

  /// Clavada en madera: se puede recoger.
  bool get lodged => stuck && stuckTo == null;

  /// Cuánto dura clavada.
  double get stuckLife =>
      stuckTo == null ? ArrowFlight.woodStuckLife : ArrowFlight.creatureStuckLife;

  /// Cuánto se ve (1 entera, 0 desaparecida): se encoge en los últimos
  /// 0,4 s de clavada.
  double get shown => !stuck
      ? 1
      : (1 - (stuckAge - (stuckLife - 0.4)) / 0.4).clamp(0.0, 1.0);
  double stuckAge = 0;
  bool done = false;

  Map<String, Object> toJson() => {
    'i': id,
    'o': owner,
    'p': [position.x, position.y, position.z],
    'v': [velocity.x, velocity.y, velocity.z],
    'd': draw,
    'g': gravity,
    'a': age,
    if (stuck) 's': stuckAge,
    if (burning) 'f': true,
  };

  /// La flecha de [toJson] (las clavadas en criaturas no se guardan).
  static Arrow fromJson(Map<String, Object?> j) {
    Vector3 v(Object? o) {
      final l = (o as List).cast<num>();
      return Vector3(l[0].toDouble(), l[1].toDouble(), l[2].toDouble());
    }

    final a = Arrow(
      (j['i'] as num).toInt(),
      j['o'] as String,
      v(j['p']),
      v(j['v']),
      (j['d'] as num).toDouble(),
      (j['g'] as num).toDouble(),
    )
      ..age = (j['a'] as num?)?.toDouble() ?? 0
      ..burning = j['f'] == true;
    final s = j['s'] as num?;
    if (s != null) {
      a
        ..stuck = true
        ..stuckAge = s.toDouble();
    }
    return a;
  }
}

/// Algo que una flecha puede tocar: una criatura (centro y radio).
typedef ArrowTarget = ({String key, Vector3 center, double radius});

/// Una flecha tocó algo: una criatura ([key]) o el mundo ([surface]).
/// [burning]: llegó encendida.
typedef ArrowHit = ({
  Arrow arrow,
  String? key,
  Vector3 at,
  ArrowSurface? surface,
  bool burning,
});

/// Lo sólido que cruza el tramo de un paso: en qué fracción del tramo
/// (0–1) y de qué es.
typedef ArrowSolid = ({double t, ArrowSurface surface});

/// El agua de celdas en el tramo de un paso de la flecha (§18.30).
abstract final class ArrowWater {
  /// Puntos que se miran en cada tramo (a 50 u/s y 60 pasos por segundo,
  /// cada 0,14 u: no se salta una capa de agua).
  static const samples = 6;

  /// La fracción del tramo [from]–[to] donde entra en el agua (null: no
  /// entra, o ya estaba adentro al empezar).
  static double? firstWet(
      Vector3 from, Vector3 to, bool Function(Vector3 p) wet) {
    if (wet(from)) return null;
    final p = Vector3.zero();
    for (var i = 1; i <= samples; i++) {
      final k = i / samples;
      p
        ..setFrom(from)
        ..scale(1 - k)
        ..addScaled(to, k);
      if (wet(p)) return k;
    }
    return null;
  }
}

/// Un fuego que prende las flechas que pasan (`fuego.md` §5).
typedef ArrowFire = ({Vector3 center, double radius});

/// Las flechas en vuelo con su física (§5, §18.30): salida 8 + 42 ×
/// tensión² (tope 50), gravedad 7 u/s² hacia el centro del planeta y 16 s
/// de vida (tirada hacia arriba sube, se frena y vuelve a caer); tocan una
/// criatura si su recorrido del paso pasa a menos de su radio.
class ArrowFlight {
  static const gravity = 7.0, life = 16.0, maxArrows = 48;

  /// Clavada en una criatura (§17.3).
  static const creatureStuckLife = 3.0;

  /// Clavada en madera: se queda hasta que la recojas (10 min).
  static const woodStuckLife = 600.0;

  /// Cuánto entra la punta en la madera (u).
  static const woodBite = 0.04;

  /// Las clavadas en criaturas siguen su cuerpo: [centerOf] da su centro
  /// ahora (null si ya no está: se va).
  void follow(Vector3? Function(String key) centerOf) {
    for (final a in arrows) {
      final k = a.stuckTo;
      if (k == null) continue;
      final c = centerOf(k);
      if (c == null) {
        a.done = true;
        continue;
      }
      a.position
        ..setFrom(c)
        ..add(a.stuckOffset);
    }
    arrows.removeWhere((a) => a.done);
  }

  /// Recoge las clavadas en madera a ≤ [r] de [p]: cuántas.
  int pickNear(Vector3 p, double r) => pickedNear(p, r).length;

  /// Como [pickNear], pero dice cuáles (dueño e id), para mandarlo por el
  /// coop (§18.30).
  List<(String, int)> pickedNear(Vector3 p, double r) {
    final out = <(String, int)>[];
    for (final a in arrows) {
      if (a.lodged && !a.done && a.position.distanceTo(p) <= r) {
        a.done = true;
        out.add((a.owner, a.id));
      }
    }
    if (out.isNotEmpty) arrows.removeWhere((a) => a.done);
    return out;
  }

  /// La flecha [id] de [owner] (null si ya no está).
  Arrow? find(String owner, int id) {
    for (final a in arrows) {
      if (a.id == id && a.owner == owner) return a;
    }
    return null;
  }

  /// Pone la flecha de otro jugador (`coop.md`, §18.30): la de su disparo,
  /// que aquí se simula con la misma física, o la que quedó clavada. Si
  /// ya estaba, la reemplaza.
  void adopt(Arrow a) {
    arrows.removeWhere((b) => b.id == a.id && b.owner == a.owner);
    if (arrows.length >= maxArrows) arrows.removeAt(0);
    arrows.add(a);
  }

  /// Saca las flechas [ids] (dueño e id): las recogió alguien.
  int removeAll(Iterable<(String, int)> ids) {
    final set = ids.toSet();
    final before = arrows.length;
    arrows.removeWhere((a) => set.contains((a.owner, a.id)));
    return before - arrows.length;
  }

  /// Las clavadas en madera, para guardarlas (`coop.md`).
  List<Map<String, Object>> toJson() => [
        for (final a in arrows)
          if (a.lodged && !a.done) a.toJson(),
      ];

  /// Vuelve a poner las clavadas en madera de [toJson].
  void loadJson(List<Object?> list) {
    arrows.removeWhere((a) => a.lodged);
    for (final j in list.cast<Map<String, Object?>>()) {
      final a = Arrow.fromJson(j);
      arrows.add(a);
      _next = math.max(_next, a.id + 1);
    }
  }

  /// Salida de una flecha (§5): 8 + 42 × tensión² (0,2 → 9,7; 0,6 → 23;
  /// 1 → 50 u/s). Cuadrática: floja cae a pocos metros; el último tramo
  /// de la tensión es el que la hace llegar lejos y recta.
  static double speedFor(double draw) {
    final d = draw.clamp(0.0, 1.0);
    return 8 + 42 * d * d;
  }

  /// La mira que toca suelo a menos de esto (u, por el suelo desde el
  /// viajero) no es un blanco: la flecha sale hacia adelante (§5.0).
  static const aimGroundMin = 12.0;

  /// A qué apunta la flecha (§5.0). [reach]: a cuánto del ojo toca la mira
  /// (un blanco si [target], si no el suelo; [maxReach] si nada). Si solo
  /// toca suelo cerca de [player], la cámara mira al piso por encuadre
  /// (3.ª persona mira 6–12° abajo; en 1.ª una loma): antes la flecha iba
  /// ahí, a 1–2 u, fuera cual fuera la tensión. Ahora sale por el rumbo de
  /// la vista, horizontal (o hacia arriba si miras arriba), a [maxReach],
  /// y la tensión decide hasta dónde llega.
  static Vector3 aimPoint({
    required Vector3 eye,
    required Vector3 look,
    required Vector3 player,
    required double reach,
    required bool target,
    required double maxReach,
  }) {
    final at = eye + look * reach;
    if (target || reach >= maxReach) return at;
    final up = eye.normalized();
    final to = at - player;
    if ((to - up * to.dot(up)).length >= aimGroundMin) return at;
    if (look.dot(up) >= 0) return eye + look * maxReach;
    final flat = look - up * look.dot(up);
    if (flat.length2 < 1e-8) return at;
    return eye + flat.normalized() * maxReach;
  }

  /// Hacia dónde sale una flecha de [from] que apunta a [target] (§5.0):
  /// a tope se levanta lo justo para que la caída la deje en la mira
  /// (larga y recta); floja sale derecho a la mira y cae antes. La
  /// compensación va con tensión² (0,2 → 4 %, 0,6 → 36 %, 1 → toda).
  /// [gravityScale] como en [shoot].
  static Vector3 aimFor(
    Vector3 from,
    Vector3 target,
    double draw, {
    double gravityScale = 1,
  }) {
    final up = from.normalized();
    final to = target - from;
    final y = to.dot(up);
    final flat = to - up * y;
    final x = flat.length;
    if (x < 1e-3) return to.normalized();
    final v = speedFor(draw), g = gravity * gravityScale;
    final direct = math.atan2(y, x);
    // El arco bajo que pasa por el blanco; si no alcanza, el de más
    // alcance (45°).
    final v2 = v * v;
    final disc = v2 * v2 - g * (g * x * x + 2 * y * v2);
    final ballistic =
        disc < 0 ? math.pi / 4 : math.atan((v2 - math.sqrt(disc)) / (g * x));
    final k = draw.clamp(0.0, 1.0);
    final angle = direct + (ballistic - direct) * k * k;
    return (flat / x) * math.cos(angle) + up * math.sin(angle);
  }

  /// Daño de una flecha (§5): 3 + 11 × tensión, tope 14.
  static double damageFor(double draw) => math.min(14, 3 + 11 * draw);

  /// Radio con el que una flecha toca a una criatura de [size].
  static double targetRadius(double size) => 0.4 + 0.5 * size;

  final List<Arrow> arrows = [];
  int _next = 0;

  /// Dispara desde [from] hacia [dir] (normalizado). [gravityScale]: 0,5
  /// con el Ojo de halcón. Con [maxArrows] en vuelo, se va la más vieja.
  Arrow shoot(
    Vector3 from,
    Vector3 dir,
    double draw, {
    String owner = '',
    double gravityScale = 1,
  }) {
    if (arrows.length >= maxArrows) arrows.removeAt(0);
    final a = Arrow(
      _next++,
      owner,
      from.clone(),
      dir.normalized() * speedFor(draw),
      draw,
      gravity * gravityScale,
    );
    arrows.add(a);
    return a;
  }

  final Vector3 _prev = Vector3.zero(), _seg = Vector3.zero();

  /// Avanza [dt]. [ground]: radio del suelo bajo una dirección (desde el
  /// centro del planeta); [groundKind]: de qué es ese suelo (tierra si no
  /// se dice). [solid]: lo sólido del mundo que cruza el tramo de un paso
  /// (árboles, piedras, construcciones). [fires]: lo que las prende al
  /// pasar. Devuelve lo que tocaron en este paso (§18.30):
  ///
  /// - criatura: se clava en ella y la sigue 3 s;
  /// - madera: se clava y queda hasta que la recojas ([pickNear]);
  /// - piedra: se rompe (termina);
  /// - tierra: cae (termina; quien llama la deja tirada en el mundo);
  /// - agua: se hunde (termina).
  List<ArrowHit> step(
    double dt, {
    required double Function(Vector3 dir) ground,
    ArrowSurface Function(Vector3 dir)? groundKind,
    ArrowSolid? Function(Vector3 from, Vector3 to)? solid,
    List<ArrowTarget> targets = const [],
    Iterable<ArrowFire> fires = const [],
  }) {
    final hits = <ArrowHit>[];
    for (final a in arrows) {
      if (a.done) continue;
      if (a.stuck) {
        a.stuckAge += dt;
        if (a.stuckAge >= a.stuckLife) a.done = true;
        continue;
      }
      a.age += dt;
      if (a.age >= life) {
        a.done = true;
        continue;
      }
      _prev.setFrom(a.position);
      final up = a.position.normalized();
      a.velocity.addScaled(up, -a.gravity * dt);
      a.position.addScaled(a.velocity, dt);
      _seg
        ..setFrom(a.position)
        ..sub(_prev);
      final len2 = _seg.length2;
      double along(Vector3 c) => len2 < 1e-12
          ? 0.0
          : ((c - _prev).dot(_seg) / len2).clamp(0.0, 1.0);
      // El fuego la prende al pasar (`fuego.md` §1).
      if (!a.burning) {
        for (final f in fires) {
          if ((_prev + _seg * along(f.center)).distanceTo(f.center) <=
              f.radius) {
            a.burning = true;
            break;
          }
        }
      }
      // Criaturas: el segmento del paso contra su esfera.
      String? hitKey;
      var best = double.infinity;
      for (final t in targets) {
        final k = along(t.center);
        final closest = _prev + _seg * k;
        if (closest.distanceTo(t.center) <= t.radius && k < best) {
          best = k;
          hitKey = t.key;
        }
      }
      // Lo sólido del mundo, si está antes que la criatura.
      final wall = solid?.call(_prev, a.position);
      if (wall != null && wall.t < best) {
        final dir = _seg.normalized();
        final at = _prev + _seg * wall.t;
        if (wall.surface == ArrowSurface.wood) {
          at.addScaled(dir, woodBite);
          a
            ..stuck = true
            ..position.setFrom(at);
        } else {
          a
            ..done = true
            ..position.setFrom(at);
        }
        hits.add((
          arrow: a,
          key: null,
          at: at,
          surface: wall.surface,
          burning: a.burning,
        ));
        continue;
      }
      if (hitKey != null) {
        // Se clava en la criatura y la sigue (§17.3). La esfera de
        // acierto es más grande que el cuerpo: la punta entra hasta el
        // 45 % del radio (sin pasar del punto más cercano al centro) para
        // no quedar flotando (§18.17).
        final t = targets.firstWhere((t) => t.key == hitKey);
        final center = t.center;
        final dir = _seg.normalized();
        final entry = _prev + _seg * best;
        final inward = math.max(0.0, (center - entry).dot(dir));
        final at = entry + dir * math.min(inward, t.radius * 0.45);
        a
          ..stuck = true
          ..stuckTo = hitKey
          ..position.setFrom(at);
        a.stuckOffset
          ..setFrom(at)
          ..sub(center);
        hits.add((
          arrow: a,
          key: hitKey,
          at: at,
          surface: null,
          burning: a.burning,
        ));
        continue;
      }
      // El suelo: según de qué es.
      final dir = a.position.normalized();
      final g = ground(dir);
      if (a.position.length <= g) {
        a.position.setFrom(dir * g);
        var kind = groundKind?.call(dir) ?? ArrowSurface.soil;
        // El suelo no es madera: si dicen madera, cae como en tierra.
        if (kind == ArrowSurface.wood) kind = ArrowSurface.soil;
        a.done = true;
        hits.add((
          arrow: a,
          key: null,
          at: a.position.clone(),
          surface: kind,
          burning: a.burning,
        ));
      }
    }
    arrows.removeWhere((a) => a.done);
    return hits;
  }
}
