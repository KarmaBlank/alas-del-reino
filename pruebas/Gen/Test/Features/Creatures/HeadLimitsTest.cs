// Traducido de test/features/creatures/head_limits_test.dart.
#nullable disable
namespace Worldloom.Test.Features.Creatures;

public static partial class HeadLimitsTestLib
{

    public static double _angle(Vector3 a, Vector3 b)
    {
        return System.Math.Acos(D.Clamp((double)a.Normalized().Dot(b.Normalized()), -1.0, 1.0));
    }

    public static Vector3 _flat(Vector3 v)
    {
        return Vector3.Create(v.X, 0.0, v.Z);
    }

    /// <summary>
    /// Giros con tope por articulación (`criaturas.md` §19.3): 40 s de giros
    /// bruscos y una mirada que da vueltas por detrás, en seco las de patas y
    /// en agua honda las nadadoras.
    /// </summary>
    public static void MainOf()
    {
        var all = D.Build(new DartList<SpeciesDef>(), l1_ =>
        {
            foreach (var s in CreatureFamilyLib.CodexSpecies)
            {
                if (s.Implemented && (s.Plan != BodyPlan.Bird))
                {
                    l1_.Add(s);
                }
            }
        });
        double worstLegged = 0.0;
        Comprobar.Test("la cabeza no pasa el tope contra el cuello ni la cadera", () =>
        {
            foreach (var s in all)
            {
                var g = CreatureGenome.Create(s, 3L);
                bool legged = s.LegCount > 0;
                var ground = new LocalGround(waterHeight: (s.Aquatic && (!legged)) ? 4L * g.Size + 1L : 0.0);
                var b = new CreatureBody(g, position: new Vector3(default(Vector3.CtorZero)), ground: ground);
                long head = b.Joints.IndexWhere((JointDef j) => j.Kind == JointKind.Head);
                long n = b.Spine.Count;
                var rnd = new DartRandom(7L);
                double yaw = 0.0;
                double worstNeck = 0.0;
                double worstHips = 0.0;
                double worstLink = 0.0;
                for (long i = 0; i < 60L * 40L; i++)
                {
                    if ((D.Mod(i, 30)) == 0)
                    {
                        yaw += (rnd.NextDouble() * 2L - 1L) * System.Math.PI;
                    }
                    double speed = D.IsEven((D.DivInt(i, 240))) ? 3.0 * g.Size : 0.6;
                    b.DesiredVelocity.SetValues(System.Math.Sin(yaw) * speed, 0.0, System.Math.Cos(yaw) * speed);
                    b.LookTarget = b.HeadPosition + (Vector3.Create(System.Math.Sin(yaw + 2.5), 0.3, System.Math.Cos(yaw + 2.5)) * 5.0);
                    b.Step((double)1L / 60L);
                    double[] p = b.Spine.Pos;
                    Vector3 pt(long k)
                    {
                        return Vector3.Create(p[k * 3], p[k * 3 + 1], p[k * 3 + 2]);
                    }
                    long o = head * 12;
                    var look = Vector3.Create(b.Frames[o + 9], b.Frames[o + 10], b.Frames[o + 11]);
                    var neckHead = Vector3.Create(b.Frames[o], b.Frames[o + 1], b.Frames[o + 2]);
                    worstNeck = System.Math.Max(worstNeck, HeadLimitsTestLib._angle(look, neckHead - pt(1L)));
                    if (legged && n >= 3)
                    {
                        var hips = HeadLimitsTestLib._flat(pt(n - 2) - pt(n - 1));
                        var f = HeadLimitsTestLib._flat(look);
                        if (hips.Length2 > 1e-8 && f.Length2 > 1e-8)
                        {
                            worstHips = System.Math.Max(worstHips, HeadLimitsTestLib._angle(f, hips));
                        }
                    }
                    for (long k = 1; k + 1 < n; k++)
                    {
                        var u = pt(k) - pt(k + 1);
                        var v = pt(k - 1) - pt(k);
                        var fu = HeadLimitsTestLib._flat(u);
                        var fv = HeadLimitsTestLib._flat(v);
                        // Solo el doblez de lado: un tramo casi vertical (el cuello
                        // gacha para pastar) no cuenta como giro.
                        if (fu.Length2 < 0.25 * u.Length2 || fv.Length2 < 0.25 * v.Length2)
                        {
                            continue;
                        }
                        worstLink = System.Math.Max(worstLink, System.Math.Min(HeadLimitsTestLib._angle(fu, fv), HeadLimitsTestLib._angle(u, v)));
                    }
                }
                double neckMax = b.HeadToNeck;
                Comprobar.Expect(worstNeck, Comprobar.LessThanOrEqualTo(neckMax + ((5L * System.Math.PI) / 180L)), reason: $"{s.Name}: cabeza/cuello {D.Round(((worstNeck * 180L) / System.Math.PI))}°");
                if (legged)
                {
                    worstLegged = System.Math.Max(worstLegged, worstHips);
                    Comprobar.Expect(worstHips, Comprobar.LessThanOrEqualTo(CreatureBody.HeadToHips + ((2L * System.Math.PI) / 180L)), reason: $"{s.Name}: cabeza/cadera {D.Round(((worstHips * 180L) / System.Math.PI))}°");
                }
                double link = b.Spine.MaxBend;
                Comprobar.Expect(worstLink, Comprobar.LessThanOrEqualTo(link * 1.2 + ((2L * System.Math.PI) / 180L)), reason: ($"{s.Name}: eslabón {D.Round(((worstLink * 180L) / System.Math.PI))}° " + $"(tope {D.Round(((link * 180L) / System.Math.PI))}°)"));
            }
            D.Print(("Giro máximo de la cabeza contra la cadera (con patas): " + $"{D.ToStringAsFixed(((worstLegged * 180L) / System.Math.PI), 1L)}°"));
        });
        Comprobar.Test("con muchos eslabones dobla menos cada uno", () =>
        {
            Comprobar.Expect(CreatureBody.LinkBend(9L, CreatureBody.LegBodyBend, 0.45), Comprobar.LessThan(CreatureBody.LinkBend(6L, CreatureBody.LegBodyBend, 0.45)));
            Comprobar.Expect(CreatureBody.LinkBend(4L, System.Math.PI, 0.45), 0.45);
        });
    }
}
