// Traducido de test/features/creatures/body_quality_test.dart.
#nullable disable
namespace Worldloom.Test.Features.Creatures;


/// <summary>
/// Revisa un cuadro: todo finito, nada bajo el suelo y ninguna
/// articulación salta más de lo que puede avanzar en un paso.
/// </summary>
public partial class Checker
{
    public readonly CreatureBody Body;
    public DartList<double> _last;
    public double MaxJump = 0.0;
    public double MaxLegJump = 0.0;
    public double MinHeight = DartDouble.Infinity;

    public Checker(CreatureBody body)
    {
        this.Body = body;
        this._last = DartList<double>.Of(body.Frames);
    }

    public void Check()
    {
        double[] f = Body.Frames;
        var g = Body.Ground;
        foreach (double v in f)
        {
            Comprobar.Expect(double.IsFinite(v), Comprobar.IsTrue);
        }
        for (long j = 0; j < Body.Joints.Length; j++)
        {
            long o = j * 12;
            double dx = f[o] - _last[o];
            double dy = f[o + 1] - _last[o + 1];
            double dz = f[o + 2] - _last[o + 2];
            double d = System.Math.Sqrt(dx * dx + dy * dy + dz * dz);
            var kind = Body.Joints[j].Kind;
            if ((kind == JointKind.Thigh) || (kind == JointKind.Shin))
            {
                MaxLegJump = System.Math.Max(MaxLegJump, d);
            }
            else
            {
                MaxJump = System.Math.Max(MaxJump, d);
            }
            MinHeight = System.Math.Min(MinHeight, g.HeightOf(f[o], f[o + 1], f[o + 2]));
        }
        foreach (var foot in Body.Feet)
        {
            var p = foot.Position;
            MinHeight = System.Math.Min(MinHeight, g.HeightOf(p.X, p.Y, p.Z));
        }
        _last = DartList<double>.Of(f);
    }
}
public static partial class BodyQualityTestLib
{
    public const double _dt = 0.016666666666666666;

    /// <summary>
    /// Calidad del movimiento (`criaturas.md` §4.9): el mismo cuidado que las
    /// aves en cada plan de cuerpo. Nada de saltos, nada bajo el suelo y, en
    /// el agua, el cuerpo siempre casi horizontal.
    /// </summary>
    public static CreatureGenome _g(long number, long seed = 1)
    {
        return CreatureGenome.Create(CreatureFamilyLib.SpeciesByNumber(number), seed);
    }

    /// <summary>
    /// Ángulo (grados) de cada tramo de la columna con la horizontal y
    /// cuánto queda la cola por encima de la cabeza.
    /// </summary>
    public static (double MaxTilt, double TailOverHead) _waterPose(CreatureBody b)
    {
        var s = b.Spine;
        var up = b.Ground.Normal;
        double maxTilt = 0.0;
        for (long i = 1; i < s.Count; i++)
        {
            var d = s.Point(i) - s.Point(i - 1);
            double len = d.Length;
            if (len < 1e-6)
            {
                continue;
            }
            double sinA = D.Clamp((double)System.Math.Abs((d.Dot(up) / len)), 0.0, 1.0);
            maxTilt = System.Math.Max(maxTilt, (System.Math.Asin(sinA) * 180L) / System.Math.PI);
        }
        double head = s.Point(0L).Dot(up);
        double tail = s.Point(s.Count - 1).Dot(up);
        return (MaxTilt: maxTilt, TailOverHead: tail - head);
    }

    public static void MainOf()
    {
        Comprobar.Group("En el agua: siempre casi horizontal (§4.4)", () =>
        {
            foreach (long number in DartList<long>.Of(new long[] { 23L, 24L, 25L, 27L }))
            {
                Comprobar.Test($"#{number} nada 30 s con órdenes muy verticales", () =>
                {
                    var ground = new LocalGround(waterHeight: 8.0);
                    var body = new CreatureBody(BodyQualityTestLib._g(number), position: Vector3.Create(0.0, 3.0, 0.0), ground: ground);
                    double size = body.Genome.Size;
                    double worstTilt = 0.0;
                    double worstTail = -DartDouble.Infinity;
                    for (long i = 0; i < 30L * 60L; i++)
                    {
                        double t = (double)i / 60;
                        // Huir hacia arriba, bajar en picada, girar: lo que pide el
                        // cerebro cuando el jugador está en la orilla.
                        double vUp = (((D.Mod(t, 6L)) < 3L) ? 1.0 : -1.0) * 2.5 * size;
                        body.DesiredVelocity.SetValues(System.Math.Sin(t * 0.7) * 1.5 * size, vUp, System.Math.Cos(t * 0.7) * 1.5 * size);
                        body.LookTarget = body.HeadPosition + Vector3.Create(0.0, ((D.Mod(t, 4L)) < 2L) ? 5.0 : -5.0, 1.0);
                        body.Step(BodyQualityTestLib._dt);
                        if (t < 2L)
                        {
                            continue;
                        }
                        // se acomoda
                        (double MaxTilt, double TailOverHead) pose = BodyQualityTestLib._waterPose(body);
                        worstTilt = System.Math.Max(worstTilt, pose.MaxTilt);
                        worstTail = System.Math.Max(worstTail, pose.TailOverHead);
                    }
                    Comprobar.Expect(worstTilt, Comprobar.LessThan(20L), reason: $"inclinación máx {D.S(worstTilt)}°");
                    Comprobar.Expect(worstTail, Comprobar.LessThan(0.05 * size), reason: $"cola sobre la cabeza: {D.S(worstTail)}");
                });
            }
        });
        Comprobar.Group("Estable en cada plan de cuerpo (§4.9)", () =>
        {
            // Bípedo, cuadrúpedos, pez, mantas, serpiente y la tortuga anfibia.
            var planes = new DartMap<long, string>
            {
                { 12L, "bípedo" },
                { 13L, "cuadrúpedo" },
                { 15L, "cuadrúpedo de nueve colas" },
                { 17L, "cuadrúpedo grande" },
                { 23L, "pez" },
                { 24L, "manta" },
                { 26L, "tortuga" },
                { 27L, "serpiente" },
            };
            foreach (var it1_ in planes.Entries)
            {
                long number = it1_.Key;
                var name = it1_.Value;
                var species = CreatureFamilyLib.SpeciesByNumber(number);
                bool swims = (species.Plan == BodyPlan.Fish) || (species.Plan == BodyPlan.Manta) || (species.Plan == BodyPlan.Serpent);
                CreatureBody make()
                {
                    return new CreatureBody(BodyQualityTestLib._g(number), position: Vector3.Create(0.0, swims ? 2.0 : 0.0, 0.0), ground: new LocalGround(waterHeight: swims ? 6.0 : 0.0));
                }
                Comprobar.Test($"{name} (#{number}) en reposo: quieto y respirando", () =>
                {
                    var body = make();
                    for (long i = 0; i < 60; i++)
                    {
                        body.Step(BodyQualityTestLib._dt);
                    }
                    var check = new Checker(body);
                    var start = body.Center;
                    for (long i = 0; i < 8L * 60L; i++)
                    {
                        body.Step(BodyQualityTestLib._dt);
                        check.Check();
                    }
                    double size = body.Genome.Size;
                    Comprobar.Expect(body.Center.DistanceTo(start), Comprobar.LessThan(0.15 * size));
                    Comprobar.Expect(check.MaxJump, Comprobar.LessThan(0.02 * size + 0.01));
                    Comprobar.Expect(check.MaxLegJump, Comprobar.LessThan(0.02 * size + 0.01));
                    Comprobar.Expect(check.MinHeight, Comprobar.GreaterThan(-0.005));
                });
                Comprobar.Test(($"{name} (#{number}) {(swims ? "nadando" : "caminando")} 12 s: " + "sin saltos ni atravesar el suelo"), () =>
                {
                    var body = make();
                    double size = body.Genome.Size;
                    for (long i = 0; i < 60; i++)
                    {
                        body.Step(BodyQualityTestLib._dt);
                    }
                    var check = new Checker(body);
                    double maxSpeed = 0.0;
                    for (long i = 0; i < 12L * 60L; i++)
                    {
                        double t = (double)i / 60;
                        // Arranca, gira, acelera y frena de golpe.
                        double s = (((D.Mod(t, 4L)) < 3L) ? 1.0 : 0.0) * ((t < 6L) ? 0.8 : 2.2) * size;
                        body.DesiredVelocity.SetValues(System.Math.Sin(t * 0.5) * s, 0.0, System.Math.Cos(t * 0.5) * s);
                        body.LookTarget = Vector3.Create(System.Math.Sin(t) * 5L, 1.0, 5.0);
                        body.Step(BodyQualityTestLib._dt);
                        check.Check();
                        maxSpeed = System.Math.Max(maxSpeed, body.Velocity.Length);
                    }
                    // Ninguna articulación salta más que unas veces lo que el cuerpo
                    // avanza en un paso.
                    Comprobar.Expect(check.MaxJump, Comprobar.LessThan((maxSpeed * BodyQualityTestLib._dt) * 3L + 0.03 * size), reason: $"salto máx {D.S(check.MaxJump)}");
                    // Una pata en el aire va más rápido que el cuerpo (el paso dura
                    // menos que el apoyo), pero tampoco salta. Girando en el lugar
                    // (§4.5.6) la cadera se mueve además hasta `pivotTop` × la pata.
                    Comprobar.Expect(check.MaxLegJump, Comprobar.LessThan((maxSpeed * BodyQualityTestLib._dt) * 6L + 0.03 * size + CreatureBody.PivotTop * BodyQualityTestLib._dt * body.Genome.LegLength), reason: $"salto de pata máx {D.S(check.MaxLegJump)}");
                    Comprobar.Expect(check.MinHeight, Comprobar.GreaterThan(-0.005));
                    // Las colas no se disparan: quedan a su largo del cuerpo.
                    foreach (var tail in body.Tails)
                    {
                        Comprobar.Expect(tail.MeasuredLength(), Comprobar.LessThan(tail.RestLength * 1.05));
                    }
                });
            }
        });
    }
}
