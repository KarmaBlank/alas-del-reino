// Traducido de features/camp/presentation/filo_photo.dart.
#nullable disable
namespace Worldloom.Features.Camp.Presentation;


/// <summary>
/// `--foto-filo &lt;carpeta&gt;` (`recursos.md` §5.17, dueño 2026-12-15): el
/// filo del hacha tocando el tronco de verdad. En 3.ª persona, se para
/// un poco fuera del alcance de un árbol (da el paso corto), tira un
/// tajo y, en el cuadro en que el filo toca, el tajo se queda quieto
/// ([CampController.photoHoldOnHit]) para fotografiarlo de costado y
/// desde arriba. Después, desde lejos (1,6 u del tronco): el tajo pasa
/// de largo. Cada vista va a `estado.txt`; lo medido, a `medidas.txt`.
/// </summary>
public partial class FiloPhoto
{
    public static string Dir;
    public static FiloPhoto _run;
    public double _clock = 0.0;
    public double _at = 0.0;
    public long _phase = 0;
    public ResourceNode _tree;
    public Vector3 _toward;
    public Vector3 _eye;
    public Vector3 _look;
    public Vector3 _hit;
    public bool _hooked = false;
    public string _lastShot;
    public Vector3 _before;

    public struct CtorPrivate { }
    public FiloPhoto(CtorPrivate _)
    {
    }

    public static void Start()
    {
        if ((Dir is null) || (_run is not null))
        {
            return;
        }
        var run = _run = new FiloPhoto(default(FiloPhoto.CtorPrivate));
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
        if (!_hooked)
        {
            _hooked = true;
            CampController.HitLog = _log;
            System.Action<double> previous = game.OnBuildFrame;
            game.OnBuildFrame = (double dt2) =>
            {
                if (previous is { } t1_) t1_(dt2);
                game.PhotoCam = (_eye is null) ? ((Vector3, Vector3)?)(null) : ((Vector3, Vector3)?)((_eye, _look));
                game.FollowOverride(null, null, 0.0);
            };
        }
        var rider = game.LocalState.Rider;
        double since = _clock - _at;
        void next()
        {
            _phase++;
            _at = _clock;
        }
        switch (_phase)
        {
            case 0:
                if (_clock < 14L || game.LocalState.Mounted)
                {
                    return true;
                }
                // Lejos de la base de la prueba (ahí no hay árboles), de hoja
                // ancha si hay.
                double reach = System.Math.Min(60L + 30L * (_clock - 14L), 400.0);
                // Un tronco que se lea (≥ 0,11 u) y con la copa alta: en uno fino
                // la cámara quedaba dentro de las hojas.
                bool thick(ResourceNode n)
                {
                    return n.TrunkRadius * n.Scale >= 0.11 && n.Height >= 3.5;
                }
                var best = (camp.NearestTree(rider.Position, reach, broadleaf: true, where: thick) ?? camp.NearestTree(rider.Position, reach, where: thick)) ?? ((_clock > 40L) ? (ResourceNode)(camp.NearestTree(rider.Position, reach)) : (ResourceNode)(null));
                if (best is null)
                {
                    if (_clock > 50L)
                    {
                        _log("No encontré un árbol.");
                        _write("estado.txt", "fin");
                        DartFuture.Delayed(new DartDuration(seconds: 2L), () => D.Exit(0L));
                        return false;
                    }
                    return true;
                }
                _tree = best;
                // Al lado del árbol (el salto carga la escenografía de cerca).
                if (best.Base.DistanceTo(rider.Position) > 4L)
                {
                    var up = best.Base.Normalized();
                    var a = rider.Position - best.Base;
                    a = a - (up * a.Dot(up));
                    a.Normalize();
                    var there = (best.Base + (a * 2.0));
                    there.Normalize();
                    game.Carry((there * (game.FlightWorld.SurfaceRadius(there) + 0.1)) - rider.Position);
                }
                var away = rider.Position - best.Base;
                var flat = away - (best.Up * away.Dot(best.Up));
                _toward = -flat.Normalized();
                _log(($"Árbol {best.Id}: tronco " + $"{D.ToStringAsFixed((best.TrunkRadius * best.Scale), 2L)} u."));
                next();
                break;
            case 1:
                // A 0,3 u de más: fuera del alcance del filo.
                _stand(camp, 0.62);
                camp.Select(0L);
                if (game.FirstPersonAmount > 0.5 && since > 0.3)
                {
                    game.Zoom(40.0);
                }
                if (since > 6L && game.FirstPersonAmount < 0.01)
                {
                    _aimAt(camp, _toward);
                    _pitchTo(camp, 0.62);
                    next();
                }
                break;
            case 2:
                if (since < 0.8)
                {
                    return true;
                }
                _stand(camp, 0.62);
                var before = rider.Position.Clone();
                CampController.PhotoHoldOnHit = 3.2;
                CampController.LastFiloHit = null;
                camp.Use();
                _before = before;
                next();
                break;
            case 3:
                var h = CampController.LastFiloHit;
                if ((h is not null) && (_hit is null))
                {
                    _hit = h;
                    double moved = rider.Position.DistanceTo(_before);
                    (Vector3, Vector3)? filo = camp.FiloNow;
                    var t = _tree;
                    var axis = t.Base + (t.Up * (h - t.Base).Dot(t.Up));
                    double gap = (filo is null) ? DartDouble.Nan : _segPoint(filo.Value.Item1, filo.Value.Item2, axis).DistanceTo(axis) - t.TrunkRadius * t.Scale;
                    _log(($"Tocó: paso corto de {D.ToStringAsFixed(moved, 2L)} u; el filo " + $"a {D.ToStringAsFixed(gap, 3L)} u de la corteza."));
                    _sideView();
                    _shot("filo_lado");
                }
                if ((_hit is not null) && since > 1.4)
                {
                    _topView();
                    _shot("filo_arriba");
                }
                if (since > 5L)
                {
                    if (_hit is null)
                    {
                        _log("El tajo no tocó el tronco.");
                    }
                    _eye = _look = null;
                    game.FollowOverride(null, null, 0.0);
                    CampController.PhotoHoldOnHit = 0.0;
                    next();
                }
                break;
            case 4:
                // Desde lejos: pasa de largo (y sin paso: está a 1 u de más).
                _stand(camp, 1.4);
                if (since < 1.2)
                {
                    return true;
                }
                CampController.LastFiloHit = null;
                _before = rider.Position.Clone();
                camp.Use();
                next();
                break;
            case 5:
                if (since > 0.3)
                {
                    _shot("filo_lejos_falla");
                }
                if (since > 1.6)
                {
                    _log((CampController.LastFiloHit is null) ? ("Desde lejos: pasó de largo (se movió " + $"{D.ToStringAsFixed(rider.Position.DistanceTo(_before), 2L)} u).") : "Desde lejos: ¡tocó! (no debía)");
                    _write("estado.txt", "fin");
                    DartFuture.Delayed(new DartDuration(seconds: 2L), () => D.Exit(0L));
                    return false;
                }
                break;
        }
        return true;
    }

    public static Vector3 _segPoint(Vector3 a, Vector3 b, Vector3 p)
    {
        var d = b - a;
        double k = D.Clamp((double)((p - a).Dot(d) / d.Length2), 0.0, 1.0);
        return a + (d * k);
    }

    /// <summary>Delante del tronco, a [extra] u más de lo que llega la hoja ideal.</summary>
    public void _stand(CampController camp, double extra)
    {
        var t = _tree;
        var game = camp.Game;
        var rider = game.LocalState.Rider;
        double r = t.TrunkRadius * t.Scale;
        var at = t.Base - (_toward * (r + 0.42 + extra - 0.42));
        var up = at.Normalized();
        rider.Position.SetFrom(up * (game.FlightWorld.SurfaceRadius(up) + 0.12));
        var f = _toward - (up * _toward.Dot(up));
        rider.Forward = f.Normalized();
        rider.Speed = 0.0;
        rider.Mode = MotionMode.Grounded;
    }

    /// <summary>La mira a la altura del tajo desde [d] u del tronco.</summary>
    public void _pitchTo(CampController camp, double d)
    {
        var game = camp.Game;
        var t = _tree;
        double eyeH = TravelerBody.FeetBelowCenter + TravelerBody.EyeAboveCenter();
        double want = System.Math.Atan2(eyeH - t.HitHeight, t.TrunkRadius * t.Scale + d);
        game.Look(0.0, (want - game.LookPitch) / FollowCamera.Sensitivity);
    }

    public void _aimAt(CampController camp, Vector3 dir)
    {
        var game = camp.Game;
        var up = game.LocalState.Rider.Position.Normalized();
        var h = game.CameraHeading;
        var want = dir - (up * dir.Dot(up));
        if (h.Length2 < 1e-8 || want.Length2 < 1e-8)
        {
            return;
        }
        want = want.Normalized();
        double angle = System.Math.Atan2(h.Cross(want).Dot(up), h.Dot(want));
        game.Look(angle / FollowCamera.Sensitivity, 0.0);
    }

    public Vector3 _side
    {
        get => _tree.Up.Cross(_toward).Normalized();
    }

    /// <summary>
    /// De costado y un poco detrás, sobre el hombro: el viajero, el hacha
    /// y el filo en la corteza.
    /// </summary>
    public void _sideView()
    {
        var h = _hit;
        var t = _tree;
        // Del lado del contacto (el filo entra por la derecha del viajero).
        var @out = (h - t.Base);
        @out.Sub(t.Up * (h - t.Base).Dot(t.Up));
        Vector3 s = (@out.Dot(_side) >= 0L) ? _side : -_side;
        _eye = _aboveGround(h + (s * 0.8) - (_toward * 0.55) + (t.Up * 0.35));
        _look = h - (_toward * 0.12);
    }

    /// <summary>Desde arriba del contacto: el filo contra el borde del tronco.</summary>
    public void _topView()
    {
        var h = _hit;
        var t = _tree;
        _eye = _aboveGround(h + (t.Up * 0.9) - (_toward * 0.45) + (_side * 0.2));
        _look = h;
    }

    /// <summary>[p], o lo más bajo a 0,3 u sobre el suelo.</summary>
    public Vector3 _aboveGround(Vector3 p)
    {
        var w = CampController.Live.Game.FlightWorld;
        var d = p.Normalized();
        double min = w.SurfaceRadius(d) + 0.3;
        return (p.Length < min) ? d * min : p;
    }

    public void _shot(string name)
    {
        if (_lastShot == name)
        {
            return;
        }
        _lastShot = name;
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
            new DartFile($"{d}{DartPlatform.PathSeparator}{file}").WriteAsStringSync(text, mode: append ? DartFileMode.Append : DartFileMode.Write);
        }
        catch (DartFileSystemException)
        {
        }
    }
}
