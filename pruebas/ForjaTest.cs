#nullable disable
using System.Linq;
using Worldloom.Features.Combat.Domain;
using Worldloom.Features.Inventory.Domain;
using Worldloom.Features.Stations.Domain;
namespace Worldloom.Test;

/// <summary>Las armas a la medida (`forja_y_hechizos.md` §2.5 y §2.6).</summary>
public static class ForjaTestLib
{
    static void True(bool ok, string why) => Comprobar.Expect(ok, true, reason: why);
    static readonly ForgedBlade Katana = new(5, 0, 3, 1, 1, 2, 3, ShieldShape.None), Great = new(8, 3, 0, 1, 0, 0, 3, ShieldShape.None);

    public static void MainOf()
    {
        Comprobar.Test("la receta es el id: va y vuelve, y lo que no existe no es una espada", () =>
        {
            var seen = 0;
            for (var n = 0; n < 9 * 5 * 5 * 2; n++)
            {
                var b = new ForgedBlade(n % 9, n / 9 % 5, n / 45 % 5, n / 225, n % 3, n % 3, n % 4, n / 225 == 1 ? ShieldShape.None : (ShieldShape)(n % 5));
                True(ForgedBlade.Parse(b.Id) == b, b.Id);
                True(Items.IsKnown(b.Id) && Items.Of(b.Id).Name == b.Name && Items.Of(b.Id).Kind == ItemKind.Tool, b.Id);
                var r = Recipes.ById(b.Id);
                True(r is not null && r.Result == b.Id && r.Station == StationOfRecipes.Anvil && r.Ingredients.Length > 0, b.Id);
                foreach (var e in r.Ingredients.Entries) True(Items.IsKnown((string)(object)e.Key), (string)(object)e.Key);
                seen++;
            }
            True(seen == 450, "todas");
            foreach (var bad in new[] { null, "", "forja_", "forja_9000000", "forja_90000000", "forja_00010001", "forja_0000000x", "forja_000000001" })
                True(ForgedBlade.Of(bad) is null && ReferenceEquals(Weapons.Of(bad ?? "?"), Weapons.Fists), bad);
        });
        Comprobar.Test("entre más ligera, mejor el parry y peor el bloqueo, sin excepciones", () =>
        {
            var all = (from l in Enumerable.Range(0, 9) from w in Enumerable.Range(0, 5) from g in Enumerable.Range(0, 2) from m in Enumerable.Range(0, 4)
                       select new ForgedBlade(l, w, 0, g, 0, 0, m, ShieldShape.None)).OrderBy(b => b.Weight).ToArray();
            for (var i = 1; i < all.Length; i++)
            {
                WeaponProfile a = all[i - 1].Profile, b = all[i].Profile;
                True(b.ParryWindow <= a.ParryWindow + 1e-9 && b.BlockPass <= a.BlockPass + 1e-9 && b.Speed <= a.Speed + 1e-9 && b.BlockStamina <= a.BlockStamina + 1e-9, all[i].Id);
            }
            True(System.Math.Abs(ForgedBlade.Plain.Weight - 1) < 1e-9, "la de siempre pesa 1");
            True(all[0].Weight >= 0.45 && all[^1].Weight <= 2.2, "de 0,45 a 2,2");
            True(Katana.Name == "Katana de hierro" && Katana.IsNimble && Katana.Profile.ParryWindow > 0.23, $"{Katana.Name} {Katana.Weight} {Katana.Profile.ParryWindow}");
            True(Great.Name == "Mandoble de hierro" && !Great.IsNimble, $"{Great.Name} {Great.Weight}");
        });
        Comprobar.Test("el escudo es para bloquear: pasa menos que cualquier hoja, y su parry es más corto que el de una liviana", () =>
        {
            foreach (var s in new[] { ShieldShape.Buckler, ShieldShape.Round, ShieldShape.Kite, ShieldShape.Tower })
            {
                var p = (Katana with { Grip = 0, Shield = s }).Profile;
                True(p.BlockPass < Great.Profile.BlockPass && p.BlockStamina < Great.Profile.BlockStamina && p.ParryWindow > 0 && p.ParryWindow < Katana.Profile.ParryWindow, s.ToString());
                True(p.Kind == WeaponKind.Shield, s.ToString());
            }
        });
        Comprobar.Test("ninguna se escapa en daño por segundo (±15 % de la media de los estilos)", () =>
        {
            var styles = FightStyle.Values.Select(StyleBalance.Dps).Average();
            double low = 9, high = 0;
            string lowId = "", highId = "";
            foreach (var l in new[] { 0, 2, 3, 5, 7, 8 })
                foreach (var w in new[] { 0, 2, 4 })
                    foreach (var m in new[] { 0, 1, 2, 3 })
                        foreach (var s in new[] { ShieldShape.None, ShieldShape.Buckler, ShieldShape.Tower })
                        {
                            var b = new ForgedBlade(l, w, 0, 0, 0, 0, m, s);
                            var k = StyleBalance._melee(b.Id) / styles;
                            if (k < low) (low, lowId) = (k, b.Id);
                            if (k > high) (high, highId) = (k, b.Id);
                            if (m == 3 && s == ShieldShape.None) System.Console.WriteLine($"  {b.Id} {b.Name} peso {b.Weight:0.00} daño {b.Profile.Damage:0.0} rapidez {b.Profile.Speed:0.00} parry {b.Profile.ParryWindow:0.00} → {k:0.00}");
                        }
            System.Console.WriteLine($"  de {low:0.00} ({lowId}) a {high:0.00} ({highId})");
            True(low > 0.85 && high < 1.15, $"{low} {high}");
        });
        Comprobar.Test("la Barrera cubre a la compañera de al lado, no a la que está lejos ni por la espalda", () =>
        {
            double Hurt(double at, double wild, bool up)
            {
                var f = new ActionFight(1, DartList<Fighter>.Of([new Fighter(SpellsTestLib.Mon("w0", Side.Wild))]), seed: 1);
                var mine = new Fighter(SpellsTestLib.Mon("c0", Side.Party), owner: "a");
                f.Join("a", mine);
                f.Players["a"].Pos.SetValues(0, 100, 0);
                mine.Pos.SetValues(at, 100, 0);
                f.Fighters["w0"].Pos.SetValues(at, 100, wild);
                if (up) f.Players["a"].Ward.SetValues(0, 0, 1);
                var was = mine.C.Hp;
                f._creatureStrike(f.Fighters["w0"], mine, null);
                // Lo que se manda a los amigos lleva la Barrera.
                True(ActionFight.FromJson(f.ToJson()).Players["a"].Ward.Z == (up ? 1 : 0), "viaja");
                return was - mine.C.Hp;
            }
            True(Hurt(1, 2, false) > 0, "sin Barrera duele");
            True(Hurt(1, 2, true) == 0, "al lado, cubierta");
            True(Hurt(3, 2, true) > 0, "lejos, no");
            True(Hurt(1, -4, true) > 0, "por la espalda, no");
        });
        Comprobar.Test("con hoja liviana los parry se encadenan sin soltar; con la de siempre no", () =>
        {
            int Chain(string id)
            {
                var m = new Melee(Weapons.Of(id));
                m.Step(1, false, false);
                m.Step(0.016, false, true);
                var got = 0;
                for (var hit = 0; hit < 3; hit++)
                {
                    if (m.Receive(true, 1) == GuardResult.Parried) got++;
                    for (var i = 0; i < 12; i++) m.Step(1 / 60.0, false, true);
                }
                return got;
            }
            Comprobar.Expect(Chain(Katana.Id), 3);
            Comprobar.Expect(Chain(CombatItems.Espada), 1);
        });
    }
}
