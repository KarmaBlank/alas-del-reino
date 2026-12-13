import 'dart:math' as math;

import 'package:vector_math/vector_math.dart';

import 'dig_caves.dart';
import 'dig_ops.dart';

/// Lo que adorna la sala del fondo de una cueva (`picar.md` §15.3): la
/// poza, la cascada y dónde van las flores de cueva. Sale solo de la
/// esfera de la sala (que sale de la semilla): igual en todas las PCs,
/// sin guardar nada. Dart puro.
class CavernDecor {
  CavernDecor._(this.hall, this.pool, this.fall, this.fallWidth, this.flowers);

  /// La esfera de la sala.
  final DigOp hall;

  /// La poza: centro (a [poolLevel] sobre el piso) y radio; null si la
  /// sala no tiene.
  final ({Vector3 center, double radius})? pool;

  /// La cascada: de arriba (en la pared) hasta la poza; vacía si no hay.
  final List<Vector3> fall;
  final double fallWidth;

  /// Dónde va cada flor de cueva (su pie, sobre el piso de la sala) y
  /// hacia dónde mira (hacia el centro de la sala).
  final List<({Vector3 at, Vector3 up})> flowers;

  /// Una esfera más grande que esto es una sala (los túneles llegan a
  /// [DigCaves.maxRadius]; la sala más chica, 1,2 × 1,7 = 2,04).
  static const hallFrom = 1.95;

  /// Salas con poza.
  static const poolOdds = 0.7;

  /// La poza, sobre el piso de la sala: × el medio alto (en una sala de
  /// 6 × 4 u, 0,4 u de hondo al medio y 2,6 u de radio: ~0,44 del ancho;
  /// con 0,22 llenaba dos tercios del piso y desde la orilla de la sala
  /// no se la veía entera).
  static const poolLevel = 0.1;

  /// El disco de la poza llega a esto × donde el agua toca la roca: la
  /// orilla se funde antes (`cave_pool.fmat`) y el corte con la piedra
  /// queda casi transparente (con 1,04 se leía un disco recortado).
  static const poolReach = 1.1;

  /// La cascada cae del techo a esta distancia del eje (× el ancho):
  /// adentro de la poza, cerca de su orilla.
  static const fallAcross = 0.36;

  /// Lo que la cascada nace adentro de la roca del techo (u): sale de
  /// una grieta.
  static const fallTuck = 0.3;

  /// Ancho de la cascada (u).
  static const minFallWidth = 0.9, maxFallWidth = 1.4;

  /// Flores por sala.
  static const minFlowers = 6, maxFlowers = 10;

  /// Si [op] es la sala de una cueva (las esferas de paso de las bocas
  /// grandes y los barrancos, con fuerza [DigCaves.passage], no).
  static bool isHall(DigOp op) =>
      op.kind == DigOpKind.carve && op.radius > hallFrom && op.amount == 0;

  /// Cuánto se aparta la cascada (rad, a cada lado) de quedar justo
  /// enfrente de la entrada.
  static const fallSpread = 0.6;

  /// Hacia dónde entra el túnel a la sala [hall] (horizontal, desde su
  /// centro): la primera esfera del túnel antes de la sala, en [natural]
  /// (las esferas de las cuevas en orden), que queda fuera de ella. Null
  /// si no se halla.
  static Vector3? entranceOf(List<DigOp> natural, DigOp hall) {
    final i = natural.indexOf(hall);
    if (i < 0) return null;
    final up = hall.center.normalized();
    for (var k = i - 1; k >= 0 && k >= i - 40; k--) {
      final o = natural[k];
      if (isHall(o)) break;
      if (o.center.distanceTo(hall.center) < hall.radius + 0.3) continue;
      final dir = o.center - hall.center;
      dir.sub(up * dir.dot(up));
      if (dir.length2 < 1e-6) return null;
      return dir..normalize();
    }
    return null;
  }

  /// El adorno de la sala [hall]. Con [entrance] (de [entranceOf]) la
  /// cascada cae enfrente de la entrada (± [fallSpread]): se la ve al
  /// entrar, al otro lado de la sala. Las flores no dependen de ella.
  /// Hacia dónde cae la cascada de [hall] desde el eje (horizontal), o
  /// null si la sala no tiene poza: lo mismo que usa [of], para que la
  /// forma de la sala ([DigCaves.hallShape]) no la tape.
  static Vector3? fallOut(DigOp hall, {Vector3? entrance}) {
    final r = math.Random(hashOf(hall.center));
    if (r.nextDouble() >= poolOdds) return null;
    final (e1, e2) = axes(hall.center.normalized());
    return _out(r.nextDouble() * 2 * math.pi, e1, e2, entrance);
  }

  static Vector3 _out(double a, Vector3 e1, Vector3 e2, Vector3? entrance) {
    if (entrance == null) return e1 * math.cos(a) + e2 * math.sin(a);
    // Enfrente de la entrada, corrida al azar hasta ± fallSpread.
    final b = math.atan2(-entrance.dot(e2), -entrance.dot(e1)) +
        (a / math.pi - 1) * fallSpread;
    return e1 * math.cos(b) + e2 * math.sin(b);
  }

  /// Las operaciones de la forma de [hall] ([DigCaves.hallShape]): las que
  /// le siguen en [natural] cerca de ella.
  static List<DigOp> shapeOf(List<DigOp> natural, DigOp hall) {
    final i = natural.indexOf(hall);
    final out = <DigOp>[];
    if (i < 0) return out;
    final near = hall.radius * 1.4;
    for (var k = i + 1; k < natural.length; k++) {
      final o = natural[k];
      if (isHall(o) || o.center.distanceTo(hall.center) > near) break;
      out.add(o);
    }
    return out;
  }

  static CavernDecor of(DigOp hall,
      {Vector3? entrance, List<DigOp> shape = const []}) {
    final r = math.Random(hashOf(hall.center));
    final c = hall.center;
    // A lo ancho y de alto: la caverna es un elipsoide aplanado.
    final big = hall.radius, tall = hall.rise;
    final up = c.normalized();
    final (e1, e2) = axes(up);
    final bottom = c - up * tall;
    double wall(double h) =>
        big / tall * math.sqrt(math.max(0.0, 2 * tall * h - h * h));
    final hasPool = r.nextDouble() < poolOdds;
    ({Vector3 center, double radius})? pool;
    final fall = <Vector3>[];
    var width = 0.0;
    if (hasPool) {
      final level = poolLevel * tall;
      pool = (center: bottom + up * level, radius: wall(level) * poolReach);
      // La cascada cae a plomo desde una grieta del techo hasta la poza,
      // cerca de su orilla (en una sala de 4 u, ~6,6 u de caída).
      final out = _out(r.nextDouble() * 2 * math.pi, e1, e2, entrance);
      width = minFallWidth + (maxFallWidth - minFallWidth) * r.nextDouble();
      const rows = 14;
      final across = fallAcross * big;
      final top = tall + hall.drop(across) + fallTuck;
      for (var i = 0; i <= rows; i++) {
        final h = top + (level - top) * (i / rows);
        fall.add(bottom + up * h + out * across);
      }
    }
    // Las flores: en el piso, alrededor de la poza (fuera del agua).
    final n = minFlowers + r.nextInt(maxFlowers - minFlowers + 1);
    final flowers = <({Vector3 at, Vector3 up})>[];
    final inner = pool == null ? big * 0.2 : pool.radius * 1.1;
    final outer = big * 0.84;
    // Las columnas de la sala (sumas): ninguna flor adentro.
    final columns = [
      for (final o in shape)
        if (o.kind == DigOpKind.add) o,
    ];
    for (var k = 0, tries = 0; k < n && tries < n * 4; tries++) {
      final a = r.nextDouble() * 2 * math.pi;
      final rho = inner + (outer - inner) * r.nextDouble();
      final h = tall - hall.drop(rho);
      final onWall =
          bottom + up * h + (e1 * math.cos(a) + e2 * math.sin(a)) * rho;
      // Apenas hacia adentro (que el pie no quede en la piedra).
      final at = onWall + (c - onWall) * 0.02;
      if (columns.any((o) => o.center.distanceTo(at) < o.radius + 0.3)) {
        continue;
      }
      // Derecha sobre la pared (su normal hacia adentro): en la caverna
      // aplanada, hacia el centro quedaba muy tumbada en la orilla.
      final rel = at - c;
      final v = rel.dot(up);
      final out = (rel - up * v) / (big * big) + up * (v / (tall * tall));
      flowers.add((at: at, up: -out..normalize()));
      k++;
    }
    return CavernDecor._(hall, pool, fall, width, flowers);
  }

  /// Dos ejes tangentes a [up].
  static (Vector3, Vector3) axes(Vector3 up) {
    final helper = up.y.abs() < 0.9 ? Vector3(0, 1, 0) : Vector3(1, 0, 0);
    final e1 = up.cross(helper)..normalize();
    final e2 = up.cross(e1)..normalize();
    return (e1, e2);
  }

  /// Semilla de una esfera: su centro a 1 cm (no depende del orden).
  static int hashOf(Vector3 c) {
    var h = 0x51ED270B;
    for (final x in [c.x, c.y, c.z]) {
      h = (h * 31 + (x * 100).round()) & 0x3FFFFFFF;
    }
    return h;
  }

  /// Si alguna operación de [carved] (lo que picó o sumó el jugador)
  /// toca la sala: su agua se va (§15.3).
  bool touchedBy(Iterable<DigOp> carved) {
    for (final o in carved) {
      if (hall.carveDistance(o.x, o.y, o.z) < o.radius) return true;
    }
    return false;
  }
}
