// Traducido de features/works/presentation/works_controller.dart.
#nullable disable
namespace Worldloom.Features.Works.Presentation;
using Inventory = global::Worldloom.Features.Inventory.Domain.Inventory;
using Pieces = global::Worldloom.Features.Building.Domain.Pieces;


/// <summary>
/// Las obras grandes en el juego (`obras_grandes.md`): pone los corazones en
/// las ruinas, junta materiales, sube las piezas y teje los hilos del cielo.
/// </summary>
public partial class WorksController
{
    public static WorksController Live;
    /// <summary>Cuántas veces más rápido sube, solo para `--foto-obra-grande`.</summary>
    public static double PhotoHurry = 1.0;
    // ── Lo que se lee y la E ───────────────────────────────────────────
    public const double Reach = 2.6;
    public readonly WorldGame Game;
    public readonly CoopController Coop;
    public readonly CampController Camp;
    public readonly BuildingController Building;
    public readonly VillageController Villages;
    public readonly EnergyController Energy;
    public readonly EnergyStore _store;
    public WorldOwner _owner;
    public WorksState _state = new WorksState();
    public WorksAuthority _authority;
    public BuildState _buildSeen;
    public WorksView _view;
    public long? _seed;
    public object _sessionSeen;
    public bool _gotWorld = false;
    public bool _dirty = false;
    public double _clock = 0.0;
    public double _checkAt = 0.0;
    public double _saveAt = 0.0;
    /// <summary>Torres con piezas que ya se pueden pagar: las que piden pulsos.</summary>
    public readonly DartSet<long> _busy = new DartSet<long>();
    public readonly DartMap<long, double> _lift = new DartMap<long, double>();
    /// <summary>Piezas que no se dejaron poner, por torre: (índice → veces).</summary>
    public readonly DartMap<long, DartMap<long, long>> _stuck = new DartMap<long, DartMap<long, long>>();
    /// <summary>Lo más caro de un cuadro desde que se puso en 0 (µs), para las pruebas.</summary>
    public long WorstUs = 0;
    /// <summary>Lo más caro de un cuadro desde que se puso en 0 (µs), para las pruebas.</summary>
    public long TotalUs = 0;
    /// <summary>Lo más caro de un cuadro desde que se puso en 0 (µs), para las pruebas.</summary>
    public long Frames = 0;
    public readonly DartMap<string, long> Laps = new DartMap<string, long>();
    // ── Los corazones (§2) ─────────────────────────────────────────────
    public SpotSearch _search;
    public readonly DartSet<long> _noSpot = new DartSet<long>();
    public bool _checked = false;
    /// <summary>Cuánto creció el hilo de cada torre terminada (0–1).</summary>
    public readonly DartMap<long, double> _grown = new DartMap<long, double>();
    public double _woven = 0.0;

    public WorksController(WorldGame game, CoopController coop, CampController camp, BuildingController building, VillageController villages, EnergyController energy, EnergyStore store = null)
    {
        this.Game = game;
        this.Coop = coop;
        this.Camp = camp;
        this.Building = building;
        this.Villages = villages;
        this.Energy = energy;
        this._store = store ?? new EnergyStore(name: "obras.json");
        Live = this;
        Building.AfterFrame.Add(_frame);
        Camp.OfferSources.Add(_offers);
        Camp.LightHooks.Add(_lights);
        Energy.Tower = (Gives: (System.Func<long, double>)((long id) => ((_state.OfHeart(id) is { } t1_ ? ((bool?)t1_.Done) : default(bool?)) ?? false) ? WorksRules.Output : 0.0), Says: StatusOf, Wants: (System.Func<long, bool>)((long id) =>
        {
            var t = _state.OfHeart(id);
            return (t is not null) && _busy.Contains(t.Village);
        }));
        System.Action<long, DartMap<string, object>> previous = Coop.OnGame;
        Coop.OnGame = (long from, DartMap<string, object> d) =>
        {
            if (!_onGame(from, d))
            {
                if (previous is { } t2_) t2_(from, d);
            }
        };
        _owner = new WorldOwner(Coop.Gate, () =>
        {
            if (_dirty)
            {
                _save();
            }
        });
    }

    public WorksState State
    {
        get => _state;
    }

    public WorksAuthority Authority
    {
        get => _authority;
    }

    public BuildState Build
    {
        get => Building.State;
    }

    public string Me
    {
        get => $"{((Coop.Session is { } t3_ ? ((long?)t3_.LocalId) : default(long?)) ?? 0)}";
    }

    public bool _decides
    {
        get => (Coop.Session is null) || Coop.Session.IsHost;
    }

    public string _myName
    {
        get => (Coop.Session is { } t4_ ? t4_.LocalName : default(string)) ?? "Tú";
    }

    public T _lap<T>(string name, System.Func<T> run)
    {
        var sw = new DartStopwatch();
        sw.Start();
        var @out = run();
        Laps[name] = System.Math.Max(Laps.Get(name) ?? 0, sw.ElapsedMicroseconds);
        return @out;
    }

    public void _frame(double dt)
    {
        dt = Game.Held(dt);
        long? seed = Game.PlanetSeed;
        if (seed is null)
        {
            return;
        }
        if (seed.Value != _seed)
        {
            _load(seed.Value);
        }
        var sw = new DartStopwatch();
        sw.Start();
        if (!D.Identical(Build, _buildSeen))
        {
            _buildSeen = Build;
            _authority = new WorksAuthority(_state, Build);
        }
        _clock += dt;
        _watchSession();
        if (_decides)
        {
            _lap("buscar", _found);
            if (_clock >= _checkAt)
            {
                _checkAt = _clock + 0.5;
                _lap("revisar", _check);
            }
            _lap("subir", () => { _raise(dt); });
        }
        _lap("dibujar", () => { _draw(dt); });
        if (_dirty && _clock - _saveAt > 20L)
        {
            _saveAt = _clock;
            _save(later: true);
        }
        long us = sw.ElapsedMicroseconds;
        WorstUs = System.Math.Max(WorstUs, us);
        TotalUs += us;
        Frames++;
    }

    /// <summary>Busca de a dos candidatos por cuadro, así no se nota.</summary>
    public void _found()
    {
        var world = Villages.World;
        if (world is null)
        {
            return;
        }
        var s = _search;
        if (s is null)
        {
            if (!_checked)
            {
                _checked = true;
                foreach (long v in WorksRepair.Lost(_state, Build))
                {
                    _state.Towers.Remove(v);
                    _dirty = true;
                }
            }
            foreach (var v in world.Villages)
            {
                if ((v.Kind != VillageKind.Ruin) || _state.Towers.ContainsKey(v.Id))
                {
                    continue;
                }
                if (_noSpot.Contains(v.Id))
                {
                    continue;
                }
                // El corazón ya está y la torre no se guardó: se retoma.
                var d2 = v.At(0.0, 0.0, Game.FlightWorld.Sampler.Config.Radius);
                var old = WorksRepair.Orphan(_state, Build, d2 * Game.FlightWorld.FloorRadius(d2));
                if (old is not null)
                {
                    long level = _seat(Build.Bases[old.Base].Frame).Level;
                    _run(DartList<DartMap<string, object>>.Of(new DartMap<string, object>[]
                    {
                        _authority.Born(new Tower(v.Id, old.Base, old.Id, level)),
                    }));
                    return;
                }
                _search = new SpotSearch(v, (double u, double w) =>
                {
                    var d3 = v.At(u, w, Game.FlightWorld.Sampler.Config.Radius);
                    return Game.FlightWorld.IsWater(d3) ? (double?)(null) : (double?)(Game.FlightWorld.FloorRadius(d3));
                });
                return;
            }
            return;
        }
        for (long i = 0; i < 2 && (!s.Done); i++)
        {
            s.Step();
        }
        if (!s.Done)
        {
            return;
        }
        _search = null;
        (double, double)? at = s.Best;
        if (at is null)
        {
            _noSpot.Add(s.Village.Id);
            return;
        }
        var d = s.Village.At(at.Value.Item1, at.Value.Item2, Game.FlightWorld.Sampler.Config.Radius);
        var center = d * Game.FlightWorld.FloorRadius(d);
        var frame = new BuildBase(-1L, center, d, "").Frame;
        var seat = _seat(frame);
        (long Base, long Piece)? got = Building.FoundWork(center, Pieces.CorazonTorre, seat.Level * BaseRules.WallHeight);
        if (got is null)
        {
            _noSpot.Add(s.Village.Id);
            return;
        }
        _run(DartList<DartMap<string, object>>.Of(new DartMap<string, object>[]
        {
            _authority.Born(new Tower(s.Village.Id, got.Value.Base, got.Value.Piece, seat.Level)),
        }));
    }

    public PlanSeat _seat(BaseFrame frame)
    {
        const double o = -2.8;
        return PlanSeat.Seat(((Blueprint)(object)TowerPlan.All.First), 0L, o, o, (double x, double z) =>
        {
            var p = frame.ToWorld(x, z);
            var d = p.Normalized();
            return ((d * Game.FlightWorld.FloorRadius(d)) - frame.Center).Dot(frame.Up);
        });
    }

    // ── La obra (§3) ───────────────────────────────────────────────────
    public void _check()
    {
        var a = _authority;
        foreach (var t in _state.Towers.Values)
        {
            if (!t.Rising)
            {
                _busy.Remove(t.Village);
                continue;
            }
            if (a.ScaffoldOf(t) is null)
            {
                var rows = a.Missing(t);
                var stuck = _stuck[t.Village];
                var plan = ScaffoldOfBlueprints.Parse(rows);
                if ((stuck is null) && plan.IsNotEmpty)
                {
                    var clash = _lap<DartSet<long>>("choques", () => D.Build(new DartSet<long>(), l5_ =>
                    {
                        foreach ((long Index, string Why) k in Build.PlanClashes(t.Base, plan.Values.ToList()))
                        {
                            l5_.Add(k.Index);
                        }
                    }));
                    var free = D.Build(new DartList<DartList<object>>(), l6_ =>
                    {
                        foreach (var it7_ in rows.Indexed)
                        {
                            long i = it7_.Item1;
                            var r = it7_.Item2;
                            if (!clash.Contains(i))
                            {
                                l6_.Add(r);
                            }
                        }
                    });
                    if (free.IsNotEmpty)
                    {
                        _lap<bool>("andamio", () => Building.ProjectWork(t.Base, WorksAuthority.NameOf(t.Stage), free));
                    }
                }
            }
            _run(a.Pull(t, _chestsBy(t)));
            (long, DartMap<string, long>)? next = a.Next(t);
            if (next is null)
            {
                _busy.Remove(t.Village);
            }
            else
            {
                _busy.Add(t.Village);
            }
            var on = a.Advance(t);
            if (on is not null)
            {
                _stuck.Remove(t.Village);
                _run(DartList<DartMap<string, object>>.Of(new DartMap<string, object>[] { on }));
            }
        }
    }

    public DartList<long> _chestsBy(Tower t)
    {
        var heart = StationState.PositionOf(Build, t.Heart);
        if (heart is null)
        {
            return new DartList<long>();
        }
        return D.Build(new DartList<long>(), l8_ =>
        {
            foreach (long id in Build.Chests.Keys)
            {
                if (StationState.PositionOf(Build, id) is var s9_ && s9_ is { } t10_ && t10_ is var p && (p.DistanceTo(heart) <= PostRules.Reach))
                {
                    l8_.Add(id);
                }
            }
        });
    }

    public void _raise(double dt)
    {
        var a = _authority;
        foreach (long v in _busy.ToList())
        {
            var t = _state.Towers[v];
            double acc = (_lift.Get(v) ?? 0.0) + System.Math.Min(dt, 0.25) * PhotoHurry * WorksRules.Speed(Energy.State.ForceOf(t.Heart));
            if (acc < 1L)
            {
                _lift[v] = acc;
                continue;
            }
            _lift[v] = acc - 1L;
            (long, DartMap<string, long>)? next = a.Next(t);
            var sc = a.ScaffoldOf(t);
            if ((next is null) || (sc is null))
            {
                _busy.Remove(v);
                continue;
            }
            var (i, cost) = next.Value;
            if (Building.RaiseWork(sc.Id, i))
            {
                _run(DartList<DartMap<string, object>>.Of(new DartMap<string, object>[] { a.Spend(t, cost) }));
                continue;
            }
            // No entra (algo la tapa): después de unos intentos se deja.
            var tries = (_stuck[v] ??= new DartMap<long, long>());
            tries[i] = (tries.Get(i) ?? 0) + 1;
            if (tries.Get(i).Value >= 3)
            {
                Building.DropWork(sc.Id, i);
            }
        }
    }

    /// <summary>Una línea sobre el corazón [id].</summary>
    public string StatusOf(long id)
    {
        var t = _state.OfHeart(id);
        var a = _authority;
        if ((t is null) || (a is null))
        {
            return "";
        }
        if (t.Stage == 0)
        {
            return "dormida";
        }
        if (t.Done)
        {
            return $"genera {D.Round(WorksRules.Output)} pulsos";
        }
        var n = a.NeedsOf(t);
        var head = $"tramo {t.Stage} de {TowerPlan.Stages}";
        var list = D.Build(new DartList<string>(), l11_ =>
        {
            foreach (var e in D.Also(n.Items.Entries.ToList(), o12_ =>
            {
                o12_.Sort((DartMapEntry<string, long> x, DartMapEntry<string, long> y) => D.Compare(D.L(y.Value), D.L(x.Value)));
            }))
            {
                l11_.Add($"{D.L(e.Value)} de {DartString.ToLowerCase(Items.Of(((string)(object)e.Key)).Name)}");
            }
            foreach (var it13_ in n.Gifts)
            {
                var g = it13_.Item1;
                long left = it13_.Item2;
                l11_.Add($"{left} de {g.Label}");
            }
        });
        if (list.IsEmpty)
        {
            return $"{head} · subiendo: quedan {n.Pieces} piezas";
        }
        string more = (list.Length > 3) ? $" y {list.Length - 3} cosas más" : "";
        return $"{head} · faltan {list.Take(3L).Join(", ")}{more}";
    }

    public DartMap<string, long> _bag()
    {
        var @out = new DartMap<string, long>();
        foreach (var s in Camp.Inventory.Slots)
        {
            if (s is not null)
            {
                @out[s.Id] = (@out.Get(s.Id) ?? 0) + s.Count;
            }
        }
        return @out;
    }

    public IEnumerable<InteractOffer> _offers()
    {
        var a = _authority;
        if ((a is null) || (!Camp.FreeOnFoot) || Energy.HoldingThread)
        {
            yield break;
        }
        var pos = Game.LocalState.Rider.Position;
        foreach (var t in _state.Towers.Values)
        {
            if (t.Done)
            {
                continue;
            }
            var p = StationState.PositionOf(Build, t.Heart);
            if ((p is null) || p.DistanceToSquared(pos) > 36L)
            {
                continue;
            }
            DartMap<string, long> give = t.Rising ? WorksAuthority.OfferOf(a.NeedsOf(t), _bag()) : new DartMap<string, long>();
            long n = give.Values.Fold(0L, (long x, long y) => x + y);
            var up = p.Normalized();
            yield return new InteractOffer(key: ("torre", t.Village), point: p + (up * 0.8), radius: 0.4, reach: Reach, label: (t.Stage == 0) ? "E  Despertar la torre" : (n > 0) ? $"E  Entregar {n} {((n == 1) ? "cosa" : "cosas")}" : "No llevas nada que sirva", name: "Corazón de la torre", act: () => Use(t.Village));
        }
    }

    /// <summary>La E en el corazón de la ruina [v]: despertar o entregar.</summary>
    public bool Use(long v)
    {
        var t = _state.Towers[v];
        if ((t is null) || t.Done)
        {
            return false;
        }
        if (t.Stage == 0)
        {
            var b = Build.Bases[t.Base];
            if (b is null)
            {
                return false;
            }
            var seat = _seat(b.Frame);
            // Lo que agrega el asiento: el cimiento y los escalones.
            long from = seat.Pieces.Length - seat.Foundations;
            _request(new DartMap<string, object>
            {
                { "k", "ob_despertar" },
                { "v", v },
                { "nombre", _myName },
                { "pie", D.Build(new DartList<DartList<object>>(), l14_ =>
                {
                    foreach (var it15_ in seat.Pieces.Indexed)
                    {
                        long i = it15_.Item1;
                        (double H, string Type, double X, double Yaw, double Z) p = it15_.Item2;
                        if (i >= from)
                        {
                            l14_.Add(ScaffoldOfBlueprints.Row(p, seat.Masks.Get(i) ?? 0));
                        }
                    }
                }) },
            });
            return true;
        }
        var give = WorksAuthority.OfferOf(_authority.NeedsOf(t), _bag());
        if (give.IsEmpty)
        {
            return true;
        }
        _request(new DartMap<string, object> { { "k", "ob_dar" }, { "v", v }, { "o", give }, { "nombre", _myName } });
        GameSounds.Combat(SfxKind.Thump, gain: 0.55, pitch: 0.8);
        return true;
    }

    // ── Coop y guardado (§7) ───────────────────────────────────────────
    public void _request(DartMap<string, object> req)
    {
        var r = D.Build(new DartMap<string, object>(), l16_ =>
        {
            l16_.AddAll(req);
            l16_["j"] = Me;
        });
        var s = Coop.Session;
        if ((s is null) || s.IsHost)
        {
            _run((_authority is { } t17_ ? t17_.Handle(r) : default(DartList<DartMap<string, object>>)) ?? new DartList<DartMap<string, object>>());
        }
        else
        {
            s.SendGame(new DartMap<string, object> { { "k", "obgpedido" }, { "r", r } });
        }
    }

    public void _run(DartList<DartMap<string, object>> changes)
    {
        if (changes.IsEmpty)
        {
            return;
        }
        _apply(changes);
        var s = Coop.Session;
        if ((s is not null) && s.IsHost)
        {
            s.SendGame(new DartMap<string, object> { { "k", "obgcambios" }, { "c", changes } });
        }
    }

    public void _apply(DartList<DartMap<string, object>> changes)
    {
        foreach (var c in changes)
        {
            var spent = _state.Apply(c, Build, me: Me);
            if (spent.IsNotEmpty)
            {
                Camp.Spend(spent);
            }
            if ((D.Eq(c["k"], "ob_entrega")) && (c["c"] is not null))
            {
                Building.ChestsChanged();
            }
            var t = _state.Towers.GetN(((D.NumOrNull(c["v"])) is { } t18_ ? D.ToInt(t18_) : default(long?)));
            if ((t is not null) && (D.Eq(c["k"], "ob_despierta")))
            {
                Camp.Say("La torre despierta");
                GameSounds.Combat(SfxKind.BowString, gain: 0.7, pitch: 0.5);
            }
            if ((t is not null) && (D.Eq(c["k"], "ob_tramo")))
            {
                GameSounds.Combat(SfxKind.BowString, gain: 0.8, pitch: 0.6);
                var who = (D.Also(t.Helpers.ToList(), o19_ => { o19_.Remove(""); }));
                who.Sort();
                Camp.Say((!t.Done) ? $"Tramo {t.Stage - 1} terminado" : _state.AllDone ? $"El mundo vuelve a estar tejido. Lo hicieron: {who.Join(", ")}" : ("La torre está en pie: genera " + $"{D.Round(WorksRules.Output)} pulsos"));
            }
        }
        _dirty = true;
    }

    public void _watchSession()
    {
        var s = Coop.Session;
        if (D.Identical(s, _sessionSeen))
        {
            return;
        }
        _sessionSeen = s;
        _gotWorld = false;
        if ((s is not null) && (!s.IsHost))
        {
            s.SendGame(new DartMap<string, object> { { "k", "obghola" } });
        }
    }

    public bool _onGame(long from, DartMap<string, object> d)
    {
        var k = d["k"];
        if ((!(k is string)) || (!DartString.StartsWith(((string)k), "obg")))
        {
            return false;
        }
        var s = Coop.Session;
        if (s is null)
        {
            return true;
        }
        switch (((string)k))
        {
            case "obgpedido":
                var r = ((D.AsMap<object, object>(d["r"])) is { } t20_ ? t20_.Cast<string, object>() : default(DartMap<string, object>));
                if (s.IsHost && (r is not null))
                {
                    _run((_authority is { } t21_ ? t21_.Handle(D.Build(new DartMap<string, object>(), l22_ =>
                    {
                        l22_.AddAll(r);
                        l22_["j"] = $"{from}";
                    })) : default(DartList<DartMap<string, object>>)) ?? new DartList<DartMap<string, object>>());
                }
                break;
            case "obgcambios":
                if (s.IsHost)
                {
                    return true;
                }
                _apply(D.Build(new DartList<DartMap<string, object>>(), l23_ =>
                {
                    foreach (var c in (D.AsList<object>(d["c"])) ?? new DartList<object>())
                    {
                        if (D.IsMap(c))
                        {
                            l23_.Add(D.AsMap<object, object>(c).Cast<string, object>());
                        }
                    }
                }));
                break;
            case "obghola":
                if (s.IsHost)
                {
                    s.SendGame(new DartMap<string, object> { { "k", "obgmundo" }, { "para", $"{from}" }, { "w", _state.ToJson() } });
                }
                break;
            case "obgmundo":
                if (s.IsHost || (!D.Eq(d["para"], $"{s.LocalId}")) || _gotWorld)
                {
                    return true;
                }
                _gotWorld = true;
                var o24_ = new WorksState();
                o24_.LoadJson(((D.AsMap<object, object>(d["w"])) is { } t25_ ? t25_.Cast<string, object>() : default(DartMap<string, object>)) ?? new DartMap<string, object>());
                _state = o24_;
                _authority = new WorksAuthority(_state, Build);
                break;
        }
        return true;
    }

    public void _load(long seed)
    {
        if (_dirty)
        {
            _save();
        }
        _seed = seed;
        _state = new WorksState();
        _owner.Loaded(seed);
        DartMap<string, object> saved = (_owner.Mine && (Coop.Session is null)) ? (DartMap<string, object>)(_store.Load(seed)) : (DartMap<string, object>)(null);
        if (saved is not null)
        {
            _state.LoadJson(saved);
        }
        _authority = new WorksAuthority(_state, Build);
        _search = null;
        _checked = false;
        _noSpot.Clear();
        _busy.Clear();
        _lift.Clear();
        _stuck.Clear();
        _grown.Clear();
        // Las que ya estaban en pie no vuelven a crecer.
        foreach (var t in _state.Towers.Values)
        {
            if (t.Done)
            {
                _grown[t.Village] = 1.0;
            }
        }
        _dirty = false;
    }

    public void _save(bool later = false)
    {
        long? seed = _seed;
        if ((seed is null) || (!_decides) || (!_owner.Mine))
        {
            return;
        }
        _dirty = false;
        var data = _state.ToJson();
        if (later)
        {
            _store.SaveLater(seed.Value, data);
        }
        else
        {
            _store.Save(seed.Value, data);
        }
    }

    public void _draw(double dt)
    {
        var cam = Game.CameraPosition;
        var done = D.Build(new DartList<Tower>(), l26_ =>
        {
            foreach (var t in _state.Towers.Values)
            {
                if (t.Done && Build.Bases.ContainsKey(t.Base))
                {
                    l26_.Add(t);
                }
            }
        });
        if ((_view is null) && _state.Towers.IsEmpty)
        {
            return;
        }
        var view = (_view ??= new WorksView(Game.Scene));
        view.Begin();
        foreach (var t in _state.Towers.Values)
        {
            var p = StationState.PositionOf(Build, t.Heart);
            if ((p is null) || p.DistanceToSquared(cam) > 160L * 160L)
            {
                continue;
            }
            view.Heart(p, p.Normalized(), _clock, (t.Stage == 0) ? 0.45 : (_busy.Contains(t.Village) ? 1.0 : 0.7));
        }
        DartList<Vector3> tips = new DartList<Vector3>();
        foreach (var t in done)
        {
            double g = _grown[t.Village] = System.Math.Min(1.0, (_grown.Get(t.Village) ?? 0.0) + (dt / 6L));
            var b = Build.Bases[t.Base];
            var up = b.Frame.Up;
            var tip = b.Frame.Center + (up * (t.Level * BaseRules.WallHeight + TowerPlan.Tip));
            tips.Add(tip);
            view.Beam(tip, up, cam, g * g * (3L - 2L * g), _clock);
        }
        if (_state.AllDone)
        {
            _woven = System.Math.Min(1.0, _woven + (dt / 6L));
            foreach (var it27_ in WorksWeave.Pairs(tips.Length, (long a2, long b2) => tips[a2].DistanceToSquared(tips[b2])))
            {
                long a = it27_.Item1;
                long b = it27_.Item2;
                view.Arc(tips[a], tips[b], cam, _woven);
            }
        }
        view.End();
    }

    public void _lights(LocalLightPicker lights)
    {
        var cam = Game.CameraPosition;
        foreach (var t in _state.Towers.Values)
        {
            var p = StationState.PositionOf(Build, t.Heart);
            if ((p is null) || p.DistanceToSquared(cam) > 3600L)
            {
                continue;
            }
            var o28_ = lights.Ask(("torre", t.Village));
            o28_.Position.SetFrom(p + (p.Normalized() * 1.2));
            o28_.Range = 6.0;
            o28_.Color.SetValues(1.0, 0.78, 0.42);
            o28_.Intensity = ((t.Stage == 0) ? 2.5 : 4.5) * (0.85 + 0.15 * System.Math.Sin(_clock * 1.8));
        }
    }

    public void Dispose()
    {
        if (_dirty)
        {
            _save();
        }
        Building.AfterFrame.Remove(_frame);
        Camp.OfferSources.Remove(_offers);
        Camp.LightHooks.Remove(_lights);
        Energy.Tower = null;
        _owner.Dispose();
        if (_view is { } t29_) t29_.Dispose();
        if (D.Identical(Live, this))
        {
            Live = null;
        }
    }
}
