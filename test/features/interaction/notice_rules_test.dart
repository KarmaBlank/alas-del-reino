import 'package:alas_del_reino/features/interaction/domain/notice_rules.dart';
import 'package:flutter_test/flutter_test.dart';

// Solo avisos que sirven (`ui.md` R11, §12).
void main() {
  group('bajo la mira solo acciones con su tecla', () {
    test('las acciones quedan', () {
      for (final t in [
        'Clic  Talar  ▮▮▯',
        'E  Montar',
        'Mantén E  Arrancar hierba',
        'Clic  Colocar Fogata  ·  Rueda  Girar',
        'Clic derecho  Cancelar',
        'F  Aletazo',
        'Tab  Abrir',
        '1–5  Elegir',
        'H  Enlazar',
        'Mantén H  Soltar',
        'K  Depositar',
        'Esc  Salir',
        'RT  Golpe',
      ]) {
        expect(NoticeRules.prompt(t), t, reason: t);
      }
    });

    test('fuera «acércate» y los estados', () {
      for (final t in [
        'Arbusto  ·  acércate',
        'Arbusto (ya sacudido)',
        'Tocón',
        'Tronco',
        'Necesitas un hacha (Tab: armarla)',
        'Balde lleno: mira el suelo para vaciarlo o la huerta para regar',
        'Balde vacío: mira el agua de cerca para llenarlo',
        'Acércate al agua para llenar el balde',
        'Hay muy poca agua para llenarlo',
        'No se puede colocar aquí',
        'Estación de trabajo',
      ]) {
        expect(NoticeRules.prompt(t), isNull, reason: t);
      }
      expect(NoticeRules.prompt(null), isNull);
    });

    test('de un aviso compuesto queda solo la parte de acción', () {
      expect(NoticeRules.prompt('Pozo  ·  E  Sacar agua'), 'E  Sacar agua');
      expect(
        NoticeRules.prompt('Clic  Picar  ·  Mantener  Zanja o túnel'),
        'Clic  Picar  ·  Mantener  Zanja o túnel',
      );
      expect(
        NoticeRules.prompt('Elefante  ·  E  Montar  ·  lejos'),
        'E  Montar',
      );
    });

    test('sin los dos espacios de la tecla es texto suelto', () {
      expect(NoticeRules.isAction('Entra al claro'), isFalse);
      expect(NoticeRules.isAction('Clicar no'), isFalse);
      expect(NoticeRules.isAction('Tabla'), isFalse);
      // Una «tecla» de más de 14 letras no es tecla (`parseKeyHints`).
      expect(NoticeRules.isAction('Muchísimaspalabras  x'), isFalse);
      // Solo la tecla, sin acción.
      expect(NoticeRules.isAction('E  '), isFalse);
      expect(NoticeRules.isAction('  ●●●'), isFalse);
    });
  });

  group('nada de repetir arriba', () {
    test('el mismo texto no vuelve mientras sigues intentando', () {
      final log = NoticeLog();
      expect(log.admit('Necesitas un pico', 0), isTrue);
      // Clic, clic, clic sobre la misma roca: callado.
      for (var t = 1.0; t < 20; t += 1) {
        expect(log.admit('Necesitas un pico', t), isFalse, reason: '$t');
      }
      // Dejas de intentar más que la ventana: vuelve a salir una vez.
      expect(
        log.admit('Necesitas un pico', 19 + NoticeRules.repeatWindow + 0.1),
        isTrue,
      );
    });

    test('textos distintos salen cada uno', () {
      final log = NoticeLog();
      expect(log.admit('Necesitas un pico', 0), isTrue);
      expect(log.admit('Necesitas un hacha', 0.5), isTrue);
      expect(log.admit('Mochila llena', 0.6), isTrue);
    });
  });
}
