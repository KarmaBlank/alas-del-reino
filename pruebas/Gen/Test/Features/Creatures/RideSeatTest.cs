// Traducido de test/features/creatures/ride_seat_test.dart.
#nullable disable
namespace Worldloom.Test.Features.Creatures;

public static partial class RideSeatTestLib
{

    /// <summary>`criaturas.md` §7.3.1 (silla), §7.3.2 (salto) y §5.1 (densidad).</summary>
    public static void MainOf()
    {
        var mounts = D.Build(new DartList<SpeciesDef>(), l1_ =>
        {
            foreach (var s in CreatureFamilyLib.CodexSpecies)
            {
                if (s.Implemented && (s.Mount == MountKind.Land) && (s.LegCount == 4))
                {
                    l1_.Add(s);
                }
            }
        });
        Comprobar.Group("Silla sobre la columna (§7.3.1)", () =>
        {
            Comprobar.Test("ni flota ni se hunde: va sobre el lomo real mientras camina", () =>
            {
                foreach (var s in mounts.Take(6L))
                {
                    var g = CreatureGenome.Create(s, 4L);
                    var b = new CreatureBody(g, position: new Vector3(default(Vector3.CtorZero)));
                    var p = new Vector3(default(Vector3.CtorZero));
                    var up = new Vector3(default(Vector3.CtorZero));
                    var fwd = new Vector3(default(Vector3.CtorZero));
                    var prev = new Vector3(default(Vector3.CtorZero));
                    double maxJump = 0.0;
                    const double gap = 0.05;
                    for (long i = 0; i < 60L * 6L; i++)
                    {
                        double t = (double)i / 60;
                        b.DesiredVelocity.SetValues(System.Math.Sin(t * 0.7) * 1.2 * g.Size, 0.0, System.Math.Cos(t * 0.7) * 1.2 * g.Size);
                        b.Step((double)1L / 60L);
                        b.SaddleFrom(b.Frames, p, up, fwd, gap: gap);
                        // Lo que queda entre la silla y la línea de la columna en ese
                        // punto es justo el lomo más el hueco: ni más (flota) ni menos
                        // (atraviesa).
                        long n = b.Spine.Count;
                        double at = b.SaddleAt;
                        long i0 = D.Floor(at);
                        long k = System.Math.Min(i0 + 1, n - 1);
                        double f = at - i0;
                        var line = (b.Spine.Point(i0) * (1L - f)) + (b.Spine.Point(k) * f);
                        double h = (p - line).Dot(up);
                        Comprobar.Expect(h, Comprobar.CloseTo(b.SaddleGirth * CreatureBody.BackTop + gap, 0.02), reason: s.Name);
                        Comprobar.Expect(up.Dot(Vector3.Create(0.0, 1.0, 0.0)), Comprobar.GreaterThan(0.8));
                        if (i > 60)
                        {
                            maxJump = System.Math.Max(maxJump, p.DistanceTo(prev));
                        }
                        prev.SetFrom(p);
                    }
                    // Sin saltos: se mueve como mucho lo que avanza el cuerpo.
                    Comprobar.Expect(maxJump, Comprobar.LessThan(0.06 * g.Size + 0.03), reason: s.Name);
                }
            });
            Comprobar.Test("la silla va en la cruz: entre los hombros y el medio", () =>
            {
                foreach (var s in mounts)
                {
                    var b = new CreatureBody(CreatureGenome.Create(s, 1L), position: new Vector3(default(Vector3.CtorZero)));
                    double mid = (double)(b.Spine.Count - 1) / 2;
                    Comprobar.Expect(b.SaddleAt, Comprobar.GreaterThan(b.LegAnchors[0]), reason: s.Name);
                    Comprobar.Expect(b.SaddleAt, Comprobar.LessThan(mid), reason: s.Name);
                }
            });
            Comprobar.Test("las piernas se abren con el lomo y no lo atraviesan", () =>
            {
                (double Knee, double Spread, double Swing) bird = TravelerBody.RideLegs(0.02);
                Comprobar.Expect(bird.Spread, Comprobar.CloseTo(0.45, 1e-9));
                Comprobar.Expect(bird.Knee, Comprobar.CloseTo(2.2, 1e-9));
                double last = 0.0;
                foreach (double girth in DartList<double>.Of(new double[] { 0.05, 0.08, 0.1, 0.13, 0.2, 0.4 }))
                {
                    double @out = TravelerBody.KneeOut(girth);
                    Comprobar.Expect(@out, Comprobar.GreaterThanOrEqualTo(last), reason: $"{D.S(girth)}");
                    last = @out;
                }
                // Hasta donde da el muslo, la rodilla sale por fuera del costado.
                Comprobar.Expect(TravelerBody.KneeOut(0.1), Comprobar.GreaterThan(0.1));
                Comprobar.Expect(TravelerBody.SaddleGap, Comprobar.GreaterThan(TravelerBody.RidePelvisDrop));
            });
        });
        Comprobar.Group("Saltar montado (§7.3.2)", () =>
        {
            CreatureGenome g(string name)
            {
                return CreatureGenome.Create(CreatureFamilyLib.CodexSpecies.FirstWhere((SpeciesDef s) => s.Name == name), 1L);
            }
            Comprobar.Test("ciervo y caballo saltan; tortuga y elefante no", () =>
            {
                Comprobar.Expect(MountTuning.Jumps(g("Ciervo de cedro")), Comprobar.IsTrue);
                Comprobar.Expect(MountTuning.Jumps(g("Caballo alado")), Comprobar.IsTrue);
                Comprobar.Expect(MountTuning.Jumps(g("Tortuga gigante")), Comprobar.IsFalse);
                Comprobar.Expect(MountTuning.Jumps(g("Elefante blanco")), Comprobar.IsFalse);
                Comprobar.Expect(MountTuning.JumpLift(g("Elefante blanco")), 0L);
                // Patas largas, más alto que patas cortas.
                Comprobar.Expect(MountTuning.JumpLift(g("Ciervo de cedro")), Comprobar.GreaterThan(MountTuning.JumpLift(g("Oso de escarcha"))));
                foreach (long n in MountTuning.NoJump)
                {
                    Comprobar.Expect(CreatureFamilyLib.SpeciesByNumber(n), Comprobar.IsNotNull, reason: $"#{n}");
                }
            });
            FlightState onGround(FlightTuning t)
            {
                return new FlightState(position: Vector3.Create(0.0, FlightPhysicsTestLib.RadiusOf + 1L + t.GroundOffset, 0.0), forward: Vector3.Create(1.0, 0.0, 0.0));
            }
            double peak(CreatureGenome genome)
            {
                var t = MountTuning.ForGenome(genome);
                var p = new FlightPhysics(world: new FakeWorld(), canFly: false, tuning: t);
                var s = onGround(t);
                double @base = s.Position.Length;
                double top = 0.0;
                // Paso fijo de 120 Hz, como el juego.
                for (long i = 0; i < 240; i++)
                {
                    p.Step(s, new FlightInput(action: i < 3), (double)1L / 120L);
                    top = System.Math.Max(top, s.Position.Length - @base);
                }
                return top;
            }
            Comprobar.Test("montado salta y vuelve al suelo; la que no salta, no", () =>
            {
                double deer = peak(g("Ciervo de cedro"));
                Comprobar.Expect(deer, Comprobar.GreaterThan(0.8));
                Comprobar.Expect(deer, Comprobar.LessThan(3L));
                Comprobar.Expect(peak(g("Tortuga gigante")), Comprobar.LessThan(1e-6));
            });
        });
        Comprobar.Group("Densidad (§5.1 y fauna §13.6)", () =>
        {
            Comprobar.Test("Códice: ~5,3 por celda (antes ~3,9), tope igual", () =>
            {
                var t = new SpawnTable(11L);
                long filled = 0;
                long total = 0;
                for (long c = 0; c < 400; c++)
                {
                    for (long s = 0; s < SpawnTable.SlotsPerCell; s++)
                    {
                        total++;
                        var p = t.Slot(c, 0L, 3L, s, 0L, DayPhase.Day, (Vector3 _1) => Habitat.Meadow);
                        if (p is not null)
                        {
                            filled++;
                        }
                    }
                }
                double perCell = (double)filled / 400;
                Comprobar.Expect(perCell, Comprobar.GreaterThan(4.6));
                Comprobar.Expect(perCell, Comprobar.LessThan(6.0));
                Comprobar.Expect(total, 400L * 7L);
                Comprobar.Expect(WildPopulation.MaxActive, 48L);
            });
            Comprobar.Test("fauna: más celdas con animales", () =>
            {
                long withAnimals = 0;
                for (long i = 0; i < 600; i++)
                {
                    var cell = new SurfaceCell(1L, i, 3L);
                    if (WildSpawner.SpawnsIn(5L, cell, heightAboveSea: 20.0).IsNotEmpty)
                    {
                        withAnimals++;
                    }
                }
                Comprobar.Expect((double)withAnimals / 600, Comprobar.GreaterThan(0.6));
            });
        });
    }
}
