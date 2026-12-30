// Traducido de test/features/creatures/mount_pickup_test.dart.
#nullable disable
namespace Worldloom.Test.Features.Creatures;

public static partial class MountPickupTestLib
{

    /// <summary>`combate.md` §17.10.5: la compañera llamada con X llega a montarte.</summary>
    public static void MainOf()
    {
        Comprobar.Test("el costado al que corre queda dentro del alcance de montar", () =>
        {
            foreach (double size in DartList<double>.Of(new double[] { 0.4, 0.8, 1.0, 1.5, 2.0, 3.0 }))
            {
                // El centro del cuerpo va a ~1 × tamaño del suelo (el lomo).
                double d = System.Math.Sqrt(D.Pow(MountPickup.Gap(size), 2L) + D.Pow(size * 1.0, 2L));
                Comprobar.Expect(d, Comprobar.LessThan(MountPickup.Reach(size) * 0.8), reason: $"{D.S(size)}");
            }
        });
        Comprobar.Test("el puesto de seguir quedaba fuera (por qué no llegaba)", () =>
        {
            // Detrás y al costado: (1,5 + 1,2 × tamaño) × √1,25, más el lomo.
            double size = 1.0;
            double follow = (1.5 + 1.2 * size) * System.Math.Sqrt(1.25);
            double d = System.Math.Sqrt(follow * follow + size * size);
            Comprobar.Expect(d, Comprobar.GreaterThan(MountPickup.Reach(size)));
        });
        Comprobar.Test("corre a tope lejos y frena al llegar sin quedarse quieta", () =>
        {
            Comprobar.Expect(MountPickup.Pace(20.0), 1.0);
            Comprobar.Expect(MountPickup.Pace(0.5), Comprobar.InInclusiveRange(0.25, 0.3));
            Comprobar.Expect(MountPickup.Pace(0.0), Comprobar.GreaterThan(0L));
        });
        MountPickupTestLib.MountAimTests();
    }

    /// <summary>
    /// `criaturas.md` §7.2.2: montar es fácil con cualquier tamaño (dueño,
    /// obra-v3: «montar es difícil con criaturas altas»).
    /// </summary>
    public static void MountAimTests()
    {
        var tall = CreatureFamilyLib.CodexSpecies.Where((SpeciesDef s) => s.Implemented && s.Rideable && (s.Plan != BodyPlan.Bird) && (s.Mount == MountKind.Land)).ToList();
        tall.Sort((SpeciesDef a, SpeciesDef b) => D.Compare(b.MaxSize, a.MaxSize));
        var some = DartList<SpeciesDef>.Of(new SpeciesDef[]
        {
            ((SpeciesDef)(object)tall.First),
            tall[D.DivInt(tall.Length, 2)],
            ((SpeciesDef)(object)tall.Last),
        });
        foreach (var s in some)
        {
            Comprobar.Group(s.Name, () =>
            {
                CreatureBody b = default;
                double size = default;
                Comprobar.SetUp(() =>
                {
                    var g = CreatureGenome.Create(s, 1L);
                    size = g.Size;
                    b = new CreatureBody(g, position: new Vector3(default(Vector3.CtorZero)));
                    for (long i = 0; i < 60; i++)
                    {
                        b.Step((double)1L / 60L);
                    }
                });
                DartList<(Vector3, double)> spheres()
                {
                    return D.Build(new DartList<(Vector3, double)>(), l1_ =>
                    {
                        foreach (var it2_ in b.HitSpheres())
                        {
                            var p = it2_.Item2;
                            double r = it2_.Item3;
                            l1_.Add((p, r));
                        }
                    });
                }
                // El jugador a su costado, a 0,3 u del borde de su flanco.
                (Vector3, Vector3) beside()
                {
                    var c = b.Center;
                    var side = b.Forward.Cross(Vector3.Create(0.0, 1.0, 0.0));
                    side.Normalize();
                    double edge = 0.0;
                    foreach (var it3_ in spheres())
                    {
                        var p = it3_.Item1;
                        double r = it3_.Item2;
                        double d = (p - c).Dot(side) + r;
                        if (d > edge)
                        {
                            edge = d;
                        }
                    }
                    var me = Vector3.Create(c.X, 0.0, c.Z) + (side * (edge + 0.3));
                    // El suelo de la prueba es el plano y = 0 y «arriba» es +y; el
                    // planeta mide arriba desde el centro: se corre lejos del origen.
                    return (me, side);
                }
                Vector3 lift(Vector3 p)
                {
                    return p + Vector3.Create(0.0, 1000.0, 0.0);
                }
                DartList<(Vector3, double)> lifted()
                {
                    return D.Build(new DartList<(Vector3, double)>(), l4_ =>
                    {
                        foreach (var it5_ in spheres())
                        {
                            var p = it5_.Item1;
                            double r = it5_.Item2;
                            l4_.Add((lift(p), r));
                        }
                    });
                }
                Comprobar.Test("a su lado, mirándola de frente aunque el lomo vaya alto", () =>
                {
                    var (me, side) = beside();
                    var eye = me + Vector3.Create(0.0, 0.44, 0.0);
                    (Vector3, double, bool)? r = MountPickup.Aim(lifted(), eye: lift(eye), forward: -side, traveler: lift(me), size: size);
                    Comprobar.Expect(r, Comprobar.IsNotNull);
                    // La E la elige: queda en el cono.
                    var o = new InteractOffer(key: "m", point: r.Value.Item1, radius: r.Value.Item2, reach: lift(me).DistanceTo(r.Value.Item1) + 0.05 - r.Value.Item2, shyNear: lift(me).DistanceTo(r.Value.Item1) + 0.05, label: "E  Montar", name: s.Name, act: () => true);
                    Comprobar.Expect(InteractPicker.Pick(DartList<InteractOffer>.Of(new InteractOffer[] { o }), eye: lift(eye), forward: -side, traveler: lift(me)), Comprobar.Same(o));
                    Comprobar.Expect(o.InReach(lift(me)), Comprobar.IsTrue);
                });
                Comprobar.Test("a su lado, mirando hacia arriba a su lomo o abajo a una pata", () =>
                {
                    var (me, side) = beside();
                    var eye = me + Vector3.Create(0.0, 0.44, 0.0);
                    foreach (double pitch in DartList<double>.Of(new double[] { -0.9, -0.4, 0.4, 0.9 }))
                    {
                        var f = ((-side) + Vector3.Create(0.0, pitch, 0.0));
                        f.Normalize();
                        Comprobar.Expect(MountPickup.Aim(lifted(), eye: lift(eye), forward: f, traveler: lift(me), size: size), Comprobar.IsNotNull, reason: $"cabeceo {D.S(pitch)}");
                    }
                });
                Comprobar.Test("de espaldas o lejos, no", () =>
                {
                    var (me, side) = beside();
                    var eye = me + Vector3.Create(0.0, 0.44, 0.0);
                    Comprobar.Expect(MountPickup.Aim(lifted(), eye: lift(eye), forward: side, traveler: lift(me), size: size), Comprobar.IsNull);
                    var far = me + (side * 3.0);
                    Comprobar.Expect(MountPickup.Aim(lifted(), eye: lift(far + Vector3.Create(0.0, 0.44, 0.0)), forward: -side, traveler: lift(far), size: size), Comprobar.IsNull);
                });
            });
        }
    }
}
