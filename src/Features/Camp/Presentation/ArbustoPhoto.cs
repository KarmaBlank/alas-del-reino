#nullable disable
namespace Worldloom.Features.Camp.Presentation;

using System.Linq;

/// <summary>
/// `--foto-arbusto &lt;carpeta&gt;`: le pega de verdad dos veces al arbusto más
/// cercano (`recursos.md` §5.7.2) y saca antes, el golpe y el corte.
/// </summary>
public class ArbustoPhoto
{
    public static string Dir;
    double _t;
    int _step;
    bool _tilted;
    ResourceNode _n;
    Vector3 _away;

    public static void Start()
    {
        var run = new ArbustoPhoto();
        DartTimer.Periodic(new DartDuration(milliseconds: 25L), (DartTimer t) => { if (!run.Tick(0.025)) t.Cancel(); });
    }

    bool Tick(double dt)
    {
        var camp = CampController.Live;
        if (camp is null || !camp.Game.LoadTimes.ContainsKey("shaders")) return true;
        _t += dt;
        var rider = camp.Game.LocalState.Rider;
        if (_n is null)
        {
            if (_t < 3) return true;
            _n = camp._trees.Values.Where(n => n.Kind == NodeKind.Bush && !n.IsDryBush && !camp._trees.Values.Any(o => o.Id != n.Id && o.Base.DistanceTo(n.Base) < 2.5)).OrderBy(n => n.Base.DistanceTo(rider.Position)).FirstOrDefault();
            _t = 0;
            return true;
        }
        if (_away is null)
        {
            _away = rider.Position - _n.Base;
            _away -= _n.Up * _away.Dot(_n.Up);
            _away.Normalize();
        }
        var away = _away;
        var d = _n.PickRadius + 1.1;
        rider.Position.SetFrom(_n.Base + away * d);
        rider.Speed = 0;
        rider.Forward = -away;
        rider.Mode = MotionMode.Grounded;
        var eye = _n.Base + away * d + _n.Up * 0.7;
        camp.Game.PhotoCam = (eye, _n.Base + _n.Up * 0.35);
        camp.Game.FollowOverride(eye, -away, 1.0);
        void Hit() => camp._hit(new Target(default(Target.CtorNode), _n, _n.Base + away * (_n.PickRadius * 0.6) + _n.Up * (_n.Height * 0.5), _n.PickRadius));
        void Shot(string name) { System.Console.WriteLine($"arbusto {name}: {_n.Species} alto {_n.Height:F2} radio {_n.PickRadius:F2} ojo a {rider.Position.DistanceTo(_n.Base):F2} {camp._world.PresenceOf(_n.Id, camp._age).Show}"); System.IO.File.WriteAllText($"{Dir}/estado.txt", name); _step++; _t = 0; }
        // El vaivén, congelado en su pico y de costado, para verlo en la foto.
        if (_step == 1 && _t < 1.9) camp._bushJolt = (_n.Base.Clone(), away.Cross(_n.Up).Normalized(), camp._age - 0.075, 0.2);
        switch (_step)
        {
            case 0: if (_t > 2) Shot("0_antes"); break;
            case 1: if (_t > 0.6 && !_tilted) { _tilted = true; System.IO.File.WriteAllText($"{Dir}/estado.txt", "0_inclinado"); } if (_t > 2.0) { Hit(); _step++; _t = 0; } break;
            case 2: if (_t > 0.05) Shot("1_golpe"); break;
            case 3: if (_t > 1.5) { Hit(); _step++; _t = 0; } break;
            case 4: if (_t > 0.1) Shot("2_corte"); break;
            case 5: if (_t > 1.0) Shot("3_despues"); break;
            case 6: if (_t > 1.5) { System.IO.File.WriteAllText($"{Dir}/estado.txt", "fin"); return false; } break;
        }
        return true;
    }
}
