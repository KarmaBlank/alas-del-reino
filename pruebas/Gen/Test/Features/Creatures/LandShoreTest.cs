// Traducido de test/features/creatures/land_shore_test.dart.
#nullable disable
namespace Worldloom.Test.Features.Creatures;


/// <summary>
/// Playa (x ≥ 0, 0,3 u sobre el mar), una franja de agua baja de 0,1 u
/// (−6 &lt; x &lt; 0) y después lago hondo (3 u).
/// </summary>
public partial class Lake : FlightWorld
{

    public double _ground(Vector3 d)
    {
        double x = d.X * LandShoreTestLib._r;
        if (x >= 0L)
        {
            return 0.3;
        }
        return (x > (-6L)) ? -0.1 : -3.0;
    }

    public bool Deep(Vector3 d)
    {
        return _ground(d) < (-1L);
    }

    public double SeaRadius
    {
        get => LandShoreTestLib._r;
    }

    public double SurfaceRadius(Vector3 d)
    {
        return LandShoreTestLib._r + System.Math.Max(_ground(d), (double)0L);
    }

    public double FloorRadius(Vector3 d)
    {
        return LandShoreTestLib._r + _ground(d);
    }

    public bool IsWater(Vector3 d)
    {
        return _ground(d) <= 0L;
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
public static partial class LandShoreTestLib
{
    public const double _r = 200.0;

    public static void _run(FlightPhysics p, FlightState s, FlightInput i, double seconds, System.Action<FlightState> each = null)
    {
        for (double t = 0.0; t < seconds; t += (double)1L / 60L)
        {
            p.Step(s, i, (double)1L / 60L);
            if (each is { } t1_) t1_(s);
        }
    }

    /// <summary>
    /// `criaturas.md` §7.3.8: una terrestre no entra a nadar. Vadea lo bajo y
    /// el agua más honda que sus patas es un muro, aunque mantengas adelante.
    /// </summary>
    public static void MainOf()
    {
        var lake = new Lake();
        var land = D.Build(new DartList<SpeciesDef>(), l2_ =>
        {
            foreach (var s in CreatureFamilyLib.CodexSpecies)
            {
                if (s.Implemented && s.Rideable && (s.Mount == MountKind.Land))
                {
                    l2_.Add(s);
                }
            }
        });
        FlightState onBeach(FlightTuning t)
        {
            var dir = Vector3.Create(4L / LandShoreTestLib._r, 1.0, 0.0);
            dir.Normalize();
            return new FlightState(position: dir * (LandShoreTestLib._r + 0.3 + t.GroundOffset), forward: Vector3.Create(-1.0, 0.0, 0.0));
        }
        Comprobar.Test("todas las terrestres tienen muro; las anfibias no", () =>
        {
            Comprobar.Expect(land, Comprobar.IsNotEmpty);
            foreach (var s in land)
            {
                var t = MountTuning.ForGenome(CreatureGenome.Create(s, 1L));
                Comprobar.Expect(t.WadeDepth, Comprobar.GreaterThan(0.1), reason: s.Name);
                Comprobar.Expect(t.WadeDepth, Comprobar.LessThan(3L), reason: s.Name);
            }
            foreach (var s in CreatureFamilyLib.CodexSpecies.Where((SpeciesDef s2) => s2.Mount == MountKind.Amphibious))
            {
                Comprobar.Expect(MountTuning.ForGenome(CreatureGenome.Create(s, 1L)).WadeDepth, 0L, reason: s.Name);
            }
        });
        foreach (var s in land)
        {
            Comprobar.Test($"{s.Name}: a toda carrera hacia el lago se frena en la orilla", () =>
            {
                var t = MountTuning.ForGenome(CreatureGenome.Create(s, 1L));
                var p = new FlightPhysics(world: lake, tuning: t, canFly: false);
                var st = onBeach(t);
                double minX = DartDouble.Infinity;
                LandShoreTestLib._run(p, st, new FlightInput(walk: Vector3.Create(-1.0, 0.0, 0.0), boost: true), 10.0, (FlightState st2) =>
                {
                    Comprobar.Expect(lake.Deep(st2.Position.Normalized()), Comprobar.IsFalse, reason: s.Name);
                    minX = System.Math.Min(minX, st2.Position.X);
                });
                // Vadeó lo bajo (pasó la playa) y quedó quieta frente al muro.
                Comprobar.Expect(minX, Comprobar.LessThan(-1L), reason: s.Name);
                Comprobar.Expect(System.Math.Abs(st.Speed), Comprobar.LessThan(1L), reason: s.Name);
            });
            Comprobar.Test($"{s.Name}: en diagonal se desliza a lo largo", () =>
            {
                var t = MountTuning.ForGenome(CreatureGenome.Create(s, 1L));
                var p = new FlightPhysics(world: lake, tuning: t, canFly: false);
                var st = onBeach(t);
                double z0 = st.Position.Z;
                LandShoreTestLib._run(p, st, new FlightInput(walk: D.Also(Vector3.Create(-1.0, 0.0, 1.0), o3_ => { o3_.Normalize(); }), boost: true), 8.0, (FlightState st2) =>
                {
                    Comprobar.Expect(lake.Deep(st2.Position.Normalized()), Comprobar.IsFalse, reason: s.Name);
                });
                Comprobar.Expect(System.Math.Abs((st.Position.Z - z0)), Comprobar.GreaterThan(4L), reason: s.Name);
            });
        }
    }
}
