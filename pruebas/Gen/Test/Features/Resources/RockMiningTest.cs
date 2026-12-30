// Traducido de test/features/resources/rock_mining_test.dart.
#nullable disable
namespace Worldloom.Test.Features.Resources;

public static partial class RockMiningTestLib
{

    /// <summary>Picar las piedras del mundo (`recursos.md` §5.12).</summary>
    public static ResourceNode _rock(long id = 9001, double width = 1.0)
    {
        return new ResourceNode(id: id, kind: NodeKind.Rock, @base: Vector3.Create(0.0, 100.0, 0.0), up: Vector3.Create(0.0, 1.0, 0.0), height: 0.6 * width, trunkRadius: 0.0, scale: width);
    }

    /// <summary>
    /// Juega un golpe de pico como el anfitrión y lo aplica a [w] (y a
    /// [also], otra PC). Devuelve lo que soltó.
    /// </summary>
    public static DartList<DartMap<string, object>> _pick(WorldAuthority a, ResourceNode n, double t, double angle, DartList<WorldChanges> also = null)
    {
        also ??= new DartList<WorldChanges>();
        DartList<DartMap<string, object>> dropped = new DartList<DartMap<string, object>>();
        var changes = a.Handle(new DartMap<string, object>
        {
            { "k", "golpe" },
            { "n", n.Id },
            { "node", WorldAuthorityLib.NodeJson(n) },
            { "a", angle },
            { "d", 1.0 },
            { "p", WorldChangesLib.VecJson(n.Base + Vector3.Create(0.5, 0.3, 0.0)) },
            { "j", "yo" },
        }, t);
        foreach (var c in changes)
        {
            a.World.Apply(c, me: "yo");
            foreach (var w in also)
            {
                w.Apply(c, me: "otro");
            }
            foreach (var d in (D.AsList<object>(c["sueltos"])) ?? new DartList<object>())
            {
                dropped.Add((D.AsMap<object, object>(d)).Cast<string, object>());
            }
        }
        return dropped;
    }

    public static long _count(DartList<DartMap<string, object>> drops, string item)
    {
        return drops.Where((DartMap<string, object> d) => D.Eq(d["o"], item)).Fold(0L, (long s, DartMap<string, object> d) => s + D.ToInt((D.Num(d["c"]))));
    }

    public static void MainOf()
    {
        Comprobar.Group("golpes y botín", () =>
        {
            Comprobar.Test("las grandes aguantan más golpes (3 a 12)", () =>
            {
                Comprobar.Expect(RockTuning.HitsToBreak(0.35), 4L);
                Comprobar.Expect(RockTuning.HitsToBreak(1.0), 6L);
                Comprobar.Expect(RockTuning.HitsToBreak(3.5), 12L);
                Comprobar.Expect(RockTuning.HitsToBreak(9.0), 12L);
                Comprobar.Expect(ChoppingLib.HitsFor(RockMiningTestLib._rock(width: 1.0)), 6L);
            });
            foreach (double width in DartList<double>.Of(new double[] { 0.35, 1.0, 1.4, 2.5, 3.5 }))
            {
                Comprobar.Test($"ancho {D.S(width)}: lascas con piedra y se parte al tope", () =>
                {
                    var w = new WorldChanges();
                    var other = new WorldChanges();
                    var a = new WorldAuthority(w);
                    var n = RockMiningTestLib._rock(width: width);
                    long need = RockTuning.HitsToBreak(width);
                    DartList<DartMap<string, object>> drops = new DartList<DartMap<string, object>>();
                    long chips = 0;
                    for (long h = 1; h <= need; h++)
                    {
                        Comprobar.Expect(w.PresenceOf(n.Id, (double)h).Show, NodeShow.Present);
                        var d = RockMiningTestLib._pick(a, n, h * 100.0, h * 0.7, also: DartList<WorldChanges>.Of(new WorldChanges[] { other }));
                        drops.AddAll(d);
                        if (h < need && d.IsNotEmpty)
                        {
                            chips++;
                        }
                    }
                    // Una lasca por etapa (25, 50 y 75 %), cada una con 1 piedra.
                    Comprobar.Expect(chips, 3L);
                    Comprobar.Expect(w.PresenceOf(n.Id, 1e6).Show, NodeShow.Gone);
                    Comprobar.Expect(w.Chipped.ContainsKey(n.Id), Comprobar.IsFalse);
                    (long Flint, long Stone) y = Yields.Rock(width, ChoppingLib.RollOf(n.Id, 6L));
                    Comprobar.Expect(RockMiningTestLib._count(drops, Items.Piedra), y.Stone);
                    Comprobar.Expect(RockMiningTestLib._count(drops, Items.Pedernal), y.Flint);
                    // La otra PC ve lo mismo.
                    Comprobar.Expect(other.PresenceOf(n.Id, 1e6).Show, NodeShow.Gone);
                    // Rota no da más.
                    Comprobar.Expect(RockMiningTestLib._pick(a, n, 1e7, 0.0), Comprobar.IsEmpty);
                });
            }
            Comprobar.Test("las lascas no se curan y se guardan", () =>
            {
                var w = new WorldChanges();
                var a = new WorldAuthority(w);
                var n = RockMiningTestLib._rock(width: 2.0);
                RockMiningTestLib._pick(a, n, 0.0, 0.3);
                RockMiningTestLib._pick(a, n, 10.0, 0.4);
                // Mucho después (pasó la cura de la muesca) sigue en 2 golpes.
                RockMiningTestLib._pick(a, n, 10L + ChopTuning.NotchHeal * 10L, 0.5);
                Comprobar.Expect(w.Chipped[n.Id].Damage, 3L);
                var back = new WorldChanges();
                back.LoadJson(w.ToJson(1e6).Cast<string, object>());
                Comprobar.Expect(back.Chipped[n.Id].Damage, 3L);
                Comprobar.Expect(back.Chipped[n.Id].Sides, DartList<double>.Of(new double[] { 0.3, 0.4, 0.5 }));
                // Y la rota sigue rota al cargar.
                for (long i = 0; i < RockTuning.HitsToBreak(2.0); i++)
                {
                    RockMiningTestLib._pick(a, n, 1e6 + i, 0.0);
                }
                var saved = new WorldChanges();
                saved.LoadJson(w.ToJson(1e9).Cast<string, object>());
                Comprobar.Expect(saved.PresenceOf(n.Id, 1e9).Show, NodeShow.Gone);
            });
        });
        Comprobar.Group("la forma: lascas y pedazos", () =>
        {
            for (long vLoop = 0; vLoop < RockVariantsLib.RockVariantCount; vLoop++)
            {
                long v = vLoop;
                Comprobar.Test($"variante {v}: cada lasca la achica con una cara fresca", () =>
                {
                    var full = RockSolid.Variant(7L, v);
                    Comprobar.Expect(full.Ids.Where((long i) => i >= RockSolid.FreshId), Comprobar.IsEmpty);
                    var prev = full;
                    DartList<Vector3> sides = new DartList<Vector3>();
                    for (long k = 0; k < 3; k++)
                    {
                        double a = k * 2.1;
                        sides.Add(Vector3.Create(System.Math.Cos(a), 0.0, System.Math.Sin(a)));
                        var s = RockBreaker.Chipped(full, sides);
                        var d = ((Vector3)(object)sides.Last);
                        var n = ((d * System.Math.Cos(RockBreaker.ChipTilt)) + Vector3.Create(0.0, System.Math.Sin(RockBreaker.ChipTilt), 0.0));
                        n.Normalize();
                        // Llega menos lejos del lado del golpe.
                        Comprobar.Expect(s.Reach(n), Comprobar.LessThan(prev.Reach(n) - 0.02));
                        Comprobar.Expect(s.Ids.Where((long i) => i >= RockSolid.FreshId).Length, Comprobar.GreaterThanOrEqualTo(1L));
                        // Todo lo nuevo queda dentro de la piedra de antes.
                        foreach (var p in s.Vertices)
                        {
                            foreach (var f in prev.Faces)
                            {
                                var fn = RockMiningTestLib._normal(f);
                                Comprobar.Expect(fn.Dot(p - ((Vector3)(object)f.First)), Comprobar.LessThan(1e-5));
                            }
                        }
                        // Las caras que quedan conservan su tono (su índice).
                        foreach (long id in s.Ids)
                        {
                            if (id < RockSolid.FreshId)
                            {
                                Comprobar.Expect(id, Comprobar.LessThan(full.Faces.Length));
                            }
                        }
                        prev = s;
                    }
                    // La malla: cerrada en triángulos, piedra (alfa 0,6), frescas más
                    // claras.
                    var m = prev.Mesh;
                    Comprobar.Expect(D.Mod(m.Indices.Length, 3), 0L);
                    for (long i = 0; i < m.VertexCount; i++)
                    {
                        Comprobar.Expect((double)m.Colors[i * 4 + 3], Comprobar.CloseTo(0.6, 1e-6));
                    }
                });
                Comprobar.Test($"variante {v}: se parte en 4 pedazos que suman la piedra", () =>
                {
                    var s = RockBreaker.Chipped(RockSolid.Variant(7L, v), DartList<Vector3>.Of(new Vector3[] { Vector3.Create(1.0, 0.0, 0.0), Vector3.Create(0.0, 0.0, 1.0) }));
                    var parts = RockBreaker.Shatter(s, 0.7);
                    Comprobar.Expect(parts.Length, 4L);
                    Comprobar.Expect(parts.Fold(0.0, (double t, RockSolid p) => t + RockMiningTestLib._volume(p)), Comprobar.CloseTo(RockMiningTestLib._volume(s), RockMiningTestLib._volume(s) * 1e-3));
                    foreach (var p in parts)
                    {
                        Comprobar.Expect(RockMiningTestLib._volume(p), Comprobar.GreaterThan(RockMiningTestLib._volume(s) * 0.05));
                    }
                });
            }
        });
        Comprobar.Group("los pedazos con física", () =>
        {
            Comprobar.Test("caen, no se hunden en el suelo plano y se duermen", () =>
            {
                const double ground = 100.0;
                double floor(Vector3 _)
                {
                    return ground;
                }
                var corners = D.Build(new DartList<Vector3>(), l1_ =>
                {
                    foreach (double x in DartList<double>.Of(new double[] { -0.1, 0.1 }))
                    {
                        foreach (double y in DartList<double>.Of(new double[] { -0.08, 0.08 }))
                        {
                            foreach (double z in DartList<double>.Of(new double[] { -0.12, 0.12 }))
                            {
                                l1_.Add(Vector3.Create(x, y, z));
                            }
                        }
                    }
                });
                var s = RockShard.Burst(Vector3.Create(0.2, ground + 0.4, 0.0), corners, Vector3.Create(0.0, ground + 0.3, 0.0), Vector3.Create(0.0, 1.0, 0.0), 0.15, 3L);
                double t = 0.0;
                while ((!s.Asleep) && t < 6L)
                {
                    s.Advance(RockShard.Step, floor);
                    t += RockShard.Step;
                    foreach (var c in corners)
                    {
                        var p = s.Center + s.Orientation.Rotated(c);
                        Comprobar.Expect(p.Length, Comprobar.GreaterThan(ground - 0.01));
                    }
                }
                Comprobar.Expect(s.Asleep, Comprobar.IsTrue);
                Comprobar.Expect(t, Comprobar.LessThanOrEqualTo(RockShard.MaxLife + 1e-6));
                // Apoyado: cerca del suelo, salió hacia afuera.
                Comprobar.Expect(s.Center.Length - ground, Comprobar.LessThan(0.2));
                Comprobar.Expect(s.Center.X, Comprobar.GreaterThan(0.2));
            });
        });
    }

    public static Vector3 _normal(DartList<Vector3> f)
    {
        var n = new Vector3(default(Vector3.CtorZero));
        for (long i = 0; i < f.Length; i++)
        {
            var a = f[i];
            var b = f[D.Mod((i + 1), f.Length)];
            n.X += (a.Y - b.Y) * (a.Z + b.Z);
            n.Y += (a.Z - b.Z) * (a.X + b.X);
            n.Z += (a.X - b.X) * (a.Y + b.Y);
        }
        return n.Normalized();
    }

    /// <summary>Volumen de un poliedro convexo (pirámides desde su centro).</summary>
    public static double _volume(RockSolid s)
    {
        var c = s.Center;
        double v = 0.0;
        foreach (var f in s.Faces)
        {
            for (long i = 1; i + 1 < f.Length; i++)
            {
                v += System.Math.Abs((f[0] - c).Dot((f[i] - c).Cross(f[i + 1] - c))) / 6L;
            }
        }
        return v;
    }
}
