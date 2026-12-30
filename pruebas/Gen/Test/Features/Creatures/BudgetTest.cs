// Traducido de test/features/creatures/budget_test.dart.
#nullable disable
namespace Worldloom.Test.Features.Creatures;


/// <summary>
/// Presupuesto de las criaturas (`criaturas.md` §10): ≤ 30 draws en la
/// escena, sombra solo a &lt; 40 u (≤ 8), lógica ≤ 0,8 ms.
/// Una criatura de mentira: posición y fundido, como en el controlador.
/// </summary>
public partial class Fake
{
    public Vector3 Pos;
    public readonly long Cost;
    public readonly bool Companion;
    public double Fade = 0.0;
    public readonly LodCandidate Lod = new LodCandidate();

    public Fake(Vector3 pos, long cost, bool companion = false)
    {
        this.Pos = pos;
        this.Cost = cost;
        this.Companion = companion;
    }

    public bool Visible
    {
        get => Fade > 0L;
    }
}
public static partial class BudgetTestLib
{

    public static void MainOf()
    {
        Comprobar.Group("Draws y sombras (§10.2)", () =>
        {
            foreach (var scene in DartList<string>.Of(new string[] { "pradera llena", "cardumen", "vuelo rápido" }))
            {
                Comprobar.Test($"{scene}: nunca más de 30 draws ni 8 sombras", () =>
                {
                    var r = new DartRandom(D.Hash(scene));
                    // 60 criaturas (más que las 48 activas) alrededor del origen; en
                    // el cardumen, todas pegadas a la cámara.
                    double spread = (scene == "cardumen") ? 25.0 : 220.0;
                    var all = D.Build(new DartList<Fake>(), l1_ =>
                    {
                        for (long i = 0; i < 60; i++)
                        {
                            l1_.Add(new Fake(Vector3.Create((r.NextDouble() * 2L - 1L) * spread, 0.0, (r.NextDouble() * 2L - 1L) * spread), (r.NextDouble() < 0.4) ? 2L : 1L));
                        }
                        l1_.Add(new Fake(Vector3.Create(2.0, 0.0, 2.0), 2L, companion: true));
                    });
                    var cam = new Vector3(default(Vector3.CtorZero));
                    double speed = (scene == "vuelo rápido") ? 25.0 : 4.0;
                    const double dt = 0.016666666666666666;
                    long maxDraws = 0;
                    long maxShadows = 0;
                    double maxSteps = 0.0;
                    for (long f = 0; f < 60L * 20L; f++)
                    {
                        double t = f * dt;
                        cam.SetValues(System.Math.Sin(t * 0.3) * speed * 6L, 0.0, t * speed);
                        DartList<LodCandidate> items = new DartList<LodCandidate>();
                        foreach (var c in all)
                        {
                            items.Add(D.Also(c.Lod, o2_ =>
                            {
                                o2_.Distance = c.Pos.DistanceTo(cam);
                                o2_.Cost = c.Cost;
                                o2_.Priority = c.Companion;
                                o2_.ShownNow = c.Visible;
                            }));
                        }
                        CreatureLod.Select(items);
                        long draws = 0;
                        long shadows = 0;
                        foreach (var c in all)
                        {
                            double target = c.Lod.Draw ? 1.0 : 0.0;
                            c.Fade = D.Clamp((double)(c.Fade + (((target > c.Fade) ? dt : -dt) / 0.5)), 0.0, 1.0);
                            if (c.Visible)
                            {
                                draws += c.Cost;
                            }
                            if (c.Visible && c.Lod.Shadow)
                            {
                                shadows++;
                                Comprobar.Expect(c.Lod.Distance, Comprobar.LessThan(CreatureLod.ShadowOff));
                            }
                            // Lo que no se dibuja ni se desvanece no gasta lógica de cuerpo.
                            if (c.Lod.Distance > CreatureLod.DrawRadius + 10L && (!c.Companion))
                            {
                                Comprobar.Expect(c.Lod.Hz, 0L);
                            }
                        }
                        // La compañera se ve siempre.
                        Comprobar.Expect(((Fake)(object)all.Last).Lod.Draw, Comprobar.IsTrue);
                        maxDraws = System.Math.Max(maxDraws, draws);
                        maxShadows = System.Math.Max(maxShadows, shadows);
                        maxSteps = System.Math.Max(maxSteps, CreatureLod.StepsPerFrame(items));
                        // La compañera viaja con la cámara.
                        ((Fake)(object)all.Last).Pos.SetFrom(cam + Vector3.Create(2.0, 0.0, 2.0));
                    }
                    Comprobar.Expect(maxDraws, Comprobar.LessThanOrEqualTo(CreatureLod.MaxDraws));
                    Comprobar.Expect(maxShadows, Comprobar.LessThanOrEqualTo(CreatureLod.MaxShadows));
                    // Solo las dibujadas (≤ 30): 8 a 60 Hz, 12 a 30 y el resto a 15,
                    // más la compañera.
                    Comprobar.Expect(maxSteps, Comprobar.LessThanOrEqualTo(18L));
                });
            }
            Comprobar.Test("una nueva más cercana desplaza a la más lejana (con fundido)", () =>
            {
                var items = D.Build(new DartList<LodCandidate>(), l3_ =>
                {
                    for (long i = 0; i < 15; i++)
                    {
                        l3_.Add(new LodCandidate(distance: 50.0 + i, cost: 2L, shownNow: true));
                    }
                    l3_.Add(new LodCandidate(distance: 5.0, cost: 2L));
                });
                CreatureLod.Select(items);
                var newcomer = items.FirstWhere((LodCandidate c) => c.Distance == 5);
                var farthest = items.FirstWhere((LodCandidate c) => c.Distance == 64);
                // No cabe todavía (no se pasa de 30), pero la lejana empieza a irse.
                Comprobar.Expect(newcomer.Draw, Comprobar.IsFalse);
                Comprobar.Expect(farthest.Draw, Comprobar.IsFalse);
            });
        });
        Comprobar.Group("Lógica (§10.1)", () =>
        {
            Comprobar.Test("el peor caso cabe en 0,8 ms por cuadro", () =>
            {
                // 48 activas pegadas al jugador (lo peor): especies variadas.
                var numbers = DartList<long>.Unmodifiable(new long[] { 12L, 13L, 15L, 16L, 17L, 23L, 24L, 25L, 26L, 27L });
                var ground = new LocalGround();
                var water = new LocalGround(waterHeight: 6.0);
                DartList<CreatureBody> bodies = new DartList<CreatureBody>();
                DartList<LodCandidate> items = new DartList<LodCandidate>();
                for (long i = 0; i < 48; i++)
                {
                    var sp = CreatureFamilyLib.SpeciesByNumber(numbers[D.Mod(i, numbers.Length)]);
                    bool w = sp.Aquatic;
                    bodies.Add(D.Also(new CreatureBody(CreatureGenome.Create(sp, i + 1), position: Vector3.Create(i * 0.5, w ? 2.0 : 0.0, 0.0), ground: w ? water : ground), o4_ => { o4_.FootQuery = (Vector3 p) => Vector3.Create(p.X, 0.0, p.Z); }));
                    items.Add(new LodCandidate(distance: 5.0 + i * 0.5, cost: 1L));
                }
                CreatureLod.Select(items);
                var acc = DartList<double>.Filled(48L, 0.0);
                void frame(long f)
                {
                    for (long i = 0; i < 48; i++)
                    {
                        double hz = items[i].Hz;
                        if (hz <= 0L)
                        {
                            continue;
                        }
                        acc[i] += (double)1L / 60L;
                        while (acc[i] >= (1L / hz))
                        {
                            acc[i] -= 1L / hz;
                            bodies[i].DesiredVelocity.SetValues(System.Math.Sin(((double)f / 60) + i) * 0.6, 0.0, 0.6);
                            bodies[i].Step(1L / hz);
                        }
                    }
                }
                for (long f = 0; f < 120; f++)
                {
                    frame(f);
                    // calienta el JIT
                }
                DartList<long> times = new DartList<long>();
                var sw = new DartStopwatch();
                for (long f = 0; f < 600; f++)
                {
                    sw.Reset();
                    sw.Start();
                    frame(f);
                    sw.Stop();
                    times.Add(sw.ElapsedMicroseconds);
                }
                times.Sort();
                double median = (double)times[D.DivInt(times.Length, 2)] / 1000;
                // Cuerpos ≤ 0,5 ms (el resto del presupuesto es del cerebro, el suelo
                // y posar). En release corre más rápido que en el test.
                Comprobar.Expect(median, Comprobar.LessThan(0.5), reason: $"mediana {D.S(median)} ms");
                Comprobar.Expect(CreatureLod.StepsPerFrame(items), Comprobar.LessThanOrEqualTo(18L));
            });
        });
    }
}
