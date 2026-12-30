// Traducido de test/features/combat/gear_look_test.dart.
#nullable disable
namespace Worldloom.Test.Features.Combat;

public static partial class GearLookTestLib
{

    /// <summary>Lo puesto sobre el viajero y el mensaje del coop (`combate.md` §18.34).</summary>
    public static void MainOf()
    {
        Comprobar.Test("sin nada puesto no se ve nada encima", () =>
        {
            Comprobar.Expect(GearLook.Of(null, null), GearLook.None);
            Comprobar.Expect(GearLook.Of(null, null).Tone, Comprobar.IsNull);
        });
        Comprobar.Test("cada armadura tiene su tono y sus piezas", () =>
        {
            var looks = D.Build(new DartList<GearLook>(), l1_ =>
            {
                foreach (var a in CombatItems.Armors)
                {
                    l1_.Add(GearLook.Of(a, null));
                }
            });
            foreach (var l in looks)
            {
                Comprobar.Expect(l, Comprobar.IsNot(GearLook.None));
            }
            // Todas distintas: se reconoce cuál lleva el otro.
            Comprobar.Expect(looks.ToSet().Length, looks.Length);
            Comprobar.Expect(GearLook.Of(CombatItems.MantoPlumas, null).Cape, Comprobar.IsTrue);
        });
        Comprobar.Test("el complemento pone el dije", () =>
        {
            var t = ((string)(object)CombatItems.Trinkets.First);
            Comprobar.Expect(GearLook.Of(null, t).Pendant, Comprobar.IsTrue);
            Comprobar.Expect(GearLook.Of(CombatItems.CotaCuero, t).Pendant, Comprobar.IsTrue);
            Comprobar.Expect(GearLook.Of(CombatItems.CotaCuero, null).Pendant, Comprobar.IsFalse);
        });
        Comprobar.Test("el mensaje del coop va y vuelve", () =>
        {
            var a = ((string)(object)CombatItems.Armors.First);
            var t = ((string)(object)CombatItems.Trinkets.First);
            Comprobar.Expect(GearLook.Read(GearLook.Message(a, t)), (a, t));
            Comprobar.Expect(GearLook.Read(GearLook.Message(null, null)), ((object)null, (object)null));
        });
        Comprobar.Test("ids desconocidos no se leen", () =>
        {
            Comprobar.Expect(GearLook.Read(new DartMap<string, object> { { "k", "f7equipo" }, { "a", "espada" }, { "t", 3L } }), ((object)null, (object)null));
        });
    }
}
