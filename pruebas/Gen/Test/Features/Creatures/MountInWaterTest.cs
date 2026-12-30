// Traducido de test/features/creatures/mount_in_water_test.dart.
#nullable disable
namespace Worldloom.Test.Features.Creatures;

public static partial class MountInWaterTestLib
{
    public const double _dt = 0.016666666666666666;

    /// <summary>
    /// `criaturas.md` §7.3.8: una montura con patas que entra al agua honda
    /// (anfibia, o terrestre que cayó) nada estable: el cuello no se para, la
    /// columna no se estira y el cuerpo sigue al jinete. Se la lleva como
    /// montada (la velocidad del jinete más un resorte a la silla, como
    /// `CreatureController._carry`, que la salta bajo el jinete si queda a
    /// más de 3 u): 1 s en seco, el agua sube en 2 s y luego 17 s nadando,
    /// girando a un lado y al otro a su giro de a pie, con paradas.
    /// </summary>
    public static void MainOf()
    {
        var mounts = D.Build(new DartList<SpeciesDef>(), l1_ =>
        {
            foreach (var s in CreatureFamilyLib.CodexSpecies)
            {
                if (s.Implemented && s.Rideable && s.LegCount >= 2 && (s.Plan != BodyPlan.Bird) && ((s.Mount == MountKind.Land) || (s.Mount == MountKind.Amphibious)))
                {
                    l1_.Add(s);
                }
            }
        });
        foreach (var s in mounts)
        {
            Comprobar.Test($"{s.Name} montada en agua honda: estable", () =>
            {
                (bool Finite, double Heading, double Neck, double Stretch) r = MountInWaterTestLib._ride(s);
                Comprobar.Expect(r.Finite, Comprobar.IsTrue, reason: s.Name);
                D.Print(($"{s.Name}: estira {D.ToStringAsFixed(r.Stretch, 2L)} · rumbo " + $"{MountInWaterTestLib._deg(r.Heading)}° · cuello {MountInWaterTestLib._deg(r.Neck)}°"));
                Comprobar.Expect(r.Stretch, Comprobar.LessThan(1.35), reason: s.Name);
                Comprobar.Expect(r.Heading, Comprobar.LessThan((100L * System.Math.PI) / 180L), reason: s.Name);
                // Antes 67–73°: el cuerpo colgaba bajo la cabeza.
                Comprobar.Expect(r.Neck, Comprobar.LessThan((40L * System.Math.PI) / 180L), reason: s.Name);
            });
        }
    }

    public static string _deg(double a)
    {
        return D.ToStringAsFixed(((a * 180L) / System.Math.PI), 0L);
    }

    public static (bool Finite, double Heading, double Neck, double Stretch) _ride(SpeciesDef s)
    {
        var g = CreatureGenome.Create(s, 1L);
        var ground = new LocalGround();
        double deep = 4L * g.LegLength + 1L;
        var b = new CreatureBody(g, position: new Vector3(default(Vector3.CtorZero)), ground: ground);
        double seat = MountTuning.SaddleHeight(g);
        var up = Vector3.Create(0.0, 1.0, 0.0);
        var rider = b.SaddleSpine + (up * seat);
        var fwd = Vector3.Create(0.0, 0.0, 1.0);
        double segLen = g.SpineLength / System.Math.Max((double)1L, (double)(b.Spine.Count - 1));
        var tuning = MountTuning.ForGenome(g);
        double top = tuning.RunSpeed * 0.35;
        // Gira como la montura (su giro a pie), a un lado y al otro.
        double rate = tuning.GroundTurnRate;
        double stretch = 0.0;
        double heading = 0.0;
        double neck = 0.0;
        double speed = 0.0;
        for (long i = 0; i < 20L * 60L; i++)
        {
            double t = (double)i / 60;
            ground.WaterHeight = deep * D.Clamp((double)((t - 1L) / 2L), 0.0, 1.0);
            // Anda 5 s de cada 7; andando, giros bruscos a un lado y al otro.
            bool moving = (D.Mod(t, 7L)) < 5L;
            double turn = (t < 4L || (!moving)) ? 0.0 : (((D.Mod(t, 3L)) < 1.5) ? rate : -rate);
            double a = turn * MountInWaterTestLib._dt;
            var o2_ = Vector3.Create(fwd.X * System.Math.Cos(a) + fwd.Z * System.Math.Sin(a), 0.0, (-fwd.X) * System.Math.Sin(a) + fwd.Z * System.Math.Cos(a));
            o2_.Normalize();
            fwd = o2_;
            // Arranca y frena con su peso, como la física (`groundResponse`).
            speed += ((moving ? top : 0.0) - speed) * System.Math.Min(1.0, tuning.GroundResponse * MountInWaterTestLib._dt);
            var v = fwd * speed;
            rider.AddScaled(v, MountInWaterTestLib._dt);
            rider.Y = System.Math.Max(ground.WaterHeight, b.SaddleSpine.Y) + seat;
            var err = (rider - (up * seat)) - b.SaddleSpine;
            err.Y = 0.0;
            // Como `_carry`: muy lejos, el cuerpo salta bajo el jinete.
            if (err.Length > 3L)
            {
                b.Teleport(b.Center + err);
            }
            b.DesiredVelocity.SetFrom(v + (err * 6.0));
            b.FaceTarget = b.Center + (fwd * 10.0);
            b.LookTarget = b.HeadPosition + (fwd * 5.0);
            b.Step(MountInWaterTestLib._dt);
            foreach (double x in b.Frames)
            {
                if (!double.IsFinite(x))
                {
                    return (Finite: false, Heading: 0.0, Neck: 0.0, Stretch: 0.0);
                }
            }
            if (t < 3.5)
            {
                continue;
            }
            // mientras el agua sube
            double[] p = b.Spine.Pos;
            for (long k = 0; k + 1 < b.Spine.Count; k++)
            {
                double d = System.Math.Sqrt(D.Pow(p[k * 3] - p[k * 3 + 3], 2L) + D.Pow(p[k * 3 + 1] - p[k * 3 + 4], 2L) + D.Pow(p[k * 3 + 2] - p[k * 3 + 5], 2L));
                stretch = System.Math.Max(stretch, d / segLen);
            }
            // El rumbo, andando y pasado el primer segundo tras una parada.
            if (moving && (D.Mod(t, 7L)) > 1L)
            {
                var bf = b.Forward.Clone();
                bf.Y = 0.0;
                if (bf.Length2 > 1e-6)
                {
                    heading = System.Math.Max(heading, System.Math.Acos(D.Clamp((double)bf.Normalized().Dot(fwd), -1.0, 1.0)));
                }
            }
            // El cuello: cuánto sube el primer tramo sobre la horizontal.
            double dh = System.Math.Sqrt(D.Pow(p[0] - p[3], 2L) + D.Pow(p[2] - p[5], 2L));
            neck = System.Math.Max(neck, System.Math.Atan2(p[1] - p[4], dh));
        }
        return (Finite: true, Heading: heading, Neck: neck, Stretch: stretch);
    }
}
