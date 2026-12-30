// Traducido de test/features/creatures/creature_jump_test.dart.
#nullable disable
namespace Worldloom.Test.Features.Creatures;

public static partial class CreatureJumpTestLib
{
    public const double _dt = 0.016666666666666666;

    /// <summary>Altura del lomo (eslabón del medio) sobre el suelo.</summary>
    public static double _back(CreatureBody b)
    {
        var m = b.Spine.Point(D.DivInt(b.Spine.Count, 2));
        return b.Ground.HeightOf(m.X, m.Y, m.Z);
    }

    /// <summary>Lo más que cuelgan los pies bajo el lomo, en lo dibujado (u).</summary>
    public static double _hang(CreatureBody b)
    {
        double back = CreatureJumpTestLib._back(b) + b.Lift;
        double most = 0.0;
        foreach (var f in b.Feet)
        {
            var p = f.Position;
            most = System.Math.Max(most, back - (b.Ground.HeightOf(p.X, p.Y, p.Z) + b.Lift));
        }
        return most;
    }

    /// <summary>
    /// Salto procedural en todas (`criaturas.md` §4.3.2): empuja con las
    /// traseras, recoge las patas en el aire, las estira al caer y el cuerpo
    /// carga el peso al aterrizar.
    /// </summary>
    public static void MainOf()
    {
        var legged = D.Build(new DartList<SpeciesDef>(), l1_ =>
        {
            foreach (var s in CreatureFamilyLib.CodexSpecies)
            {
                if (s.Implemented && s.LegCount >= 2 && (s.Plan != BodyPlan.Bird) && (!s.Aquatic))
                {
                    l1_.Add(s);
                }
            }
        });
        Comprobar.Test("hay de patas", () => { Comprobar.Expect(legged, Comprobar.IsNotEmpty); });
        foreach (bool run in DartList<bool>.Of(new bool[] { false, true }))
        {
            Comprobar.Test(($"salta {(run ? "corriendo" : "quieta")}: impulso, patas recogidas, " + "aterriza con peso"), () =>
            {
                foreach (var s in legged)
                {
                    var g = CreatureGenome.Create(s, 2L);
                    var b = new CreatureBody(g, position: new Vector3(default(Vector3.CtorZero)), ground: new LocalGround());
                    double speed = run ? 2.5 * g.LegLength : 0.0;
                    void drive()
                    {
                        b.DesiredVelocity.SetValues(0.0, 0.0, speed);
                        b.LookTarget = b.HeadPosition + Vector3.Create(0.0, 0.0, 5.0);
                    }
                    for (long i = 0; i < 90; i++)
                    {
                        drive();
                        b.Step(CreatureJumpTestLib._dt);
                    }
                    double standHang = CreatureJumpTestLib._hang(b);
                    double standBack = CreatureJumpTestLib._back(b);
                    // Un salto de 0,7 s, tan alto como media pata.
                    const double air = 0.7;
                    double top = 0.5 * g.LegLength;
                    bool pushOk = true;
                    double tuck = -DartDouble.Infinity;
                    double lowest = DartDouble.Infinity;
                    for (long i = 0; i < D.Round((air / CreatureJumpTestLib._dt)) + 60; i++)
                    {
                        double t = i * CreatureJumpTestLib._dt;
                        b.Lift = (t < air) ? 4L * top * (t / air) * (1L - (t / air)) : 0.0;
                        drive();
                        b.Step(CreatureJumpTestLib._dt);
                        foreach (double x in b.Frames)
                        {
                            Comprobar.Expect(double.IsFinite(x), Comprobar.IsTrue, reason: s.Name);
                        }
                        if (b.Leaping && t < CreatureBody.PushTime * 0.8)
                        {
                            // Empuja: una trasera sigue en el suelo (en lo dibujado).
                            var f = ((FootState)(object)b.Feet.Last).Position;
                            double h = b.Ground.HeightOf(f.X, f.Y, f.Z) + b.Lift;
                            if (System.Math.Abs(h) > 0.02 * g.Size + 0.005)
                            {
                                pushOk = false;
                            }
                        }
                        if (t > 0.2 && t < 0.35)
                        {
                            // Recogidas: cada pie sube respecto de su pose de pie (de pie,
                            // a ras del suelo; colgando como antes, igual).
                            double least = DartDouble.Infinity;
                            foreach (var f in b.Feet)
                            {
                                var p = f.Position;
                                least = System.Math.Min(least, b.Ground.HeightOf(p.X, p.Y, p.Z));
                            }
                            tuck = System.Math.Max(tuck, least);
                        }
                        if (t > air)
                        {
                            lowest = System.Math.Min(lowest, CreatureJumpTestLib._back(b));
                        }
                    }
                    Comprobar.Expect(pushOk, Comprobar.IsTrue, reason: $"{s.Name}: impulso");
                    // Subiendo, las patas recogidas: cuelgan menos que de pie.
                    Comprobar.Expect(tuck, Comprobar.GreaterThan(0.15 * standHang), reason: $"{s.Name}: recoge");
                    // Aterriza: el lomo baja un poco y los pies quedan en el suelo. Las
                    // de vientre a ras (comadrejas, lagartos) no tienen dónde bajar.
                    double belly = b.Spine.Radii[D.DivInt(b.Spine.Count, 2)];
                    if (standBack > 1.6 * belly)
                    {
                        Comprobar.Expect(lowest, Comprobar.LessThan(standBack - 0.05 * standHang), reason: $"{s.Name}: carga el peso");
                    }
                    Comprobar.Expect(b.Leaping, Comprobar.IsFalse);
                    // Las apoyadas, en el suelo (corriendo, alguna va en su paso).
                    foreach (var f in b.Feet.Where((FootState f2) => !f2.Swinging))
                    {
                        var p = f.Position;
                        Comprobar.Expect(System.Math.Abs(b.Ground.HeightOf(p.X, p.Y, p.Z)), Comprobar.LessThan(0.03 * g.Size + 0.01), reason: $"{s.Name}: pies al suelo");
                    }
                }
            });
        }
        // Salto alto como el del juego (~2 patas, 0,9 s): el lomo no se empina.
        // Antes la cabeza subía con las patas recogidas y el cuerpo se paraba
        // como un canguro (hasta 69° el Ciervo de cedro).
        foreach (bool run in DartList<bool>.Of(new bool[] { false, true }))
        {
            Comprobar.Test($"salta alto {(run ? "corriendo" : "quieta")}: el lomo no se empina", () =>
            {
                foreach (var s in legged)
                {
                    var g = CreatureGenome.Create(s, 2L);
                    var b = new CreatureBody(g, position: new Vector3(default(Vector3.CtorZero)), ground: new LocalGround());
                    double speed = run ? 2.5 * g.LegLength : 0.0;
                    void drive()
                    {
                        b.DesiredVelocity.SetValues(0.0, 0.0, speed);
                        b.LookTarget = b.HeadPosition + Vector3.Create(0.0, 0.0, 5.0);
                    }
                    // Inclinación de la cabeza a la cola respecto del suelo (°).
                    double pitch()
                    {
                        var d = b.Spine.Point(0L) - b.Spine.Point(b.Spine.Count - 1);
                        return (System.Math.Atan2(d.Y, System.Math.Sqrt(d.X * d.X + d.Z * d.Z)) * 180L) / System.Math.PI;
                    }
                    for (long i = 0; i < 120; i++)
                    {
                        drive();
                        b.Step(CreatureJumpTestLib._dt);
                    }
                    double rest = pitch();
                    const double air = 0.9;
                    double top = 2L * g.LegLength;
                    double worst = 0.0;
                    for (long i = 0; i < D.Round((air / CreatureJumpTestLib._dt)) + 60; i++)
                    {
                        double t = i * CreatureJumpTestLib._dt;
                        b.Lift = (t < air) ? 4L * top * (t / air) * (1L - (t / air)) : 0.0;
                        drive();
                        b.Step(CreatureJumpTestLib._dt);
                        worst = System.Math.Max(worst, System.Math.Abs((pitch() - rest)));
                    }
                    // Las monturas, casi planas; las chicas de columna corta exageran
                    // cualquier diferencia de altura.
                    bool mount = (s.Mount == MountKind.Land) || (s.Mount == MountKind.Amphibious);
                    Comprobar.Expect(worst, Comprobar.LessThan(mount ? 12L : 20L), reason: s.Name);
                }
            });
        }
    }
}
