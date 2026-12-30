// Traducido de features/villages/presentation/arena_controller.dart.
#nullable disable
namespace Worldloom.Features.Villages.Presentation;
using Inventory = global::Worldloom.Features.Inventory.Domain.Inventory;


/// <summary>
/// Las arenas de duelos junto a las aldeas (`carreras_tierra_agua.md`
/// §6): el círculo de piedras, la E en el borde para retar al guardián
/// (un duelo de zona del combate) y el premio, una vez por día. Se
/// engancha al cuadro y a los nombres de [VillageController].
/// </summary>
public partial class ArenaController
{
    /// <summary>Se ve a ≤ esto (u), como la aldea.</summary>
    public const double SeeRange = 1500.0;
    /// <summary>La E vale en el borde: a ± esto del círculo (u).</summary>
    public const double Edge = 4.0;
    public static readonly PhysicallyBasedMaterial _mat = D.Also(new PhysicallyBasedMaterial(), o1_ =>
    {
        o1_.BaseColorFactor = Vector4.Create(1.0, 1.0, 1.0, 1.0);
        o1_.VertexColorWeight = 1.0;
        o1_.EmissiveFactor = Vector4.Create(0.04, 0.035, 0.03, 1.0);
        o1_.RoughnessFactor = 0.9;
    });
    public const double _fadeTime = 0.8;
    public readonly WorldGame Game;
    public readonly VillageController Villages;
    public readonly System.Action<string> Say;
    public long? _seed;
    public bool _loading = false;
    public DartList<Arena> _arenas = new DartList<Arena>();
    public readonly DartMap<long, Node> _nodes = new DartMap<long, Node>();
    public readonly DartMap<Node, (bool Grow, double Start)> _fades = new DartMap<Node, (bool Grow, double Start)>();
    public double _clock = 0.0;
    public double _scanAt = 0.0;
    public Arena _near;
    public readonly DartRandom _random = new DartRandom();

    public ArenaController(WorldGame game, VillageController villages, System.Action<string> say)
    {
        this.Game = game;
        this.Villages = villages;
        this.Say = say;
        System.Action<double> frame = Game.OnVillageFrame;
        Game.OnVillageFrame = (double dt) =>
        {
            if (frame is { } t2_) t2_(dt);
            _frame(dt);
        };
        System.Func<DartList<(Vector3 At, double Far, string Name)>> tags = Game.VillageTags;
        Game.VillageTags = () => D.Build(new DartList<(Vector3 At, double Far, string Name)>(), l3_ =>
        {
            if ((tags is { } t4_ ? t4_() : default(DartList<(Vector3 At, double Far, string Name)>)) is { } s5_) l3_.AddAll(s5_);
            l3_.AddAll(_tags());
        });
    }

    public Vector3 _me
    {
        get => Game.LocalState.Active.Position;
    }

    public void _frame(double dt)
    {
        // En pausa con las carreras (dueño 2026-12-11).
        if (Paused.Races)
        {
            return;
        }
        var config = Game.Config;
        var world = Villages.World;
        if ((config is null) || (world is null))
        {
            return;
        }
        if ((config.Seed != _seed) && (!_loading))
        {
            _load();
        }
        _clock += dt;
        _stepFades();
        if (_clock < _scanAt)
        {
            return;
        }
        _scanAt = _clock + 0.5;
        _scan(config.Radius);
    }

    public async Task _load()
    {
        var config = Game.Config;
        var world = Villages.World;
        _loading = true;
        foreach (var n in _nodes.Values)
        {
            Game.Scene.Remove(n);
        }
        _nodes.Clear();
        _fades.Clear();
        _seed = config.Seed;
        _arenas = new DartList<Arena>();
        try
        {
            var arenas = await DartIsolate.Run(() => Arenas.Plan(world, new TerrainSampler(config)));
            if (_seed == config.Seed)
            {
                _arenas = arenas;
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

    public void _scan(double radius)
    {
        var me = _me;
        var up = me.Normalized();
        var seen = new DartSet<long>();
        Arena near = default;
        foreach (var a in _arenas)
        {
            double d = System.Math.Acos(D.Clamp((double)up.Dot(a.Direction), -1.0, 1.0)) * radius;
            if (d > SeeRange)
            {
                continue;
            }
            seen.Add(a.VillageId);
            _nodes[a.VillageId] ??= _addNode(a, radius);
            if (System.Math.Abs((d - Arena.Radius)) < Edge)
            {
                near = a;
            }
        }
        foreach (long id in _nodes.Keys.ToList())
        {
            if (!seen.Contains(id))
            {
                _fades[_nodes.Remove(id)] = (Grow: false, Start: _clock);
            }
        }
        _near = near;
    }

    public Node _addNode(Arena a, double radius)
    {
        long c = Culture.Of(a.Culture).Roof;
        var banner = Vector3.Create((double)((D.Shr(c, 16)) & 0xff) / 255, (double)((D.Shr(c, 8)) & 0xff) / 255, (double)(c & 0xff) / 255);
        var m = GateMeshes.Arena(radius: Arena.Radius, banner: banner, seed: a.VillageId);
        var up = a.Direction.Normalized();
        Vector3 helper = (System.Math.Abs(up.Y) < 0.9) ? Vector3.Create(0.0, 1.0, 0.0) : Vector3.Create(1.0, 0.0, 0.0);
        var x = up.Cross(helper);
        x.Normalize();
        var z = x.Cross(up);
        z.Normalize();
        var node = new Node(name: $"arena-{a.VillageId}", mesh: new Mesh(MeshGeometry.FromMeshData(MeshData.Build(positions: m.Positions, normals: m.Normals, colors: m.Colors, texCoords: m.Uvs, indices: D.Wide(m.Indices))), _mat));
        node.Position = up * (radius + a.Ground);
        node.Rotation = Quaternion.FromRotation(Matrix3.Columns(x, up, z));
        node.ShadowCastingMode = ShadowCastingMode.Off;
        node.Layers = RenderLayers.Clouds;
        node.Scale = Vector3.All(0.001);
        Game.Scene.Add(node);
        _fades[node] = (Grow: true, Start: _clock);
        return node;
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

    /// <summary>En el borde de una arena y sin otra pelea: la E es suya.</summary>
    public bool WantsE
    {
        get => (_near is not null) && (!Villages.Duels.Busy);
    }

    /// <summary>E en el borde: «Retar al guardián» (§6).</summary>
    public void Interact()
    {
        var a = _near;
        var config = Game.Config;
        if ((a is null) || (config is null))
        {
            return;
        }
        var why = Arenas.Blocked(a, Villages.Progress, Villages.Day);
        if (why is not null)
        {
            Say(why);
            return;
        }
        var name = (CreatureFamilyLib.SpeciesByNumber(a.Guardian.Species) is { } t6_ ? t6_.Name : default(string)) ?? "El guardián";
        Villages.Duels.RequestDuel(Arenas.Request(a, config.Radius), (DuelOutcome @out) =>
        {
            if (!@out.Won)
            {
                Say($"{name} sigue invicto. Vuelve cuando quieras");
                return;
            }
            var prize = Arenas.Win(a, Villages.Progress, Villages.Day, _random.NextDouble());
            Villages.MarkChanged();
            var inv = Villages.Inventory();
            prize.ForEach((a0, a1) => inv.Add(a0, a1));
            Say(($"Venciste a {name}: escama ×{D.S(prize.Get("escama"))}, " + $"cristal ×{D.S(prize.Get("cristal"))}"));
        });
    }

    public DartList<(Vector3 At, double Far, string Name)> _tags()
    {
        var config = Game.Config;
        if ((config is null) || Paused.Races)
        {
            return new DartList<(Vector3 At, double Far, string Name)>();
        }
        var me = _me;
        DartList<(Vector3 At, double Far, string Name)> @out = new DartList<(Vector3 At, double Far, string Name)>();
        foreach (var a in _arenas)
        {
            if (!_nodes.ContainsKey(a.VillageId))
            {
                continue;
            }
            var at = a.Direction.Normalized() * (config.Radius + a.Ground);
            double d = at.DistanceTo(me);
            if (d > 80L)
            {
                continue;
            }
            var s = CreatureFamilyLib.SpeciesByNumber(a.Guardian.Species);
            bool close = System.Math.Abs((d - Arena.Radius)) < Edge;
            @out.Add((At: at + (at.Normalized() * 6.0), Far: 0.0, Name: close ? $"E  Retar al guardián · {((s is { } t7_ ? t7_.Name : default(string)) ?? "?")} nv {a.Guardian.Level}" : $"Arena · {((s is { } t8_ ? t8_.Name : default(string)) ?? "guardián")} nv {a.Guardian.Level}"));
        }
        return @out;
    }

    public void Dispose()
    {
        foreach (var n in _nodes.Values)
        {
            Game.Scene.Remove(n);
        }
        _nodes.Clear();
    }
}
