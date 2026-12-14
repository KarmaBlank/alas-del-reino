import 'package:alas_del_reino/core/display/display_controller.dart';
import 'package:alas_del_reino/core/display/display_mode.dart';
import 'package:flutter/services.dart';
import 'package:flutter_test/flutter_test.dart';

/// Pantalla completa, ventana y ventana maximizada (`ui.md` §13.3).
void main() {
  TestWidgetsFlutterBinding.ensureInitialized();

  group('Modo de pantalla', () {
    test('la primera vez, pantalla completa; después, lo guardado', () {
      expect(
        DisplayMode.initial(saved: null, test: false),
        DisplayMode.fullscreen,
      );
      expect(
        DisplayMode.initial(saved: 'maximizada', test: false),
        DisplayMode.maximized,
      );
      expect(
        DisplayMode.initial(saved: 'ventana', test: false),
        DisplayMode.window,
      );
      // Algo raro guardado: como la primera vez.
      expect(
        DisplayMode.initial(saved: '???', test: false),
        DisplayMode.fullscreen,
      );
    });

    test('--prueba y las fotos siempre en ventana', () {
      for (final s in [null, 'completa', 'maximizada']) {
        expect(DisplayMode.initial(saved: s, test: true), DisplayMode.window);
      }
    });

    test('Alt+Enter va y vuelve a la ventana de antes', () {
      expect(
        DisplayMode.window.toggled(DisplayMode.window),
        DisplayMode.fullscreen,
      );
      expect(
        DisplayMode.fullscreen.toggled(DisplayMode.maximized),
        DisplayMode.maximized,
      );
      expect(
        DisplayMode.fullscreen.toggled(DisplayMode.window),
        DisplayMode.window,
      );
    });
  });

  group('Controlador', () {
    const channel = MethodChannel('worldloom/pantalla');
    final sent = <String>[];
    late String? stored;
    late DisplayController d;

    setUp(() {
      sent.clear();
      stored = null;
      TestDefaultBinaryMessengerBinding.instance.defaultBinaryMessenger
          .setMockMethodCallHandler(channel, (call) async {
            if (call.method == 'modo') sent.add(call.arguments as String);
            return null;
          });
      d = DisplayController(load: () => stored, save: (k) => stored = k);
    });

    tearDown(() {
      d.stop();
      TestDefaultBinaryMessengerBinding.instance.defaultBinaryMessenger
          .setMockMethodCallHandler(channel, null);
    });

    test('arranca en pantalla completa y se lo pide al runner', () async {
      d.start(test: false);
      await Future<void>.delayed(Duration.zero);
      expect(d.mode.value, DisplayMode.fullscreen);
      expect(sent, ['completa']);
      // Arrancar no escribe el ajuste: solo lo elegido.
      expect(stored, isNull);
    });

    test('lo elegido se guarda; en prueba no', () async {
      d.start(test: false);
      d.set(DisplayMode.maximized);
      expect(stored, 'maximizada');
      d.stop();
      final t = DisplayController(
        load: () => 'completa',
        save: (k) => stored = k,
      )..start(test: true);
      expect(t.mode.value, DisplayMode.window);
      t.set(DisplayMode.fullscreen);
      expect(stored, 'maximizada');
      t.stop();
    });

    testWidgets('Alt+Enter cambia; Enter solo no', (tester) async {
      stored = 'ventana';
      d.start(test: false);
      expect(d.mode.value, DisplayMode.window);
      await tester.sendKeyEvent(LogicalKeyboardKey.enter);
      expect(d.mode.value, DisplayMode.window);
      await tester.sendKeyDownEvent(LogicalKeyboardKey.altLeft);
      await tester.sendKeyEvent(LogicalKeyboardKey.enter);
      expect(d.mode.value, DisplayMode.fullscreen);
      expect(stored, 'completa');
      await tester.sendKeyEvent(LogicalKeyboardKey.enter);
      await tester.sendKeyUpEvent(LogicalKeyboardKey.altLeft);
      expect(d.mode.value, DisplayMode.window);
      expect(stored, 'ventana');
    });
  });
}
