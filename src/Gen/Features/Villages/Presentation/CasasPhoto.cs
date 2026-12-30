// Traducido de features/villages/presentation/casas_photo.dart.
#nullable disable
namespace Worldloom.Features.Villages.Presentation;
using Building = global::Worldloom.Features.Villages.Domain.Building;


/// <summary>
/// `--foto-casas &lt;carpeta&gt;` (`aldeas_y_liga.md` §14.11): con `--prueba`,
/// busca el asentamiento cercano con más casas en ladera, se para en su
/// plaza y saca 3 casas de frente y de lado (zócalo de piedra y
/// escalones). Cada vista se anuncia en `estado.txt`; los FPS y el
/// desnivel de cada casa van a `medidas.txt`.
/// </summary>
public partial class CasasPhoto
{
    /// <summary>Carpeta de las fotos (null: apagado). La pone `main.dart`.</summary>
    public static string Dir;
    public readonly WorldGame Game;
    public readonly VillageController Villages;
    public double _clock = 0.0;
    public double _at = 0.0;
    public long _step = 0;
    public bool _hooked = false;
    public Village _village;
    public DartList<Building> _houses = new DartList<Building>();
    public Vector3 _eye;
    public Vector3 _look;
    public readonly DartList<double> _ms = new DartList<double>();
    public readonly DartList<double> _fps = new DartList<double>();
    public string _said;

    public CasasPhoto(WorldGame game, VillageController villages)
    {
        this.Game = game;
        this.Villages = villages;
    }

    public void Frame(double dt)
    {
        _clock += dt;
        if (!_hooked)
        {
            _hooked = true;
            SchedulerBinding.Instance.AddTimingsCallback(_onTimings);
        }
        var eye = _eye;
        var look = _look;
        if ((eye is not null) && (look is not null))
        {
            Game.FollowOverride(eye, D.Also((look - eye), o1_ => { o1_.Normalize(); }), 1.0);
        }
        if (_step >= 99)
        {
            return;
        }
        double t = _clock - _at;
        switch (_step)
        {
            case 0:
                var rider = Game.LocalState.Rider;
                if (_clock < 18L || Game.LocalState.Mounted || (rider.Mode != MotionMode.Grounded) || (Villages.World is null))
                {
                    return;
                }
                if (!_pick())
                {
                    _finish();
                    return;
                }
                _next();
                break;
            case 1:
                // Que carguen la malla, la gente y la escenografía alrededor.
                if (t < 12L)
                {
                    return;
                }
                _next();
                break;
            default:
                long shot = _step - 2;
                if (shot >= _houses.Length * 2)
                {
                    _finish();
                    return;
                }
                if (t < 0.1)
                {
                    _frame(shot);
                }
                if (t > 0.3)
                {
                    _fps.Add(D.R(Game.Fps.Value));
                }
                if (t > 2.2)
                {
                    _say(D.IsEven(shot) ? $"casa{(D.DivInt(shot, 2)) + 1}_frente" : $"casa{(D.DivInt(shot, 2)) + 1}_lado");
                }
                if (t > 3.2)
                {
                    _next();
                }
                break;
        }
    }

    public void _next()
    {
        _step++;
        _at = _clock;
    }

    /// <summary>Cuánto desnivel tapa el zócalo de [b] (u).</summary>
    public static double _drop(Building b, Village v)
    {
        return b.Floor - b.Base - 0.35 * v.Scale;
    }

    public bool _pick()
    {
        var world = Villages.World;
        double r = Game.Config.Radius;
        var me = Game.LocalState.Rider.Position.Normalized();
        var near = D.Build(new DartList<(double, Village)>(), l2_ =>
        {
            foreach (var v2 in world.Villages)
            {
                if (v2.Inhabited && v2.Scale > 1L)
                {
                    l2_.Add((System.Math.Acos(D.Clamp((double)v2.Direction.Dot(me), -1.0, 1.0)) * r, v2));
                }
            }
        });
        near.Sort(((double, Village) a, (double, Village) b) => D.Compare(a.Item1, b.Item1));
        double best = -1.0;
        foreach (var it3_ in near.Take(20L))
        {
            var v2 = it3_.Item2;
            var hs = D.Build(new DartList<Building>(), l4_ =>
            {
                foreach (var b in v2.Buildings)
                {
                    if (b.Kind == BuildingKind.House)
                    {
                        l4_.Add(b);
                    }
                }
            });
            hs.Sort((Building a, Building b) => D.Compare(_drop(b, v2), _drop(a, v2)));
            if (hs.Length < 3)
            {
                continue;
            }
            double score = _drop(hs[0], v2) + _drop(hs[1], v2) + _drop(hs[2], v2);
            if (score > best)
            {
                best = score;
                _village = v2;
                _houses = hs.Take(3L).ToList();
            }
        }
        var v = _village;
        if (v is null)
        {
            _log("No hay un asentamiento con 3 casas cerca.");
            return false;
        }
        _log($"{v.KindLabel} {v.Name} · {v.People.Length} personas");
        for (long i = 0; i < _houses.Length; i++)
        {
            var b = _houses[i];
            _log(($"casa{i + 1}: desnivel {D.ToStringAsFixed(_drop(b, v), 2L)} u · " + $"escalones {D.ToStringAsFixed((b.Floor - b.Door), 2L)} u · " + $"pared {D.ToStringAsFixed(b.Height, 2L)} u"));
        }
        // De pie en la plaza.
        var dir = v.At(0.0, 1.2 * v.Scale, r);
        var foot = dir * Game.FlightWorld.FloorRadius(dir);
        Game.Carry(foot + (dir * TravelerBody.FeetBelowCenter) - Game.LocalState.Rider.Position);
        return true;
    }

    /// <summary>La cámara a la altura de los ojos, de frente (par) o de lado (impar).</summary>
    public void _frame(long shot)
    {
        var v = _village;
        var b = _houses[D.DivInt(shot, 2)];
        double r = Game.Config.Radius;
        var (e1, e2) = v.Basis;
        var up = v.At(b.U, b.V, r);
        var f = (e1 * System.Math.Cos(b.Yaw)) + (e2 * System.Math.Sin(b.Yaw));
        var o5_ = (f - (up * f.Dot(up)));
        o5_.Normalize();
        f = o5_;
        var s = up.Cross(f);
        s.Normalize();
        bool side = D.IsOdd(shot);
        Vector3 away = side ? s : f;
        double reach = ((side ? b.Width : b.Depth) / 2L) + 3.2;
        var center = up * (r + b.Floor);
        var eye = center + (away * reach) + (side ? f * 0.8 : s * 0.8);
        double ground = Game.FlightWorld.FloorRadius(eye.Normalized());
        eye = eye.Normalized() * System.Math.Max(eye.Length + 0.5, ground + 0.9);
        _eye = eye;
        _look = center + (up * (b.Height * 0.25));
    }

    public void _say(string name)
    {
        if (_said == name)
        {
            return;
        }
        _said = name;
        var ms = D.Build(new DartList<double>(), l6_ =>
        {
            l6_.AddAll(_ms);
        });
        ms.Sort();
        double avg = ms.IsEmpty ? (double)(0L) : (double)(ms.Reduce((double a, double b) => a + b) / ms.Length);
        double fps = _fps.IsEmpty ? (double)(0L) : (double)(_fps.Reduce((double a, double b) => a + b) / _fps.Length);
        _log(($"{name} · {D.ToStringAsFixed(fps, 0L)} FPS · raster " + $"{D.ToStringAsFixed(avg, 2L)} ms (peor " + $"{D.S(ms.IsEmpty ? (object)(0L) : (object)(D.ToStringAsFixed(D.R(ms.Last), 1L)))})"));
        _ms.Clear();
        _fps.Clear();
        _write("estado.txt", name);
    }

    public void _finish()
    {
        _step = 99L;
        _eye = _look = null;
        Game.FollowOverride(null, null, 0.0);
        _write("estado.txt", "fin");
    }

    public void _onTimings(DartList<FrameTiming> list)
    {
        foreach (var f in list)
        {
            _ms.Add((double)f.RasterDuration.InMicroseconds / 1000);
        }
    }

    public void _log(string text)
    {
        _write("medidas.txt", $"{text}\n", append: true);
    }

    public void _write(string file, string text, bool append = false)
    {
        var d = Dir;
        if (d is null)
        {
            return;
        }
        try
        {
            new DartDirectory(d).CreateSync(recursive: true);
            new DartFile($"{d}{DartPlatform.PathSeparator}{file}").WriteAsStringSync(text, mode: append ? DartFileMode.Append : DartFileMode.Write);
        }
        catch (DartFileSystemException)
        {
        }
    }
}
