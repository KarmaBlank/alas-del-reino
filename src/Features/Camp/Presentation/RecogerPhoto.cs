#nullable disable
namespace Worldloom.Features.Camp.Presentation;

using System.Linq;

/// <summary>
/// `--foto-recoger &lt;carpeta&gt;`: recoge de verdad (la tecla E) los tres
/// guijarros más cercanos y saca cada uno antes y después. En `medidas.txt`
/// queda si sigue en la lista, en la malla y en el mundo.
/// </summary>
public class RecogerPhoto
{
    public static string Dir;
    static bool _going;
    readonly HashSet<long> _done = [];
    double _t;
    int _step, _count;
    ResourceNode _n;

    public static void Start()
    {
        if (Dir is null || _going) return;
        _going = true;
        var run = new RecogerPhoto();
        DartTimer.Periodic(new DartDuration(milliseconds: 50L), (DartTimer t) => { if (!run.Tick(0.05)) t.Cancel(); });
    }

    bool Tick(double dt)
    {
        var camp = CampController.Live;
        if (camp is null || !camp.Game.LoadTimes.ContainsKey("shaders")) return true;
        _t += dt;
        var rider = camp.Game.LocalState.Rider;
        switch (_step)
        {
            case 0:
                if (_t < 3) return true;
                if (_count >= 3) { Write("estado.txt", "fin"); return false; }
                _n = camp._small.Values.Where(n => n.Kind == NodeKind.Pebble && !_done.Contains(n.Id))
                    .OrderBy(n => n.Base.DistanceTo(rider.Position)).FirstOrDefault();
                if (_n is null) { Log("sin guijarros"); Write("estado.txt", "fin"); return false; }
                _done.Add(_n.Id);
                Next();
                break;
            case 1:
                Stand(camp);
                if (_t > 1.4) { Report(camp, "antes"); Write("estado.txt", $"antes_{_count}"); Next(); }
                break;
            case 2:
                Stand(camp);
                if (_t < 0.8) return true;
                camp._interactTap(new Target(default(Target.CtorNode), _n, _n.Base, 0.1));
                Next();
                break;
            case 3:
                Stand(camp);
                if (_t < 1.6) return true;
                Report(camp, "despues");
                Write("estado.txt", $"despues_{_count}");
                _count++;
                Next();
                _step = 0;
                _t = 2;
                break;
        }
        return true;
    }

    void Next() { _step++; _t = 0; }

    void Stand(CampController camp)
    {
        var rider = camp.Game.LocalState.Rider;
        var away = rider.Position - _n.Base;
        away -= _n.Up * away.Dot(_n.Up);
        if (away.Length < 1e-4) away = _n.Up.Cross(Vector3.Create(0.3, 0.8, 0.5));
        away.Normalize();
        rider.Position.SetFrom(_n.Base + away * 0.45);
        rider.Speed = 0;
        rider.Forward = -away;
        rider.Mode = MotionMode.Grounded;
        camp.Game.FollowOverride(_n.Base + away * 0.5 + _n.Up * 0.35, (-away * 0.5 - _n.Up * 0.35).Normalized(), 1.0);
    }

    void Report(CampController camp, string when)
    {
        var kind = camp._view._kindOf(_n);
        var l = camp._view._small[kind];
        Log($"{_count} {when}: {kind} mundo={camp._world.PresenceOf(_n.Id, camp._age).Show} lista={camp._small.ContainsKey(_n.Id)} capa={l.Has(_n.Id)} copias={l.Mesh.InstanceCount}/{l.Ids.Length} vuelos={camp._view._flights.Length}");
    }

    static void Log(string s) { System.Console.WriteLine($"recoger: {s}"); System.IO.File.AppendAllText($"{Dir}/medidas.txt", s + "\n"); }
    static void Write(string f, string s) => System.IO.File.WriteAllText($"{Dir}/{f}", s);
}
