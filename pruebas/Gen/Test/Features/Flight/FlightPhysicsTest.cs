// Traducido de test/features/flight/flight_physics_test.dart.
#nullable disable
namespace Worldloom.Test.Features.Flight;


/// <summary>
/// Mundo de prueba: suelo liso a [ground] sobre el mar, con una meseta
/// opcional en el polo norte y corrientes opcionales.
/// </summary>
public partial class FakeWorld : FlightWorld
{
    public readonly double Ground;
    public readonly double? Plateau;
    public readonly ThermalField Thermals;
    /// <summary>Un poste (opcional) que sale del suelo en [post], para probar choques.</summary>
    public Vector3 Post;

    public FakeWorld(double ground = 1.0, double? plateau = default, ThermalField thermals = null)
    {
        this.Ground = ground;
        this.Plateau = plateau;
        this.Thermals = thermals;
    }

    public double SeaRadius
    {
        get => FlightPhysicsTestLib.RadiusOf;
    }

    public double _ground(Vector3 d)
    {
        return ((Plateau is not null) && d.Y > 0.999) ? Plateau.Value : Ground;
    }

    public virtual double SurfaceRadius(Vector3 d)
    {
        return FlightPhysicsTestLib.RadiusOf + System.Math.Max(_ground(d), (double)0L);
    }

    public virtual double FloorRadius(Vector3 d)
    {
        return FlightPhysicsTestLib.RadiusOf + _ground(d);
    }

    public virtual bool IsWater(Vector3 d)
    {
        return _ground(d) <= 0L;
    }

    public double Updraft(Vector3 p)
    {
        return (Thermals is { } t1_ ? t1_.Lift(p) : default(double?)) ?? 0.0;
    }

    public virtual Vector3 ObstaclePush(Vector3 p, double r)
    {
        var c = Post;
        if (c is null)
        {
            return null;
        }
        var up = c.Normalized();
        var d = p - c;
        var lateral = d - (up * d.Dot(up));
        double len = lateral.Length;
        if (len >= 0.5 + r || d.Dot(up) > 20L)
        {
            return null;
        }
        return lateral.Normalized() * (0.5 + r - len);
    }
}
public static partial class FlightPhysicsTestLib
{
    public const double RadiusOf = 100.0;

    public static FlightState Airborne(double altitude = 8.0, long charges = 0)
    {
        return new FlightState(position: Vector3.Create(0.0, FlightPhysicsTestLib.RadiusOf + altitude, 0.0), forward: Vector3.Create(0.0, 0.0, 1.0), mode: MotionMode.Airborne, speed: 4.5, charges: (double)charges);
    }

    public static FlightState Standing(double altitude = 1.12)
    {
        return new FlightState(position: Vector3.Create(0.0, FlightPhysicsTestLib.RadiusOf + altitude, 0.0), forward: Vector3.Create(0.0, 0.0, 1.0));
    }

    public static void Run(FlightPhysics p, FlightState s, FlightInput input, double seconds)
    {
        for (double t = 0.0; t < seconds; t += (double)1L / 60L)
        {
            p.Step(s, input, (double)1L / 60L);
        }
    }

    public static void Tap(FlightPhysics p, FlightState s)
    {
        p.Step(s, new FlightInput(action: true), (double)1L / 60L);
        p.Step(s, FlightInput.None, (double)1L / 60L);
    }

    public static double Alt(FlightState s)
    {
        return s.Position.Length - FlightPhysicsTestLib.RadiusOf;
    }

    public static void MainOf()
    {
        Comprobar.Group("en el suelo", () =>
        {
            Comprobar.Test("caminar avanza y se queda pegado al suelo", () =>
            {
                var p = new FlightPhysics(world: new FakeWorld());
                var s = FlightPhysicsTestLib.Standing();
                FlightPhysicsTestLib.Run(p, s, new FlightInput(pitch: 1.0), 2.0);
                Comprobar.Expect(s.IsGrounded, Comprobar.IsTrue);
                Comprobar.Expect(s.Position.Z, Comprobar.GreaterThan(3L));
                Comprobar.Expect(FlightPhysicsTestLib.Alt(s), Comprobar.CloseTo(1L + new FlightTuning().GroundOffset, 1e-4));
            });
            Comprobar.Test("correr es más rápido que caminar", () =>
            {
                var p = new FlightPhysics(world: new FakeWorld());
                var walk = FlightPhysicsTestLib.Standing();
                var runner = FlightPhysicsTestLib.Standing();
                FlightPhysicsTestLib.Run(p, walk, new FlightInput(pitch: 1.0), 2.0);
                FlightPhysicsTestLib.Run(p, runner, new FlightInput(pitch: 1.0, boost: true), 2.0);
                Comprobar.Expect(runner.Position.Z, Comprobar.GreaterThan(walk.Position.Z * 1.5));
            });
            Comprobar.Test("en el suelo se recargan los aleteos", () =>
            {
                var p = new FlightPhysics(world: new FakeWorld());
                var s = FlightPhysicsTestLib.Standing();
                FlightPhysicsTestLib.Run(p, s, FlightInput.None, 2.0);
                Comprobar.Expect(s.Charges, p.Abilities.FlapCharges);
            });
            Comprobar.Test("saltar despega, y al bajar aterriza solo", () =>
            {
                var p = new FlightPhysics(world: new FakeWorld());
                var s = FlightPhysicsTestLib.Standing();
                FlightPhysicsTestLib.Tap(p, s);
                Comprobar.Expect(s.IsGrounded, Comprobar.IsFalse);
                FlightPhysicsTestLib.Run(p, s, FlightInput.None, 0.3);
                Comprobar.Expect(FlightPhysicsTestLib.Alt(s), Comprobar.GreaterThan(1.5));
                FlightPhysicsTestLib.Run(p, s, FlightInput.None, 15.0);
                Comprobar.Expect(s.IsGrounded, Comprobar.IsTrue);
            });
            Comprobar.Test("caminar fuera de un risco te pone a planear", () =>
            {
                // Meseta de 6 en el polo; alrededor el suelo está a 1.
                var p = new FlightPhysics(world: new FakeWorld(plateau: 6.0));
                var s = FlightPhysicsTestLib.Standing(altitude: 6.12);
                FlightPhysicsTestLib.Run(p, s, new FlightInput(pitch: 1.0, boost: true), 2.5);
                Comprobar.Expect(s.IsGrounded, Comprobar.IsFalse);
                Comprobar.Expect(FlightPhysicsTestLib.Alt(s), Comprobar.GreaterThan(2L));
                // sigue en el aire, planeando
            });
        });
        Comprobar.Group("rocas y árboles", () =>
        {
            double gap(FlightState s, Vector3 post)
            {
                var up = post.Normalized();
                var d = s.Position - post;
                return (d - (up * d.Dot(up))).Length;
            }
            Comprobar.Test("caminando no se atraviesa un tronco: se rodea", () =>
            {
                var post = Vector3.Create(0.1, FlightPhysicsTestLib.RadiusOf + 1L, 3.0);
                var p = new FlightPhysics(world: D.Also(new FakeWorld(), o2_ => { o2_.Post = post; }));
                var s = FlightPhysicsTestLib.Standing();
                for (double t = 0.0; t < 4L; t += (double)1L / 60L)
                {
                    p.Step(s, new FlightInput(pitch: 1.0), (double)1L / 60L);
                    Comprobar.Expect(gap(s, post), Comprobar.GreaterThan(0.6));
                }
                // Lo pasó por el costado.
                Comprobar.Expect(s.Position.Z, Comprobar.GreaterThan(4L));
            });
            Comprobar.Test("volando tampoco, y el golpe frena", () =>
            {
                var post = Vector3.Create(0.05, FlightPhysicsTestLib.RadiusOf + 8L, 4.0);
                var world = new FakeWorld();
                world.Post = post;
                var p = new FlightPhysics(world: world);
                var s = FlightPhysicsTestLib.Airborne();
                bool hit = false;
                for (double t = 0.0; t < 2L; t += (double)1L / 60L)
                {
                    p.Step(s, FlightInput.None, (double)1L / 60L);
                    Comprobar.Expect(gap(s, post), Comprobar.GreaterThan(0.6));
                    if (world.ObstaclePush(s.Position, 0.2) is not null)
                    {
                        hit = true;
                    }
                }
                Comprobar.Expect(hit, Comprobar.IsTrue);
            });
        });
        Comprobar.Group("en el aire", () =>
        {
            Comprobar.Test("picar acelera mucho y la rapidez se conserva al nivelar", () =>
            {
                var p = new FlightPhysics(world: new FakeWorld(ground: -400.0));
                var s = FlightPhysicsTestLib.Airborne(altitude: 300.0);
                s.Speed = 4.5;
                FlightPhysicsTestLib.Run(p, s, new FlightInput(pitch: -1.0), 3.0);
                Comprobar.Expect(s.Speed, Comprobar.GreaterThan(16L), reason: "picada");
                double fast = s.Speed;
                FlightPhysicsTestLib.Run(p, s, FlightInput.None, 2.0);
                // Planeando recto sigue yendo rápido (no vuelve de golpe a crucero).
                Comprobar.Expect(s.Speed, Comprobar.GreaterThan(fast * 0.55));
                Comprobar.Expect(s.Speed, Comprobar.GreaterThan(p.Tuning.CruiseSpeed + 4L));
            });
            Comprobar.Test("la rapidez de una picada se cambia por altura", () =>
            {
                var p = new FlightPhysics(world: new FakeWorld(ground: -400.0));
                var slow = FlightPhysicsTestLib.Airborne(altitude: 200.0);
                slow.Speed = 4.5;
                var fast = FlightPhysicsTestLib.Airborne(altitude: 200.0);
                fast.Speed = 20.0;
                FlightPhysicsTestLib.Run(p, slow, new FlightInput(pitch: 1.0), 2.0);
                FlightPhysicsTestLib.Run(p, fast, new FlightInput(pitch: 1.0), 2.0);
                Comprobar.Expect(FlightPhysicsTestLib.Alt(fast) - FlightPhysicsTestLib.Alt(slow), Comprobar.GreaterThan(8L));
            });
            Comprobar.Test("el aleteo es suave: la subida crece sin tirones", () =>
            {
                var p = new FlightPhysics(world: new FakeWorld(ground: 0.0));
                var s = FlightPhysicsTestLib.Airborne(charges: 1L);
                FlightPhysicsTestLib.Run(p, s, FlightInput.None, 1.0);
                // planeo estable
                double start = FlightPhysicsTestLib.Alt(s);
                double prev = s.Climb;
                p.Step(s, new FlightInput(action: true), (double)1L / 60L);
                double maxJump = System.Math.Abs((s.Climb - prev));
                double top = FlightPhysicsTestLib.Alt(s);
                for (long i = 0; i < 90; i++)
                {
                    prev = s.Climb;
                    p.Step(s, FlightInput.None, (double)1L / 60L);
                    maxJump = System.Math.Max(maxJump, System.Math.Abs((s.Climb - prev)));
                    top = System.Math.Max(top, FlightPhysicsTestLib.Alt(s));
                }
                // Sube de verdad...
                Comprobar.Expect(top - start, Comprobar.GreaterThan(0.4));
                // ...pero ningún cuadro cambia la velocidad vertical de golpe.
                Comprobar.Expect(maxJump, Comprobar.LessThan(0.15));
            });
            Comprobar.Test("planear avanza mucho más de lo que baja", () =>
            {
                var p = new FlightPhysics(world: new FakeWorld(ground: 0.0));
                var s = FlightPhysicsTestLib.Airborne(altitude: 10.0);
                FlightPhysicsTestLib.Run(p, s, FlightInput.None, 3.0);
                double dropped = 10L - FlightPhysicsTestLib.Alt(s);
                Comprobar.Expect(dropped, Comprobar.GreaterThan(0L));
                Comprobar.Expect(s.Position.Z / dropped, Comprobar.GreaterThan(5L));
                // fineza de planeo
            });
            Comprobar.Test("mejor nivel = planeo más largo", () =>
            {
                var p1 = new FlightPhysics(world: new FakeWorld(ground: 0.0));
                var p5 = new FlightPhysics(world: new FakeWorld(ground: 0.0), abilities: FlightAbilities.ForLevel(5L));
                var a = FlightPhysicsTestLib.Airborne(altitude: 10.0);
                var b = FlightPhysicsTestLib.Airborne(altitude: 10.0);
                FlightPhysicsTestLib.Run(p1, a, FlightInput.None, 4.0);
                FlightPhysicsTestLib.Run(p5, b, FlightInput.None, 4.0);
                Comprobar.Expect(FlightPhysicsTestLib.Alt(b), Comprobar.GreaterThan(FlightPhysicsTestLib.Alt(a)));
            });
            Comprobar.Test("cada aleteo gasta una carga; sin cargas no hay impulso", () =>
            {
                var p = new FlightPhysics(world: new FakeWorld(ground: 0.0));
                var s = FlightPhysicsTestLib.Airborne(charges: 1L);
                FlightPhysicsTestLib.Tap(p, s);
                Comprobar.Expect(s.Charges, Comprobar.LessThan(1L));
                FlightPhysicsTestLib.Run(p, s, FlightInput.None, 0.3);
                double lift = s.Lift;
                Comprobar.Expect(lift, Comprobar.GreaterThan(1L));
                FlightPhysicsTestLib.Run(p, s, FlightInput.None, 2.0);
                FlightPhysicsTestLib.Tap(p, s);
                FlightPhysicsTestLib.Run(p, s, FlightInput.None, 0.3);
                Comprobar.Expect(s.Lift, Comprobar.LessThan(lift / 2L));
            });
            Comprobar.Test("mantener presionado no da impulsos infinitos", () =>
            {
                var p = new FlightPhysics(world: new FakeWorld(ground: 0.0), abilities: FlightAbilities.ForLevel(5L));
                var s = FlightPhysicsTestLib.Airborne(charges: 10L);
                FlightPhysicsTestLib.Run(p, s, new FlightInput(action: true), 1.0);
                Comprobar.Expect(s.Charges, Comprobar.GreaterThan(8.5));
            });
            Comprobar.Test("el techo es suave: no se puede pasar, pero no castiga", () =>
            {
                var p = new FlightPhysics(world: new FakeWorld(ground: 0.0));
                var s = FlightPhysicsTestLib.Airborne(altitude: 13.0, charges: 2L);
                FlightPhysicsTestLib.Tap(p, s);
                // Cerca del techo el aleteo rinde poco.
                Comprobar.Expect(s.FlapPower, Comprobar.LessThan(p.Abilities.FlapLift * 0.5));
                var s2 = FlightPhysicsTestLib.Airborne(altitude: 14.5);
                FlightPhysicsTestLib.Run(p, s2, FlightInput.None, 1.0);
                Comprobar.Expect(FlightPhysicsTestLib.Alt(s2), Comprobar.LessThan(14.5));
            });
            Comprobar.Test("las corrientes ascendentes elevan y recargan", () =>
            {
                var column = new Thermal(direction: Vector3.Create(0.0, 1.0, 0.0), radius: 50.0, strength: 4.0, baseRadius: FlightPhysicsTestLib.RadiusOf, height: 40.0);
                var p = new FlightPhysics(world: new FakeWorld(ground: 0.0, thermals: new ThermalField(DartList<Thermal>.Of(new Thermal[] { column }))));
                var s = FlightPhysicsTestLib.Airborne(altitude: 5.0);
                FlightPhysicsTestLib.Run(p, s, FlightInput.None, 2.0);
                Comprobar.Expect(FlightPhysicsTestLib.Alt(s), Comprobar.GreaterThan(7L));
                Comprobar.Expect(s.Charges, Comprobar.GreaterThan(1L));
            });
            Comprobar.Test("nunca atraviesa el suelo, aunque pique", () =>
            {
                var p = new FlightPhysics(world: new FakeWorld());
                var s = FlightPhysicsTestLib.Airborne(altitude: 3.0);
                FlightPhysicsTestLib.Run(p, s, new FlightInput(pitch: -1.0), 5.0);
                Comprobar.Expect(FlightPhysicsTestLib.Alt(s), Comprobar.GreaterThanOrEqualTo(1L));
                Comprobar.Expect(s.IsGrounded, Comprobar.IsTrue);
            });
            Comprobar.Test("girar a la derecha se mueve hacia la derecha", () =>
            {
                var p = new FlightPhysics(world: new FakeWorld(ground: 0.0));
                var s = FlightPhysicsTestLib.Airborne();
                var right = s.Right;
                FlightPhysicsTestLib.Run(p, s, new FlightInput(turn: 1.0), 1.0);
                Comprobar.Expect(s.Position.Dot(right), Comprobar.GreaterThan(0.5));
            });
            Comprobar.Test("adelante sigue unitario y tangente tras volar lejos", () =>
            {
                var p = new FlightPhysics(world: new FakeWorld(ground: 0.0), abilities: FlightAbilities.ForLevel(5L));
                var s = FlightPhysicsTestLib.Airborne(altitude: 20.0);
                FlightPhysicsTestLib.Run(p, s, new FlightInput(boost: true), 30.0);
                Comprobar.Expect(s.Forward.Length, Comprobar.CloseTo(1L, 1e-6));
                Comprobar.Expect(s.Forward.Dot(s.Up), Comprobar.CloseTo(0L, 1e-6));
            });
        });
        Comprobar.Test("ThermalField.generate pone corrientes sobre tierra", () =>
        {
            var @field = ThermalField.Generate(seed: 1L, elevationAt: (Vector3 d) => d.Y, surfaceRadius: (Vector3 _1) => FlightPhysicsTestLib.RadiusOf, count: 20L);
            Comprobar.Expect(@field.Thermals, Comprobar.HasLength(20L));
            Comprobar.Expect(@field.Thermals.Every((Thermal t) => t.Direction.Y >= 0.05), Comprobar.IsTrue);
        });
        Comprobar.Group("en el agua", () =>
        {
            // Mar de 8 de profundidad.
            FlightPhysics sea()
            {
                return new FlightPhysics(world: new FakeWorld(ground: -8.0));
            }
            Comprobar.Test("planear suave sobre el agua: quedas nadando en la superficie", () =>
            {
                var p = sea();
                var s = FlightPhysicsTestLib.Airborne(altitude: 1.0);
                FlightPhysicsTestLib.Run(p, s, FlightInput.None, 4.0);
                Comprobar.Expect(s.IsGrounded, Comprobar.IsTrue);
                Comprobar.Expect(s.InWater, Comprobar.IsTrue);
            });
            Comprobar.Test("picar con velocidad: te zambulles y bajas", () =>
            {
                var p = sea();
                var s = FlightPhysicsTestLib.Airborne(altitude: 4.0);
                s.Speed = 8.0;
                FlightPhysicsTestLib.Run(p, s, new FlightInput(pitch: -1.0), 1.8);
                Comprobar.Expect(s.IsDiving, Comprobar.IsTrue);
                Comprobar.Expect(FlightPhysicsTestLib.Alt(s), Comprobar.LessThan(0L));
            });
            Comprobar.Test("bajo el agua no atraviesas el fondo", () =>
            {
                var p = sea();
                var s = FlightPhysicsTestLib.Airborne(altitude: 4.0);
                s.Speed = 10.0;
                FlightPhysicsTestLib.Run(p, s, new FlightInput(pitch: -1.0), 6.0);
                Comprobar.Expect(FlightPhysicsTestLib.Alt(s), Comprobar.GreaterThan(-8L));
            });
            Comprobar.Test("salir rápido del agua te lanza al aire con impulso", () =>
            {
                var p = sea();
                var s = FlightPhysicsTestLib.Airborne(altitude: 4.0);
                s.Speed = 8.0;
                FlightPhysicsTestLib.Run(p, s, new FlightInput(pitch: -1.0), 1.8);
                Comprobar.Expect(s.IsDiving, Comprobar.IsTrue);
                // Brazadas y apuntar hacia arriba.
                for (long i = 0; i < 4; i++)
                {
                    FlightPhysicsTestLib.Tap(p, s);
                    FlightPhysicsTestLib.Run(p, s, new FlightInput(pitch: 1.0), 0.25);
                }
                double top = FlightPhysicsTestLib.Alt(s);
                for (long i = 0; i < 240 && (!s.IsGrounded); i++)
                {
                    p.Step(s, new FlightInput(pitch: 1.0), (double)1L / 60L);
                    top = System.Math.Max(top, FlightPhysicsTestLib.Alt(s));
                }
                Comprobar.Expect(top, Comprobar.GreaterThan(1.5));
            });
        });
    }
}
