// Traducido de test/features/creatures/mount_glide_test.dart.
#nullable disable
namespace Worldloom.Test.Features.Creatures;


/// <summary>
/// Un llano seco y enorme, con una corriente térmica opcional en
/// x = [thermalAt] con la forma de `ThermalField.lift`: radio 5, empuje
/// 3,5 en el eje, 50 u de alto y se apaga arriba.
/// </summary>
public partial class MountGlideTestFlat : FlightWorld
{
    public const double R = 20000.0;
    public const double Radius = 5.0;
    public const double Strength = 3.5;
    public const double ThermalTop = 50.0;
    public readonly double? ThermalAt;
    public readonly double ThermalZ;

    public MountGlideTestFlat(double? thermalAt = default, double thermalZ = 0.0)
    {
        this.ThermalAt = thermalAt;
        this.ThermalZ = thermalZ;
    }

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
        double? x = ThermalAt;
        if (x is null)
        {
            return 0.0;
        }
        double h = Vector3.Create(p.X - x.Value, 0.0, p.Z - ThermalZ).Length;
        if (h >= Radius)
        {
            return 0.0;
        }
        double alt = p.Length - R;
        if (alt < (-1L) || alt > ThermalTop)
        {
            return 0.0;
        }
        double across = 1L - (h / Radius);
        double smooth(double e0, double e1, double v)
        {
            double t = D.Clamp((double)((v - e0) / (e1 - e0)), 0.0, 1.0);
            return t * t * (3L - 2L * t);
        }
        double top = 1L - smooth(ThermalTop * 0.7, ThermalTop, alt);
        return Strength * across * across * (3L - 2L * across) * top;
    }

    public Vector3 ObstaclePush(Vector3 p, double r)
    {
        return null;
    }
}
public static partial class MountGlideTestLib
{
    public const double _dt = 0.008333333333333333;

    public static FlightPhysics Mounted(CreatureGenome g, FlightWorld w)
    {
        return new FlightPhysics(world: w, tuning: MountTuning.ForGenome(g), abilities: BirdLib.WalkerAbilities, canFly: false);
    }

    public static double Altitude(FlightPhysics p, FlightState s)
    {
        return s.Position.Length - MountGlideTestFlat.R - p.Tuning.GroundOffset;
    }

    /// <summary>Cayendo desde [height] u sobre el llano, corriendo a 8 u/s.</summary>
    public static FlightState Dropped(FlightPhysics p, double height)
    {
        return new FlightState(position: Vector3.Create(0.0, MountGlideTestFlat.R + p.Tuning.GroundOffset + height, 0.0), forward: Vector3.Create(1.0, 0.0, 0.0), mode: MotionMode.Falling, speed: 8.0);
    }

    public static void MainOf()
    {
        // `criaturas.md` §20.4: las que planean, de varios planetas.
        DartList<SpeciesDef> gliders = new DartList<SpeciesDef>();
        foreach (long seed in DartList<long>.Unmodifiable(new long[] { 1000L, 8919L }))
        {
            var c = PlanetCodex.Generate(seed);
            gliders.AddAll(D.Build(new DartList<SpeciesDef>(), l1_ =>
            {
                l1_.AddAll(c.Species);
                l1_.AddAll(c.Legends.Map((System.Func<Legend, SpeciesDef>)((Legend l) => l.Species)));
            }).Where((SpeciesDef s) => s.AirStyle == AirStyle.Glide));
        }
        Comprobar.Test("hay planeadoras", () => { Comprobar.Expect(gliders.Length, Comprobar.GreaterThan(10L)); });
        foreach (var sp in gliders)
        {
            var g = CreatureGenome.Create(sp, 5L);
            Comprobar.Test($"{sp.Name} ({sp.GlidePart.EnumName}): no despega del llano", () =>
            {
                var p = MountGlideTestLib.Mounted(g, new MountGlideTestFlat());
                var s = new FlightState(position: Vector3.Create(0.0, MountGlideTestFlat.R + p.Tuning.GroundOffset, 0.0), forward: Vector3.Create(1.0, 0.0, 0.0), speed: p.Tuning.RunSpeed);
                double top = 0.0;
                for (long i = 0; i < 120L * 10L; i++)
                {
                    p.Step(s, new FlightInput(action: (D.Mod(i, 30)) < 3, boost: true), MountGlideTestLib._dt);
                    top = System.Math.Max(top, MountGlideTestLib.Altitude(p, s));
                }
                for (long i = 0; i < 120L * 3L; i++)
                {
                    p.Step(s, new FlightInput(), MountGlideTestLib._dt);
                }
                Comprobar.Expect(top, Comprobar.LessThan(3L), reason: $"saltó {D.ToStringAsFixed(top, 2L)} u");
                Comprobar.Expect(s.IsGrounded, Comprobar.IsTrue);
            });
            Comprobar.Test($"{sp.Name}: desde 30 u baja ≤ 1,2 u/s y avanza ≥ 7 u por u", () =>
            {
                var p = MountGlideTestLib.Mounted(g, new MountGlideTestFlat());
                var s = MountGlideTestLib.Dropped(p, 30.0);
                double worst = 0.0;
                double t = 0.0;
                var from = s.Position.Clone();
                while ((!s.IsGrounded) && t < 120L)
                {
                    p.Step(s, new FlightInput(), MountGlideTestLib._dt);
                    t += MountGlideTestLib._dt;
                    if (t > 3L)
                    {
                        worst = System.Math.Max(worst, -s.Climb);
                    }
                }
                var ahead = (s.Position - from);
                ahead.Sub(s.Up * (s.Position - from).Dot(s.Up));
                Comprobar.Expect(worst, Comprobar.LessThanOrEqualTo(1.2 + 1e-6));
                Comprobar.Expect(ahead.Length / 30L, Comprobar.GreaterThanOrEqualTo(7L));
            });
            Comprobar.Test($"{sp.Name}: S pica (baja y gana rapidez), W frena", () =>
            {
                var p = MountGlideTestLib.Mounted(g, new MountGlideTestFlat());
                var dive = MountGlideTestLib.Dropped(p, 40.0);
                var flare = MountGlideTestLib.Dropped(p, 40.0);
                for (long i = 0; i < 120L * 6L; i++)
                {
                    p.Step(dive, new FlightInput(pitch: -1.0), MountGlideTestLib._dt);
                    p.Step(flare, new FlightInput(pitch: 1.0), MountGlideTestLib._dt);
                }
                double glideSpeed = MountTuning.GlideSpeed(g);
                Comprobar.Expect(dive.Speed, Comprobar.GreaterThan(glideSpeed * 1.2));
                Comprobar.Expect(-dive.Climb, Comprobar.GreaterThan(1.2 * 2L));
                Comprobar.Expect(flare.Speed, Comprobar.LessThan(glideSpeed * 0.7));
            });
            Comprobar.Test($"{sp.Name}: girando en una corriente sube hasta cerca de su cima", () =>
            {
                // Primero, dónde queda el centro de su vuelta con A apretada.
                var probe = MountGlideTestLib.Mounted(g, new MountGlideTestFlat());
                var c = MountGlideTestLib.Dropped(probe, 200.0);
                double sx = 0.0;
                double sz = 0.0;
                long n = 0;
                for (long i = 0; i < 120L * 30L; i++)
                {
                    probe.Step(c, new FlightInput(turn: 1.0), MountGlideTestLib._dt);
                    if (i > 120L * 10L)
                    {
                        sx += c.Position.X;
                        sz += c.Position.Z;
                        n++;
                    }
                }
                // La térmica ahí (como quien centra su vuelta en la columna).
                var w = new MountGlideTestFlat(thermalAt: sx / n, thermalZ: sz / n);
                var p = MountGlideTestLib.Mounted(g, w);
                var s = MountGlideTestLib.Dropped(p, 200.0);
                for (long i = 0; i < 120L * 10L; i++)
                {
                    p.Step(s, new FlightInput(turn: 1.0), MountGlideTestLib._dt);
                }
                // Ya en su vuelta: bajada a 12 u sobre el suelo.
                s.Position = s.Position.Normalized() * (MountGlideTestFlat.R + p.Tuning.GroundOffset + 12L);
                double top = 0.0;
                for (long i = 0; i < 120L * 90L && (!s.IsGrounded); i++)
                {
                    p.Step(s, new FlightInput(turn: 1.0), MountGlideTestLib._dt);
                    top = System.Math.Max(top, MountGlideTestLib.Altitude(p, s));
                }
                Comprobar.Expect(top, Comprobar.GreaterThan(MountGlideTestFlat.ThermalTop * 0.6), reason: $"llegó a {D.ToStringAsFixed(top, 1L)} u");
                Comprobar.Expect(top, Comprobar.LessThan(MountGlideTestFlat.ThermalTop + 2L));
            });
            Comprobar.Test($"{sp.Name}: remontar con Shift sube ~7 u con la barra llena", () =>
            {
                var p = MountGlideTestLib.Mounted(g, new MountGlideTestFlat());
                var s = MountGlideTestLib.Dropped(p, 20.0);
                for (long i = 0; i < 120L * 3L; i++)
                {
                    p.Step(s, new FlightInput(), MountGlideTestLib._dt);
                }
                double a0 = MountGlideTestLib.Altitude(p, s);
                // 4 s de Shift (100 de estamina a 25/s).
                for (long i = 0; i < 120L * 4L; i++)
                {
                    p.Step(s, new FlightInput(boost: true), MountGlideTestLib._dt);
                }
                double gained = MountGlideTestLib.Altitude(p, s) - a0;
                Comprobar.Expect(gained, Comprobar.InInclusiveRange(4.5, 8.5), reason: $"subió {D.ToStringAsFixed(gained, 2L)} u");
            });
            Comprobar.Test($"{sp.Name}: remontar no sube más de 40 u sobre el suelo", () =>
            {
                var p = MountGlideTestLib.Mounted(g, new MountGlideTestFlat());
                var s = MountGlideTestLib.Dropped(p, 39.0);
                double top = 0.0;
                for (long i = 0; i < 120L * 20L; i++)
                {
                    p.Step(s, new FlightInput(boost: true), MountGlideTestLib._dt);
                    top = System.Math.Max(top, MountGlideTestLib.Altitude(p, s));
                }
                Comprobar.Expect(top, Comprobar.LessThan(41L));
            });
            Comprobar.Test($"{sp.Name}: Espacio cierra el planeo y lo vuelve a abrir", () =>
            {
                var p = MountGlideTestLib.Mounted(g, new MountGlideTestFlat());
                var s = MountGlideTestLib.Dropped(p, 40.0);
                for (long i = 0; i < 120L * 3L; i++)
                {
                    p.Step(s, new FlightInput(), MountGlideTestLib._dt);
                }
                p.Step(s, new FlightInput(action: true), MountGlideTestLib._dt);
                for (long i = 0; i < 120L * 2L; i++)
                {
                    p.Step(s, new FlightInput(), MountGlideTestLib._dt);
                }
                Comprobar.Expect(s.WingsShut, Comprobar.IsTrue);
                Comprobar.Expect(-s.Climb, Comprobar.GreaterThan(3L), reason: "cae sin alas");
                p.Step(s, new FlightInput(action: true), MountGlideTestLib._dt);
                for (long i = 0; i < 120L * 4L; i++)
                {
                    p.Step(s, new FlightInput(), MountGlideTestLib._dt);
                }
                Comprobar.Expect(s.WingsShut, Comprobar.IsFalse);
                Comprobar.Expect(-s.Climb, Comprobar.LessThan(1.3), reason: "vuelve a planear");
            });
        }
        Comprobar.Test("saltar de 3 u o más con Espacio abre el planeo", () =>
        {
            var sp = ((SpeciesDef)(object)gliders.First);
            var p = MountGlideTestLib.Mounted(CreatureGenome.Create(sp, 5L), new MountGlideTestFlat());
            var s = MountGlideTestLib.Dropped(p, 4.0);
            s.Hop = true;
            s.Climb = 0.0;
            // Recién saltada (hop): no planea sola hasta pasar la bajada de un
            // salto; con Espacio y ≥ 3 u debajo, sí.
            p.Step(s, new FlightInput(action: true), MountGlideTestLib._dt);
            for (long i = 0; i < 120; i++)
            {
                p.Step(s, new FlightInput(), MountGlideTestLib._dt);
            }
            Comprobar.Expect(s.Hop, Comprobar.IsFalse);
            Comprobar.Expect(-s.Climb, Comprobar.LessThan(1.3));
        });
    }
}
