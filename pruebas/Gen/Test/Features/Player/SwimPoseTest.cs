// Traducido de test/features/player/swim_pose_test.dart.
#nullable disable
namespace Worldloom.Test.Features.Player;


/// <summary>
/// Cinemática directa del viajero (las mismas medidas que
/// `TravelerModel`: hombro, codo, mano, cadera, rodilla, pie y cabeza)
/// para ver dónde queda cada parte respecto al agua al nadar
/// (`pesca_y_cocina.md` §5.4.1).
/// </summary>
public partial class Rig
{
    public static readonly Vector3 _x = Vector3.Create(1.0, 0.0, 0.0);
    public static readonly Vector3 _z = Vector3.Create(0.0, 0.0, 1.0);
    public readonly double Lean;
    public readonly double Roll;
    public readonly double RootAboveWater;

    public Rig(double lean, double roll, double rootAboveWater)
    {
        this.Lean = lean;
        this.Roll = roll;
        this.RootAboveWater = rootAboveWater;
    }

    public Quaternion _torso
    {
        get => Quaternion.AxisAngle(_z, Roll);
    }

    /// <summary>Alto sobre el agua (u) de un punto del modelo (sin escalar).</summary>
    public double Height(Vector3 p)
    {
        const double k = 1.8;
        return RootAboveWater + k * (p.Y * System.Math.Cos(Lean) - p.Z * System.Math.Sin(Lean));
    }

    public Vector3 Hand(long i, (double Abduct, double ElbowFwd, double ElbowUp, double Swing) a)
    {
        double side = (i == 0) ? -1.0 : 1.0;
        var t = _torso;
        var shoulder = SwimPoseTestLib._rot(t, Vector3.Create(side * 0.04, 0.072, 0.0));
        var qs = t * Quaternion.AxisAngle(_z, side * a.Abduct) * Quaternion.AxisAngle(_x, a.Swing);
        var elbow = shoulder + SwimPoseTestLib._rot(qs, Vector3.Create(0.0, -0.044, 0.0));
        var qe = qs * Quaternion.AxisAngle(_z, side * a.ElbowUp) * Quaternion.AxisAngle(_x, -a.ElbowFwd);
        return elbow + SwimPoseTestLib._rot(qe, Vector3.Create(0.0, -0.044, 0.0));
    }

    /// <summary>Punta y talón del pie.</summary>
    public DartList<Vector3> Foot(long i, (double Knee, double Spread, double Swing) l)
    {
        double side = (i == 0) ? -1.0 : 1.0;
        var t = _torso;
        var hip = SwimPoseTestLib._rot(t, Vector3.Create(side * 0.019, -0.012, 0.0));
        var qh = t * Quaternion.AxisAngle(_z, side * l.Spread) * Quaternion.AxisAngle(_x, l.Swing);
        var knee = hip + SwimPoseTestLib._rot(qh, Vector3.Create(0.0, -0.054, 0.0));
        var qk = qh * Quaternion.AxisAngle(_x, l.Knee);
        return DartList<Vector3>.Of(new Vector3[]
        {
            knee + SwimPoseTestLib._rot(qk, Vector3.Create(0.0, -0.06, 0.029)),
            knee + SwimPoseTestLib._rot(qk, Vector3.Create(0.0, -0.06, -0.011)),
        });
    }

    public Vector3 HeadCenter
    {
        get => _torso.Rotated(Vector3.Create(0.0, 0.122, 0.0));
    }

    public Vector3 Shoulders
    {
        get => _torso.Rotated(Vector3.Create(0.0, 0.072, 0.0));
    }

    public Vector3 Chest
    {
        get => _torso.Rotated(Vector3.Create(0.0, 0.045, 0.0));
    }
}
public static partial class SwimPoseTestLib
{
    /// <summary>
    /// La raíz del modelo flotando: pies a 0,30 u bajo el agua (centro a
    /// 0,18) más lo que sube la raíz (§5.4).
    /// </summary>
    public static readonly double _root = (-0.3) + TravelerBody.FeetBelowCenter + TravelerBody.RootLift(0.0);

    /// <summary>Como la escena: la rotación pasa a matriz con `Matrix4.compose`.</summary>
    public static Vector3 _rot(Quaternion q, Vector3 v)
    {
        return Matrix4.Compose(new Vector3(default(Vector3.CtorZero)), q, Vector3.All(1.0)).Transformed3(v);
    }

    public static (double FootMax, double HandMax, double HandMin, double HandOutShare, double HeadMin, double ShoulderMax) _surface(double move)
    {
        double lean = SwimPose.SurfaceLean(move);
        double handMax = -9.0;
        double handMin = 9.0;
        double footMax = -9.0;
        double headMin = 9.0;
        double shoulderMax = -9.0;
        long @out = 0;
        long n = 0;
        const long steps = 240;
        for (long k = 0; k < steps; k++)
        {
            double phase = (2L * System.Math.PI * k) / steps;
            var rig = new Rig(lean, SwimPose.SurfaceRoll(phase, move), rootAboveWater: SwimPoseTestLib._root);
            for (long i = 0; i < 2; i++)
            {
                double h = rig.Height(rig.Hand(i, SwimPose.SurfaceArm(i, phase, move, lean)));
                handMax = System.Math.Max(handMax, h);
                handMin = System.Math.Min(handMin, h);
                if (h > 0.01)
                {
                    @out++;
                }
                n++;
                foreach (var f in rig.Foot(i, SwimPose.SurfaceLeg(i, phase, move)))
                {
                    footMax = System.Math.Max(footMax, rig.Height(f));
                }
            }
            headMin = System.Math.Min(headMin, rig.Height(rig.HeadCenter));
            shoulderMax = System.Math.Max(shoulderMax, rig.Height(rig.Shoulders));
        }
        return (FootMax: footMax, HandMax: handMax, HandMin: handMin, HandOutShare: (double)@out / n, HeadMin: headMin, ShoulderMax: shoulderMax);
    }

    public static void MainOf()
    {
        Comprobar.Test("crol: inclinado 30–45°, brazos que salen del agua y pies abajo", () =>
        {
            double lean = SwimPose.SurfaceLean(1.0);
            Comprobar.Expect(lean, Comprobar.InInclusiveRange((30L * System.Math.PI) / 180L, (45L * System.Math.PI) / 180L));
            (double FootMax, double HandMax, double HandMin, double HandOutShare, double HeadMin, double ShoulderMax) s = SwimPoseTestLib._surface(1.0);
            D.Print($"crol {D.S(s)}");
            // Cada mano sale del agua en el recobro (un buen rato) y se hunde al
            // tirar.
            Comprobar.Expect(s.HandMax, Comprobar.GreaterThan(0.06));
            Comprobar.Expect(s.HandMin, Comprobar.LessThan(-0.12));
            Comprobar.Expect(s.HandOutShare, Comprobar.InInclusiveRange(0.2, 0.55));
            // La patada nunca asoma.
            Comprobar.Expect(s.FootMax, Comprobar.LessThan(-0.03));
            // La cabeza siempre afuera.
            Comprobar.Expect(s.HeadMin, Comprobar.GreaterThan(0.05));
        });
        Comprobar.Test("quieto: casi derecho, pataleo y manos bajo el agua", () =>
        {
            Comprobar.Expect(SwimPose.SurfaceLean(0.0), Comprobar.LessThan(0.15));
            (double FootMax, double HandMax, double HandMin, double HandOutShare, double HeadMin, double ShoulderMax) s = SwimPoseTestLib._surface(0.0);
            D.Print($"quieto {D.S(s)}");
            Comprobar.Expect(s.HandMax, Comprobar.LessThan(0L));
            Comprobar.Expect(s.FootMax, Comprobar.LessThan(-0.1));
            Comprobar.Expect(s.HeadMin, Comprobar.GreaterThan(0.1));
            // El agua al pecho: hombros afuera.
            Comprobar.Expect(s.ShoulderMax, Comprobar.GreaterThan(0L));
        });
        Comprobar.Test("a media velocidad tampoco asoman los pies", () =>
        {
            foreach (double m in DartList<double>.Of(new double[] { 0.2, 0.35, 0.5, 0.75 }))
            {
                (double FootMax, double HandMax, double HandMin, double HandOutShare, double HeadMin, double ShoulderMax) s = SwimPoseTestLib._surface(m);
                Comprobar.Expect(s.FootMax, Comprobar.LessThan(-0.03), reason: $"move {D.S(m)}");
                Comprobar.Expect(s.HeadMin, Comprobar.GreaterThan(0.04), reason: $"move {D.S(m)}");
            }
        });
        Comprobar.Test("bajo el agua: horizontal quieto y avanzando", () =>
        {
            Comprobar.Expect(SwimPose.UnderLean(0.0, 0.0), Comprobar.CloseTo(System.Math.PI / 2L, 0.25));
            Comprobar.Expect(SwimPose.UnderLean(0.0, 1.0), Comprobar.CloseTo(System.Math.PI / 2L, 0.01));
            // Subiendo despacio sin moverse no se pone vertical.
            Comprobar.Expect(SwimPose.UnderLean(1.25, 0.1), Comprobar.GreaterThan((System.Math.PI / 2L) - 0.45));
            // Avanzando en subida, inclinado hacia arriba hasta 0,7.
            Comprobar.Expect(SwimPose.UnderLean(1.25, 1.0), Comprobar.CloseTo((System.Math.PI / 2L) - 0.7, 0.01));
        });
        Comprobar.Test("la brazada avanza más rápido a toda velocidad", () =>
        {
            Comprobar.Expect(SwimPose.PhaseRate(1.0), Comprobar.GreaterThan(SwimPose.PhaseRate(0.3)));
            Comprobar.Expect(SwimPose.PhaseRate(1.0, under: true), Comprobar.GreaterThan(SwimPose.PhaseRate(0.0, under: true)));
        });
    }
}
