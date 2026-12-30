// Traducido de features/camp/presentation/hacha_photo.dart.
#nullable disable
namespace Worldloom.Features.Camp.Presentation;


/// <summary>
/// `--foto-hacha &lt;carpeta&gt;` (`recursos.md` §5.18): en 1.ª persona, da
/// tajos a un árbol desde varias distancias, lo tala y sigue con el tronco
/// caído. En cada contacto detiene el tajo, mide a cuánto de la corteza
/// está el filo **dibujado** y anuncia la foto en `estado.txt`. Lo medido
/// y los clics que pegaron van a `medidas.txt`.
/// </summary>
public partial class HachaPhoto
{
    public static string Dir;
    public static HachaPhoto _run;
    /// <summary>Distancia del ojo a la corteza (u, de costado) y altura de la mira.</summary>
    public static readonly DartList<(string, double, double)> _views = DartList<(string, double, double)>.Unmodifiable(new (string, double, double)[]
    {
        ("cerca", 0.3, 0.3),
        ("medio", 0.6, 0.3),
        ("limite", 0.95, 0.3),
        ("alto", 0.6, 0.48),
        ("bajo", 0.6, 0.1),
        ("lejos", 1.5, 0.3),
    });
    public double _clock = 0.0;
    public double _at = 0.0;
    public long _phase = 0;
    public long _view = 0;
    public long _clicks = 0;
    public long _hits = 0;
    public long _offered = 0;
    public ResourceNode _tree;
    public Vector3 _toward;
    public bool _clicked = false;
    public bool _shot = false;
    public bool _wasOffered = false;
    public long _settle = 0;

    public struct CtorPrivate { }
    public HachaPhoto(CtorPrivate _)
    {
    }

    public static void Start()
    {
        if ((Dir is null) || (_run is not null))
        {
            return;
        }
        var run = _run = new HachaPhoto(default(HachaPhoto.CtorPrivate));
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
        var rider = game.LocalState.Rider;
        double since = _clock - _at;
        void next()
        {
            _phase++;
            _at = _clock;
            _clicked = _shot = false;
        }
        switch (_phase)
        {
            case 0:
                if (_clock < 14L || game.LocalState.Mounted)
                {
                    return true;
                }
                bool thick(ResourceNode n)
                {
                    return n.TrunkRadius * n.Scale >= 0.09 && n.Height >= 3L;
                }
                var best = camp.NearestTree(rider.Position, System.Math.Min(60L + 30L * (_clock - 14L), 400.0), where: thick);
                if (best is null)
                {
                    return _clock < 60L || _end("Sin árbol.");
                }
                _tree = best;
                var up = best.Base.Normalized();
                var a = rider.Position - best.Base;
                var o1_ = (a - (up * a.Dot(up)));
                o1_.Normalize();
                a = o1_;
                if (best.Base.DistanceTo(rider.Position) > 4L)
                {
                    var there = (best.Base + (a * 2.0));
                    there.Normalize();
                    game.Carry((there * (game.FlightWorld.SurfaceRadius(there) + 0.1)) - rider.Position);
                }
                _toward = -a;
                _log(($"Árbol de {D.ToStringAsFixed((best.TrunkRadius * best.Scale), 2L)} " + "u de radio."));
                next();
                break;
            case 1:
                camp.Select(0L);
                _stand(camp, 0.6);
                if (game.FirstPersonAmount < 0.5 && since > 0.3)
                {
                    game.Zoom(-40.0);
                }
                if (since > 7L && game.FirstPersonAmount > 0.99)
                {
                    next();
                }
                break;
            case 2:
                var (name, d, h) = _views[_view];
                if (!_clicked)
                {
                    _stand(camp, d);
                    _lookAt(camp, _tree.Base + (_tree.Up * h));
                    if (since < 1.2)
                    {
                        return true;
                    }
                    _click(camp, hold: 1.6);
                    return true;
                }
                if (_land(camp, name))
                {
                    return true;
                }
                if (since < 4L)
                {
                    return true;
                }
                _score(name);
                _at = _clock;
                _clicked = _shot = false;
                if ((++_view) >= _views.Length)
                {
                    next();
                }
                break;
            case 3:
                // Hasta que cae, sin detener el tajo.
                if (camp.NearestLog(rider.Position, 8.0) is not null)
                {
                    next();
                    return true;
                }
                if (since > 25L)
                {
                    return _end("No cayó en 25 s.");
                }
                _stand(camp, 0.6);
                _lookAt(camp, _tree.Base + (_tree.Up * 0.3));
                if ((!camp.Swinging) && since > 1L)
                {
                    _click(camp);
                }
                break;
            case 4:
                if (since < 6L)
                {
                    return true;
                }
                next();
                break;
            case 5:
                (Vector3 At, Vector3 Axis, double Radius)? log = camp.NearestLog(rider.Position, 12.0);
                if (log is null)
                {
                    return _end("");
                }
                if (!_clicked)
                {
                    var up2 = log.Value.At.Normalized();
                    var side = up2.Cross(log.Value.Axis);
                    side.Normalize();
                    var p = (log.Value.At + (side * (log.Value.Radius + 0.35))).Normalized();
                    _place(camp, p, -side);
                    _lookAt(camp, log.Value.At);
                    if (since < 1.2)
                    {
                        return true;
                    }
                    _click(camp, hold: 1.6);
                    return true;
                }
                if (_land(camp, "tronco"))
                {
                    return true;
                }
                if (since < 4L)
                {
                    return true;
                }
                _score("tronco");
                return _end("");
        }
        return true;
    }

    public void _click(CampController camp, double hold = 0.0)
    {
        _wasOffered = camp.HasTarget;
        CampController.PhotoHoldOnHit = hold;
        CampController.LastFiloHit = null;
        if (_wasOffered)
        {
            _offered++;
        }
        _clicks++;
        _clicked = true;
        camp.Use();
    }

    /// <summary>En el contacto: mide y anuncia la foto. True mientras mide.</summary>
    public bool _land(CampController camp, string name)
    {
        if (_shot || (CampController.LastFiloHit is null))
        {
            return false;
        }
        _settle++;
        if (_settle < 4)
        {
            return true;
        }
        _settle = 0L;
        _shot = true;
        double? g = camp.EdgeGap;
        _log(($"{name}: el filo dibujado, a " + $"{((g is null) ? "¿?" : D.ToStringAsFixed(g.Value, 3L))} u de la corteza."));
        _write("estado.txt", name);
        return false;
    }

    public void _score(string name)
    {
        bool hit = CampController.LastFiloHit is not null;
        if (hit)
        {
            _hits++;
        }
        _log(($"{name}: aviso {(_wasOffered ? "sí" : "no")}, golpe " + $"{(hit ? "sí" : "no")}."));
        if (!hit)
        {
            _write("estado.txt", $"{name}_falla");
        }
    }

    public bool _end(string why)
    {
        _log($"{why} Clics {_clicks}, con aviso {_offered}; medidos con golpe {_hits}.");
        _write("estado.txt", "fin");
        DartFuture.Delayed(new DartDuration(seconds: 2L), () => D.Exit(0L));
        return false;
    }

    public void _stand(CampController camp, double d)
    {
        var t = _tree;
        var at = t.Base - (_toward * (t.TrunkRadius * t.Scale + d));
        _place(camp, at.Normalized(), _toward);
    }

    public void _place(CampController camp, Vector3 up, Vector3 face)
    {
        var game = camp.Game;
        var rider = game.LocalState.Rider;
        rider.Position.SetFrom(up * (game.FlightWorld.SurfaceRadius(up) + 0.12));
        var o2_ = (face - (up * face.Dot(up)));
        o2_.Normalize();
        rider.Forward = o2_;
        rider.Speed = 0.0;
        rider.Mode = MotionMode.Grounded;
    }

    public void _lookAt(CampController camp, Vector3 p)
    {
        var game = camp.Game;
        var eye = game.CameraPosition;
        var up = eye.Normalized();
        var h = game.CameraHeading;
        var v = p - eye;
        var flat = v - (up * v.Dot(up));
        if (h.Length2 < 1e-8 || flat.Length2 < 1e-8)
        {
            return;
        }
        var w = flat.Normalized();
        double yaw = System.Math.Atan2(h.Cross(w).Dot(up), h.Dot(w));
        double pitch = System.Math.Atan2(-v.Dot(up), flat.Length);
        game.Look(yaw / FollowCamera.Sensitivity, (pitch - game.LookPitch) / FollowCamera.Sensitivity);
    }

    public void _log(string text)
    {
        _write("medidas.txt", $"{text}\n", append: true);
    }

    public void _write(string file, string text, bool append = false)
    {
        try
        {
            new DartFile($"{Dir}{DartPlatform.PathSeparator}{file}").WriteAsStringSync(text, mode: append ? DartFileMode.Append : DartFileMode.Write);
        }
        catch (DartFileSystemException)
        {
        }
    }
}
