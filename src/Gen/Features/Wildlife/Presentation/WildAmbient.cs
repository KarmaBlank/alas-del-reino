// Traducido de features/wildlife/presentation/wild_ambient.dart.
#nullable disable
namespace Worldloom.Features.Wildlife.Presentation;


/// <summary>
/// Lo que la fauna de ambiente pregunta del mundo y del jugador en cada
/// cuadro (lo arma `WildController`).
/// </summary>
public partial class AmbientFrame
{
    public Vector3 Player = new Vector3(default(Vector3.CtorZero));
    public double PlayerSpeed = 0.0;
    public Vector3 Bird;
    public double BirdSpeed = 0.0;
    public bool Mounted = false;
    public double Night = 0.0;
}

public partial class Ducks
{
    public readonly DartList<Duck> DucksValue;
    public bool Leaving = false;
    /// <summary>Tiempo sin pasar (lejos van a medio ritmo, §13.6).</summary>
    public double Pending = 0.0;

    public Ducks(DartList<Duck> ducks)
    {
        this.DucksValue = ducks;
    }
}

/// <summary>
/// La fauna de ambiente (`pesca_y_cocina.md` §13.2): gorriones, patos,
/// peces que saltan, mariposas y luciérnagas. No se caza ni se guarda;
/// sale por semilla y celda y vive solo cerca del jugador.
/// </summary>
public partial class WildAmbient
{
    /// <summary>La de la partida que se ve (para `--foto-doma`).</summary>
    public static WildAmbient Live;
    public const double FlockRange = 30.0;
    public const double DuckRange = 30.0;
    public const double JumpMin = 6.0;
    public const double JumpMax = 25.0;
    public const long MaxFlocks = 3;
    public const long MaxDucks = 12;
    /// <summary>Más allá, las aves no dibujan pico ni patas (con fundido de 1 u).</summary>
    public const double DetailRange = 18.0;
    /// <summary>Más allá, bandadas posadas y patos van a medio ritmo (§13.6).</summary>
    public const double HalfRateRange = 15.0;
    public static readonly DartList<long> _sparrowColors = DartList<long>.Unmodifiable(new long[] { 0x8a6a4aL, 0xd8c8b0L, 0x3a3028L, 0x6b5440L });
    public static readonly DartList<long> _drakeColors = DartList<long>.Unmodifiable(new long[] { 0x8f8a80L, 0x7a4a36L, 0x2f6b4aL, 0xd8a43aL });
    public static readonly DartList<long> _henColors = DartList<long>.Unmodifiable(new long[] { 0x8a6a4eL, 0xa88a6aL, 0x7a5c42L, 0xc08a3aL });
    public static readonly Vector3 _xAxis = Vector3.Create(1.0, 0.0, 0.0);
    public static readonly Vector3 _zAxis = Vector3.Create(0.0, 0.0, 1.0);
    /// <summary>
    /// Los «plop» mandados al audio (hora, tamaño, ganancia), para las
    /// pruebas (`audio.md` §10.9.5). Guarda los últimos 64.
    /// </summary>
    public readonly DartList<(DartDateTime, double, double)> Plops = new DartList<(DartDateTime, double, double)>();
    public readonly long Seed;
    public readonly SurfaceGrid Grid;
    public readonly WaterGround Ground;
    public readonly double SeaRadius;
    /// <summary>Hábitat del suelo en una dirección unitaria (null: agua o picos).</summary>
    public readonly System.Func<Vector3, AnimalHabitat> HabitatAt;
    public readonly FishJumps Jumps;
    public readonly global::Worldloom.Features.Wildlife.Domain.Insects Insects;
    /// <summary>Los peces a la vista bajo el agua (§13.2.1).</summary>
    public readonly FishShadows Shadows;
    /// <summary>
    /// Los peces vivos de la población cerca (§4.2.15) y el corcho en el
    /// agua (null sin lance). Los pone `WildController`.
    /// </summary>
    public DartList<ShadowSpec> FishSpecs = new DartList<ShadowSpec>();
    public Vector3 FishFocus;
    /// <summary>
    /// Un pez sube a picar en este punto de la superficie (lo pone
    /// `WildController`: un anillo de verdad en el agua).
    /// </summary>
    public System.Action<Vector3> OnRise;
    public readonly DartRandom _rand;
    public double _huntT = 0.0;
    /// <summary>
    /// Para medir en `--foto-nado`: patos cazando ahora, peces comidos,
    /// saltos y anillos desde el arranque.
    /// </summary>
    public long EatenCount = 0;
    /// <summary>
    /// Para medir en `--foto-nado`: patos cazando ahora, peces comidos,
    /// saltos y anillos desde el arranque.
    /// </summary>
    public long JumpCount = 0;
    /// <summary>
    /// Para medir en `--foto-nado`: patos cazando ahora, peces comidos,
    /// saltos y anillos desde el arranque.
    /// </summary>
    public long RiseCount = 0;
    public readonly DartMap<long, SparrowFlock> _flocks = new DartMap<long, SparrowFlock>();
    public readonly DartMap<long, double> _flockPending = new DartMap<long, double>();
    public long _frameNo = 0;
    public readonly DartSet<long> _flockWanted = new DartSet<long>();
    public readonly DartMap<long, Ducks> _ducks = new DartMap<long, Ducks>();
    public Vector3 _cellsAt;
    public double _cellsT = 0.0;
    public double _clock = 0.0;
    public readonly DartList<PartPose> _poses = DartList<PartPose>.Generate(9L, (long _1) => new PartPose());
    public readonly Vector3 _r = new Vector3(default(Vector3.CtorZero));
    public readonly Vector3 _u = new Vector3(default(Vector3.CtorZero));
    public readonly Vector3 _f = new Vector3(default(Vector3.CtorZero));
    public readonly Vector3 _tmp = new Vector3(default(Vector3.CtorZero));
    public readonly Vector3 _tmp2 = new Vector3(default(Vector3.CtorZero));
    private System.Action<Vector3> _riseLate;
    private bool _riseLateSet;
    public System.Action<Vector3> _rise
    {
        get
        {
            if (!_riseLateSet) { _riseLate = _onRise; _riseLateSet = true; }
            return _riseLate;
        }
        set { _riseLate = value; _riseLateSet = true; }
    }
    // Funciones guardadas: sin cierres nuevos en cada cuadro.
    public readonly Vector3 _jumpAround = new Vector3(default(Vector3.CtorZero));
    private System.Func<DartRandom, Vector3> _jumpAtLate;
    private bool _jumpAtLateSet;
    public System.Func<DartRandom, Vector3> _jumpAt
    {
        get
        {
            if (!_jumpAtLateSet) { _jumpAtLate = _jumpNearPlayer; _jumpAtLateSet = true; }
            return _jumpAtLate;
        }
        set { _jumpAtLate = value; _jumpAtLateSet = true; }
    }
    private System.Func<Vector3, double, double, bool, Vector3> _insectAtLate;
    private bool _insectAtLateSet;
    public System.Func<Vector3, double, double, bool, Vector3> _insectAt
    {
        get
        {
            if (!_insectAtLateSet) { _insectAtLate = _insectPoint; _insectAtLateSet = true; }
            return _insectAtLate;
        }
        set { _insectAtLate = value; _insectAtLateSet = true; }
    }

    public WildAmbient(long seed, SurfaceGrid grid, WaterGround ground, double seaRadius, System.Func<Vector3, AnimalHabitat> habitatAt)
    {
        this.Seed = seed;
        this.Grid = grid;
        this.Ground = ground;
        this.SeaRadius = seaRadius;
        this.HabitatAt = habitatAt;
        this.Jumps = new FishJumps(seed ^ 0x1e);
        this.Shadows = new FishShadows(seed ^ 0x5ad);
        this._rand = new DartRandom(seed ^ 0x7a1);
        this.Insects = new global::Worldloom.Features.Wildlife.Domain.Insects(seed ^ 0x1f5);
        Live = this;
    }

    /// <summary>Dónde están los patos vivos (para `--foto-doma`).</summary>
    public DartList<Vector3> DuckSpots
    {
        get => D.Build(new DartList<Vector3>(), l1_ =>
        {
            foreach (var g in _ducks.Values)
            {
                foreach (var d in g.DucksValue)
                {
                    l1_.Add(d.Position);
                }
            }
        });
    }

    /// <summary>
    /// Solo para `--foto-doma`: la celda con patos más cerca de [from], a
    /// &lt; [reach] u (la misma regla que los hace nacer), o null.
    /// </summary>
    public Vector3 DuckWaterNear(Vector3 from, double reach)
    {
        Vector3 best = default;
        double bd = DartDouble.Infinity;
        foreach (var c in Grid.CellsNear(from, reach))
        {
            var probe = Grid.Direction(c, 0.5, 0.5);
            if (!Ground.IsWater(probe))
            {
                continue;
            }
            var s = AmbientSpawner.DucksIn(Seed, c, calm: _calm(probe));
            if (s is null)
            {
                continue;
            }
            var dir = Grid.Direction(c, s.Fu, s.Fv);
            if ((!Ground.IsWater(dir)) || Ground.SurfaceRadius(dir) - Ground.FloorRadius(dir) < 0.3)
            {
                continue;
            }
            var p = dir * Ground.SurfaceRadius(dir);
            double d = p.DistanceTo(from);
            if (d < bd)
            {
                bd = d;
                best = p;
            }
        }
        return best;
    }

    public long HuntingDucks
    {
        get => _ducks.Values.Fold(0L, (long n, Ducks g) => n + g.DucksValue.Where((Duck d) => d.Prey is not null).Length);
    }

    /// <summary>Cuántos hay vivos (para medir).</summary>
    public long BirdCount
    {
        get => _flocks.Values.Fold(0L, (long n, SparrowFlock f) => n + f.Birds.Length) + _ducks.Values.Fold(0L, (long n, Ducks d) => n + d.DucksValue.Length);
    }

    // ── Simulación ─────────────────────────────────────────────────────
    public void Update(double dt, AmbientFrame fr)
    {
        _clock += dt;
        _cellsT -= dt;
        if ((_cellsAt is null) || _cellsAt.DistanceTo(fr.Player) > 4L || _cellsT <= 0L)
        {
            _cellsAt = fr.Player.Clone();
            _cellsT = 2.0;
            _refresh(fr.Player);
        }
        _frameNo++;
        const double far2 = 225.0;
        DartList<long> gone = default;
        _flocks.ForEach((long id, SparrowFlock f) =>
        {
            bool visible = _flockWanted.Contains(id);
            double stepDt = (_flockPending.Get(id) ?? 0.0) + dt;
            if ((f.State == FlockState.Feeding) && f.Spot.DistanceToSquared(fr.Player) > far2 && ((fr.Bird is null) || f.Spot.DistanceToSquared(fr.Bird) > far2) && (((_frameNo + id) & 1) == 1))
            {
                _flockPending[id] = stepDt;
                return;
            }
            _flockPending[id] = 0.0;
            f.Step(stepDt, fr.Player, fr.PlayerSpeed, fr.Bird, fr.Night, Ground, visible: visible);
            if ((!visible) && f.Fade <= 0L)
            {
                (gone ??= new DartList<long>()).Add(id);
            }
        });
        foreach (long id in gone ?? new DartList<long>())
        {
            _flocks.Remove(id);
            _flockPending.RemoveOrNull(id);
        }
        gone = null;
        _ducks.ForEach((long id, Ducks g) =>
        {
            g.Pending += dt;
            if ((!g.Leaving) && (((_frameNo + id) & 1) == 1) && _calmFar(g, fr, far2))
            {
                return;
            }
            double dt2 = g.Pending;
            g.Pending = 0.0;
            bool all = true;
            foreach (var d in g.DucksValue)
            {
                if (g.Leaving)
                {
                    d.Fade -= dt / 0.8;
                    if (d.Fade > 0L)
                    {
                        all = false;
                    }
                    continue;
                }
                all = false;
                d.Step(dt2, fr.Player, fr.PlayerSpeed, fr.Bird, fr.BirdSpeed, fr.Night, Ground, mounted: fr.Mounted);
            }
            if (g.Leaving && all)
            {
                (gone ??= new DartList<long>()).Add(id);
            }
        });
        foreach (long id in gone ?? new DartList<long>())
        {
            _ducks.Remove(id);
        }
        // Más saltos al amanecer y al atardecer.
        double dusk = D.Clamp((double)(1L - System.Math.Abs((fr.Night - 0.5)) * 2L), 0.0, 1.0);
        _jumpAround.SetFrom(fr.Player);
        Shadows.Step(dt, fr.Player, FishFocus, FishSpecs, Ground, _rise);
        _hunt(dt);
        Jumps.Step(dt, _jumpAt, dusk);
        Insects.Step(dt, fr.Player, fr.Night, Ground, _insectAt);
    }

    public void _onRise(Vector3 at)
    {
        RiseCount++;
        if (OnRise is { } t2_) t2_(at);
    }

    /// <summary>
    /// Los patos cazan (§13.2.1): cada segundo, uno que nada tranquilo y
    /// ve una sombra a &lt; 3 u va por ella (40 %); al zambullirse encima, el
    /// pez se va con una salpicadura.
    /// </summary>
    public void _hunt(double dt)
    {
        _huntT -= dt;
        bool look = _huntT <= 0L;
        if (look)
        {
            _huntT = 1.0;
        }
        foreach (var g in _ducks.Values)
        {
            if (g.Leaving)
            {
                continue;
            }
            foreach (var d in g.DucksValue)
            {
                if (d.Caught)
                {
                    d.Caught = false;
                    var f2 = Shadows.Nearest(d.Position, 0.6);
                    if (f2 is not null)
                    {
                        f2.Eaten = true;
                        EatenCount++;
                        var o3_ = _tmp;
                        o3_.SetFrom(d.Position);
                        o3_.Normalize();
                        Jumps.Splash(d.Position, _tmp, 0.7);
                    }
                    continue;
                }
                var p = d.Prey;
                if (p is not null)
                {
                    // El pez se fue (comido o lejos): deja de cazar.
                    if (!Shadows.Fish.Any((ShadowFish f2) => D.Identical(f2.Position, p) && f2.Active && (!f2.Eaten)))
                    {
                        d.Prey = null;
                    }
                    continue;
                }
                if ((!look) || (d.State != DuckState.Paddle) || d.Fade < 1L)
                {
                    continue;
                }
                var f = Shadows.Nearest(d.Position, 3.0);
                if ((f is not null) && _rand.NextDouble() < 0.4)
                {
                    d.Prey = f.Position;
                }
            }
        }
    }

    /// <summary>El grupo está lejos del jugador y del ave y ninguno vuela.</summary>
    public static bool _calmFar(Ducks g, AmbientFrame fr, double far2)
    {
        foreach (var d in g.DucksValue)
        {
            if ((d.State == DuckState.Fly) || d.Position.DistanceToSquared(fr.Player) <= far2)
            {
                return false;
            }
            var b = fr.Bird;
            if ((b is not null) && d.Position.DistanceToSquared(b) <= far2)
            {
                return false;
            }
        }
        return true;
    }

    public void _refresh(Vector3 player)
    {
        // Bandadas: las 3 celdas más cercanas que tengan.
        DartList<(double, long, AmbientGroupSpawn, SurfaceCell)> cands = new DartList<(double, long, AmbientGroupSpawn, SurfaceCell)>();
        foreach (var c in Grid.CellsNear(player, FlockRange))
        {
            var center = Grid.Direction(c, 0.5, 0.5, _tmp);
            var s = AmbientSpawner.FlockIn(Seed, c, HabitatAt(center));
            if (s is null)
            {
                continue;
            }
            var d = Grid.Direction(c, s.Fu, s.Fv, _tmp2);
            if (Ground.IsWater(d))
            {
                continue;
            }
            double dist = d.Scaled(SeaRadius).DistanceTo(player);
            if (dist > FlockRange)
            {
                continue;
            }
            cands.Add((dist, s.Id, s, c));
        }
        cands.Sort(((double, long, AmbientGroupSpawn, SurfaceCell) a, (double, long, AmbientGroupSpawn, SurfaceCell) b) => D.Compare(a.Item1, b.Item1));
        var o4_ = _flockWanted;
        o4_.Clear();
        o4_.AddAll(cands.Take(MaxFlocks).Map(((double, long, AmbientGroupSpawn, SurfaceCell) e) => e.Item2));
        foreach (var it5_ in cands.Take(MaxFlocks))
        {
            long id = it5_.Item2;
            var s = it5_.Item3;
            var c = it5_.Item4;
            if (_flocks.ContainsKey(id))
            {
                continue;
            }
            var dir = Grid.Direction(c, s.Fu, s.Fv);
            var home = dir * Ground.FloorRadius(dir);
            _flocks[id] = new SparrowFlock(id: id, home: home, count: s.Count, seed: s.Seed);
        }
        // Patos: celdas de agua dulce o bahía, hasta 12.
        var want = new DartSet<long>();
        long total = 0;
        foreach (var g in _ducks.Values)
        {
            if (!g.Leaving)
            {
                total += g.DucksValue.Length;
            }
        }
        var cells = Grid.CellsNear(player, DuckRange);
        cells.Sort((SurfaceCell a, SurfaceCell b) => D.Compare(Grid.Direction(a, 0.5, 0.5).DistanceTo(player.Normalized()), Grid.Direction(b, 0.5, 0.5).DistanceTo(player.Normalized())));
        foreach (var c in cells)
        {
            var probe = Grid.Direction(c, 0.5, 0.5, _tmp);
            if (!Ground.IsWater(probe))
            {
                continue;
            }
            var s = AmbientSpawner.DucksIn(Seed, c, calm: _calm(probe));
            if (s is null)
            {
                continue;
            }
            var dir = Grid.Direction(c, s.Fu, s.Fv);
            if ((!Ground.IsWater(dir)) || Ground.SurfaceRadius(dir) - Ground.FloorRadius(dir) < 0.3)
            {
                continue;
            }
            if (dir.Scaled(SeaRadius).DistanceTo(player) > DuckRange)
            {
                continue;
            }
            want.Add(s.Id);
            if (_ducks.ContainsKey(s.Id))
            {
                _ducks[s.Id].Leaving = false;
                continue;
            }
            if (total + s.Count > MaxDucks)
            {
                continue;
            }
            var rand = new DartRandom(s.Seed);
            DartList<Duck> list = new DartList<Duck>();
            var up = dir.Normalized();
            _anyTangent(up, _r);
            up.CrossInto(_r, _f);
            for (long k = 0; k < s.Count; k++)
            {
                var p = dir.Clone();
                p.Scale(SeaRadius);
                p.AddScaled(_r, (rand.NextDouble() * 2L - 1L) * 1.2);
                p.AddScaled(_f, (rand.NextDouble() * 2L - 1L) * 1.2);
                var pd = p.Normalized();
                if (!Ground.IsWater(pd))
                {
                    continue;
                }
                list.Add(new Duck(id: s.Id + k, home: pd * Ground.SurfaceRadius(pd), seed: rand.NextInt(D.Shl(1L, 30))));
            }
            if (list.IsEmpty)
            {
                continue;
            }
            total += list.Length;
            _ducks[s.Id] = new Ducks(list);
        }
        _ducks.ForEach((long id, Ducks g) =>
        {
            if (!want.Contains(id))
            {
                g.Leaving = true;
            }
        });
    }

    /// <summary>Agua dulce o bahía (no mar abierto).</summary>
    public bool _calm(Vector3 dir)
    {
        return _calmAt(Ground.SurfaceRadius(dir), Ground.FloorRadius(dir));
    }

    public bool _calmAt(double surf, double floor)
    {
        var w = FishCatalog.WaterOf(surfaceAboveSea: surf - SeaRadius, depth: surf - floor);
        return (w == FishWater.Fresh) || (w == FishWater.Bay);
    }

    // La mitad de los saltos sale de una sombra que se ve (§13.2.1).
    public Vector3 _jumpNearPlayer(DartRandom r)
    {
        var p = _jumpFrom(r);
        if (p is not null)
        {
            JumpCount++;
        }
        return p;
    }

    public Vector3 _jumpFrom(DartRandom r)
    {
        if (r.NextDouble() < 0.5)
        {
            var live = Shadows.Fish.Where((ShadowFish f) => f.Active && (!f.Eaten) && f.Fade >= 1L);
            if (live.IsNotEmpty)
            {
                var f = live.ElementAt(r.NextInt(live.Length));
                var up = f.Position.Normalized();
                up.Scale(Ground.SurfaceRadius(up));
                return up;
            }
        }
        return _jumpPoint(_jumpAround, r);
    }

    public Vector3 _jumpPoint(Vector3 player, DartRandom r, double min = 6.0, double max = 25.0)
    {
        var up = player.Normalized();
        _anyTangent(up, _r);
        up.CrossInto(_r, _f);
        for (long tries = 0; tries < 4; tries++)
        {
            double a = r.NextDouble() * 2L * System.Math.PI;
            double d = min + (max - min) * r.NextDouble();
            var p = player.Clone();
            p.AddScaled(_r, System.Math.Cos(a) * d);
            p.AddScaled(_f, System.Math.Sin(a) * d);
            p.Normalize();
            if (!Ground.IsWater(p))
            {
                continue;
            }
            double surf = Ground.SurfaceRadius(p);
            double floor = Ground.FloorRadius(p);
            if (surf - floor < 0.5 || (!_calmAt(surf, floor)))
            {
                continue;
            }
            p.Scale(surf);
            return p;
        }
        return null;
    }

    public Vector3 _insectPoint(Vector3 around, double dist, double angle, bool butterfly)
    {
        var up = around.Normalized();
        _anyTangent(up, _r);
        up.CrossInto(_r, _f);
        var p = around.Clone();
        p.AddScaled(_r, System.Math.Cos(angle) * dist);
        p.AddScaled(_f, System.Math.Sin(angle) * dist);
        p.Normalize();
        if (Ground.IsWater(p))
        {
            return null;
        }
        var h = HabitatAt(p);
        bool ok = butterfly ? (h == AnimalHabitat.Meadow) || (h == AnimalHabitat.Edge) : (h == AnimalHabitat.Meadow) || (h == AnimalHabitat.Edge) || (h == AnimalHabitat.Forest);
        if (!ok)
        {
            return null;
        }
        p.Scale(Ground.FloorRadius(p));
        return p;
    }

    /// <summary>
    /// Gorriones y patos a [land] (con sombra); mariposas, peces que saltan
    /// y salpicaduras a [water]; luciérnagas a [glow].
    /// Salpicadura de la pesca (`pesca_y_cocina.md` §4.2.3), en la misma
    /// tanda que las de los peces que saltan.
    /// </summary>
    public void Splash(Vector3 at, Vector3 up, double size)
    {
        Jumps.Splash(at, up, size);
    }

    public void Draw(PartBatch land, PartBatch water, PartBatch glow, Vector3 eye)
    {
        foreach (var f in _flocks.Values)
        {
            if (f.Fade <= 0.001)
            {
                continue;
            }
            double k = _smooth(f.Fade);
            foreach (var b in f.Birds)
            {
                double dist = b.Position.DistanceTo(eye);
                double flyK = b.OnGround ? 0.0 : 1.0;
                AmbientRig.SparrowPose(f.Length, b.Wing.Value, flyK, b.Peck, b.Hop, _clock + b.Seed, _poses);
                var o6_ = _u;
                o6_.SetFrom(b.Position);
                o6_.Normalize();
                if (b.OnGround || b.Velocity.Length2 < 1e-6)
                {
                    _f.SetFrom(b.Heading);
                }
                else
                {
                    var o7_ = _f;
                    o7_.SetFrom(b.Velocity);
                    o7_.Normalize();
                    // Arriba perpendicular al vuelo (cabecea al subir y bajar).
                    _u.AddScaled(_f, -_u.Dot(_f));
                    if (_u.Length2 < 1e-8)
                    {
                        _u.SetFrom(b.Position.Normalized());
                    }
                    _u.Normalize();
                }
                _basis();
                if (!b.OnGround)
                {
                    _bank(b.TurnRate * 0.12);
                }
                _drawParts(land, AmbientRig.SparrowParts, AmbientRig.SparrowDetail, b.Position, k, dist, _sparrowColors, 1.0);
            }
        }
        foreach (var g in _ducks.Values)
        {
            foreach (var d in g.DucksValue)
            {
                if (d.Fade <= 0.001)
                {
                    continue;
                }
                double dist = d.Position.DistanceTo(eye);
                double flyK = (d.State == DuckState.Fly) ? System.Math.Min(1.0, d.Height * 4L) : 0.0;
                AmbientRig.DuckPose(d.Length, d.Wing.Value, flyK, d.SleepK, d.Paddle, _clock + (D.Mod(d.Id, 53)), _poses);
                var o8_ = _u;
                o8_.SetFrom(d.Position);
                o8_.Normalize();
                _f.SetFrom(d.Heading);
                _basis();
                // Zambullida: la nariz abajo y la cola arriba; vuelo: un poco
                // inclinado en las curvas.
                _pitch(d.DabbleK * 1.25);
                _bank(d.TurnRate * 0.1 * flyK);
                _drawParts(land, AmbientRig.DuckParts, AmbientRig.DuckDetail, d.Position, _smooth(d.Fade), dist, d.Drake ? _drakeColors : _henColors, d.Shade);
            }
        }
        foreach (var b in Insects.Butterflies)
        {
            if ((!b.Alive) || b.Fade <= 0.001)
            {
                continue;
            }
            AmbientRig.ButterflyPose(0.05, b.Flap, b.RestFor >= 0L, _poses);
            var o9_ = _u;
            o9_.SetFrom(b.Position);
            o9_.Normalize();
            _f.SetFrom(b.Heading);
            _basis();
            double k = _smooth(b.Fade);
            for (long i = 0; i < AmbientRig.ButterflyParts; i++)
            {
                var p = _poses[i];
                water.Part(p, b.Position, _r, _u, _f, k, (p.Slot == 0) ? b.Color : 0x2e2620L, 1.0);
            }
        }
        // Las sombras: el mismo pez del cardumen, oscuro, bajo el agua; el
        // agua las tiñe y las tuerce como al fondo.
        foreach (var sh in Shadows.Fish)
        {
            if ((!sh.Active) || sh.Held || sh.Fade <= 0.001)
            {
                continue;
            }
            var o10_ = _u;
            o10_.SetFrom(sh.Position);
            o10_.Normalize();
            _f.SetFrom(sh.Heading);
            _f.CrossInto(_u, _r);
            _r.Negate();
            AnimalRig.FishPose(sh.Length, sh.Phase, 0.5, _poses);
            double k = _smooth(sh.Fade);
            for (long i = 0; i < 3; i++)
            {
                water.Part(_poses[i], sh.Position, _r, _u, _f, k, sh.Color, 1.0);
            }
        }
        foreach (var j in Jumps.Jumps)
        {
            if (!j.Active)
            {
                continue;
            }
            j.At(j.U, _tmp, _f);
            _u.SetFrom(j.Up);
            _u.AddScaled(_f, -_u.Dot(_f));
            if (_u.Length2 < 1e-8)
            {
                continue;
            }
            _u.Normalize();
            _f.CrossInto(_u, _r);
            _r.Negate();
            AnimalRig.FishPose(j.Length, j.T * 3L, 1.0, _poses);
            for (long i = 0; i < 3; i++)
            {
                var p = _poses[i];
                water.Part(p, _tmp, _r, _u, _f, 1.0, (p.Slot == 0) ? j.Color : 0xd8dde0L, 1.0);
            }
        }
        foreach (var s in Jumps.Splashes)
        {
            if (!s.Active)
            {
                continue;
            }
            _drawSplash(water, s);
        }
        foreach (var f in Insects.Fireflies)
        {
            if ((!f.Alive) || f.Fade <= 0.001)
            {
                continue;
            }
            double g = f.Glow * _smooth(f.Fade);
            if (g < 0.02)
            {
                continue;
            }
            var p = _poses[0];
            p.X = 0.0;
            p.Y = 0.0;
            p.Z = 0.0;
            p.Yaw = 0.0;
            p.Pitch = 0.0;
            p.Roll = 0.0;
            p.Sx = 0.008 + 0.004 * g;
            p.Sy = 0.008 + 0.004 * g;
            p.Sz = 0.008 + 0.004 * g;
            var o11_ = _u;
            o11_.SetFrom(f.Position);
            o11_.Normalize();
            _anyTangent(_u, _f);
            _basis();
            // Brillo sobre 1 para que el bloom lo haga resplandecer.
            glow.Part(p, f.Position, _r, _u, _f, 1.0, 0xd8f070L, 0.3 + 5L * g);
        }
    }

    public void _drawSplash(PartBatch water, global::Worldloom.Features.Wildlife.Domain.Splash s)
    {
        double t = s.T / global::Worldloom.Features.Wildlife.Domain.Splash.Duration;
        _u.SetFrom(s.Up);
        _anyTangent(_u, _f);
        _basis();
        // Espuma: un disco que crece y se hunde (el agua lo va tapando).
        var p = _poses[0];
        p.X = 0.0;
        p.Y = (-0.03) * t;
        p.Z = 0.0;
        p.Yaw = 0.0;
        p.Pitch = 0.0;
        p.Roll = 0.0;
        p.Sx = (0.03 + 0.15 * t) * s.Size;
        p.Sy = 0.006;
        p.Sz = (0.03 + 0.15 * t) * s.Size;
        p.Slot = 0L;
        water.Part(p, s.At, _r, _u, _f, 1.0, 0xeef4f4L, 1.0);
        // Gotas que saltan y caen.
        if (t > 0.7)
        {
            return;
        }
        double tt = s.T;
        for (long k = 0; k < 4; k++)
        {
            double a = ((k * System.Math.PI) / 2L) + s.Size;
            double h = 1.2 * tt - 4.9 * tt * tt;
            if (h < (-0.02))
            {
                continue;
            }
            p.X = System.Math.Cos(a) * 0.25 * tt * s.Size;
            p.Y = h * s.Size;
            p.Z = System.Math.Sin(a) * 0.25 * tt * s.Size;
            p.Sx = 0.008;
            p.Sy = 0.008;
            p.Sz = 0.008;
            water.Part(p, s.At, _r, _u, _f, 1.0, 0xf4f8f8L, 1.0);
        }
    }

    public void _drawParts(PartBatch b, long count, long detail, Vector3 at, double k, double dist, DartList<long> colors, double shade)
    {
        double detailK = D.Clamp((double)(DetailRange + 1L - dist), 0.0, 1.0);
        for (long i = 0; i < count; i++)
        {
            double kk = k;
            if (i >= count - detail)
            {
                if (detailK <= 0L)
                {
                    continue;
                }
                kk *= detailK;
            }
            var p = _poses[i];
            b.Part(p, at, _r, _u, _f, kk, colors[p.Slot], shade);
        }
    }

    /// <summary>Derecha a partir de arriba y adelante; adelante queda perpendicular.</summary>
    public void _basis()
    {
        _f.AddScaled(_u, -_f.Dot(_u));
        if (_f.Length2 < 1e-10)
        {
            _anyTangent(_u, _f);
        }
        _f.Normalize();
        _u.CrossInto(_f, _r);
    }

    /// <summary>Gira la base alrededor de adelante (+ baja el lado derecho).</summary>
    public void _bank(double roll)
    {
        if (roll == 0)
        {
            return;
        }
        double c = System.Math.Cos(roll);
        double s = System.Math.Sin(roll);
        var o12_ = _tmp2;
        o12_.SetFrom(_u);
        o12_.Scale(c);
        o12_.AddScaled(_r, s);
        var o13_ = _r;
        o13_.Scale(c);
        o13_.AddScaled(_u, -s);
        _u.SetFrom(_tmp2);
    }

    /// <summary>Gira la base alrededor de la derecha (+ baja la nariz).</summary>
    public void _pitch(double a)
    {
        if (a == 0)
        {
            return;
        }
        double c = System.Math.Cos(a);
        double s = System.Math.Sin(a);
        var o14_ = _tmp2;
        o14_.SetFrom(_u);
        o14_.Scale(c);
        o14_.AddScaled(_f, s);
        var o15_ = _f;
        o15_.Scale(c);
        o15_.AddScaled(_u, -s);
        _u.SetFrom(_tmp2);
    }

    public static void _anyTangent(Vector3 up, Vector3 @out)
    {
        up.CrossInto((System.Math.Abs(up.X) < 0.9) ? _xAxis : _zAxis, @out);
        @out.Normalize();
    }

    public static double _smooth(double k)
    {
        return k * k * (3L - 2L * k);
    }
}
