// Traducido de test/features/flight/open_sea_float_test.dart.
#nullable disable
namespace Worldloom.Test.Features.Flight;


/// <summary>Mar abierto, 25 u de hondo, con las olas del juego.</summary>
public partial class OpenSea : FlightWorld
{
    public const double R = 12500.0;
    public readonly SeaWaves Waves = SeaWaves.Calm();
    public double Time = 0.0;

    public OpenSea(double storm)
    {
        Waves.Storm = storm;
    }

    public double SeaRadius
    {
        get => R;
    }

    public double SurfaceRadius(Vector3 d)
    {
        return R + Waves.Surface(d * R, Time, open: 1.0);
    }

    public double FloorRadius(Vector3 d)
    {
        return R - 25L;
    }

    public bool IsWater(Vector3 d)
    {
        return true;
    }

    public double Updraft(Vector3 p)
    {
        return 0.0;
    }

    public Vector3 ObstaclePush(Vector3 p, double radius)
    {
        return null;
    }
}
public static partial class OpenSeaFloatTestLib
{

    /// <summary>
    /// `water.md` §19.3, etapa 4: a pie y en montura de agua se sube y se baja
    /// con la ola, sin atrasarse, hundirse ni salir volando.
    /// </summary>
    public static void MainOf()
    {
        var mount = CreatureFamilyLib.CodexSpecies.FirstWhere((SpeciesDef s) => s.Implemented && s.Rideable && (s.Mount == MountKind.Water));
        var cases = DartList<(string, FlightTuning, FlightInput)>.Of(new (string, FlightTuning, FlightInput)[]
        {
            ("nadar quieto", FlightTuning.Traveler, new FlightInput()),
            ("nadar rápido", FlightTuning.Traveler, new FlightInput(pitch: 1.0, boost: true)),
            ("montura de agua", MountTuning.ForGenome(CreatureGenome.Create(mount, 1L)), new FlightInput(pitch: 1.0, boost: true)),
        });
        foreach (var it1_ in cases)
        {
            var name = it1_.Item1;
            var tuning = it1_.Item2;
            var input = it1_.Item3;
            foreach (long fps in DartList<long>.Of(new long[] { 60L, 30L }))
            {
                Comprobar.Test($"{name} a {fps} FPS, en calma y con tormenta", () =>
                {
                    foreach (double storm in DartList<double>.Of(new double[] { 0.0, 1.0 }))
                    {
                        var sea = new OpenSea(storm);
                        var p = new FlightPhysics(world: sea, tuning: tuning, canFly: false);
                        var up = Vector3.Create(0.3, 0.8, -0.4);
                        up.Normalize();
                        var s = new FlightState(position: up * (sea.SurfaceRadius(up) + tuning.GroundOffset), forward: D.Also(up.Cross(Vector3.Create(1.0, 0.0, 0.0)), o2_ => { o2_.Normalize(); }));
                        s.InWater = true;
                        double off()
                        {
                            return s.Position.Length - sea.SurfaceRadius(s.Position.Normalized());
                        }
                        double low = DartDouble.Infinity;
                        double high = -DartDouble.Infinity;
                        for (long i = 0; i < 60 * fps; i++)
                        {
                            sea.Time += (double)1 / fps;
                            p.Step(s, input, (double)1 / fps);
                            Comprobar.Expect(s.Mode, MotionMode.Grounded, reason: $"{name} {D.S(storm)}");
                            if (i < 4 * fps)
                            {
                                continue;
                            }
                            // Que se acomode.
                            low = System.Math.Min(low, off());
                            high = System.Math.Max(high, off());
                        }
                        D.Print(($"{name} {fps} tormenta {D.S(storm)}: {D.ToStringAsFixed(low, 3L)} " + $"a {D.ToStringAsFixed(high, 3L)} u del agua"));
                        Comprobar.Expect(high - low, Comprobar.LessThan(0.06), reason: $"{name}, {D.S(storm)}");
                    }
                });
            }
        }
    }
}
