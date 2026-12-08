import 'dart:math' as math;

import 'package:alas_del_reino/features/player/presentation/hand_view.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:vector_math/vector_math.dart';

/// `combate.md` §18.9: el arco en la vista como en Skyrim, medido en la
/// pantalla (1456 × 819, campo vertical de 50°).
void main() {
  const w = 1456.0, h = 819.0;
  final f = (h / 2) / math.tan(25 * math.pi / 180);
  Vector2 screen(Vector3 p) => Vector2(w / 2 + f * p.x / p.z, h / 2 - f * p.y / p.z);

  test('el arco ocupa ~55 % del alto, apenas a la izquierda del centro', () {
    for (final d in [0.0, 0.5, 1.0]) {
      final l = HandView.bowLayout(d);
      final tall = (screen(l.tipDown).y - screen(l.tipUp).y).abs();
      expect(tall / h, inInclusiveRange(0.45, 0.65), reason: 'd $d');
      final grip = screen(l.fist);
      expect(grip.x, inInclusiveRange(w * 0.42, w * 0.52));
      // No tapa la mira: el brazo de arriba pasa a su izquierda.
      final top = screen(l.tipUp), cross = Vector2(w / 2, h / 2);
      final along = (cross.y - top.y) / (grip.y - top.y);
      if (along > 0 && along < 1) {
        expect(top.x + (grip.x - top.x) * along, lessThan(w / 2 - 20));
      }
      // La punta de arriba se inclina a la izquierda.
      expect(screen(l.tipUp).x, lessThan(screen(l.tipDown).x));
    }
  });

  test('al tensar, la derecha nunca pasa delante del arco', () {
    for (var i = 0; i <= 20; i++) {
      final l = HandView.bowLayout(i / 20);
      if (l.hand.z > l.fist.z - 0.1) continue; // en la cuerda, junto al arco
      expect(screen(l.hand).x, greaterThan(screen(l.fist).x + 60), reason: 'd ${i / 20}');
    }
  });

  test('el puño del arco no se mueve al tensar', () {
    final a = HandView.bowLayout(0), b = HandView.bowLayout(1);
    expect(a.fist.distanceTo(b.fist), 0);
    expect(a.gripUp.distanceTo(b.gripUp), 0);
  });

  test('tensado: la derecha abajo a la derecha o fuera, lejos de la izquierda', () {
    final l = HandView.bowLayout(1);
    final hand = screen(l.hand), grip = screen(l.fist);
    expect(hand.x, greaterThan(w * 0.6));
    expect(hand.y, greaterThan(h * 0.7));
    expect((hand - grip).length, greaterThan(h * 0.25));
    // La cuerda en V hasta la mano.
    expect(l.nock.distanceTo(l.hand), lessThan(1e-9));
  });

  test('la flecha se ve: de la mano al arco y apunta a la mira', () {
    final l = HandView.bowLayout(1);
    // Descansa junto al puño izquierdo: cruza el arco a < 0,04 u de él.
    final dir0 = (l.arrowTip! - l.arrowTail!)..normalize();
    final cross = l.arrowTail! + dir0 * ((l.fist.z - l.arrowTail!.z) / dir0.z);
    expect(cross.distanceTo(l.fist), lessThan(0.04));
    final tail = l.arrowTail!, tip = l.arrowTip!;
    // Pasa junto al puño izquierdo (por delante del arco).
    expect(tip.z, greaterThan(l.fist.z));
    final onScreen = (screen(tip) - screen(Vector3(tail.x, tail.y, math.max(tail.z, 0.2)))).length;
    expect(onScreen, greaterThan(h * 0.12));
    // Su línea pasa por la mira (a bowAimDistance).
    final dir = (tip - tail)..normalize();
    final k = (HandView.bowAimDistance - tail.z) / dir.z;
    final at = tail + dir * k;
    expect(at.x.abs() + at.y.abs(), lessThan(1e-6));
    // Sin tensar no hay flecha en la cuerda.
    expect(HandView.bowLayout(0).arrowTail, isNull);
    // A tope asoma apenas delante del arco (§18.17): < 0,06 u.
    expect(tip.z - l.fist.z, inInclusiveRange(0.0, 0.06));
  });

  test('la flecha sube con la mano desde que empieza a tensar (§18.17)', () {
    final l = HandView.bowLayout(0.05);
    expect(l.arrowTail, isNotNull);
    expect(l.arrowTail!.distanceTo(l.hand), lessThan(1e-9));
    // La cuerda sigue en reposo hasta que la mano llega.
    expect(l.nock.distanceTo(l.hand), greaterThan(0.01));
  });

  test('al soltar la mano sigue hacia atrás desde la mejilla y baja (§18.17)',
      () {
    final start = HandView.bowLayout(0, release: 1);
    expect(start.hand.distanceTo(HandView.bowAnchor), lessThan(1e-9));
    expect(start.arrowTail, isNull);
    final follow = HandView.bowLayout(0, release: 0.7);
    expect(follow.hand.distanceTo(HandView.bowFollow), lessThan(1e-9));
    final late = HandView.bowLayout(0, release: 0.05);
    final idle = HandView.bowLayout(0);
    expect(late.hand.distanceTo(idle.hand), lessThan(0.01));
    // La cuerda vibra: las puntas se mueven mientras dura el tirón.
    final mids = [for (final r in [0.95, 0.85, 0.75]) HandView.bowLayout(0, release: r).tipUp.z];
    expect(mids.toSet().length, greaterThan(1));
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
        (l.hand, m.hand),
      ]) {
        expect((screen(a) - screen100(b)).length, lessThan(0.5), reason: 'd $d');
      }
      for (final p in [m.fist, m.hand, m.tipUp, m.tipDown, m.nock]) {
        expect(p.z, greaterThanOrEqualTo(HandView.minDepth - 1e-5));
      }
      // El arco ocupa lo mismo: ~55 % del alto.
      final tall = (screen100(m.tipDown).y - screen100(m.tipUp).y).abs();
      expect(tall / h, inInclusiveRange(0.45, 0.65));
    }
  });
}
