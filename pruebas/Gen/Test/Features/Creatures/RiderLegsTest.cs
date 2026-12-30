// Traducido de test/features/creatures/rider_legs_test.dart.
#nullable disable
namespace Worldloom.Test.Features.Creatures;

public static partial class RiderLegsTestLib
{

    /// <summary>
    /// Cuánto le falta a un punto (x afuera, y arriba, desde lo alto del
    /// lomo) para quedar fuera del corte, con la piel que cede.
    /// </summary>
    public static double _clear(DartList<(double, double, double)> sec, double x, double y, double r)
    {
        double worst = DartDouble.Infinity;
        foreach (var it1_ in sec)
        {
            double cx = it1_.Item1;
            double cy = it1_.Item2;
            double cr = it1_.Item3;
            worst = System.Math.Min(worst, System.Math.Sqrt((x - cx) * (x - cx) + (y - cy) * (y - cy)) - cr - r);
        }
        return worst;
    }

    /// <summary>`criaturas.md` §7.3.7: piernas a horcajadas por geometría.</summary>
    public static void MainOf()
    {
        var mounts = D.Build(new DartList<SpeciesDef>(), l2_ =>
        {
            foreach (var s in CreatureFamilyLib.CodexSpecies)
            {
                if (s.Implemented && s.Rideable && (s.Mount != MountKind.Air) && (s.Mount != MountKind.None))
                {
                    l2_.Add(s);
                }
            }
        });
        Comprobar.Test("la cadera y la rodilla ponen el muslo y la caña donde van", () =>
        {
            foreach (var s in mounts)
            {
                var b = new CreatureBody(CreatureGenome.Create(s, 1L), position: new Vector3(default(Vector3.CtorZero)));
                var leg = TravelerBody.RideLeg(b.RideSection);
                foreach (var l in DartList<RideLeg>.Of(new RideLeg[] { leg, leg.Mirror }))
                {
                    // Como lo pone el nodo (la matriz de la rotación; `rotated` de
                    // vector_math gira al revés).
                    var hip = l.Hip.AsRotationMatrix();
                    var kneeM = Quaternion.AxisAngle(Vector3.Create(1.0, 0.0, 0.0), l.Knee).AsRotationMatrix();
                    var t = hip.Transformed(Vector3.Create(0.0, -1.0, 0.0));
                    var sh = hip.Transformed(kneeM.Transformed(Vector3.Create(0.0, -1.0, 0.0)));
                    Comprobar.Expect(t.DistanceTo(l.Thigh), Comprobar.LessThan(1e-6), reason: s.Name);
                    Comprobar.Expect(sh.DistanceTo(l.Shin), Comprobar.LessThan(1e-6), reason: s.Name);
                    // La rodilla se dobla como rodilla (0 a 180°).
                    Comprobar.Expect(l.Knee, Comprobar.InInclusiveRange(0L, System.Math.PI), reason: s.Name);
                }
                Comprobar.Expect(leg.Mirror.Thigh.X, Comprobar.CloseTo(-leg.Thigh.X, 1e-9));
            }
        });
        Comprobar.Test("en cada montura, muslo y caña quedan fuera del cuerpo", () =>
        {
            foreach (var s in mounts)
            {
                foreach (long seed in DartList<long>.Of(new long[] { 1L, 2L }))
                {
                    var b = new CreatureBody(CreatureGenome.Create(s, seed), position: new Vector3(default(Vector3.CtorZero)));
                    var sec = b.RideSection;
                    var leg = TravelerBody.RideLeg(sec);
                    const double hx = 0.0342;
                    const double hy = 0.010000000000000002;
                    double kx = hx + leg.Thigh.X * TravelerBody.Thigh;
                    double ky = hy + leg.Thigh.Y * TravelerBody.Thigh;
                    const double give = 0.6;
                    double worst = DartDouble.Infinity;
                    foreach (double u in DartList<double>.Of(new double[] { 0.6, 0.8, 1.0 }))
                    {
                        worst = System.Math.Min(worst, RiderLegsTestLib._clear(sec, hx + (kx - hx) * u, hy + (ky - hy) * u, TravelerBody.ThighRadius * give));
                        worst = System.Math.Min(worst, RiderLegsTestLib._clear(sec, kx + leg.Shin.X * TravelerBody.Shin * u, ky + leg.Shin.Y * TravelerBody.Shin * u, TravelerBody.ShinRadius * give));
                    }
                    // Las anchas (oso, elefante): la caña roza el flanco, a lo más
                    // 5–6 cm dentro de la piel que cede (§7.3.7).
                    Comprobar.Expect(worst, Comprobar.GreaterThan(-0.06), reason: $"{s.Name} #{seed}");
                    // Afuera, la rodilla por fuera de la cadera; la caña baja.
                    Comprobar.Expect(leg.Thigh.X, Comprobar.GreaterThan(0L), reason: s.Name);
                    Comprobar.Expect(leg.Shin.Y, Comprobar.LessThan(0L), reason: s.Name);
                }
            }
        });
    }
}
