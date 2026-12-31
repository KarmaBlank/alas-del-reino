// Traducido de features/sky/presentation/cloud_photo.dart.
#nullable disable
namespace Worldloom.Features.Sky.Presentation;


/// <summary>
/// `--foto-nubes &lt;carpeta&gt;` (`clouds.md` §13.1): con `--prueba`, busca
/// cerca del inicio un cerro que entre en la capa de nubes y al que le
/// llegue una nube en los próximos segundos, pone la cámara de costado
/// (la nube cruza de lado a lado) y saca tres fotos seguidas, cada 6 s
/// (la nube avanza ~20 u entre una y otra). Después, una de lejos y otra
/// mirando hacia arriba a la capa alta. Como `--foto-rocas`: escribe el
/// nombre de cada vista en `estado.txt` para que un script de afuera
/// saque la captura y anota los ms de raster en `medidas.txt`.
/// </summary>
public partial class CloudPhoto
{
    /// <summary>Carpeta de las fotos (null: apagado).</summary>
    public static string Dir;
    /// <summary>Vistas: nombre y segundos desde que se puso la cámara del cerro.</summary>
    /// <summary>`WL_DENTRO=1`: solo las de adentro de una nube.</summary>
    public static readonly DartList<(string, double)> _views = (System.Environment.GetEnvironmentVariable("WL_DENTRO") == "1") ? DartList<(string, double)>.Unmodifiable(new (string, double)[] { ("dentro_luz", 4.0), ("dentro_costado", 7.0), ("dentro_sombra", 10.0) }) : DartList<(string, double)>.Unmodifiable(new (string, double)[]
    {
        ("monte_0", 22.0),
        ("monte_1", 28.0),
        ("monte_2", 34.0),
        ("monte_lejos", 46.0),
        ("capa_alta", 58.0),
        // Adentro de una nube (§16.11): a la luz, de costado y en contra.
        ("dentro_luz", 62.0),
        ("dentro_costado", 65.0),
        ("dentro_sombra", 68.0),
    });
    public readonly WorldGame Game;
    public double _clock = 0.0;
    public double _startAt = -1.0;
    public long _view = 0;
    public bool _hooked = false;
    public bool _done = false;
    public Vector3 _eye;
    public Vector3 _look;
    public Vector3 _peak;
    public Vector3 _side;
    public DartList<double> _ms;
    public string _found = "";

    public CloudPhoto(WorldGame game)
    {
        this.Game = game;
    }

    public void Tick(double dt)
    {
        if (_done)
        {
            return;
        }
        _clock += dt;
        if (!_hooked)
        {
            _hooked = true;
            SchedulerBinding.Instance.AddTimingsCallback(_onTimings);
            // La cámara libre después de la construcción (que la apaga cada
            // cuadro).
            System.Action<double> previous = Game.OnBuildFrame;
            Game.OnBuildFrame = (double dt2) =>
            {
                if (previous is { } t1_) t1_(dt2);
                var eye = _eye;
                if (eye is not null)
                {
                    // Adentro, la cámara viaja con la nube.
                    if (_heart is not null) eye = _heart - (CloudField.Wind * (Game.WorldTime - _heartAt));
                    Game.FollowOverride(eye, D.Also((_look - (_heart ?? eye)), o2_ => { o2_.Normalize(); }), 1.0);
                }
            };
        }
        if (_startAt < 0L)
        {
            // Espera a que el mundo cargue alrededor.
            if (_clock < 12L)
            {
                return;
            }
            var @field = Game.CloudField;
            if ((@field is null) || (!_findPeak(@field)))
            {
                _note($"sin cerro: {_found}");
                _finish();
                return;
            }
            _note(_found);
            _startAt = _clock;
            _place(_views[0].Item1);
            return;
        }
        if (_view >= _views.Length)
        {
            return;
        }
        var (name, at) = _views[_view];
        double t = _clock - _startAt;
        if (t > at - 3L && (_ms is null))
        {
            _ms = new DartList<double>();
        }
        if (t < at)
        {
            return;
        }
        _log(name);
        _write(name);
        _view++;
        if (_view >= _views.Length)
        {
            // Deja 2 s para la última captura.
            DartFuture.Delayed(new DartDuration(seconds: 2L), () => _finish());
            return;
        }
        _place(_views[_view].Item1);
    }

    public void _finish()
    {
        _done = true;
        _eye = null;
        Game.FollowOverride(null, null, 0.0);
        _write("fin");
    }

    /// <summary>Pone la cámara para la vista [name].</summary>
    public void _place(string name)
    {
        var peak = _peak;
        var side = _side;
        var up = peak.Normalized();
        switch (name)
        {
            case "monte_lejos":
                _eye = _over(peak + (side * 330.0), peak.Length - 4L);
                _look = peak;
                break;
            case "capa_alta":
                // Desde la cima del cerro hacia arriba, de costado al sol: la
                // capa baja abajo y la alta encima.
                _eye = _over(peak - (side * 40.0), peak.Length + 30L);
                _look = _eye + (up * 400.0) + (side * 300.0);
                break;
            case "dentro_luz":
            case "dentro_costado":
            case "dentro_sombra":
                _heart = null;
                _findHeart(peak);
                if (_heart is null) break;
                _heartAt = Game.WorldTime;
                _eye = _heart.Clone();
                var sun = Game.SunDirection;
                var flat = (sun - (up * sun.Dot(up))).Normalized();
                // De noche la luz es la de la luna, del otro lado del cielo.
                var light = sun.Dot(up) > 0.0 ? flat : flat * -1.0;
                _look = _eye + ((name == "dentro_luz") ? (light + (up * 0.35)) : (name == "dentro_costado") ? up.Cross(light) : (light * -1.0)) * 100.0;
                break;
            default:
                _eye = _over(peak + (side * 150.0), peak.Length - 6L);
                _look = peak - (up * 8.0);
                break;
        }
    }

    public Vector3 _heart;
    public double _heartAt;
    /// <summary>El lugar con más nube cerca de [from], a la altura de la capa.</summary>
    public void _findHeart(Vector3 from)
    {
        var rng = new DartRandom(7);
        double best = 0.3;
        for (long i = 0; i < 6000; i++)
        {
            var d = Vector3.Create(rng.NextDouble() - 0.5, rng.NextDouble() - 0.5, rng.NextDouble() - 0.5) * 2600.0;
            var dir = (from + d).Normalized();
            double radius = Game.CloudField.SeaRadius + Game.CloudField.Bottom + 25.0 + rng.NextDouble() * 60.0;
            if (Game.FlightWorld.FloorRadius(dir) > radius - 10.0) continue;
            double c = Game.CloudAt(dir * radius);
            if (c > best) { best = c; _heart = dir * radius; }
        }
        _note($"corazón de nube: {D.ToStringAsFixed(best, 2L)}");
    }

    /// <summary>[p] llevado a [radius] del centro, nunca bajo el suelo.</summary>
    public Vector3 _over(Vector3 p, double radius)
    {
        var dir = p.Normalized();
        double floor = Game.FlightWorld.FloorRadius(dir);
        return dir * System.Math.Max(radius, floor + 4L);
    }

    /// <summary>
    /// Busca el cerro: cima dentro de la capa (60–165 u sobre el mar) a
    /// menos de 3 km, la que tenga más nube cruzándola entre los segundos
    /// 20 y 36 desde ahora (si ninguna, la más alta); la cámara de costado
    /// al viento con vista libre.
    /// </summary>
    public bool _findPeak(CloudField @field)
    {
        var world = Game.FlightWorld;
        double sea = world.SeaRadius;
        var here = Game.CameraPosition;
        var up = here.Normalized();
        var east = up.Cross(Vector3.Create(0.0, 1.0, 0.0));
        if (east.Length2 < 1e-6)
        {
            east = up.Cross(Vector3.Create(1.0, 0.0, 0.0));
        }
        east.Normalize();
        var north = up.Cross(east);
        north.Normalize();
        double now = Game.WorldTime;
        var wind = CloudField.Wind - (up * CloudField.Wind.Dot(up));
        if (wind.Length2 < 1e-8)
        {
            return false;
        }
        wind.Normalize();
        Vector3 best = default;
        Vector3 bestSide = default;
        double bestScore = -1.0;
        long peaks = 0;
        const double step = 60.0;
        const double reach = 3000.0;
        for (double x = -reach; x <= reach; x += step)
        {
            for (double y = -reach; y <= reach; y += step)
            {
                var dir = (here + (east * x) + (north * y)).Normalized();
                double r = world.FloorRadius(dir);
                double h = r - sea;
                if (h < 60L || h > 165L || world.IsWater(dir))
                {
                    continue;
                }
                // Cima: más alta que lo que la rodea a 40 u.
                var top = dir * r;
                bool isPeak = true;
                for (long k = 0; k < 6 && isPeak; k++)
                {
                    double a = ((double)k / 6) * 2L * System.Math.PI;
                    var p = top + (east * (40L * System.Math.Cos(a))) + (north * (40L * System.Math.Sin(a)));
                    if (world.FloorRadius(p.Normalized()) > r)
                    {
                        isPeak = false;
                    }
                }
                if (!isPeak)
                {
                    continue;
                }
                peaks++;
                // ¿Le llega una nube? La nube corre con el viento: lo que hay en
                // la cima al tiempo t es la densidad en ese punto a ese t.
                // Sin nube, gana la cima más alta (puntaje bajo, menor que 0,01).
                double score = h * 1e-5;
                for (double dt = 20.0; dt <= 36L; dt += 4L)
                {
                    foreach (double lift in DartList<double>.Of(new double[] { -12.0, -4.0, 6.0 }))
                    {
                        score += @field.Density(top + (dir * lift), now + dt);
                    }
                }
                if (score <= bestScore)
                {
                    continue;
                }
                // De costado al viento, del lado con vista libre.
                var side = wind.Cross(dir);
                side.Normalize();
                foreach (var s in DartList<Vector3>.Of(new Vector3[] { side, -side }))
                {
                    var eye = _over(top + (s * 150.0), r - 6L);
                    if (_clear(eye, top - (dir * 8.0)))
                    {
                        best = top;
                        bestSide = s;
                        bestScore = score;
                        break;
                    }
                }
            }
        }
        if (best is null)
        {
            _found = ($"{peaks} cimas en la capa a menos de 3 km, ninguna con vista " + "libre");
            return false;
        }
        _peak = best;
        _side = bestSide;
        _found = ($"{peaks} cimas en la capa; cerro a " + $"{D.ToStringAsFixed((best - here).Length, 0L)} u, cima " + $"{D.ToStringAsFixed((best.Length - sea), 0L)} u sobre el mar, nube " + $"{D.ToStringAsFixed(bestScore, 2L)}");
        return true;
    }

    /// <summary>Nada del suelo entre [a] y [b] (muestreando la recta).</summary>
    public bool _clear(Vector3 a, Vector3 b)
    {
        for (long i = 1; i < 24; i++)
        {
            var p = a + ((b - a) * ((double)i / 24));
            if (Game.FlightWorld.FloorRadius(p.Normalized()) > p.Length + 1L)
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
        if ((ms is null) || ms.IsEmpty)
        {
            return;
        }
        ms.Sort();
        double avg = ms.Reduce((double a, double b) => a + b) / ms.Length;
        double p95 = ms[D.Clamp(D.Floor((ms.Length * 0.95)), 0L, ms.Length - 1)];
        _note(($"{name} · raster {D.ToStringAsFixed(avg, 2L)} ms (p95 " + $"{D.ToStringAsFixed(p95, 2L)}) · {ms.Length} cuadros"));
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
