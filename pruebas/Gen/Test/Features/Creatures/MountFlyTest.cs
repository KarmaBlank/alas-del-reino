// Traducido de test/features/creatures/mount_fly_test.dart.
#nullable disable
namespace Worldloom.Test.Features.Creatures;


/// <summary>Un llano seco y enorme.</summary>
public partial class MountFlyTestFlat : FlightWorld
{
    public const double R = 20000.0;

    public double SeaRadius
    {
        get => R - 5L;
    }

    public double SurfaceRadius(Vector3 d)
    {
        return R;
    }

    public double FloorRadius(Vector3 d)
    {
        return R;
    }

    public bool IsWater(Vector3 d)
    {
        return false;
    }

    public double Updraft(Vector3 p)
    {
        return 0.0;
    }

    public Vector3 ObstaclePush(Vector3 p, double r)
    {
        return null;
    }
}
public static partial class MountFlyTestLib
{
    public const double _dt = 0.008333333333333333;

    /// <summary>La física del jinete montado en [g], como en el juego (`Ride`).</summary>
    public static FlightPhysics Mounted(CreatureGenome g)
    {
        var wings = MountTuning.Abilities(g);
        return new FlightPhysics(world: new MountFlyTestFlat(), tuning: MountTuning.ForGenome(g), abilities: wings ?? BirdLib.WalkerAbilities, canFly: wings is not null);
    }

    public static double Altitude(FlightPhysics p, FlightState s)
    {
        return s.Position.Length - MountFlyTestFlat.R - p.Tuning.GroundOffset;
    }

    public static FlightState OnGround(FlightPhysics p, double speed)
    {
        return new FlightState(position: Vector3.Create(0.0, MountFlyTestFlat.R + p.Tuning.GroundOffset, 0.0), forward: Vector3.Create(1.0, 0.0, 0.0), speed: speed);
    }

    /// <summary>
    /// Espacio cada vez que rinde, [flaps] veces, yendo a [speed]; después,
    /// nariz derecha y sin teclas. Lo más alto que llegó y si sigue volando a
    /// los 6 s.
    /// </summary>
    public static (double, bool) TakeOff(CreatureGenome g, long flaps, double speed)
    {
        var p = MountFlyTestLib.Mounted(g);
        var s = MountFlyTestLib.OnGround(p, speed);
        long done = 0;
        double top = 0.0;
        double last = 0.0;
        for (long i = 0; i < 120L * 6L; i++)
        {
            bool press = done < flaps && (D.Mod(i, 4)) < 2;
            p.Step(s, new FlightInput(action: press), MountFlyTestLib._dt);
            if (s.FlapPower > last + 0.5)
            {
                done++;
            }
            last = s.FlapPower;
            top = System.Math.Max(top, MountFlyTestLib.Altitude(p, s));
        }
        return (top, !s.IsGrounded);
    }

    public static void MainOf()
    {
        // `criaturas.md` §20.3: las que vuelan con jinete, de varios planetas.
        DartList<SpeciesDef> flyers = new DartList<SpeciesDef>();
        foreach (long seed in DartList<long>.Unmodifiable(new long[] { 1000L, 8919L, 16838L }))
        {
            var c = PlanetCodex.Generate(seed);
            flyers.AddAll(D.Build(new DartList<SpeciesDef>(), l1_ =>
            {
                l1_.AddAll(c.Species);
                l1_.AddAll(c.Legends.Map((System.Func<Legend, SpeciesDef>)((Legend l) => l.Species)));
            }).Where(MountTuning.Flies));
        }
        Comprobar.Test("toda la de tierra con alas, membrana o vela vuela (§20.11)", () => { Comprobar.Expect(flyers.Length, Comprobar.GreaterThan(30L)); });
        foreach (var sp in flyers)
        {
            var g = CreatureGenome.Create(sp, 7L);
            bool heavy = MountTuning.HeavyFlyer(g);
            var p = MountFlyTestLib.Mounted(g);
            Comprobar.Test($"{sp.Name} (#{sp.Number}): al galope despega con 2 aletazos", () =>
            {
                var (top, flying) = MountFlyTestLib.TakeOff(g, flaps: 3L, speed: p.Tuning.RunSpeed);
                Comprobar.Expect(flying, Comprobar.IsTrue, reason: $"alto {D.ToStringAsFixed(top, 1L)}");
                Comprobar.Expect(top, Comprobar.GreaterThan(3L));
            });
            FlightState aloft(double height) => new(position: Vector3.Create(0.0, MountFlyTestFlat.R + p.Tuning.GroundOffset + height, 0.0), forward: Vector3.Create(1.0, 0.0, 0.0), mode: MotionMode.Airborne, speed: p.Tuning.CruiseSpeed);
            void run(FlightState s, double seconds, FlightInput input)
            {
                for (long i = 0; i < 120L * seconds; i++) p.Step(s, input, MountFlyTestLib._dt);
            }
            Comprobar.Test($"{sp.Name}: parada, con Espacio apretado despega", () =>
            {
                var s = MountFlyTestLib.OnGround(p, 0.0);
                run(s, 3, new FlightInput(action: true));
                Comprobar.Expect(MountFlyTestLib.Altitude(p, s), Comprobar.GreaterThan(3L));
            });
            Comprobar.Test($"{sp.Name}: sin teclas se mantiene; W sube sola; S y C bajan", () =>
            {
                var still = aloft(40); run(still, 20, new FlightInput());
                Comprobar.Expect(MountFlyTestLib.Altitude(p, still), Comprobar.CloseTo(40L, 0.5));
                var up = aloft(40); run(up, 20, new FlightInput(pitch: 1.0));
                Comprobar.Expect(MountFlyTestLib.Altitude(p, up), Comprobar.GreaterThan(65L));
                var down = aloft(40); run(down, 3, new FlightInput(pitch: -1.0));
                Comprobar.Expect(MountFlyTestLib.Altitude(p, down), Comprobar.LessThan(33L));
                var sink = aloft(40); run(sink, 4, new FlightInput(descend: true));
                Comprobar.Expect(MountFlyTestLib.Altitude(p, sink), Comprobar.LessThan(33L));
            });
            Comprobar.Test($"{sp.Name}: mirando abajo pica a plomo y al enderezar conserva rapidez", () =>
            {
                var s = aloft(200); run(s, 3, new FlightInput(dive: 1.45));
                Comprobar.Expect(-s.PitchAngle, Comprobar.GreaterThan(1.4));
                var steep = -s.Climb / s.Velocity.Length;
                Comprobar.Expect(steep, Comprobar.GreaterThan(0.95));
                Comprobar.Expect(s.Speed, Comprobar.GreaterThan(p.Tuning.MaxSpeed));
                Comprobar.Expect(s.Speed, Comprobar.LessThanOrEqualTo(FlightPhysics.DiveSpeed + 1e-6));
                var fast = s.Speed;
                p.Step(s, new FlightInput(), MountFlyTestLib._dt);
                Comprobar.Expect(fast - s.Speed, Comprobar.LessThan(0.1));
            });
            Comprobar.Test(($"{sp.Name}: sin techo, pasa los picos más altos (> 220 u) y " + $"vuelve al crucero {D.S(heavy ? (double)(5.5) : (double)(6L))}"), () =>
            {
                // §20.3 (el dueño, 2026-12-23): sube tan alto como el ave. Los picos
                // llegan a 200 u (`PlanetConfig.maxElevation`). Prueba traída de
                // heavy_flyer_test (61528a68).
                Comprobar.Expect(p.Abilities.Ceiling, BirdLib.BirdAbilities.Ceiling);
                var s = MountFlyTestLib.OnGround(p, p.Tuning.RunSpeed);
                double top = 0.0;
                for (long i = 0; i < 120L * 240L && top < 220L; i++)
                {
                    p.Step(s, new FlightInput(action: (D.Mod(i, 60)) < 2, pitch: 0.6, boost: true), MountFlyTestLib._dt);
                    top = System.Math.Max(top, MountFlyTestLib.Altitude(p, s));
                }
                Comprobar.Expect(top, Comprobar.GreaterThan(220L), reason: sp.Name);
                // Sin teclas, vuelve a su crucero.
                for (long i = 0; i < 120L * 40L; i++)
                {
                    p.Step(s, new FlightInput(), MountFlyTestLib._dt);
                }
                Comprobar.Expect(s.Speed, Comprobar.CloseTo(p.Tuning.CruiseSpeed, 0.6));
            });
            Comprobar.Test($"{sp.Name}: el tope con Shift, más lento que el ave", () =>
            {
                var s = new FlightState(position: Vector3.Create(0.0, MountFlyTestFlat.R + 30L, 0.0), forward: Vector3.Create(1.0, 0.0, 0.0), mode: MotionMode.Airborne, speed: p.Tuning.CruiseSpeed);
                for (long i = 0; i < 120L * 30L; i++)
                {
                    p.Step(s, new FlightInput(action: (D.Mod(i, 60)) < 2, boost: true), MountFlyTestLib._dt);
                }
                double top = p.Tuning.MaxSpeed;
                Comprobar.Expect(s.Speed, Comprobar.LessThanOrEqualTo(top + 1e-6));
                Comprobar.Expect(s.Speed, Comprobar.GreaterThan(top * 0.7 - 0.5));
            });
            Comprobar.Test($"{sp.Name}: aterriza sin daño y sigue corriendo", () =>
            {
                var s = MountFlyTestLib.OnGround(p, p.Tuning.RunSpeed);
                for (long i = 0; i < 120L * 5L; i++)
                {
                    p.Step(s, new FlightInput(action: (D.Mod(i, 60)) < 2, pitch: 0.3), MountFlyTestLib._dt);
                }
                for (long i = 0; i < 120L * 60L && (!s.IsGrounded); i++)
                {
                    p.Step(s, new FlightInput(pitch: -0.6), MountFlyTestLib._dt);
                }
                Comprobar.Expect(s.IsGrounded, Comprobar.IsTrue);
                Comprobar.Expect(s.Speed, Comprobar.LessThanOrEqualTo(p.Tuning.RunSpeed + 1e-6));
            });
        }
        Comprobar.Test("las que no vuelan no despegan", () =>
        {
            var c = PlanetCodex.Generate(1000L);
            var land = c.Species.FirstWhere((SpeciesDef s) => (s.Mount == MountKind.Land) && (s.AirStyle == AirStyle.None));
            Comprobar.Expect(MountTuning.Abilities(CreatureGenome.Create(land, 1L)), Comprobar.IsNull);
        });
    }
}
