import 'package:alas_del_reino/features/player/domain/view_tuck.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:vector_math/vector_math.dart';

/// `combate.md` §18.27: la vista de 1.ª persona se encoge hacia los ojos
/// para no entrar en el mundo.
void main() {
  final eye = Vector3(0, 0.35, 0);
  // Suelo plano en y = 0.
  bool ground(Vector3 p) => p.y < 0.01;

  test('sin nada cerca, tamaño completo', () {
    expect(ViewTuck.solve(eye, [Vector3(0.1, 0.2, 0.3)], ground), 1);
  });

  test('mirando abajo: la punta en el suelo se acerca justo hasta salir', () {
    final tip = Vector3(0.05, -0.15, 0.2); // 0,15 bajo el suelo
    final s = ViewTuck.solve(eye, [tip, Vector3(0.1, 0.1, 0.25)], ground);
    // eye.y + s·(tip.y − eye.y) ≥ 0,01 → s ≤ 0,34/0,5.
    expect(s, closeTo(0.68, 0.01));
    expect(s, lessThanOrEqualTo(0.68));
    expect(ground(eye + (tip - eye) * s), isFalse);
  });

  test('encoger no mueve nada en pantalla (cada punto sigue en su rayo)',
      () {
    final p = Vector3(0.2, -0.1, 0.5);
    final q = eye + (p - eye) * 0.4;
    final a = (p - eye).normalized(), b = (q - eye).normalized();
    expect(a.distanceTo(b), lessThan(1e-9));
  });

  test('si ni encogida al mínimo sale, se queda en el mínimo', () {
    bool wall(Vector3 p) => p.z > 0.01;
    expect(ViewTuck.solve(eye, [Vector3(0, 0.3, 0.4)], wall),
        ViewTuck.minimum);
  });
}
