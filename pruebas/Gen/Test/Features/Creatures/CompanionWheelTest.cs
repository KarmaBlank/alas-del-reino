// Traducido de test/features/creatures/companion_wheel_test.dart.
#nullable disable
namespace Worldloom.Test.Features.Creatures;

public static partial class CompanionWheelTestLib
{

    public static void MainOf()
    {
        DartList<WheelSlot> slots()
        {
            return DartList<WheelSlot>.Unmodifiable(new WheelSlot[]
            {
                new WheelSlot(kind: WheelSlotKind.Bird, name: "Tu ave", color: 0xffffffL),
                new WheelSlot(kind: WheelSlotKind.Companion, index: 0L, name: "Brasa", color: 0xff8000L),
                new WheelSlot(kind: WheelSlotKind.Companion, index: 1L, name: "Ola", color: 0x0080ffL, available: false),
            });
        }
        Comprobar.Group("Rueda de compañeras (criaturas.md §7.4)", () =>
        {
            Comprobar.Test("un toque corto de V es sacar o guardar, sin rueda", () =>
            {
                var w = new CompanionWheel();
                w.Press();
                Comprobar.Expect(w.Step(0.1, slots), Comprobar.IsFalse);
                Comprobar.Expect(w.Open, Comprobar.IsFalse);
                Comprobar.Expect(w.Release(), Comprobar.IsA<WheelTap>());
            });
            Comprobar.Test("mantenida se abre; el ratón apunta y al soltar sale esa", () =>
            {
                var w = new CompanionWheel();
                w.Press();
                Comprobar.Expect(w.Step(0.3, slots), Comprobar.IsTrue);
                Comprobar.Expect(w.Open, Comprobar.IsTrue);
                // Hacia la derecha y abajo: el hueco 1 de 3 (a 120°).
                Comprobar.Expect(w.Aim(80.0, 50.0), Comprobar.IsTrue);
                Comprobar.Expect(w.Selected, 1L);
                var r = w.Release();
                Comprobar.Expect(r, Comprobar.IsA<WheelPick>());
                Comprobar.Expect(((WheelPick)r).Slot.Name, "Brasa");
                Comprobar.Expect(w.Open, Comprobar.IsFalse);
            });
            Comprobar.Test("soltar en el centro o sobre una que no puede salir: nada", () =>
            {
                var w = new CompanionWheel();
                w.Press();
                w.Step(0.3, slots);
                w.Aim(5.0, 5.0);
                Comprobar.Expect(w.Selected, Comprobar.IsNull);
                Comprobar.Expect(w.Release(), Comprobar.IsA<WheelCancel>());
                var v = new CompanionWheel();
                v.Press();
                v.Step(0.3, slots);
                Comprobar.Expect(v.PickNumber(3L), Comprobar.IsTrue);
                Comprobar.Expect(v.Release(), Comprobar.IsA<WheelCancel>());
            });
            Comprobar.Test("un número elige; arriba es el ave", () =>
            {
                var w = new CompanionWheel();
                w.Press();
                w.Step(0.3, slots);
                w.Aim(0.0, -100.0);
                Comprobar.Expect(w.Selected, 0L);
                w.PickNumber(2L);
                Comprobar.Expect(((WheelPick)w.Release()).Slot.Index, 0L);
            });
            Comprobar.Test("los huecos van en el sentido del reloj desde arriba", () =>
            {
                Comprobar.Expect(CompanionWheel.SlotAt(0.0, -50.0, 4L), 0L);
                Comprobar.Expect(CompanionWheel.SlotAt(50.0, 0.0, 4L), 1L);
                Comprobar.Expect(CompanionWheel.SlotAt(0.0, 50.0, 4L), 2L);
                Comprobar.Expect(CompanionWheel.SlotAt(-50.0, 0.0, 4L), 3L);
                Comprobar.Expect(CompanionWheel.SlotAt(10.0, 10.0, 4L), Comprobar.IsNull);
            });
        });
        Comprobar.Test("soltar V sin haberla apretado (la usó la obra) no saca a nadie", () =>
        {
            var w = new CompanionWheel();
            Comprobar.Expect(w.Release(), Comprobar.IsA<WheelCancel>());
            w.Press();
            Comprobar.Expect(w.Release(), Comprobar.IsA<WheelTap>(), reason: "un toque de verdad sí");
            Comprobar.Expect(w.Release(), Comprobar.IsA<WheelCancel>(), reason: "la subida repetida no");
        });
    }
}
