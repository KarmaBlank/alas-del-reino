// Traducido de test/features/wildlife/fauna_cuerpos_test.dart.
#nullable disable
namespace Worldloom.Test.Features.Wildlife;

public static partial class FaunaCuerposTestLib
{
    /// <summary>
    /// F3a (`fauna_por_planeta.md` §6): la fauna con el generador y la
    /// animación de las criaturas.
    /// </summary>
    public static readonly DartList<AnimalKind> _kinds = DartList<AnimalKind>.Unmodifiable(new AnimalKind[]
    {
        AnimalKind.Deer,
        AnimalKind.Aurochs,
        AnimalKind.Sheep,
        AnimalKind.Goat,
        AnimalKind.Pig,
        AnimalKind.Boar,
    });
    /// <summary>Aves de corral (paso (d)).</summary>
    public static readonly DartList<AnimalKind> _birds = DartList<AnimalKind>.Unmodifiable(new AnimalKind[] { AnimalKind.Hen, AnimalKind.Pheasant });

    public static CreatureBody _body(AnimalKind k)
    {
        return new CreatureBody(CreatureGenome.Create(FaunaSpecies.Of(k), FaunaSpecies.MeshSeed), position: new Vector3(default(Vector3.CtorZero)));
    }

    public static void MainOf()
    {
        Comprobar.Group("Perfil de fauna", () =>
        {
            Comprobar.Test("cada animal de pezuña con la cruz a su altura real", () =>
            {
                foreach (var k in FaunaCuerposTestLib._kinds)
                {
                    var b = FaunaCuerposTestLib._body(k);
                    for (long i = 0; i < 120; i++)
                    {
                        b.Step((double)1L / 60L);
                    }
                    Comprobar.Expect(b.Genome.Species.Foot, FootStyle.Hoof, reason: k.EnumName);
                    // La cruz: el lomo del pecho más su radio.
                    long at = D.Round(D.R(b.LegAnchors.First));
                    double top = b.Spine.Point(at).Y + b.Spine.Radii[at];
                    Comprobar.Expect(top, Comprobar.CloseTo(FaunaSpecies.Withers(k), FaunaSpecies.Withers(k) * 0.15), reason: k.EnumName);
                }
            });
            Comprobar.Test("fuera del Códice y una especie fija por animal", () =>
            {
                foreach (var k in FaunaCuerposTestLib._kinds)
                {
                    var s = FaunaSpecies.Of(k);
                    Comprobar.Expect(s.Number, Comprobar.GreaterThanOrEqualTo(FaunaSpecies.FirstNumber));
                    Comprobar.Expect(D.Identical(FaunaSpecies.Of(k), s), Comprobar.IsTrue);
                }
                Comprobar.Expect(FaunaSpecies.Of(AnimalKind.Crab), Comprobar.IsNull);
            });
            Comprobar.Test("la pata de pezuña tiene caña y el cerdo es pesado", () =>
            {
                var b = FaunaCuerposTestLib._body(AnimalKind.Deer);
                Comprobar.Expect(b.Joints.Where((JointDef j) => j.Kind == JointKind.Cannon).Length, 4L);
                Comprobar.Expect(BodyFit.Heaviness(FaunaSpecies.Of(AnimalKind.Pig)), Comprobar.GreaterThan(BodyFit.Heaviness(FaunaSpecies.Of(AnimalKind.Deer))));
            });
        });
        Comprobar.Group("Oveja esquilada", () =>
        {
            Comprobar.Test("mismo tamaño y esqueleto, sin lana; los demás no cambian", () =>
            {
                var wool = FaunaSpecies.Of(AnimalKind.Sheep);
                var shorn = FaunaSpecies.ShornOf(AnimalKind.Sheep);
                Comprobar.Expect(wool.Coat, CoatStyle.Wool);
                Comprobar.Expect(shorn.Coat, CoatStyle.Short);
                Comprobar.Expect(shorn.MinSize, wool.MinSize);
                var a = new CreatureBody(CreatureGenome.Create(wool, 1L), position: new Vector3(default(Vector3.CtorZero)));
                var b = new CreatureBody(CreatureGenome.Create(shorn, 1L), position: new Vector3(default(Vector3.CtorZero)));
                Comprobar.Expect(b.Joints.Length, a.Joints.Length);
                Comprobar.Expect(b.Frames.Length, a.Frames.Length);
                Comprobar.Expect(D.Identical(FaunaSpecies.ShornOf(AnimalKind.Deer), FaunaSpecies.Of(AnimalKind.Deer)), Comprobar.IsTrue);
            });
        });
        Comprobar.Group("Caja de golpe", () =>
        {
            Comprobar.Test("cubre cabeza, cruz, grupa y pezuñas; no el aire sobre el lomo", () =>
            {
                foreach (var k in D.Build(new DartList<AnimalKind>(), l1_ =>
                {
                    l1_.AddAll(FaunaCuerposTestLib._kinds);
                    l1_.AddAll(FaunaCuerposTestLib._birds);
                }))
                {
                    var b = FaunaCuerposTestLib._body(k);
                    for (long i = 0; i < 120; i++)
                    {
                        b.Step((double)1L / 60L);
                    }
                    var s = FaunaHitbox.Of(b);
                    double[] f = b.Frames;
                    var head = Vector3.Create(f[0], f[1], f[2]);
                    long n = b.Spine.Count;
                    var rump = b.Spine.Point(n - 1);
                    var withers = b.Spine.Point(D.Round(D.R(b.LegAnchors.First)));
                    Comprobar.Expect(FaunaHitbox.Distance(s, head), Comprobar.LessThan(0L), reason: k.EnumName);
                    Comprobar.Expect(FaunaHitbox.Distance(s, rump), Comprobar.LessThan(0L), reason: k.EnumName);
                    Comprobar.Expect(FaunaHitbox.Distance(s, withers), Comprobar.LessThan(0L), reason: k.EnumName);
                    foreach (var foot in b.Feet)
                    {
                        // Un poco sobre el suelo: la caña o el dedo.
                        var p = foot.Planted + Vector3.Create(0.0, b.Genome.LegLength * 0.15, 0.0);
                        Comprobar.Expect(FaunaHitbox.Distance(s, p), Comprobar.LessThan(0L), reason: k.EnumName);
                    }
                    var above = withers + Vector3.Create(0.0, b.Spine.Radii.Reduce(System.Math.Max) * 2.5, 0.0);
                    Comprobar.Expect(FaunaHitbox.Distance(s, above), Comprobar.GreaterThan(0L), reason: k.EnumName);
                }
            });
        });
        Comprobar.Group("Aves de corral", () =>
        {
            Comprobar.Test("bípedas, pata de ave de tres huesos y el lomo a su altura", () =>
            {
                foreach (var k in FaunaCuerposTestLib._birds)
                {
                    var b = FaunaCuerposTestLib._body(k);
                    for (long i = 0; i < 120; i++)
                    {
                        b.Step((double)1L / 60L);
                    }
                    Comprobar.Expect(b.Genome.Species.Plan, BodyPlan.Biped, reason: k.EnumName);
                    Comprobar.Expect(b.Taloned, Comprobar.IsTrue, reason: k.EnumName);
                    Comprobar.Expect(b.Feet.Length, 2L, reason: k.EnumName);
                    Comprobar.Expect(b.Joints.Where((JointDef j) => j.Kind == JointKind.Cannon).Length, 2L, reason: k.EnumName);
                    long at = D.Round(D.R(b.LegAnchors.First));
                    double top = b.Spine.Point(at).Y + b.Spine.Radii[at];
                    Comprobar.Expect(top, Comprobar.CloseTo(FaunaSpecies.Withers(k), FaunaSpecies.Withers(k) * 0.2), reason: k.EnumName);
                    // El cuello sube: la cabeza más alta que el lomo.
                    Comprobar.Expect(b.NeckLift, Comprobar.GreaterThan(0L), reason: k.EnumName);
                }
            });
            Comprobar.Test("al caminar alterna los pies: nunca los dos en el aire", () =>
            {
                foreach (var k in FaunaCuerposTestLib._birds)
                {
                    var b = FaunaCuerposTestLib._body(k);
                    var g = b.Genome;
                    long both = 0;
                    long steps = 0;
                    for (long i = 0; i < 600; i++)
                    {
                        b.DesiredVelocity.SetValues(0.0, 0.0, 0.5 * g.LegLength);
                        b.Step((double)1L / 60L);
                        if (i < 60)
                        {
                            continue;
                        }
                        if (b.Feet.Every((FootState f) => f.Swinging))
                        {
                            both++;
                        }
                        steps++;
                    }
                    Comprobar.Expect((double)both / steps, Comprobar.LessThan(0.05), reason: k.EnumName);
                }
            });
        });
        Comprobar.Group("Marchas", () =>
        {
            Comprobar.Test("los pies apoyados no patinan", () =>
            {
                foreach (var k in D.Build(new DartList<AnimalKind>(), l2_ =>
                {
                    l2_.AddAll(FaunaCuerposTestLib._kinds);
                    l2_.AddAll(FaunaCuerposTestLib._birds);
                }))
                {
                    var b = FaunaCuerposTestLib._body(k);
                    var g = b.Genome;
                    // Paso, trote y galope: en largos de pata por segundo (leg_ik).
                    foreach (double v in DartList<double>.Of(new double[] { 0.5, 1.3, 2.4 }))
                    {
                        var was = D.Build(new DartList<Vector3>(), l3_ =>
                        {
                            foreach (var f in b.Feet)
                            {
                                l3_.Add(f.Planted.Clone());
                            }
                        });
                        var wasSwing = D.Build(new DartList<bool>(), l4_ =>
                        {
                            foreach (var f in b.Feet)
                            {
                                l4_.Add(f.Swinging);
                            }
                        });
                        double worst = 0.0;
                        for (long i = 0; i < 240; i++)
                        {
                            b.DesiredVelocity.SetValues(0.0, 0.0, v * g.LegLength);
                            b.Step((double)1L / 60L);
                            for (long l = 0; l < b.Feet.Length; l++)
                            {
                                var f = b.Feet[l];
                                if ((!f.Swinging) && (!wasSwing[l]))
                                {
                                    worst = System.Math.Max(worst, f.Planted.DistanceTo(was[l]));
                                }
                                was[l].SetFrom(f.Planted);
                                wasSwing[l] = f.Swinging;
                            }
                        }
                        Comprobar.Expect(worst, Comprobar.LessThan(1e-6), reason: $"{k.EnumName} a {D.S(v)}");
                    }
                }
            });
            Comprobar.Test("al trote las diagonales van juntas y los pares de lado, no", () =>
            {
                var b = FaunaCuerposTestLib._body(AnimalKind.Deer);
                var g = b.Genome;
                long together = 0;
                long sides = 0;
                long n = 0;
                for (long i = 0; i < 600; i++)
                {
                    b.DesiredVelocity.SetValues(0.0, 0.0, 1.3 * g.LegLength);
                    b.Step((double)1L / 60L);
                    if (i < 240 || (b.Gait != Gait.Trot))
                    {
                        continue;
                    }
                    var s = D.Build(new DartList<bool>(), l5_ =>
                    {
                        foreach (var f in b.Feet)
                        {
                            l5_.Add(f.Swinging);
                        }
                    });
                    n++;
                    // 0 y 1 manos (izq., der.); 2 y 3 patas (izq., der.).
                    if ((s[0] == s[3]) && (s[1] == s[2]))
                    {
                        together++;
                    }
                    if (s[0] && s[2])
                    {
                        sides++;
                    }
                }
                Comprobar.Expect(n, Comprobar.GreaterThan(60L), reason: "llega al trote");
                Comprobar.Expect((double)together / n, Comprobar.GreaterThan(0.7));
                Comprobar.Expect((double)sides / n, Comprobar.LessThan(0.15));
            });
        });
        Comprobar.Group("Puente cerebro → cuerpo", () =>
        {
            Comprobar.Test("el cuerpo sigue al animal en una vuelta sin quedarse atrás", () =>
            {
                var b = FaunaCuerposTestLib._body(AnimalKind.Deer);
                var a = new FaunaInput(1L, AnimalKind.Deer);
                // El planeta: el suelo lejos, arriba el +Y (el cuerpo de prueba
                // tiene suelo plano en y = 0).
                const double r = 1.5;
                double worst = 0.0;
                for (long i = 0; i < 600; i++)
                {
                    double t = ((double)i / 60) * 0.4;
                    a.Position.SetValues(System.Math.Sin(t) * r, 0.0, System.Math.Cos(t) * r);
                    a.Heading.SetValues(System.Math.Cos(t), 0.0, -System.Math.Sin(t));
                    a.Speed = 0.4 * r;
                    FaunaBridge.Drive(a, b);
                    b.Step((double)1L / 60L);
                    if (i > 120)
                    {
                        var c = b.Center;
                        c.Y = 0.0;
                        worst = System.Math.Max(worst, c.DistanceTo(a.Position));
                    }
                }
                Comprobar.Expect(worst, Comprobar.LessThan(0.15));
            });
            // `criaturas.md` §5.2.4 (0.5.4: «se van teletransportando paso a
            // paso»): arranca mirando al jugador y huye hacia atrás a 5 u/s.
            foreach (var k in D.Build(new DartList<AnimalKind>(), l6_ =>
            {
                l6_.AddAll(FaunaCuerposTestLib._kinds);
                l6_.AddAll(FaunaCuerposTestLib._birds);
            }))
            {
                Comprobar.Test($"{k.EnumName} huye corriendo de frente, sin saltos", () =>
                {
                    var b = FaunaCuerposTestLib._body(k);
                    var a = new FaunaInput(1L, k);
                    var away = Vector3.Create(0.0, 0.0, -1.0);
                    long snaps = 0;
                    double top = 0.0;
                    var before = b.Center.Clone();
                    for (long i = 0; i < 240; i++)
                    {
                        double t = (double)i / 60;
                        double speed = System.Math.Min(5.0, (5L * t) / 0.25);
                        a.Heading.SetFrom(away);
                        a.Speed = speed;
                        a.Position.SetFrom(away * (5L * System.Math.Max(0.0, t - 0.12)));
                        FaunaBridge.Drive(a, b);
                        b.Step((double)1L / 60L);
                        var c = b.Center;
                        c.Y = 0.0;
                        double jump = c.DistanceTo(D.Also(before, o7_ => { o7_.Y = 0.0; }));
                        if (jump > 0.5)
                        {
                            snaps++;
                        }
                        before = c.Clone();
                        if (i > 120)
                        {
                            top = System.Math.Max(top, b.Velocity.Length);
                            // De frente: el cuerpo mira hacia donde corre.
                            Comprobar.Expect(b.Forward.Dot(away), Comprobar.GreaterThan(0.8), reason: $"cuadro {i}");
                        }
                    }
                    Comprobar.Expect(snaps, Comprobar.LessThanOrEqualTo(1L), reason: "saltos del cuerpo");
                    Comprobar.Expect(top, Comprobar.GreaterThan(3.5), reason: "nunca llega a correr");
                });
            }
            Comprobar.Test("come, duerme y al morir cae de lado", () =>
            {
                Comprobar.Expect(FaunaBridge.GestureOf(dead: false, sleep: 0.0, speed: 0.0, headDown: 1.0), BodyGesture.Eat);
                Comprobar.Expect(FaunaBridge.GestureOf(dead: false, sleep: 1.0, speed: 0.0, headDown: 0.0), BodyGesture.Sleep);
                Comprobar.Expect(FaunaBridge.GestureOf(dead: true, sleep: 0.0, speed: 0.0, headDown: 0.0), BodyGesture.Die);
                Comprobar.Expect(FaunaBridge.GestureOf(dead: false, sleep: 0.0, speed: 1.0, headDown: 1.0), BodyGesture.Stand);
                // Muerto: el lomo queda de costado (el «arriba» del pecho casi
                // horizontal) y el cuerpo, junto al suelo.
                foreach (var k in D.Build(new DartList<AnimalKind>(), l8_ =>
                {
                    l8_.AddAll(FaunaCuerposTestLib._kinds);
                    l8_.AddAll(FaunaCuerposTestLib._birds);
                }))
                {
                    var b = FaunaCuerposTestLib._body(k);
                    for (long i = 0; i < 60; i++)
                    {
                        b.Step((double)1L / 60L);
                    }
                    b.Gesture = BodyGesture.Die;
                    for (long i = 0; i < 120; i++)
                    {
                        b.Step((double)1L / 60L);
                    }
                    double[] f = b.Frames;
                    long m = D.Round(D.R(b.LegAnchors.First));
                    var chestUp = Vector3.Create(f[m * 12 + 6], f[m * 12 + 7], f[m * 12 + 8]);
                    chestUp.Normalize();
                    Comprobar.Expect(System.Math.Abs(chestUp.Y), Comprobar.LessThan(0.35), reason: k.EnumName);
                    double y = f[m * 12 + 1];
                    double r = 0.0;
                    foreach (double x in b.Spine.Radii)
                    {
                        r = System.Math.Max(r, x);
                    }
                    Comprobar.Expect(y, Comprobar.LessThan(r * 2.2), reason: k.EnumName);
                    // Los pies no quedan bajo el suelo.
                    for (long j = 0; j < b.Joints.Length; j++)
                    {
                        Comprobar.Expect(f[j * 12 + 1], Comprobar.GreaterThan((-r) * 0.5), reason: k.EnumName);
                    }
                }
            });
        });
    }
}
