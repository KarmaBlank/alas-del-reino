// Traducido de test/features/digging/salida_caminable_test.dart.
#nullable disable
namespace Worldloom.Test.Features.Digging;


/// <summary>El mundo de la física con la cueva [ops] (como el juego bajo tierra).</summary>
public partial class CaveWorld : FlightWorld
{
    public readonly DartList<DigOp> Ops;
    public Vector3 Me = new Vector3(default(Vector3.CtorZero));

    public CaveWorld(DartList<DigOp> ops)
    {
        this.Ops = ops;
    }

    public double Dens(Vector3 p)
    {
        return DigOps.DensityWith(SalidaCaminableTestLib._ground(p.Normalized()), p.X, p.Y, p.Z, Ops, caves: SalidaCaminableTestLib._field);
    }

    public double SeaRadius
    {
        get => SalidaCaminableTestLib._sea;
    }

    public double SurfaceRadius(Vector3 d)
    {
        double feet = Me.Length - TravelerBody.FeetBelowCenter;
        double g = SalidaCaminableTestLib._ground(d);
        double dr(double r)
        {
            return DigOps.DensityWith(g, d.X * r, d.Y * r, d.Z * r, Ops, caves: SalidaCaminableTestLib._field);
        }
        return DigOps.TunnelGround(dr, feet, g - 90L, inRock: Dens(Me) > 0L) ?? feet;
    }

    public double FloorRadius(Vector3 d)
    {
        return SurfaceRadius(d);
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
        return DigOps.WallPush(Dens, p, r);
    }
}
public static partial class SalidaCaminableTestLib
{
    /// <summary>`cuevas_v2.md` §4.1: toda cueva con salida caminable. Semilla 42.</summary>
    public static readonly PlanetConfig _config = new PlanetConfig(seed: 42L);
    public static readonly DigBase _base = DigBase.Of(SalidaCaminableTestLib._config);
    public static readonly double _sea = SalidaCaminableTestLib._config.Radius;
    public static readonly CaveField _field = new CaveField(42L, SalidaCaminableTestLib._sea);

    public static double _ground(Vector3 d)
    {
        (long Face, double U, double V) f = VoxelGrid.FaceUv(d);
        return SalidaCaminableTestLib._base.RadiusAt(f.Face, f.U, f.V);
    }

    public static double _wetGround(Vector3 d)
    {
        (long Face, double U, double V) f = VoxelGrid.FaceUv(d);
        (Biome Biome, LinearColor Color, double Radius, bool Wet) g = SalidaCaminableTestLib._base.At(f.Face, f.U, f.V);
        return g.Wet ? SalidaCaminableTestLib._sea : g.Radius;
    }

    /// <summary>
    /// Camina con la física por los centros de [path] (de abajo hacia
    /// arriba). Devuelve si llegó y la caída más alta (u).
    /// </summary>
    public static (bool, double) _climb(DartList<DigOp> ops, DartList<DigOp> path)
    {
        var world = new CaveWorld(ops);
        var phys = new FlightPhysics(world: world, abilities: BirdLib.WalkerAbilities, canFly: false, tuning: FlightTuning.Traveler);
        var d0 = ((DigOp)(object)path.First).Center.Normalized();
        world.Me = ((DigOp)(object)path.First).Center;
        var s = new FlightState(position: d0 * (world.SurfaceRadius(d0) + 0.12), forward: Vector3.Create(1.0, 0.0, 0.0));
        s.Mode = MotionMode.Grounded;
        long wp = 1;
        long stuck = 0;
        double fell = 0.0;
        double fallFrom = 0.0;
        bool wasFalling = false;
        var last = s.Position.Clone();
        for (long t = 0; t < 60L * 90L; t++)
        {
            world.Me = s.Position.Clone();
            var up = s.Position.Normalized();
            var to = path[wp].Center - s.Position;
            var w = to - (up * to.Dot(up));
            if (to.Length < path[wp].Radius * 1.1 || w.Length < 0.25)
            {
                if (wp == (path.Length - 1))
                {
                    return (true, fell);
                }
                wp++;
                continue;
            }
            phys.Step(s, new FlightInput(walk: w.Normalized(), pitch: 1.0), (double)1L / 60L);
            if (s.IsFalling && (!wasFalling))
            {
                fallFrom = s.Position.Length;
            }
            if ((!s.IsFalling) && wasFalling && fallFrom - s.Position.Length > fell)
            {
                fell = fallFrom - s.Position.Length;
            }
            wasFalling = s.IsFalling;
            stuck = (s.Position.DistanceTo(last) < 0.003) ? stuck + 1 : 0L;
            if (stuck > 240)
            {
                break;
            }
            last = s.Position.Clone();
        }
        return (false, fell);
    }

    /// <summary>
    /// Las esferas de la bajada de [c], de la meta a la sala del medio (la
    /// bajada es lo último que se cava de la red).
    /// </summary>
    public static DartList<DigOp> _descentOf(DigCave c)
    {
        var carve = D.Build(new DartList<DigOp>(), l1_ =>
        {
            foreach (var o in c.Ops)
            {
                if (o.Kind == DigOpKind.Carve)
                {
                    l1_.Add(o);
                }
            }
        });
        var goal = ((Vector3)(object)c.Descents.First);
        long gi = 0;
        for (long i = 0; i < carve.Length; i++)
        {
            if (carve[i].Center.DistanceTo(goal) < carve[gi].Center.DistanceTo(goal))
            {
                gi = i;
            }
        }
        var hub = ((DigOp)(object)c.Halls.First);
        var chain = DartList<DigOp>.Of(new DigOp[] { carve[gi] });
        for (long i = gi - 1; i >= 0; i--)
        {
            var prev = ((DigOp)(object)chain.Last);
            if (carve[i].Center.DistanceTo(prev.Center) > (carve[i].Radius + prev.Radius) * 0.9)
            {
                return null;
            }
            chain.Add(carve[i]);
            if (carve[i].Center.DistanceTo(hub.Center) < hub.Radius * 0.8)
            {
                return chain;
            }
        }
        return null;
    }

    public static void MainOf()
    {
        Comprobar.Test("sin boca caminable, el pozo lleva una rampa que sale al pasto", () =>
        {
            long nets = 0;
            foreach (var it2_ in DartList<(long, long)>.Unmodifiable(new (long, long)[] { (22L, 38L), (24L, 32L), (28L, 22L) }))
            {
                long a = it2_.Item1;
                long b = it2_.Item2;
                var c = DigCaves.NetworkOf(42L, (0L, a, b), SalidaCaminableTestLib._wetGround, SalidaCaminableTestLib._sea, @field: SalidaCaminableTestLib._field);
                Comprobar.Expect(c.Entrances, Comprobar.IsEmpty, reason: $"red ({a},{b})");
                var ramp = D.Build(new DartList<DigOp>(), l3_ =>
                {
                    foreach (var o in c.Ops)
                    {
                        if ((o.Kind == DigOpKind.Carve) && (o.Radius == DigCaves.RampRadius))
                        {
                            l3_.Add(o);
                        }
                    }
                });
                Comprobar.Expect(ramp.Length, Comprobar.GreaterThan(10L), reason: $"red ({a},{b})");
                var top = ((DigOp)(object)ramp.Last).Center;
                Comprobar.Expect(SalidaCaminableTestLib._ground(top.Normalized()) - top.Length, Comprobar.LessThan(2L), reason: $"la rampa llega casi al pasto ({a},{b})");
                var (ok, fell) = SalidaCaminableTestLib._climb(c.Ops, ramp);
                Comprobar.Expect(ok, Comprobar.IsTrue, reason: $"se sube caminando ({a},{b})");
                Comprobar.Expect(fell, Comprobar.LessThan(1L), reason: $"({a},{b})");
                nets++;
            }
            Comprobar.Expect(nets, 3L);
        });
        Comprobar.Test("el piso de las bajadas no se hunde en las cavernas de ruido", () =>
        {
            // Antes: en 15 de 27 bajadas una caverna se comía el piso y quien
            // subía caía 5–50 u. Con los puentes (§4.1), en ninguna.
            long descents = 0;
            long holes = 0;
            for (long a = 8; a < 40; a += 4L)
            {
                for (long b = 8; b < 40; b += 2L)
                {
                    var c = DigCaves.NetworkOf(42L, (0L, a, b), SalidaCaminableTestLib._wetGround, SalidaCaminableTestLib._sea, @field: SalidaCaminableTestLib._field);
                    if ((c is null) || c.Descents.IsEmpty)
                    {
                        continue;
                    }
                    var path = SalidaCaminableTestLib._descentOf(c);
                    if (path is null)
                    {
                        continue;
                    }
                    descents++;
                    var w = new CaveWorld(c.Ops);
                    var carves = D.Build(new DartList<DigOp>(), l4_ =>
                    {
                        foreach (var o in c.Ops)
                        {
                            if (o.Kind == DigOpKind.Carve)
                            {
                                l4_.Add(o);
                            }
                        }
                    });
                    foreach (var o in path.Skip(1L))
                    {
                        var up = o.Center.Normalized();
                        var q = o.Center - (up * (o.Rise + 0.3));
                        // Bajo el piso: roca, o el mismo túnel que sigue (la esfera de
                        // al lado, más grande) o el cruce con otro túnel de la red.
                        if (w.Dens(q) > 0L)
                        {
                            continue;
                        }
                        if (carves.Any((DigOp x) => (!D.Eq(x, o)) && x.Center.DistanceTo(q) < x.Radius))
                        {
                            continue;
                        }
                        holes++;
                    }
                }
            }
            Comprobar.Expect(descents, Comprobar.GreaterThan(8L));
            Comprobar.Expect(holes, 0L);
        });
        Comprobar.Test("una bajada se sube caminando hasta la sala del medio", () =>
        {
            long tries = 0;
            long ok = 0;
            double worstFall = 0.0;
            for (long b = 8; b < 40; b += 2L)
            {
                var c = DigCaves.NetworkOf(42L, (0L, 8L, b), SalidaCaminableTestLib._wetGround, SalidaCaminableTestLib._sea, @field: SalidaCaminableTestLib._field);
                if ((c is null) || c.Descents.IsEmpty)
                {
                    continue;
                }
                var path = SalidaCaminableTestLib._descentOf(c);
                if (path is null)
                {
                    continue;
                }
                tries++;
                var (good, fell) = SalidaCaminableTestLib._climb(c.Ops, path);
                if (good)
                {
                    ok++;
                }
                if (fell > worstFall)
                {
                    worstFall = fell;
                }
            }
            Comprobar.Expect(tries, Comprobar.GreaterThan(2L));
            Comprobar.Expect(worstFall, Comprobar.LessThan(2L), reason: "nadie cae subiendo");
            Comprobar.Expect((double)ok / tries, Comprobar.GreaterThanOrEqualTo(0.6));
        });
        Comprobar.Test("los puentes son roca bajo el piso, antes de lo cavado", () =>
        {
            var c = D.WhereType<DigCave>(D.Build(new DartList<DigCave>(), l5_ =>
            {
                for (long b = 8; b < 40; b += 2L)
                {
                    l5_.Add(DigCaves.NetworkOf(42L, (0L, 16L, b), SalidaCaminableTestLib._wetGround, SalidaCaminableTestLib._sea, @field: SalidaCaminableTestLib._field));
                }
            })).FirstWhere((DigCave c2) => c2.Ops.Any((DigOp o) => (o.Kind == DigOpKind.Add) && (o.Amount == DigCaves.BridgeAmount)));
            long firstCarve = c.Ops.IndexWhere((DigOp o) => o.Kind == DigOpKind.Carve);
            var bridges = D.Build(new DartList<long>(), l6_ =>
            {
                for (long i = 0; i < c.Ops.Length; i++)
                {
                    if ((c.Ops[i].Kind == DigOpKind.Add) && (c.Ops[i].Amount == DigCaves.BridgeAmount))
                    {
                        l6_.Add(i);
                    }
                }
            });
            Comprobar.Expect(D.L(bridges.Last), Comprobar.LessThan(firstCarve));
            // Se guardan y se mandan como cualquier operación.
            foreach (long i in bridges)
            {
                Comprobar.Expect(DigOp.FromList(c.Ops[i].ToList()), c.Ops[i]);
            }
        });
        Comprobar.Test("las entradas de ruido llevan rampas que se suben caminando", () =>
        {
            // `cuevas_v2.md` §4.1: una rampa por piso del hoyo (hasta 3), desde
            // el más hondo, en hélice por fuera del disco de la entrada.
            long ramps = 0;
            long ok = 0;
            for (long a = 8; a < 16; a += 2L)
            {
                for (long b = 28; b < 40; b += 2L)
                {
                    (DartList<DigOp> Bridges, DartList<Vector3> Descents, DartList<DigOp> Halls, DartList<Vector3> Openings, DartList<DigOp> Ops, DartList<(double Depth, Vector3 From, Vector3 To, double Width)> Ravines, DartList<Vector3> RimFloors) big = DigCaves.BigOf(42L, (0L, a, b), SalidaCaminableTestLib._wetGround, SalidaCaminableTestLib._sea, @field: SalidaCaminableTestLib._field);
                    if (big.RimFloors.IsEmpty)
                    {
                        continue;
                    }
                    var cave = DigCaves.CaveOf(42L, (0L, a, b), SalidaCaminableTestLib._wetGround, SalidaCaminableTestLib._sea, @field: SalidaCaminableTestLib._field);
                    foreach (var f in big.RimFloors)
                    {
                        long i0 = big.Ops.IndexWhere((DigOp o) => (o.Kind == DigOpKind.Carve) && (D.Eq(o.Center, f)));
                        var chain = DartList<DigOp>.Of(new DigOp[] { big.Ops[i0] });
                        for (long i = i0 + 1; i < big.Ops.Length; i++)
                        {
                            var o = big.Ops[i];
                            if ((o.Kind != DigOpKind.Carve) || (o.Radius != DigCaves.RampRadius) || o.Center.DistanceTo(((DigOp)(object)chain.Last).Center) > o.Radius * 1.5)
                            {
                                break;
                            }
                            chain.Add(o);
                        }
                        // Arriba, en el pasto.
                        var top = ((DigOp)(object)chain.Last).Center;
                        Comprobar.Expect(SalidaCaminableTestLib._ground(top.Normalized()) - top.Length, Comprobar.LessThan(1.5));
                        ramps++;
                        var (good, _) = SalidaCaminableTestLib._climb(cave.Ops, chain);
                        if (good)
                        {
                            ok++;
                        }
                    }
                }
            }
            Comprobar.Expect(ramps, Comprobar.GreaterThan(10L));
            Comprobar.Expect((double)ok / ramps, Comprobar.GreaterThanOrEqualTo(0.9));
        });
    }
}
