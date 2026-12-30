// Traducido de test/features/creatures/rider_anchor_test.dart.
#nullable disable
namespace Worldloom.Test.Features.Creatures;


/// <summary>Un llano con agua de [depth] u sobre el fondo (0: seco).</summary>
public partial class Pond : FlightWorld
{
    public const double R = 400.0;
    public readonly double Depth;

    public Pond(double depth)
    {
        this.Depth = depth;
    }

    public double SeaRadius
    {
        get => (Depth > 0L) ? R + Depth : R - 5L;
    }

    public double SurfaceRadius(Vector3 d)
    {
        return R + Depth;
    }

    public double FloorRadius(Vector3 d)
    {
        return R;
    }

    public bool IsWater(Vector3 d)
    {
        return Depth > 0L;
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
public static partial class RiderAnchorTestLib
{

    /// <summary>Lo alto del jinete sobre el fondo según la física montada.</summary>
    public static double RiderHeight(CreatureGenome g, double depth)
    {
        var t = MountTuning.ForGenome(g);
        var p = new FlightPhysics(world: new Pond(depth), tuning: t, canFly: false);
        var s = new FlightState(position: Vector3.Create(0.0, Pond.R + depth + t.GroundOffset, 0.0), forward: Vector3.Create(1.0, 0.0, 0.0));
        for (long i = 0; i < 180; i++)
        {
            p.Step(s, new FlightInput(), (double)1L / 60L);
        }
        return s.Position.Length - Pond.R;
    }

    /// <summary>
    /// Lo alto de la silla (donde va la cadera del jinete) sobre el fondo,
    /// con el cuerpo de verdad quieto y montado.
    /// </summary>
    public static (double Height, bool Swimming) SaddleHeight(CreatureGenome g, double depth)
    {
        var b = new CreatureBody(g, position: new Vector3(default(Vector3.CtorZero)), ground: new LocalGround(waterHeight: depth));
        b.Ridden = true;
        for (long i = 0; i < 60L * 8L; i++)
        {
            b.Step((double)1L / 60L);
        }
        var pos = new Vector3(default(Vector3.CtorZero));
        var up = new Vector3(default(Vector3.CtorZero));
        var fwd = new Vector3(default(Vector3.CtorZero));
        b.SaddleFrom(b.Frames, pos, up, fwd, gap: TravelerBody.SaddleGap);
        return (Height: pos.Y, Swimming: b.Swimming);
    }

    public static void MainOf()
    {
        // `criaturas.md` §7.3.10: el jinete va siempre pegado al lomo, con el
        // mismo anclaje en tierra, vadeando y nadando. Lo que el juego corre
        // al jinete para sentarlo (`_seatRider`) tiene un tope de 0,6 × el
        // tamaño: si la física lo deja más lejos, se ve flotando.
        var mounts = D.Build(new DartList<SpeciesDef>(), l1_ =>
        {
            foreach (var s in CreatureFamilyLib.CodexSpecies)
            {
                if (s.Implemented && s.LegCount >= 2 && (s.Plan != BodyPlan.Bird) && ((s.Mount == MountKind.Land) || (s.Mount == MountKind.Amphibious)))
                {
                    l1_.Add(s);
                }
            }
        });
        Comprobar.Test("hay terrestres y anfibias para probar", () =>
        {
            Comprobar.Expect(mounts.Where((SpeciesDef s) => s.Mount == MountKind.Land), Comprobar.IsNotEmpty);
            Comprobar.Expect(mounts.Where((SpeciesDef s) => s.Mount == MountKind.Amphibious), Comprobar.IsNotEmpty);
        });
        foreach (var s in mounts)
        {
            Comprobar.Test($"{s.Name}: el jinete pegado al lomo en tierra, vadeando y nadando", () =>
            {
                var g = CreatureGenome.Create(s, 1L);
                double dry = RiderAnchorTestLib.SaddleHeight(g, 0.0).Height - RiderAnchorTestLib.RiderHeight(g, 0.0);
                var cases = DartList<(string, double)>.Of(new (string, double)[]
                {
                    ("tierra", 0.0),
                    ("vadeando", 0.5 * g.LegLength * 0.85),
                    ("nadando", 3L * g.LegLength + 2L * g.Size + 1L),
                });
                foreach (var it2_ in cases)
                {
                    var name = it2_.Item1;
                    double depth = it2_.Item2;
                    (double Height, bool Swimming) body = RiderAnchorTestLib.SaddleHeight(g, depth);
                    if (name == "nadando")
                    {
                        Comprobar.Expect(body.Swimming, Comprobar.IsTrue, reason: name);
                    }
                    double gap = body.Height - RiderAnchorTestLib.RiderHeight(g, depth);
                    // Nunca más lejos del lomo que en tierra (lo de tierra lo corrige
                    // el asiento): antes, nadando, quedaba la silla de pie entera
                    // arriba (~0,85 × las patas) y se veía flotando.
                    Comprobar.Expect(System.Math.Abs(gap), Comprobar.LessThan(System.Math.Abs(dry) + 0.04 * g.Size + 0.01), reason: ($"{s.Name} {name}: silla − jinete {D.ToStringAsFixed(gap, 3L)}" + $" (en tierra {D.ToStringAsFixed(dry, 3L)})"));
                    // Y siempre dentro de lo que el asiento corrige.
                    Comprobar.Expect(System.Math.Abs(gap), Comprobar.LessThan(0.6 * g.Size), reason: $"{s.Name} {name}");
                }
            });
        }
    }
}
