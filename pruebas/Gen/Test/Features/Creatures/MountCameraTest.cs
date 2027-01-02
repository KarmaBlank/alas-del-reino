// Traducido de test/features/creatures/mount_camera_test.dart.
#nullable disable
namespace Worldloom.Test.Features.Creatures;

public static partial class MountCameraTestLib
{

    /// <summary>
    /// Lo más que la cámara de 3.ª persona (a 1,3 × [size] detrás de la silla
    /// y 0,5 × [size] encima, como `FollowCamera` con la rueda en ×1) se mete
    /// en el cuerpo de [b] (u, + = adentro; con 0,1 u de plano cercano).
    /// </summary>
    public static double CameraInside(CreatureBody b, double size)
    {
        var p = new Vector3(default(Vector3.CtorZero));
        var up = new Vector3(default(Vector3.CtorZero));
        var fwd = new Vector3(default(Vector3.CtorZero));
        b.SaddleFrom(b.Frames, p, up, fwd, gap: TravelerBody.SaddleGap);
        var cam = p - (fwd * (MountCamera.Behind * size)) + (up * (0.5 * size));
        double worst = -DartDouble.Infinity;
        foreach (var it1_ in b.HitSpheres())
        {
            var c = it1_.Item2;
            double r = it1_.Item3;
            worst = System.Math.Max(worst, r + 0.1 - cam.DistanceTo(c));
        }
        return worst;
    }

    /// <summary>`primera_persona.md` §3 y `criaturas.md` §7.3.3.</summary>
    public static void MainOf()
    {
        Comprobar.Group("1.ª o 3.ª persona al montar (RideCameraMode)", () =>
        {
            Comprobar.Test("al montar sigue en 1.ª (§3.4)", () =>
            {
                var m = new RideCameraMode();
                bool fp = true;
                // a pie, en 1.ª (por defecto)
                fp = m.Update(riding: true, firstPerson: fp) ?? fp;
                Comprobar.Expect(fp, Comprobar.IsTrue);
                // Montado, cuadros sin cambios: no toca nada.
                Comprobar.Expect(m.Update(riding: true, firstPerson: fp), Comprobar.IsNull);
                fp = m.Update(riding: false, firstPerson: fp) ?? fp;
                Comprobar.Expect(fp, Comprobar.IsTrue);
            });
            Comprobar.Test("a pie siempre 1.ª: F3 solo cambia la vista montado (§3.3)", () =>
            {
                var m = new RideCameraMode();
                Comprobar.Expect(m.CanCycle, Comprobar.IsFalse);
                bool fp = m.Update(riding: true, firstPerson: true) ?? true;
                Comprobar.Expect(m.CanCycle, Comprobar.IsTrue);
                fp = false; // F3
                // Montado en 3.ª (o de frente): al bajar, 1.ª igual.
                fp = m.Update(riding: false, firstPerson: fp) ?? fp;
                Comprobar.Expect(fp, Comprobar.IsTrue);
                Comprobar.Expect(m.CanCycle, Comprobar.IsFalse);
                // Y la próxima vez se monta como lo dejó F3.
                Comprobar.Expect(m.Update(riding: true, firstPerson: true), Comprobar.IsFalse);
            });
            Comprobar.Test("montado, F3 puede entrar a 1.ª y eso se respeta", () =>
            {
                var m = new RideCameraMode();
                bool fp = m.Update(riding: true, firstPerson: true) ?? true;
                fp = true;
                // F3
                for (long i = 0; i < 100; i++)
                {
                    Comprobar.Expect(m.Update(riding: true, firstPerson: fp), Comprobar.IsNull);
                }
                // Al bajar, lo de a pie (1.ª).
                Comprobar.Expect(m.Update(riding: false, firstPerson: fp), Comprobar.IsTrue);
            });
        });
        Comprobar.Group("La cámara montada no queda dentro de la criatura (§7.3.3)", () =>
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
            Comprobar.Test("hay monturas de tierra y de agua", () =>
            {
                Comprobar.Expect(mounts.Where((SpeciesDef s) => s.Mount == MountKind.Land), Comprobar.IsNotEmpty);
                Comprobar.Expect(mounts.Where((SpeciesDef s) => (s.Mount == MountKind.Water) || (s.Mount == MountKind.Amphibious)), Comprobar.IsNotEmpty);
            });
            Comprobar.Test("quieta y caminando, la cámara queda fuera del cuerpo y la cola", () =>
            {
                string worstWho = default;
                double worst = -DartDouble.Infinity;
                foreach (var s in mounts)
                {
                    foreach (long seed in DartList<long>.Of(new long[] { 1L, 2L }))
                    {
                        var g = CreatureGenome.Create(s, seed);
                        var b = new CreatureBody(g, position: new Vector3(default(Vector3.CtorZero)));
                        double size = MountCamera.SizeFor(b);
                        for (long i = 0; i < 60L * 4L; i++)
                        {
                            double t = (double)i / 60;
                            if (t > 1L)
                            {
                                b.DesiredVelocity.SetValues(System.Math.Sin(t * 0.5) * 2L * g.Size, 0.0, System.Math.Cos(t * 0.5) * 2L * g.Size);
                            }
                            b.Step((double)1L / 60L);
                            if ((D.Mod(i, 6)) != 0)
                            {
                                continue;
                            }
                            double d = MountCameraTestLib.CameraInside(b, size);
                            if (d > worst)
                            {
                                worst = d;
                                worstWho = $"{s.Name} #{seed} t={D.ToStringAsFixed(t, 1L)}";
                            }
                        }
                    }
                }
                Comprobar.Expect(worst, Comprobar.LessThanOrEqualTo(0L), reason: $"peor: {D.S(worstWho)}");
            });
            Comprobar.Test("montada en pleno vuelo, el suelo lejano no aleja la cámara (dueño, 2027-01-01)", () =>
            {
                foreach (var s in mounts.Where((SpeciesDef s2) => s2.LegCount > 0))
                {
                    var b = new CreatureBody(CreatureGenome.Create(s, 1L), position: new Vector3(default(Vector3.CtorZero)));
                    for (long i = 0; i < 60; i++) b.Step((double)1L / 60L);
                    double near = MountCamera.SizeFor(b);
                    b.Ground.Point.Sub(b.Ground.Normal * 300.0);
                    Comprobar.Expect(MountCamera.SizeFor(b), Comprobar.LessThan(near * 1.25), reason: s.Name);
                }
            });
            Comprobar.Test("se ve entera con el jinete, de cualquier tamaño (§7.3.3)", () =>
            {
                // Dueño, obra-v3: «tiene que verse completa la criatura con el
                // jinete, como pasa con el ave». La cámara se aleja según lo que
                // mide cada una: la cabeza, la grupa, la cola y los pies en el
                // suelo caben en pantalla.
                foreach (var s in mounts.Where((SpeciesDef s2) => s2.LegCount > 0))
                {
                    var g = CreatureGenome.Create(s, 1L);
                    var b = new CreatureBody(g, position: new Vector3(default(Vector3.CtorZero)));
                    for (long i = 0; i < 60; i++)
                    {
                        b.Step((double)1L / 60L);
                    }
                    double size = MountCamera.SizeFor(b);
                    double frame = MountCamera.FrameFor(b);
                    Comprobar.Expect(size, Comprobar.GreaterThanOrEqualTo(frame), reason: s.Name);
                    // Ni pegada (antes 1,8 para casi todas) ni a kilómetros.
                    Comprobar.Expect(size * MountCamera.PerSize, Comprobar.InInclusiveRange(2.5, 12.0), reason: $"{s.Name}: {D.ToStringAsFixed(size, 2L)}");
                }
                // Una más grande se ve desde más lejos.
                SpeciesDef named(string n)
                {
                    return mounts.FirstWhere((SpeciesDef s) => s.Name == n);
                }
                double sizeOf(string n)
                {
                    var b = new CreatureBody(CreatureGenome.Create(named(n), 1L), position: new Vector3(default(Vector3.CtorZero)));
                    for (long i = 0; i < 60; i++)
                    {
                        b.Step((double)1L / 60L);
                    }
                    return MountCamera.SizeFor(b);
                }
                Comprobar.Expect(sizeOf("Elefante blanco"), Comprobar.GreaterThan(sizeOf("Onagro")));
            });
            Comprobar.Test("en las serpientes la cámara va cerca del jinete", () =>
            {
                // Con la silla en el cuello (§7.3.6) la cola queda lejos y abajo:
                // la cámara no se aleja a 7 u (antes ~5 × 1,3) y sigue afuera.
                foreach (var s in mounts.Where((SpeciesDef s2) => s2.Plan == BodyPlan.Serpent))
                {
                    var b = new CreatureBody(CreatureGenome.Create(s, 1L), position: new Vector3(default(Vector3.CtorZero)));
                    Comprobar.Expect(MountCamera.SizeFor(b), Comprobar.LessThanOrEqualTo(MountCamera.SwimmerCap));
                    Comprobar.Expect(b.SaddleAt, Comprobar.LessThan((b.Spine.Count - 1) * 0.3), reason: s.Name);
                }
            });
            Comprobar.Test("el piso es la cámara de a pie", () =>
            {
                Comprobar.Expect(MountCamera.FootSize, TravelerBody.CameraSize);
                foreach (var s in mounts)
                {
                    var b = new CreatureBody(CreatureGenome.Create(s, 1L), position: new Vector3(default(Vector3.CtorZero)));
                    Comprobar.Expect(MountCamera.SizeFor(b), Comprobar.GreaterThanOrEqualTo(MountCamera.FootSize));
                }
            });
        });
    }
}
