#nullable disable
namespace Worldloom.Features.Camp.Presentation;

using System.Linq;

/// <summary>
/// `--prueba-romper &lt;carpeta&gt;` (`recursos.md` §5.25): rompe o recoge de verdad
/// lo más cercano de cada clase y mira que no quede ni en el mundo, ni a la vista,
/// ni como choque; recoge lo que soltó; se va lejos, vuelve y lo mira otra vez.
/// Cada línea de `romper.txt` empieza con BIEN o MAL.
/// </summary>
public class RomperProbe
{
    public static string Dir;
    static bool _going;
    const int Each = 2;
    readonly HashSet<long> _done = [];
    readonly List<ResourceNode> _broken = [];
    readonly Queue<NodeKind> _todo = new(Enumerable.Repeat(0, Each).SelectMany(_ => new[]
        { NodeKind.Rock, NodeKind.Bush, NodeKind.Pebble, NodeKind.Branch, NodeKind.Flint, NodeKind.Tree }));
    double _t;
    int _step, _hits, _logHits;
    ResourceNode _n;
    SceneryTreeSource _source;
    Vector3 _home, _stand;
    HashSet<long> _oldLogs = [], _oldDrops = [];
    readonly List<Vector3> _logsAt = [];

    public static void Start()
    {
        if (Dir is null || _going) return;
        _going = true;
        var run = new RomperProbe();
        DartTimer.Periodic(new DartDuration(milliseconds: 50L), (DartTimer t) => { if (!run.Tick(0.05)) t.Cancel(); });
    }

    bool Tick(double dt)
    {
        var camp = CampController.Live;
        if (camp is null || !camp.Game.LoadTimes.ContainsKey("shaders")) return true;
        _t += dt;
        var rider = camp.Game.LocalState.Rider;
        if (_stand is not null) { rider.Position.SetFrom(_stand); rider.Speed = 0; rider.Mode = MotionMode.Grounded; }
        switch (_step)
        {
            case 0:
                if (_t < 1) return true;
                _home ??= rider.Position.Clone();
                if (_todo.Count == 0) { _stand = Ground(camp, Away(_home, 700)); Go(7); break; }
                // Los parches se arman de a poco: se insiste cada vez más lejos.
                _n = Find(camp, _todo.Peek(), rider.Position, 40 + 40 * (_t - 1));
                if (_n is null && _t < 7) return true;
                if (_n is null) Log($"--- no hay {_todo.Peek().EnumName} cerca");
                _todo.Dequeue();
                if (_n is null) { _t = 0; return true; }
                _done.Add(_n.Id);
                var away = rider.Position - _n.Base;
                away -= _n.Up * away.Dot(_n.Up);
                if (away.Length < 1e-3) away = _n.Up.Cross(Vector3.Create(0.3, 0.8, 0.5));
                _stand = _n.Base + away.Normalized() * (0.7 + 0.8 * (_n.Kind == NodeKind.Rock ? _n.Scale : 0.3));
                Go(1);
                break;
            case 1:
                if (_t < 1.2) return true;
                _oldLogs = [.. camp._world.Logs.Keys]; _oldDrops = [.. camp._world.Drops.Keys];
                _hits = _logHits = 0; _logsAt.Clear();
                if (_n.Kind == NodeKind.Tree || _n.Kind == NodeKind.Rock) Say(Solid(camp, _n), $"choque antes {Name()}");
                if (Small(_n)) camp._interactTap(new Target(default(Target.CtorNode), _n, _n.Base, 0.1));
                Go(2);
                break;
            case 2:
                if (_t < 0.15) return true;
                if (_hits == 1 && _n.Kind == NodeKind.Rock && Shown(camp, _n)) Say(Solid(camp, _n), $"sigue chocando tras el primer golpe {Name()}");
                if (!Small(_n) && Shown(camp, _n) && _hits < 60) { _hits++; Hit(camp, _n); _t = 0; return true; }
                if (_t < 2.5) return true;
                Say(!Shown(camp, _n), $"se va {Name()} ({_hits} golpes)");
                if (_n.Kind == NodeKind.Tree) { Go(3); break; }
                Say(!Solid(camp, _n), $"sin choque {Name()}");
                Go(5);
                break;
            case 3:
                // El tocón y los troncos, hasta que no quede ninguno.
                if (_t < 0.2) return true;
                if (_logHits == 0 && camp._sims.Values.Any(s => !s.Asleep) && _t < 12) return true;
                _t = 0;
                var f = camp._world.Felled[_n.Id];
                var log = camp._world.Logs.Values.FirstOrDefault(l => !_oldLogs.Contains(l.Id));
                if (++_logHits > 150) { Say(false, $"no se acaba de cortar {Name()}"); Go(4); break; }
                if (f is not null && !f.StumpBroken) { StumpHit(camp); return true; }
                if (log is null) { Go(4); break; }
                var c = camp._sims[log.Id]?.Center ?? log.Center;
                if (_logsAt.Count == 0 || _logsAt[^1].DistanceTo(c) > 0.2) _logsAt.Add(c.Clone());
                camp._request(new DartMap<string, object> { { "k", "golpeTronco" }, { "l", log.Id }, { "a", 0.0 }, { "d", 1.0 } });
                break;
            case 4:
                if (_t < 2) return true;
                Say(!Solid(camp, _n), $"sin choque el tocón de {Name()}");
                foreach (var p in _logsAt) if (camp.Game.FlightWorld.MovablePush?.Invoke(p, 0.05) is not null) Say(false, $"choque de un tronco ya cortado de {Name()}");
                Go(5);
                break;
            case 5:
                // Lo que soltó: se recoge y no queda.
                if (_t < 1.5) return true;
                var ds = camp._world.Drops.Values.Where(d => !_oldDrops.Contains(d.Id)).ToList();
                _drops = ds.Select(d => d.Id).ToList();
                foreach (var d in ds) camp._pickDrop(d);
                Go(6);
                break;
            case 6:
                if (_t < 1.5) return true;
                int left = _drops.Count(d => camp._world.Drops.ContainsKey(d));
                if (_drops.Count > 0) Say(left == 0, $"recoger lo que soltó {Name()}: quedan {left} de {_drops.Count}");
                _broken.Add(_n);
                _stand = null;
                Go(0);
                break;
            case 7:
                if (_t < 6) return true;
                _back = 0;
                Go(8);
                break;
            case 8:
                // De vuelta: el parche se rehízo y nada tiene que haber vuelto.
                if (_back >= _broken.Count) { Log("fin"); System.IO.File.WriteAllText($"{Dir}/estado.txt", "fin"); System.Environment.Exit(0); return false; }
                _n = _broken[_back];
                _stand = _n.Base + _n.Up.Cross(Vector3.Create(0.3, 0.8, 0.5)).Normalized() * 2;
                if (_t < (_back == 0 ? 5 : 0.8)) return true;
                _back++;
                _t = 0;
                bool still = _n.Kind == NodeKind.Tree ? camp._world.TreeStanding(_n.Id, camp._age) : Shown(camp, _n);
                Say(!still && !Solid(camp, _n), $"al volver, sin rastro de {Name()}");
                break;
        }
        return true;
    }

    int _back;
    List<long> _drops = [];
    void Go(int s) { _step = s; _t = 0; }
    static bool Small(ResourceNode n) => n.Kind == NodeKind.Pebble || n.Kind == NodeKind.Branch || n.Kind == NodeKind.Flint || n.Kind == NodeKind.GlowPlant || n.Kind == NodeKind.TallGrass;
    string Name() => $"{_n.Kind.EnumName} {_n.Id}";
    static bool Shown(CampController c, ResourceNode n) => c._world.PresenceOf(n.Id, c._age).Show == NodeShow.Present;

    ResourceNode Find(CampController camp, NodeKind kind, Vector3 from, double reach)
    {
        _source ??= new SceneryTreeSource(camp.Game.FlightWorld.Sampler);
        bool Ok(ResourceNode n) => n.Kind == kind && !_done.Contains(n.Id) && Shown(camp, n) && !camp.Game.FlightWorld.IsWater(n.Base.Normalized());
        var near = camp._small.Values.Where(Ok).OrderBy(n => n.Base.DistanceTo(from)).FirstOrDefault();
        if (near is not null) return near;
        ResourceNode best = null;
        foreach (var n in _source.Near(from, reach)) if (Ok(n) && (best is null || n.Base.DistanceTo(from) < best.Base.DistanceTo(from))) best = n;
        return best;
    }

    /// <summary>Si algo empuja donde estaba [n], del suelo a media altura.</summary>
    static bool Solid(CampController camp, ResourceNode n)
    {
        double top = n.Kind == NodeKind.Rock ? n.Height * 0.6 : 0.6;
        for (double h = 0.08; h <= System.Math.Max(0.1, top); h += 0.1)
            if (camp.Game.FlightWorld.Obstacles.Push(n.Base + n.Up * h, 0.03) is not null) return true;
        return false;
    }

    static void Hit(CampController camp, ResourceNode n) => camp._request(new DartMap<string, object>
    {
        { "k", "golpe" }, { "n", n.Id }, { "node", WorldAuthorityLib.NodeJson(n) }, { "a", 0.0 }, { "d", 1.0 },
        { "p", WorldChangesLib.VecJson(n.Base + n.Up * 0.2) },
    });

    void StumpHit(CampController camp)
    {
        var f = camp._world.Felled[_n.Id];
        camp._request(new DartMap<string, object>
        {
            { "k", "golpe" }, { "n", _n.Id }, { "a", 0.0 }, { "d", 1.0 },
            { "node", WorldAuthorityLib.NodeJson(new ResourceNode(id: _n.Id, kind: NodeKind.Tree, @base: f.Base, up: f.Up, height: f.Height, trunkRadius: f.Radius, species: f.Pine ? 0L : 1L)) },
        });
    }

    static Vector3 Away(Vector3 p, double by) => (p + p.Normalized().Cross(Vector3.Create(0.2, 0.9, 0.4)).Normalized() * by).Normalized();
    static Vector3 Ground(CampController camp, Vector3 dir) => dir * (camp.Game.FlightWorld.SurfaceRadius(dir) + 0.1);
    static void Say(bool ok, string s) => Log((ok ? "BIEN " : "MAL ") + s);
    static void Log(string s) { System.Console.WriteLine($"romper: {s}"); System.IO.File.AppendAllText($"{Dir}/romper.txt", s + "\n"); }
}
