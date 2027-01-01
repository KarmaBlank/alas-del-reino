#nullable disable
using System.Collections.Generic;
using Worldloom.Features.Villages.Domain;
namespace Worldloom.Test;

/// <summary>El pueblo vivo (`vida_y_economia.md` §13).</summary>
public static partial class PuebloVivoTestLib
{
    static readonly FolkHome[] _homes = [FolkHome.Plains, FolkHome.Mountains, FolkHome.Forest, FolkHome.Coast, FolkHome.Peaks];
    static TownBrief Town(long seed, int n) { int people = new[] { 3, 4, 6, 10, 12, 14, 30, 36 }[n % 8]; return new(n * 7 + 1, seed, people, people < 8 ? people : people - 4, _homes[n % 5], n % 5 == 3); }

    /// <summary>`WL_NUMEROS=archivo`: deja ahí lo medido.</summary>
    static void Say(string t) { if (System.Environment.GetEnvironmentVariable("WL_NUMEROS") is { } f) System.IO.File.AppendAllText(f, t + "\n"); }

    public static void MainOf()
    {
        Comprobar.Test("la libreta vuelve igual del archivo y del mensaje, y lo roto se descarta", () =>
        {
            string path = System.IO.Path.Combine(System.IO.Path.GetTempPath(), $"wl-pueblos-{System.Guid.NewGuid():N}.json");
            try
            {
                var notes = new List<TownNote> { new(4611686018427387001L, 12, Good.Metal, 490, 123456789012345L, true), new(8, 3, Good.Wood, -120, 7, false) };
                var ledger = new Worldloom.Features.Villages.Data.TownLedger(new DartFile(path));
                ledger.Save(42, notes); ledger.Save(7, [notes[1]]);
                var back = new Worldloom.Features.Villages.Data.TownLedger(new DartFile(path)).Load(42);
                Comprobar.Expect(back.Count, 2);
                Comprobar.Expect(back[0] == notes[0] && back[1] == notes[1], true);
                Comprobar.Expect(ledger.Load(99).Count, 0);
                var far = Worldloom.Features.Villages.Data.TownLedger.Read(D.JsonDecode(D.JsonEncode(Worldloom.Features.Villages.Data.TownLedger.Pack(notes[0]))), false);
                Comprobar.Expect(far == notes[0] with { Mine = false }, true);
                foreach (var bad in new[] { "[1,2]", "[1,2,9,4,5]", "[1,2,0,99999999,5]", "[1,2,\"x\",4,5]", "{}", "3" })
                    Comprobar.Expect(Worldloom.Features.Villages.Data.TownLedger.Read(D.JsonDecode(bad), false) is null, true);
                // Dos jugadores con las mismas notas en otro orden ven el mismo pueblo.
                var b = Town(42, 3); var x = new TownLife(b); var y = new TownLife(b);
                TownNote n1 = new(b.Id, 5, Good.Wood, 300, 1, true), n2 = new(b.Id, 9, Good.Food, -80, 2, true);
                x.Note(n1); x.Note(n2); y.Dawn(30); y.Note(n2); y.Note(n1); y.Note(n1);
                for (long d = 0; d < 60; d++) for (int g = 0; g < TownState.Goods; g++) Comprobar.Expect(x.Dawn(d).Stock[g] == y.Dawn(d).Stock[g], true);
            }
            finally { System.IO.File.Delete(path); }
        });
        foreach (var seed in new[] { 42L, 7L, 90210L })
            Comprobar.Test($"semilla {seed}: 5000 días sin vaciarse ni acumular sin fin", () =>
            {
                const int towns = 40, days = 5000;
                int needy = 0, asks = 0, switches = 0, worstHunger = 0;
                var lack = new int[TownState.Goods]; var full = new int[TownState.Goods];
                for (int n = 0; n < towns; n++)
                {
                    var t = new TownLife(Town(seed, n));
                    int hunger = 0; long last = -99;
                    for (long d = 0; d < days; d++)
                    {
                        var s = t.Dawn(d);
                        hunger = s.Stock[0] <= 0.01 ? hunger + 1 : 0;
                        worstHunger = System.Math.Max(worstHunger, hunger);
                        for (int g = 0; g < TownState.Goods; g++)
                        {
                            Comprobar.Expect(t.Level((Good)g, d), Comprobar.LessThanOrEqualTo(TownLife.Cap + 1e-9));
                            if (t.Lacks((Good)g, d)) lack[g]++;
                            if (t.Spare((Good)g, d)) full[g]++;
                        }
                        if (s.Switched != last && s.Switched >= 0) { switches++; last = s.Switched; }
                        int a = TownNeeds.Of(t, d).Count;
                        asks += a; if (a > 0) needy++;
                    }
                }
                double all = towns * days;
                Say($"  piden algo {needy / all:P0} de los días, {asks / all:0.00} cosas; hambre más larga {worstHunger}; cambios de oficio cada {all / switches:0} días; falta {string.Join(" ", System.Array.ConvertAll(lack, x => $"{x / all:P0}"))}; sobra {string.Join(" ", System.Array.ConvertAll(full, x => $"{x / all:P0}"))}");
                Comprobar.Expect(worstHunger, Comprobar.LessThanOrEqualTo(20));
                Comprobar.Expect(needy / all, Comprobar.GreaterThan(0.2)); Comprobar.Expect(needy / all, Comprobar.LessThan(0.8));
            });
        Comprobar.Test("la libreta en cualquier orden da lo mismo, y ayudar se nota", () =>
        {
            var b = Town(42, 4);
            var notes = new List<TownNote> { new(b.Id, 3, Good.Wood, 1234, 1, true), new(b.Id, 9, Good.Metal, 500, 2, true), new(b.Id, 3, Good.Food, -400, 3, false), new(b.Id, 30, Good.Stone, 900, 4, true) };
            TownLife one = new(b), two = new(b);
            foreach (var n in notes) one.Note(n);
            two.Dawn(60);
            for (int i = notes.Count - 1; i >= 0; i--) { two.Note(notes[i]); two.Note(notes[i]); }
            for (int g = 0; g < TownState.Goods; g++) Comprobar.Expect(two.Has((Good)g, 60), one.Has((Good)g, 60));
            // Una falta real: al entregarla deja de pedirse.
            for (long d = 0; d < 400; d++)
            {
                var need = TownNeeds.Of(one, d);
                if (need.Count == 0) continue;
                one.Note(new(b.Id, d, need[0].What, need[0].Cents, 99, true));
                if (!(!TownNeeds.Of(one, d).Exists(x => x.What == need[0].What))) throw new System.Exception("ya no lo pide");
                if (!(TownNeeds.Talk(one, d, 0, _ => "Ana").Count > 0)) throw new System.Exception("lo cuentan");
                return;
            }
            throw new System.Exception("nunca faltó nada");
        });
        Comprobar.Test("avanzar un pueblo 1000 días cuesta poco", () =>
        {
            new TownLife(Town(1, 3)).Dawn(1000);
            var w = System.Diagnostics.Stopwatch.StartNew();
            new TownLife(Town(2, 7)).Dawn(1000);
            Say($"  {w.Elapsed.TotalMilliseconds:0.0} ms");
            Comprobar.Expect(w.Elapsed.TotalMilliseconds, Comprobar.LessThan(10.0));
        });
        Comprobar.Test("los caminos rodean y todos duermen en su casa", () =>
        {
            var bare = new PlanetConfig(seed: 42L);
            var config = bare.WithAtlas(AtlasBuilder.Build(bare));
            var world = VillagePlanner.Build(config);
            int towns = 0, legs = 0, lost = 0, late = 0, people = 0, noStore = 0, noSpot = 0, cross = 0, points = 0; double worst = 0;
            foreach (var v in world.Villages)
            {
                if (!v.Inhabited || v.People.Length < 2) continue;
                if (++towns > 40 && v.Kind != VillageKind.City && v.Kind != VillageKind.Metropolis) continue;
                var life = new TownLife(TownBrief.Of(v, world.Roster, 42));
                var w = System.Diagnostics.Stopwatch.StartNew();
                var yard = TownYard.For(config, v);
                var crafts = life.Dawn(5).Crafts;
                var day = yard.Day(crafts, 5, 60);
                worst = System.Math.Max(worst, w.Elapsed.TotalMilliseconds);
                lost += yard.Lost;
                if (yard.Store is null) noStore++;
                foreach (var c in crafts) if (c != Craft.Farmer && yard.Spots[(int)c] is null) noSpot++;
                foreach (var l in day)
                {
                    if (l is null) continue;
                    people++;
                    for (int n = 0; n < l.Length; n++)
                    {
                        legs++;
                        double end = l[n].From + Routine.Length(l[n].Path) / (Routine.Speed * v.Scale * 60);
                        if (n + 1 < l.Length && end > l[n + 1].From + 1e-6) throw new System.Exception("sale antes de llegar");
                        if (n == l.Length - 1 && end > 23.4) late++;
                        var p = l[n].Path;
                        // Lejos de sus puntas (la puerta está pegada a la casa), ningún punto cae en algo.
                        for (int i = 12; i + 12 < p.Length; i += 3) { points++; if (yard.Blocked(p[i], p[i + 1])) cross++; }
                    }
                }
            }
            Say($"  {towns} pueblos, {people} personas, {legs} tramos, perdidos {lost}, tarde {late}, sin almacén {noStore}, sin puesto {noSpot}, puntos en algo {cross}/{points}, el peor {worst:0} ms");
            Comprobar.Expect(noStore, 0); Comprobar.Expect(late, 0);
            Comprobar.Expect(lost / (double)legs, Comprobar.LessThan(0.01));
            Comprobar.Expect(cross / (double)points, Comprobar.LessThan(0.02));
        });
    }
}
