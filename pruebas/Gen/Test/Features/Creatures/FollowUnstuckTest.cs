// Traducido de test/features/creatures/follow_unstuck_test.dart.
#nullable disable
namespace Worldloom.Test.Features.Creatures;

public static partial class FollowUnstuckTestLib
{

    /// <summary>
    /// `criaturas.md` §7.2: la compañera que te sigue no se queda trabada
    /// contra algo sólido: rodea, salta y, al final, aparece a tu lado.
    /// </summary>
    public static void MainOf()
    {
        const double dt = 0.1;
        // Pasos hasta la primera acción distinta de `none`, sin avanzar.
        (UnstuckAction, double) until(FollowUnstuck u, double d = 5.0)
        {
            for (double t = 0.0; t < 20L; t += dt)
            {
                var a = u.Step(dt, d, moving: true);
                if (a != UnstuckAction.None)
                {
                    return (a, t + dt);
                }
            }
            return (UnstuckAction.None, DartDouble.Infinity);
        }
        Comprobar.Test("sin avanzar: a los 3 s rodea, luego salta, luego aparece", () =>
        {
            var u = new FollowUnstuck();
            var (a1, t1) = until(u);
            Comprobar.Expect(a1, UnstuckAction.Detour);
            Comprobar.Expect(t1, Comprobar.CloseTo(FollowUnstuck.StuckTime, 0.15));
            Comprobar.Expect(u.DetourSide, Comprobar.IsNot(0L));
            var (a2, _) = until(u);
            Comprobar.Expect(a2, UnstuckAction.Hop);
            Comprobar.Expect(u.Hopping, Comprobar.IsTrue);
            var (a3, _) = until(u);
            Comprobar.Expect(a3, UnstuckAction.Reappear);
            Comprobar.Expect(u.Tries, 0L);
        });
        Comprobar.Test("si avanza, no pasa nada; si llega, vuelve a empezar", () =>
        {
            var u = new FollowUnstuck();
            double d = 30.0;
            for (double t = 0.0; t < 10L; t += dt)
            {
                d -= 0.2;
                Comprobar.Expect(u.Step(dt, d, moving: true), UnstuckAction.None);
            }
            var (a, _) = until(u, d: d);
            Comprobar.Expect(a, UnstuckAction.Detour);
            u.Step(dt, 0.5, moving: true);
            Comprobar.Expect(u.Tries, 0L);
            Comprobar.Expect(u.DetourSide, 0L);
        });
        Comprobar.Test("quieta (no quiere moverse) no cuenta como trabada", () =>
        {
            var u = new FollowUnstuck();
            for (double t = 0.0; t < 10L; t += dt)
            {
                Comprobar.Expect(u.Step(dt, 5.0, moving: false), UnstuckAction.None);
            }
        });
        Comprobar.Test("rodeando va abierta 75°, cada vez del otro lado", () =>
        {
            var u = new FollowUnstuck();
            var up = Vector3.Create(0.0, 1.0, 0.0);
            var to = Vector3.Create(5.0, 0.0, 0.0);
            Comprobar.Expect(u.Steer(to, up).X, Comprobar.CloseTo(1L, 1e-9));
            until(u);
            var s1 = u.Steer(to, up);
            Comprobar.Expect(System.Math.Acos(s1.X), Comprobar.CloseTo(FollowUnstuck.DetourAngle, 1e-6));
            // Termina el rodeo, avanza y se vuelve a trabar: el otro lado.
            for (double t = 0.0; t < 2L; t += dt)
            {
                u.Step(dt, 5L - t, moving: true);
            }
            u.Step(dt, 1.5, moving: true);
            var (a, _) = until(u, d: 1.5);
            Comprobar.Expect(a, UnstuckAction.Detour);
            Comprobar.Expect(D.Sign(u.Steer(to, up).Z), -D.Sign(s1.Z));
        });
        Comprobar.Test("con el cuerpo: detrás de una pared corta, llega a su puesto", () =>
        {
            // Una pared de 3 u de ancho, de frente, entre ella y su puesto.
            var w = CreatureSolidsTestLib.SolidsOf(DartList<Obstacle>.Of(new Obstacle[]
            {
                new Obstacle(Vector3.Create(3.0, 0.3, 0.0), Vector3.Create(0.0, 0.0, 1.0), 0.3, halfLength: 1.5),
            }));
            var s = CreatureFamilyLib.CodexSpecies.FirstWhere((SpeciesDef s2) => s2.Mount == MountKind.Land);
            var b = new CreatureBody(CreatureGenome.Create(s, 1L), position: Vector3.Create(0.0, 1.0, 0.0), heading: Vector3.Create(1.0, 0.0, 0.0), ground: new LocalGround());
            var goal = Vector3.Create(8.0, 0.0, 0.0);
            var u = new FollowUnstuck();
            var up = Vector3.Create(0.0, 1.0, 0.0);
            DartList<UnstuckAction> acts = new DartList<UnstuckAction>();
            bool reached = false;
            double sp = 2.0 * System.Math.Max(0.6, s.MaxSize);
            double brain = 0.0;
            for (long i = 0; i < 60L * 30L && (!reached); i++)
            {
                b.Solids = u.Hopping ? (System.Func<Vector3, double, Vector3>)(null) : (System.Func<Vector3, double, Vector3>)(w.Push);
                brain += (double)1L / 60L;
                if (brain >= dt)
                {
                    brain = 0.0;
                    var to = goal - b.Center;
                    to.Y = 0.0;
                    var a = u.Step(dt, to.Length, moving: true);
                    if (a != UnstuckAction.None)
                    {
                        acts.Add(a);
                    }
                    if (a == UnstuckAction.Reappear)
                    {
                        // El controlador la trae con el fundido (aquí: llegó).
                        reached = true;
                        break;
                    }
                    b.DesiredVelocity.SetFrom(u.Steer(to, up) * sp);
                }
                b.Step((double)1L / 60L);
                var flat = goal - b.Center;
                flat.Y = 0.0;
                if (flat.Length < 1.5)
                {
                    reached = true;
                }
            }
            Comprobar.Expect(reached, Comprobar.IsTrue, reason: $"acciones: {D.S(acts)}");
            Comprobar.Expect(acts, Comprobar.IsNot(Comprobar.Contains(UnstuckAction.Reappear)));
        });
    }
}
