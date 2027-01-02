// Traducido de features/farm/presentation/farm_wild.dart.
#nullable disable
namespace Worldloom.Features.Farm.Presentation;


public partial class FarmWildGround : AnimalGround, AnimalGroundAt, AnimalSolids
{
    public readonly FlightWorld World;

    public FarmWildGround(FlightWorld world)
    {
        this.World = world;
    }

    public double FloorRadius(Vector3 d)
    {
        return World.FloorRadius(d);
    }

    public double FloorRadiusAt(Vector3 d, double feet)
    {
        var w = World;
        return (w is PlanetFlightWorld) ? ((PlanetFlightWorld)w).FloorRadiusFor(d, feet, FlightCreatureWorld.CreatureFit) : w.FloorRadius(d);
    }

    public Vector3 Push(Vector3 p, double r) => World.ObstaclePush(p, r);

    public bool IsWater(Vector3 d)
    {
        return World.IsWater(d);
    }
}

/// <summary>Un animal de granja salvaje vivo (`granja.md` §5.2).</summary>
public partial class FarmWildLive
{
    public readonly AnimalAgent Agent;
    public readonly FarmSpawn Spawn;
    public readonly DartList<PartPose> Poses;
    public readonly global::Worldloom.Features.Farm.Domain.Lure Lure = new global::Worldloom.Features.Farm.Domain.Lure();
    /// <summary>
    /// Atado con el lazo (`fauna_por_planeta.md` §3): te sigue sin comida,
    /// también montado, hasta que lo sueltas o se aleja de más.
    /// </summary>
    public bool Tied = false;
    /// <summary>Posición del paso fijo anterior (para dibujar entre pasos).</summary>
    public readonly Vector3 Prev;
    /// <summary>Lo que lee su cuerpo de esqueleto (`fauna_por_planeta.md` §6).</summary>
    private FaunaInput InputLate;
    private bool InputLateSet;
    public FaunaInput Input
    {
        get
        {
            if (!InputLateSet) { InputLate = new FaunaInput(Agent.Id, Agent.Def.Kind); InputLateSet = true; }
            return InputLate;
        }
        set { InputLate = value; InputLateSet = true; }
    }
    /// <summary>Se va (lejos, cazado o cargado): se encoge y se quita.</summary>
    public bool Leaving = false;

    public FarmWildLive(AnimalAgent agent, FarmSpawn spawn, long parts)
    {
        this.Agent = agent;
        this.Spawn = spawn;
        this.Poses = D.Build(new DartList<PartPose>(), l1_ =>
        {
            for (long i = 0; i < parts; i++)
            {
                l1_.Add(new PartPose());
            }
        });
        this.Prev = agent.Position.Clone();
    }

    public FarmSpecies Species
    {
        get => Spawn.Species;
    }
}

/// <summary>
/// Los animales de granja salvajes: nacen por celda, pastan, huyen poco,
/// siguen a quien les muestra su comida y se duermen con el dardo. Paso
/// fijo de 30 Hz; el dibujo interpola (`granja.md` §11).
/// </summary>
public partial class FarmWild
{
    public const double Step = 0.03333333333333333;
    public const double HalfRateRange = 18.0;
    public readonly long Seed;
    public readonly FlightWorld World;
    public readonly SurfaceGrid Grid;
    public readonly FarmWildGround _ground;
    /// <summary>Si el salvaje [id] anda por ahí (no lo cazaron ni lo capturaron).</summary>
    public readonly System.Func<long, bool> Alive;
    /// <summary>Hay una base cerca de [at] (salen a la mitad).</summary>
    public readonly System.Func<Vector3, bool> NearBase;
    public readonly DartMap<long, FarmWildLive> Live = new DartMap<long, FarmWildLive>();
    public readonly DartMap<SurfaceCell, DartList<FarmSpawn>> _cells = new DartMap<SurfaceCell, DartList<FarmSpawn>>();
    public Vector3 _cellsAt;
    public double _cellsT = 0.0;
    public double _acc = 0.0;
    public double _clock = 0.0;
    public long _tick = 0;
    /// <summary>Los que se soltaron del lazo este cuadro (para avisar).</summary>
    public DartList<long> Snapped;

    public FarmWild(long seed, FlightWorld world, System.Func<long, bool> alive, System.Func<Vector3, bool> nearBase)
    {
        this.Seed = seed;
        this.World = world;
        this.Alive = alive;
        this.NearBase = nearBase;
        this.Grid = new SurfaceGrid(world.SeaRadius);
        this._ground = new FarmWildGround(world);
    }

    /// <summary>Hábitat del suelo en [at] (para la jaula).</summary>
    public AnimalHabitat HabitatAt(Vector3 at)
    {
        var d = at.Normalized();
        return Animals.HabitatAt(World.FloorRadius(d) - World.SeaRadius, WildSpawner.CellRoll(Seed, Grid.CellOf(d)));
    }

    public void _refresh(Vector3 player)
    {
        var want = Grid.CellsNear(player, FarmSpawner.Range).ToSet();
        _cells.RemoveWhere((SurfaceCell c, DartList<FarmSpawn> _1) => !want.Contains(c));
        foreach (var c in want)
        {
            if (_cells.ContainsKey(c))
            {
                continue;
            }
            var d = Grid.Direction(c, 0.5, 0.5);
            _cells[c] = World.IsWater(d) ? new DartList<FarmSpawn>() : FarmSpawner.SpawnsIn(Seed, c, heightAboveSea: World.FloorRadius(d) - World.SeaRadius, nearBase: NearBase(d * World.SeaRadius));
        }
        foreach (var l in Live.Values)
        {
            // Dónde está, no dónde nació (`fauna_por_planeta.md` §8.3).
            if (WildSpawner.Leaves(l.Agent.Position.DistanceTo(player), FarmSpawner.Range, homeNear: _cells.ContainsKey(l.Spawn.Cell)))
            {
                l.Leaving = true;
            }
        }
        DartList<(double, FarmSpawn, Vector3)> cands = new DartList<(double, FarmSpawn, Vector3)>();
        foreach (var list in _cells.Values)
        {
            foreach (var s in list)
            {
                if (Live.ContainsKey(s.Id) || (!Alive(s.Id)))
                {
                    continue;
                }
                var d = Grid.Direction(s.Cell, s.Fu, s.Fv);
                if (World.IsWater(d))
                {
                    continue;
                }
                var home = d * World.FloorRadius(d);
                cands.Add((home.DistanceTo(player), s, home));
            }
        }
        cands.Sort(((double, FarmSpawn, Vector3) a, (double, FarmSpawn, Vector3) b) => D.Compare(a.Item1, b.Item1));
        long active = Live.Values.Where((FarmWildLive l) => !l.Leaving).Length;
        foreach (var it2_ in cands)
        {
            double dist = it2_.Item1;
            var s = it2_.Item2;
            var home = it2_.Item3;
            if (active >= FarmSpawner.MaxActive || dist > FarmSpawner.Range)
            {
                break;
            }
            if (AnimalAgent.IsWall(World.FloorRadius, home.Normalized()))
            {
                continue;
            }
            var a = new AnimalAgent(id: s.Id, def: s.Species.Def, home: home, size: s.Size, seed: s.Seed, group: s.Group);
            Live[s.Id] = new FarmWildLive(a, s, AnimalRig.Count(s.Species.Def.Kind));
            active++;
        }
    }

    /// <summary>
    /// Un cuadro: [player] y su rapidez; [food] es lo de la mano (para
    /// atraer); [night] 0 día … 1 noche.
    /// </summary>
    /// <summary>Si queda del otro lado de la roca (`WorldGame.BehindRock`): vive a paso lento.</summary>
    public System.Func<Vector3, bool> Behind;

    public void Update(double dt, Vector3 player, double speed, string food, double night)
    {
        _clock += dt;
        Snapped = null;
        _cellsT -= dt;
        if ((_cellsAt is null) || _cellsAt.DistanceTo(player) > 4L || _cellsT <= 0L)
        {
            _cellsAt = player.Clone();
            _cellsT = 2.0;
            _refresh(player);
        }
        _acc = System.Math.Min(_acc + dt, 0.25);
        DartList<long> gone = default;
        while (_acc >= Step)
        {
            _acc -= Step;
            _tick++;
            foreach (var l in Live.Values)
            {
                var a = l.Agent;
                if (l.Leaving)
                {
                    l.Prev.SetFrom(a.Position);
                    a.Fade -= Step / 0.6;
                    if (a.Fade <= 0L)
                    {
                        (gone ??= new DartList<long>()).Add(a.Id);
                    }
                    continue;
                }
                double dist = a.Position.DistanceTo(player);
                // Lejos (> 18 u), a medio ritmo como la fauna (§11): un paso
                // doble cada dos.
                bool far = dist > HalfRateRange && (!a.Dead) && (a.Lead is null);
                if (far && D.IsOdd((_tick + a.Id)))
                {
                    continue;
                }
                if (far && Behind?.Invoke(a.Position) == true && D.Mod(_tick / 2 + a.Id, 4) != 0) continue;
                double h = far ? Step * 2L : Step;
                l.Prev.SetFrom(a.Position);
                if (l.Tied && (a.Dead || dist > Lasso.SnapReach))
                {
                    l.Tied = false;
                    (Snapped ??= new DartList<long>()).Add(a.Id);
                }
                bool follows = (!a.Dead) && (l.Tied || l.Lure.Step(h, dist, speed, l.Species.Eats(food)));
                a.Lead = follows ? (Vector3)(player) : (Vector3)(null);
                a.LeadPace = l.Tied ? 1.0 : 0.7;
                a.Step(h, player, speed, _ground, night: night);
                if (!a.Dead)
                {
                    _collide(a);
                }
                if (a.Dead && a.DyingT > 1.0)
                {
                    (gone ??= new DartList<long>()).Add(a.Id);
                }
            }
        }
        foreach (long id in gone ?? new DartList<long>())
        {
            Live.Remove(id);
        }
    }

    /// <summary>
    /// No atraviesa cercas, piezas, rocas ni árboles (§6.1): se resbala por
    /// el costado, como el viajero.
    /// </summary>
    public void _collide(AnimalAgent a)
    {
        var up = a.Position.Normalized();
        double r = a.Def.Length * a.Size * 0.3;
        var push = World.ObstaclePush(a.Position + (up * r), r);
        if (push is null)
        {
            return;
        }
        double len = a.Position.Length;
        var o3_ = a.Position;
        o3_.Add(push - (up * push.Dot(up)));
        o3_.Normalize();
        o3_.Scale(len);
    }

    /// <summary>Los atados con el lazo.</summary>
    public IEnumerable<FarmWildLive> Tied
    {
        get => Live.Values.Where((FarmWildLive l) => l.Tied && (!l.Leaving));
    }

    /// <summary>Los que te siguen ahora.</summary>
    public IEnumerable<FarmWildLive> Followers
    {
        get => Live.Values.Where((FarmWildLive l) => (!l.Leaving) && (l.Agent.Lead is not null));
    }

    /// <summary>El más cercano a [at] a ≤ [radius] u (más su tamaño), o null.</summary>
    public FarmWildLive Nearest(Vector3 at, double radius)
    {
        FarmWildLive best = default;
        double bd = DartDouble.Infinity;
        foreach (var l in Live.Values)
        {
            var a = l.Agent;
            if (a.Dead || l.Leaving)
            {
                continue;
            }
            double len = a.Def.Length * a.Size;
            var c = a.Position + (a.Position.Normalized() * (len * 0.3));
            double d = c.DistanceTo(at);
            if (d <= radius + len * 0.6 && d < bd)
            {
                bd = d;
                best = l;
            }
        }
        return best;
    }

    /// <summary>Se fue (cazado: [dies] se tumba; cargado o al corral: se desvanece).</summary>
    public void Remove(long id, bool dies = false)
    {
        var l = Live[id];
        if (l is null)
        {
            return;
        }
        if (dies)
        {
            l.Agent.Hit(99L);
        }
        else
        {
            l.Leaving = true;
        }
    }

    /// <summary>
    /// Dibuja a los que están a la vista. Los que tienen cuerpo de
    /// esqueleto ([shownOf] &gt; 0) se funden hacia afuera; [inputs] recibe lo
    /// que lee ese cuerpo (F3a).
    /// </summary>
    public void Draw(FarmBodies b, Vector3 camera, System.Func<long, double> shownOf = null, DartList<FaunaInput> inputs = null)
    {
        double alpha = _acc / Step;
        foreach (var l in Live.Values)
        {
            var a = l.Agent;
            if ((inputs is not null) && (!l.Leaving))
            {
                inputs.Add(FaunaBridge.FromAgent(a, l.Input));
            }
            double k = D.Clamp((double)a.Fade, 0.0, 1.0) * (1L - ((shownOf is { } t4_ ? t4_(a.Id) : default(double?)) ?? 0L));
            if (a.Dead)
            {
                k *= D.Clamp((double)(1L - ((a.DyingT - 0.4) / 0.6)), 0.0, 1.0);
            }
            k = k * k * (3L - 2L * k);
            if (k <= 0.001)
            {
                continue;
            }
            var at = l.Prev + ((a.Position - l.Prev) * alpha);
            if (at.DistanceTo(camera) > 60L)
            {
                continue;
            }
            AnimalRig.Pose(a.Def, len: a.Def.Length * a.Size, speed: a.Speed, gait: a.Gait, headDown: a.HeadDown, alertness: a.Alertness, t: _clock + (D.Mod(a.Id, 97)), @out: l.Poses, lookYaw: a.LookYaw, sleep: a.SleepK, crouch: a.Crouch);
            b.Frame(at, a.Heading);
            (double Pitch, double Roll) tilt = AnimalRig.BodyTilt(a.Def, speed: a.Speed, gait: a.Gait, turnRate: a.TurnRate);
            b.Tilt(tilt.Roll, tilt.Pitch);
            if (a.Dead)
            {
                b.LieDown(a.DyingT / 0.5);
            }
            b.Body(l.Poses, at, a.Def, k, l.Spawn.Shade);
            // Dormido: tres «z» que suben (bolitas claras).
            if (a.Drowsy > 0L)
            {
                var up = at.Normalized();
                for (long i = 0; i < 3; i++)
                {
                    double ph = D.Mod((_clock * 0.6 + ((double)i / 3)), 1L);
                    b.Ball(at + (up * (a.Def.Length * (0.7 + ph * 0.8))) + (a.Heading * (a.Def.Length * 0.2 * ph)), 0.008 + 0.006 * ph, 0xe8f0ffL);
                }
            }
        }
    }
}
