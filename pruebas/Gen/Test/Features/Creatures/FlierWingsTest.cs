// Traducido de test/features/creatures/flier_wings_test.dart.
#nullable disable
namespace Worldloom.Test.Features.Creatures;


/// <summary>Un llano seco y enorme (casi plano a la escala de un giro).</summary>
public partial class FlierWingsTestFlat : FlightWorld
{
    public const double R = 20000.0;

    public double SeaRadius
    {
        get => R - 5L;
    }

    public double SurfaceRadius(Vector3 d)
    {
        return R;
    }

    public double FloorRadius(Vector3 d)
    {
        return R;
    }

    public bool IsWater(Vector3 d)
    {
        return false;
    }

    public double Updraft(Vector3 p)
    {
        return 0.0;
    }

    public Vector3 ObstaclePush(Vector3 p, double r)
    {
        return null;
    }
}
public static partial class FlierWingsTestLib
{
    public const double _dt = 0.016666666666666666;

    /// <summary>
    /// El radio de giro más cerrado (u): A apretada a la rapidez a la que se
    /// asienta, con la nariz derecha, a medias arriba o del todo arriba.
    /// </summary>
    public static double _minTurnRadius(FlightPhysics p)
    {
        double best = DartDouble.Infinity;
        foreach (double pitch in DartList<double>.Unmodifiable(new double[] { 0.0, 0.5, 1.0 }))
        {
            var s = new FlightState(position: Vector3.Create(0.0, FlierWingsTestFlat.R + 150L, 0.0), forward: Vector3.Create(1.0, 0.0, 0.0), mode: MotionMode.Airborne, speed: p.Tuning.CruiseSpeed);
            var input = new FlightInput(turn: 1.0, pitch: pitch);
            for (long i = 0; i < 60L * 8L; i++)
            {
                p.Step(s, input, FlierWingsTestLib._dt);
            }
            // Una vuelta entera (o más) en planta: el radio es la mitad del ancho
            // de la huella.
            var up = s.Position.Normalized();
            var e1 = up.Cross(Vector3.Create(0.0, 0.0, 1.0));
            e1.Normalize();
            var e2 = up.Cross(e1);
            e2.Normalize();
            double lo1 = DartDouble.Infinity;
            double hi1 = -DartDouble.Infinity;
            double lo2 = DartDouble.Infinity;
            double hi2 = -DartDouble.Infinity;
            for (long i = 0; i < 60L * 30L; i++)
            {
                p.Step(s, input, FlierWingsTestLib._dt);
                double a = s.Position.Dot(e1);
                double b = s.Position.Dot(e2);
                lo1 = System.Math.Min(lo1, a);
                hi1 = System.Math.Max(hi1, a);
                lo2 = System.Math.Min(lo2, b);
                hi2 = System.Math.Max(hi2, b);
            }
            best = System.Math.Min(best, (hi1 - lo1 + hi2 - lo2) / 4L);
        }
        return best;
    }

    /// <summary>
    /// `criaturas.md` §17.13.1 y §20.3, pruebas traídas de heavy_flyer_test
    /// (61528a68): las que vuelan con jinete giran más abierto que un ave y
    /// tienen alas de tres tramos que levantarían su peso; plegadas no
    /// atraviesan al jinete.
    /// </summary>
    public static void MainOf()
    {
        DartList<SpeciesDef> flyers = new DartList<SpeciesDef>();
        foreach (long seed in DartList<long>.Unmodifiable(new long[] { 1000L, 8919L, 16838L }))
        {
            var c = PlanetCodex.Generate(seed);
            flyers.AddAll(D.Build(new DartList<SpeciesDef>(), l1_ =>
            {
                l1_.AddAll(c.Species);
                l1_.AddAll(c.Legends.Map((System.Func<Legend, SpeciesDef>)((Legend l) => l.Species)));
            }).Where((SpeciesDef s) => MountTuning.Flies(s) && !MountTuning.WeakFlyer(s)));
        }
        Comprobar.Test("hay 5 por planeta, todas con alas de volador", () =>
        {
            Comprobar.Expect(flyers.Length, 15L);
            foreach (var s in flyers)
            {
                Comprobar.Expect(s.FliesMounted, Comprobar.IsTrue, reason: s.Name);
                Comprobar.Expect(s.Wings, Comprobar.IsTrue, reason: s.Name);
            }
        });
        // El ave más grande.
        var bigBird = BirdGenome.FromSeed(1L);
        for (long seed = 2; seed < 400; seed++)
        {
            var b = BirdGenome.FromSeed(seed);
            if (b.Size > bigBird.Size)
            {
                bigBird = b;
            }
        }
        double birdRadius = FlierWingsTestLib._minTurnRadius(new FlightPhysics(world: new FlierWingsTestFlat(), tuning: bigBird.Tuning, abilities: BirdLib.BirdAbilities));
        foreach (var sp in flyers)
        {
            var g = CreatureGenome.Create(sp, 1L);
            Comprobar.Test($"{sp.Name}: gira más abierto que el ave más grande (> 1,8 ×)", () =>
            {
                double r = FlierWingsTestLib._minTurnRadius(new FlightPhysics(world: new FlierWingsTestFlat(), tuning: MountTuning.ForGenome(g), abilities: MountTuning.Abilities(g)));
                Comprobar.Expect(r, Comprobar.GreaterThan(1.8 * birdRadius), reason: ($"{sp.Name} {D.ToStringAsFixed(r, 1L)} u, ave " + $"{D.ToStringAsFixed(birdRadius, 1L)} u"));
            });
            Comprobar.Test($"{sp.Name}: envergadura ≥ 2,5 × el largo del cuerpo", () =>
            {
                var b = new CreatureBody(g, position: new Vector3(default(Vector3.CtorZero)));
                b.Airborne = true;
                double span = 0.0;
                for (long i = 0; i < 60L * 4L; i++)
                {
                    b.Step(FlierWingsTestLib._dt);
                    if (i < 60L * 2L)
                    {
                        continue;
                    }
                    var l = b.WingTriangles(-1L, b.Frames).Expand((System.Func<(Vector3, Vector3, Vector3), IEnumerable<Vector3>>)(((Vector3, Vector3, Vector3) t) => DartList<Vector3>.Of(new Vector3[] { t.Item1, t.Item2, t.Item3 })));
                    var r = b.WingTriangles(1L, b.Frames).Expand((System.Func<(Vector3, Vector3, Vector3), IEnumerable<Vector3>>)(((Vector3, Vector3, Vector3) t) => DartList<Vector3>.Of(new Vector3[] { t.Item1, t.Item2, t.Item3 })));
                    foreach (var a in l)
                    {
                        foreach (var c in r)
                        {
                            var d = a - c;
                            span = System.Math.Max(span, System.Math.Sqrt(d.X * d.X + d.Z * d.Z));
                        }
                    }
                }
                Comprobar.Expect(span, Comprobar.GreaterThanOrEqualTo(2.5 * g.SpineLength), reason: ($"{sp.Name}: {D.ToStringAsFixed(span, 2L)} u de punta a " + $"punta, cuerpo {D.ToStringAsFixed(g.SpineLength, 2L)} u"));
            });
            Comprobar.Test($"{sp.Name}: las alas plegadas no atraviesan al jinete", () =>
            {
                var b = new CreatureBody(g, position: new Vector3(default(Vector3.CtorZero)));
                b.Ridden = true;
                for (long i = 0; i < 60L * 4L; i++)
                {
                    b.Step(FlierWingsTestLib._dt);
                }
                var top = new Vector3(default(Vector3.CtorZero));
                var up = new Vector3(default(Vector3.CtorZero));
                var fwd = new Vector3(default(Vector3.CtorZero));
                b.SaddleFrom(b.Frames, top, up, fwd);
                var right = up.Cross(fwd);
                right.Normalize();
                var leg = TravelerBody.RideLeg(b.RideSection);
                double worst = DartDouble.Infinity;
                foreach (double side in DartList<double>.Unmodifiable(new double[] { -1.0, 1.0 }))
                {
                    Vector3 model(Vector3 v)
                    {
                        return (right * (v.X * side)) + (up * v.Y) + (fwd * v.Z);
                    }
                    var hip = top + (right * (TravelerBody.HipHalf * side)) + (up * TravelerBody.HipAboveBack);
                    var knee = hip + (model(leg.Thigh) * TravelerBody.Thigh);
                    var foot = knee + (model(leg.Shin) * TravelerBody.Shin);
                    foreach (long w in DartList<long>.Of(new long[] { -1L, 1L }))
                    {
                        foreach ((Vector3, Vector3, Vector3) t in b.WingTriangles(w, b.Frames))
                        {
                            foreach (var p in FlierWingsTestLib._samples(t))
                            {
                                worst = System.Math.Min(worst, FlierWingsTestLib._toSegment(p, hip, knee));
                                worst = System.Math.Min(worst, FlierWingsTestLib._toSegment(p, knee, foot));
                            }
                        }
                    }
                }
                Comprobar.Expect(worst, Comprobar.GreaterThan(TravelerBody.ThighRadius), reason: ($"{sp.Name}: el ala queda a {D.ToStringAsFixed(worst, 3L)} u " + "de una pierna"));
            });
        }
    }

    /// <summary>Puntos de un triángulo: vértices, lados y adentro.</summary>
    public static IEnumerable<Vector3> _samples((Vector3, Vector3, Vector3) t)
    {
        const long n = 6;
        for (long i = 0; i <= n; i++)
        {
            for (long j = 0; j <= n - i; j++)
            {
                double a = (double)i / n;
                double b = (double)j / n;
                yield return (t.Item1 * (1L - a - b)) + (t.Item2 * a) + (t.Item3 * b);
            }
        }
    }

    public static double _toSegment(Vector3 p, Vector3 a, Vector3 b)
    {
        var ab = b - a;
        double k = D.Clamp((double)((p - a).Dot(ab) / ab.Length2), 0.0, 1.0);
        return (a + (ab * k) - p).Length;
    }
}
