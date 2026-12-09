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

  test('en reposo (§18.25): el puño casi en la esquina, la punta a la '
      'derecha de la mira y el círculo de la mira libre', () {
    final r = HandView.rightPlace(WeaponPose.rest);
    final fist = screen(r.at);
    expect(fist.x, inInclusiveRange(w * 0.72, w * 0.88));
    expect(fist.y, inInclusiveRange(h * 0.88, h * 1.02));
    // La espada: 0,112 de malla por −Y del arma.
    final len = 0.112 * s * HandView.handScale * HandView.viewItemScale.y;
    final dir = Vector3(0, -1, 0)..applyQuaternion(r.arm * r.item);
    final tip = screen(r.at + dir * len);
    expect(tip.x, inInclusiveRange(w * 0.58, w * 0.72));
    expect(tip.y, inInclusiveRange(h * 0.35, h * 0.55));
    // Toda la hoja fuera del círculo de la mira (15 % del alto).
    for (var i = 0; i <= 10; i++) {
      final p = screen(r.at + dir * (len * i / 10));
      expect(p.distanceTo(Vector2(w / 2, h / 2)), greaterThan(0.15 * h),
          reason: 'tramo $i');
    }
    // Inclinada 25–45° hacia el centro y con la punta algo adelante.
    final lean = math.atan2(fist.x - tip.x, fist.y - tip.y) * 180 / math.pi;
    expect(lean, inInclusiveRange(25, 45));
    expect(dir.z, inInclusiveRange(0.2, 0.6));
    // La cara plana de la hoja (su Z) mira a la cámara, no el filo.
    final face = Vector3(0, 0, 1)..applyQuaternion(r.arm * r.item);
    expect(face.z.abs(), greaterThan(0.6));
    // El antebrazo sale por el borde (corto, no cruza la pantalla).
    final elbow = Vector3(0, 0, -1)..applyQuaternion(r.arm);
    final out = screen(r.at + elbow * 0.12);
    expect(out.x > w || out.y > h, isTrue);
  });

  test('lo de la derecha es más grueso que en el cuerpo', () {
    final g = HandView.viewItemScale;
    expect(g.y, greaterThanOrEqualTo(1));
    expect(g.x, greaterThanOrEqualTo(g.y));
    expect(g.z, greaterThan(g.y));
    // Lo largo se acorta para no pasar por la mira.
    expect(HandView.viewFit['vista-mandoble'], lessThan(1));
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
