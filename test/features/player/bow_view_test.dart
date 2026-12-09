import 'dart:math' as math;

import 'package:alas_del_reino/features/player/presentation/hand_view.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:vector_math/vector_math.dart';

/// `combate.md` §18.18: el arco en la vista, medido en la pantalla
/// (1456 × 819, campo vertical de 50°).
void main() {
  const w = 1456.0, h = 819.0;
  final f = (h / 2) / math.tan(25 * math.pi / 180);
  Vector2 screen(Vector3 p) =>
      Vector2(w / 2 + f * p.x / p.z, h / 2 - f * p.y / p.z);
  final cross = Vector2(w / 2, h / 2);

  /// Distancia en pantalla del punto [p] a la línea por [a] y [b].
  double toLine(Vector2 p, Vector2 a, Vector2 b) {
    final d = b - a;
    return ((p - a).cross(d) / d.length).abs();
  }

  /// Distancia en pantalla de [p] al brazo de arriba (polilínea).
  double toLimb(Vector2 p, List<Vector3> limb) {
    var best = double.infinity;
    for (var k = 0; k + 1 < limb.length; k++) {
      final a = screen(limb[k]), b = screen(limb[k + 1]);
      final ab = b - a;
      final t = ((p - a).dot(ab) / ab.length2).clamp(0.0, 1.0);
      best = math.min(best, (a + ab * t - p).length);
    }
    return best;
  }

  test('alzado: casi vertical a la izquierda, a la altura de la mira, entero',
      () {
    for (final d in [0.0, 0.5, 1.0]) {
      final l = HandView.bowLayout(d, raise: 1);
      final tall = (screen(l.tipDown).y - screen(l.tipUp).y).abs();
      expect(tall / h, inInclusiveRange(0.55, 0.9), reason: 'd $d');
      // La empuñadura un poco abajo y a la izquierda de la mira.
      final grip = screen(l.fist);
      expect(grip.x, inInclusiveRange(w / 2 - 60, w / 2 - 5), reason: 'd $d');
      expect(grip.y, inInclusiveRange(h / 2 + 20, h / 2 + 90), reason: 'd $d');
      // Las dos palas enteras en pantalla.
      for (final p in [l.tipUp, l.tipDown]) {
        final q = screen(p);
        expect(q.x, inInclusiveRange(0, w), reason: 'd $d');
        expect(q.y, inInclusiveRange(0, h), reason: 'd $d');
      }
      // La de arriba sube más que la mira, a su izquierda, sin taparla.
      final top = screen(l.tipUp);
      expect(top.y, lessThan(h / 2 - 60), reason: 'd $d');
      expect(top.x, lessThan(w / 2 - 40), reason: 'd $d');
      expect(toLimb(cross, l.limbUp), greaterThan(20), reason: 'd $d');
    }
  });

  test('en reposo: abajo a la izquierda, más lejos, de perfil y sin flecha',
      () {
    final low = HandView.bowLayout(0), up = HandView.bowLayout(1);
    final a = screen(low.fist), b = screen(up.fist);
    expect(a.x, lessThan(b.x - 60));
    expect(a.y, greaterThan(b.y));
    // Al tensar se acerca.
    expect(low.fist.z, greaterThan(up.fist.z + 0.05));
    // Entero en pantalla y de perfil: la cuerda recta, apartada de la
    // empuñadura (se lee la D).
    for (final p in [low.tipUp, low.fist]) {
      final q = screen(p);
      expect(q.x, inInclusiveRange(0, w));
      expect(q.y, inInclusiveRange(0, h));
    }
    final mid = (low.tipUp + low.tipDown)..scale(0.5);
    expect(low.nock.distanceTo(mid), lessThan(1e-6));
    expect(toLine(screen(low.fist), screen(low.tipUp), screen(low.tipDown)),
        greaterThan(25));
    expect(low.arrowTail, isNull);
    // La derecha, fuera de cuadro.
    expect(screen(low.hand).y, greaterThan(h));
    // Sube solo: con tensión o recién soltado se alza.
    expect(HandView.bowLayout(0.05).fist.distanceTo(up.fist), lessThan(1e-6));
    expect(HandView.bowLayout(0, release: 0.5).fist.distanceTo(up.fist),
        lessThan(1e-6));
  });

  test('la curva se ve (no es un palo recto de canto)', () {
    // El agarre se aparta de la recta entre las puntas, y más a tope.
    double bow(double d) {
      final l = HandView.bowLayout(d, raise: 1);
      return toLine(screen(l.limbUp.first), screen(l.tipUp), screen(l.tipDown));
    }

    expect(bow(0), greaterThan(12));
    expect(bow(1), greaterThan(bow(0) + 5));
  });

  test('el puño del arco no se mueve al tensar', () {
    final a = HandView.bowLayout(0, raise: 1), b = HandView.bowLayout(1);
    expect(a.fist.distanceTo(b.fist), 0);
    expect(a.limbUp.first.distanceTo(b.limbUp.first), 0);
  });

  test('al empezar a tensar la derecha encaja la flecha en la cuerda', () {
    final n = HandView.bowNockPart;
    final early = HandView.bowLayout(n * 0.3, raise: 1);
    expect(early.arrowTail, isNull);
    // Mientras la trae, la cuerda sigue recta.
    final coming = HandView.bowLayout(n * 0.8, raise: 1);
    final mid = (coming.tipUp + coming.tipDown)..scale(0.5);
    expect(coming.nock.distanceTo(mid), lessThan(1e-6));
    expect(coming.arrowTail, isNotNull);
    // Encajada: la cuerda en la mano, apenas detrás de la empuñadura.
    final nocked = HandView.bowLayout(n, raise: 1);
    expect(nocked.hand.distanceTo(nocked.nock), lessThan(1e-6));
    expect(nocked.hand.distanceTo(nocked.fist), lessThan(0.05));
    // Sin flechas no hay nada que encajar: la cuerda sigue recta.
    final empty = HandView.bowLayout(0.6, loaded: false, raise: 1);
    expect(empty.arrowTail, isNull);
    final m2 = (empty.tipUp + empty.tipDown)..scale(0.5);
    expect(empty.nock.distanceTo(m2), lessThan(1e-6));
  });

  test('tensado: la mano abajo a la derecha, la cuerda en V y nada tapa',
      () {
    final l = HandView.bowLayout(1);
    expect(l.hand.distanceTo(HandView.bowAnchor), lessThan(1e-6));
    expect(l.nock.distanceTo(l.hand), lessThan(1e-6));
    final hand = screen(l.hand);
    expect(hand.x, greaterThan(w / 2 + 80));
    expect(hand.y, greaterThan(h * 0.85));
    expect(l.hand.z, lessThan(l.fist.z * 0.6));
    // La V: las dos mitades de la cuerda abren un ángulo claro.
    final a = screen(l.tipUp) - hand, b = screen(l.tipDown) - hand;
    final ang = math.acos(a.dot(b) / (a.length * b.length));
    expect(ang, greaterThan(25 * math.pi / 180));
    // La mano derecha (~0,013 u de medio puño) lejos de las palas.
    final half = 0.013 * (h / 2) / math.tan(25 * math.pi / 180) / l.hand.z;
    expect(toLimb(hand, l.limbDown), greaterThan(half));
    expect(toLimb(hand, l.limbUp), greaterThan(half));
  });

  test('la flecha: de la mano por la empuñadura, la punta junto a la mira', () {
    for (final d in [0.2, 0.5, 1.0]) {
      final l = HandView.bowLayout(d, raise: 1);
      final tail = l.arrowTail!, tip = l.arrowTip!;
      final dir = (tip - tail)..normalize();
      // Pasa por la empuñadura, justo arriba del puño.
      final atBow = tail + dir * ((l.fist.z - tail.z) / dir.z);
      expect(atBow.distanceTo(l.fist), lessThan(0.025), reason: 'd $d');
      expect(atBow.y, greaterThan(l.fist.y), reason: 'd $d');
      // Asoma delante del arco y sale de abajo a la derecha.
      expect(tip.z, greaterThan(l.fist.z), reason: 'd $d');
      expect(screen(tail).x, greaterThan(screen(tip).x), reason: 'd $d');
    }
    // A tope la punta queda junto a la mira.
    final full = HandView.bowLayout(1);
    expect((screen(full.arrowTip!) - cross).length, lessThan(45));
  });

  test('el tensado arranca rápido y frena al final (easing)', () {
    double z(double d) => HandView.bowLayout(d, raise: 1).hand.z;
    final n = HandView.bowNockPart, q = (1 - n) / 4;
    final first = z(n) - z(n + q), last = z(1 - q) - z(1);
    expect(first, greaterThan(2 * last));
  });

  test('al soltar: la mano sigue atrás y baja, la cuerda vibra', () {
    final start = HandView.bowLayout(0, release: 1);
    expect(start.hand.distanceTo(HandView.bowAnchor), lessThan(1e-6));
    expect(start.arrowTail, isNull);
    final follow = HandView.bowLayout(0, release: 0.75);
    expect(follow.hand.distanceTo(HandView.bowFollow), lessThan(1e-6));
    final late = HandView.bowLayout(0, release: 0.01);
    expect(late.hand.distanceTo(HandView.bowIdleHand), lessThan(0.01));
    expect(late.arrowTail, isNull);
    final nocks = [
      for (final r in [0.95, 0.85, 0.75]) HandView.bowLayout(0, release: r).nock.z
    ];
    expect(nocks.toSet().length, greaterThan(1));
  });

  test('a tope mucho rato tiembla apenas; al principio, nada', () {
    expect(HandView.bowTremor(1.0, 3), (0.0, 0.0));
    var most = 0.0;
    for (var t = 0.0; t < 3; t += 0.05) {
      final (x, y) = HandView.bowTremor(4, t);
      most = math.max(most, math.sqrt(x * x + y * y));
    }
    expect(most, inInclusiveRange(0.0005, 0.003));
  });

  test('con otro campo de visión se ve igual (100° en el juego del dueño)',
      () {
    final f100 = (h / 2) / math.tan(50 * math.pi / 180);
    Vector2 screen100(Vector3 p) =>
        Vector2(w / 2 + f100 * p.x / p.z, h / 2 - f100 * p.y / p.z);
    for (final d in [0.0, 0.5, 1.0]) {
      final l = HandView.bowLayout(d, raise: 1);
      final m = HandView.bowForFov(l, 100 * math.pi / 180);
      for (final (a, b) in [
        (l.fist, m.fist),
        (l.tipUp, m.tipUp),
        (l.tipDown, m.tipDown),
      ]) {
        expect((screen(a) - screen100(b)).length, lessThan(0.5),
            reason: 'd $d');
      }
      for (final p in [m.fist, m.hand, m.tipUp, m.tipDown, m.nock]) {
        expect(p.z, greaterThanOrEqualTo(HandView.minDepth - 1e-5));
      }
    }
  });
}
