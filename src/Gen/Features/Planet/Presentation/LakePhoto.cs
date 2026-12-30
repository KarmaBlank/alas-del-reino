// Traducido de features/planet/presentation/lake_photo.dart.
#nullable disable
namespace Worldloom.Features.Planet.Presentation;


/// <summary>
/// `--foto-lagos &lt;carpeta&gt;` (`worldgen.md` §13.3): con `--prueba`, la
/// orilla del lago del tráiler (la misma búsqueda que el director) y tres
/// lagos con cascada cerca del inicio, cada uno desde la orilla y desde el
/// aire. Sirve para comparar antes y después del arreglo del agua que
/// flotaba. Cada vista se anuncia en `estado.txt` (captura de afuera); los
/// lagos elegidos van a `medidas.txt`.
/// </summary>
public partial class LakePhoto
{
    /// <summary>Carpeta de las fotos (null: apagado). La pone `main.dart`.</summary>
    public static string Dir;
    public static LakePhoto _run;
    public double _clock = 0.0;
    public double _at = 0.0;
    public double _shotAt = -99.0;
    public long _phase = 0;
    public long _view = 0;
    public readonly DartList<LakePhotoView> _views = new DartList<LakePhotoView>();
    public Vector3 _hold;
    public string _lastShot;

    public struct CtorPrivate { }
    public LakePhoto(CtorPrivate _)
    {
    }

    public static void Start()
    {
        if ((Dir is null) || (_run is not null))
        {
            return;
        }
        var run = _run = new LakePhoto(default(LakePhoto.CtorPrivate));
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
        var hold = _hold;
        if (hold is not null)
        {
            rider.Position.SetFrom(hold);
            rider.Speed = 0.0;
            rider.Climb = 0.0;
            rider.Drift.SetZero();
        }
        if (_clock - _shotAt < 1.5)
        {
            return true;
        }
        double since = _clock - _at;
        void next()
        {
            _phase++;
            _at = _clock;
        }
        switch (_phase)
        {
            case 0:
                if (_clock < 6L)
                {
                    return true;
                }
                _plan(game, rider.Position.Normalized());
                if (_views.IsEmpty)
                {
                    _write("estado.txt", "fin");
                    return false;
                }
                next();
                break;
            case 1:
                // Ir a la vista y esperar a que cargue el terreno de alrededor.
                var v = _views[_view];
                var w = game.FlightWorld;
                var up = v.Eye.Normalized();
                double ground = System.Math.Max(w.FloorRadius(up), w.SurfaceRadius(up));
                _hold = up * (ground + v.Above);
                rider.Mode = (v.Above > 1L) ? MotionMode.Airborne : MotionMode.Grounded;
                var f = v.Target - v.Eye;
                var o1_ = (f - (up * f.Dot(up)));
                o1_.Normalize();
                rider.Forward = o1_;
                if (since < 7L)
                {
                    return true;
                }
                next();
                break;
            case 2:
                // Girar y bajar la vista hacia el blanco (resorte, como el director
                // del tráiler: en 1.ª persona el rumbo es de la cámara).
                var v2 = _views[_view];
                var eye = game.CameraPosition;
                var up2 = eye.Normalized();
                var f2 = v2.Target - eye;
                var flat = (f2 - (up2 * f2.Dot(up2)));
                flat.Normalize();
                var h = game.CameraHeading;
                double yaw = System.Math.Atan2(h.Cross(flat).Dot(up2), h.Dot(flat));
                var to = f2.Normalized();
                double want = (-System.Math.Asin(D.Clamp((double)to.Dot(up2), -1.0, 1.0))) + v2.Tilt;
                double cur = -System.Math.Asin(D.Clamp((double)game.CameraLook.Dot(up2), -1.0, 1.0));
                double dp = (want - cur) * 0.3;
                game.Look((yaw * 0.3) / FollowCamera.Sensitivity, (FollowCamera.InvertY ? -dp : dp) / FollowCamera.Sensitivity);
                if (since < 2.5)
                {
                    return true;
                }
                _shot(v2.Name);
                next();
                break;
            case 3:
                _view++;
                if (_view >= _views.Length)
                {
                    _hold = null;
                    _write("estado.txt", "fin");
                    return false;
                }
                _phase = 1L;
                _at = _clock;
                break;
        }
        return true;
    }

    /// <summary>El lago del tráiler (búsqueda del director) y tres lagos con cascada.</summary>
    public void _plan(WorldGame game, Vector3 here)
    {
        var w = game.FlightWorld;
        var s = w.Sampler;
        var atlas = s.Atlas;
        if (atlas is null)
        {
            return;
        }
        double radius = w.SeaRadius;
        var titans = (ColossusController.Live is { } t2_ ? t2_.TitanCenters : default(DartList<(Vector3 At, bool Sky)>)) ?? new DartList<(Vector3 At, bool Sky)>();
        var finder = new ShoreFinder(isLake: (Vector3 d) => (s.LakeLevel(d.X, d.Y, d.Z) is not null) && w.IsWater(d), isWater: w.IsWater, ground: w.SurfaceRadius, radius: radius, titans: D.Build(new DartList<Vector3>(), l3_ =>
        {
            foreach ((Vector3 At, bool Sky) t in titans)
            {
                l3_.Add(t.At);
            }
        }));
        var lakes = D.Build(new DartList<Landmark>(), l4_ =>
        {
            foreach (var l in atlas.Landmarks)
            {
                if (l.Kind == LandmarkKind.MountainLake)
                {
                    l4_.Add(l);
                }
            }
        });
        lakes.Sort((Landmark a, Landmark b) => D.Compare(b.Direction.Normalized().Dot(here), a.Direction.Normalized().Dot(here)));
        double away(Landmark l)
        {
            return System.Math.Acos(D.Clamp((double)l.Direction.Normalized().Dot(here), -1.0, 1.0)) * radius;
        }
        // Como el director: el mejor puntaje entre los 12 más cercanos.
        (Vector3 Lake, double LakeShare, double Score, double Slope, Vector3 Stand)? spot = default;
        Landmark trailer = default;
        double best = -DartDouble.Infinity;
        foreach (var l in lakes.Take(12L))
        {
            double a = away(l);
            if (a > 12000L)
            {
                break;
            }
            (Vector3 Lake, double LakeShare, double Score, double Slope, Vector3 Stand)? found = finder.Find(l.Direction.Normalized(), reach: 400.0);
            if (found is null)
            {
                continue;
            }
            double score = found.Value.Score - (a / 12000L);
            if (score > best)
            {
                best = score;
                spot = found.Value;
                trailer = l;
            }
        }
        if ((spot is not null) && (trailer is not null))
        {
            _log(($"Tráiler: lago {atlas.Landmarks.IndexOf(trailer)} " + $"(r {D.ToStringAsFixed(trailer.Radius, 0L)}, nivel " + $"{D.ToStringAsFixed(trailer.A, 1L)}, salida {D.S(trailer.D_ > 0L)}), " + $"orilla a {D.ToStringAsFixed((spot.Value.Stand.DistanceTo(here * radius)), 0L)} u."));
            _views.Add(new LakePhotoView("lago1_trailer", spot.Value.Stand, spot.Value.Lake, 0.0, 0.06));
        }
        var chosen = D.Build(new DartList<Landmark>(), l5_ =>
        {
            if (trailer is { } t6_) l5_.Add(t6_);
        });
        foreach (var l in lakes)
        {
            if (chosen.Length >= 4)
            {
                break;
            }
            if ((l == trailer) || l.D_ <= 0L || l.Radius < 40L || l.Parent >= 0)
            {
                continue;
            }
            if (away(l) > 6000L)
            {
                break;
            }
            chosen.Add(l);
        }
        for (long k = 0; k < chosen.Length; k++)
        {
            var l = chosen[k];
            long n = k + 1;
            _log(($"Lago {n}: {atlas.Landmarks.IndexOf(l)} (r " + $"{D.ToStringAsFixed(l.Radius, 0L)}, nivel {D.ToStringAsFixed(l.A, 1L)}, " + $"a {D.ToStringAsFixed(away(l), 0L)} u del inicio)."));
            if (l.D_ <= 0L)
            {
                _addAir($"lago{n}_aire", l, radius);
                continue;
            }
            // Desde la orilla, mirando la salida (donde el borde baja).
            var c = l.Direction.Normalized();
            var @out = Vector3.Create(l.Path[0], l.Path[1], l.Path[2]);
            var side = c.Cross(@out);
            side.Normalize();
            var lip = ((c * radius) + (@out * l.Radius)) * 1.0;
            var standDir = ((@out * System.Math.Cos(1.1)) + (side * System.Math.Sin(1.1)));
            standDir.Normalize();
            var stand = (c * radius) + (standDir * (l.Radius * 1.2));
            _views.Add(new LakePhotoView($"lago{n}_orilla", stand, lip.Normalized() * (radius + l.A), 0.0, 0.02));
            _addAir($"lago{n}_aire", l, radius);
        }
    }

    public void _addAir(string name, Landmark l, double radius)
    {
        var c = l.Direction.Normalized();
        Vector3 helper = (System.Math.Abs(c.Y) < 0.9) ? Vector3.Create(0.0, 1.0, 0.0) : Vector3.Create(1.0, 0.0, 0.0);
        var e = c.Cross(helper);
        e.Normalize();
        Vector3 dirOut = (l.D_ > 0L) ? Vector3.Create(l.Path[0], l.Path[1], l.Path[2]) : e;
        // Del lado opuesto a la salida, mirando hacia ella por encima del agua.
        var eye = (c * radius) - (dirOut * (l.Radius * 1.9));
        _views.Add(new LakePhotoView(name, eye, c * (radius + l.A), 45.0, 0.0));
    }

    public void _shot(string name)
    {
        if (_lastShot == name)
        {
            return;
        }
        _lastShot = name;
        _shotAt = _clock;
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

public partial class LakePhotoView
{
    public readonly string Name;
    public readonly Vector3 Eye;
    public readonly Vector3 Target;
    public readonly double Above;
    public readonly double Tilt;

    public LakePhotoView(string name, Vector3 eye, Vector3 target, double above, double tilt)
    {
        this.Name = name;
        this.Eye = eye;
        this.Target = target;
        this.Above = above;
        this.Tilt = tilt;
    }
}
