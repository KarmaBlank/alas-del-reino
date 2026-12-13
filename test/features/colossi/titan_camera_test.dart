import 'dart:math' as math;

import 'package:alas_del_reino/features/colossi/domain/colossus_collider.dart';
import 'package:alas_del_reino/features/colossi/domain/colossus_kinds.dart';
import 'package:alas_del_reino/features/colossi/domain/colossus_plan.dart';
import 'package:alas_del_reino/features/colossi/domain/colossus_walker.dart';
import 'package:alas_del_reino/features/flight/domain/camera_clearance.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:vector_math/vector_math.dart';

const _r = 12500.0;

/// La cámara contra el caparazón de un titán (`colosales.md` §9.1; pedido
/// del dueño, 2026-12-13: «al bajarme del lomo la cámara atraviesa el
/// cuerpo y se ve por dentro»). Abajo del lomo no había nada sólido para
/// la cámara arriba del borde: el lomo solo es suelo mientras vas encima.
void main() {
  for (final kind in [
    ColossusKind.tortuga,
    ColossusKind.duna,
    ColossusKind.cresta,
  ]) {
    test('${kind.label}: la cámara no entra en el caparazón', () {
      final from = Vector3(0, 1, 0);
      final to = Vector3(math.sin(3000 / _r), math.cos(3000 / _r), 0);
      final w = ColossusWalker(
        ColossusPlan.skyLine(from, to, _r),
        (_) => _r,
        scale: kind.scale,
      );
      final col = ColossusCollider(kind);
      for (var t = 0; t < 30 * 10; t++) {
        w.update(1 / 30);
      }
      col.update(w);
      final pose = col.pose!;
      final s = kind.scale;

      // Adentro: bajo el lomo y sobre el vientre, en varios puntos.
      for (final (u, v) in const [(0.0, 0.0), (0.6, 0.2), (-0.3, -0.7)]) {
        final x = u * kind.shellW * s, z = v * kind.shellL * s;
        final top = kind.shellTop(x / s, z / s)! * s;
        expect(col.insideShell(pose.toWorld(Vector3(x, top - 3, z))), isTrue);
        expect(
          col.insideShell(pose.toWorld(Vector3(x, kind.rimY * s, z))),
          isTrue,
        );
        // Parado en el lomo, los ojos quedan afuera.
        expect(
          col.insideShell(pose.toWorld(Vector3(x, top + 0.6, z))),
          isFalse,
        );
      }
      // Afuera del borde y bajo el vientre (entre las patas): libre.
      expect(
        col.insideShell(pose.toWorld(Vector3(kind.shellW * s * 1.05, 40, 0))),
        isFalse,
      );
      expect(col.insideShell(pose.toWorld(Vector3(0, 5, 0))), isFalse);

      // Recién bajado por un costado: el viajero al pie de la pared, la
      // cámara de 3.ª persona a 6 u por detrás, metida en el caparazón.
      final side = kind.shellW * s;
      final pivot = pose.toWorld(Vector3(side * 1.02, kind.rimY * s, 0));
      final eye = pose.toWorld(Vector3(side * 1.02 - 6, kind.rimY * s + 2, 0));
      expect(col.insideShell(eye), isTrue, reason: 'la prueba no la mete');
      final k = CameraClearance.reachFine(pivot, eye, col.insideShell);
      expect(k, lessThan(1));
      final shown = pivot + (eye - pivot) * k;
      expect(col.insideShell(shown), isFalse);
      // Y no se pega a la cara del viajero de más: queda algo de brazo si
      // el borde está lejos.
      expect(k, greaterThanOrEqualTo(0));
    });
  }
}
