import 'package:alas_del_reino/features/interaction/domain/aim_dot.dart';
import 'package:alas_del_reino/features/interaction/domain/interact_target.dart';
import 'package:flutter_test/flutter_test.dart';
import 'package:vector_math/vector_math.dart';

/// El punto de mira (`recursos.md` §5.1.1).
void main() {
  group('cuándo se ve', () {
    bool vis({
      bool inWorld = true,
      bool captured = true,
      bool menuOpen = false,
      bool bowAiming = false,
      bool frontView = false,
    }) => AimDot.visible(
      inWorld: inWorld,
      captured: captured,
      menuOpen: menuOpen,
      bowAiming: bowAiming,
      frontView: frontView,
    );

    test('jugando, con el ratón capturado, se ve', () {
      expect(vis(), isTrue);
    });

    test('lo esconden menús, ratón suelto, mapa, arco tensado y frente', () {
      expect(vis(menuOpen: true), isFalse);
      expect(vis(captured: false), isFalse);
      expect(vis(inWorld: false), isFalse);
      expect(vis(bowAiming: true), isFalse);
      expect(vis(frontView: true), isFalse);
    });

    test('con acción crece y sin acción es el punto chico', () {
      expect(AimDot.sizeFor(false), 4);
      expect(AimDot.sizeFor(true), greaterThan(AimDot.sizeFor(false)));
    });
  });

  group('el golpe cae sobre el rayo del punto', () {
    test('en 1.ª persona, justo delante del ojo', () {
      final eye = Vector3(0, 1.6, 0);
      final look = Vector3(0, 0, -1);
      final p = AimDot.strikePoint(eye, look, Vector3(0, 1.3, 0));
      expect(p.x, closeTo(0, 1e-5));
      expect(p.y, closeTo(1.6, 1e-5));
      expect(p.z, closeTo(-0.22, 1e-5));
    });

    test('en 3.ª persona, delante del viajero y no detrás de la cámara', () {
      // Cámara 2 u atrás y algo arriba, mirando al frente.
      final eye = Vector3(0.3, 2, 2);
      final look = Vector3(0, -0.2, -1)..normalize();
      final chest = Vector3(0, 1.3, 0);
      final p = AimDot.strikePoint(eye, look, chest);
      // Queda pasando al viajero, sobre el rayo.
      expect(p.z, lessThan(chest.z));
      final onRay = (p - eye).cross(look).length;
      expect(onRay, closeTo(0, 1e-5));
    });
  });

  test('entre dos cosas cercanas gana la que está bajo el punto', () {
    // El selector de §5.1 mide desde la cámara por el centro: es el rayo
    // del punto.
    final eye = Vector3(0, 1.6, 0);
    // El punto mira justo a la rama de la derecha.
    final fwd = Vector3(0.1, -0.4, -1.5)..normalize();
    final me = Vector3(0, 1.3, 0);
    InteractOffer offer(String id, Vector3 at) => InteractOffer(
      key: ('x', id),
      point: at,
      radius: 0.05,
      reach: 1,
      label: 'E  Recoger',
      name: id,
      act: () => true,
    );
    // Dos ramas a 1,5 u, a 0,2 u una de otra; el punto apunta a la
    // derecha.
    final left = offer('izq', Vector3(-0.1, 1.2, -1.5));
    final right = offer('der', Vector3(0.1, 1.2, -1.5));
    final got = InteractPicker.pick(
      [left, right],
      eye: eye,
      forward: fwd,
      traveler: me,
    );
    expect(got?.name, 'der');
  });
}
