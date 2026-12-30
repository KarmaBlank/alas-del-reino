// Traducido de features/race/presentation/track_controller.dart.
#nullable disable
namespace Worldloom.Features.Race.Presentation;


/// <summary>
/// Las pistas del mundo, sus postes y muelles, la E para largar y los
/// cristales de habilidad (`carreras_tierra_agua.md` §3–§5). Se engancha
/// a [RaceController] (cuadro, nombres, fin de carrera) sin que este
/// sepa de pistas.
/// </summary>
public partial class TrackController
{
    /// <summary>Hasta dónde se ven los postes (u) y desde cuánto se arma el circuito.</summary>
    public const double SeeRange = 1500.0;
    /// <summary>Postes abiertos por un altar: se ven desde aquí (u).</summary>
    public const double OpenRange = 3000.0;
    /// <summary>Distancia a la que la E larga (u).</summary>
    public const double Reach = 6.0;
    /// <summary>Distancia a la que la E larga (u).</summary>
    public const double DockReach = 9.0;
    /// <summary>Más lejos que esto del altar, el panel se cierra (u).</summary>
    public const double AltarReach = 10.0;
    /// <summary>Ids de las salidas que pone el altar (no son pistas del atlas).</summary>
    public const long AltarLand = -2;
    /// <summary>Ids de las salidas que pone el altar (no son pistas del atlas).</summary>
    public const long AltarWater = -1;
    public static MeshGeometry _postGeo;
    public static MeshGeometry _dockGeo;
    public static readonly PhysicallyBasedMaterial _mat = D.Also(new PhysicallyBasedMaterial(), o1_ =>
    {
        o1_.BaseColorFactor = Vector4.Create(1.0, 1.0, 1.0, 1.0);
        o1_.VertexColorWeight = 1.0;
        o1_.EmissiveFactor = Vector4.Create(0.04, 0.035, 0.03, 1.0);
        o1_.RoughnessFactor = 0.9;
    });
    // Fundidos: nada aparece ni se va de golpe.
    public const double _fadeTime = 0.6;
    public readonly WorldGame Game;
    public readonly RaceController Race;
    /// <summary>
    /// Qué se monta ahora: null a pie o en el ave; si no, el tipo de la
    /// compañera montada.
    /// </summary>
    public readonly System.Func<global::Worldloom.Features.Creatures.Domain.MountKind> MountKind;
    /// <summary>Clave de la montura para los cristales ('ave' o la compañera).</summary>
    public readonly System.Func<string> MountKey;
    /// <summary>Un aviso corto en pantalla.</summary>
    public readonly System.Action<string> Say;
    /// <summary>Se lee una vez: es del jugador, no del mundo.</summary>
    public readonly RaceCrystals Crystals = Store.Load();
    public long? _seed;
    public PlanetConfig _config;
    public TerrainSampler _sampler;
    public DartList<RaceTrack> _tracks = new DartList<RaceTrack>();
    public bool _loading = false;
    /// <summary>Circuitos armados por id de pista (null: no cabe).</summary>
    public readonly DartMap<long, RaceCourse> _courses = new DartMap<long, RaceCourse>();
    public bool _building = false;
    /// <summary>Postes y muelles en escena, por id de pista.</summary>
    public readonly DartMap<long, Node> _nodes = new DartMap<long, Node>();
    public readonly DartMap<Node, (bool Grow, double Start)> _fades = new DartMap<Node, (bool Grow, double Start)>();
    public double _clock = 0.0;
    public double _scanAt = 0.0;
    public RaceTrack _near;
    /// <summary>El panel del altar abierto, o null.</summary>
    public readonly ValueNotifier<AltarPanel> Altar = new ValueNotifier<AltarPanel>(null);
    public Vector3 _altarAt;
    public AltarRaces _altarPlan;
    public bool _altarPlanning = false;
    public string _altarMessage;
    public double _altarRefresh = 0.0;
    /// <summary>Las salidas del altar: postes y muelles como los de una pista.</summary>
    public readonly DartList<RaceTrack> _extra = new DartList<RaceTrack>();
    /// <summary>Dónde va el poste de una salida del altar (si no, sobre el terreno).</summary>
    public readonly DartMap<long, Vector3> _placeAt = new DartMap<long, Vector3>();

    public TrackController(WorldGame game, RaceController race, System.Func<global::Worldloom.Features.Creatures.Domain.MountKind> mountKind, System.Func<string> mountKey, System.Action<string> say)
    {
        this.Game = game;
        this.Race = race;
        this.MountKind = mountKind;
        this.MountKey = mountKey;
        this.Say = say;
        System.Action<double> frame = Game.OnRaceFrame;
        Game.OnRaceFrame = (double dt) =>
        {
            if (frame is { } t2_) t2_(dt);
            _frame(dt);
        };
        System.Func<DartList<(Vector3 At, double Far, string Name)>> tags = Game.RaceTags;
        Game.RaceTags = () => D.Build(new DartList<(Vector3 At, double Far, string Name)>(), l3_ =>
        {
            if ((tags is { } t4_ ? t4_() : default(DartList<(Vector3 At, double Far, string Name)>)) is { } s5_) l3_.AddAll(s5_);
            l3_.AddAll(_tags());
        });
        var o6_ = Race;
        o6_.Effects = (() => Crystals.EffectsFor(MountKey()));
        o6_.OnFinish = _onFinish;
    }

    public bool AltarOpen
    {
        get => ((AltarPanel)(object)Altar.Value) is not null;
    }

    public IEnumerable<RaceTrack> _all
    {
        get => _extra.IsEmpty ? _tracks : D.Build(new DartList<RaceTrack>(), l7_ =>
        {
            l7_.AddAll(_tracks);
            l7_.AddAll(_extra);
        });
    }

    public string _key(RaceTrack t)
    {
        return $"{(_seed ?? 0)}:{t.Id}";
    }

    // ── Cuadro ─────────────────────────────────────────────────────────
    public void _frame(double dt)
    {
        // En pausa (dueño 2026-12-11): ni postes, ni muelles, ni altar.
        if (Paused.Races)
        {
            return;
        }
        var config = Game.Config;
        if ((config is { } t8_ ? t8_.Atlas : default(WorldAtlas)) is null)
        {
            return;
        }
        if ((config.Seed != _seed) && (!_loading))
        {
            _load(config);
        }
        _clock += dt;
        _stepFades();
        _stepAltar();
        if (_clock < _scanAt)
        {
            return;
        }
        _scanAt = _clock + 0.5;
        _scan();
    }

    public async Task _load(PlanetConfig config)
    {
        _loading = true;
        foreach (var n in _nodes.Values)
        {
            Game.Scene.Remove(n);
        }
        _nodes.Clear();
        _fades.Clear();
        _courses.Clear();
        _extra.Clear();
        _placeAt.Clear();
        _altarAt = null;
        _altarPlan = null;
        Altar.Value = null;
        _seed = config.Seed;
        _config = config;
        _tracks = new DartList<RaceTrack>();
        var sampler = new TerrainSampler(config);
        _sampler = sampler;
        Race.Ground = new SamplerCourseGround(sampler);
        try
        {
            var tracks = await DartIsolate.Run(() =>
            {
                var ground = new SamplerCourseGround(new TerrainSampler(config));
                return RaceTracks.Near(config.Atlas, ground);
            });
            if (_seed == config.Seed)
            {
                _tracks = tracks;
            }
        }
        catch (System.Exception _)
        {
        }
        finally
        {
            _loading = false;
        }
    }

    public Vector3 _me
    {
        get => Game.LocalState.Active.Position;
    }

    public double _range(RaceTrack t)
    {
        return (t.Id >= 0 && Crystals.Opened.Contains(_key(t))) ? OpenRange : SeeRange;
    }

    public void _scan()
    {
        var me = _me;
        var up = me.Normalized();
        double radius = (Game.Config is { } t9_ ? ((double?)t9_.Radius) : default(double?)) ?? 1.0;
        RaceTrack near = default;
        double nearD = DartDouble.Infinity;
        RaceTrack toBuild = default;
        double buildD = DartDouble.Infinity;
        var seen = new DartSet<long>();
        foreach (var t in _all)
        {
            double d = System.Math.Acos(D.Clamp((double)up.Dot(t.Start), -1.0, 1.0)) * radius;
            if (d > _range(t))
            {
                continue;
            }
            if (!_courses.ContainsKey(t.Id))
            {
                if (d < buildD)
                {
                    buildD = d;
                    toBuild = t;
                }
                continue;
            }
            if (_courses[t.Id] is null)
            {
                continue;
            }
            seen.Add(t.Id);
            _nodes[t.Id] ??= _addNode(t);
            double r = (t.Kind == RaceKind.Water) ? DockReach : Reach;
            var at = _nodes[t.Id].Position;
            double dd = at.DistanceTo(me);
            if (dd < r && dd < nearD)
            {
                nearD = dd;
                near = t;
            }
        }
        foreach (long id in _nodes.Keys.ToList())
        {
            if (!seen.Contains(id))
            {
                _fadeOut(_nodes.Remove(id));
            }
        }
        _near = near;
        if ((toBuild is not null) && (!_building))
        {
            _build(toBuild);
        }
    }

    /// <summary>Arma el circuito de [t] en un isolate (uno a la vez, §3).</summary>
    public async Task _build(RaceTrack t)
    {
        var config = _config;
        if (config is null)
        {
            return;
        }
        _building = true;
        long? seed = _seed;
        try
        {
            var course = await WorkerPool.Heavy.Run((object _1) => TerrainCourse.Build(at: t.Start, forward: t.Forward, kind: t.Kind, ground: new SamplerCourseGround(new TerrainSampler(config))), null);
            if (seed == _seed)
            {
                _courses[t.Id] = course;
            }
        }
        catch (System.Exception _)
        {
            if (seed == _seed)
            {
                _courses[t.Id] = null;
            }
        }
        finally
        {
            _building = false;
        }
    }

    public Node _addNode(RaceTrack t)
    {
        bool water = t.Kind == RaceKind.Water;
        MeshGeometry geo = water ? (_dockGeo ??= _geo(GateMeshes.Dock())) : (_postGeo ??= _geo(GateMeshes.Post()));
        var config = _config;
        var sampler = _sampler;
        var d = t.Start;
        double h = sampler.Elevation(d.X, d.Y, d.Z) * config.MaxElevation;
        double surface = water ? System.Math.Max(0.0, h) : h;
        var up = d.Normalized();
        var z = (t.Forward - (up * t.Forward.Dot(up)));
        z.Normalize();
        var x = up.Cross(z);
        x.Normalize();
        var node = new Node(name: $"pista-{t.Id}", mesh: new Mesh(geo, _mat));
        node.Position = _placeAt[t.Id] ?? (up * (config.Radius + surface));
        node.Rotation = Quaternion.FromRotation(Matrix3.Columns(x, up, z));
        node.ShadowCastingMode = ShadowCastingMode.Off;
        node.Layers = RenderLayers.Clouds;
        Game.Scene.Add(node);
        node.Scale = Vector3.All(0.001);
        _fades[node] = (Grow: true, Start: _clock);
        return node;
    }

    public static MeshGeometry _geo(MeshArraysOfMeshArrays m)
    {
        return MeshGeometry.FromMeshData(MeshData.Build(positions: m.Positions, normals: m.Normals, colors: m.Colors, texCoords: m.Uvs, indices: D.Wide(m.Indices)));
    }

    public void _fadeOut(Node n)
    {
        _fades[n] = (Grow: false, Start: _clock);
    }

    public void _stepFades()
    {
        DartList<Node> done = new DartList<Node>();
        _fades.ForEach((Node n, (bool Grow, double Start) f) =>
        {
            double t = D.Clamp((double)((_clock - f.Start) / _fadeTime), 0.0, 1.0);
            double k = t * t * (3L - 2L * t);
            n.Scale = Vector3.All(System.Math.Max(f.Grow ? k : 1L - k, 0.001));
            if (t >= 1L)
            {
                done.Add(n);
            }
        });
        foreach (var n in done)
        {
            if (!_fades.RemoveOrNull(n).Value.Grow)
            {
                Game.Scene.Remove(n);
            }
        }
    }

    /// <summary>
    /// Montado en una compañera con un poste o muelle al alcance: la E es
    /// suya (antes que bajarse). A pie la E sigue siendo para montar.
    /// </summary>
    public bool WantsE
    {
        get => (_near is not null) && (MountKind() is not null) && (!(Race.Active && (!Race.FinishedRace)));
    }

    public bool _canRide(RaceKind kind)
    {
        var m = MountKind();
        return ((bool)(kind switch
        {
            var c10_ when c10_ == RaceKind.Land => (m == global::Worldloom.Features.Creatures.Domain.MountKind.Land) || (m == global::Worldloom.Features.Creatures.Domain.MountKind.Amphibious),
            var c11_ when c11_ == RaceKind.Water => (m == global::Worldloom.Features.Creatures.Domain.MountKind.Water) || (m == global::Worldloom.Features.Creatures.Domain.MountKind.Amphibious),
            var c12_ when c12_ == RaceKind.Air => true,
        }));
    }

    /// <summary>E junto al poste: larga su carrera si se va montado como toca.</summary>
    public void Interact()
    {
        var t = _near;
        var config = _config;
        if ((t is null) || (config is null))
        {
            return;
        }
        if (!_canRide(t.Kind))
        {
            Say((t.Kind == RaceKind.Land) ? "Monta una criatura de tierra para correr aquí" : "Monta una criatura de agua para correr aquí");
            return;
        }
        Race.StartCourse(at: t.Start * config.Radius, forward: t.Forward, kind: t.Kind, track: (t.Id < 0) ? (string)(null) : (string)(_key(t)));
        var c = Crystals.Equipped[MountKey()];
        if (c is not null)
        {
            Say($"Llevas el {DartString.ToLowerCase(c.Label)}");
        }
    }

    /// <summary>
    /// 1–6 junto a un poste: pone o saca ese cristal en la montura actual
    /// (§4). true si la tecla era suya.
    /// </summary>
    public bool Equip(long index)
    {
        if ((_near is null) || index < 0 || index >= SkillCrystal.Values.Length)
        {
            return false;
        }
        var c = SkillCrystal.Values[index];
        var mount = MountKey();
        bool had = Crystals.Equipped[mount] == c;
        if (!Crystals.Toggle(mount, c))
        {
            Say($"Aún no tienes el {DartString.ToLowerCase(c.Label)}");
            return true;
        }
        Say(had ? $"Sacaste el {DartString.ToLowerCase(c.Label)}" : $"{c.Label}: {c.Effect}");
        _save();
        return true;
    }

    /// <summary>
    /// E en el altar de la base (§5, §5.1): abre las pistas a ≤
    /// [openRange] u y abre el panel con las tres carreras (otra E lo
    /// cierra). Devuelve cuántas pistas abrió.
    /// </summary>
    public long OpenFromAltar(Vector3 at)
    {
        var config = _config;
        if ((config is null) || Paused.Races)
        {
            return 0;
        }
        if (CloseAltar())
        {
            return 0;
        }
        var up = at.Normalized();
        long opened = 0;
        foreach (var t in _tracks)
        {
            double d = System.Math.Acos(D.Clamp((double)up.Dot(t.Start), -1.0, 1.0)) * config.Radius;
            if (d <= OpenRange && Crystals.Opened.Add(_key(t)))
            {
                opened++;
            }
        }
        if (opened > 0)
        {
            _save();
        }
        _altarMessage = (opened > 0) ? (string)(($"El altar abrió {opened} pistas cercanas: sus banderines se ven " + "desde lejos")) : (string)(null);
        // Otro altar (o el mismo movido): sus circuitos se vuelven a armar.
        var before = _altarAt;
        if ((before is null) || before.DistanceTo(at) > 1L || (_altarPlan is null))
        {
            _altarAt = at.Clone();
            _altarPlan = null;
            _planAltar(config, at.Clone());
        }
        _refreshAltar();
        return opened;
    }

    /// <summary>Cierra el panel del altar. false si no estaba abierto.</summary>
    public bool CloseAltar()
    {
        if (((AltarPanel)(object)Altar.Value) is null)
        {
            return false;
        }
        Altar.Value = null;
        return true;
    }

    /// <summary>Arma las salidas del altar en un isolate (~40 ms, §5.1).</summary>
    public async Task _planAltar(PlanetConfig config, Vector3 at)
    {
        _altarPlanning = true;
        long? seed = _seed;
        try
        {
            var plan = await WorkerPool.Heavy.Run((object _1) => AltarRaces.Plan(at, new SamplerCourseGround(new TerrainSampler(config))), null);
            if ((seed == _seed) && ((_altarAt is { } t13_ ? t13_.DistanceTo(at) : default(double?)) == 0))
            {
                _altarPlan = plan;
            }
        }
        catch (System.Exception _)
        {
        }
        finally
        {
            _altarPlanning = false;
            if (AltarOpen)
            {
                _refreshAltar();
            }
        }
    }

    /// <summary>
    /// Con el panel abierto: se cierra lejos del altar y el rumbo de las
    /// pistas sigue a la cámara (cada 0,5 s).
    /// </summary>
    public void _stepAltar()
    {
        var at = _altarAt;
        if ((!AltarOpen) || (at is null))
        {
            return;
        }
        if (at.DistanceTo(_me) > AltarReach)
        {
            CloseAltar();
            return;
        }
        if (_clock >= _altarRefresh)
        {
            _refreshAltar();
        }
    }

    public void _refreshAltar()
    {
        _altarRefresh = _clock + 0.5;
        var at = _altarAt;
        var config = _config;
        if ((at is null) || (config is null))
        {
            return;
        }
        var plan = _altarPlan;
        var me = _me;
        var facing = Game.CameraHeading;
        var mount = MountKind();
        string where(Vector3 p)
        {
            return $"{D.Round(p.DistanceTo(me))} u, {AltarRaces.Bearing(me, p, facing)}";
        }
        (string Detail, string Label, bool Ready) land = default;
        (string Detail, string Label, bool Ready) water = default;
        if (plan is null)
        {
            string wait = _altarPlanning ? "Buscando un circuito…" : "Sin circuito";
            land = (Detail: wait, Label: "Carrera de tierra", Ready: false);
            water = (Detail: wait, Label: "Carrera de agua", Ready: false);
        }
        else
        {
            (Vector3 At, Vector3 Forward)? l = plan.Land;
            (Vector3 At, Vector3 Forward)? w = plan.Water;
            land = (l is null) ? (Detail: "Aquí no cabe un circuito de tierra", Label: "Carrera de tierra", Ready: false) : (Detail: (_canRide(RaceKind.Land) && (mount is not null)) ? "Sale de aquí: larga ya" : ("Pone la salida junto al altar · monta una criatura " + "de tierra"), Label: "Carrera de tierra", Ready: true);
            water = (w is null) ? (Detail: ("No hay agua honda a menos de " + $"{D.Round(RaceTracks.WaterReach)} u"), Label: "Carrera de agua", Ready: false) : (Detail: $"Pone las boyas de salida a {where(w.Value.At)}", Label: "Carrera de agua", Ready: true);
        }
        DartList<(double D, string Text)> open = new DartList<(double D, string Text)>();
        foreach (var t in _tracks)
        {
            if (!Crystals.Opened.Contains(_key(t)))
            {
                continue;
            }
            var p = t.Start * config.Radius;
            double d = p.DistanceTo(me);
            if (d > OpenRange * 1.2)
            {
                continue;
            }
            double? best = Crystals.Bests.Get(_key(t));
            bool done = Crystals.FinishedTracks.Contains(_key(t));
            open.Add((D: d, Text: ($"{t.Name} · {where(p)}" + $"{(done ? " ✓" : "")}" + $"{((best is not null) ? $" · mejor {_time(best.Value)}" : "")}")));
        }
        open.Sort(((double D, string Text) a, (double D, string Text) b) => D.Compare(a.D, b.D));
        Altar.Value = new AltarPanel(options: DartList<(string Detail, string Label, bool Ready)>.Of(new (string Detail, string Label, bool Ready)[]
        {
            (Detail: "Sale de aquí volando, como en un santuario", Label: "Carrera aérea", Ready: true),
            land,
            water,
        }), tracks: D.Build(new DartList<string>(), l14_ =>
        {
            foreach ((double D, string Text) o in open.Take(5L))
            {
                l14_.Add(o.Text);
            }
        }), message: _altarMessage);
    }

    public static string _time(double s)
    {
        long m = D.ToInt((double)s / 60L);
        double r = s - m * 60;
        return $"{m}:{DartString.PadLeft(D.ToStringAsFixed(r, 1L), 4L, "0")}";
    }

    /// <summary>1–3 con el panel del altar abierto. true si la tecla era suya.</summary>
    public bool AltarPick(long index)
    {
        var at = _altarAt;
        var config = _config;
        if ((!AltarOpen) || (at is null) || (config is null))
        {
            return false;
        }
        if (index < 0 || index > 2)
        {
            return index >= 0 && index < 9;
        }
        bool busy = Race.Active && (!Race.FinishedRace);
        if (busy)
        {
            _altarMessage = "Ya hay una carrera en curso";
            _refreshAltar();
            return true;
        }
        var plan = _altarPlan;
        switch (index)
        {
            case 0:
                CloseAltar();
                Race.StartCourse(at: at, forward: AltarRaces.ForwardAt(at), kind: RaceKind.Air);
                break;
            case 1:
                (Vector3 At, Vector3 Forward)? l = (plan is { } t15_ ? t15_.Land : default((Vector3 At, Vector3 Forward)?));
                if ((plan is null) || (l is null))
                {
                    return true;
                }
                var up = at.Normalized();
                // El poste, 4 u adelante del altar y a su altura (sobre el piso
                // de la base, no bajo él).
                var post = at + (l.Value.Forward * 4.0);
                double ground = _sampler.Elevation(post.X, post.Y, post.Z) * config.MaxElevation + config.Radius;
                _putStart(new RaceTrack(id: AltarLand, siteId: -1L, kind: RaceKind.Land, start: up, forward: l.Value.Forward), plan.LandCourse, post.Normalized() * System.Math.Max(at.Length, ground));
                CloseAltar();
                if (_canRide(RaceKind.Land) && (MountKind() is not null))
                {
                    Race.StartCourse(at: at, forward: l.Value.Forward, kind: RaceKind.Land);
                }
                else
                {
                    Say(("Salida puesta junto al altar: monta una criatura de tierra " + "y pulsa E en el poste"));
                }
                break;
            case 2:
                (Vector3 At, Vector3 Forward)? w = (plan is { } t16_ ? t16_.Water : default((Vector3 At, Vector3 Forward)?));
                if ((plan is null) || (w is null))
                {
                    return true;
                }
                _putStart(new RaceTrack(id: AltarWater, siteId: -1L, kind: RaceKind.Water, start: w.Value.At.Normalized(), forward: w.Value.Forward), plan.WaterCourse, null);
                CloseAltar();
                Say(($"Boyas de salida a {D.Round(w.Value.At.DistanceTo(_me))} u, " + $"{AltarRaces.Bearing(_me, w.Value.At, Game.CameraHeading)}: ve en " + "una criatura de agua y pulsa E en el muelle"));
                break;
        }
        return true;
    }

    /// <summary>Pone (o mueve) una salida del altar; el poste viejo se va con fundido.</summary>
    public void _putStart(RaceTrack t, RaceCourse course, Vector3 at)
    {
        _extra.RemoveWhere((RaceTrack e) => e.Id == t.Id);
        _extra.Add(t);
        _courses[t.Id] = course;
        if (at is not null)
        {
            _placeAt[t.Id] = at;
        }
        else
        {
            _placeAt.Remove(t.Id);
        }
        var old = _nodes.Remove(t.Id);
        if (old is not null)
        {
            _fadeOut(old);
        }
        _scanAt = 0.0;
        // aparece ya, sin esperar al próximo vistazo
    }

    public DartList<(Vector3 At, double Far, string Name)> _tags()
    {
        if (Paused.Races)
        {
            return new DartList<(Vector3 At, double Far, string Name)>();
        }
        var me = _me;
        DartList<(Vector3 At, double Far, string Name)> @out = new DartList<(Vector3 At, double Far, string Name)>();
        foreach (var e in _nodes.Entries)
        {
            var t = _all.FirstWhere((RaceTrack t2) => t2.Id == D.L(e.Key));
            var at = ((Node)(object)e.Value).Position;
            bool close = at.DistanceTo(me) < 40L;
            bool mine = t.Id >= 0 && Crystals.FinishedTracks.Contains(_key(t));
            string name = (t.Id < 0) ? ((t.Kind == RaceKind.Water) ? "Muelle del altar" : "Salida del altar") : t.Name;
            @out.Add((At: at + (at.Normalized() * 4.5), Far: 0.0, Name: close ? $"{name} · E largar · 1–6 cristal" : (mine ? $"{name} ✓" : name)));
        }
        return @out;
    }

    public void _onFinish(RaceKind kind, string track, double time)
    {
        var won = Crystals.Finish(trackKey: track, time: time);
        if (won.IsNotEmpty)
        {
            Say($"Ganaste: {won.Map((System.Func<SkillCrystal, string>)((SkillCrystal c) => c.Label)).Join(" y ")}");
        }
        _save();
    }

    public void _save()
    {
        Store.Save(Crystals);
    }

    public void Dispose()
    {
        _save();
        Altar.Dispose();
        foreach (var n in _nodes.Values)
        {
            Game.Scene.Remove(n);
        }
        _nodes.Clear();
    }
}

/// <summary>
/// `%APPDATA%\alas_del_reino\jugador_carreras.json` (§8). Es del jugador,
/// no del mundo. Si falla, sigue sin quejarse.
/// </summary>
public static partial class Store
{

    public static DartFile _file
    {
        get
        {
            return SavePaths.WorldFile("jugador_carreras.json");
        }
    }

    public static RaceCrystals Load()
    {
        try
        {
            var f = _file;
            if ((f is null) || (!f.ExistsSync()))
            {
                return new RaceCrystals();
            }
            return RaceCrystals.FromJson(D.JsonDecode(f.ReadAsStringSync()));
        }
        catch (System.Exception _)
        {
            return new RaceCrystals();
        }
    }

    public static void Save(RaceCrystals c)
    {
        try
        {
            var f = _file;
            if (f is null)
            {
                return;
            }
            f.Parent.CreateSync(recursive: true);
            f.WriteAsStringSync(D.JsonEncode(c.ToJson()));
        }
        catch (System.Exception _)
        {
        }
    }
}
