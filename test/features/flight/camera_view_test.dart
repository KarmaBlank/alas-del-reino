import 'package:alas_del_reino/features/flight/domain/camera_view.dart';
import 'package:alas_del_reino/features/guide/domain/controls.dart';
import 'package:flutter_test/flutter_test.dart';

// F3 cambia la vista; la rueda es la barra (`primera_persona.md` §3.2).
void main() {
  test('F3 recorre 1.ª → 3.ª detrás → 3.ª de frente → 1.ª', () {
    expect(CameraView.first.next, CameraView.behind);
    expect(CameraView.behind.next, CameraView.front);
    expect(CameraView.front.next, CameraView.first);
  });

  test('la vista sale de lo que tiene la cámara', () {
    expect(CameraView.of(firstPerson: true, facing: false), CameraView.first);
    // En 1.ª, «de frente» no cuenta (queda para el paso a los ojos).
    expect(CameraView.of(firstPerson: true, facing: true), CameraView.first);
    expect(CameraView.of(firstPerson: false, facing: false),
        CameraView.behind);
    expect(CameraView.of(firstPerson: false, facing: true), CameraView.front);
    expect(CameraView.front.facing, isTrue);
    expect(CameraView.behind.firstPerson, isFalse);
  });

  test('los controles (F1) dicen F3 y ya no hablan de zoom con la rueda', () {
    final keys = [
      for (final (_, rows) in controlSections) ...rows,
    ];
    expect(keys.any((r) => r.$1 == 'F3' && r.$2.contains('vista')), isTrue);
    for (final (key, action) in keys) {
      if (key.toLowerCase().contains('rueda')) {
        expect(action.toLowerCase(), isNot(contains('zoom')), reason: key);
      }
    }
  });
}
