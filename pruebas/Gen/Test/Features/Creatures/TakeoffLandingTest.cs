// Traducido de test/features/creatures/takeoff_landing_test.dart.
#nullable disable
namespace Worldloom.Test.Features.Creatures;

public static partial class TakeoffLandingTestLib
{
    public static readonly Vector3 _up = Vector3.Create(0.0, 1.0, 0.0);

    public static CreatureBody _make(SpeciesDef s, Vector3 at)
    {
        var o1_ = new CreatureBody(CreatureGenome.Create(s, 5L), position: at, ground: LocalGround.Fit(at, GroundContactTestLib.GroundAt, up: TakeoffLandingTestLib._up));
        o1_.FootQuery = GroundContactTestLib.GroundAt;
        o1_.GroundSource = (Vector3 p, double reach) => LocalGround.Fit(p, GroundContactTestLib.GroundAt, up: TakeoffLandingTestLib._up, reach: reach);
        return o1_;
    }

    /// <summary>Altura del medio del lomo sobre el suelo real.</summary>
    public static double _back(CreatureBody b)
    {
        var m = b.Spine.Point(D.DivInt(b.Spine.Count, 2));
        return m.Y - GroundContactTestLib.HillsOf(m.X, m.Z);
    }

    /// <summary>Lo más lejos del suelo que queda un pie (u, + arriba).</summary>
    public static double _feetGap(CreatureBody b)
    {
        double most = 0.0;
        foreach (var f in b.Feet)
        {
            var p = f.Position;
            most = System.Math.Max(most, System.Math.Abs((p.Y - GroundContactTestLib.HillsOf(p.X, p.Z))));
        }
        return most;
    }

    /// <summary>
    /// `criaturas.md` §4.7.1 con el vuelo de `combate.md` §18.19: despegar y
    /// aterrizar sin hundirse ni quedar flotando.
    /// </summary>
    public static void MainOf()
    {
        var flyers = CreatureFamilyLib.CodexSpecies.Where((SpeciesDef s) => s.Implemented && s.Wings && s.LegCount > 0).ToList();
        Comprobar.Test("hay voladoras con patas", () => { Comprobar.Expect(flyers, Comprobar.IsNotEmpty); });
        foreach (double hz in DartList<double>.Of(new double[] { 60.0, 15.0 }))
        {
            Comprobar.Test($"despega, vuela sobre lomas y aterriza sana a {D.S(hz)} Hz", () =>
            {
                double dt = 1L / hz;
                foreach (var s in flyers)
                {
                    var rnd = new DartRandom(D.Hash(s.Name));
                    var start = Vector3.Create(rnd.NextDouble() * 80L, 0.0, rnd.NextDouble() * 80L);
                    start.Y = 0.0;
                    start.Y = GroundContactTestLib.HillsOf(start.X, start.Z);
                    var b = TakeoffLandingTestLib._make(s, start);
                    var phase = "";
                    void run(double seconds, System.Action<double> drive)
                    {
                        for (long i = 0; i < D.Round((seconds * hz)); i++)
                        {
                            drive(i * dt);
                            b.Step(dt);
                            if (b.Speed < 0.2 && (!b.Airborne))
                            {
                                b.SettleFeet();
                            }
                            double d = GroundContactTestLib.Sink(b);
                            Comprobar.Expect(d, Comprobar.LessThanOrEqualTo(0.02), reason: ($"{s.Name} {phase} t={D.ToStringAsFixed((i * dt), 2L)}: " + $"{GroundContactTestLib.LastPart}"));
                        }
                    }
                    // Posada.
                    phase = "posada";
                    run(1.0, (double _1) => { b.DesiredVelocity.SetZero(); });
                    double rest = TakeoffLandingTestLib._back(b);
                    // Despega: arriba y adelante.
                    b.Airborne = true;
                    phase = "despegue";
                    run(1.5, (double _1) => { b.DesiredVelocity.SetValues(0.0, 4.0, 5.0); });
                    Comprobar.Expect(TakeoffLandingTestLib._back(b), Comprobar.GreaterThan(rest + 1L), reason: $"{s.Name} despega");
                    // Vuela rozando las lomas y baja.
                    phase = "vuelo";
                    run(2.0, (double _1) => { b.DesiredVelocity.SetValues(3.0, -2.5, 6.0); });
                    phase = "rasante";
                    run(3.0, (double _1) =>
                    {
                        var c = b.Center;
                        double over = c.Y - GroundContactTestLib.HillsOf(c.X, c.Z);
                        b.DesiredVelocity.SetValues(0.0, (0.8 - over) * 3L, 1.0);
                    });
                    // Aterriza y se queda quieta.
                    b.Airborne = false;
                    phase = "aterrizaje";
                    run(4.0, (double _1) => { b.DesiredVelocity.SetZero(); });
                    Comprobar.Expect(TakeoffLandingTestLib._feetGap(b), Comprobar.LessThan(0.03), reason: $"{s.Name}: pies al suelo");
                    var again = TakeoffLandingTestLib._make(s, D.Also(b.Center, o2_ => { o2_.Y = GroundContactTestLib.HillsOf(b.Center.X, b.Center.Z); }));
                    for (long i = 0; i < hz; i++)
                    {
                        again.Step(dt);
                    }
                    // Ni flotando ni hundida: a la altura de pie de una posada ahí.
                    // Sobre las lomas el lomo sigue al promedio de los pies, y los pies
                    // de la que aterriza no caen donde los de la recién puesta: el
                    // margen crece con el largo del cuerpo (los de pezuña son más
                    // largos, `fauna_por_planeta.md` §6).
                    Comprobar.Expect(TakeoffLandingTestLib._back(b), Comprobar.CloseTo(TakeoffLandingTestLib._back(again), 0.05 * System.Math.Max((double)1L, s.MaxSize) + 0.04 * b.Genome.SpineLength), reason: $"{s.Name}: altura de pie al aterrizar");
                }
            });
        }
    }
}
