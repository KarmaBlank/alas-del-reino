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

  test('el arco: grande, a la izquierda y la mira libre', () {
    for (final d in [0.0, 0.5, 1.0]) {
      final l = HandView.bowLayout(d);
      final tall = (screen(l.tipDown).y - screen(l.tipUp).y).abs();
      expect(tall / h, inInclusiveRange(0.4, 0.7), reason: 'd $d');
      // El agarre a la izquierda del centro, en la mitad de abajo.
      final grip = screen(l.fist);
      expect(grip.x, inInclusiveRange(w * 0.3, w * 0.47), reason: 'd $d');
      expect(grip.y, greaterThan(h * 0.65));
      // La punta de arriba no llega a la mira y se inclina a la izquierda.
      final top = screen(l.tipUp);
      expect(top.y, greaterThan(h / 2 + 10));
      expect(top.x, lessThan(w / 2 - 60));
      expect(top.x, lessThan(screen(l.tipDown).x));
    }
  });

  test('la curva se ve (no es un palo recto de canto)', () {
    // El agarre se aparta de la recta entre las puntas, y más a tope.
    double bow(double d) {
      final l = HandView.bowLayout(d);
      return toLine(screen(l.limbUp.first), screen(l.tipUp), screen(l.tipDown));
    }

    expect(bow(0), greaterThan(12));
    expect(bow(1), greaterThan(bow(0) + 5));
  });

  test('el puño del arco no se mueve al tensar', () {
    final a = HandView.bowLayout(0), b = HandView.bowLayout(1);
    expect(a.fist.distanceTo(b.fist), 0);
    expect(a.limbUp.first.distanceTo(b.limbUp.first), 0);
  });

  test('en reposo la flecha ya va encordada; sin flechas, no', () {
    final l = HandView.bowLayout(0);
    expect(l.arrowTail, isNotNull);
    expect(l.arrowTail!.distanceTo(l.hand), lessThan(1e-9));
    expect(l.nock.distanceTo(l.hand), lessThan(1e-9));
    // La cuerda ya un poco tirada: la mano detrás del arco.
    expect(l.hand.z, lessThan(l.fist.z - 0.02));
    final empty = HandView.bowLayout(0, loaded: false);
    expect(empty.arrowTail, isNull);
    expect(empty.hand.distanceTo(HandView.bowIdleHand), lessThan(1e-9));
    // La cuerda en reposo, recta entre las puntas.
    final mid = (empty.tipUp + empty.tipDown)..scale(0.5);
    expect(empty.nock.distanceTo(mid), lessThan(1e-9));
  });

  test('tensado: la mano en la mejilla, fuera de cuadro por abajo', () {
    final l = HandView.bowLayout(1);
    expect(l.hand.distanceTo(HandView.bowAnchor), lessThan(1e-9));
    // Ni el borde del puño (~0,022 u) entra en cuadro.
    final edge = screen(l.hand + Vector3(0, 0.022, 0));
    expect(edge.y, greaterThan(h));
    expect(l.nock.distanceTo(l.hand), lessThan(1e-9));
  });

  test('la flecha apunta a la mira y cruza el arco junto al puño', () {
    for (final d in [0.0, 0.3, 1.0]) {
      final l = HandView.bowLayout(d);
      final tail = l.arrowTail!, tip = l.arrowTip!;
      final dir = (tip - tail)..normalize();
      final at = tail + dir * ((HandView.bowAimDistance - tail.z) / dir.z);
      expect(at.x.abs() + at.y.abs(), lessThan(1e-6), reason: 'd $d');
      // En pantalla la línea pasa por la mira.
      expect(toLine(cross, screen(tail), screen(tip)), lessThan(1),
          reason: 'd $d');
      // Asoma delante del arco.
      expect(tip.z, greaterThan(l.fist.z), reason: 'd $d');
      final atBow = tail + dir * ((l.fist.z - tail.z) / dir.z);
      expect(atBow.distanceTo(l.fist), lessThan(0.04), reason: 'd $d');
    }
  });

  test('el tensado arranca rápido y frena al final (easing)', () {
    double z(double d) => HandView.bowLayout(d).hand.z;
    final first = z(0) - z(0.25), last = z(0.75) - z(1);
    expect(first, greaterThan(2 * last));
  });

  test('al soltar: la mano sigue atrás, la cuerda vibra y vuelve otra flecha',
      () {
    final start = HandView.bowLayout(0, release: 1);
    expect(start.hand.distanceTo(HandView.bowAnchor), lessThan(1e-9));
    expect(start.arrowTail, isNull);
    final follow = HandView.bowLayout(0, release: 0.75);
    expect(follow.hand.distanceTo(HandView.bowFollow), lessThan(1e-9));
    expect(follow.arrowTail, isNull);
    final late = HandView.bowLayout(0, release: 0.05);
    final idle = HandView.bowLayout(0);
    expect(late.hand.distanceTo(idle.hand), lessThan(0.01));
    expect(late.arrowTail, isNotNull);
    // La cuerda vibra: el centro se mueve mientras dura el tirón.
    final nocks = [
      for (final r in [0.95, 0.85, 0.75]) HandView.bowLayout(0, release: r).nock.z
    ];
    expect(nocks.toSet().length, greaterThan(1));
    // Sin flechas la mano vuelve abajo y no aparece otra.
    final empty = HandView.bowLayout(0, release: 0.05, loaded: false);
    expect(empty.arrowTail, isNull);
  });

  test('con otro campo de visión se ve igual (100° en el juego del dueño)',
      () {
    final f100 = (h / 2) / math.tan(50 * math.pi / 180);
    Vector2 screen100(Vector3 p) =>
        Vector2(w / 2 + f100 * p.x / p.z, h / 2 - f100 * p.y / p.z);
    for (final d in [0.0, 0.5, 1.0]) {
      final l = HandView.bowLayout(d);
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
