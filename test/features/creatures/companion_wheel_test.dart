import 'package:alas_del_reino/features/creatures/domain/companion_wheel.dart';
import 'package:flutter_test/flutter_test.dart';

void main() {
  List<WheelSlot> slots() => const [
    WheelSlot(kind: WheelSlotKind.bird, name: 'Tu ave', color: 0xffffff),
    WheelSlot(
      kind: WheelSlotKind.companion,
      index: 0,
      name: 'Brasa',
      color: 0xff8000,
    ),
    WheelSlot(
      kind: WheelSlotKind.companion,
      index: 1,
      name: 'Ola',
      color: 0x0080ff,
      available: false,
    ),
  ];

  group('Rueda de compañeras (criaturas.md §7.4)', () {
    test('un toque corto de V es sacar o guardar, sin rueda', () {
      final w = CompanionWheel()..press();
      expect(w.step(0.1, slots), isFalse);
      expect(w.open, isFalse);
      expect(w.release(), isA<WheelTap>());
    });

    test('mantenida se abre; el ratón apunta y al soltar sale esa', () {
      final w = CompanionWheel()..press();
      expect(w.step(0.3, slots), isTrue);
      expect(w.open, isTrue);
      // Hacia la derecha y abajo: el hueco 1 de 3 (a 120°).
      expect(w.aim(80, 50), isTrue);
      expect(w.selected, 1);
      final r = w.release();
      expect(r, isA<WheelPick>());
      expect((r as WheelPick).slot.name, 'Brasa');
      expect(w.open, isFalse);
    });

    test('soltar en el centro o sobre una que no puede salir: nada', () {
      final w = CompanionWheel()..press();
      w.step(0.3, slots);
      w.aim(5, 5);
      expect(w.selected, isNull);
      expect(w.release(), isA<WheelCancel>());

      final v = CompanionWheel()..press();
      v.step(0.3, slots);
      expect(v.pickNumber(3), isTrue);
      expect(v.release(), isA<WheelCancel>());
    });

    test('un número elige; arriba es el ave', () {
      final w = CompanionWheel()..press();
      w.step(0.3, slots);
      w.aim(0, -100);
      expect(w.selected, 0);
      w.pickNumber(2);
      expect((w.release() as WheelPick).slot.index, 0);
    });

    test('los huecos van en el sentido del reloj desde arriba', () {
      expect(CompanionWheel.slotAt(0, -50, 4), 0);
      expect(CompanionWheel.slotAt(50, 0, 4), 1);
      expect(CompanionWheel.slotAt(0, 50, 4), 2);
      expect(CompanionWheel.slotAt(-50, 0, 4), 3);
      expect(CompanionWheel.slotAt(10, 10, 4), isNull);
    });
  });

  test('soltar V sin haberla apretado (la usó la obra) no saca a nadie', () {
    final w = CompanionWheel();
    expect(w.release(), isA<WheelCancel>());
    w.press();
    expect(w.release(), isA<WheelTap>(), reason: 'un toque de verdad sí');
    expect(w.release(), isA<WheelCancel>(), reason: 'la subida repetida no');
  });
}
