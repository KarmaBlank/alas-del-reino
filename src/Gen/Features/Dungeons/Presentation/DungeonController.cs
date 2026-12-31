// Traducido de features/dungeons/presentation/dungeon_controller.dart.
#nullable disable
namespace Worldloom.Features.Dungeons.Presentation;
using Pieces = global::Worldloom.Features.Building.Domain.Pieces;


/// <summary>
/// Los templos del mundo (`mazmorras.md`): los pone y los saca al andar,
/// baja las losas, prende los braseros, abre la pelea de la guardia y
/// entrega el cofre.
/// </summary>
public partial class DungeonController
{
    public static DungeonController Live;
    /// <summary>Desde dónde se ven y dónde se sacan (u).</summary>
    public const double SeeRange = 1500.0;
    /// <summary>Desde dónde se ven y dónde se sacan (u).</summary>
    public const double DropRange = 1700.0;
    /// <summary>Segundos que tarda una losa en bajar.</summary>
    public const double SlabTime = 2.4;
    /// <summary>Lo que gasta por cuadro la búsqueda (µs).</summary>
    public const long SearchBudgetUs = 500;
    /// <summary>Hasta dónde prende un brasero (u desde su llama).</summary>
    public const double CatchReach = 0.75;
    // ── El cofre ───────────────────────────────────────────────────────
    public const double ChestReach = 1.2;
    // ── Lo que se ve ───────────────────────────────────────────────────
    public const long _maxFlames = 64;
    public static readonly Matrix4 _zero = new Matrix4(default(Matrix4.CtorZero));
    public static readonly Vector3 _up = Vector3.Create(0.0, 1.0, 0.0);
    public static readonly Vector4 _white = Vector4.Create(1.0, 0.92, 0.8, 1.0);
    public readonly WorldGame Game;
    public readonly CoopController Coop;
    public readonly CampController Camp;
    public readonly VillageController Villages;
    public readonly CreatureController Creatures;
    public readonly CombatController Combat;
    public readonly FireController Fire;
    public readonly DungeonStore _store = new DungeonStore();
    /// <summary>Lo más caro de un cuadro desde que se puso en 0 (µs).</summary>
    public long WorstFrameUs = 0;
    public long? _seed;
    public DungeonField _field;
    public ShrineField _shrines;
    public DartSet<long> _cleared = new DartSet<long>();
    public readonly DartMap<long, Temple> _open = new DartMap<long, Temple>();
    public double _clock = 0.0;
    public double _scanAt = 0.0;
    public InstancedMesh _flames;
    public Node _flameNode;
    /// <summary>La celda que se está buscando ([DungeonField.search]).</summary>
    public IEnumerator<object> _searching;

    public DungeonController(WorldGame game, CoopController coop, CampController camp, VillageController villages, CreatureController creatures, CombatController combat, FireController fire, DigController dig)
    {
        this.Game = game;
        this.Coop = coop;
        this.Camp = camp;
        this.Villages = villages;
        this.Creatures = creatures;
        this.Combat = combat;
        this.Fire = fire;
        Live = this;
        System.Action<double> frame = Game.OnVillageFrame;
        Game.OnVillageFrame = (double dt) =>
        {
            if (frame is { } t1_) t1_(dt);
            var sw = new DartStopwatch();
            sw.Start();
            _frame(dt);
            WorstFrameUs = System.Math.Max(WorstFrameUs, sw.ElapsedMicroseconds);
        };
        System.Func<DartList<(Vector3 At, double Far, string Name)>> tags = Game.VillageTags;
        Game.VillageTags = () => D.Build(new DartList<(Vector3 At, double Far, string Name)>(), l2_ =>
        {
            if ((tags is { } t3_ ? t3_() : default(DartList<(Vector3 At, double Far, string Name)>)) is { } s4_) l2_.AddAll(s4_);
            l2_.AddAll(_tags());
        });
        System.Action<long, DartMap<string, object>> previous = Coop.OnGame;
        Coop.OnGame = (long from, DartMap<string, object> d) =>
        {
            if (!_onGame(d))
            {
                if (previous is { } t5_) t5_(from, d);
            }
        };
        Camp.LightHooks.Add(_lights);
        dig.Guards.Add((Vector3 c, double r) => _open.Values.Any((Temple o) => o.Near(c, r + 0.5)) ? (string)("Piedra antigua: el pico rebota") : (string)(null));
        var o6_ = Fire;
        o6_.Igniters.Add(_flameAt);
        o6_.ExtraSources = _sources;
    }

    public Vector3 _me
    {
        get => Game.LocalState.Active.Position;
    }

    /// <summary>El templo más cercano a [p] (para las fotos).</summary>
    public DungeonSite Nearest(Vector3 p, double radius)
    {
        DungeonSite best = default;
        double bd = DartDouble.Infinity;
        foreach (var s in (_field is { } t7_ ? t7_.Near(p, radius) : default(DartList<DungeonSite>)) ?? new DartList<DungeonSite>())
        {
            double d = (s.Center * s.Floor).DistanceTo(p);
            if (d < bd)
            {
                bd = d;
                best = s;
            }
        }
        return best;
    }

    /// <summary>El templo [id] ya puesto, y lo que lleva resuelto (para las fotos).</summary>
    public (TempleSite, TempleState)? DebugOpen(long id)
    {
        return (_open[id] is null) ? ((TempleSite, TempleState)?)(null) : ((TempleSite, TempleState)?)((_open[id].Site, _open[id].State));
    }

    public void _frame(double dt)
    {
        var config = Game.Config;
        var towns = Villages.World;
        if ((config is null) || (towns is null))
        {
            return;
        }
        if (config.Seed != _seed)
        {
            _load(config.Seed);
        }
        _clock += dt;
        if (_searching is not null)
        {
            _search();
        }
        else if (_clock >= _scanAt)
        {
            _scanAt = _clock + 0.5;
            _scan(config.Radius);
        }
        double dark = 0.0;
        var cam = Game.CameraPosition;
        foreach (var t in _open.Values)
        {
            if (!t.Near(cam, 0.0))
            {
                continue;
            }
            (double H, double X, double Z) l = t.Site.Local(cam);
            dark = System.Math.Max(dark, TemplePlan.Dark(l.X, l.Z, l.H));
        }
        Game.DungeonDark = dark;
        if (_open.IsEmpty)
        {
            return;
        }
        foreach (var t in _open.Values)
        {
            _step(t, dt);
        }
        _drawFlames();
    }

    public void _load(long seed)
    {
        foreach (long id in _open.Keys.ToList())
        {
            _close(id);
        }
        _seed = seed;
        _searching = null;
        _cleared = _store.Load(seed);
        var sampler = Game.FlightWorld.Sampler;
        var towns = Villages.World;
        double r = Game.Config.Radius;
        var shrines = _shrines = HomeShrineLib.ShrineFieldOf(sampler);
        var start = (Game.StartPoint is { } t8_ ? t8_.Normalized() : default(Vector3));
        double gap(Vector3 a, Vector3 b)
        {
            return a.DistanceTo(b) * r;
        }
        _field = new DungeonField(seed: seed, seaRadius: r, ground: TempleSiteLib.DungeonGround(sampler), avoid: (Vector3 d) => ((start is not null) && gap(d, start) < 400L) || towns.Villages.Any((Village v) => gap(d, v.Direction) < v.ClearRadius + 60L) || shrines.Near(d * r, 80.0).IsNotEmpty);
    }

    public void _search()
    {
        var sw = new DartStopwatch();
        sw.Start();
        while (_searching.MoveNext())
        {
            if (sw.ElapsedMicroseconds > SearchBudgetUs)
            {
                return;
            }
        }
        _searching = null;
        _scanAt = _clock;
    }

    /// <summary>De a una celda por vuelta, y repartida en cuadros.</summary>
    public void _scan(double radius)
    {
        var me = _me;
        var @field = _field;
        foreach (var it9_ in @field.CellsNear(me, SeeRange))
        {
            long x = it9_.Item1;
            long y = it9_.Item2;
            long z = it9_.Item3;
            if (!@field.Known(x, y, z))
            {
                _searching = @field.Search(x, y, z).Iterator;
                return;
            }
        }
        foreach (long id in _open.Keys.ToList())
        {
            if (_open[id].Origin.DistanceTo(me) > DropRange)
            {
                _close(id);
            }
        }
        foreach (var s in @field.Near(me, SeeRange))
        {
            if (_open.ContainsKey(s.Id))
            {
                continue;
            }
            var t = new Temple(new TempleSite(s, radius), new TempleState(cleared: _cleared.Contains(s.Id)), radius);
            _open[s.Id] = t;
            Villages.Folk.Load(t.Site.Village, SeeRange);
            _putClearings();
            return;
            // de a uno por vuelta
        }
    }

    public void _close(long id)
    {
        var t = _open.Remove(id);
        if (t is null)
        {
            return;
        }
        Villages.Folk.Drop(t.Site.Village.Id);
        foreach (var s in t.Slabs)
        {
            Villages.Folk.RemoveLoose(s.Key);
        }
        _putClearings();
        if (_open.IsEmpty)
        {
            if (_flameNode is { } t10_) t10_.Visible = false;
        }
    }

    public void _putClearings()
    {
        SceneryClearings.Put("mazmorras", D.Build(new DartList<SceneryKeepout>(), l11_ =>
        {
            foreach (var t in _open.Values)
            {
                l11_.Add(new SceneryKeepout(t.Site.World((H: 0.0, X: TemplePlan.HalfWidth, Z: -4.0)), t.Site.World((H: 0.0, X: TemplePlan.HalfWidth, Z: TemplePlan.HalfDepth * 2L)), TemplePlan.HalfWidth + 3L));
            }
        }));
    }

    // ── Un cuadro de un templo ─────────────────────────────────────────
    public void _step(Temple t, double dt)
    {
        double d = t.Origin.DistanceTo(_me);
        foreach (var s in t.Slabs)
        {
            _slab(t, s, dt, d);
        }
        if (d > 60L)
        {
            t.Room = null;
            return;
        }
        (double H, double X, double Z) p = t.Site.Local(_me);
        bool inside = p.H > (-TemplePlan.Podium) * TemplePlan.L - 0.5 && p.H < TemplePlan.Height * TemplePlan.L;
        t.Room = inside ? (TempleRoom)(TemplePlan.RoomAt(p.X, p.Z)) : (TempleRoom)(null);
        if (t.State.Cleared)
        {
            return;
        }
        if (t.Room == TempleRoom.Guardia)
        {
            _guard(t);
        }
        if (t.Room == TempleRoom.Fuego)
        {
            var torch = Fire.TorchFlame;
            if (torch is not null)
            {
                _flameAt(torch);
            }
            foreach (var a in Combat.BurningArrowTips)
            {
                _flameAt(a);
            }
        }
    }

    public void _slab(Temple t, Slab s, double dt, double distance)
    {
        double want = t.State.Open(s.Room) ? 1.0 : 0.0;
        bool far = distance > 120L;
        if (far)
        {
            if (s.Shown)
            {
                Villages.Folk.RemoveLoose(s.Key);
                s.Shown = false;
            }
            s.Down = want;
            return;
        }
        if (s.Shown && (s.Down == want))
        {
            return;
        }
        if (s.Shown && (s.Down == 0) && (want == 1))
        {
            GameSounds.Combat(SfxKind.SpellEarth, gain: 0.9, pitch: 0.7);
        }
        s.Down = s.Shown ? System.Math.Min(want, s.Down + (dt / SlabTime)) : want;
        s.Shown = true;
        // Arranca y frena suave; al final queda bajo el piso.
        double k = s.Down * s.Down * (3L - 2L * s.Down);
        s.Built.Base.Frame.Center.SetFrom(s.Home - (s.Built.Base.Frame.Up * (k * (Slab.Tall + 0.06))));
        Villages.Folk.PutLoose(s.Key, s.Built, solid: s.Down < 0.7);
    }

    // ── La guardia ─────────────────────────────────────────────────────
    public void _guard(Temple t)
    {
        if (t.State.GuardsDown || Combat.Busy || _clock < t.AskAt)
        {
            return;
        }
        var s = Coop.Session;
        if ((s is not null) && (!s.IsHost))
        {
            // La pelea la lleva el anfitrión. Si no contesta es que no está
            // aquí: la guardia no despierta y se pasa (§5).
            if (t.Asked >= 2)
            {
                _done(t, "guardia");
                Camp.Say("La guardia duerme");
                return;
            }
            var o12_ = t;
            o12_.Asked += 1L;
            o12_.AskAt = _clock + 3L;
            s.SendGame(new DartMap<string, object> { { "k", "maz" }, { "id", t.Id }, { "a", "pide" } });
            return;
        }
        t.AskAt = _clock + 4L;
        _wake(t);
    }

    public void _wake(Temple t)
    {
        if (Combat.Busy)
        {
            return;
        }
        var team = _team(t);
        if (team.IsEmpty)
        {
            _done(t, "guardia");
            return;
        }
        bool ok = Combat.OpenDuel(id: $"templo:{t.Id}", center: t.Site.World(TemplePlan.Middle(TempleRoom.Guardia)), team: team, spots: D.Build(new DartList<Vector3>(), l13_ =>
        {
            foreach ((double H, double X, double Z) g in TemplePlan.Guards)
            {
                l13_.Add(t.Site.World(g, 0.1));
            }
        }), onEnd: (bool won, DartSet<string> _1) =>
        {
            t.AskAt = _clock + 6L;
            if (won)
            {
                _done(t, "guardia");
            }
        });
        if (ok)
        {
            if (Coop.Session is { } t14_) t14_.SendGame(new DartMap<string, object> { { "k", "maz" }, { "id", t.Id }, { "a", "va" } });
            GameSounds.Combat(SfxKind.SpellEarth, gain: 0.7, pitch: 1.1);
        }
    }

    /// <summary>Dos o tres de tierra, las más fieras que caben por el paso.</summary>
    public DartList<(long Level, long Seed, long Species)> _team(Temple t)
    {
        var all = D.Build(new DartList<SpeciesDef>(), l15_ =>
        {
            foreach (var s in CreatureFamilyLib.CodexSpecies)
            {
                if (s.Implemented && (!s.Aquatic) && (s.Plan != BodyPlan.Bird) && s.MaxSize < 1.3)
                {
                    l15_.Add(s);
                }
            }
        });
        var fierce = D.Build(new DartList<SpeciesDef>(), l16_ =>
        {
            foreach (var s in all)
            {
                if (s.Temperament == Temperament.Territorial)
                {
                    l16_.Add(s);
                }
            }
        });
        DartList<SpeciesDef> from = (fierce.Length >= 3) ? fierce : all;
        if (from.IsEmpty)
        {
            return new DartList<(long Level, long Seed, long Species)>();
        }
        var r = new DartRandom((t.Id * 7919) ^ _seed.Value);
        var pick = from[r.NextInt(from.Length)];
        double far = (Game.StartPoint is { } t17_ ? t17_.DistanceTo(t.Origin) : default(double?)) ?? 0.0;
        return D.Build(new DartList<(long Level, long Seed, long Species)>(), l18_ =>
        {
            for (long i = 0; i < ((far > 4000L) ? 3L : 2L); i++)
            {
                l18_.Add(((System.Func<(long Level, long Seed, long Species)>)(() =>
                {
                    long seed = r.NextInt(D.Shl(1L, 30));
                    return (Level: WildLevel.Of(seed, pick, far), Seed: seed, Species: pick.Number);
                }))());
            }
        });
    }

    /// <summary>Una llama en [p]: prende el brasero que toque. True si había uno.</summary>
    public bool _flameAt(Vector3 p)
    {
        foreach (var t in _open.Values)
        {
            if (t.State.Cleared || (!t.Near(p, 0.0)))
            {
                continue;
            }
            foreach (var it19_ in t.Braziers.Indexed)
            {
                long i = it19_.Item1;
                var b = it19_.Item2;
                if (b.DistanceToSquared(p) > CatchReach * CatchReach)
                {
                    continue;
                }
                if (!t.State.Fires.Contains(i))
                {
                    _done(t, "fuego", i);
                }
                return true;
            }
        }
        return false;
    }

    /// <summary>Los braseros prendidos también prenden flechas.</summary>
    public IEnumerable<Vector3> _sources()
    {
        foreach (var t in _open.Values)
        {
            foreach (var y_ in t.Burning) yield return y_;
        }
    }

    public Temple _atChest
    {
        get
        {
            foreach (var t in _open.Values)
            {
                if ((t.Room == TempleRoom.Tesoro) && (!_cleared.Contains(t.Id)) && t.Chest.DistanceTo(_me) < ChestReach)
                {
                    return t;
                }
            }
            return null;
        }
    }

    /// <summary>El cofre escondido de las galerías (§2.1): se guarda como −(id + 1).</summary>
    public Temple _atNook
    {
        get
        {
            foreach (var t in _open.Values)
            {
                if ((t.Room == TempleRoom.Galerias) && (!_cleared.Contains((-t.Id) - 1)) && t.Nook.DistanceTo(_me) < ChestReach)
                {
                    return t;
                }
            }
            return null;
        }
    }

    /// <summary>La E es del cofre.</summary>
    public bool WantsE
    {
        get => (_atChest is not null) || (_atNook is not null);
    }

    public void Interact()
    {
        var t = _atChest;
        if (t is null)
        {
            var n = _atNook;
            if (n is null)
            {
                return;
            }
            _cleared.Add((-n.Id) - 1);
            _store.Save(_seed.Value, _cleared);
            GameSounds.Combat(SfxKind.SpellHeal, gain: 0.6, pitch: 1.4);
            var r2 = new DartRandom((n.Id * 7907) ^ _seed.Value);
            Camp.Give("Cofre de la mazmorra", null, new DartMap<string, long> { { "cristal", 1 + r2.NextInt(2L) }, { "carbon", 4 + r2.NextInt(5L) } });
            return;
        }
        _done(t, "cofre");
        _cleared.Add(t.Id);
        _store.Save(_seed.Value, _cleared);
        GameSounds.Combat(SfxKind.SpellHeal, gain: 0.8, pitch: 1.2);
        // Un huevo de cualquier parte del mundo y piedras de taller: nada que
        // haga falta para seguir (§4).
        var r = new DartRandom((t.Id * 104729) ^ _seed.Value);
        var kinds = EggNests.Hatchable;
        if (kinds.IsNotEmpty)
        {
            var egg = new CreatureEgg(kinds[r.NextInt(kinds.Length)].Number, r.NextInt(D.Shl(1L, 31)));
            Creatures.GiveEgg(egg);
            Camp.Gifts.Give(new Gift($"Un huevo de {egg.Def.Name}", "Incúbalo en un nido o junto a una fogata", Pal: CreatureGenome.Create(egg.Def, egg.Seed)));
        }
        double far = (Game.StartPoint is { } t20_ ? t20_.DistanceTo(t.Origin) : default(double?)) ?? 0.0;
        Camp.Give("El tesoro de la mazmorra", null, new DartMap<string, long>
        {
            { "cristal", 4 + r.NextInt(3L) },
            { (far > 4000L) ? "lingote_hierro" : "lingote_cobre", 3 + r.NextInt(3L) },
        });
    }

    // ── Lo que pasó, aquí y en la sala (§5) ────────────────────────────
    public void _done(Temple t, string what, long i = 0)
    {
        if (!_apply(t, what, i))
        {
            return;
        }
        if (Coop.Session is { } t21_) t21_.SendGame(new DartMap<string, object> { { "k", "maz" }, { "id", t.Id }, { "a", what }, { "i", i } });
    }

    public bool _apply(Temple t, string what, long i)
    {
        switch (what)
        {
            case "guardia":
                if (t.State.GuardsDown)
                {
                    return false;
                }
                t.State.GuardsDown = true;
                break;
            case "fuego":
                if (!t.State.Light(i))
                {
                    return false;
                }
                GameSounds.Combat(SfxKind.SpellFire, gain: 0.7);
                break;
            case "cofre":
                if (t.State.Opened)
                {
                    return false;
                }
                t.State.Opened = true;
                break;
            default:
                return false;
        }
        return true;
    }

    public bool _onGame(DartMap<string, object> d)
    {
        if (!D.Eq(d["k"], "maz"))
        {
            return false;
        }
        var id = d["id"];
        var what = d["a"];
        var i = d["i"];
        Temple t = (D.IsNum(id)) ? (Temple)(_open[D.Whole(id)]) : (Temple)(null);
        if ((t is null) || (!(what is string)))
        {
            return true;
        }
        switch (((string)what))
        {
            case "pide":
                if (((Coop.Session is { } t22_ ? ((bool?)t22_.IsHost) : default(bool?)) ?? false) && t.Near(_me, 0.0))
                {
                    _wake(t);
                }
                break;
            case "va":
                t.Asked = 0L;
                break;
            default:
                _apply(t, ((string)what), (D.IsNum(i)) ? D.Whole(i) : 0L);
                break;
        }
        return true;
    }

    public void _drawFlames()
    {
        var m = (_flames ??= _makeFlames());
        long i = 0;
        foreach (var t in _open.Values)
        {
            if (t.Origin.DistanceToSquared(Game.CameraPosition) > 200L * 200L)
            {
                continue;
            }
            foreach (var p in t.Burning)
            {
                if (i >= _maxFlames)
                {
                    break;
                }
                double flick = 0.85 + 0.15 * System.Math.Sin(_clock * 11L + i * 1.9);
                // Las de las antorchas, más chicas que las de los braseros.
                double s = t.IsTorch(p) ? 0.42 : 1.0;
                m.SetInstanceTransform(i, Matrix4.Compose(p - (t.Site.Frame.Up * (0.12 * s)), Quaternion.FromTwoVectors(_up, t.Site.Frame.Up), Vector3.Create(0.4 * s, 0.55 * flick * s, 0.4 * s)));
                m.SetInstanceColor(i, _white);
                i++;
            }
        }
        _flameNode.Visible = i > 0;
        if (i == 0)
        {
            return;
        }
        for (; i < _maxFlames; i++)
        {
            m.SetInstanceTransform(i, _zero);
        }
    }

    public InstancedMesh _makeFlames()
    {
        var a = FireMeshes.Flame();
        var m = new InstancedMesh(geometry: MeshGeometry.FromArrays(positions: a.Positions, normals: a.Normals, colors: a.Colors, indices: D.Wide(a.Indices), retainCpuData: false), material: D.Also(new UnlitMaterial(), o23_ =>
        {
            o23_.AlphaMode = AlphaMode.Blend;
            o23_.BaseColorFactor = Vector4.Create(1.0, 1.0, 1.0, 1.0);
        }));
        for (long i = 0; i < _maxFlames; i++)
        {
            m.AddInstance(_zero, color: _white);
        }
        Game.Scene.Add(_flameNode = D.Also(new Node(name: "mazmorra-llamas"), o24_ =>
        {
            o24_.AddComponent(new InstancedMeshComponent(m));
            o24_.ShadowCastingMode = ShadowCastingMode.Off;
            o24_.Layers = RenderLayers.Clouds;
        }));
        return m;
    }

    public void _lights(LocalLightPicker lights)
    {
        var cam = Game.CameraPosition;
        foreach (var t in _open.Values)
        {
            if (t.Origin.DistanceToSquared(cam) > 60L * 60L)
            {
                continue;
            }
            foreach (var it25_ in t.Burning.Indexed)
            {
                long i = it25_.Item1;
                var p = it25_.Item2;
                double flick = 0.92 + 0.08 * System.Math.Sin(_clock * 5.3 + i * 1.7);
                var o26_ = lights.Ask(("brasero", t.Id, i));
                o26_.Position.SetFrom(p + (t.Site.Frame.Up * 0.15));
                o26_.Range = t.IsTorch(p) ? 8.0 : 9.0;
                o26_.Color.SetValues(1.0, 0.62, 0.3);
                o26_.Intensity = (t.IsTorch(p) ? 1.7 : 3.2) * flick;
                o26_.Weight = 3.2;
            }
        }
    }

    public DartList<(Vector3 At, double Far, string Name)> _tags()
    {
        var t = _atChest;
        var n = _atNook;
        if (n is not null)
        {
            return DartList<(Vector3 At, double Far, string Name)>.Of(new (Vector3 At, double Far, string Name)[]
            {
                (At: n.Nook + (n.Site.Frame.Up * 0.45), Far: 0.0, Name: "E  Abrir el cofre"),
            });
        }
        if (t is null)
        {
            return new DartList<(Vector3 At, double Far, string Name)>();
        }
        return DartList<(Vector3 At, double Far, string Name)>.Of(new (Vector3 At, double Far, string Name)[]
        {
            (At: t.Chest + (t.Site.Frame.Up * 0.45), Far: 0.0, Name: "E  Abrir el cofre"),
        });
    }

    public void Dispose()
    {
        foreach (long id in _open.Keys.ToList())
        {
            _close(id);
        }
        SceneryClearings.Put("mazmorras", new DartList<SceneryKeepout>());
        Game.DungeonDark = 0.0;
        var n = _flameNode;
        if (n is not null)
        {
            Game.Scene.Remove(n);
        }
        if (D.Identical(Live, this))
        {
            Live = null;
        }
    }

    /// <summary>Los santuarios que se esquivan (para las pruebas).</summary>
    public ShrineField DebugShrines
    {
        get => _shrines;
    }
}

public partial class Temple
{
    public readonly TempleSite Site;
    public readonly TempleState State;
    public readonly Vector3 Origin;
    public readonly Vector3 Chest;
    public readonly Vector3 Nook;
    /// <summary>Las antorchas de pie (por identidad: las mismas de [burning]).</summary>
    public readonly DartSet<Vector3> Torches;
    public readonly DartList<Vector3> Braziers;
    public readonly DartList<Vector3> Lit;
    public DartList<Slab> Slabs;
    public TempleRoom Room;
    public double AskAt = 0.0;
    public long Asked = 0;

    public Temple(TempleSite site, TempleState state, double planetRadius)
    {
        this.Site = site;
        this.State = state;
        this.Origin = site.Frame.Center;
        this.Chest = site.World(TemplePlan.Chest);
        this.Nook = site.World(TemplePlan.Nook(site.Site.Id));
        this.Torches = D.Build(new DartSet<Vector3>(), l27_ =>
        {
            foreach ((double H, double X, double Z) b in TemplePlan.Torches(site.Site.Id))
            {
                l27_.Add(site.World(b, TemplePlan.TorchFlame));
            }
        });
        this.Braziers = D.Build(new DartList<Vector3>(), l28_ =>
        {
            foreach ((double H, double X, double Z) b in TemplePlan.Braziers)
            {
                l28_.Add(site.World(b, TemplePlan.Flame));
            }
        });
        this.Lit = D.Build(new DartList<Vector3>(), l29_ =>
        {
            foreach ((double H, double X, double Z) b in TemplePlan.Lit)
            {
                l29_.Add(site.World(b, TemplePlan.Flame));
            }
        });
        Slabs = D.Build(new DartList<Slab>(), l30_ =>
        {
            foreach (var e in TemplePlan.Slabs.Entries)
            {
                l30_.Add(new Slab(this, ((TempleRoom)(object)e.Key), D.L(e.Value), planetRadius));
            }
        });
    }

    public bool IsTorch(Vector3 p)
    {
        return Torches.Contains(p);
    }

    public long Id
    {
        get => Site.Site.Id;
    }

    /// <summary>Las llamas encendidas: las del atrio y las que ya prendieron.</summary>
    public IEnumerable<Vector3> Burning
    {
        get => Lit.FollowedBy(Torches).FollowedBy(D.Build(new DartList<Vector3>(), l31_ =>
        {
            foreach (var it32_ in Braziers.Indexed)
            {
                long i = it32_.Item1;
                var b = it32_.Item2;
                if (State.Cleared || State.Fires.Contains(i))
                {
                    l31_.Add(b);
                }
            }
        }));
    }

    /// <summary>Si [p] cae en la huella (con [margin]).</summary>
    public bool Near(Vector3 p, double margin)
    {
        if (Origin.DistanceToSquared(p) > 60L * 60L)
        {
            return false;
        }
        (double H, double X, double Z) l = Site.Local(p);
        return l.X > (-margin) && l.X < TemplePlan.HalfWidth * 2L + margin && l.Z > (-margin) && l.Z < TemplePlan.HalfDepth * 2L + margin;
    }
}

public partial class Slab
{
    public const double Tall = 1.47;
    public readonly TempleRoom Room;
    public readonly object Key;
    public readonly FolkBuilt Built;
    public Vector3 Home;
    public double Down = 0.0;
    public bool Shown = false;

    public Slab(Temple t, TempleRoom room, long row, double planetRadius)
    {
        this.Room = room;
        this.Key = ("losa", t.Id, room.Index);
        this.Built = new FolkBuilt(t.Site.Village, 100 + room.Index, new FolkPlan(u: 0.0, v: 0.0, yaw: t.Site.Site.Yaw, h0: t.Site.Site.Floor - planetRadius, pieces: D.Build(new DartList<(double H, string Type, double X, double Yaw, double Z)>(), l33_ =>
        {
            for (long i = TemplePlan.GapFrom; i < TemplePlan.GapTo; i++)
            {
                for (long k = 0; k < TemplePlan.GapLevels; k++)
                {
                    l33_.Add((H: k * TemplePlan.L, Type: Pieces.ParedPiedra, X: (i + 0.5) * TemplePlan.C - TemplePlan.HalfWidth, Yaw: 0.0, Z: row * TemplePlan.C - TemplePlan.HalfDepth));
                }
            }
        })), planetRadius);
        Home = Built.Base.Frame.Center.Clone();
    }
}
