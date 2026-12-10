import 'dart:math' as math;

import 'package:alas_del_reino/features/combat/domain/weapon_pose.dart';
import 'package:alas_del_reino/features/digging/data/dig_meshes.dart';
import 'package:alas_del_reino/features/farm/domain/farm_items.dart';
import 'package:alas_del_reino/features/player/domain/traveler_body.dart';
import 'package:alas_del_reino/features/player/presentation/hand_view.dart';
import 'package:alas_del_reino/features/resources/data/resource_meshes.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:vector_math/vector_math.dart';

/// `combate.md` §18.29: las herramientas en reposo, a la orilla de la
/// vista, el mango casi derecho y el filo al frente (pantalla 1456 × 819
/// con la vista a 65°).
void main() {
  const w = 1456.0, h = 819.0;
  final f = (h / 2) / math.tan(HandView.viewFov / 2);
  Vector2 screen(Vector3 p) =>
      Vector2(w / 2 + f * p.x / p.z, h / 2 - f * p.y / p.z);
  final r = HandView.rightPlace(WeaponPose.rest, tool: true);
  final q = r.arm * r.item;

  /// Los vértices de [mesh] en la pantalla, como los pone la vista.
  List<(Vector2, double)> project(String name, List<double> pos) {
    final fit = HandView.viewFit[name] ?? 1;
    final g = HandView.viewItemScale;
    return [
      for (var i = 0; i < pos.length; i += 3)
        (
          screen((Vector3(pos[i] * g.x, pos[i + 1] * g.y * fit, pos[i + 2] * g.z)
                ..scale(TravelerBody.scale)
                ..applyQuaternion(r.item)
                ..scale(HandView.handScale)
                ..applyQuaternion(r.arm))
              ..add(r.at)),
          pos[i + 1],
        ),
    ];
  }

  final tools = {
    'hacha-vista': ResourceMeshes.axe().positions,
    'pico-vista': DigMeshes.pick().positions,
    'vista-azada': ResourceMeshes.held(FarmItems.azada)!.positions,
  };

  test('son herramientas de trabajo, no armas', () {
    expect(HandView.toolViews, containsAll(tools.keys));
    expect(HandView.toolViews, contains('martillo-vista'));
    expect(HandView.toolViews.any((n) => n.contains('espada')), isFalse);
  });

  test('la cabeza a la orilla: a la derecha del 62 % y bajo la mitad', () {
    final fist = screen(r.at);
    expect(fist.x, inInclusiveRange(w * 0.72, w * 0.88));
    expect(fist.y, inInclusiveRange(h * 0.88, h * 1.02));
    for (final MapEntry(key: name, value: pos) in tools.entries) {
      final pts = project(name, pos);
      final minY = pts.map((p) => p.$2).reduce(math.min);
      final head = Vector2.zero();
      var n = 0;
      for (final (s, y) in pts) {
        // Nada pasa por el círculo de la mira (15 % del alto).
        expect(s.distanceTo(Vector2(w / 2, h / 2)), greaterThan(0.15 * h),
            reason: name);
        expect(s.x, greaterThan(w * 0.58), reason: name);
        expect(s.y, greaterThan(h * 0.42), reason: name);
        if (y < minY * 0.85) {
          head.add(s);
          n++;
        }
      }
      head.scale(1 / n);
      expect(head.x, greaterThan(w * 0.62), reason: name);
      expect(head.y, greaterThan(h * 0.5), reason: name);
    }
  });

  test('el mango casi derecho, ~20–30° hacia adentro y apenas adelante', () {
    final up = Vector3(0, -1, 0)..applyQuaternion(q);
    final fist = screen(r.at);
    final top = screen(r.at + up * 0.1);
    final lean = math.atan2(fist.x - top.x, fist.y - top.y) * 180 / math.pi;
    expect(lean, inInclusiveRange(15, 32));
    expect(up.z, inInclusiveRange(0, 0.3));
  });

  test('el filo al frente, girado un poco hacia adentro', () {
    final edge = Vector3(1, 0, 0)..applyQuaternion(q);
    expect(edge.z, greaterThan(0.8));
    expect(edge.x, inInclusiveRange(-0.5, -0.2));
    // Se ve algo de la cara (la silueta), no solo el canto.
    final face = Vector3(0, 0, 1)..applyQuaternion(q);
    expect(face.z.abs(), inInclusiveRange(0.25, 0.7));
  });

  test('el golpe queda igual: la herramienta llega a la misma pose', () {
    final (toolArm, toolIn) = HandView.toolGuard;
    final (armGuard, itemIn, _) = HandView.guardPoses;
    final (strike, _) = HandView.strikePoses;
    // En el golpe la herramienta va igual en el mundo con las dos guardias.
    final weaponHit = strike * itemIn;
    final toolHit =
        HandView.weaponArm(const WeaponPose(extend: 1), tool: true) * toolIn;
    for (final v in [Vector3(1, 0, 0), Vector3(0, 1, 0)]) {
      final a = weaponHit.asRotationMatrix().transformed(v);
      final b = toolHit.asRotationMatrix().transformed(v);
      expect(a.distanceTo(b), lessThan(1e-4));
    }
    // Y la guardia de las armas no se movió de la suya.
    final a = armGuard.asRotationMatrix().transformed(Vector3(0, 1, 0));
    final b = toolArm.asRotationMatrix().transformed(Vector3(0, 1, 0));
    expect(a.distanceTo(b), greaterThan(0.1));
  });
}
