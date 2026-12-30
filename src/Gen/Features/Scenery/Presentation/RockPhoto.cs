// Traducido de features/scenery/presentation/rock_photo.dart.
#nullable disable
namespace Worldloom.Features.Scenery.Presentation;


/// <summary>
/// `--foto-rocas &lt;carpeta&gt;` (`scenery_v2.md` §20.4): con `--prueba`, pasa
/// por vistas fijas de las piedras cerca del inicio (de cerca, de lado,
/// la pradera a la altura de los ojos y de lejos desde arriba). Cuando
/// cada vista está lista escribe su nombre en `estado.txt` para que un
/// script de afuera saque la captura; al final escribe «fin». Anota en
/// `medidas.txt` los ms de raster de cada vista (como `--foto-titanes`).
/// </summary>
public partial class RockPhoto
{
    /// <summary>Carpeta de las fotos (null: apagado).</summary>
    public static string Dir;
    public static readonly DartList<string> _views = DartList<string>.Unmodifiable(new string[] { "cerca", "cerca_lado", "pradera", "lejos" });
    public readonly WorldGame Game;
    public double _clock = 0.0;
    public long _view = -1;
    public double _viewAt = 0.0;
    public bool _shot = false;
    public bool _hooked = false;
    public Vector3 _eye;
    public Vector3 _look;
    public DartList<(Vector3 Ground, double Width)> _rocks = new DartList<(Vector3 Ground, double Width)>();
    public DartList<double> _ms;
    public SlabPhoto _slab;

    public RockPhoto(WorldGame game)
    {
        this.Game = game;
    }

    public void Tick(double dt, SceneryRenderer scenery)
    {
        // `--foto-losa`: pegado a una losa (§20.6).
        if (SlabPhoto.Dir is not null)
        {
            (_slab ??= new SlabPhoto(Game)).Tick(dt);
            return;
        }
        _clock += dt;
        if (!_hooked)
        {
            _hooked = true;
            SchedulerBinding.Instance.AddTimingsCallback(_onTimings);
            // La cámara libre se pone después de la construcción (que la apaga
            // cada cuadro).
            System.Action<double> previous = Game.OnBuildFrame;
            Game.OnBuildFrame = (double dt2) =>
            {
                if (previous is { } t1_) t1_(dt2);
                if (_eye is not null)
                {
                    Game.FollowOverride(_eye, D.Also((_look - _eye), o2_ => { o2_.Normalize(); }), 1.0);
                }
            };
        }
        if (_view < 0)
        {
            // Espera a que el mundo cargue alrededor.
            if (_clock < 25L || (scenery is null))
            {
                return;
            }
            var here = Game.CameraPosition;
            var all = scenery.RocksNear(here, 150.0);
            if (all.IsEmpty)
            {
                _write("fin");
                _view = _views.Length;
                return;
            }
            // Primero las grandes (se leen mejor), después las chicas.
            var big = D.Build(new DartList<(Vector3 Ground, double Width)>(), l3_ =>
            {
                foreach ((Vector3 Ground, double Width) r in all)
                {
                    if (r.Width >= 1.6)
                    {
                        l3_.Add(r);
                    }
                }
            });
            _rocks = D.Build(new DartList<(Vector3 Ground, double Width)>(), l4_ =>
            {
                l4_.AddAll(big.Take(2L));
                l4_.AddAll(all.Where(((Vector3 Ground, double Width) r) => r.Width < 1.6).Take(2L));
                l4_.AddAll(all);
            });
            _view = 0L;
            _start();
            return;
        }
        if (_view >= _views.Length)
        {
            return;
        }
        double t = _clock - _viewAt;
        if (t > 2L && t <= 5L)
        {
            _ms ??= new DartList<double>();
        }
        if ((!_shot) && t > 5L)
        {
            _shot = true;
            _log(_views[_view]);
            _write(_views[_view]);
        }
        else if (t > 7L)
        {
            _view++;
            if (_view >= _views.Length)
            {
                _eye = null;
                Game.FollowOverride(null, null, 0.0);
                _write("fin");
                return;
            }
            _start();
        }
    }

    public void _start()
    {
        _viewAt = _clock;
        _shot = false;
        var name = _views[_view];
        // La vista de cerca y la de lado, de piedras distintas (la segunda
        // chica); la pradera y la de lejos, desde la primera.
        bool wantSmall = name == "cerca_lado";
        foreach ((Vector3 Ground, double Width) rock in D.Build(new DartList<(Vector3 Ground, double Width)>(), l5_ =>
        {
            foreach ((Vector3 Ground, double Width) r in _rocks)
            {
                if ((r.Width < 1.6) == wantSmall)
                {
                    l5_.Add(r);
                }
            }
            l5_.AddAll(_rocks);
        }))
        {
            var g = rock.Ground;
            var up = g.Normalized();
            var side = up.Cross(Vector3.Create(0.0, 1.0, 0.0));
            if (side.Length2 < 1e-6)
            {
                side = up.Cross(Vector3.Create(1.0, 0.0, 0.0));
            }
            side.Normalize();
            double w = rock.Width;
            var look = g + (up * (0.3 * w));
            // Prueba ocho rumbos alrededor hasta que nada del terreno tape.
            for (long k = 0; k < 8; k++)
            {
                double a = ((double)k / 8) * 2L * System.Math.PI;
                var fwd = ((side * System.Math.Cos(a)) + (up.Cross(side) * System.Math.Sin(a)));
                fwd.Normalize();
                var (eye, at) = (((Vector3, Vector3))(name switch
                {
                    var c6_ when (c6_ == "cerca" || c6_ == "cerca_lado") => (_at(g, fwd, 2.0 + 2.0 * w, 1.5 + 0.5 * w), look),
                    "pradera" => (_at(g, fwd, 16L + 2L * w, 1.8), look),
                    _ => (_at(g, fwd, 55.0, 16.0), g),
                }));
                if (_clear(eye, at))
                {
                    _eye = eye;
                    _look = at;
                    return;
                }
            }
        }
    }

    /// <summary>Un punto a [back] de [g] hacia [dir], a [high] sobre el suelo.</summary>
    public Vector3 _at(Vector3 g, Vector3 dir, double back, double high)
    {
        var p = g + (dir * back);
        double floor = Game.FlightWorld.FloorRadius(p.Normalized());
        return p.Normalized() * (floor + high);
    }

    /// <summary>Nada del suelo entre [a] y [b] (muestreando la recta).</summary>
    public bool _clear(Vector3 a, Vector3 b)
    {
        for (long i = 1; i < 20; i++)
        {
            var p = a + ((b - a) * ((double)i / 20));
            if (Game.FlightWorld.FloorRadius(p.Normalized()) > p.Length - 0.1)
            {
                return false;
            }
        }
        return true;
    }

    public void _onTimings(DartList<FrameTiming> list)
    {
        var ms = _ms;
        if (ms is null)
        {
            return;
        }
        foreach (var f in list)
        {
            ms.Add((double)f.RasterDuration.InMicroseconds / 1000);
        }
    }

    public void _log(string name)
    {
        var ms = _ms;
        _ms = null;
        var d = Dir;
        if ((ms is null) || ms.IsEmpty || (d is null))
        {
            return;
        }
        ms.Sort();
        double avg = ms.Reduce((double a, double b) => a + b) / ms.Length;
        double p95 = ms[D.Clamp(D.Floor((ms.Length * 0.95)), 0L, ms.Length - 1)];
        try
        {
            new DartFile($"{d}{DartPlatform.PathSeparator}medidas.txt").WriteAsStringSync(($"{name} · raster {D.ToStringAsFixed(avg, 2L)} ms (p95 " + $"{D.ToStringAsFixed(p95, 2L)}) · {ms.Length} cuadros\n"), mode: DartFileMode.Append);
        }
        catch (DartFileSystemException)
        {
        }
    }

    public void _write(string text)
    {
        var d = Dir;
        if (d is null)
        {
            return;
        }
        try
        {
            new DartFile($"{d}{DartPlatform.PathSeparator}estado.txt").WriteAsStringSync(text);
        }
        catch (DartFileSystemException)
        {
        }
    }
}
