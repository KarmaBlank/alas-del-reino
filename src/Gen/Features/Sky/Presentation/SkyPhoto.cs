// Traducido de features/sky/presentation/sky_photo.dart.
#nullable disable
namespace Worldloom.Features.Sky.Presentation;


/// <summary>
/// `--foto-cielo &lt;carpeta&gt;` (`lighting.md`, «Sol de verdad y estrellas»):
/// con `--prueba`, pone la hora y mira al cielo desde el viajero. Saca
/// `sol_manana` (sol a media altura), `sol_atardecer` (sol a ~3° del
/// horizonte), `sol_ocaso` (tocándolo), `noche_estrellas` (alto, lejos de
/// la luna), `noche_luna`, y el prado de noche desde atrás del viajero
/// sin antorcha (`noche_prado`) y con ella (`noche_antorcha`), y anota en `medidas.txt` la altura del sol y
/// los ms de raster de cada una. Con `--sin-sol --sin-estrellas`, lo
/// mismo sin ellos (para comparar fotos y ms). Como `--foto-rocas`: el
/// nombre de cada vista va a `estado.txt` y un script de afuera saca la
/// captura.
/// </summary>
public partial class SkyPhoto
{
    /// <summary>Carpeta de las fotos (null: apagado).</summary>
    public static string Dir;
    /// <summary>
    /// Tiempo que la vista se queda quieta después de pedir la foto (s): la
    /// captura de afuera llega ~0,2 s tarde, y si la vista siguiente ya
    /// había cambiado la hora o la antorcha, salía en la foto anterior.
    /// </summary>
    public const double Hold = 1.2;
    /// <summary>(nombre, hora inicial, altura del sol buscada o null, mirar a).</summary>
    public static readonly DartList<(string, double, double?, string)> _sky = DartList<(string, double, double?, string)>.Unmodifiable(new (string, double, double?, string)[]
    {
        ("sol_manana", 9.5, (double?)(null), "sol"),
        ("sol_atardecer", 16.5, 0.05, "sol"),
        ("sol_ocaso", 16.5, 0.0, "sol"),
        ("noche_estrellas", 23.5, (double?)(null), "cielo"),
        ("noche_luna", 23.5, (double?)(null), "luna"),
        ("noche_prado", 23.5, (double?)(null), "viajero"),
        ("noche_antorcha", 23.5, (double?)(null), "antorcha"),
        ("noche_valle", 23.5, (double?)(null), "valle"),
    });
    /// <summary>
    /// `WL_CIELO=subida`: en vez del cielo, la cámara sube derecho desde el
    /// suelo hasta pasar la capa de nubes (`clouds.md` §14), una foto por
    /// escalón, mirando al horizonte del lado contrario al sol.
    /// </summary>
    public static readonly bool Climb = DartPlatform.Environment["WL_CIELO"] == "subida";
    /// <summary>
    /// `WL_CIELO=vuelo`: la misma subida pero seguida, como volando (sube
    /// 12 u/s y avanza 10 u/s), con una foto cada 0,6 s: lo que se corta
    /// en movimiento se ve de una foto a la siguiente.
    /// </summary>
    public static readonly bool Flight = DartPlatform.Environment["WL_CIELO"] == "vuelo";
    public const long ClimbSteps = 24;
    public static readonly DartList<(string, double, double?, string)> _views = Climb ? (DartList<(string, double, double?, string)>)(D.Build(new DartList<(string, double, object, string)>(), l1_ =>
    {
        for (long i = 0; i < ClimbSteps; i++)
        {
            l1_.Add(($"subida_{DartString.PadLeft(D.S(i), 2L, "0")}", 11.0, (object)null, "subida"));
        }
    }).Cast<(string, double, double?, string)>()) : (DartList<(string, double, double?, string)>)(_sky);
    public readonly WorldGame Game;
    public double _clock = 0.0;
    public bool _hooked = false;
    public bool _done = false;
    public Vector3 _look;
    public long _view = 0;
    public double _since = 0.0;
    public double _hour = 0.0;
    public DartList<double> _ms;
    public double _holding = 0.0;
    public double _flyT = -1.0;
    public double _flyShot = 0.0;
    public bool _flyDone = false;
    public long _flyN = 0;
    public Vector3 _flyFrom;
    public Vector3 _climbDir;
    /// <summary>Ojo para mirar al viajero desde atrás y arriba (null: desde él).</summary>
    public Vector3 _eye;

    public SkyPhoto(WorldGame game)
    {
        this.Game = game;
    }

    /// <summary>
    /// Alto de la cámara en el escalón [i] de la subida: de 2 u sobre el
    /// suelo hasta 60 u sobre el tope de la capa.
    /// </summary>
    public double _climbHeight(long i, double ground)
    {
        var f = Game.CloudField;
        double top = ((f is { } t2_ ? ((double?)t2_.OuterRadius) : default(double?)) ?? (ground + 200L)) + 60L;
        double k = (double)i / (ClimbSteps - 1);
        return ground + 2L + (top - ground - 2L) * k;
    }

    public void Tick(double dt)
    {
        if (_done)
        {
            return;
        }
        // El reloj corre desde que terminó la carga: con la carga lenta, la
        // primera foto salía en la pantalla de carga.
        if (Game.PlanetLoading)
        {
            return;
        }
        _clock += dt;
        if (!_hooked)
        {
            _hooked = true;
            SchedulerBinding.Instance.AddTimingsCallback(_onTimings);
            System.Action<double> previous = Game.OnBuildFrame;
            Game.OnBuildFrame = (double dt2) =>
            {
                if (previous is { } t3_) t3_(dt2);
                var look = _look;
                if (look is not null)
                {
                    var up2 = Game.LocalState.Active.Position.Normalized();
                    var eye = _eye ?? (Game.LocalState.Active.Position + (up2 * 1.8));
                    Game.FollowOverride(eye, look, 1.0);
                }
            };
        }
        if (_clock < 12L)
        {
            return;
        }
        if (Flight)
        {
            _flightTick(dt);
            return;
        }
        if (_view >= _views.Length)
        {
            return;
        }
        if (_holding > 0L)
        {
            _holding -= dt;
            if (_holding > 0L)
            {
                return;
            }
            _view++;
            _since = 0.0;
            if (_view >= _views.Length)
            {
                DartFuture.Delayed(new DartDuration(seconds: 2L), () => _finish());
            }
            return;
        }
        var (name, startHour, target, aim) = _views[_view];
        var up = Game.LocalState.Active.Position.Normalized();
        if (_since == 0)
        {
            _hour = startHour;
            Game.SetHour(_hour);
        }
        _since += dt;
        var sun = Game.SunDirection.Normalized();
        double h = sun.Dot(up);
        // Busca la hora en que el sol queda a la altura pedida (bajando).
        if ((target is not null) && h > target.Value + 0.004 && _since < 20L)
        {
            _hour = D.Mod((_hour + 0.02), 24L);
            Game.SetHour(_hour);
            return;
        }
        var pos = Game.LocalState.Active.Position;
        bool onPlayer = (aim == "viajero") || (aim == "antorcha");
        CampController.PhotoTorch = onPlayer ? (bool?)(aim == "antorcha") : (bool?)(null);
        if (aim == "subida")
        {
            // Del lado contrario al sol, apenas bajo el horizonte; el mismo
            // rumbo en toda la subida.
            var dir = (_climbDir ??= ((System.Func<Vector3>)(() =>
            {
                var away = (-sun) - (up * (-sun).Dot(up));
                if (away.Length2 < 1e-6)
                {
                    away = Vector3.Create(1.0, 0.0, 0.0) - (up * up.X);
                }
                return away.Normalized();
            }))());
            _eye = up * _climbHeight(_view, pos.Length);
            _look = (dir - (up * 0.12)).Normalized();
        }
        else if (aim == "valle")
        {
            // Desde 20 u de alto hacia la luna, algo hacia abajo: lomas y
            // árboles recortados contra el cielo y la neblina en lo bajo.
            var toMoon = (-sun) - (up * (-sun).Dot(up));
            if (toMoon.Length2 < 1e-6)
            {
                toMoon = Vector3.Create(1.0, 0.0, 0.0) - (up * up.X);
            }
            toMoon.Normalize();
            _eye = pos + (up * 20.0);
            _look = (toMoon - (up * 0.15)).Normalized();
        }
        else if (onPlayer)
        {
            // Atrás y arriba del viajero, del lado contrario a la luna: el
            // prado iluminado solo por la luna (o por la antorcha).
            var back = sun - (up * sun.Dot(up));
            if (back.Length2 < 1e-6)
            {
                back = Vector3.Create(1.0, 0.0, 0.0) - (up * up.X);
            }
            back.Normalize();
            _eye = pos + (back * 2.6) + (up * 1.3);
            _look = (pos + (up * 0.1) - _eye).Normalized();
        }
        else
        {
            _eye = null;
            _look = ((Vector3)(aim switch
            {
                "sol" => sun,
                "luna" => -sun,
                _ => _skyAway(up, -sun),
            }));
        }
        bool settle = (target is not null) ? _since > 3L && _searchDone(h, target.Value) : _since > 4L;
        if (_since > 2L && (_ms is null))
        {
            _ms = new DartList<double>();
        }
        if (!settle)
        {
            return;
        }
        _log(name, h);
        _write(name);
        _holding = Hold;
    }

    public void _flightTick(double dt)
    {
        if (_flyDone)
        {
            return;
        }
        var pos = Game.LocalState.Active.Position;
        var up = (_flyFrom ?? pos).Normalized();
        if (_flyT < 0L)
        {
            Game.SetHour(11.0);
            _flyFrom = pos.Clone();
            _flyT = 0.0;
            _ms = new DartList<double>();
        }
        _flyT += dt;
        var sun = Game.SunDirection.Normalized();
        var dir = (_climbDir ??= ((System.Func<Vector3>)(() =>
        {
            var away = (-sun) - (up * (-sun).Dot(up));
            if (away.Length2 < 1e-6)
            {
                away = Vector3.Create(1.0, 0.0, 0.0) - (up * up.X);
            }
            return away.Normalized();
        }))());
        // 3 s quieto abajo (que cargue), después la subida.
        double t = D.Clamp((double)(_flyT - 3L), 0.0, 1e9);
        double top = ((Game.CloudField is { } t5_ ? ((double?)t5_.OuterRadius) : default(double?)) ?? (pos.Length + 200L)) + 80L;
        double h = System.Math.Min(_flyFrom.Length + 2L + 12L * t, top);
        var ahead = _flyFrom.Normalized() + (dir * ((10L * t) / pos.Length));
        _eye = ahead.Normalized() * h;
        _look = (dir - (up * 0.12)).Normalized();
        if (_flyT > 3L && _flyT - _flyShot >= 0.6)
        {
            _flyShot = _flyT;
            _write($"vuelo_{DartString.PadLeft(D.S((_flyN++)), 2L, "0")}");
        }
        if (h >= top && _flyT > 6L)
        {
            _log("vuelo", 0.0);
            _flyDone = true;
            DartFuture.Delayed(new DartDuration(seconds: 2L), () => _finish());
        }
    }

    public bool _searchDone(double h, double target)
    {
        return h <= target + 0.004;
    }

    /// <summary>Alto en el cielo y lejos de la luna (para ver las estrellas).</summary>
    public Vector3 _skyAway(Vector3 up, Vector3 moon)
    {
        var side = moon - (up * moon.Dot(up));
        if (side.Length2 < 1e-6)
        {
            side = Vector3.Create(1.0, 0.0, 0.0) - (up * up.X);
        }
        side.Normalize();
        return ((up * 0.8) - (side * 0.6)).Normalized();
    }

    public void _finish()
    {
        _done = true;
        _look = null;
        _eye = null;
        CampController.PhotoTorch = null;
        Game.FollowOverride(null, null, 0.0);
        _write("fin");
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

    public void _log(string name, double sunHeight)
    {
        var ms = _ms;
        _ms = null;
        var hour = D.ToStringAsFixed(_hour, 2L);
        var sun = D.ToStringAsFixed(sunHeight, 3L);
        if ((ms is null) || ms.IsEmpty)
        {
            _note($"{name} · hora {hour} · sol {sun}");
            return;
        }
        ms.Sort();
        double avg = ms.Reduce((double a, double b) => a + b) / ms.Length;
        double p95 = ms[D.Clamp(D.Floor((ms.Length * 0.95)), 0L, ms.Length - 1)];
        _note(($"{name} · hora {hour} · sol {sun} · raster {D.ToStringAsFixed(avg, 2L)} " + $"ms (p95 {D.ToStringAsFixed(p95, 2L)}) · {ms.Length} cuadros"));
    }

    public void _note(string line)
    {
        var d = Dir;
        if (d is null)
        {
            return;
        }
        try
        {
            new DartFile($"{d}{DartPlatform.PathSeparator}medidas.txt").WriteAsStringSync($"{line}\n", mode: DartFileMode.Append);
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
