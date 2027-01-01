#nullable disable
using System.Collections.Generic;
using Worldloom.Features.Mount.Data;
using Worldloom.Features.Villages.Data;
using Worldloom.Features.Villages.Domain;
using M = System.Math;
namespace Worldloom.Features.Villages.Presentation;

/// <summary>Un pueblo cercano con su cuenta, sus caminos y lo que se ve de él.</summary>
public sealed class Town
{
    public Village V;
    public TownLife Life;
    public TownYard Yard;
    public TownLeg[][] Legs;
    public long LegsDay = long.MinValue;
    public bool Busy, Solid;
    public readonly Dictionary<string, (int Person, int Worker)> Who = [];
    /// <summary>Cuánto se ve (0–1) el lugar, cada puesto, cada cosa guardada y la brasa.</summary>
    public double Shown, Lit;
    public readonly double[] Spots = new double[7];
    public readonly double[][] Units = System.Array.ConvertAll(TownMeshes.Piles, p => new double[p.Length]);
}

/// <summary>
/// El pueblo vivo en escena (`vida_y_economia.md` §13): avanza la cuenta de los pueblos
/// cercanos, dice dónde está cada vecino, dibuja almacén, puestos y herramientas, y
/// recibe lo que trae el jugador.
/// </summary>
public sealed class TownController
{
    /// <summary>Desde dónde se calcula un pueblo y desde dónde se dibuja lo suyo (u, desde su orilla).</summary>
    const double Near = 420, See = 190, Hear = 14;
    public static TownController Live;

    readonly WorldGame Game;
    readonly CoopController Coop;
    readonly CampController Camp;
    readonly VillageController Villages;
    readonly TownLedger _ledger = new();
    readonly Dictionary<long, Town> _towns = [];
    readonly List<TownNote> _notes = [];
    readonly Node _root = new(name: "pueblo-vivo");
    readonly System.Random _rng = new();
    PlanetConfig _for;
    object _session;
    double _clock, _slowAt;
    bool _making, _added;

    // Un dibujo por forma, para todos los pueblos.
    sealed class Props { public InstancedMesh Mesh; public int Used; }
    Props _store, _embers;
    Props[] _spots, _units, _tools, _loads;
    readonly Matrix4 _m = new(default(Matrix4.CtorZero)), _none = new(default(Matrix4.CtorZero));

    public TownController(WorldGame game, CoopController coop, CampController camp, VillageController villages)
    {
        (Game, Coop, Camp, Villages) = (game, coop, camp, villages);
        Live = this;
        villages.Towns = this;
        var net = Coop.OnGame;
        Coop.OnGame = (from, d) => { if (!OnGame(d)) net?.Invoke(from, d); };
        Camp.LightHooks.Add(Lights);
    }

    long Day => Villages.Day;
    public Town Of(Village v) => _towns.GetValueOrDefault(v.Id);

    // ── Cada cuadro ────────────────────────────────────────────────────
    /// <summary>Antes de mover a la gente.</summary>
    public void Before(double dt)
    {
        if (Game.Config is not { } config || Villages.World is not { } world) return;
        if (!ReferenceEquals(config, _for)) Reset(config);
        Session();
        _clock += dt;
        if (_clock >= _slowAt) { _slowAt = _clock + 0.5; Scan(world, config); }
        foreach (var all in (Props[][])[_tools, _loads]) if (all is not null) foreach (var p in all) p.Used = 0;
    }

    void Reset(PlanetConfig config)
    {
        foreach (var t in _towns.Values) Unsolid(t);
        _towns.Clear(); _notes.Clear();
        _for = config;
        _notes.AddRange(_ledger.Load(config.Seed));
    }

    void Scan(VillageWorld world, PlanetConfig config)
    {
        if (!_added) { Game.Scene.Add(_root); _added = true; }
        var me = Game.LocalState.Active.Position;
        var dir = me.Normalized();
        foreach (var v in world.Villages)
        {
            if (!v.Inhabited || v.People.Length < 2) continue;
            double far = v.Direction.DistanceTo(dir) * config.Radius - v.Radius;
            var t = Of(v);
            if (t is null)
            {
                if (far > Near) continue;
                _towns[v.Id] = t = new Town { V = v, Life = new TownLife(TownBrief.Of(v, world.Roster, config.Seed)) };
                int worker = 0;
                for (int n = 0; n < v.People.Length; n++) t.Who[v.People[n].Id] = (n, TownBrief.Works(v.People[n]) ? worker++ : -1);
                foreach (var n in _notes) if (n.Town == v.Id) t.Life.Note(n);
            }
            else if (far > Near * 1.4 && !t.Busy) { Unsolid(t); _towns.Remove(v.Id); continue; }
            if (t.LegsDay != Day && !t.Busy) Plan(t, config);
        }
        if (_store is null && !_making && _towns.Count > 0) Make();
    }

    async void Plan(Town t, PlanetConfig config)
    {
        t.Busy = true;
        long day = Day;
        try
        {
            var crafts = (Craft[])t.Life.Dawn(day).Crafts.Clone();
            var (yard, legs) = await WorkerPool.Heavy.Run(static ((PlanetConfig C, Village V, TownYard Y, Craft[] K, long Day, double Sph) q) =>
            {
                var y = q.Y ?? TownYard.For(q.C, q.V);
                return (y, y.Day(q.K, q.Day, q.Sph));
            }, (config, t.V, t.Yard, crafts, day, VillageController.SecondsPerHour));
            if (ReferenceEquals(config, _for)) (t.Yard, t.Legs, t.LegsDay) = (yard, legs, day);
        }
        catch (System.Exception e) { System.Console.WriteLine($"pueblo {t.V.Id}: {e}"); t.LegsDay = day; }
        t.Busy = false;
    }

    // ── La gente ───────────────────────────────────────────────────────
    /// <summary>Dónde está; false si este no sigue un día de estos.</summary>
    public bool Pose(Village v, Villager p, VillagerPose o)
    {
        if (Of(v) is not { Legs: not null } t || !t.Who.TryGetValue(p.Id, out var w) || t.Legs[w.Person] is not { } legs) return false;
        var l = TownYard.Pose(legs, p.Shift, Villages.Hour, VillageController.SecondsPerHour, o, Routine.Speed * v.Scale);
        if (!o.Moving && w.Worker >= 0)
        {
            var c = Craft(t, w.Worker);
            // Trabaja mirando su puesto; sin con qué, espera parado al lado.
            if (l.Act == TownAct.Work) { if (!t.Life.CanWork(c, Day)) o.Working = false; if (t.Yard.Spots[(int)c] is { } s && !(c == Domain.Craft.Farmer && M.Abs(s.U - o.U) + M.Abs(s.V - o.V) > 1.5 * v.Scale)) o.Heading = M.Atan2(s.V - o.V, s.U - o.U); }
            if (l.Act == TownAct.Stow && t.Yard.Store is { } st) o.Heading = M.Atan2(st.V - o.V, st.U - o.U);
        }
        if (l.Act is TownAct.Eat or TownAct.Gather && !o.Moving) o.Heading = M.Atan2(-o.V, -o.U);
        (_leg, _townNow, _workerNow) = (l, t, w.Worker);
        return true;
    }
    TownLeg _leg; Town _townNow; int _workerNow;

    Craft Craft(Town t, int worker) => t.Life.Dawn(Day).Crafts[worker];

    /// <summary>Lo que lleva quien se acaba de poner con [Pose]: [at] es su cuerpo.</summary>
    public void Hold(FolkCrowd crowd, int i, Matrix4 at, VillagerPose o, Person s, double before)
    {
        if (_tools is null || _workerNow < 0 || s.Distance > 70) return;
        var craft = Craft(_townNow, _workerNow);
        bool day = _leg.Act != TownAct.Sleep && _leg.Act != TownAct.Gather && _leg.Act != TownAct.Visit;
        if (_leg.Loaded && (o.Moving || o.Working)) Load(craft, at);
        else if (day && _leg.Act == TownAct.Work)
        {
            var h = crowd.Hand(i);
            // Del puño, el mango cruza el antebrazo.
            double a = M.PI / 2 - h.Raise - (o.Working ? 0 : 0.5), c = M.Cos(a), n = M.Sin(a), y = -0.01;
            Put(_tools[(int)craft], at, 1, h.X, h.Y + y * c, h.Z + y * n, 0, c, n);
        }
        if (o.Working && s.Distance < Hear && M.Floor((s.Phase + s.Seed) / M.Tau) != M.Floor((before + s.Seed) / M.Tau)) Beat(craft, 1 - s.Distance / Hear);
    }

    void Load(Craft craft, Matrix4 at)
    {
        var g = TownLife.MadeBy(craft);
        int n = g == Good.Wood ? 3 : g == Good.Food || g == Good.Tools ? 1 : 2;
        for (int k = 0; k < n; k++) Put(_loads[(int)g], at, g is Good.Food or Good.Metal ? 1.15 : 0.85, g == Good.Wood ? 0 : (k - (n - 1) / 2.0) * 0.045, 0.1 + (g == Good.Wood ? k * 0.032 : 0), -0.055, g == Good.Cloth ? M.PI / 2 : 0, 1, 0);
    }

    static void Beat(Craft c, double near)
    {
        near *= near;
        if (c == Domain.Craft.Smith) GameSounds.Combat(SfxKind.Clang, gain: 0.3 * near, pitch: 1.35);
        else if (c is Domain.Craft.Miner or Domain.Craft.Mason) GameSounds.Combat(SfxKind.HitHard, gain: 0.25 * near, pitch: c == Domain.Craft.Miner ? 1.0 : 1.5);
        else if (c == Domain.Craft.Logger) GameSounds.Combat(SfxKind.Thump, gain: 0.5 * near, pitch: 1.5);
        else if (c == Domain.Craft.Weaver) GameSounds.Combat(SfxKind.Cloth, gain: 0.2 * near, pitch: 1.3);
        else if (c == Domain.Craft.Farmer) GameSounds.Combat(SfxKind.Brush, gain: 0.3 * near, pitch: 0.8);
    }

    // ── Lo que se ve ───────────────────────────────────────────────────
    async void Make()
    {
        _making = true;
        try
        {
            var m = await WorkerPool.Heavy.Run(static (int _) => TownMeshes.Build(), 0);
            var mat = new PhysicallyBasedMaterial { RoughnessFactor = 0.9, MetallicFactor = 0.0, VertexColorWeight = 1.0, EmissiveFactor = Vector4.Create(0.04, 0.035, 0.03, 1.0) };
            Props Of(string name, MeshArrays a, Material x, bool shadow = true)
            {
                var p = new Props { Mesh = new InstancedMesh(MeshGeometry.FromArrays(positions: a.Positions, normals: a.Normals, colors: a.Colors, indices: D.Wide(a.Indices), retainCpuData: false), x) };
                var node = new Node(name: name) { ShadowCastingMode = shadow ? ShadowCastingMode.On : ShadowCastingMode.Off };
                node.AddComponent(new InstancedMeshComponent(p.Mesh));
                _root.Add(node);
                return p;
            }
            _embers = Of("pueblo-brasa", m.Embers, new UnlitMaterial(), false);
            _spots = System.Array.ConvertAll(m.Spots, a => Of("pueblo-puesto", a, mat));
            _units = System.Array.ConvertAll(m.Units, a => Of("pueblo-guardado", a, mat));
            _loads = System.Array.ConvertAll(m.Units, a => Of("pueblo-carga", a, mat, false));
            _tools = System.Array.ConvertAll(m.Tools, a => Of("pueblo-herramienta", a, mat, false));
            _store = Of("pueblo-almacen", m.Store, mat);
        }
        catch (System.Exception e) { System.Console.WriteLine($"pueblo: {e}"); }
    }

    /// <summary>Después de mover a la gente.</summary>
    public void After(double dt)
    {
        if (_store is null || _for is null) return;
        _store.Used = _embers.Used = 0;
        foreach (var p in _spots) p.Used = 0;
        foreach (var p in _units) p.Used = 0;
        var me = Game.CameraPosition;
        foreach (var t in _towns.Values)
        {
            if (t.Yard is null) continue;
            bool near = (t.V.Direction * (_for.Radius + t.V.Ground)).DistanceTo(me) - t.V.Radius < See;
            Ease(ref t.Shown, near ? 1 : 0, dt, 1.2);
            if (t.Shown <= 0) { if (!near && t.Solid) Unsolid(t); continue; }
            if (!t.Solid) Solid(t);
            var crafts = t.Life.Dawn(Day).Crafts;
            if (t.Yard.Store is { } st)
            {
                At(t.V, st);
                var at = _spot;
                Put(_store, at, Smooth(t.Shown), 0, 0, 0, 0, 1, 0);
                for (int g = 0; g < TownState.Goods; g++)
                {
                    var pile = TownMeshes.Piles[g];
                    int count = Count(t.Life.Level((Good)g, Day), pile.Length);
                    for (int n = 0; n < pile.Length; n++)
                    {
                        Ease(ref t.Units[g][n], n < count ? 1 : 0, dt, 0.35 + 0.05 * n);
                        double k = Smooth(t.Units[g][n] * t.Shown);
                        if (k > 0) Put(_units[g], at, k, pile[n].X, pile[n].Y, pile[n].Z, pile[n].Turn, 1, 0);
                    }
                }
            }
            for (int c = 0; c < 7; c++)
            {
                bool used = System.Array.IndexOf(crafts, (Craft)c) >= 0;
                if ((Craft)c == Domain.Craft.Farmer && used) foreach (var b in t.V.Buildings) if (b.Kind == BuildingKind.Garden) { used = false; break; }
                Ease(ref t.Spots[c], used ? 1 : 0, dt, 1.5);
                double k = Smooth(t.Spots[c] * t.Shown);
                if (k <= 0 || t.Yard.Spots[c] is not { } s) continue;
                At(t.V, s);
                Put(_spots[c], _spot, k, 0, 0, 0, 0, 1, 0);
                if ((Craft)c != Domain.Craft.Smith) continue;
                // La fragua arde de día si hay con qué.
                double h = Villages.Hour;
                Ease(ref t.Lit, used && h is > 6.3 and < 18 && t.Life.CanWork(Domain.Craft.Smith, Day) ? 1 : 0, dt, 2.5);
                if (t.Lit > 0) Put(_embers, _spot, k * Smooth(t.Lit), 0, 0, 0, 0, 1, 0);
            }
        }
        Rest(_store); Rest(_embers);
        foreach (var all in (Props[][])[_spots, _units, _tools, _loads]) foreach (var p in all) Rest(p);
    }

    /// <summary>Cuántas cosas se ven de [max] con ese nivel (lleno: casi todas).</summary>
    public static int Count(double level, int max) => level < 0.03 ? 0 : (int)M.Clamp(M.Ceiling(level / 1.4 * max), 1, max);

    static double Smooth(double x) => x * x * (3 - 2 * x);
    static void Ease(ref double x, double to, double dt, double secs) => x = to > x ? M.Min(to, x + dt / secs) : M.Max(to, x - dt / secs);

    readonly Matrix4 _spot = new(default(Matrix4.CtorZero));
    /// <summary>Deja en [_spot] el marco de un lugar: derecha, arriba y frente a la escala del pueblo.</summary>
    void At(Village v, TownSpot s)
    {
        var (e1, e2) = v.Basis;
        var up = v.At(s.U, s.V, _for.Radius);
        var f = e1 * M.Cos(s.Yaw) + e2 * M.Sin(s.Yaw);
        f = (f - up * f.Dot(up)).Normalized();
        var r = up.Cross(f);
        var p = up * (_for.Radius + s.H);
        var q = _spot.Storage;
        double k = v.Scale;
        (q[0], q[1], q[2], q[3]) = ((float)(r.X * k), (float)(r.Y * k), (float)(r.Z * k), 0);
        (q[4], q[5], q[6], q[7]) = ((float)(up.X * k), (float)(up.Y * k), (float)(up.Z * k), 0);
        (q[8], q[9], q[10], q[11]) = ((float)(f.X * k), (float)(f.Y * k), (float)(f.Z * k), 0);
        (q[12], q[13], q[14], q[15]) = ((float)p.X, (float)p.Y, (float)p.Z, 1);
    }

    /// <summary>Pone una copia en el marco [at]: corrida, girada sobre su alto y echada adelante (coseno y seno), a escala [size].</summary>
    void Put(Props p, Matrix4 at, double size, double x, double y, double z, double turn, double tiltC, double tiltS)
    {
        float[] a = at.Storage, o = _m.Storage;
        double c = M.Cos(turn) * size, s = M.Sin(turn) * size;
        // Columnas locales: x girada; y echada; z girada y echada.
        System.Span<double> l = [c, 0, -s, 0, tiltC * size, tiltS * size, s, -tiltS * size, c * tiltC];
        for (int q = 0; q < 3; q++)
            for (int r = 0; r < 3; r++) o[q * 4 + r] = (float)(a[r] * l[q * 3] + a[4 + r] * l[q * 3 + 1] + a[8 + r] * l[q * 3 + 2]);
        for (int r = 0; r < 3; r++) o[12 + r] = (float)(a[12 + r] + a[r] * x + a[4 + r] * y + a[8 + r] * z);
        o[3] = o[7] = o[11] = 0; o[15] = 1;
        if (p.Used < p.Mesh.InstanceCount) p.Mesh.SetInstanceTransform(p.Used, _m); else p.Mesh.AddInstance(_m);
        p.Used++;
    }

    void Rest(Props p) { for (long n = p.Used; n < p.Mesh.InstanceCount; n++) p.Mesh.SetInstanceTransform(n, _none); }

    void Solid(Town t)
    {
        t.Solid = true;
        var o = new DartList<double>();
        void Add(TownSpot s, double x, double r, double h)
        {
            At(t.V, s);
            var q = _spot.Storage;
            double k = t.V.Scale;
            var up = Vector3.Create(q[4], q[5], q[6]) * (1 / k);
            new Obstacle(Vector3.Create(q[12] + q[0] * x, q[13] + q[1] * x, q[14] + q[2] * x) + up * (h * k), up, r * k, halfLength: h * k).WriteTo(o);
        }
        if (t.Yard.Store is { } st) for (int n = -1; n <= 1; n++) Add(st, n * 0.21, 0.2, 0.2);
        for (int c = 1; c < 7; c++) if (t.Yard.Spots[c] is { } s && System.Array.IndexOf(t.Life.Dawn(Day).Crafts, (Craft)c) >= 0) Add(s, 0, 0.19, 0.09);
        Game.FlightWorld.Obstacles.Put(("pueblo-vivo", t.V.Id), DartTyped.Float32ListFromList(o));
    }

    void Unsolid(Town t) { t.Solid = false; Game.FlightWorld.Obstacles.Remove(("pueblo-vivo", t.V.Id)); }

    void Lights(LocalLightPicker lights)
    {
        foreach (var t in _towns.Values)
        {
            if (t.Lit <= 0.02 || t.Yard?.Spots[(int)Domain.Craft.Smith] is not { } s) continue;
            At(t.V, s);
            var p = _spot.Transformed3(TownMeshes.Fire + Vector3.Create(0.0, 0.05, 0.06));
            if (p.DistanceTo(Game.CameraPosition) > 45) continue;
            var o = lights.Ask(("fragua", t.V.Id));
            o.Position.SetFrom(p);
            o.Range = 6.0;
            o.Color.SetValues(1.0, 0.5, 0.18);
            o.Intensity = t.Lit * (3.2 + 0.5 * M.Sin(_clock * 7.3) * M.Sin(_clock * 4.1));
        }
    }

    // ── Hablar, cambiar y dar ──────────────────────────────────────────
    (Town T, int Worker)? Who(Village v, Villager p) => Of(v) is { } t && t.Who.TryGetValue(p.Id, out var w) ? (t, w.Worker) : null;

    /// <summary>«Forja», «Teje»…; null si no tiene oficio de vecino.</summary>
    public string Trade(Village v, Villager p) => Who(v, p) is (var t, >= 0 and var w) ? char.ToUpper(TownNeeds.Label(Craft(t, w))[0]) + TownNeeds.Label(Craft(t, w))[1..] : null;

    /// <summary>Lo que se cuenta hoy, dicho por [p].</summary>
    public List<string> Talk(Village v, Villager p)
    {
        if (Who(v, p) is not var (t, w)) return [];
        return TownNeeds.Talk(t.Life, Day, w, n => { foreach (var q in v.People) if (t.Who[q.Id].Worker == n) return q.Name; return "Alguien"; });
    }

    /// <summary>Lo que le falta a [p], si pide algo.</summary>
    public TownNeed Need(Village v, Villager p) => Who(v, p) is (var t, >= 0 and var w) ? TownNeeds.Of(t.Life, Day).Find(n => n.Worker == w) : null;
    public string Ask(Village v, Villager p, TownNeed n) => TownNeeds.Ask(n, Of(v).Life.Dawn(Day), p.Temper);

    public (TradeOffer Offer, string Note) Price(Village v, TradeOffer o) => TownNeeds.Price(o, Of(v)?.Life, Day);

    /// <summary>Lo cambiado entra y sale del almacén.</summary>
    public void Traded(Village v, TradeOffer o)
    {
        if (Of(v) is not { } t) return;
        long Cents(Good g, long n) => (long)M.Round(t.Life.Full(g) * 3 * n);
        if (TownNeeds.GoodOf(o.Give) is { } a) Write(v, a, Cents(a, o.GiveCount), mine: false);
        if (TownNeeds.GoodOf(o.Get) is { } b) Write(v, b, -Cents(b, o.GetCount), mine: false);
    }

    static string Small(string item) => DartString.ToLowerCase(Items.Of(item).Name);
    public static string Wants(TownNeed n) => $"Dar {n.Count} de {Small(n.Item)} (te da {Small(n.Reward)} ×{n.RewardCount})";

    /// <summary>Entrega lo que falta; devuelve qué le dicen. [done]: si se entregó.</summary>
    public string Deliver(Village v, TownNeed n, out bool done)
    {
        done = false;
        var inv = Villages.Inventory();
        long have = inv.Count(n.Item);
        if (have < n.Count) return $"Te faltan {n.Count - have} de {Small(n.Item)}.";
        inv.Remove(n.Item, n.Count);
        Write(v, n.What, n.Cents, mine: true);
        foreach (var p in v.People) if (Of(v) is { } t && t.Who[p.Id].Worker == n.Worker) Villages._progress.AddFriend(p.Id, 12);
        Villages._changed();
        GameSounds.Combat(SfxKind.Thump, gain: 0.6, pitch: 1.1);
        Camp.Give("Gracias de todo el pueblo", v.Name, new DartMap<string, long> { { n.Reward, n.RewardCount } });
        done = true;
        return n.What switch
        {
            Good.Food => "¡Hoy se cena! Gracias.", Good.Wood => "Con esto arreglamos los techos.", Good.Stone => "Justo lo que hacía falta.",
            Good.Metal => "¡Ahora sí! Mira cómo prende la fragua.", Good.Cloth => "Esta noche nadie pasa frío.", _ => "Con esto volvemos a trabajar en serio.",
        };
    }

    public IEnumerable<InteractOffer> InteractOffers()
    {
        if (_for is null) yield break;
        var me = Game.LocalState.Active.Position;
        foreach (var t in _towns.Values)
        {
            if (t.Shown < 0.9 || t.Yard?.Store is not { } s) continue;
            At(t.V, s);
            var p = _spot.Transformed3(Vector3.Create(0.0, 0.16, 0.05));
            if (p.DistanceTo(me) > InteractPicker.MaxRange + 1) continue;
            var needs = TownNeeds.Of(t.Life, Day);
            var inv = Villages.Inventory();
            var can = needs.Find(n => inv.Count(n.Item) >= n.Count);
            string lack = needs.Count == 0 ? "no falta nada" : $"falta{(needs[0].What == Good.Tools ? "n" : "")} {TownNeeds.Name(needs[0].What)}";
            yield return new InteractOffer(key: ("almacen", t.V.Id), point: p, radius: 0.34 * t.V.Scale, reach: 1.1, label: can is null ? "E  Mirar el almacén" : $"E  Dejar {Small(can.Item)} ×{can.Count}", name: $"Almacén: {lack}", act: () =>
            {
                string said = can is not null ? Deliver(t.V, can, out _) : needs.Count == 0 ? "Hoy no falta nada." : string.Join(" ", needs.ConvertAll(n => $"{char.ToUpper(lack[0])}{(n.What == Good.Tools ? "altan" : "alta")} {TownNeeds.Name(n.What)}: {Small(n.Item)} ×{n.Count}."));
                Villages.Say(said, $"Almacén de {t.V.Name}", 5);
                return true;
            });
        }
    }

    // ── La libreta ─────────────────────────────────────────────────────
    void Write(Village v, Good g, long cents, bool mine)
    {
        var n = new TownNote(v.Id, Day, g, cents, _rng.NextInt64(1L << 50), mine);
        Take(n);
        _ledger.Save(_for.Seed, _notes);
        Coop.Session?.SendGame(new DartMap<string, object> { { "k", "pueb" }, { "n", DartList<object>.Of([TownLedger.Pack(n)]) } });
    }

    /// <summary>Alguien se llevó comida de la huerta: esa noche hay menos en el almacén.</summary>
    public void Ate(Village v, double amount) { if (v is not null && Of(v) is not null) Write(v, Good.Food, -(long)(amount * 100), mine: false); }

    bool Take(TownNote n)
    {
        if (_notes.Exists(o => o.Nonce == n.Nonce && o.Town == n.Town)) return false;
        _notes.Add(n);
        _towns.GetValueOrDefault(n.Town)?.Life.Note(n);
        return true;
    }

    void Session()
    {
        var s = Coop.Session;
        if (ReferenceEquals(s, _session)) return;
        _session = s;
        // Quien llega pide la libreta del anfitrión.
        if (s is { IsHost: false }) s.SendGame(new DartMap<string, object> { { "k", "pueb" }, { "hola", 1L } });
    }

    bool OnGame(DartMap<string, object> d)
    {
        if (!D.Eq(d["k"], "pueb")) return false;
        if (_for is null) return true;
        if (d["hola"] is not null)
        {
            if (Coop.Session is not { IsHost: true } s) return true;
            // En tandas, para que ningún mensaje sea enorme.
            for (int i = 0; i < _notes.Count; i += 100)
                s.SendGame(new DartMap<string, object> { { "k", "pueb" }, { "n", DartList<object>.Of([.. _notes.GetRange(i, M.Min(100, _notes.Count - i)).ConvertAll(x => (object)TownLedger.Pack(x))]) } });
            return true;
        }
        if (!D.IsList(d["n"])) return true;
        bool any = false;
        foreach (var x in D.AsList<object>(d["n"])) if (TownLedger.Read(x, false) is { } n) any |= Take(n);
        if (any) _ledger.Save(_for.Seed, _notes);
        return true;
    }

    public void Dispose()
    {
        foreach (var t in _towns.Values) Unsolid(t);
        if (_added) Game.Scene.Remove(_root);
        if (Live == this) Live = null;
    }

    // ── Para las fotos y las pruebas ───────────────────────────────────
    public IEnumerable<Town> Near_ => _towns.Values;
    public void DebugNote(Village v, Good g, double amount) => Write(v, g, (long)(amount * 100), mine: false);
    public Vector3 PointOf(Village v, TownSpot s, double x, double y, double z) { At(v, s); return _spot.Transformed3(Vector3.Create(x, y, z)); }
}
