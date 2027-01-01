#nullable disable
using System.Collections.Generic;
using Worldloom.Core.Workers;
using Worldloom.Features.Building.Domain;
using Worldloom.Features.Building.Presentation;
using Worldloom.Features.Digging.Data;
using Worldloom.Features.Digging.Domain;
using Worldloom.Features.Dungeons.Data;
using Worldloom.Features.Dungeons.Domain;
using Worldloom.Features.Mount.Data;
namespace Worldloom.Features.Dungeons.Presentation;

/// <summary>
/// La guarida y su bestia (`mazmorras_v2.md` §12): pone el rastro y la cámara al
/// acercarse, mueve a la bestia, y cambia el valle cuando se resuelve.
/// </summary>
public sealed class LairController
{
    public static LairController Live;
    /// <summary>Hasta dónde se buscan (u), desde dónde se ven y desde dónde vive la bestia.</summary>
    const double Seek = 1600, See = 330, Drop = 400, Wake = 55, Sleep = 75, Quiet = 160;
    public const double VillageReach = 1500, HeardFrom = 260;

    public sealed class Lair
    {
        public LairSite Site;
        public SpeciesDef Species;
        public CreatureGenome Genome;
        public bool Hurt, Solved;
        public Domain.LairSite S => Site;
        public string Key => $"guarida:{Site.Id}";
        // Lo que se ve.
        public LairLook Look;
        public bool Asked;
        public readonly List<Node> Nodes = [];
        public Node HoardNode, SpearNode;
        public PhysicallyBasedMaterial Prints;
        public double PrintsShown = 1, HoardShown = 1;
        public FolkRoads Road;
        // La bestia.
        public double WakeAt = -1, AngryAt = -99, CalmFrom, PantAt, HowlAt, Stir;
        public int Growls;
        public bool Freed, Fighting, Down;
        public double DownAt;
    }

    public readonly WorldGame Game;
    readonly CoopController Coop;
    readonly CampController Camp;
    public readonly VillageController Villages;
    readonly CreatureController Creatures;
    readonly CombatController Combat;
    public readonly DigController Dig;
    readonly DungeonStore _store = new(null, "guaridas.json");
    public readonly List<Lair> All = [];
    DartSet<long> _done = new();
    PlanetConfig _for;
    Vector3 _soughtAt;
    bool _seeking;
    double _clock, _slowAt;
    readonly System.Random _rng = new(11);
    readonly PhysicallyBasedMaterial _mat = new() { RoughnessFactor = 0.95, MetallicFactor = 0.0 };
    readonly UnlitMaterial _glow = new();

    const long Loot = 0, Gift = 1L << 40;
    static long Mark(long id, long what) => -id - 1 - what;

    public LairController(WorldGame game, CoopController coop, CampController camp, VillageController villages, CreatureController creatures, CombatController combat, DigController dig)
    {
        (Game, Coop, Camp, Villages, Creatures, Combat, Dig) = (game, coop, camp, villages, creatures, combat, dig);
        Live = this;
        var frame = Game.OnVillageFrame;
        Game.OnVillageFrame = dt => { frame?.Invoke(dt); Frame(dt); };
        var net = Coop.OnGame;
        Coop.OnGame = (from, d) => { if (!OnGame(from, d)) net?.Invoke(from, d); };
        Camp.LightHooks.Add(Lights);
        Creatures.Missing = p => All.Exists(l => !l.Solved && l.Site.Mouth.DistanceTo(p) < Quiet);
        Combat.DenOf = key => All.Find(l => l.Key == key) is { } l ? (l.Site.Floor, l.Site.Radius + 1.2, won => Ended(l, won)) : null;
        Villages.ExtraLines = Said;
        Villages.ExtraOptions.Add((v, p, _) => Options(v, p));
    }

    Vector3 Me => Game.LocalState.Active.Position;
    bool Host => Coop.Session is not { IsHost: false };

    // ── Encontrarlas ───────────────────────────────────────────────────
    void Frame(double dt)
    {
        var config = Game.Config;
        if (config is null || Villages.World is null) return;
        if (!ReferenceEquals(config, _for)) Reset(config);
        _clock += dt;
        if (!_seeking && (_soughtAt is null || _soughtAt.DistanceTo(Me) > Seek * 0.2)) Search(config);
        bool slow = _clock >= _slowAt;
        if (slow) _slowAt = _clock + 0.5;
        foreach (var l in All)
        {
            double d = l.Site.Mouth.DistanceTo(Me);
            if (slow)
            {
                if (d < See && l.Look is null && !l.Asked) Prepare(l);
                if (d > Drop && l.Nodes.Count > 0) Hide(l);
                if (!l.Solved && d < HeardFrom) Howl(l, d);
            }
            if (d > Drop) continue;
            Shown(l, dt);
            Beast(l, dt);
        }
    }

    void Reset(PlanetConfig config)
    {
        foreach (var l in All) Drop_(l);
        All.Clear();
        (_for, _soughtAt) = (config, null);
        _done = _store.Load(config.Seed);
    }

    async void Search(PlanetConfig config)
    {
        _seeking = true;
        var at = Me.Clone();
        List<LairSite> found = null;
        try { found = await WorkerPool.Heavy.Run(static ((PlanetConfig C, Vector3 P) q) => LairSite.Near(CaveV3SwitchLib.CaveFieldOf(q.C, DigBase.Shared(q.C)), q.P, Seek), (config, at)); }
        catch (System.Exception e) { System.Console.WriteLine($"guaridas: {e.Message}"); }
        _seeking = false;
        _soughtAt = at;
        if (found is null || !ReferenceEquals(config, _for)) return;
        for (int n = All.Count - 1; n >= 0; n--)
            if (!found.Exists(s => s.Id == All[n].Site.Id) && All[n].Site.Mouth.DistanceTo(Me) > Drop) { Drop_(All[n]); All.RemoveAt(n); }
        foreach (var s in found)
        {
            if (All.Exists(l => l.Site.Id == s.Id)) continue;
            var d = s.Mouth.Normalized();
            if (Game.StartPoint is { } start && start.Normalized().DistanceTo(d) * config.Radius < 250) continue;
            if (Villages.World.Villages.Any((Village v) => v.Direction.DistanceTo(d) * config.Radius < v.ClearRadius + 40)) continue;
            if (Pick(s, config.Seed) is not { } l) continue;
            l.Solved = l.Down = _done.Contains(s.Id);
            l.PrintsShown = l.Solved ? 0 : 1;
            l.HoardShown = _done.Contains(Mark(s.Id, Loot)) ? 0 : 1;
            All.Add(l);
        }
    }

    /// <summary>La bestia de una guarida: la misma en todas las PC.</summary>
    static Lair Pick(LairSite s, long seed)
    {
        var fits = new List<SpeciesDef>();
        foreach (var k in CreatureFamilyLib.CodexSpecies)
            if (k.Implemented && !k.Aquatic && k.Plan != BodyPlan.Bird && k.MaxSize is > 0.75 and < 1.75) fits.Add(k);
        if (fits.Count == 0) return null;
        var fierce = fits.FindAll(k => k.Temperament == Temperament.Territorial);
        if (fierce.Count >= 3) fits = fierce;
        fits.Sort((a, b) => a.MaxSize != b.MaxSize ? b.MaxSize.CompareTo(a.MaxSize) : a.Number.CompareTo(b.Number));
        var r = new DartRandom((s.Id * 7919) ^ seed);
        var kind = fits[(int)r.NextInt(System.Math.Min(5, fits.Count))];
        // De las grandes de su especie.
        CreatureGenome best = null;
        for (int n = 0; n < 6; n++)
        {
            var g = CreatureGenome.Create(kind, r.NextInt(1L << 30));
            if (best is null || g.Size > best.Size) best = g;
        }
        return new Lair { Site = s, Species = kind, Genome = best, Hurt = r.NextInt(3L) == 0 };
    }

    // ── Lo que se ve ───────────────────────────────────────────────────
    async void Prepare(Lair l)
    {
        l.Asked = true;
        var config = _for;
        var town = Village_(l)?.Direction;
        LairLook look = null;
        try { look = await WorkerPool.Heavy.Run(static ((PlanetConfig C, LairSite S, double Size, Vector3 To) q) => Looks(q.C, q.S, q.Size, q.To), (config, l.Site, l.Genome.Size, town is null ? null : town * config.Radius)); }
        catch (System.Exception e) { System.Console.WriteLine($"guarida: {e.Message}"); }
        l.Asked = false;
        if (look is null || !ReferenceEquals(config, _for) || !All.Contains(l)) return;
        l.Look = look;
        Node Put(string name, MeshArrays m, Vector3 at, Material mat, ShadowCastingMode shadow = null)
        {
            if (m.TriangleCount == 0) return null;
            var n = new Node(name: name, mesh: new Mesh(Geometry(m), mat)) { Position = at };
            if (shadow is not null) n.ShadowCastingMode = shadow;
            Game.Scene.Add(n);
            l.Nodes.Add(n);
            return n;
        }
        l.Prints = new PhysicallyBasedMaterial { RoughnessFactor = 1.0, MetallicFactor = 0.0, AlphaMode = AlphaMode.Blend, BaseColorFactor = Vector4.Create(1.0, 1.0, 1.0, 0.62 * l.PrintsShown) };
        Put("guarida-huellas", look.Tracks, look.Out, l.Prints, ShadowCastingMode.Off);
        Put("guarida-rastro", look.Trail, look.Out, _mat);
        Put("guarida-nido", look.Inside, look.In, _mat);
        Put("guarida-hongos", look.Glow, look.In, _glow, ShadowCastingMode.Off);
        l.HoardNode = Put("guarida-botin", look.Hoard, look.In, _mat);
        if (l.HoardNode is not null) l.HoardNode.Visible = l.HoardShown > 0;
        if (!l.Solved) l.Road = RoadOf(look);
    }

    static MeshGeometry Geometry(MeshArrays m) => MeshGeometry.FromArrays(positions: m.Positions, normals: m.Normals, colors: m.Colors, indices: D.Wide(m.Indices), retainCpuData: false);

    static LairLook Looks(PlanetConfig c, LairSite s, double size, Vector3 to)
    {
        var b = DigBase.Shared(c);
        var f = CaveV3SwitchLib.CaveFieldOf(c, b);
        double ground(Vector3 d) { var u = VoxelGrid.FaceUv(d); return b.RadiusAt(u.Face, u.U, u.V); }
        return LairMeshes.Build(s, size, to, ground, p => DigOps.DensityWith(ground(p.Normalized()), p.X, p.Y, p.Z, new DartList<DigOp>(), caves: f), d => { var u = VoxelGrid.FaceUv(d); return b.At(u.Face, u.U, u.V).Wet; });
    }

    /// <summary>La senda pisada, sin hierba.</summary>
    static FolkRoads RoadOf(LairLook look)
    {
        var p = look.Path;
        if (p.Length < 3) return null;
        var mid = p[p.Length / 2];
        var parts = new List<(Vector3, Vector3, Vector3)>();
        for (int n = 0; n + 1 < p.Length; n++)
        {
            var half = (p[n + 1] - p[n]) * 0.5;
            // Se cierra hacia la punta: de lejos viene de la nada.
            double wide = 0.62 * System.Math.Min(1, (p.Length - n) / 14.0 + 0.3);
            parts.Add((p[n] + half, half, p[n].Normalized().Cross(half).Normalized() * wide));
        }
        return new(new BaseFrame(mid, mid.Normalized()), parts);
    }

    /// <summary>La senda de la guarida más cercana a [at] (u), y a cuánto está.</summary>
    public FolkRoads RoadNear(Vector3 at, double within)
    {
        FolkRoads best = null;
        foreach (var l in All)
        {
            if (l.Road is null) continue;
            double d = l.Road.Frame.Center.DistanceTo(at);
            if (d < within) (best, within) = (l.Road, d);
        }
        return best;
    }

    void Shown(Lair l, double dt)
    {
        if (l.Look is null) return;
        if (l.Solved && l.PrintsShown > 0 && l.Prints is not null)
        {
            l.PrintsShown = System.Math.Max(0, l.PrintsShown - dt / 25);
            l.Prints.BaseColorFactor = Vector4.Create(1.0, 1.0, 1.0, 0.62 * l.PrintsShown);
            if (l.PrintsShown == 0) l.Road = null;
        }
        if (l.HoardNode is { Visible: true } && _done.Contains(Mark(l.Site.Id, Loot)))
        {
            // Lo que tomaste se junta hacia el suelo y se va.
            l.HoardShown = System.Math.Max(0, l.HoardShown - dt / 0.5);
            double k = l.HoardShown * l.HoardShown * (3 - 2 * l.HoardShown);
            var c = l.Site.Store - l.Look.In;
            l.HoardNode.Position = l.Look.In + c * (1 - k);
            l.HoardNode.Scale = Vector3.Create(System.Math.Max(k, 0.001), System.Math.Max(k, 0.001), System.Math.Max(k, 0.001));
            if (k <= 0) l.HoardNode.Visible = false;
        }
    }

    void Hide(Lair l)
    {
        foreach (var n in l.Nodes) Game.Scene.Remove(n);
        l.Nodes.Clear();
        (l.Look, l.HoardNode, l.Road) = (null, null, null);
    }

    void Drop_(Lair l)
    {
        Hide(l);
        NoSpear(l);
        if (Creatures.Present(l.Key)) Creatures.Dismiss(l.Key);
    }

    void Lights(LocalLightPicker lights)
    {
        foreach (var l in All)
        {
            if (l.Look is null || l.Site.Floor.DistanceTo(Game.CameraPosition) > 45) continue;
            for (int n = 0; n < l.Look.Lamps.Length; n++)
            {
                var o = lights.Ask(("hongo", l.Site.Id, n));
                o.Position.SetFrom(l.Look.Lamps[n]);
                o.Range = 7.0;
                o.Color.SetValues(0.3, 0.95, 0.8);
                o.Intensity = 1.5 + 0.12 * System.Math.Sin(_clock * 0.8 + n * 2);
            }
        }
    }

    // ── La bestia ──────────────────────────────────────────────────────
    double PanTo(Vector3 p)
    {
        var up = Game.CameraPosition.Normalized();
        var to = (p - Game.CameraPosition).Normalized();
        return System.Math.Clamp(0.5 + 0.45 * to.Dot(Game.CameraLook.Cross(up).Normalized()), 0, 1);
    }

    void Voice(Lair l, TitanSay say, double size)
    {
        GameSounds.Titan(new TitanNote(say, l.Site.Floor.DistanceTo(Me) * (say == TitanSay.Call ? 1.5 : 1), PanTo(l.Site.Nest), size, TitanVoices.VoiceOf(l.Species.Name), 0));
    }

    // De noche, su voz sale de la cueva cada tanto.
    void Howl(Lair l, double d)
    {
        double h = Game.Hour.Value;
        if (h is < 20 and >= 5 || d < 25 || _clock < l.HowlAt) return;
        bool first = l.HowlAt == 0;
        l.HowlAt = _clock + (first ? 4 + _rng.NextDouble() * 8 : 28 + _rng.NextDouble() * 30);
        if (!first) Voice(l, TitanSay.Call, 0.24);
    }

    /// <summary>Lo que camina cerca de ella y cuánto se oye (u): yo, o los otros si llevo la partida.</summary>
    (Vector3 At, double Noise, string Who) Nearest(Lair l)
    {
        var s = Game.LocalState;
        double speed = s.Active.Velocity.Length;
        double noise = speed < 0.3 ? 0.8 : Game.Crouch.Crouched && !s.Mounted ? 0.9 : speed < 3.5 ? 5 : 11;
        var best = (At: Me, Noise: noise, Who: (string)null);
        foreach (var e in Creatures.Others.Entries)
        {
            var p = (Vector3)(object)e.Value;
            if (p.DistanceTo(l.Site.Nest) - 5 < best.At.DistanceTo(l.Site.Nest) - best.Noise) best = (p, 5, $"{e.Key}");
        }
        return best;
    }

    void Beast(Lair l, double dt)
    {
        bool here = Creatures.Present(l.Key);
        var near = Nearest(l);
        double far = near.At.DistanceTo(l.Site.Nest);
        if (!Host) { Spear(l, here); Pant(l, here); return; }
        if (!here)
        {
            NoSpear(l);
            l.Fighting = false;
            if (l.Solved || far > Wake || !Ready(l)) return;
            Creatures.SpawnTemporary(l.Key, l.Genome, l.Site.Nest + l.Site.Up * (l.Genome.Size * 0.5));
            (l.WakeAt, l.Growls, l.Freed, l.CalmFrom) = (-1, 0, false, _clock);
            return;
        }
        if (far > Sleep || l.Solved && l.Down && far > 30 && !Seen(l))
        {
            Creatures.Dismiss(l.Key);
            return;
        }
        var b = Creatures.LiveOf(l.Key);
        if (b is null || b.Leaving) return;
        l.Fighting = Combat.InFight(l.Key);
        if (l.Fighting) { b.Hold = false; NoSpear(l); return; }
        // Curada, vuelve a ser dueña de sí: se deja domar.
        if (l.Freed) { b.Hold = false; return; }
        b.Hold = true;
        b.Walk = 0;
        b.Look = null;
        b.Body.FaceTarget = null;
        if (l.Down) { b.Pose = BodyGesture.Sleep; return; }
        double noise = near.Noise;
        bool heard = far < noise;
        if (l.Hurt) { Wounded(l, b, near.At, far, heard && noise > 6, near.Who); Spear(l, true); Pant(l, true); return; }
        // Brava: duerme; si te oye, se despierta, ruge y pelea.
        if (l.WakeAt < 0)
        {
            b.Pose = BodyGesture.Sleep;
            // Un ruido corto la mueve; seguir haciéndolo la despierta.
            l.Stir = heard ? l.Stir + dt * (noise > 6 ? 3 : 1.4) : System.Math.Max(0, l.Stir - dt * 0.5);
            if (_clock > l.PantAt && far < 30) { l.PantAt = _clock + 4.2; Voice(l, TitanSay.Breath, 0.35); }
            if (l.Stir < 1) return;
            l.WakeAt = _clock;
            l.Stir = 0;
            Voice(l, TitanSay.Call, 0.3);
            return;
        }
        b.Pose = BodyGesture.Stand;
        b.Look = near.At;
        b.Body.FaceTarget = near.At;
        double since = _clock - l.WakeAt;
        bool inside = near.At.DistanceTo(l.Site.Floor) < l.Site.Radius + 1;
        if (since > 1.1 && inside) { b.Hold = false; if (Combat.WakeDen(l.Key, near.Who)) return; b.Hold = true; }
        // Te fuiste: se vuelve a echar.
        if (since > 9 && !inside && !heard) l.WakeAt = -1;
    }

    void Wounded(Lair l, CreatureControllerLive b, Vector3 who, double far, bool rude, string guest)
    {
        bool angry = _clock - l.AngryAt < 2.5;
        b.Pose = angry ? BodyGesture.Stand : BodyGesture.Sit;
        b.Look = far < 14 ? who : null;
        if (!rude) { if (!angry && l.CalmFrom == 0) l.CalmFrom = _clock; return; }
        l.CalmFrom = 0;
        if (angry) return;
        l.AngryAt = _clock;
        l.Growls++;
        Voice(l, TitanSay.Call, 0.26);
        if (l.Growls > 2) { b.Hold = false; Combat.WakeDen(l.Key, guest); }
    }

    void Pant(Lair l, bool here)
    {
        if (!here || !l.Hurt || l.Solved || _clock < l.PantAt || l.Site.Nest.DistanceTo(Me) > 26) return;
        l.PantAt = _clock + 2.1;
        double d = l.Site.Nest.DistanceTo(Me);
        GameSounds.Play(new SfxEvent(SfxKind.Pant, gain: 0.8 / (1 + d * d / 60), pan: PanTo(l.Site.Nest), pitch: 0.55));
    }

    // La lanza, en el flanco: sigue al cuerpo echado.
    void Spear(Lair l, bool here)
    {
        if (!l.Hurt || l.Solved || !here || Creatures.LiveOf(l.Key) is not { } b) { NoSpear(l); return; }
        if (l.SpearNode is null) Game.Scene.Add(l.SpearNode = new Node(name: "guarida-lanza", mesh: new Mesh(Geometry(LairMeshes.Spear()), _mat)));
        var (at, up) = Wound(b);
        l.SpearNode.Position = at;
        l.SpearNode.Rotation = Quaternion.FromTwoVectors(Vector3.Create(0.0, 1.0, 0.0), up);
        l.SpearNode.Visible = b.Fade > 0.5;
    }

    static (Vector3 At, Vector3 Out) Wound(CreatureControllerLive b)
    {
        var sp = b.Body.Spine;
        long i = sp.Radii.Length / 2;
        var c = Vector3.Create(sp.Pos[i * 3], sp.Pos[i * 3 + 1], sp.Pos[i * 3 + 2]);
        var up = c.Normalized();
        var side = b.Body.Forward.Cross(up).Normalized();
        var o = (up * 0.8 + side * 0.6 - b.Body.Forward * 0.25).Normalized();
        return (c + o * (sp.Radii[i] * 0.85), o);
    }

    void NoSpear(Lair l)
    {
        if (l.SpearNode is null) return;
        Game.Scene.Remove(l.SpearNode);
        l.SpearNode = null;
    }

    /// <summary>
    /// El piso de la cámara ya está cargado, todo: con un costado sin cargar,
    /// una pata se apoyaba en el valle, 17 u arriba, y colgaba a la bestia del techo.
    /// </summary>
    bool Ready(Lair l)
    {
        var s = l.Site;
        var up = s.Up;
        var a = up.Cross(s.Door - s.Nest).Normalized();
        var b = up.Cross(a);
        for (int n = 0; n < 25; n++)
        {
            double r = n == 0 ? 0 : n <= 12 ? 1.1 : 2.6, t = n * System.Math.Tau / 12;
            var p = s.Nest + a * (r * System.Math.Cos(t)) + b * (r * System.Math.Sin(t)) + up * 0.5;
            if (System.Math.Abs(Creatures.FloorUnder(p).Length - s.Nest.Length) > 0.9) return false;
        }
        return true;
    }

    bool Seen(Lair l)
    {
        var to = (l.Site.Nest - Game.CameraPosition).Normalized();
        return l.Site.Nest.DistanceTo(Game.CameraPosition) < 45 && to.Dot(Game.CameraLook) > 0.3;
    }

    void Ended(Lair l, bool won)
    {
        l.Fighting = false;
        l.WakeAt = -1;
        l.Stir = 0;
        l.Growls = 0;
        if (!won) return;
        if (Creatures.LiveOf(l.Key) is { } b) b.CalmUntil = 0;
        (l.Down, l.DownAt) = (true, _clock);
        Solve(l);
    }

    // ── Resolverla ─────────────────────────────────────────────────────
    void Solve(Lair l, bool tell = true)
    {
        if (l.Solved) return;
        l.Solved = true;
        _done.Add(l.Site.Id);
        _store.Save(_for.Seed, _done);
        NoSpear(l);
        if (tell) Coop.Session?.SendGame(new DartMap<string, object> { { "k", "guar" }, { "id", l.Site.Id }, { "a", "fin" } });
    }

    bool Heal(Lair l)
    {
        if (l.Solved || Creatures.LiveOf(l.Key) is not { } b) return false;
        if (!Host) { Coop.Session?.SendGame(new DartMap<string, object> { { "k", "guar" }, { "id", l.Site.Id }, { "a", "cura" } }); Trusts(b); GameSounds.Combat(SfxKind.SpellHeal, gain: 0.7, pitch: 0.9); return true; }
        GameSounds.Combat(SfxKind.HitFlesh, gain: 0.5, pitch: 0.8);
        GameSounds.Combat(SfxKind.SpellHeal, gain: 0.7, pitch: 0.9);
        l.Freed = true;
        b.Hold = false;
        b.Body.Pleased = 2.5;
        Trusts(b);
        Solve(l);
        return true;
    }

    static void Trusts(CreatureControllerLive b) => b.Trust.Value = System.Math.Max(b.Trust.Value, 100);

    bool OnGame(long from, DartMap<string, object> d)
    {
        if (!D.Eq(d["k"], "guar")) return false;
        if (!D.IsNum(d["id"])) return true;
        long id = D.Whole(d["id"]);
        var l = All.Find(x => x.Site.Id == id);
        if (D.Eq(d["a"], "cura")) { if (Host && l is { Hurt: true }) Heal(l); }
        else if (D.Eq(d["a"], "fin"))
        {
            if (l is not null) Solve(l, tell: false);
            else if (_for is not null) { _done.Add(id); _store.Save(_for.Seed, _done); }
        }
        return true;
    }

    public IEnumerable<InteractOffer> InteractOffers()
    {
        foreach (var l in All)
        {
            if (l.Look is null || l.Site.Floor.DistanceTo(Me) > 20) continue;
            if (!_done.Contains(Mark(l.Site.Id, Loot)) && l.HoardNode is not null)
                yield return new InteractOffer(key: $"botin:{l.Site.Id}", point: l.Site.Store + l.Site.Up * 0.25, radius: 0.6, reach: 1.3, label: "E  Recoger", name: "Lo que se llevó la bestia", act: () => Take(l));
            if (l.Hurt && !l.Solved && l.SpearNode is { Visible: true } && _clock - l.AngryAt > 2.5 && Creatures.LiveOf(l.Key) is { } b)
            {
                var (at, o) = Wound(b);
                yield return new InteractOffer(key: $"lanza:{l.Site.Id}", point: at + o * 0.4, radius: 0.5, reach: 1.5, label: "E  Sacarle la lanza", name: $"{l.Species.Name} con una lanza clavada", act: () => Heal(l));
            }
        }
    }

    bool Take(Lair l)
    {
        if (!_done.Add(Mark(l.Site.Id, Loot))) return false;
        _store.Save(_for.Seed, _done);
        GameSounds.Combat(SfxKind.Cloth, gain: 0.8, pitch: 0.8);
        var r = new DartRandom((l.Site.Id * 104729) ^ _for.Seed);
        bool far = (Game.StartPoint?.DistanceTo(l.Site.Mouth) ?? 0) > 4000;
        var items = new DartMap<string, long> { { Items.Cuero, 3 + r.NextInt(4L) }, { Items.Carne, 2 + r.NextInt(3L) }, { Items.Cuerda, 2 + r.NextInt(3L) }, { far ? "lingote_hierro" : "lingote_cobre", 2 + r.NextInt(3L) } };
        if (r.NextInt(3L) == 0) items["cristal"] = 1 + r.NextInt(2L);
        Camp.Give("Lo que se llevó la bestia", null, items);
        return true;
    }

    // ── La gente ───────────────────────────────────────────────────────
    public Village Village_(Lair l)
    {
        Village best = null;
        double near = VillageReach;
        foreach (var v in Villages.World?.Villages ?? new DartList<Village>())
        {
            double d = v.Direction.DistanceTo(l.Site.Mouth.Normalized()) * _for.Radius;
            if (d < near) (best, near) = (v, d);
        }
        return best;
    }

    Lair Of(Village v, bool solved) => All.Find(l => l.Solved == solved && ReferenceEquals(Village_(l), v));

    public IEnumerable<string> Said(Village v)
    {
        if (Of(v, false) is { } l)
        {
            var where = VillagePlanner.Compass(v.Direction, l.Site.Mouth.Normalized());
            yield return $"Anoche algo rompió la cerca. Se fue {where}.";
            yield return l.Hurt ? $"De noche se oye un quejido {where}." : $"De noche se oye algo enorme {where}.";
            yield return "Ya no quedan animales por aquí cerca.";
        }
        else if (Of(v, true) is { } s)
        {
            yield return "¡Volvieron los animales!";
            yield return s.Hurt ? "Dicen que alguien le sacó una lanza a la bestia." : "Dicen que alguien venció a la bestia de la cueva.";
        }
    }

    public DartList<(string Label, System.Func<string> Run)> Options(Village v, Villager p)
    {
        var o = new DartList<(string, System.Func<string>)>();
        if (Of(v, false) is { } l)
        {
            o.Add(("¿Pasó algo por aquí?", () =>
            {
                double d = v.Direction.DistanceTo(l.Site.Mouth.Normalized()) * _for.Radius;
                var where = VillagePlanner.Compass(v.Direction, l.Site.Mouth.Normalized());
                return $"Una bestia se lleva los animales. Dejó huellas {where}, y se meten en una cueva{(d > 700 ? ". Queda lejos" : "")}.";
            }));
        }
        else if (Of(v, true) is { } s && !_done.Contains(Mark(s.Site.Id, Gift)))
        {
            o.Add(("La bestia ya no va a volver", () =>
            {
                if (!_done.Add(Mark(s.Site.Id, Gift))) return "Gracias otra vez.";
                _store.Save(_for.Seed, _done);
                var r = new DartRandom((s.Site.Id * 31337) ^ _for.Seed);
                Camp.Give("Regalo del pueblo", v.Name, new DartMap<string, long> { { "cristal", 2 + r.NextInt(2L) }, { Items.Cuerda, 3 }, { Items.Baya, 6 } });
                return "¡Fuiste tú! Toma, lo juntamos entre todos. Aquí no se nos olvida.";
            }));
        }
        return o;
    }

    public void Dispose()
    {
        foreach (var l in All) Drop_(l);
        All.Clear();
        if (ReferenceEquals(Live, this)) Live = null;
    }
}
