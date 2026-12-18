import 'package:alas_del_reino/core/input/key_latch.dart';
import 'package:flutter/services.dart';
import 'package:flutter_test/flutter_test.dart';

/// El teclado como estado, no como cola (pedido del dueño, 2026-12-17).
void main() {
  const space = LogicalKeyboardKey.space;
  const c = LogicalKeyboardKey.keyC;
  KeyDownEvent downOf(LogicalKeyboardKey k) => KeyDownEvent(
      physicalKey: PhysicalKeyboardKey.space,
      logicalKey: k,
      timeStamp: Duration.zero);
  KeyUpEvent upOf(LogicalKeyboardKey k) => KeyUpEvent(
      physicalKey: PhysicalKeyboardKey.space,
      logicalKey: k,
      timeStamp: Duration.zero);

  test('bajada y subida en el mismo cuadro: cuenta como pulsado', () {
    final pressed = <LogicalKeyboardKey>{};
    final l = KeyLatch(pressed: () => pressed);
    // Entre dos cuadros: baja y sube.
    l.onEvent(downOf(space));
    l.onEvent(upOf(space));
    expect(pressed.contains(space), isFalse);
    expect(l.down(space), isTrue, reason: 'el toque cuenta en este cuadro');
    l.endFrame();
    expect(l.down(space), isFalse, reason: 'y solo en este');
  });

  test('mantenida: se lee del estado real, no de los eventos', () {
    final pressed = <LogicalKeyboardKey>{space};
    final l = KeyLatch(pressed: () => pressed);
    l.endFrame();
    expect(l.down(space), isTrue);
    pressed.clear();
    expect(l.down(space), isFalse);
  });

  test('una subida perdida se suelta sola al cuadro siguiente', () {
    final pressed = <LogicalKeyboardKey>{c};
    final l = KeyLatch(pressed: () => pressed);
    l.onEvent(downOf(c));
    l.hold(c);
    expect(l.lost(), isEmpty, reason: 'sigue apretada');
    // La subida fue a otro foco: el estado real ya no la tiene.
    pressed.clear();
    expect(l.lost(), [c]);
    expect(l.lost(), isEmpty, reason: 'se suelta una sola vez');
  });

  test('al perder el foco nada queda apretado ni tocado', () {
    final pressed = <LogicalKeyboardKey>{space};
    final l = KeyLatch(pressed: () => pressed);
    l.onEvent(downOf(space));
    l.hold(c);
    expect(l.forgetAll(), [c]);
    // Windows no manda la subida: sigue en el estado real, pero es vieja.
    expect(l.down(space), isFalse);
    expect(l.pressed, isEmpty);
    expect(l.lost(), isEmpty);
    // Su próximo evento (repetir) la vuelve a contar.
    l.onEvent(KeyRepeatEvent(
        physicalKey: PhysicalKeyboardKey.space,
        logicalKey: space,
        timeStamp: Duration.zero));
    expect(l.down(space), isTrue);
  });
}
