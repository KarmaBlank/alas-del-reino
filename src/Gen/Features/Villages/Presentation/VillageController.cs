// Traducido de features/villages/presentation/village_controller.dart.
#nullable disable
namespace Worldloom.Features.Villages.Presentation;
using Building = global::Worldloom.Features.Villages.Domain.Building;
using Inventory = global::Worldloom.Features.Inventory.Domain.Inventory;


/// <summary>Un aviso arriba (se va solo) o una invitación (queda hasta responder).</summary>
public partial class VillageHud
{
    public readonly string Line;
    public readonly string Detail;

    public VillageHud(string line, string detail = null)
    {
        this.Line = line;
        this.Detail = detail;
    }
}

/// <summary>
/// El panel de un aldeano (§11): quién es, qué dice y sus opciones
/// numeradas.
/// </summary>
public partial class VillagePanel
{
    public readonly string Title;
    public readonly string Subtitle;
    public readonly string Talk;
    public readonly DartList<string> Options;
    public readonly string Message;

    public VillagePanel(string title, string subtitle, string talk, DartList<string> options, string message = null)
    {
        this.Title = title;
        this.Subtitle = subtitle;
        this.Talk = talk;
        this.Options = options;
        this.Message = message;
    }
}

/// <summary>
/// Aldeas, aldeanos, liga y legendarios en el juego (`aldeas_y_liga.md`).
///
/// Presupuesto (§10): 2 draws por aldea cercana, 2 para todos los
/// aldeanos (instanciados) y 1–2 por legendario visible; nada en el
/// reflejo del agua; la lógica por cuadro solo mueve a la gente cercana.
/// </summary>
public partial class VillageController
{
    /// <summary>El de ahora (para las tomas y las pruebas).</summary>
    public static VillageController Live;
    public static readonly DayCycle _cycle = new DayCycle();
    /// <summary>Distancias (§10).</summary>
    public const double LoadReach = 2000.0;
    /// <summary>Distancias (§10).</summary>
    public const double Forget = 2300.0;
    /// <summary>Distancias (§10).</summary>
    public const double ShadowReach = 300.0;
    public const double PeopleReach = 120.0;
    public const double TalkReach = 1.2;
    public const double InviteReach = 5.0;
    public const double LegendReach = 400.0;
    public const double LegendTalk = 6.0;
    public const string _clearingOwner = "aldeas";
    /// <summary>
    /// El color de piel de la malla, en lineal (el de los Llaneros): las
    /// demás razas se tiñen relativo a él.
    /// </summary>
    public static readonly Vector3 _skin0 = _linear(0xdcb08eL);
    // ── Humo de chimeneas y luces lejanas (§14.5) ──────────────────────
    public const double SmokeReach = 3500.0;
    // ── Humo de chimeneas y luces lejanas (§14.5) ──────────────────────
    public const double SmokeFade = 3000.0;
    // ── Humo de chimeneas y luces lejanas (§14.5) ──────────────────────
    public const long MaxChimneys = 40;
    public const long _puffsPer = 10;
    // ── Atajo de prueba (§14.9) ────────────────────────────────────────
    public static readonly DartList<VillageKind> _testKinds = DartList<VillageKind>.Unmodifiable(new VillageKind[]
    {
        VillageKind.Hamlet,
        VillageKind.Town,
        VillageKind.Metropolis,
        VillageKind.Ruin,
    });
    // ── Charla suelta (§14.4) ──────────────────────────────────────────
    public const double ChatterReach = 10.0;
    // ── Charla suelta (§14.4) ──────────────────────────────────────────
    public const double ChatterEvery = 3.0;
    // ── Charla suelta (§14.4) ──────────────────────────────────────────
    public const double ChatterLasts = 3.5;
    // ── Estelas de las ruinas (§14.3) ──────────────────────────────────
    public const double SteleReach = 2.0;
    public static readonly DartMap<VillagerRole, string> _roleLabel = new DartMap<VillagerRole, string>
    {
        { VillagerRole.Trader, "comerciante" },
        { VillagerRole.Sage, "sabio" },
        { VillagerRole.Master, "maestro de la liga" },
        { VillagerRole.Trainer, "entrenador" },
        { VillagerRole.Neighbor, "vecino" },
    };
    public readonly WorldGame Game;
    /// <summary>El inventario del jugador (lo tiene el campamento).</summary>
    public readonly System.Func<global::Worldloom.Features.Inventory.Domain.Inventory> Inventory;
    public readonly CreatureController Creatures;
    public readonly VillageStore _store;
    /// <summary>El combate (fase 6) lo reemplaza cuando exista (§8).</summary>
    public DuelHost Duels;
    /// <summary>
    /// Ganaste la pelea de guardián de un legendario: para la doma (fase
    /// 5/10).
    /// </summary>
    public System.Action<long> OnLegendaryDefeated;
    public readonly ValueNotifier<VillageHud> Hud = new ValueNotifier<VillageHud>(null);
    public readonly ValueNotifier<VillagePanel> Panel = new ValueNotifier<VillagePanel>(null);
    /// <summary>
    /// Lo que dice en voz alta el vecino más cercano: un solo globo a la
    /// vez, abajo al centro (§14.4).
    /// </summary>
    public readonly ValueNotifier<(string Line, string Who)?> Speech = new ValueNotifier<(string Line, string Who)?>(null);
    public double _speechUntil = 0.0;
    /// <summary>
    /// Opciones que agregan otros sistemas al hablar con alguien (la
    /// granja: contratar a un pariente, `granja.md` §9.4). Cada una
    /// devuelve el mensaje que se muestra después (o null).
    /// </summary>
    public readonly DartList<System.Func<Village, Villager, long, DartList<(string Label, System.Func<string> Run)>>> ExtraOptions = new DartList<System.Func<Village, Villager, long, DartList<(string Label, System.Func<string> Run)>>>();
    public double _hudUntil = 0.0;
    /// <summary>
    /// Reclutar aldeanos (§15.4): los engancha la granja. Null: la opción
    /// no aparece.
    /// - [recruitCheck]: null si se puede mudar, o el motivo.
    /// - [recruitMove]: la muda (pedido de la granja); devuelve el texto.
    /// - [isRecruited]: ese aldeano ya vive en una base (no se dibuja aquí).
    /// </summary>
    public System.Func<(RecruitCraft Craft, long Folk, string FolkName, string Name, long Skin, double Tall, long Tint, string Trade, long VillageId, string VillageName, string VillagerId, RecruitWay Way, double Wide), string> RecruitCheck;
    public System.Func<(RecruitCraft Craft, long Folk, string FolkName, string Name, long Skin, double Tall, long Tint, string Trade, long VillageId, string VillageName, string VillagerId, RecruitWay Way, double Wide), string> RecruitMove;
    public System.Func<string, bool> IsRecruited;
    public long? _seed;
    public bool _loading = false;
    public VillageWorld _world;
    public VillageProgress _progress = new VillageProgress();
    public bool _dirty = false;
    public double _clock = 0.0;
    public double _scanAt = 0.0;
    public double _legendAt = 0.0;
    public double _saveAt = 0.0;
    public readonly Node _root = new Node(name: "aldeas");
    public bool _rootAdded = false;
    /// <summary>Las casas de piezas (§16).</summary>
    private FolkTowns FolkLate;
    private bool FolkLateSet;
    public FolkTowns Folk
    {
        get
        {
            if (!FolkLateSet) { FolkLate = new FolkTowns(Game); FolkLateSet = true; }
            return FolkLate;
        }
        set { FolkLate = value; FolkLateSet = true; }
    }
    // ── Casas (§10) ────────────────────────────────────────────────────
    public readonly DartMap<long, Node> _villageNodes = new DartMap<long, Node>();
    public readonly DartSet<long> _building = new DartSet<long>();
    public readonly PhysicallyBasedMaterial _solid = D.Also(new PhysicallyBasedMaterial(), o1_ =>
    {
        o1_.BaseColorFactor = Vector4.Create(1.0, 1.0, 1.0, 1.0);
        o1_.VertexColorWeight = 1.0;
        o1_.EmissiveFactor = Vector4.Create(0.08, 0.075, 0.068, 1.0);
        o1_.RoughnessFactor = 0.9;
    });
    public readonly PhysicallyBasedMaterial _windows = D.Also(new PhysicallyBasedMaterial(), o2_ =>
    {
        o2_.BaseColorFactor = Vector4.Create(0.3, 0.3, 0.34, 1.0);
        o2_.VertexColorWeight = 1.0;
        o2_.RoughnessFactor = 0.3;
    });
    /// <summary>Trozos de aldea por subir a la GPU, uno por cuadro (§14.6).</summary>
    public readonly DartList<(Node, VillageMeshes)> _parts = new DartList<(Node, VillageMeshes)>();
    // ── Aldeanos (§6, §10) ─────────────────────────────────────────────
    public readonly DartList<Person> _people = new DartList<Person>();
    /// <summary>Una matriz por aldeano (se escriben una vez y van a las dos mallas).</summary>
    public readonly DartList<Matrix4> _mats = new DartList<Matrix4>();
    public InstancedMesh _bodies;
    public InstancedMesh _heads;
    public readonly DartSet<long> _activeVillages = new DartSet<long>();
    public readonly VillagerPose _pose = new VillagerPose();
    public readonly Vector3 _p = new Vector3(default(Vector3.CtorZero));
    public readonly Vector3 _up = new Vector3(default(Vector3.CtorZero));
    public readonly Vector3 _fwd = new Vector3(default(Vector3.CtorZero));
    public readonly Vector3 _side = new Vector3(default(Vector3.CtorZero));
    public readonly Vector3 _tu = new Vector3(default(Vector3.CtorZero));
    public readonly Vector3 _tf = new Vector3(default(Vector3.CtorZero));
    /// <summary>Aldeanos de los asentamientos activos que viven en una base.</summary>
    public readonly DartSet<string> _awayIds = new DartSet<string>();
    public InstancedMesh _puffs;
    public InstancedMesh _lights;
    public readonly DartList<Chimney> _chimneys = new DartList<Chimney>();
    public readonly DartSet<long> _smokeIds = new DartSet<long>();
    // Humo fino: bocanadas chicas y translúcidas (alfa por instancia).
    public readonly PhysicallyBasedMaterial _smokeMat = D.Also(new PhysicallyBasedMaterial(), o3_ =>
    {
        o3_.AlphaMode = AlphaMode.Blend;
        o3_.BaseColorFactor = Vector4.Create(1.0, 1.0, 1.0, 1.0);
        o3_.VertexColorWeight = 1.0;
        o3_.EmissiveFactor = Vector4.Create(0.12, 0.12, 0.13, 1.0);
        o3_.RoughnessFactor = 1.0;
    });
    public readonly Vector4 _puffColor = new Vector4(default(Vector4.CtorZero));
    public readonly PhysicallyBasedMaterial _lightMat = D.Also(new PhysicallyBasedMaterial(), o4_ =>
    {
        o4_.BaseColorFactor = Vector4.Create(0.0, 0.0, 0.0, 1.0);
        o4_.VertexColorWeight = 0.0;
        o4_.EmissiveFactor = Vector4.Create(2.2, 1.5, 0.75, 1.0);
        o4_.RoughnessFactor = 1.0;
    });
    public readonly Vector3 _q = new Vector3(default(Vector3.CtorZero));
    /// <summary>Las luces lejanas ya están todas en cero.</summary>
    public bool _lightsOut = false;
    /// <summary>Cuándo se dibujó el humo por última vez.</summary>
    public double _smokeAt = DartDouble.NegativeInfinity;
    public long _testNext = 0;
    /// <summary>Dónde reaparece en el próximo `respawn` del atajo (o null).</summary>
    public (Vector3, Vector3)? _jumpSpot;
    public double _chatterAt = 0.0;
    public long _chatterSalt = 0;
    public readonly DartList<Stele> _steles = new DartList<Stele>();
    // ── Invitaciones de entrenadores (§8) ──────────────────────────────
    public Person _invite;
    public readonly DartMap<string, double> _declined = new DartMap<string, double>();
    // ── El panel de un aldeano ─────────────────────────────────────────
    public string _talkLine = "";
    public DartList<Option> _options = new DartList<Option>();
    // ── Legendarios (§9) ───────────────────────────────────────────────
    public readonly DartMap<long, LegendLive> _legends = new DartMap<long, LegendLive>();
    public FlightCreatureWorld _creatureWorld;

    public VillageController(WorldGame game, System.Func<global::Worldloom.Features.Inventory.Domain.Inventory> inventory, CreatureController creatures, VillageStore store = null, DuelHost duels = null)
    {
        this.Game = game;
        this.Inventory = inventory;
        this.Creatures = creatures;
        this._store = store ?? new VillageStore();
        Live = this;
        this.Duels = duels ?? new PendingDuelHost((string l) => { _notice(l); });
        var o5_ = Game;
        o5_.OnVillageFrame = _frame;
        o5_.VillageTags = _tags;
        // El atajo F12 reaparece en el borde de un asentamiento (§14.9).
        System.Func<(Vector3, Vector3)?> previousSpawn = Game.SpawnSpot;
        Game.SpawnSpot = () => _jumpSpot ?? (previousSpawn is { } t6_ ? t6_() : default((Vector3, Vector3)?));
    }

    public VillageWorld World
    {
        get => _world;
    }

    public VillageProgress Progress
    {
        get => _progress;
    }

    public static double SecondsPerHour
    {
        get => _cycle.DayLength / 24L;
    }

    /// <summary>
    /// Luz de verdad de los faroles de las casas y la calle (§16.5): la pide
    /// el campamento cada cuadro (`CampController.lightHooks`).
    /// </summary>
    public void HouseLights(LocalLightPicker lights)
    {
        Folk.Lights(lights, _nightness());
    }

    public void Dispose()
    {
        _save();
        Folk.Dispose();
        SceneryClearings.Put(_clearingOwner, new DartList<SceneryKeepout>());
        Game.Scene.Remove(_root);
        var o8_ = Game;
        o8_.OnVillageFrame = null;
        o8_.VillageTags = null;
    }

    public long Day
    {
        get => D.Floor(((Game.WorldTime / _cycle.DayLength) + (_cycle.StartHour / 24L)));
    }

    public double Hour
    {
        get => D.R(Game.Hour.Value);
    }

    public Vector3 _me
    {
        get => Game.LocalState.Active.Position;
    }

    // ── Cuadro ─────────────────────────────────────────────────────────
    public void _frame(double dt)
    {
        var config = Game.Config;
        if ((config is { } t9_ ? t9_.Atlas : default(WorldAtlas)) is null)
        {
            return;
        }
        if ((config.Seed != _seed) && (!_loading))
        {
            _load(config);
        }
        var world = _world;
        if (world is null)
        {
            return;
        }
        if (!_rootAdded)
        {
            Game.Scene.Add(_root);
            _rootAdded = true;
        }
        _clock += dt;
        SubLaps.Start();
        if (_clock >= _scanAt)
        {
            _scanAt = _clock + 0.5;
            _scanVillages(world);
            SubLaps.Mark("aldeas:aldeas");
            _scanPeople(world);
            SubLaps.Mark("aldeas:gente");
            _scanInvite();
            _scanSmoke(world);
            _scanArrival(world);
            _scanChatter(world);
            SubLaps.Mark("aldeas:otros");
        }
        if (_clock >= _legendAt)
        {
            _legendAt = _clock + 1L;
            _scanLegends(world);
            SubLaps.Mark("aldeas:leyendas");
        }
        _uploadPart();
        SubLaps.Mark("aldeas:subir");
        _animatePeople(dt);
        SubLaps.Mark("aldeas:animar");
        // Las puertas se abren al paso de los aldeanos que se ven (§16.3).
        Folk.Update(dt, _me, _people.Where((Person s) => s.Visible && s.Fade > 0L).Map((System.Func<Person, Vector3>)((Person s) => s.At)), _nightness());
        _animateSmoke();
        _stepLegends(dt);
        _windows.EmissiveFactor = _windowGlow();
        if (((((string Line, string Who)?)(object)Speech.Value) is not null) && (_clock > _speechUntil || (((VillagePanel)(object)Panel.Value) is not null)))
        {
            Speech.Value = null;
        }
        if ((((VillageHud)(object)Hud.Value) is not null) && (_invite is null) && _clock > _hudUntil)
        {
            Hud.Value = null;
        }
        if (_dirty && _clock > _saveAt)
        {
            _saveAt = _clock + 5L;
            _save();
        }
    }

    public async Task _load(PlanetConfig config)
    {
        _loading = true;
        _save();
        _clearScene();
        _seed = config.Seed;
        _world = null;
        _progress = _store.Load(config.Seed);
        SceneryClearings.Put(_clearingOwner, new DartList<SceneryKeepout>());
        try
        {
            var world = await VillageControllerLib._plan(config);
            if (_seed == config.Seed)
            {
                _world = world;
                // Un claro sin árboles alrededor de cada asentamiento (§14.10).
                double r = config.Radius;
                SceneryClearings.Put(_clearingOwner, D.Build(new DartList<SceneryKeepout>(), l10_ =>
                {
                    foreach (var v in world.Villages)
                    {
                        if (v.Buildings.IsNotEmpty)
                        {
                            l10_.Add(new SceneryKeepout(v.Direction * (r + v.Ground), v.Direction * (r + v.Ground), v.ClearRadius));
                        }
                    }
                }));
            }
        }
        finally
        {
            _loading = false;
        }
    }

    public void _save()
    {
        long? seed = _seed;
        if ((seed is null) || (!_dirty))
        {
            return;
        }
        _dirty = false;
        _store.Save(seed.Value, _progress);
    }

    public void _changed()
    {
        _dirty = true;
    }

    /// <summary>
    /// Otro sistema cambió el progreso (las arenas,
    /// `carreras_tierra_agua.md` §6): se guarda con lo demás.
    /// </summary>
    public void MarkChanged()
    {
        _changed();
    }

    public void _clearScene()
    {
        foreach (var n in _villageNodes.Values)
        {
            if (n is not null)
            {
                _root.Remove(n);
            }
        }
        foreach (long id in _villageNodes.Keys)
        {
            Folk.Drop(id);
        }
        _villageNodes.Clear();
        _parts.Clear();
        _people.Clear();
        if (_bodies is { } t11_) t11_.ClearInstances();
        if (_heads is { } t12_) t12_.ClearInstances();
        _activeVillages.Clear();
        _chimneys.Clear();
        _smokeIds.Clear();
        if (_puffs is { } t13_) t13_.ClearInstances();
        if (_lights is { } t14_) t14_.ClearInstances();
        _steles.Clear();
        foreach (var l in _legends.Values)
        {
            if (l.Model is { } t15_) t15_.Dispose();
        }
        _legends.Clear();
        _invite = null;
        Panel.Value = null;
        Speech.Value = null;
    }

    public void _notice(string line, string detail = null, double secs = 4.0)
    {
        Hud.Value = new VillageHud(line, detail: detail);
        _hudUntil = _clock + secs;
    }

    /// <summary>0 de día, 1 de noche, con fundido al atardecer y al amanecer.</summary>
    public double _nightness()
    {
        double h = Hour;
        double dusk = D.Clamp((double)((h - 17.5) / 1.5), 0.0, 1.0);
        double dawn = D.Clamp((double)((6.5 - h) / 1.5), 0.0, 1.0);
        return System.Math.Max(dusk, (h < 12L) ? dawn : 0.0);
    }

    public Vector4 _windowGlow()
    {
        double n = _nightness();
        return Vector4.Create(1.0 * n * 1.4, 0.72 * n * 1.4, 0.38 * n * 1.4, 1.0);
    }

    public double _distanceTo(Village v)
    {
        var d = _me.Normalized();
        double dot = D.Clamp((double)(d.X * v.X + d.Y * v.Y + d.Z * v.Z), -1.0, 1.0);
        return System.Math.Acos(dot) * Game.Config.Radius;
    }

    public void _scanVillages(VillageWorld world)
    {
        double r = Game.Config.Radius;
        // De a uno, el más cercano primero: cada aldea se arma en un isolate y
        // se sube en trozos, uno por cuadro (§14.6).
        if (_building.IsEmpty && _parts.IsEmpty)
        {
            Village next = default;
            double nd = DartDouble.Infinity;
            foreach (var v in world.Near(_me, Forget, r))
            {
                if (v.Buildings.IsEmpty && (v.Kind == VillageKind.Camp))
                {
                    continue;
                }
                if (_villageNodes.ContainsKey(v.Id))
                {
                    continue;
                }
                double d = _distanceTo(v);
                if (d > _reachOf(v) || d >= nd)
                {
                    continue;
                }
                nd = d;
                next = v;
            }
            if (next is not null)
            {
                _buildVillage(next, r);
            }
        }
        DartList<long> gone = new DartList<long>();
        foreach (var e in _villageNodes.Entries)
        {
            double d = _distanceTo(world.Village(D.L(e.Key)));
            if (d > Forget)
            {
                gone.Add(D.L(e.Key));
            }
            else
            {
                ShadowCastingMode mode = (d < ShadowReach) ? ShadowCastingMode.On : ShadowCastingMode.Off;
                foreach (var part in (((Node)(object)e.Value) is { } t16_ ? t16_.Children : default(DartList<Node>)) ?? new DartList<Node>())
                {
                    if (part.Name == "aldea-malla")
                    {
                        part.ShadowCastingMode = mode;
                    }
                }
            }
        }
        foreach (long id in gone)
        {
            var n = _villageNodes.Remove(id);
            if (n is not null)
            {
                _root.Remove(n);
            }
            Folk.Drop(id);
        }
    }

    /// <summary>
    /// Hasta dónde se carga la malla según el tamaño (§14.5): a esas
    /// distancias una casa mide menos de un píxel; el humo es lo lejano.
    /// La distancia de dibujado (`rendimiento.md` §9.7.2) la escala, sin
    /// pasar de lo que se carga; vale para las aldeas que se cargan después.
    /// </summary>
    public static double _reachOf(Village v)
    {
        return System.Math.Min(LoadReach - 100L, DrawDistance.Scale * ((double)(v.Kind switch
        {
            var c20_ when c20_ == VillageKind.Hamlet => 1300L,
            var c21_ when c21_ == VillageKind.Town => 1600L,
            _ => LoadReach,
        })));
    }

    public async Task _buildVillage(Village v, double radius)
    {
        _building.Add(v.Id);
        long? seed = _seed;
        try
        {
            var parts = await WorkerPool.Heavy.Run<(double Radius, Village Village), DartList<VillageMeshes>>((a0) => VillageControllerLib._villageMeshes(a0), (Radius: radius, Village: v));
            if (seed != _seed)
            {
                return;
            }
            var node = new Node(name: $"aldea-{v.Id}");
            _villageNodes[v.Id] = node;
            _root.Add(node);
            Folk.Load(v, _reachOf(v));
            foreach (var part in parts)
            {
                _parts.Add((node, part));
            }
        }
        finally
        {
            _building.Remove(v.Id);
        }
    }

    public void _uploadPart()
    {
        if (_parts.IsEmpty)
        {
            return;
        }
        var (node, meshes) = _parts.RemoveAt(0L);
        // Si la aldea ya se olvidó, su trozo no se sube.
        if (node.Parent is null)
        {
            return;
        }
        foreach (var it23_ in DartList<(VillageMesh, PhysicallyBasedMaterial)>.Of(new (VillageMesh, PhysicallyBasedMaterial)[]
        {
            (meshes.Solid, _solid),
            (meshes.Windows, _windows),
        }))
        {
            var m = it23_.Item1;
            var mat = it23_.Item2;
            if (m.Indices.IsEmpty)
            {
                continue;
            }
            node.Add(D.Also(new Node(name: "aldea-malla", mesh: new Mesh(MeshGeometry.FromMeshData(MeshData.Build(positions: m.Positions, normals: m.Normals, colors: m.Colors, texCoords: m.Uvs, indices: D.Wide(m.Indices))), mat)), o24_ =>
            {
                o24_.ShadowCastingMode = ShadowCastingMode.Off;
                o24_.Layers = RenderLayers.Clouds;
            }));
        }
    }

    /// <summary>Draws de las aldeas en escena (para el presupuesto).</summary>
    public long VillageDraws
    {
        get => _villageNodes.Values.Fold(0L, (long n, Node node) => n + ((node is { } t25_ ? ((long?)t25_.Children.Length) : default(long?)) ?? 0));
    }

    public void _ensurePeopleMeshes()
    {
        if (_bodies is not null)
        {
            return;
        }
        var (body, head) = PersonMesh.Build();
        InstancedMesh make(VillageMesh m)
        {
            return new InstancedMesh(geometry: MeshGeometry.FromMeshData(MeshData.Build(positions: m.Positions, normals: m.Normals, colors: m.Colors, texCoords: m.Uvs, indices: D.Wide(m.Indices))), material: D.Also(new PhysicallyBasedMaterial(), o26_ =>
            {
                o26_.BaseColorFactor = Vector4.Create(1.0, 1.0, 1.0, 1.0);
                o26_.VertexColorWeight = 1.0;
                o26_.EmissiveFactor = Vector4.Create(0.04, 0.035, 0.03, 1.0);
                o26_.RoughnessFactor = 0.85;
            }), cullInstances: true);
        }
        _bodies = make(body);
        _heads = make(head);
        foreach (var it27_ in DartList<(InstancedMesh, string)>.Of(new (InstancedMesh, string)[]
        {
            (_bodies, "aldeanos"),
            (_heads, "cabezas"),
        }))
        {
            var mesh = it27_.Item1;
            var name = it27_.Item2;
            _root.Add(D.Also(new Node(name: name), o28_ =>
            {
                o28_.AddComponent(new InstancedMeshComponent(mesh));
                o28_.ShadowCastingMode = ShadowCastingMode.Off;
                o28_.Layers = RenderLayers.Clouds;
            }));
        }
    }

    public void _scanPeople(VillageWorld world)
    {
        double r = Game.Config.Radius;
        var now = D.Build(new DartSet<long>(), l29_ =>
        {
            foreach (var v in world.Near(_me, PeopleReach + 30L, r))
            {
                if (_distanceTo(v) - v.Radius < PeopleReach)
                {
                    l29_.Add(v.Id);
                }
            }
        });
        // Quién de ahí se mudó a una base (§15.1): si cambia, se rearma.
        var gone = D.Build(new DartSet<string>(), l30_ =>
        {
            if (IsRecruited is not null)
            {
                foreach (long id in now)
                {
                    foreach (var p in world.Village(id).People)
                    {
                        if (IsRecruited(p.Id))
                        {
                            l30_.Add(p.Id);
                        }
                    }
                }
            }
        });
        if (CollectionsLib.SetEquals<long>(now, _activeVillages) && CollectionsLib.SetEquals<string>(gone, _awayIds))
        {
            return;
        }
        var o31_ = _awayIds;
        o31_.Clear();
        o31_.AddAll(gone);
        var o32_ = _activeVillages;
        o32_.Clear();
        o32_.AddAll(now);
        _ensurePeopleMeshes();
        var old = D.Build(new DartMap<string, double>(), l33_ =>
        {
            foreach (var p in _people)
            {
                l33_[p.PersonValue.Id] = p.Fade;
            }
        });
        _people.Clear();
        _steles.Clear();
        _bodies.ClearInstances();
        _heads.ClearInstances();
        var zero = new Matrix4(default(Matrix4.CtorZero));
        foreach (long id in now)
        {
            var v = world.Village(id);
            var (e1, e2) = v.Basis;
            foreach (var p in v.People)
            {
                if (gone.Contains(p.Id))
                {
                    continue;
                }
                // La liga en pausa (dueño 2026-12-11): sin maestros, consejo ni
                // campeón; el estadio queda como edificio.
                if (Paused.League && (p.Role == VillagerRole.Master))
                {
                    continue;
                }
                var c = _linear(p.Tint);
                // La raza da el cuerpo (alto y ancho) y el color de la piel (§14.1).
                var folk = world.Roster[(p.Folk >= 0) ? p.Folk : v.Folk];
                var skin = _linear(folk.Skin);
                skin.X /= _skin0.X;
                skin.Y /= _skin0.Y;
                skin.Z /= _skin0.Z;
                _bodies.AddInstance(zero, color: Vector4.Create(c.X, c.Y, c.Z, 1.0));
                _heads.AddInstance(zero, color: Vector4.Create(D.Clamp((double)skin.X, 0.0, 1.6), D.Clamp((double)skin.Y, 0.0, 1.6), D.Clamp((double)skin.Z, 0.0, 1.6), 1.0));
                _people.Add(D.Also(new Person(v, p, e1, e2), o34_ =>
                {
                    o34_.Fade = old.Get(p.Id) ?? 0.0;
                    o34_.Tall = folk.Height;
                    o34_.Wide = folk.Girth;
                }));
                if (_mats.Length < _people.Length)
                {
                    _mats.Add(new Matrix4(default(Matrix4.CtorZero)));
                }
            }
            // Las estelas de las ruinas cercanas (§14.3).
            for (long i = 0; i < v.Buildings.Length; i++)
            {
                var b = v.Buildings[i];
                if (b.Kind != BuildingKind.Stele)
                {
                    continue;
                }
                long k = _steles.Where((Stele x) => x.Village == v).Length;
                var up = v.At(b.U, b.V, r);
                _steles.Add(new Stele(v, k, up * (r + b.Floor + b.Height * 0.6)));
            }
        }
    }

    public static Vector3 _linear(long hex)
    {
        double lin(long c)
        {
            return D.Pow((double)c / 255, 2.2);
        }
        return Vector3.Create(lin((D.Shr(hex, 16)) & 255), lin((D.Shr(hex, 8)) & 255), lin(hex & 255));
    }

    public void _animatePeople(double dt)
    {
        var bodies = _bodies;
        var heads = _heads;
        if ((bodies is null) || (heads is null) || _people.IsEmpty)
        {
            return;
        }
        double r = Game.Config.Radius;
        var me = _me;
        double h = Hour;
        double sph = SecondsPerHour;
        {
            var ms = _mats;
            for (long i = 0; i < _people.Length; i++)
            {
                var s = _people[i];
                var p = s.PersonValue;
                var v = s.Village;
                Routine.Pose(p, h, sph, _pose, pace: Routine.Speed * v.Scale);
                // Dirección del punto (u, v) y posición sobre el suelo.
                var o35_ = _up;
                o35_.SetValues(v.X + ((s.E1.X * _pose.U + s.E2.X * _pose.V) / r), v.Y + ((s.E1.Y * _pose.U + s.E2.Y * _pose.V) / r), v.Z + ((s.E1.Z * _pose.U + s.E2.Z * _pose.V) / r));
                o35_.Normalize();
                _p.SetFrom(_up);
                _p.Scale(r + _pose.H);
                double dx = me.X - _p.X;
                double dy = me.Y - _p.Y;
                double dz = me.Z - _p.Z;
                double dist = System.Math.Sqrt(dx * dx + dy * dy + dz * dz);
                s.Distance = dist;
                // Para el objetivo único de la E (`recursos.md` §5.1).
                s.At.SetFrom(_p);
                s.Visible = _pose.Visible;
                double target = (_pose.Visible && dist < PeopleReach) ? 1.0 : 0.0;
                s.Fade = D.Clamp((double)(s.Fade + ((target > s.Fade) ? dt : -dt) * 2L), 0.0, 1.0);
                var m = ms[i];
                if (s.Fade <= 0L)
                {
                    m.SetZero();
                    continue;
                }
                // Hacia dónde mira: su camino, o hacia ti si está quieto y cerca.
                double heading = _pose.Heading;
                _fwd.SetValues(s.E1.X * System.Math.Cos(heading) + s.E2.X * System.Math.Sin(heading), s.E1.Y * System.Math.Cos(heading) + s.E2.Y * System.Math.Sin(heading), s.E1.Z * System.Math.Cos(heading) + s.E2.Z * System.Math.Sin(heading));
                if ((!_pose.Moving) && dist < 3L)
                {
                    _fwd.SetValues(dx, dy, dz);
                }
                double along = _fwd.Dot(_up);
                var o36_ = _fwd;
                o36_.X -= _up.X * along;
                o36_.Y -= _up.Y * along;
                o36_.Z -= _up.Z * along;
                if (_fwd.Length2 < 1e-10)
                {
                    _fwd.SetFrom(s.E1);
                }
                _fwd.Normalize();
                // Vaivén quieto, paso al caminar y ritmo al trabajar (§14.4).
                s.Phase += dt * (_pose.Moving ? (double)(9L) : (double)((_pose.Working ? 3.2 : 0.8)));
                double sway = (_pose.Moving || _pose.Working) ? 0.0 : System.Math.Sin(s.Phase + s.Seed) * 0.12;
                if (sway != 0)
                {
                    _side.SetFrom(_up);
                    _side.CrossInto(_fwd, _side);
                    _fwd.Scale(System.Math.Cos(sway));
                    _fwd.AddScaled(_side, System.Math.Sin(sway));
                    _fwd.Normalize();
                }
                double bob = _pose.Moving ? System.Math.Abs((System.Math.Sin(s.Phase))) * 0.008 * v.Scale : 0.0;
                _side.SetFrom(_up);
                _side.CrossInto(_fwd, _side);
                // derecha = arriba × frente
                // Trabaja: se agacha y se alza (cavar, martillar), desde los pies.
                _tu.SetFrom(_up);
                if (_pose.Working)
                {
                    double bend = 0.42 * (0.5 + 0.5 * System.Math.Sin(s.Phase + s.Seed));
                    double cb = System.Math.Cos(bend);
                    double sb = System.Math.Sin(bend);
                    _tf.SetFrom(_fwd);
                    var o37_ = _fwd;
                    o37_.Scale(cb);
                    o37_.AddScaled(_up, -sb);
                    var o38_ = _tu;
                    o38_.Scale(cb);
                    o38_.AddScaled(_tf, sb);
                }
                double k = s.Fade * s.Fade * (3L - 2L * s.Fade);
                double kw = k * s.Wide * v.Scale;
                double kh = k * s.Tall * v.Scale;
                float[] st = m.Storage;
                st[0] = (float)(_side.X * kw);
                st[1] = (float)(_side.Y * kw);
                st[2] = (float)(_side.Z * kw);
                st[3] = (float)(0.0);
                st[4] = (float)(_tu.X * kh);
                st[5] = (float)(_tu.Y * kh);
                st[6] = (float)(_tu.Z * kh);
                st[7] = (float)(0.0);
                st[8] = (float)(_fwd.X * kw);
                st[9] = (float)(_fwd.Y * kw);
                st[10] = (float)(_fwd.Z * kw);
                st[11] = (float)(0.0);
                st[12] = (float)(_p.X + _up.X * bob);
                st[13] = (float)(_p.Y + _up.Y * bob);
                st[14] = (float)(_p.Z + _up.Z * bob);
                st[15] = (float)(1.0);
            }
        }
        void copy(DartList<Matrix4> @out)
        {
            for (long i = 0; i < @out.Length && i < _mats.Length; i++)
            {
                @out[i].SetFrom(_mats[i]);
            }
        }
        bodies.UpdateInstanceTransforms(copy, recomputeWinding: false);
        heads.UpdateInstanceTransforms(copy, recomputeWinding: false);
    }

    /// <summary>Aldeanos dibujándose ahora (para la medición).</summary>
    public long PeopleShown
    {
        get => _people.Where((Person p) => p.Fade > 0L).Length;
    }

    public Person _nearestPerson(double reach)
    {
        Person best = default;
        foreach (var s in _people)
        {
            if ((!s.Visible) || s.Fade < 0.9 || s.Distance > reach)
            {
                continue;
            }
            if ((best is null) || s.Distance < best.Distance)
            {
                best = s;
            }
        }
        return best;
    }

    public void _ensureSmokeMeshes()
    {
        if (_puffs is not null)
        {
            return;
        }
        InstancedMesh make(VillageMesh m, Material mat)
        {
            return new InstancedMesh(geometry: MeshGeometry.FromMeshData(MeshData.Build(positions: m.Positions, normals: m.Normals, colors: m.Colors, texCoords: m.Uvs, indices: D.Wide(m.Indices))), material: mat, cullInstances: true);
        }
        _puffs = make(SmokeMesh.Puff(), _smokeMat);
        _lights = make(SmokeMesh.Light(), _lightMat);
        foreach (var it39_ in DartList<(InstancedMesh, string)>.Of(new (InstancedMesh, string)[]
        {
            (_puffs, "humo"),
            (_lights, "luces-lejanas"),
        }))
        {
            var mesh = it39_.Item1;
            var name = it39_.Item2;
            _root.Add(D.Also(new Node(name: name), o40_ =>
            {
                o40_.AddComponent(new InstancedMeshComponent(mesh));
                o40_.ShadowCastingMode = ShadowCastingMode.Off;
                o40_.Layers = RenderLayers.Clouds;
            }));
        }
    }

    public void _scanSmoke(VillageWorld world)
    {
        double r = Game.Config.Radius;
        var now = D.Build(new DartSet<long>(), l41_ =>
        {
            foreach (var v in world.Near(_me, SmokeReach, r))
            {
                if (v.Inhabited && v.Buildings.IsNotEmpty)
                {
                    l41_.Add(v.Id);
                }
            }
        });
        if (CollectionsLib.SetEquals<long>(now, _smokeIds))
        {
            return;
        }
        var o42_ = _smokeIds;
        o42_.Clear();
        o42_.AddAll(now);
        _ensureSmokeMeshes();
        _chimneys.Clear();
        _puffs.ClearInstances();
        _lights.ClearInstances();
        double windAngle = D.Mod((world.Villages.Length * 1.7 + (_seed ?? 0) * 0.37), 6.28);
        var ids = now.ToList();
        ids.Sort((long a, long b) => D.Compare(_distanceTo(world.Village(a)), _distanceTo(world.Village(b))));
        foreach (long id in ids)
        {
            var v = world.Village(id);
            var (n, height, size) = (((long, double, double))(v.Kind switch
            {
                var c43_ when c43_ == VillageKind.Hamlet => (1L, 10.0, 0.9),
                var c44_ when (c44_ == VillageKind.City || c44_ == VillageKind.Metropolis) => (4L, 20.0, 1.6),
                _ => (2L, 14.0, 1.2),
            }));
            var (e1, e2) = v.Basis;
            long made = 0;
            foreach (var b in v.Buildings)
            {
                if (made >= n || _chimneys.Length >= MaxChimneys)
                {
                    break;
                }
                if ((b.Kind != BuildingKind.House) && (b.Kind != BuildingKind.Market))
                {
                    continue;
                }
                var up = v.At(b.U, b.V, r);
                var wind = ((e1 * System.Math.Cos(windAngle)) + (e2 * System.Math.Sin(windAngle)));
                wind.Normalize();
                _chimneys.Add(new Chimney(up * (r + b.Floor + b.Height + b.Depth * 0.35), up, wind, height, size, D.Mod((v.Id * 0.618 + made * 0.37), 1L)));
                made++;
            }
        }
        _lightsOut = false;
        _smokeAt = DartDouble.NegativeInfinity;
        var zero = new Matrix4(default(Matrix4.CtorZero));
        for (long i = 0; i < _chimneys.Length; i++)
        {
            for (long k = 0; k < _puffsPer; k++)
            {
                _puffs.AddInstance(zero);
            }
            _lights.AddInstance(zero);
        }
    }

    public static double _smooth(double a, double b, double x)
    {
        double t = D.Clamp((double)((x - a) / (b - a)), 0.0, 1.0);
        return t * t * (3L - 2L * t);
    }

    public void _animateSmoke()
    {
        var puffs = _puffs;
        var lights = _lights;
        if ((puffs is null) || (lights is null) || _chimneys.IsEmpty)
        {
            return;
        }
        // Solo las que quedan frente a la cámara, y no más seguido de lo que
        // se nota a esa distancia (`rendimiento.md` §10.19).
        var view = Game.ViewCone;
        double wait = DartDouble.Infinity;
        foreach (var c in _chimneys)
        {
            if ((view is not null) && view.Hides(c.Middle, c.Height * 0.9 + c.Size))
            {
                continue;
            }
            double near = System.Math.Max(0.0, c.Middle.DistanceTo(Game.CameraPosition) - c.Height * 0.9);
            wait = System.Math.Min(wait, FarMotion.Period(near, c.Height / 9L));
        }
        if (_clock - _smokeAt < wait && (!FarMotion.Always))
        {
            return;
        }
        _smokeAt = _clock;
        double night = _nightness();
        // De día blanco cálido; de noche casi no se ve.
        double day = 1L - night * 0.8;
        _smokeMat.BaseColorFactor = Vector4.Create(day, day, day * 1.02, 1.0);
        var me = _me;
        double t = _clock;
        puffs.UpdateInstanceTransforms((DartList<Matrix4> @out) =>
        {
            for (long c = 0; c < _chimneys.Length; c++)
            {
                var ch = _chimneys[c];
                double d = ch.Base.DistanceTo(me);
                // Lejos se encoge hasta desaparecer: nada aparece de golpe.
                double far = 1L - _smooth(SmokeFade, SmokeReach, d);
                for (long k = 0; k < _puffsPer; k++)
                {
                    long i = c * _puffsPer + k;
                    var m = @out[i];
                    // Cada bocanada tarda ~14 s en subir toda la columna: nace chica
                    // y casi opaca, crece y se desvanece al subir.
                    double ph = D.Mod(((t / 14L) + ((double)k / _puffsPer) + ch.Seed), 1L);
                    double sc = ch.Size * (0.15 + 0.85 * ph) * _smooth(0.0, 0.08, ph) * far;
                    double alpha = 0.5 * D.Pow(1L - ph, 1.3) * _smooth(0.0, 0.1, ph) * far;
                    puffs.SetInstanceColor(i, D.Also(_puffColor, o46_ => { o46_.SetValues(1.0, 1.0, 1.0, alpha); }));
                    if (sc <= 1e-4 || alpha <= 0.005)
                    {
                        m.SetZero();
                        continue;
                    }
                    double wob = System.Math.Sin(t * 0.7 + k * 1.9 + ch.Seed * 6L) * 0.15 * ph;
                    var o47_ = _q;
                    o47_.SetFrom(ch.Base);
                    o47_.AddScaled(ch.Up, ph * ch.Height);
                    o47_.AddScaled(ch.Wind, D.Pow(ph, 1.5) * ch.Height * 0.35 + wob);
                    m.SetIdentity();
                    m.SetTranslation(_q);
                    m.ScaleByDouble(sc, sc, sc, 1.0);
                }
            }
        }, recomputeWinding: false);
        // De día miden cero: se escriben una vez.
        if (night <= 0L && _lightsOut)
        {
            return;
        }
        _lightsOut = night <= 0L;
        lights.UpdateInstanceTransforms((DartList<Matrix4> @out) =>
        {
            for (long c = 0; c < _chimneys.Length; c++)
            {
                var ch = _chimneys[c];
                double d = ch.Base.DistanceTo(me);
                // ~3 px a cualquier distancia; de cerca ya se ven las ventanas.
                double sc = 0.0013 * d * night * _smooth(200.0, 300.0, d) * (1L - _smooth(SmokeFade, SmokeReach, d));
                var m = @out[c];
                if (sc <= 1e-4)
                {
                    m.SetZero();
                    continue;
                }
                var o48_ = _q;
                o48_.SetFrom(ch.Base);
                o48_.AddScaled(ch.Up, -0.2);
                m.SetIdentity();
                m.SetTranslation(_q);
                m.ScaleByDouble(sc, sc, sc, 1.0);
            }
        }, recomputeWinding: false);
    }

    /// <summary>Bocanadas y luces lejanas en escena (para la medición).</summary>
    public long SmokeColumns
    {
        get => _chimneys.Length;
    }

    /// <summary>
    /// Solo con `--prueba`: deja al jugador a pie, desmontado, en el borde
    /// del asentamiento más cercano del tipo que toca (caserío, pueblo,
    /// ciudad, ruina; cada llamada pasa al siguiente), mirando a su centro.
    /// True si lo hizo (§14.9).
    /// </summary>
    public bool TestJump(bool dev = false)
    {
        var world = _world;
        var config = Game.Config;
        if (((!TestMode.On) && (!dev)) || (world is null) || (config is null))
        {
            return false;
        }
        double r = config.Radius;
        var me = _me.Normalized();
        for (long tries = 0; tries < _testKinds.Length; tries++)
        {
            var kind = _testKinds[_testNext];
            _testNext = D.Mod((_testNext + 1), _testKinds.Length);
            Village best = default;
            double bd = DartDouble.Infinity;
            foreach (var v in world.Villages)
            {
                if (v.Kind != kind)
                {
                    continue;
                }
                // El ermitaño no cuenta como caserío.
                if ((kind == VillageKind.Hamlet) && v.People.Length < 2)
                {
                    continue;
                }
                double d = System.Math.Acos(D.Clamp((double)v.Direction.Dot(me), -1.0, 1.0)) * r;
                if (d < bd)
                {
                    bd = d;
                    best = v;
                }
            }
            if (best is null)
            {
                continue;
            }
            var up = best.Direction;
            // Desde el lado del jugador (o desde e1 si ya está encima), justo
            // pasando la última casa, en seco.
            var side = me - (up * me.Dot(up));
            if (side.Length2 < 1e-12)
            {
                side = best.Basis.Item1;
            }
            side.Normalize();
            var foot = _edgeSpot(best, side, r) ?? up;
            _jumpSpot = (foot * Game.FlightWorld.SurfaceRadius(foot), up * r);
            Game.Respawn();
            _jumpSpot = null;
            var folk = world.Roster[best.Folk];
            _notice($"Prueba: {best.KindLabel} {best.Name}", detail: ($"{folk.Name} ({folk.Fate.EnumName}) · estaba a " + $"{D.Round((bd / 100L)) * 100} u · F12: el siguiente tipo"), secs: 6.0);
            return true;
        }
        return false;
    }

    /// <summary>
    /// Un punto en seco, pasando el edificio más lejano (muralla incluida),
    /// a ≥ 3 u de todo muro y calle y en suelo parejo; empieza por el lado
    /// [side] y gira. Null si no hay ninguno (§14.9).
    /// </summary>
    public Vector3 _edgeSpot(Village v, Vector3 side, double r)
    {
        var (e1, e2) = v.Basis;
        double edge = v.ClearRadius - ((v.Kind == VillageKind.Ruin) ? (double)(3L) : (double)(Village.ClearMargin));
        double a0 = System.Math.Atan2(side.Dot(e2), side.Dot(e1));
        Vector3 at(double u, double w)
        {
            var o49_ = (v.Direction + (((e1 * u) + (e2 * w)) / r));
            o49_.Normalize();
            return o49_;
        }
        double g(double u, double w)
        {
            return Game.FlightWorld.SurfaceRadius(at(u, w)) - r;
        }
        Vector3 dry = default;
        foreach (double @out in DartList<double>.Of(new double[] { 4.0, 7.0, 11.0 }))
        {
            for (long t = 0; t < 16; t++)
            {
                // 0, +1, −1, +2, −2…: lo más cerca posible de tu lado.
                long step = (D.DivInt((t + 1), 2)) * (D.IsOdd(t) ? 1L : -1L);
                double ang = a0 + ((step * System.Math.PI) / 8L);
                double u = System.Math.Cos(ang) * (edge + @out);
                double w = System.Math.Sin(ang) * (edge + @out);
                double h = g(u, w);
                if (h <= 0.8)
                {
                    continue;
                }
                dry ??= at(u, w);
                if (!v.ClearOf(u, w, 3.0))
                {
                    continue;
                }
                // Parejo: sin barranco ni pared de roca delante.
                double hu = g(u + System.Math.Cos(ang) * 1.5, w + System.Math.Sin(ang) * 1.5);
                double hd = g(u - System.Math.Cos(ang) * 1.5, w - System.Math.Sin(ang) * 1.5);
                if (System.Math.Abs((hu - h)) > 1.2 || System.Math.Abs((hd - h)) > 1.2)
                {
                    continue;
                }
                return at(u, w);
            }
        }
        return dry;
    }

    // ── Llegar a un lugar (§14.5) ──────────────────────────────────────
    public void _scanArrival(VillageWorld world)
    {
        double r = Game.Config.Radius;
        foreach (var v in world.Near(_me, 80.0, r))
        {
            if ((v.Kind == VillageKind.Camp) || _progress.Visited.Contains(v.Id))
            {
                continue;
            }
            if (_distanceTo(v) > 60L)
            {
                continue;
            }
            _progress.Visited.Add(v.Id);
            _changed();
            var folk = world.Roster[v.Folk];
            if (v.Kind == VillageKind.Ruin)
            {
                _notice($"Ruinas de {v.Name}", detail: $"Aquí vivían los {folk.Name}. Busca sus estelas.", secs: 6.0);
            }
            else
            {
                _notice($"Llegaste a {v.Name}", detail: ($"{DartString.ToUpperCase(DartString.At(v.KindLabel, 0L))}{DartString.Substring(v.KindLabel, 1L)} " + $"{folk.OfThem}" + $"{((MapPlaces.KindOf(v.Kind) is not null) ? " · quedó en tu mapa (M)" : "")}"), secs: 5.0);
            }
            return;
        }
    }

    public void _scanChatter(VillageWorld world)
    {
        if (_clock < _chatterAt || (((VillagePanel)(object)Panel.Value) is not null))
        {
            return;
        }
        Person who = default;
        foreach (var s in _people)
        {
            if ((!s.Visible) || s.Fade < 0.9 || s.Distance > ChatterReach)
            {
                continue;
            }
            if (s.SayUntil > _clock || (s.PersonValue.Role == VillagerRole.Master))
            {
                continue;
            }
            if ((who is null) || s.Distance < who.Distance)
            {
                who = s;
            }
        }
        if (who is null)
        {
            return;
        }
        _chatterAt = _clock + ChatterEvery;
        var p = who.PersonValue;
        var v = who.Village;
        var folk = world.Roster[(p.Folk >= 0) ? p.Folk : v.Folk];
        var lines = VillageChatter.Lines(v, p, folk, Hour);
        _chatterSalt = _chatterSalt * 1103515245 + 12345 + D.Hash(p.Id);
        who.Said = VillageChatter.Pick(lines, D.Shr(_chatterSalt, 8), who.Said);
        who.SayUntil = _clock + ChatterLasts;
        Speech.Value = (Line: who.Said, Who: $"{p.Name} · {folk.Name}");
        _speechUntil = who.SayUntil;
    }

    public Stele _nearestStele()
    {
        Stele best = default;
        double bd = SteleReach;
        foreach (var st in _steles)
        {
            double d = st.At.DistanceTo(_me);
            if (d < bd)
            {
                bd = d;
                best = st;
            }
        }
        return best;
    }

    public void _readStele(Stele st)
    {
        var world = _world;
        var v = st.Village;
        var folk = world.Roster[v.Folk];
        var story = world.Chronicles[v.Folk];
        bool firstOfFolk = !_progress.Lore.Any((string id) =>
        {
            var parts = DartString.Split(id, ":");
            long? vid = (parts.Length > 1) ? (long?)(DartInt.TryParse(parts[1])) : (long?)(null);
            return (vid is not null) && vid.Value < world.Villages.Length && (world.Village(vid.Value).Folk == v.Folk);
        });
        if (_progress.Lore.Add(st.Id))
        {
            _changed();
        }
        _options = new DartList<Option>();
        Panel.Value = new VillagePanel(title: $"Estela de {v.Name}", subtitle: $"Ruinas {folk.OfThem} · {st.K + 1} de 3", talk: story.Stele(st.K), options: new DartList<string>(), message: firstOfFolk ? (string)($"Nuevo en la Crónica: los {folk.Name}") : (string)(null));
    }

    public void _scanInvite()
    {
        var current = _invite;
        if (current is not null)
        {
            if (current.Distance > InviteReach + 3L || (!current.Visible))
            {
                _invite = null;
                Hud.Value = null;
            }
            return;
        }
        if ((((VillagePanel)(object)Panel.Value) is not null) || Duels.Busy)
        {
            return;
        }
        foreach (var s in _people)
        {
            var p = s.PersonValue;
            if ((p.Role != VillagerRole.Trainer) || (!s.Visible) || s.Fade < 1L)
            {
                continue;
            }
            if (s.Distance > InviteReach)
            {
                continue;
            }
            if (_progress.TrainersBeaten.Get(p.Id) == Day)
            {
                continue;
            }
            if ((_declined.Get(p.Id) ?? (-1e9)) > _clock - 120L)
            {
                continue;
            }
            _invite = s;
            Hud.Value = new VillageHud($"{p.Name} te invita a un duelo (Nv {((DuelCreature)(object)p.Team.Last).Level})", detail: "E: aceptar · Esc: no, gracias");
            return;
        }
    }

    /// <summary>
    /// E: acepta una invitación, habla con el aldeano cercano o enfrenta a
    /// un legendario. True si lo atendió.
    /// </summary>
    public bool Interact()
    {
        if (_world is null)
        {
            return false;
        }
        var inv = _invite;
        if (inv is not null)
        {
            _invite = null;
            Hud.Value = null;
            _duelTrainer(inv);
            return true;
        }
        if (((VillagePanel)(object)Panel.Value) is not null)
        {
            Close();
            return true;
        }
        var legend = _nearestLegend();
        if (legend is not null)
        {
            _duelLegend(legend);
            return true;
        }
        var s = _nearestPerson(TalkReach);
        if (s is null)
        {
            var st = _nearestStele();
            if (st is null)
            {
                return false;
            }
            _readStele(st);
            return true;
        }
        _open(s, talk: true);
        return true;
    }

    /// <summary>
    /// Hay una invitación a duelo o un panel abierto: la E es de ellos
    /// antes que del objetivo único (`recursos.md` §5.1).
    /// </summary>
    public bool WantsE
    {
        get => (_invite is not null) || (((VillagePanel)(object)Panel.Value) is not null);
    }

    /// <summary>
    /// Aldeanos y legendarios que la E puede tomar como objetivo único
    /// (`recursos.md` §5.1).
    /// </summary>
    public IEnumerable<InteractOffer> InteractOffers()
    {
        if (_world is null)
        {
            yield break;
        }
        foreach (var l in _legends.Values)
        {
            var body = l.Body;
            if ((body is null) || l.Fade <= 0.9)
            {
                continue;
            }
            double size = body.Genome.Size;
            double r = size * 0.8;
            yield return new InteractOffer(key: ("legendario", l.Legend.Number), point: body.Center.Clone(), radius: r, reach: LegendTalk + size - r, label: $"E  Enfrentar a {l.Legend.Species.Name}", name: l.Legend.Species.Name, act: () =>
            {
                _duelLegend(l);
                return true;
            });
        }
        foreach (var st in _steles)
        {
            if (st.At.DistanceTo(_me) > InteractPicker.MaxRange + 1L)
            {
                continue;
            }
            yield return new InteractOffer(key: ("estela", st.Id), point: st.At.Clone(), radius: 0.15, reach: SteleReach, label: "E  Leer la estela", name: $"Estela de {st.Village.Name}", act: () =>
            {
                _readStele(st);
                return true;
            });
        }
        foreach (var s in _people)
        {
            if ((!s.Visible) || s.Fade < 0.9 || s.Distance > InteractPicker.MaxRange + 1L)
            {
                continue;
            }
            var up = s.At.Normalized();
            yield return new InteractOffer(key: ("aldeano", s.PersonValue.Id), point: s.At + (up * 0.11), radius: 0.08, reach: TalkReach, label: $"E  Hablar con {s.PersonValue.Name}", name: s.PersonValue.Name, act: () =>
            {
                _open(s, talk: true);
                return true;
            });
        }
    }

    /// <summary>Esc: rechaza la invitación o cierra el panel. True si lo atendió.</summary>
    public bool Cancel()
    {
        var inv = _invite;
        if (inv is not null)
        {
            _declined[inv.PersonValue.Id] = _clock;
            _invite = null;
            Hud.Value = null;
            return true;
        }
        if (((VillagePanel)(object)Panel.Value) is not null)
        {
            Close();
            return true;
        }
        return false;
    }

    public bool PanelOpen
    {
        get => ((VillagePanel)(object)Panel.Value) is not null;
    }

    /// <summary>
    /// Abre el panel de [p], de una aldea que no está en el mundo de las
    /// aldeas: el pueblo del lomo de un colosal (`colosales.md` §10.1).
    /// Sus trueques, enseñanzas y amistad se guardan como los de cualquiera.
    /// </summary>
    public void TalkTo(Village v, Villager p)
    {
        var (e1, e2) = v.Basis;
        _open(new Person(v, p, e1, e2), talk: true);
    }

    public void Close()
    {
        Panel.Value = null;
        _options = new DartList<Option>();
    }

    /// <summary>1–6 con el panel abierto: elige una opción.</summary>
    public bool Choose(long index)
    {
        if (((VillagePanel)(object)Panel.Value) is null)
        {
            return false;
        }
        if (index >= 0 && index < _options.Length)
        {
            _options[index].Run();
        }
        return true;
    }

    public void _open(Person s, bool talk = false, string message = null)
    {
        var p = s.PersonValue;
        var v = s.Village;
        if (talk)
        {
            _talkLine = VillageRules.Talk(p, v, _progress, Day, Hour);
            _changed();
        }
        DartList<Option> opts = new DartList<Option>();
        var inv = Inventory();
        switch (p.Role)
        {
            case var c50_ when c50_ == VillagerRole.Trader:
                var offers = VillageRules.Offers(p, v);
                long n = VillageRules.VisibleOffers(p, _progress);
                for (long i = 0; i < n; i++)
                {
                    var o = offers[i];
                    opts.Add(new Option($"Trueque: {o.Label} (quedan {VillageRules.UsesLeft(o, _progress, Day)})", () =>
                    {
                        var why = VillageRules.TradeBlocked(o, _progress, inv, Day);
                        if (why is null)
                        {
                            VillageRules.Trade(o, p, _progress, inv, Day);
                            _changed();
                        }
                        _open(s, message: why ?? $"Hecho: recibes {Items.Of(o.Get).Name} ×{o.GetCount}");
                    }));
                }
                if (n < offers.Length)
                {
                    opts.Add(new Option("(más ofertas con más confianza)", () => { _open(s, message: "Vuelve a charlar otro día"); }));
                }
                // Cosecha y pesca por semillas raras y equipo de montura
                // (`pesca_y_cocina.md` §6.6).
                foreach (var o in HarvestBarter.Offers(p))
                {
                    opts.Add(new Option($"Trueque: {o.Label} (quedan {VillageRules.UsesLeft(o, _progress, Day)})", () =>
                    {
                        var why = VillageRules.TradeBlocked(o, _progress, inv, Day);
                        if (why is null)
                        {
                            VillageRules.Trade(o, p, _progress, inv, Day);
                            _changed();
                        }
                        _open(s, message: why ?? $"Hecho: recibes {Items.Of(o.Get).Name} ×{o.GetCount}");
                    }));
                }
                break;
            case var c51_ when c51_ == VillagerRole.Sage:
                var w2 = _world;
                if ((w2 is not null) && w2.Chronicles.IsNotEmpty)
                {
                    var folk = w2.Roster[(p.Folk >= 0) ? p.Folk : v.Folk];
                    var story = w2.Chronicles[folk.Id];
                    opts.Add(new Option($"Historia de los {folk.Name}", () =>
                    {
                        long k = D.Mod(System.Math.Abs((Day + D.Hash(p.Id))), story.Chapters.Length);
                        _open(s, message: story.Chapters[k]);
                    }));
                }
                var melody = _melodyFor(v);
                foreach (var t in VillageRules.Teachings(v, melody: melody))
                {
                    if (_progress.Learned.Contains(t))
                    {
                        continue;
                    }
                    opts.Add(new Option($"Aprender: {_pretty(t)}", () =>
                    {
                        var why = VillageRules.TeachBlocked(p, _progress, t);
                        if (why is null)
                        {
                            VillageRules.Teach(p, _progress, t);
                            _changed();
                        }
                        _open(s, message: why ?? $"Aprendiste {_pretty(t)}");
                    }));
                }
                break;
            case var c52_ when c52_ == VillagerRole.Trainer:
                if (_progress.TrainersBeaten.Get(p.Id) != Day)
                {
                    opts.Add(new Option($"Duelo (Nv {((DuelCreature)(object)p.Team.Last).Level})", () =>
                    {
                        Close();
                        _duelTrainer(s);
                    }));
                }
                break;
            case var c53_ when c53_ == VillagerRole.Master:
                var m = _memberFor(p);
                if (m is not null)
                {
                    var why = _world.League.Blocked(m, _progress);
                    opts.Add(new Option(why ?? $"Retar: {m.Title} · Nv {m.Level}", () =>
                    {
                        if (why is not null)
                        {
                            _open(s, message: why);
                            return;
                        }
                        Close();
                        _duelLeague(m, s);
                    }));
                }
                break;
            case var c54_ when c54_ == VillagerRole.Neighbor:
                break;
            default: throw new DartStateError("switch");
        }
        var w = _world;
        if ((w is not null) && (RecruitMove is not null) && RecruitRules.CanRecruit(v, p) && (!((IsRecruited is { } t55_ ? t55_(p.Id) : default(bool?)) ?? false)))
        {
            opts.Add(new Option("Invitar a vivir en tu base", () => { _openRecruit(s); }));
        }
        foreach (var hook in ExtraOptions)
        {
            foreach ((string Label, System.Func<string> Run) o in hook(v, p, _progress.FriendOf(p.Id)))
            {
                opts.Add(new Option(o.Label, () => { _open(s, message: o.Run()); }));
            }
        }
        var q = p.Quest;
        if (q is not null)
        {
            var st = VillageRules.QuestStatus(p, _progress);
            var text = VillageRules.QuestText(q, speciesName: _speciesName);
            if (st == QuestStatus.Offered)
            {
                opts.Add(new Option($"Encargo: {text}", () =>
                {
                    VillageRules.Accept(p, _progress);
                    _changed();
                    _open(s, message: $"Aceptaste: {text}");
                }));
            }
            else if (st == QuestStatus.Accepted)
            {
                opts.Add(new Option($"Entregar: {text}", () =>
                {
                    var @out = VillageRules.TurnIn(p, _progress, inv, _companion());
                    if (@out is not null)
                    {
                        _changed();
                    }
                    _open(s, message: (@out is null) ? $"Todavía no: {text}" : $"Gracias. Recibes {@out}");
                }));
            }
        }
        // Encargo de comida («tráeme 5 truchas», §6.6).
        var food = HarvestBarter.Quest(p.Id);
        if ((food is not null) && ((p.Role == VillagerRole.Neighbor) || (p.Role == VillagerRole.Trader)))
        {
            var st = VillageRules.QuestStatus(p, _progress, quest: food);
            var text = VillageRules.QuestText(food);
            var reward = DartString.ToLowerCase(Items.Of(food.RewardItem).Name);
            if (st == QuestStatus.Offered)
            {
                opts.Add(new Option($"Encargo: {text} (da {reward})", () =>
                {
                    VillageRules.Accept(p, _progress, quest: food);
                    _changed();
                    _open(s, message: $"Aceptaste: {text}");
                }));
            }
            else if (st == QuestStatus.Accepted)
            {
                opts.Add(new Option($"Entregar: {text}", () =>
                {
                    var @out = VillageRules.TurnIn(p, _progress, inv, null, quest: food);
                    if (@out is not null)
                    {
                        _changed();
                    }
                    _open(s, message: (@out is null) ? $"Todavía no: {text}" : $"Gracias. Recibes {@out}");
                }));
            }
        }
        _options = opts;
        long friend = _progress.FriendOf(p.Id);
        Panel.Value = new VillagePanel(title: p.Name, subtitle: ($"{D.S(_roleLabel[p.Role])} de {v.Name}" + $"{((_world is null) ? "" : $" · {(_world.Roster[(p.Folk >= 0) ? p.Folk : v.Folk].Name)}")}" + $" · amistad {friend}"), talk: _talkLine, options: D.Build(new DartList<string>(), l56_ =>
        {
            foreach (var o in opts)
            {
                l56_.Add(o.Label);
            }
        }), message: message);
    }

    /// <summary>El panel de las tres vías para que [s] se mude a tu base.</summary>
    public void _openRecruit(Person s, string message = null)
    {
        var w = _world;
        if (w is null)
        {
            return;
        }
        var p = s.PersonValue;
        var v = s.Village;
        var t = RecruitRules.Terms(w, v, p);
        long f = _progress.FriendOf(p.Id);
        var m = t.Mission;
        string list(DartMap<string, long> items)
        {
            return D.Build(new DartList<string>(), l57_ =>
            {
                foreach (var e in items.Entries)
                {
                    l57_.Add($"{DartString.ToLowerCase(Items.Of(((string)(object)e.Key)).Name)} ×{D.L(e.Value)}");
                }
            }).Join(", ");
        }
        bool taken = RecruitRules.MissionTaken(p, _progress);
        var opts = D.Build(new DartList<Option>(), l58_ =>
        {
            l58_.Add(new Option($"Por amistad ({f} de {RecruitRules.FriendNeeded})", () => { _recruit(s, RecruitWay.Friendship, t); }));
            l58_.Add(new Option($"Pagar: {list(t.Pay)}", () => { _recruit(s, RecruitWay.Payment, t); }));
            if (!taken)
            {
                l58_.Add(new Option($"Misión: {m.Text}", () =>
                {
                    if (f < RecruitRules.ListenFrom)
                    {
                        _openRecruit(s, message: RecruitRules.Blocked(RecruitWay.Mission, t, p, _progress, has: _has));
                        return;
                    }
                    _progress.RecruitMissions.Add(p.Id);
                    _changed();
                    _openRecruit(s, message: $"Aceptaste: {m.Text}");
                }));
            }
            else
            {
                l58_.Add(new Option($"Cumplir la misión: {m.Text}", () => { _recruit(s, RecruitWay.Mission, t); }));
            }
            l58_.Add(new Option("Volver", () => { _open(s); }));
        });
        _options = opts;
        var folk = RecruitRules.FolkOf(w, v, p);
        Panel.Value = new VillagePanel(title: $"Invitar a {p.Name}", subtitle: ($"{RecruitRules.Trade(v, p)} de {v.Name} · {folk.Name}" + $" · amistad {f}"), talk: _recruitLine(p, folk.Name), options: D.Build(new DartList<string>(), l59_ =>
        {
            foreach (var o in opts)
            {
                l59_.Add(o.Label);
            }
        }), message: message);
    }

    public string _recruitLine(Villager p, string folk)
    {
        return ((string)(p.Temper switch
        {
            var c60_ when c60_ == Temper.Kind => "¿Vivir en tu base? Me gustaría ayudar.",
            var c61_ when c61_ == Temper.Grumpy => "No dejo mi casa por cualquiera.",
            var c62_ when c62_ == Temper.Curious => "¿Cómo es tu base? Nunca vi una de cerca.",
            var c63_ when c63_ == Temper.Shy => $"Los {folk} no solemos irnos lejos…",
        }));
    }

    public bool _has(string item, long count)
    {
        return Inventory().Count(item) >= count;
    }

    public void _recruit(Person s, RecruitWay way, RecruitTerms t)
    {
        var w = _world;
        System.Func<(RecruitCraft Craft, long Folk, string FolkName, string Name, long Skin, double Tall, long Tint, string Trade, long VillageId, string VillageName, string VillagerId, RecruitWay Way, double Wide), string> move = RecruitMove;
        if ((w is null) || (move is null))
        {
            return;
        }
        var p = s.PersonValue;
        var v = s.Village;
        var why = RecruitRules.Blocked(way, t, p, _progress, has: _has);
        if (why is not null)
        {
            _openRecruit(s, message: why);
            return;
        }
        (RecruitCraft Craft, long Folk, string FolkName, string Name, long Skin, double Tall, long Tint, string Trade, long VillageId, string VillageName, string VillagerId, RecruitWay Way, double Wide) r = RecruitRules.RecruitOf(w, v, p, way);
        // La granja dice si hay base, cama y lugar antes de cobrar (§15.3).
        var no = (RecruitCheck is { } t64_ ? t64_(r) : default(string));
        if (no is not null)
        {
            _openRecruit(s, message: no);
            return;
        }
        var inv = Inventory();
        foreach (var e in RecruitRules.Cost(way, t).Entries)
        {
            inv.Remove(((string)(object)e.Key), D.L(e.Value));
        }
        _progress.RecruitMissions.Remove(p.Id);
        _changed();
        var said = move(r);
        Close();
        _notice($"{p.Name}: «Junto mis cosas y voy»", detail: said, secs: 6.0);
        // Se va de la aldea: se rearma la gente en el próximo vistazo.
        _activeVillages.Clear();
    }

    public string _pretty(string id)
    {
        if (DartString.StartsWith(id, "melodia_"))
        {
            var l = LegendariesLib.LegendByNumber(DartInt.TryParse(DartString.Substring(id, 8L)) ?? 0);
            return $"la melodía {(_progress.LegendSeen.Contains((l is { } t66_ ? ((long?)t66_.Number) : default(long?))) ? $"de {D.S((l is { } t65_ ? t65_.Species.Name : default(string)))}" : "antigua")}";
        }
        var words = DartString.Split(id, "_").Skip(1L).Join(" ");
        return DartString.StartsWith(id, "receta_") ? $"receta: {words}" : $"pieza: {words}";
    }

    public string _melodyFor(Village v)
    {
        var w = _world;
        for (long i = 0; i < LegendariesLib.Legends.Length; i++)
        {
            if ((LegendariesLib.Legends[i].Condition == LegendCondition.Melody) && (w.LegendHomes[i].TeacherVillage == v.Id))
            {
                return LegendariesLib.Legends[i].Melody;
            }
        }
        return null;
    }

    public string _speciesName(long n)
    {
        var level = Creatures.Codex.LevelOf(n);
        var s = SpeciesOf(n);
        return (s is null) ? $"#{n}" : ((level.Index >= 1) ? s : $"una criatura rara (#{n})");
    }

    /// <summary>Nombre de la especie (del Códice o de los legendarios).</summary>
    public static string SpeciesOf(long n)
    {
        return (LegendariesLib.LegendByNumber(n) is { } t68_ ? t68_.Species.Name : default(string)) ?? (CreatureFamilyLib.SpeciesByNumber(n) is { } t67_ ? t67_.Name : default(string));
    }

    public (long, string)? _companion()
    {
        var c = Creatures.Party.Out;
        if (c is null)
        {
            return null;
        }
        return (c.Genome.Species.Number, c.Genome.Species.Family.EnumName);
    }

    public LeagueMember _memberFor(Villager p)
    {
        var league = _world.League;
        foreach (var m in D.Build(new DartList<LeagueMember>(), l70_ =>
        {
            l70_.AddAll(league.Masters);
            l70_.AddAll(league.Council);
            l70_.Add(league.Champion);
        }))
        {
            if (m.VillagerId == p.Id)
            {
                return m;
            }
        }
        return null;
    }

    // ── Duelos (§8) ────────────────────────────────────────────────────
    public void _duelTrainer(Person s)
    {
        var p = s.PersonValue;
        Duels.RequestDuel(new DuelRequest(id: $"entrenador:{p.Id}", kind: DuelKind.Trainer, title: $"Entrenador {p.Name}", center: _worldPos(s), zoneRadius: 6.0, team: p.Team, coop: false), (DuelOutcome @out) =>
        {
            if (!@out.Won)
            {
                _notice($"{p.Name}: ¡buen duelo! Vuelve cuando quieras");
                return;
            }
            _progress.TrainersBeaten[p.Id] = Day;
            _progress.AddFriend(p.Id, 10L);
            var c = Culture.Of(s.Village.Culture);
            var reward = c.Trades[D.Mod(DartString.Length(p.Name), c.Trades.Length)].Item3;
            Inventory().Add(reward, 2L);
            _changed();
            _notice($"Venciste a {p.Name}", detail: $"Recibes {Items.Of(reward).Name} ×2");
        });
    }

    public void _duelLeague(LeagueMember m, Person s)
    {
        var league = _world.League;
        Duels.RequestDuel(new DuelRequest(id: m.Id, kind: m.Kind, title: m.Title, center: _worldPos(s), zoneRadius: (m.Kind == DuelKind.Master) ? 8.0 : 10.0, team: m.Team), (DuelOutcome @out) =>
        {
            if (!@out.Won)
            {
                _notice($"{m.Title}: entrena y vuelve");
                return;
            }
            league.Win(m, _progress);
            _changed();
            switch (m.Kind)
            {
                case var c71_ when c71_ == DuelKind.Master:
                    _notice($"¡Insignia de {m.ElementLabel}!", detail: $"{_progress.Badges.Length}/{League.BadgesNeeded} insignias");
                    break;
                case var c72_ when c72_ == DuelKind.Council:
                    _notice($"Venciste a {m.Name} del consejo", detail: $"{_progress.Council.Length}/{league.Council.Length}");
                    break;
                default:
                    _notice("¡Eres campeón de la liga!", detail: "Algo despertó en el estadio, a mediodía…", secs: 8.0);
                    break;
            }
        });
    }

    public Vector3 _worldPos(Person s)
    {
        double r = Game.Config.Radius;
        Routine.Pose(s.PersonValue, Hour, SecondsPerHour, _pose, pace: Routine.Speed * s.Village.Scale);
        var d = s.Village.At(_pose.U, _pose.V, r);
        return d * (r + _pose.H);
    }

    public void _scanLegends(VillageWorld world)
    {
        var me = _me;
        double r = Game.Config.Radius;
        var dir = me.Normalized();
        var clouds = Game.CloudField;
        for (long i = 0; i < LegendariesLib.Legends.Length; i++)
        {
            var legend = LegendariesLib.Legends[i];
            var home = world.LegendHomes[i];
            var hd = home.Direction;
            double dist = System.Math.Acos(D.Clamp((double)dir.Dot(hd), -1.0, 1.0)) * r;
            bool near = dist < LegendReach;
            bool wanted = false;
            if (near && (!_progress.LegendDefeated.Contains(legend.Number)))
            {
                double cover = 0.0;
                if (clouds is not null)
                {
                    double mid = (clouds.InnerRadius + clouds.OuterRadius) / 2L;
                    cover = clouds.Patch(hd * mid);
                }
                var c = Creatures.Party.Out;
                wanted = legend.Met(new LegendContext(day: Day, hour: Hour, cloudCover: cover, leagueWon: _progress.LeagueWon, learned: _progress.Learned, companionFamily: (c is { } t73_ ? t73_.Genome.Species.Family.EnumName : default(string)), bondedSpecies: Creatures.Codex.BondedSpecies));
            }
            var live = _legends[legend.Number];
            if (wanted && (live is null))
            {
                _spawnLegend(legend, home, r);
            }
            else if (live is not null)
            {
                live.Wanted = wanted;
            }
        }
    }

    public void _spawnLegend(Legend legend, LegendHome home, double r)
    {
        var live = new LegendLive(legend, home);
        live.Wanted = true;
        _legends[legend.Number] = live;
        long seed = (_seed ?? 0) * 31 + legend.Number;
        VillageControllerLib._legendMeshAsync(legend.Number, seed).Then((CreatureMeshData data) =>
        {
            if (!D.Identical(_legends[legend.Number], live))
            {
                return;
            }
            var g = CreatureGenome.Create(legend.Species, seed);
            var world = (_creatureWorld ??= new FlightCreatureWorld(Game.FlightWorld));
            var up = home.Direction;
            // Solo la manta flota en el aire (sobre su roca, §9). Las demás,
            // serpientes incluidas, se apoyan en el suelo de verdad (o nadan en
            // el agua de verdad): antes las serpientes flotaban a la altura del
            // atlas y quedaban medio enterradas (pedido del dueño, 2026-12-06).
            bool swimmer = legend.Species.Plan == BodyPlan.Manta;
            LocalGround ground = default;
            Vector3 at = default;
            if (swimmer)
            {
                at = up * (r + home.Height);
                // Flota: una columna de «agua» de mentira bajo él.
                ground = new LocalGround(point: up * (r + home.Height - 2L), normal: up, waterHeight: 4.0);
            }
            else
            {
                ground = _broadGround(world, world.GroundPoint(up * r), g.Size);
                bool lying = legend.Species.Plan != BodyPlan.Quadruped;
                at = lying ? ground.Point + (up * ((ground.WaterHeight > 0L) ? ground.WaterHeight * 0.5 : g.SpineRadii()[0])) : ground.Point;
            }
            var heading = _me - at;
            heading = heading - (up * heading.Dot(up));
            if (heading.Length2 < 1e-6)
            {
                heading = up.Cross(Vector3.Create(0.0, 1.0, 0.0));
            }
            live.Swimmer = swimmer;
            live.Body = (D.Also(new CreatureBody(g, position: at, heading: heading.Normalized(), ground: ground), o74_ =>
            {
                o74_.FootQuery = swimmer ? (System.Func<Vector3, Vector3>)(null) : (System.Func<Vector3, Vector3>)(world.GroundPoint);
            }));
            live.Model = new CreatureModel(data, glowColor: _linear(legend.Species.Palette.Glow ?? 0xffffff));
            live.Shown = new double[live.Body.Joints.Length * 12];
            live.HomePos.SetFrom(at);
            if (!swimmer)
            {
                live.Body.SettleFeet();
            }
            _root.Add(live.Model.Root);
        });
    }

    public void _stepLegends(double dt)
    {
        if (_legends.IsEmpty)
        {
            return;
        }
        var me = _me;
        DartList<long> gone = new DartList<long>();
        foreach (var live in _legends.Values)
        {
            var body = live.Body;
            var model = live.Model;
            if ((body is null) || (model is null))
            {
                if (!live.Wanted)
                {
                    gone.Add(live.Legend.Number);
                }
                continue;
            }
            double target = live.Wanted ? 1.0 : 0.0;
            live.Fade = D.Clamp((double)(live.Fade + (((target > live.Fade) ? dt : -dt) / 2L)), 0.0, 1.0);
            if (live.Fade <= 0L && (!live.Wanted))
            {
                gone.Add(live.Legend.Number);
                continue;
            }
            // Suelo a 10 Hz (los que flotan, no).
            live.GroundAcc += dt;
            if ((!live.Swimmer) && live.GroundAcc > 0.1)
            {
                live.GroundAcc = 0.0;
                var g = _broadGround(_creatureWorld, body.Center, body.Genome.Size);
                body.Ground.Point.SetFrom(g.Point);
                body.Ground.Normal.SetFrom(g.Normal);
                body.Ground.WaterHeight = g.WaterHeight;
                body.SettleFeet();
            }
            _guardianStep(live, body, me, dt);
            const double step = 0.016666666666666666;
            live.StepAcc += dt;
            long n = 0;
            while (live.StepAcc >= step && n < 4)
            {
                body.Step(step);
                live.StepAcc -= step;
                n++;
            }
            if (live.StepAcc > step)
            {
                live.StepAcc = 0.0;
            }
            body.InterpolatedFrames(live.StepAcc / step, live.Shown);
            double ease = live.Fade * live.Fade * (3L - 2L * live.Fade);
            model.Root.Visible = live.Fade > 0L;
            double dist = body.Center.DistanceTo(me);
            model.CastShadow = dist < 60L;
            model.Pose(live.Shown, ease, body.Center);
            live.Distance = dist;
            if (live.Fade > 0.5 && dist < 150L && _progress.LegendSeen.Add(live.Legend.Number))
            {
                _changed();
                _notice("Algo enorme te observa…", detail: live.Legend.Clue, secs: 6.0);
            }
        }
        foreach (long n in gone)
        {
            if (_legends.Remove(n) is { } t76_ && t76_.Model is { } t75_) t75_.Dispose();
        }
    }

    /// <summary>
    /// Un plano de suelo que abarca el cuerpo (§9.4): de cuatro puntos del
    /// suelo de verdad a los lados del centro, no de un punto. Así una
    /// serpiente larga o un ciervo en una loma se apoyan sin hundirse.
    /// </summary>
    public static LocalGround _broadGround(FlightCreatureWorld world, Vector3 at, double size)
    {
        var local = world.LocalGround(at);
        var up = at.Normalized();
        var t = up.Cross(Vector3.Create(0.0, 1.0, 0.0));
        if (t.Length2 < 1e-6)
        {
            t = up.Cross(Vector3.Create(1.0, 0.0, 0.0));
        }
        t.Normalize();
        var b = up.Cross(t);
        b.Normalize();
        double span = System.Math.Max(0.6, size * 0.5);
        var pf = world.GroundPoint(at + (t * span));
        var pb = world.GroundPoint(at - (t * span));
        var pr = world.GroundPoint(at + (b * span));
        var pl = world.GroundPoint(at - (b * span));
        var n = (pf - pb).Cross(pr - pl);
        if (n.Dot(up) < 0L)
        {
            n.Negate();
        }
        if (n.Length2 < 1e-12)
        {
            return local;
        }
        n.Normalize();
        // El punto: el más alto entre el centro y el promedio (que nada quede
        // bajo el suelo en una loma convexa).
        var mid = (pf + pb + pr + pl) / 4.0;
        Vector3 point = (mid.Dot(up) > local.Point.Dot(up)) ? mid : local.Point;
        return new LocalGround(point: point, normal: n, waterHeight: local.WaterHeight);
    }

    /// <summary>
    /// La conducta del guardián (`aldeas_y_liga.md` §9.4): reposo con
    /// respiración y mirada; al acercarte se alza, se sacuden y te mira;
    /// gira el cuerpo hacia ti con pasos cortos sin dejar su lugar.
    /// </summary>
    public void _guardianStep(LegendLive live, CreatureBody body, Vector3 me, double dt)
    {
        var up = body.Center.Normalized();
        var toMe = me - body.Center;
        var flat = toMe - (up * toMe.Dot(up));
        var fwd = body.Forward;
        double err = (flat.Length2 < 1e-8) ? 0.0 : System.Math.Acos(D.Clamp((double)flat.Normalized().Dot(fwd), -1.0, 1.0));
        var want = live.Mood.Step(dt, live.Distance, err);
        bool legged = body.Genome.Species.LegCount > 0;
        if (legged)
        {
            if (want.Shake)
            {
                body.Gesture = BodyGesture.Shake;
            }
            else if (body.Gesture != BodyGesture.Shake)
            {
                body.Gesture = want.Resting ? BodyGesture.Sit : BodyGesture.Stand;
            }
        }
        if (want.Noticed && live.Fade > 0.5 && _progress.LegendSeen.Contains(live.Legend.Number))
        {
            // Sin «acércate» (`ui.md` §12): de cerca sale «E» bajo la mira.
            _notice($"{live.Legend.Species.Name} se alza y te mira", secs: 4.0);
        }
        if (want.LookAtPlayer)
        {
            body.LookTarget = me + (up * 0.15);
        }
        else
        {
            var side = up.Cross(fwd);
            side.Normalize();
            var dir = (fwd * System.Math.Cos(want.IdleYaw)) + (side * System.Math.Sin(want.IdleYaw)) + (up * want.IdlePitch);
            body.LookTarget = body.HeadPosition + (dir * 8.0);
        }
        // Girar hacia ti: pasos cortos, sin alejarse más de 2,5 u de su
        // lugar ni echarse encima del jugador.
        double size = body.Genome.Size;
        if (want.FacePlayer && flat.Length > LegendTalk * 0.6 && body.Center.DistanceTo(live.HomePos) < 2.5 + size)
        {
            body.DesiredVelocity.SetFrom(flat.Normalized() * (0.3 * size));
        }
        else
        {
            body.DesiredVelocity.SetZero();
        }
    }

    public LegendLive _nearestLegend()
    {
        foreach (var l in _legends.Values)
        {
            double reach = LegendTalk + ((l.Body is { } t77_ ? ((double?)t77_.Genome.Size) : default(double?)) ?? 0L);
            if (l.Fade > 0.9 && l.Distance < reach)
            {
                return l;
            }
        }
        return null;
    }

    public void _duelLegend(LegendLive l)
    {
        var legend = l.Legend;
        long lvl = 60 + LegendariesLib.Legends.IndexOf(legend) * 2;
        Duels.RequestDuel(new DuelRequest(id: $"guardian:{legend.Number}", kind: DuelKind.Guardian, title: legend.Species.Name, center: l.Body.Center.Clone(), zoneRadius: 14.0, team: DartList<DuelCreature>.Of(new DuelCreature[]
        {
            new DuelCreature(legend.Number, lvl, (_seed ?? 0) * 31 + legend.Number),
        })), (DuelOutcome @out) =>
        {
            if (!@out.Won)
            {
                _notice($"{legend.Species.Name} se aleja… por ahora");
                return;
            }
            _progress.LegendDefeated.Add(legend.Number);
            _changed();
            l.Wanted = false;
            _notice($"Venciste a {legend.Species.Name}", detail: "Ahora puedes vincularte con su ofrenda", secs: 8.0);
            if (OnLegendaryDefeated is { } t78_) t78_(legend.Number);
        });
    }

    /// <summary>Legendarios a la vista (para la medición).</summary>
    public long LegendsShown
    {
        get => _legends.Values.Where((LegendLive l) => l.Fade > 0L).Length;
    }

    // ── Marcas en pantalla (§11) ───────────────────────────────────────
    public DartList<(Vector3 At, double Far, string Name)> _tags()
    {
        if (_world is null)
        {
            return new DartList<(Vector3 At, double Far, string Name)>();
        }
        // Sin nombres ni distancias de lugares: el pueblo llama por su humo,
        // sus luces y sus torres (`santuarios_y_mazmorras.md` §1).
        DartList<(Vector3 At, double Far, string Name)> @out = new DartList<(Vector3 At, double Far, string Name)>();
        foreach (var s in _people)
        {
            if (s.Fade < 0.9 || s.Distance > 25L)
            {
                continue;
            }
            var p = s.PersonValue;
            string label = default;
            if (p.Role == VillagerRole.Master)
            {
                var m = _memberFor(p);
                if (m is not null)
                {
                    label = $"{m.Title} · Nv {m.Level}";
                }
            }
            else if (s.Distance < TalkReach * 2.5)
            {
                label = $"{p.Name} · E: hablar";
            }
            if (label is null)
            {
                continue;
            }
            var pos = _worldPos(s);
            @out.Add((At: pos + (pos.Normalized() * (0.32 * s.Village.Scale)), Far: D.Clamp((double)(s.Distance / 25L), 0.0, 1.0), Name: label));
        }
        foreach (var l in _legends.Values)
        {
            var body = l.Body;
            if ((body is null) || l.Fade < 0.5 || l.Distance > 200L)
            {
                continue;
            }
            bool seen = _progress.LegendSeen.Contains(l.Legend.Number);
            @out.Add((At: body.Center + (body.Center.Normalized() * (body.Genome.Size * 0.8)), Far: D.Clamp((double)(l.Distance / 200L), 0.0, 1.0), Name: seen ? ((l.Distance < LegendTalk + body.Genome.Size) ? $"{l.Legend.Species.Name} · E: enfrentar" : l.Legend.Species.Name) : "???"));
        }
        return @out;
    }
}

public partial class Option
{
    public readonly string Label;
    public readonly System.Action Run;

    public Option(string label, System.Action run)
    {
        this.Label = label;
        this.Run = run;
    }
}

public partial class Person
{
    public readonly global::Worldloom.Features.Villages.Domain.Village Village;
    public readonly Villager PersonValue;
    public readonly Vector3 E1;
    public readonly Vector3 E2;
    public readonly double Seed;
    /// <summary>Dónde está parado (pies), al día con el cuadro.</summary>
    public readonly Vector3 At = new Vector3(default(Vector3.CtorZero));
    public double Fade = 0.0;
    public double Phase = 0.0;
    public double Distance = 1e9;
    public bool Visible = false;
    /// <summary>Cuerpo de su raza: alto y ancho (§14.1).</summary>
    public double Tall = 1.0;
    /// <summary>Cuerpo de su raza: alto y ancho (§14.1).</summary>
    public double Wide = 1.0;
    /// <summary>Lo que dice en voz alta y hasta cuándo (§14.4).</summary>
    public string Said;
    public double SayUntil = 0.0;

    public Person(global::Worldloom.Features.Villages.Domain.Village village, Villager person, Vector3 e1, Vector3 e2)
    {
        this.Village = village;
        this.PersonValue = person;
        this.E1 = e1;
        this.E2 = e2;
        this.Seed = ((double)(D.Hash(person.Id) & 0xffff) / 0xffff) * 6.28;
    }
}

/// <summary>Una estela de unas ruinas: su capítulo [k] y dónde está (§14.3).</summary>
public partial class Stele
{
    public readonly global::Worldloom.Features.Villages.Domain.Village Village;
    public readonly long K;
    public readonly Vector3 At;

    public Stele(global::Worldloom.Features.Villages.Domain.Village village, long k, Vector3 at)
    {
        this.Village = village;
        this.K = k;
        this.At = at;
    }

    public string Id
    {
        get => $"estela:{Village.Id}:{K}";
    }
}

/// <summary>Una chimenea con su columna de humo y su luz lejana (§14.5).</summary>
public partial class Chimney
{
    public readonly Vector3 Base;
    public readonly Vector3 Up;
    public readonly Vector3 Wind;
    /// <summary>El medio de la columna de humo.</summary>
    public readonly Vector3 Middle;
    public readonly double Height;
    public readonly double Size;
    public readonly double Seed;

    public Chimney(Vector3 @base, Vector3 up, Vector3 wind, double height, double size, double seed)
    {
        this.Base = @base;
        this.Up = up;
        this.Wind = wind;
        this.Height = height;
        this.Size = size;
        this.Seed = seed;
        this.Middle = @base + (up * (height / 2L));
    }
}

public partial class LegendLive
{
    public readonly global::Worldloom.Features.Villages.Domain.Legend Legend;
    public readonly LegendHome Home;
    /// <summary>Reposo, alzarse y mirarte (§9.4).</summary>
    public readonly GuardianMood Mood;
    /// <summary>Dónde apareció (no se aleja de ahí al girar hacia el jugador).</summary>
    public readonly Vector3 HomePos = new Vector3(default(Vector3.CtorZero));
    public CreatureBody Body;
    public CreatureModel Model;
    public double[] Shown;
    public bool Wanted = false;
    public bool Swimmer = false;
    public double Fade = 0.0;
    public double StepAcc = 0.0;
    public double GroundAcc = 0.0;
    public double Distance = 1e9;

    public LegendLive(global::Worldloom.Features.Villages.Domain.Legend legend, LegendHome home)
    {
        this.Legend = legend;
        this.Home = home;
        this.Mood = new GuardianMood(legend.Number);
    }
}
public static partial class VillageControllerLib
{

    // Fuera de la clase: el cierre no debe capturar el controlador.
    public static Task<VillageWorld> _plan(PlanetConfig config)
    {
        return DartIsolate.Run(() => VillagePlanner.Build(config));
    }

    public static Task<CreatureMeshData> _legendMeshAsync(long number, long seed)
    {
        return WorkerPool.Heavy.Run((object _1) => VillageControllerLib._legendMesh(number, seed), null);
    }

    // Corre en un isolate.
    public static DartList<VillageMeshes> _villageMeshes((double Radius, Village Village) job)
    {
        return new VillageMeshBuilder(job.Radius).BuildParts(job.Village);
    }

    // Corre en un isolate: la malla con skinning de un legendario (fase 5).
    public static CreatureMeshData _legendMesh(long number, long seed)
    {
        var g = CreatureGenome.Create(LegendariesLib.LegendByNumber(number).Species, seed);
        var m = new CreatureMesh(g);
        return new CreatureMeshData(m.Main.Interleaved(), m.Main.Indices(), m.Glow.Interleaved(), m.Glow.Indices(), DartTyped.Float64ListFromList(m.RestFrames), m.Body.Joints.Length);
    }
}
