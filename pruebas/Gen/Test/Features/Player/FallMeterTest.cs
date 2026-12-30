// Traducido de test/features/player/fall_meter_test.dart.
#nullable disable
namespace Worldloom.Test.Features.Player;


/// <summary>Llano en todo el planeta; con [water], todo es agua honda.</summary>
public partial class Plain : FlightWorld
{
    public readonly bool Water;

    public Plain(bool water = false)
    {
        this.Water = water;
    }

    public double SeaRadius
    {
        get => FallMeterTestLib._r;
    }

    public virtual double SurfaceRadius(Vector3 d)
    {
        return FallMeterTestLib._r;
    }

    public virtual double FloorRadius(Vector3 d)
    {
        return Water ? FallMeterTestLib._r - 5L : FallMeterTestLib._r;
    }

    public bool IsWater(Vector3 d)
    {
        return Water;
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

public partial class Ledge : Plain
{
    public double Down = 0.0;

    public override double SurfaceRadius(Vector3 d)
    {
        return FallMeterTestLib._r - Down;
    }

    public override double FloorRadius(Vector3 d)
    {
        return FallMeterTestLib._r - Down;
    }
}
public static partial class FallMeterTestLib
{
    public const double _r = 500.0;

    /// <summary>
    /// Suelta al viajero a [meters] m del suelo y lo deja caer con la física
    /// de verdad a [hz]; devuelve lo que contó [FallMeter] al aterrizar (u).
    /// </summary>
    public static double _drop(double meters, double hz = 60.0, bool water = false)
    {
        var world = new Plain(water: water);
        var physics = new FlightPhysics(world: world, tuning: FlightTuning.Traveler, canFly: false);
        var up = Vector3.Create(0.0, 1.0, 0.0);
        var s = new FlightState(position: up * (FallMeterTestLib._r + FlightTuning.Traveler.GroundOffset + (meters / HealthTuning.MetersPerUnit)), forward: Vector3.Create(1.0, 0.0, 0.0), mode: MotionMode.Falling);
        var meter = new FallMeter();
        double got = 0.0;
        for (double t = 0.0; t < 10L; t += 1L / hz)
        {
            physics.Step(s, FlightInput.None, 1L / hz);
            double d = meter.Step(radius: s.Position.Length, falling: s.IsFalling, landed: s.Impact > 0L, safe: (s.Mode == MotionMode.Diving) || s.InWater);
            s.Impact = 0.0;
            if (d > 0L)
            {
                got = d;
            }
            if (s.IsGrounded || (s.Mode == MotionMode.Diving))
            {
                break;
            }
        }
        return got;
    }

    /// <summary>`loop_criaturas.md` §14.1: el daño sale de la altura caída a pie.</summary>
    public static void MainOf()
    {
        Comprobar.Group("Daño por altura", () =>
        {
            double at(double m)
            {
                return Health.FallDamage(m / HealthTuning.MetersPerUnit);
            }
            Comprobar.Test("hasta 3,5 m no duele (saltos)", () =>
            {
                Comprobar.Expect(at(2.0), 0L);
                // un salto
                Comprobar.Expect(at(3.5), 0L);
            });
            Comprobar.Test("1 % por metro; 100 m matan aun sano", () =>
            {
                Comprobar.Expect(at(10.0), Comprobar.CloseTo(10L, 1e-6));
                Comprobar.Expect(at(50.0), Comprobar.CloseTo(50L, 1e-6));
                Comprobar.Expect(at(100.0), Comprobar.CloseTo(100L, 1e-6));
                Comprobar.Expect(at(300.0), 100L);
                Comprobar.Expect(new Health().Hurt(at(99.0)), Comprobar.IsFalse);
                Comprobar.Expect(new Health().Hurt(at(100.0)), Comprobar.IsTrue);
            });
        });
        Comprobar.Group("FallMeter con la física (paso fijo)", () =>
        {
            Comprobar.Test("mide la altura caída, igual a 60 y a 15 Hz", () =>
            {
                foreach (double m in DartList<double>.Of(new double[] { 10.0, 20.0, 25.0, 35.0 }))
                {
                    foreach (double hz in DartList<double>.Of(new double[] { 60.0, 15.0 }))
                    {
                        double d = FallMeterTestLib._drop(m, hz: hz) * HealthTuning.MetersPerUnit;
                        Comprobar.Expect(d, Comprobar.CloseTo(m, 0.6), reason: $"{D.S(m)} m a {D.S(hz)} Hz");
                    }
                }
            });
            Comprobar.Test("25 m quitan ~25; 100 m, todo", () =>
            {
                Comprobar.Expect(Health.FallDamage(FallMeterTestLib._drop(25.0)), Comprobar.CloseTo(25L, 1L));
                Comprobar.Expect(Health.FallDamage(FallMeterTestLib._drop(100.0)), Comprobar.CloseTo(100L, 1L));
            });
            Comprobar.Test("al agua no cuenta", () => { Comprobar.Expect(FallMeterTestLib._drop(60.0, water: true), 0L); });
            Comprobar.Test("planear o montar a medio caer vuelve a empezar la cuenta", () =>
            {
                var m = new FallMeter();
                double r = 100.0;
                for (long i = 0; i < 30; i++)
                {
                    m.Step(radius: r, falling: true, landed: false);
                    r -= 0.2;
                }
                // Abre las alas a 94 u: planea un rato.
                m.Step(radius: r, falling: false, landed: false, safe: true);
                Comprobar.Expect(m.Top, Comprobar.IsNull);
                // Las cierra a 2 u del suelo y cae.
                r = 92.0;
                for (long i = 0; i < 10; i++)
                {
                    m.Step(radius: r, falling: true, landed: false);
                    r -= 0.2;
                }
                Comprobar.Expect(m.Step(radius: 90.0, falling: false, landed: true), Comprobar.CloseTo(2L, 1e-9));
            });
            // Con el salto de verdad: antes la prueba usaba uno inventado de 2 m
            // y no vio que el del juego sube 6 (2026-12-28).
            Comprobar.Test("un salto de verdad no duele, a cualquier rapidez de cuadro", () =>
            {
                foreach (double hz in DartList<double>.Of(new double[] { 30.0, 60.0, 120.0 }))
                {
                    (double Drop, double Rise) j = FallMeterTestLib._jump(hz: hz);
                    Comprobar.Expect(j.Rise * HealthTuning.MetersPerUnit, Comprobar.GreaterThan(3.5), reason: "si el salto fuera chico, esto no prueba nada");
                    Comprobar.Expect(Health.FallDamage(j.Drop), 0L);
                }
            });
            Comprobar.Test("saltar desde un acantilado duele lo que mide, no el salto", () =>
            {
                (double Drop, double Rise) j = FallMeterTestLib._jump(cliff: 30L / HealthTuning.MetersPerUnit);
                Comprobar.Expect(Health.FallDamage(j.Drop), Comprobar.CloseTo(30L, 1.5));
            });
            Comprobar.Test("una subida ajena al salto sí cuenta desde lo más alto", () =>
            {
                var m = new FallMeter();
                foreach (double h in DartList<double>.Of(new double[] { 0.0, 3.0, 6.0 }))
                {
                    m.Step(radius: 100L + h, falling: true, landed: false, jumped: true);
                }
                Comprobar.Expect(m.Step(radius: 100.0, falling: false, landed: true), Comprobar.CloseTo(6L - FallMeter.JumpMost, 1e-9));
            });
        });
    }

    /// <summary>
    /// Salta con la física del juego en el llano; [cliff]: el suelo se va
    /// esas u hacia abajo al despegar. Lo que contó y lo que subió (u).
    /// </summary>
    public static (double Drop, double Rise) _jump(double hz = 120.0, double cliff = 0.0)
    {
        var world = new Ledge();
        var physics = new FlightPhysics(world: world, tuning: FlightTuning.Traveler, canFly: false);
        var s = new FlightState(position: Vector3.Create(0.0, FallMeterTestLib._r + FlightTuning.Traveler.GroundOffset, 0.0), forward: Vector3.Create(1.0, 0.0, 0.0), mode: MotionMode.Grounded);
        var meter = new FallMeter();
        double from = s.Position.Length;
        double drop = 0.0;
        double high = from;
        for (long i = 0; i < 10L * hz; i++)
        {
            physics.Step(s, new FlightInput(action: i > 2 && i < 6), 1L / hz);
            if (s.IsFalling)
            {
                world.Down = cliff;
            }
            high = (high > s.Position.Length) ? high : s.Position.Length;
            double d = meter.Step(radius: s.Position.Length, falling: s.IsFalling, landed: s.Impact > 0L, jumped: s.Hop);
            if (d > 0L)
            {
                drop = d;
            }
            if (s.Impact > 0L)
            {
                break;
            }
            s.Impact = 0.0;
        }
        return (Drop: drop, Rise: high - from);
    }
}
