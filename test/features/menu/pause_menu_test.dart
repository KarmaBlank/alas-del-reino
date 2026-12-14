import 'package:alas_del_reino/features/menu/domain/pause_menu.dart';
import 'package:flutter_test/flutter_test.dart';

void main() {
  group('Menú de pausa (ui.md §13)', () {
    test('las entradas, en orden', () {
      expect(PauseEntry.values.map((e) => e.label), [
        'Continuar',
        'Mapa',
        'Personaje',
        'Inventario',
        'Códice',
        'Opciones',
        'Jugar con amigos',
        'Guardar y salir',
      ]);
      expect(OptionsTab.values.map((t) => t.label), [
        'Gráficos',
        'Pantalla',
        'Sonido',
        'Controles',
        'Accesibilidad',
        'Idioma',
      ]);
    });

    test('pausa el mundo solo en solo y con el menú abierto', () {
      expect(PauseMenu.pausesWorld(open: true, inRoom: false), isTrue);
      expect(PauseMenu.pausesWorld(open: true, inRoom: true), isFalse);
      expect(PauseMenu.pausesWorld(open: false, inRoom: false), isFalse);
    });

    test('Esc abre, desde Opciones vuelve y desde la principal cierra', () {
      final m = PauseMenu();
      m.escape();
      expect(m.open, isTrue);
      expect(m.screen, PauseScreen.main);
      expect(m.current, PauseEntry.resume);
      expect(m.choose(PauseEntry.options), isNull);
      expect(m.screen, PauseScreen.options);
      m.escape();
      expect(m.open, isTrue);
      expect(m.screen, PauseScreen.main);
      expect(m.current, PauseEntry.options);
      m.escape();
      expect(m.open, isFalse);
    });

    test('abrir de nuevo empieza en Continuar', () {
      final m = PauseMenu()..show();
      m.move(3);
      m.close();
      m.show();
      expect(m.current, PauseEntry.resume);
    });

    test('las flechas dan la vuelta', () {
      final m = PauseMenu()..show();
      m.move(-1);
      expect(m.current, PauseEntry.saveQuit);
      m.move(1);
      expect(m.current, PauseEntry.resume);
      m.choose(PauseEntry.options);
      m.move(-1);
      expect(m.tab, OptionsTab.language);
      m.move(1);
      expect(m.tab, OptionsTab.graphics);
    });

    test('lo que sale al juego cierra el menú; Guardar y salir no', () {
      for (final e in [
        PauseEntry.resume,
        PauseEntry.map,
        PauseEntry.inventory,
        PauseEntry.codex,
        PauseEntry.friends,
      ]) {
        final m = PauseMenu()..show();
        expect(m.choose(e), e);
        expect(m.open, isFalse, reason: e.label);
      }
      final m = PauseMenu()..show();
      expect(m.choose(PauseEntry.saveQuit), PauseEntry.saveQuit);
      expect(m.open, isTrue);
    });

    test('Personaje es una pantalla del menú; Esc vuelve con ella marcada', () {
      final m = PauseMenu()..show();
      expect(m.choose(PauseEntry.character), isNull);
      expect(m.open, isTrue);
      expect(m.screen, PauseScreen.character);
      m.move(1); // las flechas no cambian nada aquí
      expect(m.tab, OptionsTab.graphics);
      m.escape();
      expect(m.screen, PauseScreen.main);
      expect(m.current, PauseEntry.character);
    });
  });
}
