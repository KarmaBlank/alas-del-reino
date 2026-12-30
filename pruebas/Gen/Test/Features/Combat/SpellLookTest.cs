// Traducido de test/features/combat/spell_look_test.dart.
#nullable disable
namespace Worldloom.Test.Features.Combat;

public static partial class SpellLookTestLib
{

    /// <summary>Los efectos de los hechizos (`combate.md` §18.31).</summary>
    public static void MainOf()
    {
        Comprobar.Test("cada hechizo que se lanza tiene su efecto (la Barrera no)", () =>
        {
            foreach (var s in Spells.All)
            {
                var l = SpellLook.Of(s.Id);
                if (s.Kind == SpellKind.Defense)
                {
                    Comprobar.Expect(l, Comprobar.IsNull, reason: s.Id);
                }
                else
                {
                    Comprobar.Expect(l, Comprobar.IsNotNull, reason: s.Id);
                }
            }
        });
        Comprobar.Test("los de daño tienen forma de su elemento y distinta entre sí", () =>
        {
            var shapes = D.Build(new DartSet<SpellShape>(), l1_ =>
            {
                foreach (var id in DartList<string>.Of(new string[] { Spells.Fuego, Spells.Hielo, Spells.Agua, Spells.Rayo, Spells.Tierra }))
                {
                    l1_.Add(SpellLook.Of(id).Shape);
                }
            });
            Comprobar.Expect(shapes, Comprobar.HasLength(5L));
        });
        Comprobar.Test("un hechizo suma como mucho 60 chispas y una luz breve", () =>
        {
            foreach (var s in Spells.All)
            {
                var l = SpellLook.Of(s.Id);
                if (l is null)
                {
                    continue;
                }
                Comprobar.Expect(SpellLook.Budget(l), Comprobar.LessThanOrEqualTo(60L), reason: s.Id);
                Comprobar.Expect(l.Motes, Comprobar.LessThanOrEqualTo(SpellLook.MaxMotes), reason: s.Id);
                Comprobar.Expect(l.LightTime, Comprobar.LessThanOrEqualTo(0.5), reason: s.Id);
                Comprobar.Expect(l.Ring, Comprobar.InInclusiveRange(0.5, 2.0), reason: s.Id);
            }
        });
        Comprobar.Test("la carga junta más motas cuanto más cargada", () =>
        {
            Comprobar.Expect(SpellLook.ChargeRate(0.0), 12L);
            Comprobar.Expect(SpellLook.ChargeRate(1.0), 30L);
            Comprobar.Expect(SpellLook.ChargeRate(0.5), Comprobar.GreaterThan(SpellLook.ChargeRate(0.2)));
            // Las motas de la mano se cierran hacia la luz.
            Comprobar.Expect(HandView.MoteOrbit(1.0), Comprobar.LessThan(HandView.MoteOrbit(0.0)));
            Comprobar.Expect(HandView.MoteOrbit(1.0), Comprobar.GreaterThan(0L));
        });
        Comprobar.Test("el destello al soltar sube rápido y se apaga en 0,2 s", () =>
        {
            Comprobar.Expect(SpellLook.FlashScale(-1.0), 0L);
            Comprobar.Expect(SpellLook.FlashScale(0.05), Comprobar.CloseTo(1L, 1e-9));
            Comprobar.Expect(SpellLook.FlashScale(0.1), Comprobar.AllOf(Comprobar.GreaterThan(0L), Comprobar.LessThan(1L)));
            Comprobar.Expect(SpellLook.FlashScale(SpellLook.FlashTime), 0L);
        });
        Comprobar.Test("el retroceso crece con la carga", () =>
        {
            var (s0, l0) = SpellLook.Kick(0.0);
            var (s1, l1) = SpellLook.Kick(1.0);
            Comprobar.Expect(s1, Comprobar.GreaterThan(s0));
            Comprobar.Expect(l1, Comprobar.GreaterThan(l0));
            Comprobar.Expect(l1, Comprobar.LessThan(0.06));
        });
        // §18.32: impactos que se leen.
        Comprobar.Test("cada impacto se infla en una cúpula visible y breve", () =>
        {
            foreach (var s in Spells.All)
            {
                var l = SpellLook.Of(s.Id);
                if (l is null)
                {
                    continue;
                }
                Comprobar.Expect(l.Dome, Comprobar.InInclusiveRange(0.4, 1.2), reason: s.Id);
                Comprobar.Expect(l.DomeTime, Comprobar.InInclusiveRange(0.15, 0.6), reason: s.Id);
            }
        });
        Comprobar.Test("el rayo cae en tramos y el hielo brota en astillas, dentro del tope", () =>
        {
            Comprobar.Expect(SpellLook.Of(Spells.Rayo).Extra, Comprobar.GreaterThanOrEqualTo(6L));
            Comprobar.Expect(SpellLook.Of(Spells.Hielo).Extra, Comprobar.GreaterThanOrEqualTo(5L));
            Comprobar.Expect(SpellLook.Of(Spells.Fuego).Extra, 0L);
            foreach (var s in Spells.All)
            {
                var l = SpellLook.Of(s.Id);
                if (l is null)
                {
                    continue;
                }
                Comprobar.Expect(SpellLook.Budget(l), Comprobar.LessThanOrEqualTo(60L), reason: s.Id);
            }
        });
        Comprobar.Test("al soltar se abre un círculo chico delante de la mano", () =>
        {
            Comprobar.Expect(SpellLook.CastRing, Comprobar.InInclusiveRange(0.1, 0.4));
            Comprobar.Expect(SpellLook.CastRingTime, Comprobar.InInclusiveRange(0.15, 0.5));
        });
    }
}
