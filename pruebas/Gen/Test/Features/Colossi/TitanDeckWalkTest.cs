// Traducido de test/features/colossi/titan_deck_walk_test.dart.
#nullable disable
namespace Worldloom.Test.Features.Colossi;


/// <summary>
/// Suelo liso, el lomo del titán como suelo mientras se va encima y su
/// choque (como `PlanetFlightWorld`).
/// </summary>
public partial class World : FlightWorld
{
    public readonly SceneryObstacles Obstacles = new SceneryObstacles();
    public System.Func<Vector3, double?> Deck;

    public double SeaRadius
    {
        get => TitanDeckWalkTestLib._r - 10L;
    }

    public double SurfaceRadius(Vector3 d)
    {
        return System.Math.Max((Deck is { } t2_ ? t2_(d) : default(double?)) ?? 0.0, TitanDeckWalkTestLib._r);
    }

    public double FloorRadius(Vector3 d)
    {
        return TitanDeckWalkTestLib._r;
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
public static partial class TitanDeckWalkTestLib
{
    public const double _r = 12500.0;

    /// <summary>
    /// A pie por el caparazón (pedido 2026-12-08: «atravesé el caparazón»):
    /// desde cerca del borde, cuesta arriba hasta la plaza y por todo el
    /// lomo, con el titán caminando. Nunca queda bajo el lomo.
    /// </summary>
    public static void MainOf()
    {
        foreach (var kind in DartList<ColossusKind>.Of(new ColossusKind[] { ColossusKind.Tortuga, ColossusKind.Escarcha }))
        {
            foreach (var it3_ in DartList<(string, double, double, bool)>.Of(new (string, double, double, bool)[]
            {
                ("de atrás", 0.0, -1.0, false),
                ("de un costado", 1.0, 0.0, false),
                ("en diagonal", 0.7, 0.7, false),
                ("desde adentro", 0.5, 0.3, true),
            }))
            {
                var name = it3_.Item1;
                double ax = it3_.Item2;
                double az = it3_.Item3;
                bool inside = it3_.Item4;
                Comprobar.Test($"{kind.Label}: subir caminando {name} hasta la plaza", () =>
                {
                    var world = new World();
                    var from = Vector3.Create(0.0, 1.0, 0.0);
                    var to = Vector3.Create(System.Math.Sin(3000L / TitanDeckWalkTestLib._r), System.Math.Cos(3000L / TitanDeckWalkTestLib._r), 0.0);
                    var w = new ColossusWalker(ColossusPlan.SkyLine(from, to, TitanDeckWalkTestLib._r), (Vector3 _1) => TitanDeckWalkTestLib._r, scale: kind.Scale);
                    var col = new ColossusCollider(kind);
                    for (long t = 0; t < 30L * 30L; t++)
                    {
                        w.Update((double)1L / 30L);
                    }
                    col.Update(w);
                    double s = kind.Scale;
                    // En el lomo, al 85 % del radio.
                    double lx = ax * kind.ShellW * 0.85 * s;
                    double lz = az * kind.ShellL * 0.85 * s;
                    var pose = col.Pose;
                    double h = col.DeckHeight(lx, lz).Value;
                    var state = new FlightState(position: pose.ToWorld(Vector3.Create(lx, inside ? kind.RimY * s + 5L : h + 0.12, lz)), forward: pose.Right);
                    var walker = new FlightPhysics(world: world, abilities: BirdLib.WalkerAbilities, canFly: false);
                    double worst = DartDouble.Infinity;
                    bool first = true;
                    ColossusPose before = default;
                    for (long t = 0; t < 40L * 60L; t++)
                    {
                        // El colosal: a 30 Hz, como el juego.
                        if (D.IsEven(t))
                        {
                            before = col.Pose;
                            w.Update((double)1L / 30L);
                            col.Update(w);
                            world.Obstacles.Put("c", col.Obstacles(w));
                            if (col.Above(state.Position))
                            {
                                world.Deck = col.DeckRadius;
                                var local2 = col.Pose.ToLocal(state.Position);
                                double? dh2 = col.DeckHeight(local2.X, local2.Z);
                                if ((dh2 is not null) && local2.Y - dh2.Value <= 3L && (before is not null))
                                {
                                    state.Position = col.Carry(state.Position, before);
                                }
                            }
                            else
                            {
                                world.Deck = null;
                            }
                        }
                        // Hacia el centro del lomo (y al llegar, sigue de largo hacia el
                        // otro lado: cruza todo el lomo).
                        var p = col.Pose;
                        var local = p.ToLocal(state.Position);
                        Vector3 goal = (t < 20L * 60L) ? new Vector3(default(Vector3.CtorZero)) : Vector3.Create(-lx, 0.0, -lz);
                        var dir = (p.Right * (goal.X - local.X)) + (p.Forward * (goal.Z - local.Z));
                        Vector3 walk = (dir.Length < 1L) ? (Vector3)(null) : (Vector3)(dir.Normalized());
                        walker.Step(state, new FlightInput(walk: walk), (double)1L / 60L);
                        var l2 = p.ToLocal(state.Position);
                        double? dh = col.DeckHeight(l2.X, l2.Z);
                        // Desde adentro: tras el primer paso ya está arriba.
                        if ((dh is not null) && (!(inside && first)))
                        {
                            worst = System.Math.Min(worst, l2.Y - dh.Value);
                        }
                        first = false;
                    }
                    var end = col.Pose.ToLocal(state.Position);
                    D.Print(($"{kind.EnumName} {name}: lo más bajo {D.ToStringAsFixed(worst, 2L)} " + $"u respecto del lomo; termina a {D.ToStringAsFixed(end.Y, 1L)} u"));
                    Comprobar.Expect(worst, Comprobar.GreaterThan(-0.5));
                    Comprobar.Expect(end.Y, Comprobar.GreaterThan(kind.RimY * s));
                });
            }
        }
        // Pedido 2026-12-08: «caminé de costado y terminé en la nieve, debajo
        // del borde». Caminando hacia afuera no se pasa del borde del lomo.
        foreach (var kind in DartList<ColossusKind>.Of(new ColossusKind[]
        {
            ColossusKind.Tortuga,
            ColossusKind.Escarcha,
            ColossusKind.Manta,
        }))
        {
            foreach (var it4_ in DartList<(string, double, double)>.Of(new (string, double, double)[]
            {
                ("de costado", 1.0, 0.0),
                ("hacia atrás", 0.0, -1.0),
                ("en diagonal", -0.7, 0.7),
            }))
            {
                var name = it4_.Item1;
                double ax = it4_.Item2;
                double az = it4_.Item3;
                Comprobar.Test($"{kind.Label}: caminando {name} no se sale del lomo", () =>
                {
                    var world = new World();
                    var from = Vector3.Create(0.0, 1.0, 0.0);
                    var to = Vector3.Create(System.Math.Sin(3000L / TitanDeckWalkTestLib._r), System.Math.Cos(3000L / TitanDeckWalkTestLib._r), 0.0);
                    ColossusWalker w = (kind.Realm == TitanRealm.Tierra) ? (ColossusWalker)(new ColossusWalker(ColossusPlan.SkyLine(from, to, TitanDeckWalkTestLib._r), (Vector3 _1) => TitanDeckWalkTestLib._r, scale: kind.Scale)) : (ColossusWalker)(new ColossusFloater(ColossusPlan.SkyLine(from, to, TitanDeckWalkTestLib._r), (Vector3 _1) => TitanDeckWalkTestLib._r - 300L, flies: true, seaRadius: TitanDeckWalkTestLib._r - 300L, scale: kind.Scale));
                    var col = new ColossusCollider(kind);
                    for (long t = 0; t < 30L * 30L; t++)
                    {
                        w.Update((double)1L / 30L);
                    }
                    col.Update(w);
                    var pose = col.Pose;
                    double h = col.DeckHeight(0.0, 0.0).Value;
                    var state = new FlightState(position: pose.ToWorld(Vector3.Create(0.0, h + 0.12, 0.0)), forward: pose.Right);
                    var walker = new FlightPhysics(world: world, abilities: BirdLib.WalkerAbilities, canFly: false);
                    double most = 0.0;
                    for (long t = 0; t < 90L * 60L; t++)
                    {
                        if (D.IsEven(t))
                        {
                            var before = col.Pose;
                            w.Update((double)1L / 30L);
                            col.Update(w);
                            world.Obstacles.Put("c", col.Obstacles(w));
                            if (col.Above(state.Position))
                            {
                                world.Deck = col.DeckRadius;
                                var local = col.Pose.ToLocal(state.Position);
                                double? dh = col.DeckHeight(local.X, local.Z);
                                if ((dh is not null) && local.Y - dh.Value <= 3L)
                                {
                                    state.Position = col.Carry(state.Position, before);
                                }
                            }
                            else
                            {
                                world.Deck = null;
                            }
                            if (state.IsGrounded)
                            {
                                var keep = col.KeepIn(state.Position);
                                if (keep is not null)
                                {
                                    state.Position = keep;
                                }
                            }
                        }
                        var p = col.Pose;
                        var dir = (p.Right * ax) + (p.Forward * az);
                        walker.Step(state, new FlightInput(walk: dir.Normalized()), (double)1L / 60L);
                        var l = p.ToLocal(state.Position);
                        double s = kind.Scale;
                        most = System.Math.Max(most, kind.Radial(l.X / s, l.Z / s));
                        Comprobar.Expect(col.Above(state.Position), Comprobar.IsTrue, reason: $"t={t}");
                    }
                    D.Print($"{kind.EnumName} {name}: hasta {D.ToStringAsFixed(most, 3L)}");
                    Comprobar.Expect(most, Comprobar.LessThan(ColossusCollider.Walkable));
                });
            }
        }
    }
}
