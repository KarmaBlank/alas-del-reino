// Traducido de test/features/dungeons/ledge_test.dart.
#nullable disable
namespace Worldloom.Test.Features.Dungeons;


/// <summary>El foso con sus choques de verdad y el fondo a [bottom].</summary>
public partial class Pit : FlightWorld
{
    public readonly SceneryObstacles Obstacles;
    public readonly double Bottom;

    public Pit(SceneryObstacles obstacles, double bottom)
    {
        this.Obstacles = obstacles;
        this.Bottom = bottom;
    }

    public double SeaRadius
    {
        get => Bottom - 100L;
    }

    public double SurfaceRadius(Vector3 d)
    {
        return Bottom;
    }

    public double FloorRadius(Vector3 d)
    {
        return Bottom;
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
        return Obstacles.Push(p, r);
    }
}
public static partial class LedgeTestLib
{

    /// <summary>Los bordes no dejan a nadie colgado (`mazmorras.md` §2.3).</summary>
    public static void MainOf()
    {
        Comprobar.Test("quien salta corto cae al fondo del foso", () =>
        {
            var site = new TempleSite(new DungeonSite(id: 77L, center: Vector3.Create(0.0, 1.0, 0.0), yaw: 0.3, floor: 12560.0, steps: 5L, skirt: 5L), 12500.0);
            var room = TempleRoom.Foso;
            var built = new FolkBuilt(site.Village, room.Index, site.Village.Plans[room.Index], 12500.0);
            var world = new Pit(D.Also(new SceneryObstacles(), o1_ => { o1_.Put("foso", built.Solids((double x, double z) => -1e3)); }), 12560L - TemplePlan.Podium * TemplePlan.L);
            var t = FlightTuning.Traveler;
            DartList<string> hung = new DartList<string>();
            foreach (double x in DartList<double>.Of(new double[] { 0.6, 2.0, 4.55, 5.25 }))
            {
                for (long k = 0; k < 40; k++)
                {
                    double z = room.Start + 1.1 + k * 0.3;
                    foreach (double speed in DartList<double>.Of(new double[] { 0.0, 2.2 }))
                    {
                        var s = new FlightState(position: site.World((H: 0.1, X: x, Z: z * TemplePlan.C)), forward: site.Frame.North.Clone(), speed: speed, mode: MotionMode.Falling);
                        s.Hop = true;
                        var p = new FlightPhysics(world: world, tuning: t, canFly: false);
                        for (long i = 0; i < 360 && (!s.IsGrounded); i++)
                        {
                            p.Step(s, FlightInput.None, (double)1L / 120L);
                        }
                        double h = site.Local(s.Position).H;
                        // Encima de un pilar o del piso lo sostiene su piso, no el choque.
                        if ((!s.IsGrounded) && h < (-0.05))
                        {
                            hung.Add($"{D.S(x)}/{D.S(z)} a {D.S(speed)}: {D.S(h)}");
                        }
                    }
                }
            }
            Comprobar.Expect(hung, Comprobar.IsEmpty);
        });
    }
}
