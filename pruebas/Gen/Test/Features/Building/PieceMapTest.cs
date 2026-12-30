// Traducido de test/features/building/piece_map_test.dart.
#nullable disable
namespace Worldloom.Test.Features.Building;
using Inventory = global::Worldloom.Features.Inventory.Domain.Inventory;
using Pieces = global::Worldloom.Features.Building.Domain.Pieces;

public static partial class PieceMapTestLib
{

    // La lista de piezas por obra y sus marcas (`rendimiento.md` §10.12).
    public static void MainOf()
    {
        var types = DartList<string>.Unmodifiable(new string[]
        {
            Pieces.Pared,
            Pieces.Suelo,
            Pieces.Cofre,
            Pieces.Pared,
            "horno",
            "lenera",
        });
        PieceRecord rec(long id, long @base, string type, DartRandom r)
        {
            return new PieceRecord(id: id, @base: @base, type: type, x: r.NextDouble() * 30L, z: r.NextDouble() * 30L, h: 0.0, yaw: 0.0, author: "", born: 0.0);
        }
        Comprobar.Test("da lo mismo que recorrer todas, tras 3000 cambios al azar", () =>
        {
            var r = new DartRandom(7L);
            var s = new BuildState();
            for (long k = 0; k < 3000; k++)
            {
                long id = 1 + r.NextInt(400L);
                long roll = r.NextInt(100L);
                if (roll < 65)
                {
                    long @base = (s.Pieces[id] is { } t1_ ? ((long?)t1_.Base) : default(long?)) ?? (1 + r.NextInt(4L));
                    s.Pieces[id] = rec(id, @base, types[r.NextInt(types.Length)], r);
                }
                else if (roll < 99)
                {
                    s.Pieces.Remove(id);
                }
                else if ((D.Mod(k, 7)) == 0)
                {
                    s.Pieces.Clear();
                }
                if ((D.Mod(k, 10)) != 0)
                {
                    continue;
                }
                for (long b = 1; b <= 4; b++)
                {
                    var all = D.Build(new DartList<PieceRecord>(), l2_ =>
                    {
                        foreach (var p in s.Pieces.Values)
                        {
                            if (p.Base == b)
                            {
                                l2_.Add(p);
                            }
                        }
                    });
                    Comprobar.Expect(s.PiecesOf(b).ToList(), all);
                    Comprobar.Expect(s.CountOf(b), all.Length);
                    Comprobar.Expect(s.Pieces.Usable(b), D.Build(new DartList<PieceRecord>(), l3_ =>
                    {
                        foreach (var p in all)
                        {
                            if (p.Def.Use != PieceUse.None)
                            {
                                l3_.Add(p);
                            }
                        }
                    }));
                    foreach (var u in DartList<PieceUse>.Of(new PieceUse[] { PieceUse.Chest, PieceUse.Kiln, PieceUse.Stable }))
                    {
                        var want = D.Build(new DartList<PieceRecord>(), l4_ =>
                        {
                            foreach (var p in all)
                            {
                                if (p.Def.Use == u)
                                {
                                    l4_.Add(p);
                                }
                            }
                        });
                        want.Sort((PieceRecord a, PieceRecord b2) => D.Compare(a.Id, b2.Id));
                        Comprobar.Expect(s.Pieces.WithUse(b, u), want);
                        Comprobar.Expect(s.HasUse(b, u), want.IsNotEmpty);
                    }
                    Comprobar.Expect(s.ExtentOf(b), all.Fold(0.0, (double m, PieceRecord p) => System.Math.Max(m, System.Math.Sqrt(p.X * p.X + p.Z * p.Z))));
                }
            }
        });
        Comprobar.Test("solo cambia la marca de la obra tocada", () =>
        {
            var r = new DartRandom(1L);
            var s = new BuildState();
            s.Pieces[1L] = rec(1L, 1L, Pieces.Pared, r);
            s.Pieces[2L] = rec(2L, 2L, Pieces.Pared, r);
            long one = s.SolidRevOf(1L);
            long two = s.SolidRevOf(2L);
            long all = s.LayoutRev;
            s.Pieces.Remove(1L);
            Comprobar.Expect(s.SolidRevOf(1L), Comprobar.IsNot(one));
            Comprobar.Expect(s.SolidRevOf(2L), two);
            Comprobar.Expect(s.LayoutRev, Comprobar.GreaterThan(all));
        });
        Comprobar.Test("un cofre que recibe algo no toca lo construido; una puerta sí", () =>
        {
            var s = new BuildState();
            s.Apply(new DartMap<string, object>
            {
                { "k", "fundada" },
                { "b", 1L },
                { "c", DartList<double>.Of(new double[] { 0.0, 100.0, 0.0 }) },
                { "u", DartList<double>.Of(new double[] { 0.0, 1.0, 0.0 }) },
                { "s", 1L },
            });
            void put(long id, string type, double x)
            {
                s.Apply(new DartMap<string, object>
                {
                    { "k", "construida" },
                    { "i", id },
                    { "b", 1L },
                    { "o", type },
                    { "x", x },
                    { "z", 0.0 },
                    { "h", 0.0 },
                    { "g", 0.0 },
                    { "l", true },
                    { "s", id },
                });
            }
            var door = Pieces.All.FirstWhere((PieceDef d) => d.Use == PieceUse.Door).Id;
            put(10L, Pieces.Cofre, 0.0);
            put(11L, door, 3.0);
            long layout = s.LayoutRev;
            long solid = s.SolidRevOf(1L);
            long told = s.Revision;
            long piece = s.Pieces.RevOf(1L);
            s.Apply(new DartMap<string, object>
            {
                { "k", "ayuda" },
                { "b", 1L },
                { "c", 10L },
                { "o", new DartMap<string, long> { { "madera", 3L } } },
                { "s", 12L },
            });
            Comprobar.Expect(s.Chests[10L].Count("madera"), 3L);
            Comprobar.Expect(s.Revision, Comprobar.GreaterThan(told));
            Comprobar.Expect(s.LayoutRev, layout);
            Comprobar.Expect(s.SolidRevOf(1L), solid);
            s.Apply(new DartMap<string, object> { { "k", "puerta" }, { "p", 11L }, { "a", true }, { "s", 13L } });
            Comprobar.Expect(s.SolidRevOf(1L), Comprobar.GreaterThan(solid));
            Comprobar.Expect(s.Pieces.RevOf(1L), piece);
        });
    }
}
