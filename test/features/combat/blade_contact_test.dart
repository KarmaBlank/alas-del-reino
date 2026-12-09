import 'package:alas_del_reino/features/combat/domain/blade_sweep.dart';
import 'package:alas_del_reino/features/combat/domain/melee.dart';
import 'package:alas_del_reino/features/combat/domain/weapon_pose.dart';
import 'package:alas_del_reino/features/player/presentation/hand_view.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:vector_math/vector_math.dart';

/// `combate.md` §18.8: el daño sale del contacto de la hoja que se ve.
void main() {
  final eye = Vector3.zero();

  WeaponPose at(SwingKind k, double progress) {
    final m = Melee()
      ..swing = k
      ..phase = MeleePhase.active;
    m.t = progress * Melee.timings[k]!.$2;
    return WeaponPose.of(m);
  }

  /// El tajo entero en [steps] pasos (ejes de la cámara = mundo).
  Vector3? swing(SwingKind k, Vector3 center, double radius,
      {double reach = 1.6, int steps = 8}) {
    var (h0, t0) = HandView.bladeInView(at(k, 0));
    for (var i = 1; i <= steps; i++) {
      final (h1, t1) = HandView.bladeInView(at(k, i / steps));
      final p = BladeSweep.sweep(
        eye: eye,
        hand0: h0,
        tip0: t0,
        hand1: h1,
        tip1: t1,
        reach: reach,
        center: center,
        radius: radius,
      );
      if (p != null) return p;
      h0 = h1;
      t0 = t1;
    }
    return null;
  }

  test('el tajo toca a la criatura de enfrente, en su cuerpo', () {
    for (final k in SwingKind.values) {
      final c = Vector3(0, -0.25, 1.3);
      final p = swing(k, c, 0.4);
      expect(p, isNotNull, reason: '$k no la tocó');
      expect(p!.distanceTo(c), lessThanOrEqualTo(0.4 + BladeSweep.thickness));
    }
  });

  test('al aire más allá del alcance: nada', () {
    for (final k in SwingKind.values) {
      expect(swing(k, Vector3(0, -0.25, 3.0), 0.4), isNull, reason: '$k');
    }
  });

  test('de costado o detrás: el tajo no la alcanza', () {
    expect(swing(SwingKind.light3, Vector3(1.4, -0.2, 0), 0.4), isNull);
    expect(swing(SwingKind.light1, Vector3(0, -0.2, -1.2), 0.4), isNull);
  });

  test('el barrido no se salta un blanco chico entre dos pasos', () {
    // Tres pasos para todo el tajo (en el juego son 7: 0,12 s a 60 Hz):
    // sin pasos intermedios, la hoja pasaría de un lado al otro sin tocarla.
    // El blanco justo donde pasa la punta entre el paso 0 y el 1.
    final (_, mid) = HandView.bladeInView(at(SwingKind.light1, 1 / 6));
    final p = swing(SwingKind.light1, mid * 1.45, 0.12, steps: 3);
    expect(p, isNotNull);
  });

  test('el débil 1 cruza el centro de la vista de derecha a izquierda', () {
    final (_, from) = HandView.bladeInView(at(SwingKind.light1, 0));
    final (_, to) = HandView.bladeInView(at(SwingKind.light1, 1));
    expect(from.x, greaterThan(0.3));
    expect(to.x, lessThan(-0.3));
  });
}
