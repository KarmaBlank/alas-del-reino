// Traducido de features/liquid/presentation/liquid_controller.dart.
#nullable disable
namespace Worldloom.Features.Liquid.Presentation;
using Inventory = global::Worldloom.Features.Inventory.Domain.Inventory;


/// <summary>
/// El agua líquida por celdas (`water.md` §12): canales desde un lago o
/// un río, laguitos, cascadas, el balde y la corriente que arrastra.
///
/// - [sim] (dominio) mueve el agua a 10 Hz con ≤ 300 celdas y ≤ 0,6 ms
///   por cuadro.
/// - Picar o poner (de cualquiera, por coop también) despierta el agua de
///   al lado ([DigController.cellListeners]).
/// - Los trozos con agua se piden como voxels y se dibujan con
///   `liquid.fmat` a menos de [_drawRange] u.
/// - La física nada en el agua honda (`PlanetFlightWorld.liquidSurface`)
///   y la corriente arrastra al viajero y a los objetos tirados.
/// - Guarda el anfitrión; en coop manda los trozos que cambiaron.
///
/// API (`water.md` §12.9): [levelAt], [pour], [take], [currentAt],
/// [isWet], [cellAt].
/// </summary>
public partial class LiquidController
{
    /// <summary>Hondura mínima para nadar (u).</summary>
    public const double _swimDepth = 0.25;
    // ── Mallas (`water.md` §12.6) ─────────────────────────────────────
    public const double _drawRange = 120.0;
    public readonly WorldGame Game;
    public readonly CoopController Coop;
    public readonly CampController Camp;
    public readonly DigController Dig;
    public readonly CampStore _store;
    public readonly Node Root = new Node(name: "agua-celdas");
    /// <summary>Los chorros del balde (`water.md` §12.12).</summary>
    private PourStreams _streamsLate;
    private bool _streamsLateSet;
    public PourStreams _streams
    {
        get
        {
            if (!_streamsLateSet) { _streamsLate = new PourStreams(Root); _streamsLateSet = true; }
            return _streamsLate;
        }
        set { _streamsLate = value; _streamsLateSet = true; }
    }
    /// <summary>La tierra mojada donde cayó el agua (`water.md` §12.12).</summary>
    private WetPatches _wetLate;
    private bool _wetLateSet;
    public WetPatches _wet
    {
        get
        {
            if (!_wetLateSet) { _wetLate = new WetPatches(Root); _wetLateSet = true; }
            return _wetLate;
        }
        set { _wetLate = value; _wetLateSet = true; }
    }
    public double _dripAt = 0.0;
    /// <summary>
    /// Un triángulo sin área frente a la cámara: compila el material al
    /// cargar (no al primer balde).
    /// </summary>
    public readonly Node _warm = D.Also(new Node(name: "agua-celdas-calentar"), o1_ =>
    {
        o1_.ShadowCastingMode = ShadowCastingMode.Off;
        o1_.Layers = RenderLayers.Clouds;
    });
    public PreprocessedMaterial _material;
    public PlanetLiquidTerrain _terrain;
    public LiquidSim _sim;
    public long? _seed;
    public double _clock = 0.0;
    public double _saveAt = 0.0;
    public double _netAt = 0.0;
    public double _wantAt = -10.0;
    public double _nearAt = 0.0;
    public double _sleepAt = 0.0;
    public double _splashAt = 0.0;
    public bool _dirty = false;
    public bool _askedWorld = false;
    public readonly DartSet<long> _netDirty = new DartSet<long>();
    public readonly DartSet<long> _meshDirty = new DartSet<long>();
    /// <summary>Si este mundo es del jugador (`coop.md` §9).</summary>
    public WorldOwner _owner;
    // ── Cerca de algún jugador (lo lejano duerme) ──────────────────────
    public readonly DartMap<long, bool> _nearChunks = new DartMap<long, bool>();
    // ── Física: nadar en el agua honda (`water.md` §12.5) ─────────────
    public object _worldOf;
    private System.Func<Vector3, double?> _surfaceFnLate;
    private bool _surfaceFnLateSet;
    public System.Func<Vector3, double?> _surfaceFn
    {
        get
        {
            if (!_surfaceFnLateSet) { _surfaceFnLate = _surface; _surfaceFnLateSet = true; }
            return _surfaceFnLate;
        }
        set { _surfaceFnLate = value; _surfaceFnLateSet = true; }
    }
    public readonly DartMap<long, double?> _surfaceCache = new DartMap<long, double?>();
    public long _surfaceTick = -1;
    /// <summary>
    /// La corriente del agua natural (ríos) en un punto, si alguien la
    /// pone (el planeta o el clima); sin ella el mar, los lagos y los ríos
    /// están quietos y lo que flota solo se mece.
    /// </summary>
    public System.Func<Vector3, Vector3> NaturalCurrent;
    public RiverCurrent _riverCurrent;
    /// <summary>El viento de un Soplo sobre el agua (`balsa_y_viento.md` §5), o null.</summary>
    public System.Func<Vector3, Vector3> Blow;
    /// <summary>Los sueltos que están en el agua (por id), a paso fijo.</summary>
    public readonly DartMap<long, FloatBody> _floats = new DartMap<long, FloatBody>();
    private global::Worldloom.Features.Liquid.Domain.FloatWater _floatWaterLate;
    private bool _floatWaterLateSet;
    public global::Worldloom.Features.Liquid.Domain.FloatWater _floatWater
    {
        get
        {
            if (!_floatWaterLateSet) { _floatWaterLate = new LiquidFloatWater(this); _floatWaterLateSet = true; }
            return _floatWaterLate;
        }
        set { _floatWaterLate = value; _floatWaterLateSet = true; }
    }
    public double _floatAcc = 0.0;
    public double _floatSentAt = 0.0;
    public readonly DartMap<long, LiquidNode> _nodes = new DartMap<long, LiquidNode>();
    /// <summary>
    /// `--foto-balde` (`water.md` §12.12): en los pasos «…echa» se echa de
    /// verdad (el chorro queda a media caída para la foto); en «canal…» y
    /// «rio…», la escena del canal y la del río (§12.13).
    /// </summary>
    public string _photoStep;
    private PhotoScene _sceneLate;
    private bool _sceneLateSet;
    public PhotoScene _scene
    {
        get
        {
            if (!_sceneLateSet) { _sceneLate = new PhotoScene(this); _sceneLateSet = true; }
            return _sceneLate;
        }
        set { _sceneLate = value; _sceneLateSet = true; }
    }

    public LiquidController(WorldGame game, CoopController coop, CampController camp, DigController dig, CampStore store = null)
    {
        this.Game = game;
        this.Coop = coop;
        this.Camp = camp;
        this.Dig = dig;
        this._store = store ?? new CampStore();
        Root.Add(_warm);
        Game.Scene.Add(Root);
        MaterialRegistryLib.LoadFmatMaterial("assets/materials/liquid.fmat").Then((PreprocessedMaterial m) =>
        {
            _material = m;
            _warm.Mesh = new Mesh(MeshGeometry.FromArrays(positions: DartTyped.Float32ListFromList(DartList<double>.Of(new double[] { -1.0, 0.0, 0.0, 1.0, 0.0, 0.0, 0.0, 0.0, 0.0 })), normals: DartTyped.Float32ListFromList(DartList<double>.Of(new double[] { 0.0, 1.0, 0.0, 0.0, 1.0, 0.0, 0.0, 1.0, 0.0 })), colors: DartTyped.Float32ListFromList(DartList<double>.Filled(12L, 0.5)), indices: D.Wide(DartTyped.Uint32ListFromList(DartList<long>.Of(new long[] { 0L, 1L, 2L }))), retainCpuData: false), m);
        });
        Dig.CellListeners.Add(_onCell);
        System.Func<ItemStack, bool> prevUse = Camp.OnUse;
        Camp.OnUse = (ItemStack hand) => _use(hand) || ((prevUse is { } t2_ ? t2_(hand) : default(bool?)) ?? false);
        Camp.FrameHooks.Add(_frame);
        _owner = new WorldOwner(Coop.Gate, () =>
        {
            if (_dirty)
            {
                _save();
            }
        });
        System.Action<long, DartMap<string, object>> prevGame = Coop.OnGame;
        Coop.OnGame = (long from, DartMap<string, object> data) =>
        {
            if (!_onGame(from, data))
            {
                if (prevGame is { } t3_) t3_(from, data);
            }
        };
    }

    /// <summary>La simulación (null hasta que hay planeta).</summary>
    public LiquidSim Sim
    {
        get => _sim;
    }

    public double _radius
    {
        get => Game.FlightWorld.Sampler.Config.Radius;
    }

    /// <summary>La celda del punto [p] del mundo.</summary>
    public long CellAt(Vector3 p)
    {
        double r = p.Length;
        return VoxelGrid.CellKey(VoxelGrid.ColumnAt(p / r), VoxelGrid.LayerAt(_radius, r));
    }

    /// <summary>Nivel de la celda 0..64 (64 en el mar, un río o un lago).</summary>
    public long LevelAt(long cell)
    {
        return (_sim is { } t4_ ? t4_.LevelAt(cell) : default(long?)) ?? 0;
    }

    /// <summary>Echa [amount] en la celda de aire [cell]; devuelve lo que cupo.</summary>
    public long Pour(long cell, long amount)
    {
        var s = _sim;
        if (s is null)
        {
            return 0;
        }
        long n = s.Pour(cell, amount);
        if (n > 0)
        {
            _dirty = true;
        }
        return n;
    }

    /// <summary>Saca hasta [amount] de [cell] y sus vecinas; devuelve lo que sacó.</summary>
    public long Take(long cell, long amount)
    {
        var s = _sim;
        if (s is null)
        {
            return 0;
        }
        long n = s.Take(cell, amount);
        if (n > 0)
        {
            _dirty = true;
        }
        return n;
    }

    /// <summary>Velocidad del agua de celdas en [p] (u/s, mundo); cero fuera.</summary>
    public Vector3 CurrentAt(Vector3 p)
    {
        var s = _sim;
        if ((s is null) || (s.Length == 0))
        {
            return new Vector3(default(Vector3.CtorZero));
        }
        long c = CellAt(p);
        var v = s.CurrentOf(c, _radius);
        if (v.Length2 == 0)
        {
            long? b = LiquidSim.Below(c);
            if (b is not null)
            {
                v = s.CurrentOf(b.Value, _radius);
            }
        }
        return v;
    }

    /// <summary>Si hay agua (de celdas o natural) en [p].</summary>
    public bool IsWet(Vector3 p)
    {
        if (LevelAt(CellAt(p)) > 0)
        {
            return true;
        }
        var d = p.Normalized();
        var w = Game.FlightWorld;
        return w.IsWater(d) && p.Length < w.SurfaceRadius(d);
    }

    /// <summary>
    /// Lo que dice el aviso con el balde en la mano según lo que miras
    /// (null: no lleva balde). Lo muestra la granja en su aviso, que sabe
    /// si miras huerta (`granja.md` §4.4).
    /// </summary>
    public string BucketHint()
    {
        var id = (Camp.InHand is { } t5_ ? t5_.Id : default(string));
        if ((id != LiquidItems.Balde) && (id != LiquidItems.BaldeAgua))
        {
            return null;
        }
        bool full = id == LiquidItems.BaldeAgua;
        return BucketRules.Hint(full: full, aim: _aimKind(_aim(), full: full));
    }

    /// <summary>
    /// El balde lleno se volcó en la huerta (lo llama la granja): se
    /// inclina al echar (`combate.md` §18.28) y queda vacío en la mano.
    /// </summary>
    public void Emptied()
    {
        Camp.PourHeld();
        (Vector3 At, long Before, long Cell, bool Far, bool Natural, bool Water)? hit = _aim();
        if (hit is not null)
        {
            _pourStream(hit.Value.At, () =>
            {
            });
        }
        _swapHand(LiquidItems.Balde);
    }

    public BucketAim _aimKind((Vector3 At, long Before, long Cell, bool Far, bool Natural, bool Water)? hit, bool full = false)
    {
        if (hit is null)
        {
            return BucketAim.None;
        }
        if (hit.Value.Water)
        {
            // Lleno, al mar o al lago se tira desde la orilla.
            if (full && hit.Value.Natural)
            {
                return BucketAim.NaturalWater;
            }
            if (hit.Value.Far)
            {
                return BucketAim.FarWater;
            }
            if (hit.Value.Natural)
            {
                return BucketAim.NaturalWater;
            }
            var s = _sim;
            long n = (s is null) ? 0L : s.Reachable(hit.Value.Cell, LiquidItems.MinTake);
            return (n < LiquidItems.MinTake) ? BucketAim.FewWater : BucketAim.CellWater;
        }
        if (hit.Value.Far || hit.Value.Before < 0)
        {
            return BucketAim.None;
        }
        return BucketAim.Ground;
    }

    // ── Cuadro ─────────────────────────────────────────────────────────
    public void _frame(double dt)
    {
        dt = Game.Held(dt);
        _clock += dt;
        long? seed = Game.PlanetSeed;
        if (seed is null)
        {
            return;
        }
        if (seed.Value != _seed)
        {
            _loadPlanet(seed.Value);
        }
        var s = _sim;
        var t = _terrain;
        if ((s is null) || (t is null))
        {
            return;
        }
        _hookWorld();
        _askWorld();
        t.BeginFrame();
        s.Update(dt);
        var changed = s.TakeChanged();
        if (changed.IsNotEmpty)
        {
            _dirty = true;
            _meshDirty.AddAll(changed);
            _netDirty.AddAll(changed);
        }
        var me = Game.LocalState.Rider.Position;
        if (_clock - _nearAt > 1L)
        {
            _nearAt = _clock;
            _nearChunks.Clear();
        }
        if (_clock - _sleepAt > 2L)
        {
            _sleepAt = _clock;
            s.WakeSleeping();
        }
        if (_clock - _wantAt > 1L && s.Length > 0)
        {
            _wantAt = _clock;
            Dig.WantChunks(D.Build(new DartList<long>(), l6_ =>
            {
                foreach (long k in s.Chunks)
                {
                    if (_chunkCenter(k).DistanceTo(me) < 90L)
                    {
                        l6_.Add(k);
                    }
                }
            }));
        }
        _syncMeshes();
        _stepStreams(dt);
        _drag(dt);
        _floatDrops(dt);
        _splashes();
        _placeWarm();
        if (_material is { } t7_) t7_.Parameters.SetFloat("time", D.Mod(_clock, 1000L));
        // Los anillos de lo que toca el agua (`water.md` §11) también aquí.
        var m = _material;
        if (m is not null)
        {
            Game.RippleUniforms.ApplyTo(m);
        }
        _sendChunks();
        if (_dirty && _clock - _saveAt > 10L)
        {
            _saveAt = _clock;
            _save();
        }
    }

    public void _loadPlanet(long seed)
    {
        if ((_seed is not null) && _dirty)
        {
            _save();
        }
        _seed = seed;
        _owner.Loaded(seed);
        foreach (var n in _nodes.Values)
        {
            Root.Remove(n.Node);
        }
        _nodes.Clear();
        _meshDirty.Clear();
        _netDirty.Clear();
        var terrain = new PlanetLiquidTerrain(Game.FlightWorld.Sampler, Dig.Edits.At);
        var sim = new LiquidSim(terrain);
        sim.IsNear = _isNear;
        _terrain = terrain;
        _sim = sim;
        // Los ríos de la semilla corren (`water.md` §12.13): lo que flota
        // sigue su cauce. Si otra sesión puso su corriente, manda la suya.
        if ((NaturalCurrent is null) || (_riverCurrent is not null))
        {
            var river = new RiverCurrent(Game.FlightWorld.Sampler);
            _riverCurrent = river;
            NaturalCurrent = river.At;
        }
        var d = _store.ReadJson(DartList<string>.Of(new string[] { "mundos", $"{seed}", "agua.json" }));
        var s = Coop.Session;
        if ((d is not null) && _owner.Mine && ((s is null) || s.IsHost))
        {
            sim.LoadJson(d);
        }
        _askedWorld = false;
        _worldOf = null;
        _dirty = false;
    }

    public void _save()
    {
        long? seed = _seed;
        var sim = _sim;
        if ((seed is null) || (sim is null) || (!_owner.Mine))
        {
            return;
        }
        var s = Coop.Session;
        if ((s is not null) && (!s.IsHost))
        {
            return;
        }
        // guarda quien manda
        _dirty = false;
        _store.WriteJson(DartList<string>.Of(new string[] { "mundos", $"{seed.Value}", "agua.json" }), sim.ToJson());
    }

    public void Dispose()
    {
        _streams.Dispose();
        _wet.Dispose();
        if (_dirty)
        {
            _save();
        }
        _owner.Dispose();
        Camp.FrameHooks.Remove(_frame);
        Dig.CellListeners.Remove(_onCell);
        var w = Game.FlightWorld;
        if (D.Identical(w.LiquidSurface, _surfaceFn))
        {
            w.LiquidSurface = null;
        }
        Game.Scene.Remove(Root);
    }

    public void _onCell(long cell)
    {
        if (_sim is { } t8_) t8_.Wake(cell);
    }

    public bool _isNear(long cell)
    {
        long k = LiquidSim.ChunkOf(cell);
        return _nearChunks.PutIfAbsent(k, () => ((System.Func<bool>)(() =>
        {
            var c = _chunkCenter(k);
            if (c.DistanceTo(Game.LocalState.Rider.Position) < 250L)
            {
                return true;
            }
            // En coop, el anfitrión también simula cerca de los demás.
            foreach ((object Id, Vector3 Position, double Size) m in (Game.CloudMovers is { } t9_ ? t9_() : default(IEnumerable<(object Id, Vector3 Position, double Size)>)) ?? new DartList<(object Id, Vector3 Position, double Size)>())
            {
                if (c.DistanceTo(m.Position) < 250L)
                {
                    return true;
                }
            }
            return false;
        }))());
    }

    public Vector3 _chunkCenter(long k)
    {
        long face = VoxelGrid.FaceOfChunk(k);
        const double w = 0.000244140625;
        var d = VoxelGrid.Direction(face, (-1L) + (VoxelGrid.CiOf(k) + 0.5) * w, (-1L) + (VoxelGrid.CjOf(k) + 0.5) * w);
        return d * _radius;
    }

    public void _hookWorld()
    {
        var w = Game.FlightWorld;
        if (!D.Identical(w, _worldOf))
        {
            _worldOf = w;
            w.LiquidSurface = _surfaceFn;
        }
    }

    public double? _surface(Vector3 d)
    {
        var s = _sim;
        var t = _terrain;
        if ((s is null) || (t is null) || (s.Length == 0))
        {
            return null;
        }
        // Rápido: ¿hay algún trozo con agua cerca de esta dirección?
        double r = _radius;
        bool near = false;
        foreach (long k in s.Chunks)
        {
            var c = _chunkCenter(k);
            double dx = d.X * r - c.X;
            double dy = d.Y * r - c.Y;
            double dz = d.Z * r - c.Z;
            if (dx * dx + dy * dy + dz * dz < 2.5 * 2.5)
            {
                near = true;
                break;
            }
        }
        if (!near)
        {
            return null;
        }
        if (s.Ticks != _surfaceTick)
        {
            _surfaceTick = s.Ticks;
            _surfaceCache.Clear();
        }
        long col = VoxelGrid.ColumnAt(d);
        if (_surfaceCache.ContainsKey(col))
        {
            return _surfaceCache[col];
        }
        if (_surfaceCache.Length > 512)
        {
            _surfaceCache.Clear();
        }
        return _surfaceCache[col] = _columnSurface(s, t, col);
    }

    /// <summary>
    /// La superficie del agua apoyada en el suelo de la columna, si es
    /// honda para nadar.
    /// </summary>
    public double? _columnSurface(LiquidSim s, PlanetLiquidTerrain t, long col)
    {
        long top = t.NaturalTop(col);
        // La celda con agua más alta (de lo puesto hacia abajo).
        for (long l = top + 64; l >= top - VoxelGrid.MaxDepth - 2; l--)
        {
            long cell = VoxelGrid.CellKey(col, l);
            long lv = s.StoredAt(cell);
            if (lv == 0)
            {
                continue;
            }
            // Baja por el agua hasta el fondo.
            long b = l;
            while (s.StoredAt(VoxelGrid.CellKey(col, b - 1)) > 0)
            {
                b--;
            }
            if (!t.Solid(VoxelGrid.CellKey(col, b - 1)))
            {
                return null;
            }
            // cae
            double depth = (l - b) * VoxelGrid.Layer + ((double)lv / LiquidSim.Full) * VoxelGrid.Layer;
            if (depth < _swimDepth)
            {
                return null;
            }
            return VoxelGrid.LayerBottom(_radius, l) + ((double)lv / LiquidSim.Full) * VoxelGrid.Layer;
        }
        return null;
    }

    // ── La corriente arrastra (`water.md` §12.3) ──────────────────────
    public void _drag(double dt)
    {
        var s = _sim;
        if ((s is null) || (s.Length == 0) || dt <= 0L)
        {
            return;
        }
        var rider = Game.LocalState.Rider;
        if (rider.InWater)
        {
            var d = rider.Position.Normalized();
            if ((Game.FlightWorld.LiquidSurface is { } t10_ ? t10_(d) : default(double?)) is not null)
            {
                var v = CurrentAt(rider.Position);
                if (v.Length2 > 0L)
                {
                    Game.Carry(v * (dt * 0.8));
                }
            }
        }
    }

    /// <summary>
    /// El agua para lo que flota (celdas y luego la natural), para que otras
    /// sesiones (hojas, troncos, flechas) usen `FloatRules.step` igual.
    /// </summary>
    public global::Worldloom.Features.Liquid.Domain.FloatWater FloatWater
    {
        get => _floatWater;
    }

    /// <summary>
    /// Lo que pasó desde el último paso de lo que flota (para dibujarlo
    /// suave entre pasos).
    /// </summary>
    public double _floatLerp
    {
        get => _floatAcc;
    }

    /// <summary>
    /// Dónde se dibuja el suelto [id] si está en el agua (flotando y
    /// meciéndose, o hundido); null si no está en el agua. Lo pregunta la
    /// vista de los sueltos en cada cuadro.
    /// </summary>
    public Vector3 DropAfloat(long id)
    {
        var b = _floats[id];
        if (b is null)
        {
            return null;
        }
        var at = b.Position + (b.Velocity * _floatLerp);
        if (b.Floats)
        {
            at.AddScaled(at.Normalized(), FloatRules.Bob(id, _clock));
        }
        return at;
    }

    /// <summary>Cuántos sueltos hay en el agua (pruebas y `--medir`).</summary>
    public long Floating
    {
        get => _floats.Length;
    }

    public void _floatDrops(double dt)
    {
        if (Camp.CampView is { } t11_) t11_.DropAfloat ??= DropAfloat;
        _floatAcc += dt;
        const double step = 0.1;
        if (_floatAcc < step)
        {
            return;
        }
        _floatAcc = D.Clamp((double)(_floatAcc - step), 0.0, step);
        var drops = Camp.Drops;
        _floats.RemoveWhere((long id, FloatBody _1) => !drops.ContainsKey(id));
        var me = Game.LocalState.Rider.Position;
        var view = Camp.CampView;
        foreach (var d in drops.Values)
        {
            var b = _floats[d.Id];
            if (b is not null)
            {
                if (FloatRules.Step(b, _floatWater))
                {
                    d.Position.SetFrom(b.Position);
                }
                else
                {
                    _floats.Remove(d.Id);
                }
                continue;
            }
            if (d.Position.DistanceToSquared(me) > 60L * 60L)
            {
                continue;
            }
            // Cayó al agua: lo que se ve tocó la superficie.
            var at = (view is { } t12_ ? t12_.DropShownAt(d.Id) : default(Vector3)) ?? d.Position;
            var dir = at.Normalized();
            double? top = _floatWater.Surface(dir);
            if ((top is null) || at.Length > top.Value + 0.06)
            {
                continue;
            }
            var nb = new FloatBody(d.Id, dir * (top.Value - FloatRules.Draft), floats: FloatRules.Floats(d.Item));
            _floats[d.Id] = nb;
            d.Position.SetFrom(nb.Position);
            Game.WaterRipples.Touch(nb.Position, 0.25);
        }
        _sendFloats();
    }

    /// <summary>
    /// El anfitrión manda cada 1 s dónde va lo que se mueve en el agua
    /// (`{"k":"flota","d":[id, x, y, z, …]}`): todos simulan igual, esto
    /// corrige lo que se aparte.
    /// </summary>
    public void _sendFloats()
    {
        var s = Coop.Session;
        if ((s is null) || (!s.IsHost) || _clock - _floatSentAt < 1L)
        {
            return;
        }
        _floatSentAt = _clock;
        DartList<double> @out = new DartList<double>();
        foreach (var b in _floats.Values)
        {
            if (b.Velocity.Length2 < 1e-6)
            {
                continue;
            }
            @out.AddAll(DartList<double>.Of(new double[] { b.Id, b.Position.X, b.Position.Y, b.Position.Z }));
        }
        if (@out.IsNotEmpty)
        {
            s.SendGame(new DartMap<string, object> { { "k", "flota" }, { "d", @out } });
        }
    }

    public void _readFloats(object d)
    {
        if (!(D.IsList(d)))
        {
            return;
        }
        for (long k = 0; k + 3 < D.AsList<object>(d).Length; k += 4L)
        {
            var id = D.AsList<object>(d)[k];
            var x = D.AsList<object>(d)[k + 1];
            var y = D.AsList<object>(d)[k + 2];
            var z = D.AsList<object>(d)[k + 3];
            if ((!(D.IsNum(id))) || (!(D.IsNum(x))) || (!(D.IsNum(y))) || (!(D.IsNum(z))))
            {
                continue;
            }
            var b = _floats[D.ToInt(D.Num(id))];
            var at = Vector3.Create(D.Num(x), D.Num(y), D.Num(z));
            if (b is not null)
            {
                b.Position.SetFrom(at);
            }
            if (Camp.Drops[D.ToInt(D.Num(id))] is { } t13_) t13_.Position.SetFrom(at);
        }
    }

    /// <summary>La superficie del agua de celdas de la columna (cualquier hondura).</summary>
    public double? _cellTop(long col)
    {
        var s = _sim;
        var t = _terrain;
        if ((s is null) || (t is null) || (s.Length == 0))
        {
            return null;
        }
        long top = t.NaturalTop(col);
        for (long l = top + 64; l >= top - VoxelGrid.MaxDepth - 2; l--)
        {
            long lv = s.StoredAt(VoxelGrid.CellKey(col, l));
            if (lv == 0)
            {
                continue;
            }
            return VoxelGrid.LayerBottom(_radius, l) + ((double)lv / LiquidSim.Full) * VoxelGrid.Layer;
        }
        return null;
    }

    /// <summary>El fondo del agua de celdas de la columna: lo sólido bajo el agua.</summary>
    public double _cellFloor(long col)
    {
        var s = _sim;
        var t = _terrain;
        long top = t.NaturalTop(col);
        for (long l = top + 64; l >= top - VoxelGrid.MaxDepth - 2; l--)
        {
            if (s.StoredAt(VoxelGrid.CellKey(col, l)) == 0)
            {
                continue;
            }
            long b = l;
            while (b > l - 64 && (!t.Solid(VoxelGrid.CellKey(col, b - 1))))
            {
                b--;
            }
            return VoxelGrid.LayerBottom(_radius, b);
        }
        return Game.FlightWorld.FloorRadius(VoxelGrid.ColumnDirection(col));
    }

    // ── Cascadas que salpican ─────────────────────────────────────────
    public void _splashes()
    {
        if (_clock - _splashAt < 0.4)
        {
            return;
        }
        _splashAt = _clock;
        var cam = Game.CameraPosition;
        foreach (var n in _nodes.Values)
        {
            foreach (var f in n.Feet)
            {
                if (f.DistanceTo(cam) > 40L)
                {
                    continue;
                }
                Game.WaterRipples.Touch(f, 0.35, splash: true);
            }
        }
    }

    public void _placeWarm()
    {
        var m = Game.CameraNode.GlobalTransform;
        var look = Vector3.Create(m[8L], m[9L], m[10L]);
        if (look.Length2 < 1e-12)
        {
            return;
        }
        look.Normalize();
        _warm.Position = Game.CameraPosition + (look * 3.0);
    }

    public void _syncMeshes()
    {
        var s = _sim;
        var mat = _material;
        if ((s is null) || (mat is null))
        {
            return;
        }
        var cam = Game.CameraPosition;
        // Los trozos con agua que entran a la vista también se arman.
        if (_clock - _wantAt < 1e-9)
        {
            foreach (long k in s.Chunks)
            {
                if (!_nodes.ContainsKey(k))
                {
                    _meshDirty.Add(k);
                }
            }
        }
        long built = 0;
        foreach (long k in _meshDirty.ToList())
        {
            if (built >= 2)
            {
                break;
            }
            var old = _nodes[k];
            if ((old is not null) && _clock - old.At < 0.25)
            {
                continue;
            }
            if (_chunkCenter(k).DistanceTo(cam) > _drawRange)
            {
                _meshDirty.Remove(k);
                if (old is not null)
                {
                    Root.Remove(old.Node);
                    _nodes.Remove(k);
                }
                continue;
            }
            _meshDirty.Remove(k);
            built++;
            var mesh = LiquidMesherLib.BuildLiquidMesh(k, s, _radius);
            if (old is not null)
            {
                Root.Remove(old.Node);
            }
            if (mesh.IsEmpty)
            {
                _nodes.Remove(k);
                continue;
            }
            var node = new Node(name: "agua-trozo", mesh: new Mesh(MeshGeometry.FromArrays(positions: mesh.Positions, normals: mesh.Normals, colors: mesh.Colors, indices: D.Wide(mesh.Indices), retainCpuData: false), mat));
            node.ShadowCastingMode = ShadowCastingMode.Off;
            node.Position = mesh.Origin;
            Root.Add(node);
            _nodes[k] = new LiquidNode(node, _clock, mesh.Feet);
        }
        // Lejos se sueltan.
        if ((built == 0) && _nodes.IsNotEmpty && D.IsEven(D.Floor((_clock * 2L))))
        {
            foreach (long k in _nodes.Keys.ToList())
            {
                if (_chunkCenter(k).DistanceTo(cam) > _drawRange + 10L)
                {
                    Root.Remove(_nodes.Remove(k).Node);
                }
            }
        }
    }

    // ── El balde (`water.md` §12.4) ───────────────────────────────────
    public bool _use(ItemStack hand)
    {
        var id = (hand is { } t14_ ? t14_.Id : default(string));
        if ((id != LiquidItems.Balde) && (id != LiquidItems.BaldeAgua))
        {
            return false;
        }
        var s = _sim;
        if (s is null)
        {
            return true;
        }
        (Vector3 At, long Before, long Cell, bool Far, bool Natural, bool Water)? hit = _aim();
        if (id == LiquidItems.Balde)
        {
            // Vacío: solo hace algo mirando agua a tu alcance; si no, nada (ni
            // mensaje: el aviso de abajo ya lo dice, `water.md` §12.4).
            if ((hit is null) || (!hit.Value.Water) || hit.Value.Far)
            {
                return true;
            }
            if (!hit.Value.Natural)
            {
                long n = s.Reachable(hit.Value.Cell, LiquidItems.MinTake);
                if (n < LiquidItems.MinTake)
                {
                    return true;
                }
                long got = Take(hit.Value.Cell, LiquidItems.Bucket);
                if (Coop.Session is { } t15_) t15_.SendGame(LiquidSim.BucketMessage(hit.Value.Cell, -got));
            }
            Game.WaterRipples.Touch(hit.Value.At, 0.4);
            _swapHand(LiquidItems.BaldeAgua);
            return true;
        }
        _spill(s, hit);
        // Se inclina al echarla (`combate.md` §18.28).
        Camp.PourHeld();
        _swapHand(LiquidItems.Balde);
        return true;
    }

    /// <summary>
    /// Vacía el balde lleno: nunca falla (`water.md` §12.4). En el agua
    /// natural que miras (aunque esté lejos: se tira desde la orilla) vuelve
    /// al agua; en el suelo o el agua de celdas a tu alcance cae ahí; si no,
    /// a tus pies. Lo que no cabe se derrama y se pierde.
    /// </summary>
    public void _spill(LiquidSim s, (Vector3 At, long Before, long Cell, bool Far, bool Natural, bool Water)? hit)
    {
        if ((hit is not null) && hit.Value.Natural)
        {
            var at2 = hit.Value.At;
            _pourStream(at2, () => { Game.WaterRipples.Touch(at2, 0.5, splash: true); });
            return;
        }
        long cell = default;
        Vector3 at = default;
        if ((hit is not null) && (!hit.Value.Far))
        {
            cell = (hit.Value.Water || hit.Value.Before < 0) ? hit.Value.Cell : hit.Value.Before;
            at = hit.Value.At;
        }
        else
        {
            at = Game.LocalState.Rider.Position.Clone();
            cell = CellAt(at);
            var d = at.Normalized();
            var w = Game.FlightWorld;
            if (s.IsSource(cell) || ((LevelAt(cell) == 0) && w.IsWater(d) && at.Length < w.SurfaceRadius(d)))
            {
                // Parado en el agua natural: vuelve a ella.
                _pourStream(at, () => { Game.WaterRipples.Touch(at, 0.5, splash: true); });
                return;
            }
        }
        // Moja recién cuando el chorro llega (`water.md` §12.12): el charco
        // nace donde cae el agua.
        _pourStream(at, () =>
        {
            if (!D.Identical(_sim, s))
            {
                return;
            }
            long n = Pour(cell, LiquidItems.Bucket);
            if (n > 0)
            {
                if (Coop.Session is { } t16_) t16_.SendGame(LiquidSim.BucketMessage(cell, n));
            }
            Game.WaterRipples.Touch(at, 0.6, splash: true);
            _wet.Add(at, _clock);
        });
    }

    /// <summary>
    /// El chorro de la boca del balde a [at]; [land] moja al llegar. Sin
    /// boca a la vista (montado, nadando) moja enseguida.
    /// </summary>
    public void _pourStream(Vector3 at, System.Action land)
    {
        (Vector3 At, double R)? m = Camp.BucketMouth();
        if ((m is null) || m.Value.At.DistanceTo(at) > 12L)
        {
            land();
            return;
        }
        _streams.Start(m.Value.At, m.Value.R, at, at.Normalized(), onLand: land);
    }

    public void _stepStreams(double dt)
    {
        _photoPour();
        if (_wet.Count > 0)
        {
            _wet.Step(_clock, surface: Dig.SurfaceAt, wet: (Vector3 p) =>
            {
                var d = p.Normalized();
                double g = Dig.SurfaceAt(d);
                return LevelAt(CellAt(d * (g + 0.05))) > 0 || LevelAt(CellAt(d * (g + 0.2))) > 0;
            });
        }
        var mat = _material;
        if ((mat is null) || (_streams.Count == 0))
        {
            return;
        }
        _streams.Step(dt, mat, mouth: () => (Camp.BucketMouth() is { } t17_ ? t17_.At : default(Vector3)), hold: BowPhoto.PourTilt is not null, splash: (Vector3 at) =>
        {
            if (_clock - _dripAt < 0.08)
            {
                return;
            }
            _dripAt = _clock;
            Game.WaterRipples.Touch(at, 0.35, splash: true);
            if (Camp.CampView is { } t18_) t18_.Particles.Chips(at, at.Normalized(), at.Normalized(), color: Vector3.Create(0.75, 0.88, 1.0), count: 4L, speed: 0.5, size: 0.9);
        });
    }

    public void _photoPour()
    {
        if (!BowPhoto.Bucket)
        {
            return;
        }
        _scene.Frame();
        var n = BowPhoto.Step;
        if ((n == _photoStep) || BowPhoto.StepAge < 0.3)
        {
            return;
        }
        _photoStep = n;
        if (n is null)
        {
            return;
        }
        _scene.Enter(n);
        if (!DartString.Contains(n, "echa"))
        {
            return;
        }
        if ((Camp.InHand is { } t20_ ? t20_.Id : default(string)) != LiquidItems.BaldeAgua)
        {
            return;
        }
        var s = _sim;
        if (s is not null)
        {
            _spill(s, _aim());
        }
    }

    public void _swapHand(string id)
    {
        long i = D.L(Camp.Selected.Value);
        Camp.Inventory.Slots[i] = new ItemStack(id, 1L);
        Camp.Inventory.Revision++;
        Camp.Spend(new DartMap<string, long> { { id, 0L } });
        // avisa que cambió la mochila
    }

    /// <summary>
    /// El rayo del balde: desde la cámara hacia donde mira. Pasado tu
    /// alcance sigue hasta [BucketRules.sightRange] solo para decir
    /// «Acércate al agua» (`far`).
    /// </summary>
    public (Vector3 At, long Before, long Cell, bool Far, bool Natural, bool Water)? _aim()
    {
        var m = Game.CameraNode.GlobalTransform;
        var look = Vector3.Create(m[8L], m[9L], m[10L]);
        if (look.Length2 < 1e-12)
        {
            return null;
        }
        look.Normalize();
        var eye = Game.CameraPosition;
        var me = Game.LocalState.Rider.Position;
        double toMe = eye.DistanceTo(me);
        double reach = toMe + TravelerBody.Reach + 0.6;
        double sight = toMe + BucketRules.SightRange;
        var w = Game.FlightWorld;
        var p = new Vector3(default(Vector3.CtorZero));
        long before = -1;
        for (double t = 0.0; t <= sight; t += (t < reach) ? 0.04 : 0.12)
        {
            p.SetFrom(eye);
            p.AddScaled(look, t);
            bool far = t > reach;
            double r = p.Length;
            var d = p / r;
            long cell = CellAt(p);
            long lv = (_sim is { } t21_ ? t21_.StoredAt(cell) : default(long?)) ?? 0;
            if (lv > 0)
            {
                double bottom = VoxelGrid.LayerBottom(_radius, VoxelGrid.LayerOf(cell));
                if (r <= bottom + ((double)lv / LiquidSim.Full) * VoxelGrid.Layer + 0.02)
                {
                    return (At: p.Clone(), Before: before, Cell: cell, Far: far, Natural: false, Water: true);
                }
            }
            if (Dig.MaterialAt(cell) != DigMaterial.Air)
            {
                return (At: p.Clone(), Before: before, Cell: cell, Far: far, Natural: false, Water: false);
            }
            if (((_sim is { } t22_ ? t22_.IsSource(cell) : default(bool?)) ?? false) || (w.IsWater(d) && r < w.SurfaceRadius(d)))
            {
                return (At: p.Clone(), Before: before, Cell: cell, Far: far, Natural: true, Water: true);
            }
            before = cell;
        }
        return null;
    }

    // ── Coop (`water.md` §12.7) ───────────────────────────────────────
    public void _sendChunks()
    {
        var s = Coop.Session;
        var sim = _sim;
        if ((s is null) || (sim is null) || (!s.IsHost))
        {
            _netDirty.Clear();
            return;
        }
        if (_clock - _netAt < 0.5 || _netDirty.IsEmpty)
        {
            return;
        }
        _netAt = _clock;
        foreach (long k in _netDirty.Take(8L).ToList())
        {
            _netDirty.Remove(k);
            s.SendGame(sim.ChunkMessage(k));
        }
    }

    public bool _onGame(long from, DartMap<string, object> d)
    {
        var k = d["k"];
        if (!(k is string))
        {
            return false;
        }
        var s = Coop.Session;
        var sim = _sim;
        switch (((string)k))
        {
            case "balde":
                var c = d["c"];
                var n = d["n"];
                if ((sim is null) || (!(D.IsNum(c))) || (!(D.IsNum(n))))
                {
                    return true;
                }
                if (D.Num(n) > 0L)
                {
                    sim.Pour(D.ToInt(D.Num(c)), D.ToInt(D.Num(n)));
                }
                else
                {
                    sim.Take(D.ToInt(D.Num(c)), -D.ToInt(D.Num(n)));
                }
                _dirty = true;
                return true;
            case "flota":
                if ((s is not null) && (!s.IsHost))
                {
                    _readFloats(d["d"]);
                }
                return true;
            case "aguatrozo":
                if ((s is null) || s.IsHost || (sim is null))
                {
                    return true;
                }
                var t = d["t"];
                var w = d["w"];
                if ((D.IsNum(t)) && (D.IsList(w)))
                {
                    sim.ApplyChunk(D.ToInt(D.Num(t)), D.AsList<object>(w));
                }
                return true;
            case "aguahola":
                if ((s is null) || (!s.IsHost) || (sim is null))
                {
                    return true;
                }
                s.SendGame(new DartMap<string, object> { { "k", "aguamundo" }, { "para", $"{from}" }, { "w", sim.ToJson() } });
                return true;
            case "aguamundo":
                if ((s is null) || s.IsHost || (sim is null))
                {
                    return true;
                }
                if (!D.Eq(d["para"], $"{s.LocalId}"))
                {
                    return true;
                }
                var w2 = ((D.AsMap<object, object>(d["w"])) is { } t23_ ? t23_.Cast<string, object>() : default(DartMap<string, object>));
                if (w2 is not null)
                {
                    sim.LoadJson(w2);
                }
                return true;
        }
        return false;
    }

    public void _askWorld()
    {
        var s = Coop.Session;
        if (s is null)
        {
            _askedWorld = false;
            return;
        }
        if (_askedWorld || s.IsHost)
        {
            return;
        }
        _askedWorld = true;
        s.SendGame(new DartMap<string, object> { { "k", "aguahola" } });
    }
}

/// <summary>El agua para lo que flota: celdas primero y luego el agua natural.</summary>
public partial class LiquidFloatWater : FloatWater
{
    public readonly LiquidController C;

    public LiquidFloatWater(LiquidController c)
    {
        this.C = c;
    }

    public double? Surface(Vector3 d)
    {
        double? top = C._cellTop(VoxelGrid.ColumnAt(d));
        if (top is not null)
        {
            return top.Value;
        }
        var w = C.Game.FlightWorld;
        return w.IsWater(d) ? (double?)(w.SurfaceRadius(d)) : (double?)(null);
    }

    public double Floor(Vector3 d)
    {
        long col = VoxelGrid.ColumnAt(d);
        if (C._cellTop(col) is not null)
        {
            return C._cellFloor(col);
        }
        return C.Game.FlightWorld.FloorRadius(d);
    }

    public Vector3 Current(Vector3 p)
    {
        if ((C.Blow is { } t26_ ? t26_(p) : default(Vector3)) is var s24_ && s24_ is { } t25_ && t25_ is var b)
        {
            return b;
        }
        var v = C.CurrentAt(p);
        if (v.Length2 > 0L)
        {
            return v;
        }
        return (C.NaturalCurrent is { } t27_ ? t27_(p) : default(Vector3)) ?? new Vector3(default(Vector3.CtorZero));
    }
}

public partial class LiquidNode
{
    public readonly global::Worldloom.Motor.Node Node;
    public readonly double At;
    public readonly DartList<Vector3> Feet;

    public LiquidNode(global::Worldloom.Motor.Node node, double at, DartList<Vector3> feet)
    {
        this.Node = node;
        this.At = at;
        this.Feet = feet;
    }
}

/// <summary>
/// Las escenas de `--foto-balde` que arman el agua (`water.md` §12.12,
/// §12.13): un canal cavado delante con un manantial en la punta y un río
/// de la semilla visto desde la orilla, con cosas que flotan y se van con
/// la corriente. Solo para las fotos (con `--prueba`).
/// </summary>
public partial class PhotoScene
{
    public readonly LiquidController C;
    public Vector3 _hold;
    public Vector3 _look;
    public long? _spring;
    public Vector3 _springAt;
    public Vector3 _river;
    public Vector3 _riverFlow;
    public double _springClock = 0.0;

    public PhotoScene(LiquidController c)
    {
        this.C = c;
    }

    public void Frame()
    {
        var game = C.Game;
        var rider = game.LocalState.Rider;
        var hold = _hold;
        if (hold is not null)
        {
            rider.Position.SetFrom(hold);
            rider.Speed = 0.0;
            rider.Climb = 0.0;
            rider.Drift.SetZero();
        }
        var look = _look;
        if (look is not null)
        {
            // Girar hacia [look] (como `LakePhoto`); lo de arriba abajo lo pone
            // `BowPhoto.pitch`.
            var eye = game.CameraPosition;
            var up = eye.Normalized();
            var f = look - eye;
            var flat = f - (up * f.Dot(up));
            if (flat.Length2 > 1e-8)
            {
                flat.Normalize();
                var h = game.CameraHeading;
                double yaw = System.Math.Atan2(h.Cross(flat).Dot(up), h.Dot(flat));
                game.Look((yaw * 0.3) / FollowCamera.Sensitivity, 0.0);
            }
        }
        // El manantial del canal: llena la zanja desde la punta.
        long? spring = _spring;
        if ((spring is not null) && C._clock - _springClock > 0.3)
        {
            _springClock = C._clock;
            C.Pour(spring.Value, LiquidItems.Bucket);
        }
    }

    public void Enter(string step)
    {
        var game = C.Game;
        switch (step)
        {
            case "canal_cava":
                _canal(game);
                break;
            case "canal":
                var at = _springAt;
                if (at is not null)
                {
                    var up = at.Normalized();
                    C.Camp.DropAt(Items.Palo, 1L, at + (up * 0.3));
                    C.Camp.DropAt(Items.Madera, 1L, at + (up * 0.5));
                }
                break;
            case "rio_llega":
                _spring = null;
                _goToRiver(game);
                break;
            case "rio":
                var r = _river;
                var v = _riverFlow;
                if ((r is not null) && (v is not null))
                {
                    var up = r.Normalized();
                    for (long k = 0; k < 3; k++)
                    {
                        C.Camp.DropAt(D.IsEven(k) ? Items.Palo : Items.Madera, 1L, r - (v.Normalized() * (2.5 + 1.2 * k)) + (up * 0.6));
                    }
                }
                break;
        }
    }

    /// <summary>
    /// Una zanja de 6 u delante (picada como con el pico) con un pozo en la
    /// punta, donde mana el agua.
    /// </summary>
    public void _canal(WorldGame game)
    {
        var p = game.LocalState.Rider.Position.Clone();
        var up = p.Normalized();
        var f = game.CameraHeading.Clone();
        f.Sub(up * f.Dot(up));
        if (f.Length2 < 1e-8)
        {
            return;
        }
        f.Normalize();
        Vector3 head = default;
        for (long i = 0; i <= 20; i++)
        {
            var q = p + (f * (1.4 + 0.3 * i));
            var d = q.Normalized();
            double ground = C.Dig.SurfaceAt(d);
            var at = d * (ground - 0.08);
            C.Dig.CarveAt(at, radius: (i == 0) ? 0.4 : 0.28);
            if (i == 0)
            {
                head = d * (ground - 0.15);
            }
        }
        if (head is null)
        {
            return;
        }
        _springAt = head;
        _spring = C.CellAt(head);
        _look = p + (f * 4.0);
    }

    /// <summary>
    /// Busca el río más cerca del inicio y se para en su orilla, mirando
    /// el agua.
    /// </summary>
    public void _goToRiver(WorldGame game)
    {
        var river = C._riverCurrent;
        if (river is null)
        {
            return;
        }
        var sampler = game.FlightWorld.Sampler;
        double r = sampler.Config.Radius;
        var start = game.LocalState.Rider.Position.Normalized();
        Vector3 helper = (System.Math.Abs(start.Y) < 0.9) ? Vector3.Create(0.0, 1.0, 0.0) : Vector3.Create(1.0, 0.0, 0.0);
        var e1 = start.Cross(helper);
        e1.Normalize();
        var e2 = start.Cross(e1);
        e2.Normalize();
        for (double dist = 20.0; dist < 1500L; dist += 15L)
        {
            long n = D.Clamp(D.Ceil((dist / 6L)), 8L, 400L);
            for (long k = 0; k < n; k++)
            {
                double a = (2L * System.Math.PI * k) / n;
                var d = ((start * r) + (((e1 * System.Math.Cos(a)) + (e2 * System.Math.Sin(a))) * dist));
                d.Normalize();
                if (sampler.GroundHeight(d.X, d.Y, d.Z) > (-1.2))
                {
                    continue;
                }
                var v = river.At(d * r);
                if (v.Length2 < 0.25)
                {
                    continue;
                }
                // La orilla: de lado hasta que hay tierra seca.
                var side = d.Cross(v);
                side.Normalize();
                Vector3 bank = default;
                for (double s = 0.5; s < 12L; s += 0.5)
                {
                    var b = ((d * r) + (side * s));
                    b.Normalize();
                    if (sampler.GroundHeight(b.X, b.Y, b.Z) > 0.25)
                    {
                        var o28_ = ((d * r) + (side * (s + 1.0)));
                        o28_.Normalize();
                        bank = o28_;
                        break;
                    }
                }
                if (bank is null)
                {
                    continue;
                }
                var w = game.FlightWorld;
                double ground = System.Math.Max(w.FloorRadius(bank), w.SurfaceRadius(bank));
                _hold = bank * ground;
                var center = d * w.SurfaceRadius(d);
                _river = center;
                _riverFlow = v;
                _look = center + (v.Normalized() * 3.0);
                var rider = game.LocalState.Rider;
                rider.Mode = MotionMode.Grounded;
                var f = center - _hold;
                var o29_ = (f - (bank * f.Dot(bank)));
                o29_.Normalize();
                rider.Forward = o29_;
                return;
            }
        }
    }
}
