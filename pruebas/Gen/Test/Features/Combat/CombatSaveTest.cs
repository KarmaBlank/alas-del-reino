// Traducido de test/features/combat/combat_save_test.dart.
#nullable disable
namespace Worldloom.Test.Features.Combat;

public static partial class CombatSaveTestLib
{

    /// <summary>`combate.md` §12: lo que se guarda y la migración del ave.</summary>
    public static void MainOf()
    {
        Comprobar.Test("sin dato: la partida vieja conserva su ave; la nueva, salvaje", () =>
        {
            var s = new CombatSave();
            Comprobar.Expect(s.BirdStatus(oldGame: true), BirdStatus.Tame);
            Comprobar.Expect(s.BirdStatus(oldGame: false), BirdStatus.Wild);
        });
        Comprobar.Test("lo guardado manda", () =>
        {
            foreach (var b in BirdStatus.Values)
            {
                var s = new CombatSave(bird: CombatSave.BirdName(b));
                Comprobar.Expect(s.BirdStatus(oldGame: b != BirdStatus.Tame), b);
            }
        });
        Comprobar.Test("ida y vuelta JSON", () =>
        {
            var s = new CombatSave(equipment: new Equipment(armor: CombatItems.CotaCuero), hp: new DartMap<long, double> { { 12L, 30.5 } }, bird: "salvaje");
            var back = CombatSave.FromJson(s.ToJson());
            Comprobar.Expect(back.Equipment.Armor, CombatItems.CotaCuero);
            Comprobar.Expect(back.Hp, new DartMap<long, double> { { 12L, 30.5 } });
            Comprobar.Expect(back.Bird, "salvaje");
            Comprobar.Expect(s.ToJson()["v"], 2L);
        });
    }
}
