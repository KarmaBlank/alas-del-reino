import 'dart:math' as math;

import 'package:alas_del_reino/features/combat/domain/weapon_pose.dart';
import 'package:alas_del_reino/features/player/domain/traveler_body.dart';
import 'package:alas_del_reino/features/player/presentation/hand_view.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:vector_math/vector_math.dart';

/// `combate.md` §18.23: las armas en la vista con su propio campo de
/// visión (65°), medidas en la pantalla (1456 × 819).
void main() {
  const w = 1456.0, h = 819.0;
  final f = (h / 2) / math.tan(HandView.viewFov / 2);
  Vector2 screen(Vector3 p) =>
      Vector2(w / 2 + f * p.x / p.z, h / 2 - f * p.y / p.z);
  const s = TravelerBody.scale;

  test('las manos se ven como con 65° sea cual sea el campo del mundo', () {
    expect(HandView.viewStretch(HandView.viewFov), closeTo(1, 1e-9));
    // Con 100° se estiran ~1,87 (antes todo se veía a menos de la mitad).
    expect(HandView.viewStretch(100 * math.pi / 180), closeTo(1.87, 0.01));
    // Un punto estirado con 100° cae donde caía con 65°.
    final p = Vector3(0.1, -0.08, 0.2), k = HandView.viewStretch(1.745329);
    final t100 = math.tan(50 * math.pi / 180);
    expect(p.x * k / (p.z * t100),
        closeTo(p.x / (p.z * math.tan(HandView.viewFov / 2)), 1e-3));
  });

  test('en reposo: el puño en la esquina de abajo a la derecha y la hoja '
      'sube en diagonal hasta el tercio de arriba', () {
    final r = HandView.rightPlace(WeaponPose.rest);
    final fist = screen(r.at);
    expect(fist.x, inInclusiveRange(w * 0.62, w * 0.85));
    expect(fist.y, inInclusiveRange(h * 0.85, h * 1.05));
    // La espada: 0,112 de malla por −Y del arma.
    final len = 0.112 * s * HandView.handScale * HandView.viewItemScale.y;
    final dir = Vector3(0, -1, 0)..applyQuaternion(r.arm * r.item);
    final tip = screen(r.at + dir * len);
    expect(tip.y, lessThan(h / 3));
    expect(tip.x, inInclusiveRange(w / 2, fist.x));
    // En diagonal: 15–45° desde la vertical.
    final lean = math.atan2(fist.x - tip.x, fist.y - tip.y) * 180 / math.pi;
    expect(lean, inInclusiveRange(15, 45));
    // El antebrazo sale por el borde (corto, no cruza la pantalla).
    final elbow = Vector3(0, 0, -1)..applyQuaternion(r.arm);
    final out = screen(r.at + elbow * 0.12);
    expect(out.x > w || out.y > h, isTrue);
  });

  test('lo de la derecha es más grande y grueso que en el cuerpo', () {
    final g = HandView.viewItemScale;
    expect(g.y, greaterThan(1.2));
    expect(g.x, greaterThanOrEqualTo(g.y));
    expect(g.z, greaterThan(g.y));
  });

  test('el escudo: en guardia abajo a la izquierda; al bloquear al centro, '
      'tapando la mitad de abajo con el borde bajo la mira', () {
    final r = 0.05 * s * HandView.handScale;
    final rest = HandView.shieldPlace(0, 0), up = HandView.shieldPlace(1, 0);
    final a = screen(rest.at);
    expect(a.x, lessThan(w * 0.3));
    expect(a.y, greaterThan(h * 0.65));
    final b = screen(up.at);
    expect(b.x, inInclusiveRange(w * 0.3, w * 0.6));
    final top = screen(up.at + Vector3(0, r, 0));
    expect(top.y, inInclusiveRange(h / 2, h * 0.75));
    // Ancho: más de un cuarto de la pantalla.
    final side = screen(up.at + Vector3(r, 0, 0));
    expect((side.x - b.x) * 2 / w, greaterThan(0.25));
  });

  test('a dos manos la izquierda va pegada a la derecha en el mango', () {
    final r = HandView.rightPlace(WeaponPose.rest);
    final l = HandView.twoHandLeft(r.at, r.arm, r.item);
    final d = l.at.distanceTo(r.at);
    expect(d, inInclusiveRange(0.03, 0.12));
    // Más abajo en el mango (hacia el pomo).
    expect(l.at.y, lessThan(r.at.y));
  });
}
