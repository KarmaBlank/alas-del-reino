// Traducido de test/features/creatures/water_mount_test.dart.
#nullable disable
namespace Worldloom.Test.Features.Creatures;


/// <summary>
/// Mar hondo (3 u) donde x &lt; 0 y una playa que sube 0,3 u donde x ≥ 0: la
/// orilla es el plano x = 0.
/// </summary>
public partial class WaterMountTestShore : FlightWorld
{

    public double _ground(Vector3 d)
    {
        return (d.X < 0L) ? -3.0 : 0.3;
    }

    public double SeaRadius
    {
        get => WaterMountTestLib._r;
    }

    public double SurfaceRadius(Vector3 d)
    {
        return WaterMountTestLib._r + System.Math.Max(_ground(d), (double)0L);
    }

    public double FloorRadius(Vector3 d)
    {
        return WaterMountTestLib._r + _ground(d);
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
public static partial class WaterMountTestLib
{
    public const double _r = 200.0;

    /// <summary>Flotando en el mar a [x] u de la orilla, mirando hacia ella.</summary>
    public static FlightState _afloat(FlightTuning t, double x = -6.0)
    {
        var dir = Vector3.Create(x / WaterMountTestLib._r, 1.0, 0.0);
        dir.Normalize();
        var o1_ = new FlightState(position: dir * (WaterMountTestLib._r + t.GroundOffset), forward: Vector3.Create(1.0, 0.0, 0.0));
        o1_.InWater = true;
        return o1_;
    }

    public static void _run(FlightPhysics p, FlightState s, FlightInput i, double seconds, System.Action<FlightState> each = null)
    {
        for (double t = 0.0; t < seconds; t += (double)1L / 60L)
        {
            p.Step(s, i, (double)1L / 60L);
            if (each is { } t2_) t2_(s);
        }
    }

    /// <summary>`criaturas.md` §7.3.6: medio por especie y nado montado.</summary>
    public static void MainOf()
    {
        var shore = new WaterMountTestShore();
        var waterMounts = D.Build(new DartList<SpeciesDef>(), l3_ =>
        {
            foreach (var s in CreatureFamilyLib.CodexSpecies)
            {
                if (s.Mount == MountKind.Water)
                {
                    l3_.Add(s);
                }
            }
        });
        Comprobar.Test("las monturas de agua no tienen patas y las anfibias sí", () =>
        {
            Comprobar.Expect(waterMounts, Comprobar.IsNotEmpty);
            foreach (var s in waterMounts)
            {
                Comprobar.Expect(s.LegCount, 0L, reason: s.Name);
                Comprobar.Expect(MountTuning.ForGenome(CreatureGenome.Create(s, 1L)).WaterOnly, Comprobar.IsTrue);
            }
            foreach (var s in CreatureFamilyLib.CodexSpecies.Where((SpeciesDef s2) => s2.Mount == MountKind.Amphibious))
            {
                Comprobar.Expect(s.LegCount, Comprobar.GreaterThan(0L), reason: s.Name);
                Comprobar.Expect(MountTuning.ForGenome(CreatureGenome.Create(s, 1L)).WaterOnly, Comprobar.IsFalse);
            }
        });
        foreach (var s in waterMounts)
        {
            Comprobar.Group(s.Name, () =>
            {
                var t = MountTuning.ForGenome(CreatureGenome.Create(s, 1L));
                FlightPhysics physics()
                {
                    return new FlightPhysics(world: shore, tuning: t, canFly: false);
                }
                Comprobar.Test("a toda rapidez contra la orilla no sale: se frena", () =>
                {
                    var p = physics();
                    var st = WaterMountTestLib._afloat(t);
                    WaterMountTestLib._run(p, st, new FlightInput(walk: Vector3.Create(1.0, 0.0, 0.0), boost: true), 10.0, (FlightState st2) =>
                    {
                        Comprobar.Expect(shore.IsWater(st2.Position.Normalized()), Comprobar.IsTrue);
                        Comprobar.Expect(st2.Mode, Comprobar.IsNot(MotionMode.Falling));
                    });
                    // La cabeza tampoco: la silla queda a la distancia de la cabeza.
                    Comprobar.Expect(st.Position.X, Comprobar.LessThan((-t.ShoreReach) * 0.5));
                    Comprobar.Expect(System.Math.Abs(st.Speed), Comprobar.LessThan(1L));
                });
                Comprobar.Test("en diagonal se desliza a lo largo de la orilla", () =>
                {
                    var p = physics();
                    var st = WaterMountTestLib._afloat(t);
                    double z0 = st.Position.Z;
                    var dir = Vector3.Create(1.0, 0.0, 1.0);
                    dir.Normalize();
                    WaterMountTestLib._run(p, st, new FlightInput(walk: dir, boost: true), 8.0);
                    Comprobar.Expect(shore.IsWater(st.Position.Normalized()), Comprobar.IsTrue);
                    Comprobar.Expect(System.Math.Abs((st.Position.Z - z0)), Comprobar.GreaterThan(6L));
                });
                Comprobar.Test("al subir de un buceo queda flotando, no salta afuera", () =>
                {
                    var p = physics();
                    var st = WaterMountTestLib._afloat(t, x: -40.0);
                    WaterMountTestLib._run(p, st, new FlightInput(descend: true), 3.0);
                    Comprobar.Expect(st.Mode, MotionMode.Diving);
                    // Sube a toda brazada.
                    for (long i = 0; i < 240; i++)
                    {
                        p.Step(st, new FlightInput(pitch: 1.0, action: D.IsEven(i), boost: true), (double)1L / 60L);
                        Comprobar.Expect(st.Mode, Comprobar.IsNot(MotionMode.Falling));
                    }
                    Comprobar.Expect(st.Mode, MotionMode.Grounded);
                    Comprobar.Expect(st.InWater, Comprobar.IsTrue);
                });
                Comprobar.Test("arranca con peso y su tope es manejable", () =>
                {
                    var p = physics();
                    var st = WaterMountTestLib._afloat(t, x: -40.0);
                    st.Forward = Vector3.Create(0.0, 0.0, 1.0);
                    double t90 = -1.0;
                    double clock = 0.0;
                    double top = MountTuning.WaterTop(CreatureGenome.Create(s, 1L));
                    // Siempre hacia adelante (tangente), lejos de la orilla.
                    for (long i = 0; i < 6L * 60L; i++)
                    {
                        p.Step(st, new FlightInput(walk: st.Forward.Clone(), boost: true), (double)1L / 60L);
                        clock += (double)1L / 60L;
                        if (t90 < 0L && st.Speed >= top * 0.9)
                        {
                            t90 = clock;
                        }
                    }
                    Comprobar.Expect(top, Comprobar.LessThanOrEqualTo(8L));
                    Comprobar.Expect(t90, Comprobar.GreaterThan(1.0));
                });
            });
        }
        Comprobar.Test("una anfibia (con patas) sí sale a la playa", () =>
        {
            var s = CreatureFamilyLib.CodexSpecies.FirstWhere((SpeciesDef s2) => s2.Mount == MountKind.Amphibious);
            var t = MountTuning.ForGenome(CreatureGenome.Create(s, 1L));
            var p = new FlightPhysics(world: shore, tuning: t, canFly: false);
            var st = WaterMountTestLib._afloat(t, x: -3.0);
            WaterMountTestLib._run(p, st, new FlightInput(walk: Vector3.Create(1.0, 0.0, 0.0), boost: true), 8.0);
            Comprobar.Expect(shore.IsWater(st.Position.Normalized()), Comprobar.IsFalse);
        });
    }
}
