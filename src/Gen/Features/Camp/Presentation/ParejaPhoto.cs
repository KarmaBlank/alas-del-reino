// Traducido de features/camp/presentation/pareja_photo.dart.
#nullable disable
namespace Worldloom.Features.Camp.Presentation;


/// <summary>
/// `--foto-pareja &lt;carpeta&gt;` (`vegetacion_matematica.md` §3.16): con
/// `--prueba`, busca en la pradera un roble y un abedul juntos (la escena
/// que reclamó el dueño, «¿no íbamos a unificar el estilo?») y los saca
/// de día y de noche, desde donde caben los dos. Cada vista se anuncia en
/// `estado.txt` y desde dónde se sacó va a `medidas.txt`.
/// </summary>
public partial class ParejaPhoto
{
    /// <summary>Carpeta de las fotos (null: apagado). La pone `main.dart`.</summary>
    public static string Dir;
    public static ParejaPhoto _run;
    public double _clock = 0.0;
    public double _at = 0.0;
    public long _phase = 0;
    public System.Action<double> _hook;
    public Vector3 _eye;
    public Vector3 _look;
    public SceneryTreeSource _trees;
    public string _last;

    public struct CtorPrivate { }
    public ParejaPhoto(CtorPrivate _)
    {
    }

    public static void Start()
    {
        if ((Dir is null) || (_run is not null))
        {
            return;
        }
        var run = _run = new ParejaPhoto(default(ParejaPhoto.CtorPrivate));
        var last = DartDateTime.Now();
        DartTimer.Periodic(new DartDuration(milliseconds: 16L), (DartTimer t) =>
        {
            var now = DartDateTime.Now();
            double dt = now.Difference(last).InMicroseconds / 1e6;
            last = now;
            if (!run._tick(D.Clamp((double)dt, 0.0, 0.1)))
            {
                t.Cancel();
            }
        });
    }

    public static long _code(PlantKind k)
    {
        return (k == PlantKind.Pine) ? 0L : k.Index + 1;
    }

    public bool _tick(double dt)
    {
        var camp = CampController.Live;
        if (camp is null)
        {
            return true;
        }
        var game = camp.Game;
        if (!game.LoadTimes.ContainsKey("shaders"))
        {
            return true;
        }
        _clock += dt;
        if ((_hook is null) || (!D.Identical(game.OnBuildFrame, _hook)))
        {
            System.Action<double> previous = game.OnBuildFrame;
            _hook = (double dt2) =>
            {
                if (previous is { } t1_) t1_(dt2);
                var eye = _eye;
                if (eye is not null)
                {
                    game.FollowOverride(eye, D.Also((_look - eye), o2_ => { o2_.Normalize(); }), 1.0);
                }
            };
            game.OnBuildFrame = _hook;
        }
        var cc = CreatureController.Live;
        if (cc is { } t3_) t3_.CloseTameIntro();
        if ((cc is not null) && (cc.Party.OutIndex is not null))
        {
            cc.ToggleCompanion();
        }
        double t = _clock - _at;
        switch (_phase)
        {
            case 0:
                if (_clock < 14L || game.LocalState.Mounted)
                {
                    return true;
                }
                if (game.Weather is { } t4_) t4_.WindBaseOverride = 0.15;
                _trees ??= new SceneryTreeSource(game.FlightWorld.Sampler);
                var here = game.LocalState.Rider.Position;
                double reach = System.Math.Min(80L + 40L * (_clock - 14L), 900.0);
                var all = D.Build(new DartList<ResourceNode>(), l5_ =>
                {
                    foreach (var n in _trees.Near(here, reach))
                    {
                        if (n.Kind == NodeKind.Tree)
                        {
                            l5_.Add(n);
                        }
                    }
                });
                long oak = _code(PlantKind.Oak);
                long birch = _code(PlantKind.Birch);
                // Un roble y un abedul a 4–14 u, con pocos árboles más cerca
                // (pradera): el par con menos vecinos, y el más cercano.
                (ResourceNode A, ResourceNode B, long Crowd)? best = default;
                foreach (var a2 in all)
                {
                    if (a2.Species != oak)
                    {
                        continue;
                    }
                    if (game.FlightWorld.IsWater(a2.Base.Normalized()))
                    {
                        continue;
                    }
                    foreach (var b2 in all)
                    {
                        if (b2.Species != birch)
                        {
                            continue;
                        }
                        double d = a2.Base.DistanceTo(b2.Base);
                        if (d < 4L || d > 14L)
                        {
                            continue;
                        }
                        var mid2 = (a2.Base + b2.Base) / 2.0;
                        long crowd = 0;
                        foreach (var o in all)
                        {
                            if (o.Base.DistanceToSquared(mid2) < 18L * 18L)
                            {
                                crowd++;
                            }
                        }
                        if ((best is null) || crowd < best.Value.Crowd)
                        {
                            best = (A: a2, B: b2, Crowd: crowd);
                        }
                    }
                }
                if (((best is null) || best.Value.Crowd > 4) && _clock < 60L)
                {
                    return true;
                }
                if (best is null)
                {
                    _log("No encontré un roble y un abedul juntos.");
                    _write("estado.txt", "fin");
                    return false;
                }
                var a = best.Value.A;
                var b = best.Value.B;
                var mid = (a.Base + b.Base) / 2.0;
                var up = mid.Normalized();
                var side = (b.Base - a.Base).Cross(up);
                side.Normalize();
                double sep = a.Base.DistanceTo(b.Base);
                double away = sep * 1.1 + 9L;
                // Del lado sin árboles delante.
                bool clear(Vector3 s)
                {
                    var eye = mid + (s * away);
                    foreach (var o in all)
                    {
                        if ((o.Id == a.Id) || (o.Id == b.Id))
                        {
                            continue;
                        }
                        double k = (o.Base - eye).Dot(mid - eye) / (mid - eye).Length2;
                        if (k <= 0L || k >= 1L)
                        {
                            continue;
                        }
                        var on = eye + ((mid - eye) * k);
                        if (on.DistanceTo(o.Base) < 3L)
                        {
                            return false;
                        }
                    }
                    return true;
                }
                if ((!clear(side)) && clear(-side))
                {
                    side = -side;
                }
                _eye = _lift(game, mid + (side * away), 1.7);
                _look = _lift(game, mid, System.Math.Max(a.Height, b.Height) * 0.45);
                _put(game, _eye);
                _log(($"Roble {a.Id} (alto {D.ToStringAsFixed(a.Height, 1L)}) y abedul " + $"{b.Id} (alto {D.ToStringAsFixed(b.Height, 1L)}) a " + $"{D.ToStringAsFixed(sep, 1L)} u; {best.Value.Crowd} árboles a 18 u; " + $"cámara a {D.ToStringAsFixed(away, 1L)} u."));
                _next(1L);
                break;
            case 1:
                _put(game, _eye);
                if (t > 6L)
                {
                    _shot("pareja_dia");
                }
                if (t > 7L)
                {
                    game.SetHour(22.5);
                    _next(2L);
                }
                break;
            case 2:
                _put(game, _eye);
                if (t > 5L)
                {
                    _shot("pareja_noche");
                }
                if (t > 6L)
                {
                    _write("estado.txt", "fin");
                    return false;
                }
                break;
        }
        return true;
    }

    public static Vector3 _lift(WorldGame game, Vector3 p, double h)
    {
        var d = p.Normalized();
        return d * (game.FlightWorld.SurfaceRadius(d) + h);
    }

    public void _put(WorldGame game, Vector3 at)
    {
        var rider = game.LocalState.Rider;
        var up = at.Normalized();
        rider.Position.SetFrom(up * (game.FlightWorld.SurfaceRadius(up) + 0.12));
        rider.Speed = 0.0;
        rider.Mode = MotionMode.Grounded;
    }

    public void _next(long phase)
    {
        _phase = phase;
        _at = _clock;
    }

    public void _shot(string name)
    {
        if (_last == name)
        {
            return;
        }
        _last = name;
        _write("estado.txt", name);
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
            new DartFile($"{d}/{file}").WriteAsStringSync(text, mode: append ? DartFileMode.Append : DartFileMode.Write);
        }
        catch (System.Exception _)
        {
        }
    }
}
