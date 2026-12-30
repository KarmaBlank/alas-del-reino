// Traducido de test/features/creatures/mount_solids_test.dart.
#nullable disable
namespace Worldloom.Test.Features.Creatures;


/// <summary>Suelo liso (radio [_r]) con formas sólidas.</summary>
public partial class Yard : FlightWorld
{
    public readonly SceneryObstacles Obstacles = new SceneryObstacles();

    public Yard(DartList<Obstacle> shapes)
    {
        DartList<double> @out = new DartList<double>();
        foreach (var o in shapes)
        {
            o.WriteTo(@out);
        }
        Obstacles.Put("x", DartTyped.Float32ListFromList(@out));
    }

    public double SeaRadius
    {
        get => MountSolidsTestLib._r - 10L;
    }

    public double SurfaceRadius(Vector3 d)
    {
        return MountSolidsTestLib._r;
    }

    public double FloorRadius(Vector3 d)
    {
        return MountSolidsTestLib._r;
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
public static partial class MountSolidsTestLib
{
    /// <summary>
    /// `criaturas.md` §7.3.5: montado en una de tierra no se atraviesan
    /// rocas, troncos ni cercas: ni con la silla, ni con las patas, ni con
    /// el pecho o la grupa (la cabeza va lejos de la silla).
    /// </summary>
    public const double _r = 12500.0;
    public static readonly Vector3 _up = Vector3.Create(0.0, 1.0, 0.0);

    /// <summary>Un punto a (x, alto, z) sobre el suelo.</summary>
    public static Vector3 At(double x, double h, double z)
    {
        return Vector3.Create(x, MountSolidsTestLib._r + h, z);
    }

    public static Obstacle Trunk(double x, double z)
    {
        return new Obstacle(MountSolidsTestLib.At(x, 1.5, z), MountSolidsTestLib._up, 0.3, halfLength: 1.5);
    }

    public static Obstacle RockOf(double x, double z)
    {
        return new Obstacle(MountSolidsTestLib.At(x, 0.4, z), MountSolidsTestLib._up, 1.0, squash: 0.7);
    }

    /// <summary>Como la del corral: ~0,34 u de alto, larga.</summary>
    public static Obstacle Fence(double x)
    {
        return new Obstacle(MountSolidsTestLib.At(x, 0.25, 0.0), Vector3.Create(0.0, 0.0, 1.0), 0.09, halfLength: 30.0);
    }

    /// <summary>
    /// Lo que más quedó adentro (de lado) alguna esfera del cuerpo montado,
    /// corriendo 6 s hacia +x; y dónde quedó.
    /// </summary>
    public static (double Inside, double X) Gallop(FlightTuning t, Yard w)
    {
        var p = new FlightPhysics(world: w, abilities: BirdLib.WalkerAbilities, tuning: t, canFly: false);
        var s = new FlightState(position: MountSolidsTestLib.At(0.0, t.GroundOffset, 0.0), forward: Vector3.Create(1.0, 0.0, 0.0));
        double side(Vector3 q, double r)
        {
            var push = w.ObstaclePush(q, r);
            if (push is null)
            {
                return 0.0;
            }
            var up = q.Normalized();
            return (push - (up * push.Dot(up))).Length;
        }
        double inside = 0.0;
        for (long i = 0; i < 6L * 120L; i++)
        {
            p.Step(s, new FlightInput(walk: Vector3.Create(1.0, 0.0, 0.0), boost: true), (double)1L / 120L);
            var up = s.Position.Normalized();
            var f = s.Forward - (up * s.Forward.Dot(up));
            if (f.Length2 > 1e-9)
            {
                f.Normalize();
            }
            // Silla, y pecho y grupa a media altura y abajo. (La esfera de patas
            // bajo la silla la prueba `farm_collision_test`.)
            var each = DartList<double>.Of(new double[] { side(s.Position, t.BodyRadius) });
            foreach (double h in DartList<double>.Of(new double[]
            {
                System.Math.Max(0.0, t.GroundOffset - t.BodyRadius) * 0.5,
                t.GroundOffset - System.Math.Min(t.BodyRadius, FlightPhysics.ChestKnee),
            }))
            {
                var c = s.Position - (up * h);
                each.Add(side(c + (f * t.ChestReach), t.BodyRadius));
                each.Add(side(c - (f * (t.ChestReach * 0.8)), t.BodyRadius));
            }
            inside = System.Math.Max(inside, each.Reduce(System.Math.Max));
        }
        return (Inside: inside, X: s.Position.X);
    }

    public static void MainOf()
    {
        var land = CreatureFamilyLib.CodexSpecies.Where((SpeciesDef s) => s.Mount == MountKind.Land).ToList();
        land.Sort((SpeciesDef a, SpeciesDef b) => D.Compare(a.MaxSize, b.MaxSize));
        var mounts = DartList<CreatureGenome>.Of(new CreatureGenome[]
        {
            CreatureGenome.Create(((SpeciesDef)(object)land.First), 1L),
            CreatureGenome.Create(((SpeciesDef)(object)land.Last), 1L),
        });
        Comprobar.Test("las de tierra y anfibias prueban el pecho", () =>
        {
            foreach (var s in CreatureFamilyLib.CodexSpecies)
            {
                if ((s.Mount != MountKind.Land) && (s.Mount != MountKind.Amphibious))
                {
                    continue;
                }
                var g = CreatureGenome.Create(s, 1L);
                Comprobar.Expect(MountTuning.ForGenome(g).ChestReach, Comprobar.CloseTo(0.4 * g.SpineLength, 1e-9));
            }
        });
        foreach (var g in mounts)
        {
            var t = MountTuning.ForGenome(g);
            var name = g.Species.Name;
            Comprobar.Test($"{name}: un tronco de frente, no lo atraviesa", () =>
            {
                (double Inside, double X) r = MountSolidsTestLib.Gallop(t, new Yard(DartList<Obstacle>.Of(new Obstacle[] { MountSolidsTestLib.Trunk(6.0, 0.1) })));
                Comprobar.Expect(r.Inside, Comprobar.LessThan(0.03));
            });
            Comprobar.Test($"{name}: una roca, no la atraviesa", () =>
            {
                (double Inside, double X) r = MountSolidsTestLib.Gallop(t, new Yard(DartList<Obstacle>.Of(new Obstacle[] { MountSolidsTestLib.RockOf(6.0, 0.2) })));
                Comprobar.Expect(r.Inside, Comprobar.LessThan(0.03));
            });
            Comprobar.Test($"{name}: una cerca, no pasa", () =>
            {
                (double Inside, double X) r = MountSolidsTestLib.Gallop(t, new Yard(DartList<Obstacle>.Of(new Obstacle[] { MountSolidsTestLib.Fence(6.0) })));
                Comprobar.Expect(r.Inside, Comprobar.LessThan(0.03));
                // Ni la cabeza: el pecho va chestReach por delante.
                Comprobar.Expect(r.X + t.ChestReach, Comprobar.LessThan(6L));
            });
        }
        Comprobar.Test("sin pecho (como antes), la cabeza entraba en la cerca", () =>
        {
            var g = ((CreatureGenome)(object)mounts.Last);
            var t = MountTuning.ForGenome(g);
            var old = new FlightTuning(walkSpeed: t.WalkSpeed, runSpeed: t.RunSpeed, groundOffset: t.GroundOffset, bodyRadius: t.BodyRadius, stepDownToFall: t.StepDownToFall, faceTurnRate: t.FaceTurnRate);
            (double Inside, double X) r = MountSolidsTestLib.Gallop(old, new Yard(DartList<Obstacle>.Of(new Obstacle[] { MountSolidsTestLib.Fence(6.0) })));
            Comprobar.Expect(r.X + t.ChestReach, Comprobar.GreaterThan(6L));
        });
    }
}
