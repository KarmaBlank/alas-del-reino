// Traducido de test/features/wildlife/fauna_viva_test.dart.
#nullable disable
namespace Worldloom.Test.Features.Wildlife;


/// <summary>Fauna viva (`pesca_y_cocina.md` §13).</summary>
public partial class FaunaVivaTestFlat : AnimalGround
{
    public readonly double R;

    public FaunaVivaTestFlat(double r)
    {
        this.R = r;
    }

    public double FloorRadius(Vector3 d)
    {
        return R;
    }

    public bool IsWater(Vector3 d)
    {
        return false;
    }
}
public static partial class FaunaVivaTestLib
{
    public const double _r = 100.0;
    public static readonly FaunaVivaTestFlat _g = new FaunaVivaTestFlat(FaunaVivaTestLib._r);
    public static readonly Vector3 _far = Vector3.Create(60.0, FaunaVivaTestLib._r, 0.0);

    public static AnimalAgent _agent(AnimalDef def, long id = 1, long group = -1)
    {
        return new AnimalAgent(id: id, def: def, home: Vector3.Create(0.0, FaunaVivaTestLib._r, 0.0), size: 1.0, seed: id * 7 + 1, group: group);
    }

    public static void _run(AnimalAgent a, double secs, Vector3 player, double speed = 0.0, Vector3 bird = null, double birdSpeed = 0.0, double night = 0.0)
    {
        long n = D.Round((secs * 60L));
        for (long i = 0; i < n; i++)
        {
            a.Step((double)1L / 60L, player, speed, FaunaVivaTestLib._g, bird: bird, birdSpeed: birdSpeed, night: night);
        }
    }

    public static void MainOf()
    {
        Comprobar.Test("hábitats: pradera, borde y bosque por el número de la celda", () =>
        {
            Comprobar.Expect(Animals.HabitatAt(20.0, 0.1), AnimalHabitat.Meadow);
            Comprobar.Expect(Animals.HabitatAt(20.0, 0.4), AnimalHabitat.Edge);
            Comprobar.Expect(Animals.HabitatAt(20.0, 0.8), AnimalHabitat.Forest);
            var edge = Animals.LivingIn(AnimalHabitat.Edge).Map((System.Func<AnimalDef, AnimalKind>)((AnimalDef a) => a.Kind));
            Comprobar.Expect(edge, Comprobar.ContainsAll(DartList<object>.Of(new object[] { AnimalKind.Deer, AnimalKind.Fox })));
            Comprobar.Expect(Animals.LivingIn(AnimalHabitat.Meadow).Map((System.Func<AnimalDef, AnimalKind>)((AnimalDef a) => a.Kind)), Comprobar.Contains(AnimalKind.Aurochs));
            Comprobar.Expect(Animals.Of(AnimalKind.Fox), Animals.Fox);
            Comprobar.Expect(Animals.Of(AnimalKind.Aurochs), Animals.Aurochs);
        });
        Comprobar.Test("horario: los de día duermen de noche, los de noche al revés", () =>
        {
            Comprobar.Expect(Animals.Awake(Animals.Aurochs, 0.0, 0.5), Comprobar.IsTrue);
            Comprobar.Expect(Animals.Awake(Animals.Aurochs, 1.0, 0.5), Comprobar.IsFalse);
            Comprobar.Expect(Animals.Awake(Animals.Fox, 0.0, 0.5), Comprobar.IsFalse);
            Comprobar.Expect(Animals.Awake(Animals.Fox, 1.0, 0.5), Comprobar.IsTrue);
            Comprobar.Expect(Animals.Awake(Animals.Rabbit, 1.0, 0.5), Comprobar.IsTrue);
        });
        Comprobar.Test("de noche el uro se echa a dormir; si lo despiertas, huye", () =>
        {
            var a = FaunaVivaTestLib._agent(Animals.Aurochs);
            FaunaVivaTestLib._run(a, 6.0, FaunaVivaTestLib._far, night: 1.0);
            Comprobar.Expect(a.State, AnimalState.Sleep);
            Comprobar.Expect(a.SleepK, Comprobar.GreaterThan(0.9));
            // A 3 u no se entera (alerta × 0,35 = 1,75 u).
            FaunaVivaTestLib._run(a, 1.0, Vector3.Create(3.0, FaunaVivaTestLib._r, 0.0), speed: 2.0, night: 1.0);
            Comprobar.Expect(a.State, AnimalState.Sleep);
            // A 1 u se levanta y huye.
            FaunaVivaTestLib._run(a, 1.2, Vector3.Create(1.0, FaunaVivaTestLib._r, 0.0), speed: 2.0, night: 1.0);
            Comprobar.Expect(a.State, AnimalState.Flee);
            Comprobar.Expect(a.SleepK, Comprobar.LessThan(0.5));
        });
        Comprobar.Test("el zorro de día vuelve a su madriguera y se esconde", () =>
        {
            var a = FaunaVivaTestLib._agent(Animals.Fox);
            a.Position.SetValues(4.0, FaunaVivaTestLib._r, 0.0);
            FaunaVivaTestLib._run(a, 15.0, FaunaVivaTestLib._far, night: 0.0);
            Comprobar.Expect(a.Hidden, Comprobar.IsTrue);
        });
        Comprobar.Test("el ave asusta más que el viajero (1,6× si vuela rápido)", () =>
        {
            // Ciervo: alerta 4 u. El ave a 5,5 u volando a 8 u/s lo alerta.
            var a = FaunaVivaTestLib._agent(Animals.Deer);
            FaunaVivaTestLib._run(a, 0.2, FaunaVivaTestLib._far, bird: Vector3.Create(5.5, FaunaVivaTestLib._r, 0.0), birdSpeed: 8.0);
            Comprobar.Expect(a.State, AnimalState.Alert);
            // El viajero a 5,5 u no.
            var b = FaunaVivaTestLib._agent(Animals.Deer);
            FaunaVivaTestLib._run(b, 0.2, Vector3.Create(5.5, FaunaVivaTestLib._r, 0.0), speed: 4.0);
            Comprobar.Expect(b.State, Comprobar.IsNot(AnimalState.Alert));
        });
        Comprobar.Test("mira con la cabeza hacia la amenaza y, si no se acerca, vuelve a comer", () =>
        {
            var a = FaunaVivaTestLib._agent(Animals.Deer);
            // Rumbo inicial: tangente; la amenaza a su derecha o izquierda.
            var right = a.Position.Normalized().Cross(a.Heading);
            right.Normalize();
            var player = a.Position + (right * 3.0);
            FaunaVivaTestLib._run(a, 0.5, player, speed: 0.5);
            // despacio: alerta 2 u... cerca igual
            var p2 = a.Position + (right * 1.9);
            FaunaVivaTestLib._run(a, 0.4, p2, speed: 0.5);
            Comprobar.Expect(a.State, AnimalState.Alert);
            Comprobar.Expect(a.LookYaw, Comprobar.GreaterThan(0.3));
            // + a la derecha
            // Quieto a 1,9 u (> 0,6 × 2): no huye, a los 4 s vuelve a comer.
            FaunaVivaTestLib._run(a, 4.5, p2, speed: 0.0);
            Comprobar.Expect(a.State, Comprobar.IsNot(AnimalState.Flee));
        });
        Comprobar.Test("pasado el susto vuelve caminando a su casa", () =>
        {
            var a = FaunaVivaTestLib._agent(Animals.Rabbit);
            var player = Vector3.Create(1.0, FaunaVivaTestLib._r, 0.0);
            FaunaVivaTestLib._run(a, 1.0, player, speed: 4.0);
            Comprobar.Expect(a.State, AnimalState.Flee);
            FaunaVivaTestLib._run(a, 4.0, player, speed: 4.0);
            // El jugador se va: vuelve.
            FaunaVivaTestLib._run(a, 25.0, FaunaVivaTestLib._far);
            Comprobar.Expect(a.Position.DistanceTo(Vector3.Create(0.0, FaunaVivaTestLib._r, 0.0)), Comprobar.LessThan(3.5));
            Comprobar.Expect(a.State, Comprobar.IsNot(AnimalState.Flee));
        });
        Comprobar.Test("manada: si uno huye, el resto huye poco después", () =>
        {
            var a = FaunaVivaTestLib._agent(Animals.Aurochs, id: 1L, group: 9L);
            var b = FaunaVivaTestLib._agent(Animals.Aurochs, id: 2L, group: 9L);
            b.Panic(Vector3.Create(2.0, FaunaVivaTestLib._r, 0.0), 0.2);
            FaunaVivaTestLib._run(b, 0.1, FaunaVivaTestLib._far);
            Comprobar.Expect(b.State, Comprobar.IsNot(AnimalState.Flee));
            FaunaVivaTestLib._run(b, 0.2, FaunaVivaTestLib._far);
            Comprobar.Expect(b.State, AnimalState.Flee);
            Comprobar.Expect(a.State, Comprobar.IsNot(AnimalState.Flee));
        });
        Comprobar.Test("las poses nuevas (dormido, agachado, mirando) no dan números raros", () =>
        {
            foreach (var d in Animals.All)
            {
                var @out = D.Build(new DartList<PartPose>(), l1_ =>
                {
                    for (long i = 0; i < AnimalRig.Count(d.Kind); i++)
                    {
                        l1_.Add(new PartPose());
                    }
                });
                foreach (var it2_ in DartList<(double, double, double, double)>.Of(new (double, double, double, double)[]
                {
                    (0.0, 1.0, 0.0, 0.9),
                    (d.WalkSpeed, 0.0, 0.0, -0.5),
                    (d.FleeSpeed, 0.0, 0.5, 1.2),
                }))
                {
                    double speed = it2_.Item1;
                    double sleep = it2_.Item2;
                    double crouch = it2_.Item3;
                    double look = it2_.Item4;
                    AnimalRig.Pose(d, len: d.Length, speed: speed, gait: 0.37, headDown: 0.3, alertness: 0.4, t: 3.3, @out: @out, lookYaw: look, sleep: sleep, crouch: crouch);
                    foreach (var p in @out)
                    {
                        foreach (double v in DartList<double>.Of(new double[] { p.X, p.Y, p.Z, p.Yaw, p.Pitch, p.Roll, p.Sx, p.Sy }))
                        {
                            Comprobar.Expect(double.IsFinite(v), Comprobar.IsTrue, reason: d.Name);
                        }
                        Comprobar.Expect(p.Sy, Comprobar.GreaterThan(0L));
                    }
                }
                (double Pitch, double Roll) tilt = AnimalRig.BodyTilt(d, speed: d.FleeSpeed, gait: 0.2, turnRate: 3.0);
                Comprobar.Expect(tilt.Roll, Comprobar.InInclusiveRange(0.0, 0.35));
            }
        });
        Comprobar.Test("echado, el cuerpo baja; al caminar, las patas no se mueven juntas", () =>
        {
            var d = Animals.Deer;
            var @out = D.Build(new DartList<PartPose>(), l3_ =>
            {
                for (long i = 0; i < AnimalRig.Count(d.Kind); i++)
                {
                    l3_.Add(new PartPose());
                }
            });
            double bodyY(double sleep = 0.0)
            {
                AnimalRig.Pose(d, len: 1.0, speed: 0.0, gait: 0.0, headDown: 0.0, alertness: 0.0, t: 0.0, @out: @out, sleep: sleep);
                return ((PartPose)(object)@out.First).Y;
            }
            Comprobar.Expect(bodyY(sleep: 1.0), Comprobar.LessThan(bodyY() * 0.6));
            AnimalRig.Pose(d, len: 1.0, speed: d.WalkSpeed, gait: 0.1, headDown: 0.0, alertness: 0.0, t: 0.0, @out: @out);
            var legs = D.Build(new DartList<double>(), l4_ =>
            {
                for (long i = 0; i < @out.Length; i++)
                {
                    if (AnimalRig.Parts[d.Kind][i].Role == PartRole.Leg)
                    {
                        l4_.Add(@out[i].Pitch);
                    }
                }
            });
            Comprobar.Expect(legs.ToSet().Length, 4L);
            // paso de 4 tiempos
        });
    }
}
