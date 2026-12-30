// Traducido de test/features/creatures/spine_limit_test.dart.
#nullable disable
namespace Worldloom.Test.Features.Creatures;

public static partial class SpineLimitTestLib
{
    public const double _dt = 0.016666666666666666;

    /// <summary>
    /// Cuánto se enrosca la columna (rad): lo que el dueño veía como «el
    /// cuello da 360°». Por tramo, el menor entre su giro en planta respecto
    /// del primero (sin el cabeceo, que ponen el apoyo y la flotación) y su
    /// ángulo en 3D (en planta, con la cabeza gacha, un tramo inclinado
    /// proyecta más ángulo del que dobla). Enroscarse de verdad sube los dos.
    /// </summary>
    public static double _totalYaw(CreatureBody b)
    {
        double[] p = b.Spine.Pos;
        Vector3 seg(long i)
        {
            return Vector3.Create(p[i * 3 + 3] - p[i * 3], p[i * 3 + 4] - p[i * 3 + 1], p[i * 3 + 5] - p[i * 3 + 2]);
        }
        double angle(Vector3 a, Vector3 b2)
        {
            return System.Math.Acos(D.Clamp((double)a.Normalized().Dot(b2.Normalized()), -1.0, 1.0));
        }
        var first = seg(0L);
        var flat0 = Vector3.Create(first.X, 0.0, first.Z);
        if (first.Length2 < 1e-10)
        {
            return 0.0;
        }
        double worst = 0.0;
        for (long i = 1; i + 1 < b.Spine.Count; i++)
        {
            var d = seg(i);
            if (d.Length2 < 1e-10)
            {
                continue;
            }
            var flat = Vector3.Create(d.X, 0.0, d.Z);
            double inPlan = (flat0.Length2 < 1e-10 || flat.Length2 < 1e-10) ? 0.0 : angle(flat, flat0);
            worst = System.Math.Max(worst, System.Math.Min(inPlan, angle(d, first)));
        }
        return worst;
    }

    /// <summary>
    /// `criaturas.md` §4.2.1: la columna de las de patas (cuello incluido)
    /// nunca se enrosca: 60 s de giros bruscos, a pie y en agua honda, la
    /// columna no dobla más que el tope y no hay NaN.
    /// </summary>
    public static void MainOf()
    {
        var legged = D.Build(new DartList<SpeciesDef>(), l1_ =>
        {
            foreach (var s in CreatureFamilyLib.CodexSpecies)
            {
                if (s.Implemented && s.LegCount >= 2 && (s.Plan != BodyPlan.Bird))
                {
                    l1_.Add(s);
                }
            }
        });
        foreach (bool water in DartList<bool>.Of(new bool[] { false, true }))
        {
            Comprobar.Test($"giros bruscos {(water ? "en agua honda" : "en seco")}", () =>
            {
                foreach (var s in legged)
                {
                    var g = CreatureGenome.Create(s, 3L);
                    var ground = new LocalGround(waterHeight: water ? 4L * g.LegLength + 1L : 0.0);
                    var b = new CreatureBody(g, position: new Vector3(default(Vector3.CtorZero)), ground: ground);
                    double worst = 0.0;
                    var rnd = new DartRandom(7L);
                    double yaw = 0.0;
                    for (long i = 0; i < 60L * 60L; i++)
                    {
                        // Cada medio segundo, otra dirección al azar (hasta media vuelta).
                        if ((D.Mod(i, 30)) == 0)
                        {
                            yaw += (rnd.NextDouble() * 2L - 1L) * System.Math.PI;
                        }
                        double speed = D.IsEven((D.DivInt(i, 240))) ? 3.0 * g.Size : 0.6;
                        b.DesiredVelocity.SetValues(System.Math.Sin(yaw) * speed, 0.0, System.Math.Cos(yaw) * speed);
                        b.LookTarget = b.HeadPosition + (Vector3.Create(System.Math.Sin(yaw + 2L), 0.5, System.Math.Cos(yaw + 2L)) * 5.0);
                        b.Step(SpineLimitTestLib._dt);
                        worst = System.Math.Max(worst, SpineLimitTestLib._totalYaw(b));
                    }
                    foreach (double x in b.Frames)
                    {
                        Comprobar.Expect(double.IsFinite(x), Comprobar.IsTrue, reason: s.Name);
                    }
                    Comprobar.Expect(worst, Comprobar.LessThanOrEqualTo(CreatureBody.LegBodyBend + ((5L * System.Math.PI) / 180L)), reason: $"{s.Name}: {D.Round(((worst * 180L) / System.Math.PI))}°");
                }
            });
        }
    }
}
