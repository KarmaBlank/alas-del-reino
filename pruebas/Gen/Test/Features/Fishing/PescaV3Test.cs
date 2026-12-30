// Traducido de test/features/fishing/pesca_v3_test.dart.
#nullable disable
namespace Worldloom.Test.Features.Fishing;


/// <summary>
/// Pesca v3 (`pesca_y_cocina.md` §4.2.15): hilo tenso, pican los peces que
/// se ven y población por lugar.
/// Un planeta de radio 200 con un lago de montaña (agua dulce) en un
/// círculo de [lakeR] u alrededor de +Y, y tierra en el resto.
/// </summary>
public partial class PescaV3TestWorld : WaterGround
{
    public const double Surface = 210.0;
    public const double Floor = 207.0;
    public static readonly Vector3 Top = Vector3.Create(0.0, 1.0, 0.0);
    public readonly double LakeR;

    public PescaV3TestWorld(double lakeR = 6.0)
    {
        this.LakeR = lakeR;
    }

    public bool _inLake(Vector3 d)
    {
        return System.Math.Acos(D.Clamp((double)d.Normalized().Dot(Top), -1.0, 1.0)) * 200L < LakeR;
    }

    public bool IsWater(Vector3 d)
    {
        return _inLake(d);
    }

    public double SurfaceRadius(Vector3 d)
    {
        return _inLake(d) ? Surface : Floor + 0.5;
    }

    public double FloorRadius(Vector3 d)
    {
        return _inLake(d) ? Floor : Floor + 0.5;
    }
}
public static partial class PescaV3TestLib
{

    public static FishingMinigame _fighting(double tension = 0.1)
    {
        var rnd = new DartRandom(3L);
        var g = new FishingMinigame((() => rnd.NextDouble()));
        g.Press();
        g.Tick(0.5 * FishingTuning.ChargeSec);
        g.Release();
        g.Tick(FishingTuning.FlySec + 0.02);
        g.Tick(g.BiteAt + 0.02);
        g.Hook(new FishCatch(new FishDef("p", "P", FishWater.Sea, FishRarity.Common, minCm: 1L, maxCm: 2L, color: 0L), 1L));
        g.Tension = tension;
        g.Mood = FishMood.Run;
        return g;
    }

    public static void MainOf()
    {
        Comprobar.Group("hilo", () =>
        {
            Comprobar.Test("con el pez tirando va recto aunque haya poca tensión", () =>
            {
                foreach (double t in DartList<double>.Of(new double[] { 0.05, 0.25, 0.4, 0.9 }))
                {
                    var g2 = PescaV3TestLib._fighting(tension: t);
                    Comprobar.Expect(RodAim.TautTarget(g2), Comprobar.GreaterThan(0.9), reason: $"tensión {D.S(t)}");
                }
                // Cansado y sin recoger, sigue flojo.
                var g = PescaV3TestLib._fighting(tension: 0.3);
                g.Mood = FishMood.Tired;
                Comprobar.Expect(RodAim.TautTarget(g), Comprobar.LessThan(0.3));
            });
            var up = Vector3.Create(0.0, 1.0, 0.0);
            var tip = Vector3.Create(0.0, 101.2, 0.0);
            var bobber = Vector3.Create(5.0, 100.0, 0.0);
            bobber.Normalize();
            bobber.Scale(100.0);
            var side = Vector3.Create(0.0, 0.0, 1.0);
            FishingLine settle(double taut, Vector3 wind = null, double secs = 4.0)
            {
                var l = new FishingLine();
                l.Reset(tip, bobber);
                for (double t = 0.0; t < secs; t += (double)1L / 60L)
                {
                    l.Update((double)1L / 60L, tip, bobber, up, (Vector3 d) => 100.0, taut, t, wind: wind);
                }
                return l;
            }
            // Lo más que se corre de lado el sedal.
            double drift(FishingLine l)
            {
                return l.Points.Map((Vector3 p) => System.Math.Abs(p.Dot(side))).Fold(0.0, System.Math.Max);
            }
            Comprobar.Test("flojo: una curva suave con tope, corta o larga", () =>
            {
                var far = Vector3.Create(20.0, 100.0, 0.0);
                far.Normalize();
                far.Scale(100.0);
                foreach (var to in DartList<Vector3>.Of(new Vector3[] { bobber, far }))
                {
                    var l = new FishingLine();
                    l.Reset(tip, to);
                    for (double t = 0.0; t < 4L; t += (double)1L / 60L)
                    {
                        l.Update((double)1L / 60L, tip, to, up, (Vector3 d2) => 99.0, 0.0, t);
                    }
                    double d = tip.DistanceTo(to);
                    double sag = l.SagBelow(up);
                    Comprobar.Expect(sag, Comprobar.GreaterThan(0.1), reason: $"se ve la curva a {D.S(d)} u");
                    Comprobar.Expect(sag, Comprobar.LessThanOrEqualTo(System.Math.Min(0.08 * d, 0.6) + 1e-6));
                    Comprobar.Expect(l.Slack, Comprobar.LessThanOrEqualTo(0.1 * d));
                }
            });
            Comprobar.Test("lo que sobra lo recoge el carrete, con freno", () =>
            {
                var l = new FishingLine();
                l.Reset(tip, bobber);
                for (double t = 0.0; t < 4L; t += (double)1L / 60L)
                {
                    l.Update((double)1L / 60L, tip, bobber, up, (Vector3 d) => 99.0, 0.0, t);
                }
                double rest = l.Slack;
                // El corcho se viene 2 u: sobra hilo de golpe…
                var near = Vector3.Create(3.0, 100.0, 0.0);
                near.Normalize();
                near.Scale(100.0);
                l.Update((double)1L / 60L, tip, near, up, (Vector3 d) => 99.0, 0.0, 4.0);
                double loose = l.Slack;
                Comprobar.Expect(loose, Comprobar.GreaterThan(rest * 2L));
                // …pero la flecha no pasa del tope…
                Comprobar.Expect(l.SagBelow(up), Comprobar.LessThanOrEqualTo(0.08 * tip.DistanceTo(near) + 1e-6));
                // …y en unos segundos vuelve a la de reposo.
                for (double t = 4.0; t < 8L; t += (double)1L / 60L)
                {
                    l.Update((double)1L / 60L, tip, near, up, (Vector3 d) => 99.0, 0.0, t);
                }
                Comprobar.Expect(l.Slack, Comprobar.LessThan(loose * 0.3));
            });
            Comprobar.Test("tenso va recto aunque el pez se acerque y sobre hilo", () =>
            {
                var l = new FishingLine();
                l.Reset(tip, bobber);
                for (double t = 0.0; t < 3L; t += (double)1L / 60L)
                {
                    // El pez viene de 5 a 3 u tirando: sobra hilo, pero va tenso.
                    var to = Vector3.Create(5L - ((2L * t) / 3L), 100.0, 0.0);
                    to.Normalize();
                    to.Scale(100.0);
                    l.Update((double)1L / 60L, tip, to, up, (Vector3 d) => 99.0, 0.95, t);
                }
                Comprobar.Expect(l.Slack, Comprobar.GreaterThan(0.1));
                Comprobar.Expect(l.SagBelow(up), Comprobar.LessThan(0.01));
            });
            Comprobar.Test("el viento apenas lo mece: poco, lento y una sola curva", () =>
            {
                var l = new FishingLine();
                l.Reset(tip, bobber);
                double most = 0.0;
                double fastest = 0.0;
                double last = 0.0;
                for (double t = 0.0; t < 12L; t += (double)1L / 60L)
                {
                    l.Update((double)1L / 60L, tip, bobber, up, (Vector3 d) => 99.0, 0.0, t, wind: side);
                    double m = l.Points[12].Dot(side);
                    if (t > 4L)
                    {
                        most = System.Math.Max(most, System.Math.Abs(m));
                        fastest = System.Math.Max(fastest, System.Math.Abs((m - last)) * 60L);
                    }
                    last = m;
                }
                // Viento fuerte: a lo sumo 0,1 u de lado, despacio (< 0,1 u/s).
                Comprobar.Expect(most, Comprobar.GreaterThan(0.02));
                Comprobar.Expect(most, Comprobar.LessThanOrEqualTo(0.1));
                Comprobar.Expect(fastest, Comprobar.LessThan(0.1));
                // Una sola curva: todo hacia el mismo lado, lo más en el medio.
                var offs = D.Build(new DartList<double>(), l1_ =>
                {
                    foreach (var p in l.Points)
                    {
                        l1_.Add(p.Dot(side));
                    }
                });
                for (long i = 1; i < offs.Length - 1; i++)
                {
                    Comprobar.Expect(D.Sign(offs[i]), D.Sign(offs[12]), reason: $"punto {i}");
                    Comprobar.Expect(System.Math.Abs(offs[i]), Comprobar.LessThanOrEqualTo(System.Math.Abs(offs[12]) + 1e-9));
                }
                // Sin viento, nada; tenso, nada.
                Comprobar.Expect(drift(settle(0.0)), Comprobar.LessThan(1e-6));
                Comprobar.Expect(drift(settle(0.95, wind: side)), Comprobar.LessThan(0.001));
            });
            Comprobar.Test("con viento fuerte o en calma se ve casi igual", () =>
            {
                var calm = settle(0.0, secs: 8.0);
                var windy = settle(0.0, wind: side, secs: 8.0);
                double most = 0.0;
                for (long i = 0; i < calm.Points.Length; i++)
                {
                    most = System.Math.Max(most, calm.Points[i].DistanceTo(windy.Points[i]));
                }
                Comprobar.Expect(most, Comprobar.LessThanOrEqualTo(0.1));
            });
            Comprobar.Test("con olas, lo que flota se mece menos que el agua", () =>
            {
                // Olas de ±8 cm cada 2 s; el corcho, quieto.
                double surf(Vector3 d, double t)
                {
                    return 100L + 0.08 * System.Math.Sin(t * System.Math.PI + d.X * 40L);
                }
                var low = Vector3.Create(0.0, 100.3, 0.0);
                var l = new FishingLine();
                l.Reset(low, bobber);
                double lo = 1e9;
                double hi = -1e9;
                for (double tLoop = 0.0; tLoop < 10L; tLoop += (double)1L / 60L)
                {
                    double t = tLoop;
                    l.Update((double)1L / 60L, low, bobber, up, (Vector3 d) => surf(d, t), 0.0, t);
                    if (t > 6L)
                    {
                        double r = l.Points[16].Length;
                        lo = System.Math.Min(lo, r);
                        hi = System.Math.Max(hi, r);
                    }
                }
                // El agua sube y baja 16 cm; el sedal, mucho menos, pero se mece.
                Comprobar.Expect(hi - lo, Comprobar.LessThan(0.16 * 0.7));
                Comprobar.Expect(hi - lo, Comprobar.GreaterThan(0.02));
            });
            Comprobar.Test("la vibración sigue a la tensión, no a lo tenso", () =>
            {
                var l = settle(0.95);
                l.Update((double)1L / 60L, tip, bobber, up, (Vector3 d) => 100.0, 0.95, 1.0, strain: 0.3);
                Comprobar.Expect(l.HumAt(12L), 0L);
                l.Update((double)1L / 60L, tip, bobber, up, (Vector3 d) => 100.0, 0.95, 1.013, strain: 1.0);
                Comprobar.Expect(D.Build(new DartList<double>(), l2_ =>
                {
                    for (double t = 0.0; t < 0.2; t += 0.01)
                    {
                        l2_.Add(t);
                    }
                }).Map((double t) =>
                {
                    l.Update(0.0, tip, bobber, up, (Vector3 d) => 100.0, 0.95, t, strain: 1.0);
                    return System.Math.Abs(l.HumAt(12L));
                }).Reduce(System.Math.Max), Comprobar.GreaterThan(0.001));
            });
        });
        Comprobar.Group("población", () =>
        {
            var grid = new SurfaceGrid(200.0);
            var cell = grid.CellOf(Vector3.Create(0.0, 1.0, 0.0));
            Comprobar.Test("el mismo lugar da los mismos peces en cualquier máquina", () =>
            {
                var a = FishStock.CellFish(42L, grid, cell, new PescaV3TestWorld(), 200.0);
                var b = FishStock.CellFish(42L, grid, cell, new PescaV3TestWorld(), 200.0);
                Comprobar.Expect(a, Comprobar.IsNotEmpty);
                Comprobar.Expect(D.Build(new DartList<(long, string, long)>(), l3_ =>
                {
                    foreach (var f in a)
                    {
                        l3_.Add((f.Id, f.Fish.Def.Id, f.Fish.SizeCm));
                    }
                }), D.Build(new DartList<(long, string, long)>(), l4_ =>
                {
                    foreach (var f in b)
                    {
                        l4_.Add((f.Id, f.Fish.Def.Id, f.Fish.SizeCm));
                    }
                }));
                foreach (var f in a)
                {
                    Comprobar.Expect(f.Water, FishWater.Fresh);
                    Comprobar.Expect(f.Fish.Def.Water, FishWater.Fresh);
                    Comprobar.Expect(f.Id, Comprobar.GreaterThanOrEqualTo(FishStockRule.IdBase));
                }
            });
            Comprobar.Test("un laguito tiene pocos; una celda toda de agua llega al tope", () =>
            {
                var small = FishStock.CellFish(7L, grid, cell, new PescaV3TestWorld(lakeR: 4.0), 200.0);
                var big = FishStock.CellFish(7L, grid, cell, new PescaV3TestWorld(lakeR: 40.0), 200.0);
                Comprobar.Expect(small.Length, Comprobar.InInclusiveRange(1L, 2L));
                Comprobar.Expect(big.Length, FishStockRule.CapOf(FishWater.Fresh));
                Comprobar.Expect(FishStock.CellFish(7L, grid, cell, new PescaV3TestWorld(lakeR: 0.0), 200.0), Comprobar.IsEmpty);
            });
            Comprobar.Test("los topes por agua", () =>
            {
                Comprobar.Expect(FishStockRule.CapFor(FishWater.Fresh, 16L, 16L), 4L);
                Comprobar.Expect(FishStockRule.CapFor(FishWater.Bay, 16L, 16L), 5L);
                Comprobar.Expect(FishStockRule.CapFor(FishWater.Sea, 16L, 16L), 6L);
                Comprobar.Expect(FishStockRule.CapFor(FishWater.Deep, 16L, 16L), 3L);
                Comprobar.Expect(FishStockRule.CapFor(FishWater.Sea, 1L, 16L), 1L);
                Comprobar.Expect(FishStockRule.CapFor(FishWater.Sea, 0L, 16L), 0L);
            });
            Comprobar.Test("las casas están en el agua", () =>
            {
                var w = new PescaV3TestWorld(lakeR: 10.0);
                foreach (var f in FishStock.CellFish(3L, grid, cell, w, 200.0))
                {
                    Comprobar.Expect(w.IsWater(f.Home.Normalized()), Comprobar.IsTrue);
                    Comprobar.Expect(f.Home.Length, Comprobar.CloseTo(210L, 1e-3));
                }
            });
            Comprobar.Test("pescar los de un laguito los acaba; vuelven de a uno a su tiempo", () =>
            {
                var fish = FishStock.CellFish(9L, grid, cell, new PescaV3TestWorld(lakeR: 40.0), 200.0);
                var state = new WildState();
                const double age = 1000.0;
                foreach (var f in fish)
                {
                    state.Kill(f.Id, age + FishStockRule.RespawnFor(f.Id));
                }
                Comprobar.Expect(fish.Where((StockFish f) => state.Alive(f.Id, age + 1L)), Comprobar.IsEmpty);
                var back = D.Build(new DartList<double>(), l5_ =>
                {
                    foreach (var f in fish)
                    {
                        l5_.Add(FishStockRule.RespawnFor(f.Id));
                    }
                });
                back.Sort();
                Comprobar.Expect(D.R(back.First), Comprobar.GreaterThanOrEqualTo(FishStockRule.RespawnSec * 0.75));
                Comprobar.Expect(D.R(back.Last), Comprobar.LessThanOrEqualTo(FishStockRule.RespawnSec * 1.25));
                // No todos a la vez.
                Comprobar.Expect(D.R(back.Last) - D.R(back.First), Comprobar.GreaterThan(5L));
                Comprobar.Expect(fish.Every((StockFish f) => state.Alive(f.Id, age + 600L + 1L)), Comprobar.IsTrue);
                // Lo sacado se guarda y viaja como la caza (fauna.json, f8mundo).
                var copy = new WildState();
                copy.LoadJson(state.ToJson());
                Comprobar.Expect(fish.Where((StockFish f) => copy.Alive(f.Id, age + 1L)), Comprobar.IsEmpty);
            });
            Comprobar.Test("los ids no chocan con los de los animales", () =>
            {
                var c = new SurfaceCell(2L, 10L, 11L);
                long id = FishStockRule.IdOf(1L, c, 3L);
                Comprobar.Expect(id, Comprobar.GreaterThan(D.Shl(1L, 32)));
                var animals = WildSpawner.SpawnsIn(1L, c, heightAboveSea: 5.0);
                foreach (var a in animals)
                {
                    Comprobar.Expect(a.Id, Comprobar.LessThan(FishStockRule.IdBase));
                }
            });
        });
        Comprobar.Group("orilla", () =>
        {
            // Pelea [pulls] tirones (cambios de lado) con [water] como agua y
            // devuelve dónde estuvo el pez fuera del agua (vacío: nunca).
            DartList<string> fight(System.Func<double, double, bool> water, long pulls = 200, long seed = 7)
            {
                var rnd = new DartRandom(seed);
                DartList<string> bad = new DartList<string>();
                long switches = 0;
                long fights = 0;
                while (switches < pulls && fights < 400)
                {
                    fights++;
                    var g = PescaV3TestLib._fighting(tension: 0.3);
                    g.CanSwim = water;
                    g.Distance = 4.0;
                    Comprobar.Expect(water(g.Distance, g.Lateral), Comprobar.IsTrue);
                    long side = g.FishSide;
                    for (long i = 0; i < 60L * 120L && g.Fighting; i++)
                    {
                        if ((D.Mod(i, 30)) == 0)
                        {
                            g.SteerKeys(rnd.NextDouble() * 2L - 1L);
                        }
                        g.Tick((double)1L / 60L);
                        if (g.FishSide != side)
                        {
                            side = g.FishSide;
                            switches++;
                        }
                        if (!water(g.Distance, g.Lateral))
                        {
                            bad.Add(($"d {D.ToStringAsFixed(g.Distance, 2L)} " + $"l {D.ToStringAsFixed(g.Lateral, 2L)}"));
                        }
                    }
                }
                Comprobar.Expect(switches, Comprobar.GreaterThanOrEqualTo(pulls));
                return bad;
            }
            Comprobar.Test("pegado a una orilla, 200 tirones y nunca pisa tierra", () =>
            {
                // La orilla a 0,8 u a su derecha (y el agua sigue hasta 20 u).
                Comprobar.Expect(fight((double d, double l) => l < 0.8 && d < 20L), Comprobar.IsEmpty);
                // Y a la izquierda, de otra forma.
                Comprobar.Expect(fight((double d, double l) => l > (-0.5) && l < 6L && d < 20L, seed: 9L), Comprobar.IsEmpty);
            });
            Comprobar.Test("si un lado está bloqueado tira largo al otro", () =>
            {
                var g = PescaV3TestLib._fighting(tension: 0.3);
                g.CanSwim = ((double d, double l) => l < 0.3);
                g.Distance = 4.0;
                g.FishSide = 1L;
                g.Tick((double)1L / 60L);
                Comprobar.Expect(g.FishSide, -1L);
                // Va hacia el agua abierta un buen rato.
                for (long i = 0; i < 60L * 2L; i++)
                {
                    g.Tick((double)1L / 60L);
                }
                Comprobar.Expect(g.FishSide, -1L);
                Comprobar.Expect(g.Lateral, Comprobar.LessThan(-0.5));
            });
            Comprobar.Test("en una poza sin salida tira hacia el fondo o hacia ti", () =>
            {
                var g = PescaV3TestLib._fighting(tension: 0.3);
                g.CanSwim = ((double d, double l) => System.Math.Abs(l) < 0.3 && d < 4.2);
                g.Distance = 4.0;
                double d0 = g.Distance;
                for (long i = 0; i < 60L * 3L && g.Fighting; i++)
                {
                    g.Tick((double)1L / 60L);
                    Comprobar.Expect(System.Math.Abs(g.Lateral), Comprobar.LessThan(0.3));
                    Comprobar.Expect(g.Distance, Comprobar.LessThan(4.2));
                }
                Comprobar.Expect(g.Cornered, Comprobar.IsTrue);
                Comprobar.Expect(g.Distance, Comprobar.LessThanOrEqualTo(d0));
            });
        });
        Comprobar.Group("picada", () =>
        {
            var up = Vector3.Create(0.0, 1.0, 0.0);
            var bait = Vector3.Create(0.0, 210.0, 0.0);
            Vector3 at(double x, double z)
            {
                return Vector3.Create(x, 209.7, z);
            }
            // Corre [secs] s moviendo a cada pez hacia su meta a su velocidad.
            (long, long?, double) run(BaitWatch w, DartList<Vector3> fish, double secs = 30.0)
            {
                long n = 0;
                for (double t = 0.0; t < secs; t += (double)1L / 60L)
                {
                    var ev = w.Step((double)1L / 60L, D.Build(new DartList<(long Id, Vector3 Position)>(), l6_ =>
                    {
                        for (long i = 0; i < fish.Length; i++)
                        {
                            l6_.Add((Id: i, Position: fish[i]));
                        }
                    }));
                    for (long i = 0; i < fish.Length; i++)
                    {
                        var g = w.GoalOf(i);
                        if (g is null)
                        {
                            continue;
                        }
                        var d = g.At - fish[i];
                        d.AddScaled(up, -d.Dot(up));
                        double step = System.Math.Min(d.Length, g.Speed / 60L);
                        if (d.Length > 1e-6)
                        {
                            fish[i].AddScaled(d.Normalized(), step);
                        }
                    }
                    if (ev == BaitEvent.Nibble)
                    {
                        n++;
                    }
                    if (ev == BaitEvent.Bite)
                    {
                        return (n, w.Biter, t);
                    }
                }
                return (n, (long?)(null), secs);
            }
            Comprobar.Test("sin peces cerca no pica nada, y avisa", () =>
            {
                var w = new BaitWatch(D.Let<DartRandom, System.Func<double>>(new DartRandom(1L), o_ => (() => o_.NextDouble())));
                w.Start(bait);
                (long, long?, double) r = run(w, DartList<Vector3>.Of(new Vector3[] { at(9.0, 0.0), at(0.0, -12.0) }), secs: 20.0);
                Comprobar.Expect(r.Item2, Comprobar.IsNull);
                Comprobar.Expect(w.Quiet, Comprobar.IsTrue);
            });
            Comprobar.Test("un pez que se ve cerca se acerca y pica él", () =>
            {
                var w = new BaitWatch(D.Let<DartRandom, System.Func<double>>(new DartRandom(2L), o_ => (() => o_.NextDouble())));
                w.Start(bait);
                var fish = DartList<Vector3>.Of(new Vector3[] { at(2.5, 0.0), at(15.0, 0.0) });
                (long, long?, double) r = run(w, fish);
                Comprobar.Expect(r.Item2, 0L);
                // Llegó al corcho.
                var d = fish[0] - bait;
                d.AddScaled(up, -d.Dot(up));
                Comprobar.Expect(d.Length, Comprobar.LessThanOrEqualTo(BaitWatch.Arrive + 0.01));
                Comprobar.Expect(r.Item1, Comprobar.InInclusiveRange(0L, BaitWatch.NibblesMax));
                Comprobar.Expect(w.Quiet, Comprobar.IsFalse);
            });
            Comprobar.Test("el ritmo cambia: nunca pica siempre igual", () =>
            {
                var times = new DartSet<double>();
                var nibbles = new DartSet<long>();
                for (long s = 0; s < 12; s++)
                {
                    var w = new BaitWatch(D.Let<DartRandom, System.Func<double>>(new DartRandom(100 + s), o_ => (() => o_.NextDouble())));
                    w.Start(bait);
                    (long, long?, double) r = run(w, DartList<Vector3>.Of(new Vector3[] { at(1.5, 1.0), at(-2.0, 2.0), at(3.0, -1.0) }));
                    if (r.Item2 is not null)
                    {
                        times.Add((double)D.Round((r.Item3 * 10L)) / 10);
                        nibbles.Add(r.Item1);
                    }
                }
                Comprobar.Expect(times.Length, Comprobar.GreaterThan(6L));
                Comprobar.Expect(nibbles.Length, Comprobar.GreaterThan(1L));
                var sorted = times.ToList();
                sorted.Sort();
                Comprobar.Expect(D.R(sorted.Last) - D.R(sorted.First), Comprobar.GreaterThan(2L));
            });
            Comprobar.Test("uno a la vez: los demás rondan, no pican juntos", () =>
            {
                var w = new BaitWatch(D.Let<DartRandom, System.Func<double>>(new DartRandom(5L), o_ => (() => o_.NextDouble())));
                w.Start(bait);
                var fish = DartList<Vector3>.Of(new Vector3[] { at(1.0, 0.0), at(-1.2, 0.5), at(0.5, -1.4) });
                (long, long?, double) r = run(w, fish);
                Comprobar.Expect(r.Item2, Comprobar.IsNotNull);
                long close = 0;
                foreach (var f in fish)
                {
                    var d = f - bait;
                    d.AddScaled(up, -d.Dot(up));
                    if (d.Length <= BaitWatch.Arrive + 0.01)
                    {
                        close++;
                    }
                }
                Comprobar.Expect(close, 1L);
            });
            Comprobar.Test("el pez perdido huye y no vuelve a picar en 30 s", () =>
            {
                var w = new BaitWatch(D.Let<DartRandom, System.Func<double>>(new DartRandom(8L), o_ => (() => o_.NextDouble())));
                w.Start(bait);
                var fish = DartList<Vector3>.Of(new Vector3[] { at(1.5, 0.0) });
                (long, long?, double) r = run(w, fish);
                Comprobar.Expect(r.Item2, 0L);
                w.Spook(0L, fish[0]);
                w.Stop();
                w.Start(bait);
                (long, long?, double) again = run(w, fish, secs: 25.0);
                Comprobar.Expect(again.Item2, Comprobar.IsNull);
                // Huyó lejos del corcho.
                var d = fish[0] - bait;
                d.AddScaled(up, -d.Dot(up));
                Comprobar.Expect(d.Length, Comprobar.GreaterThan(1.5));
                Comprobar.Expect(w.Calm(0L), Comprobar.IsFalse);
            });
            Comprobar.Test("el minijuego espera a los peces: sin ellos no pica", () =>
            {
                var g = new FishingMinigame(D.Let<DartRandom, System.Func<double>>(new DartRandom(4L), o_ => (() => o_.NextDouble())));
                g.Driven = true;
                g.Press();
                g.Tick(FishingTuning.ChargeSec);
                g.Release();
                g.Tick(FishingTuning.FlySec + 0.02);
                Comprobar.Expect(g.Phase, FishPhase.Waiting);
                g.Tick(60.0);
                Comprobar.Expect(g.Phase, FishPhase.Waiting);
                g.NibbleNow();
                Comprobar.Expect(g.Nibbling, Comprobar.IsTrue);
                g.Tick(0.5);
                Comprobar.Expect(g.Nibbling, Comprobar.IsFalse);
                g.BiteNow();
                Comprobar.Expect(g.Phase, FishPhase.Bite);
                g.Tick(FishingTuning.BiteWindowSec + 0.05);
                Comprobar.Expect(g.Phase, FishPhase.Lost);
            });
        });
        Comprobar.Group("sombras", () =>
        {
            var g = new PescaV3TestWorld(lakeR: 40.0);
            var player = Vector3.Create(0.0, 210.0, 0.0);
            DartList<ShadowSpec> specs(long n)
            {
                return D.Build(new DartList<ShadowSpec>(), l7_ =>
                {
                    for (long i = 0; i < n; i++)
                    {
                        l7_.Add(new ShadowSpec(100 + i, (D.Also(Vector3.Create(2.0 * i - 6L, 210.0, 3.0), o8_ => { o8_.Normalize(); })) * 210.0, 0.2, FishShadows.Tint(0xc04020L)));
                    }
                });
            }
            Comprobar.Test("se ven los de la población, con su color, y nada más", () =>
            {
                var s = new FishShadows(3L);
                var list = specs(5L);
                for (long i = 0; i < 120; i++)
                {
                    s.Step((double)1L / 60L, player, null, list, g, null);
                }
                Comprobar.Expect(s.Fish.Map((ShadowFish f) => f.Id).ToSet(), DartSet<long>.Of(new long[] { 100L, 101L, 102L, 103L, 104L }));
                foreach (var f in s.Fish)
                {
                    Comprobar.Expect(f.Color, Comprobar.IsNot(FishShadows.Shade));
                    Comprobar.Expect(210L - f.Position.Length, Comprobar.InInclusiveRange(0.1, 0.5));
                }
            });
            Comprobar.Test("a lo sumo 10 a la vez, los más cerca", () =>
            {
                var s = new FishShadows(3L);
                var list = D.Build(new DartList<ShadowSpec>(), l9_ =>
                {
                    for (long i = 0; i < 16; i++)
                    {
                        l9_.Add(new ShadowSpec(i, (D.Also(Vector3.Create(i * 1.0, 210.0, 0.0), o10_ => { o10_.Normalize(); })) * 210.0, 0.2, FishShadows.Shade));
                    }
                });
                s.Step((double)1L / 60L, player, null, list, g, null);
                Comprobar.Expect(s.Fish.Length, FishShadows.Count);
                Comprobar.Expect(s.Fish.Map((ShadowFish f) => f.Id).Every((long id) => id < 10), Comprobar.IsTrue);
            });
            Comprobar.Test("sacado (sale de la lista) se va; comido por un pato vuelve", () =>
            {
                var s = new FishShadows(4L);
                var list = specs(3L);
                for (long i = 0; i < 120; i++)
                {
                    s.Step((double)1L / 60L, player, null, list, g, null);
                }
                var eaten = s.ById(101L);
                eaten.Eaten = true;
                list = DartList<ShadowSpec>.Of(new ShadowSpec[] { list[0], list[1] });
                for (long i = 0; i < 120; i++)
                {
                    s.Step((double)1L / 60L, player, null, list, g, null);
                }
                Comprobar.Expect(s.ById(102L), Comprobar.IsNull);
                Comprobar.Expect(eaten.Active, Comprobar.IsFalse);
                for (long i = 0; i < 60L * 61L; i += 6L)
                {
                    s.Step((double)6L / 60L, player, null, list, g, null);
                }
                Comprobar.Expect(s.ById(101L).Active, Comprobar.IsTrue);
            });
            Comprobar.Test("con meta van hacia ella y suben", () =>
            {
                var s = new FishShadows(6L);
                var list = specs(1L);
                for (long i = 0; i < 120; i++)
                {
                    s.Step((double)1L / 60L, player, null, list, g, null);
                }
                var f = ((ShadowFish)(object)s.Fish.Single);
                var goal = (D.Also(Vector3.Create(1.0, 210.0, -1.0), o11_ => { o11_.Normalize(); })) * 210.0;
                f.Goal = goal;
                f.GoalSpeed = BaitWatch.SwimSpeed;
                f.GoalRise = true;
                for (long i = 0; i < 60L * 30L; i++)
                {
                    s.Step((double)1L / 60L, player, goal, list, g, null);
                }
                var d = (f.Position.Normalized() * 210.0) - goal;
                Comprobar.Expect(d.Length, Comprobar.LessThan(0.1));
                Comprobar.Expect(210L - f.Position.Length, Comprobar.LessThan(0.15));
            });
            Comprobar.Test("cada tanto uno sube y deja un anillo en la superficie", () =>
            {
                var s = new FishShadows(5L);
                DartList<Vector3> rises = new DartList<Vector3>();
                for (long i = 0; i < 60L * 30L; i++)
                {
                    s.Step((double)1L / 60L, player, null, specs(4L), g, (Vector3 at) => { rises.Add(at.Clone()); });
                }
                Comprobar.Expect(rises, Comprobar.IsNotEmpty);
                foreach (var r in rises)
                {
                    Comprobar.Expect(r.Length, Comprobar.CloseTo(210L, 1e-3));
                }
            });
            Comprobar.Test("un pato caza una sombra: nada hacia ella y se zambulle encima", () =>
            {
                var home = (D.Also(Vector3.Create(30.0, 200.0, 0.0), o12_ => { o12_.Normalize(); })) * 210.0;
                var duck = new Duck(id: 1L, home: home, seed: 9L);
                var prey = (D.Also(Vector3.Create(31.5, 200.0, 0.0), o13_ => { o13_.Normalize(); })) * 209.7;
                duck.Prey = prey;
                var far = Vector3.Create(-60.0, 210.0, 0.0);
                bool caught = false;
                for (long i = 0; i < 60L * 20L && (!caught); i++)
                {
                    duck.Step((double)1L / 60L, far, 0.0, null, 0.0, 0.0, new PescaV3TestWorld(lakeR: 400.0));
                    caught = duck.Caught;
                }
                Comprobar.Expect(caught, Comprobar.IsTrue);
            });
        });
    }
}
