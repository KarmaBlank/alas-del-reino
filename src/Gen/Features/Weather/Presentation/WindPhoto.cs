// Traducido de features/weather/presentation/wind_photo.dart.
#nullable disable
namespace Worldloom.Features.Weather.Presentation;


/// <summary>
/// `--foto-rafaga &lt;carpeta&gt;` (`clima.md` §11.5): con `--prueba`, fija el
/// viento (el de `WL_VIENTO` o «ventoso»), pone la cámara baja sobre el
/// prado mirando a favor del viento y espera la próxima ráfaga fuerte que
/// pase por delante. Saca `rafaga_antes`, `rafaga_llega`, `rafaga_cumbre`,
/// `rafaga_pasa` y `rafaga_despues`, más una secuencia `seq_NN` cada
/// 0,6 s alrededor de la cumbre (para ver el movimiento). En calma
/// (fondo &lt; 0,2) saca solo la secuencia `calma_NN`. Anota en
/// `medidas.txt` la ráfaga y los ms de raster. Después (§11.7): `pradera_NN`
/// (el prado de costado al viento, cada 0,5 s: las olas que pasan),
/// `arbol_NN` (el árbol más cercano de costado) e `hilos_NN` (junto al
/// viajero, para ver los hilos de viento). Como `--foto-rocas`: el nombre de cada vista va a
/// `estado.txt` y un script de afuera saca la captura.
/// </summary>
public partial class WindPhoto
{
    /// <summary>Carpeta de las fotos (null: apagado).</summary>
    public static string Dir;
    /// <summary>El viento de fondo de las fotos si `WL_VIENTO` no dice otro.</summary>
    public const double DefaultBase = 0.65;
    /// <summary>Separación de los cuadros de la secuencia (s).</summary>
    public const double SeqStep = 0.6;
    public double? _base;
    public readonly WorldGame Game;
    public double _clock = 0.0;
    public bool _hooked = false;
    public bool _done = false;
    public Vector3 _eye;
    public Vector3 _look;
    public Vector3 _dir;
    public readonly DartList<(string, double)> _shots = new DartList<(string, double)>();
    /// <summary>Cámara propia de algunas vistas (desde 1,5 s antes).</summary>
    public readonly DartMap<string, (Vector3, Vector3)> _cams = new DartMap<string, (Vector3, Vector3)>();
    public System.Action<double> _hook;
    /// <summary>Los árboles cerca (arma sus parches en otro hilo: se pide antes).</summary>
    public SceneryTreeSource _trees;
    public long _shot = 0;
    public DartList<double> _ms;

    public WindPhoto(WorldGame game)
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
        var weather = Game.Weather;
        if (!_hooked)
        {
            _hooked = true;
            SchedulerBinding.Instance.AddTimingsCallback(_onTimings);
        }
        // Otro sistema puede cambiar el gancho al arrancar: se vuelve a poner.
        if ((_hook is null) || (!D.Identical(Game.OnBuildFrame, _hook)))
        {
            System.Action<double> previous = Game.OnBuildFrame;
            _hook = (double dt2) =>
            {
                if (previous is { } t1_) t1_(dt2);
                var eye = _eye;
                if (eye is not null)
                {
                    Game.FollowOverride(eye, D.Also((_look - eye), o2_ => { o2_.Normalize(); }), 1.0);
                }
            };
            Game.OnBuildFrame = _hook;
        }
        if (weather is null)
        {
            return;
        }
        double @base = (_base ??= weather.WindBaseOverride ?? DefaultBase);
        weather.WindBaseOverride = @base;
        if (_shots.IsEmpty)
        {
            if (_clock > 5L)
            {
                var src = (_trees ??= new SceneryTreeSource(Game.FlightWorld.Sampler));
                _ = src.Near(Game.LocalState.Active.Position, 140.0).Length;
            }
            if (_clock < 25L)
            {
                return;
            }
            // En 3.ª persona (la cámara de las fotos no manda en 1.ª).
            if (Game.FirstPersonAmount > 0.01)
            {
                Game.Zoom(40.0);
                return;
            }
            _plan(weather.Seed, @base);
            if (_shots.IsNotEmpty)
            {
                _planMore();
            }
            if (_shots.IsEmpty)
            {
                _note("sin ráfaga en los próximos 3 min");
                _finish();
            }
            return;
        }
        double now = Game.WorldTime;
        if (_shot >= _shots.Length)
        {
            return;
        }
        var (name, at) = _shots[_shot];
        // Las hojas en el suelo (`clima.md` §11.6): mirando abajo, a favor
        // del viento.
        var dir = _dir;
        (Vector3, Vector3)? cam = _cams.Get(name);
        if ((cam is not null) && now > at - 1.5)
        {
            _eye = cam.Value.Item1;
            _look = cam.Value.Item2;
        }
        else if ((name == "hojas_suelo") && now > at - 1.5 && (dir is not null))
        {
            var p = Game.LocalState.Active.Position;
            var up = p.Normalized();
            _eye = p - (dir * 0.45) + (up * 0.55);
            _look = p + (dir * 0.5);
        }
        if (now > at - 2L && (_ms is null))
        {
            _ms = new DartList<double>();
        }
        if (now < at)
        {
            return;
        }
        _log(name);
        _write(name);
        _shot++;
        if (_shot >= _shots.Length)
        {
            DartFuture.Delayed(new DartDuration(seconds: 2L), () => _finish());
        }
    }

    /// <summary>La cámara y la próxima ráfaga que pasa por donde mira.</summary>
    public void _plan(long seed, double @base)
    {
        var player = Game.LocalState.Active.Position;
        var up = player.Normalized();
        var dir = WindField.Direction - (up * WindField.Direction.Dot(up));
        if (dir.Length2 < 1e-8)
        {
            return;
        }
        dir.Normalize();
        _dir = dir.Clone();
        var world = Game.FlightWorld;
        Vector3 over(Vector3 p, double high)
        {
            var d = p.Normalized();
            return d * (world.FloorRadius(d) + high);
        }
        _eye = over(player - (dir * 3.0), 0.9);
        _look = over(player + (dir * 9.0), 0.1);
        // El punto donde se mira la ráfaga: un poco delante del viajero.
        var spot = over(player + (dir * 4.0), 0.0);
        double now = Game.WorldTime;
        if (@base < 0.2)
        {
            for (long i = 0; i < 12; i++)
            {
                _shots.Add(($"calma_{DartString.PadLeft($"{i}", 2L, "0")}", now + 5L + i * SeqStep));
            }
            _note($"calma (fondo {D.S(@base)}): secuencia de 12 cuadros cada {D.S(SeqStep)} s");
            return;
        }
        double? start = default;
        double? peakAt = default;
        double? end = default;
        double peak = 0.0;
        for (double t = now + 8L; t < now + 180L; t += 0.1)
        {
            double g = WindField.GustAt(spot, t, @base, seed: seed);
            if (start is null)
            {
                if (g > 0.05)
                {
                    start = t;
                }
                continue;
            }
            if (g > peak)
            {
                peak = g;
                peakAt = t;
            }
            if (g < 0.05)
            {
                end = t;
                if (peak < 0.35)
                {
                    // Floja: a buscar la siguiente.
                    start = null;
                    peak = 0.0;
                    continue;
                }
                break;
            }
        }
        if ((start is null) || (peakAt is null) || (end is null))
        {
            return;
        }
        var o3_ = _shots;
        o3_.Add(("rafaga_antes", start.Value - 3L));
        o3_.Add(("rafaga_llega", start.Value + (peakAt.Value - start.Value) * 0.5));
        o3_.Add(("rafaga_cumbre", peakAt.Value));
        o3_.Add(("rafaga_pasa", peakAt.Value + (end.Value - peakAt.Value) * 0.6));
        o3_.Add(("rafaga_despues", end.Value + 3L));
        o3_.Add(("hojas_suelo", end.Value + 9L));
        for (long i = 0; i < 13; i++)
        {
            _shots.Add(($"seq_{DartString.PadLeft($"{i}", 2L, "0")}", peakAt.Value - 3.6 + i * SeqStep + 0.05));
        }
        _shots.Sort(((string, double) a, (string, double) b) => D.Compare(a.Item2, b.Item2));
        // Cuánto giraba la fase del temblor de hojas de antes (eaf5bf2:
        // sin(time·(2,7 + 4·ráfaga))) contra el de ahora (2,7 rad/s fijo).
        double spin = 0.0;
        for (double t = start.Value; t < end.Value; t += 0.05)
        {
            double g0 = WindField.GustAt(spot, t, @base, seed: seed);
            double g1 = WindField.GustAt(spot, t + 0.05, @base, seed: seed);
            double rate = (t + 0.05) * (2.7 + 4L * g1) - t * (2.7 + 4L * g0);
            spin = ((System.Math.Abs(rate) / 0.05) > spin) ? System.Math.Abs(rate) / 0.05 : spin;
        }
        _note(($"temblor de hojas: antes hasta {D.ToStringAsFixed(spin, 0L)} rad/s " + $"(reloj {D.ToStringAsFixed(now, 0L)} s), ahora 2,7 rad/s fijos"));
        _note(($"ráfaga de {D.ToStringAsFixed(peak, 2L)}, " + $"{D.ToStringAsFixed((end.Value - start.Value), 1L)} s, en " + $"{D.ToStringAsFixed((start.Value - now), 0L)} s (fondo {D.S(@base)})"));
    }

    /// <summary>
    /// Las vistas de §11.7 después de las de la ráfaga: el prado, un árbol y
    /// los hilos de viento.
    /// </summary>
    public void _planMore()
    {
        var dir = _dir;
        if (dir is null)
        {
            return;
        }
        var world = Game.FlightWorld;
        Vector3 over(Vector3 p, double high)
        {
            var d = p.Normalized();
            return d * (world.FloorRadius(d) + high);
        }
        var player = Game.LocalState.Active.Position;
        var up = player.Normalized();
        var side = up.Cross(dir);
        side.Normalize();
        double t = (((string, double))(object)_shots.Last).Item2 + 4L;
        // El prado de costado: las olas cruzan la foto.
        var pEye = over(player - (side * 3.0), 1.6);
        var pLook = over(player + (side * 16.0) + (dir * 2.0), 0.1);
        for (long i = 0; i < 16; i++)
        {
            var name = $"pradera_{DartString.PadLeft($"{i}", 2L, "0")}";
            _shots.Add((name, t + i * 0.5));
            _cams[name] = (pEye, pLook);
        }
        t += 16L * 0.5 + 3L;
        // El árbol más cercano (de ≥ 5 u), de costado al viento.
        ResourceNode best = default;
        var src = (_trees ??= new SceneryTreeSource(world.Sampler));
        foreach (var n in src.Near(player, 140.0))
        {
            if ((n.Kind != NodeKind.Tree) || n.Height < 5L)
            {
                continue;
            }
            if (world.IsWater(n.Base.Normalized()))
            {
                continue;
            }
            if ((best is null) || n.Base.DistanceToSquared(player) < best.Base.DistanceToSquared(player))
            {
                best = n;
            }
        }
        if (best is not null)
        {
            double h = best.Height * best.Scale;
            var tSide = best.Up.Cross(dir);
            tSide.Normalize();
            var eye = over(best.Base - (tSide * (h * 0.9 + 3L)), h * 0.35);
            var look = best.Base + (best.Up * (h * 0.55));
            for (long i = 0; i < 12; i++)
            {
                var name = $"arbol_{DartString.PadLeft($"{i}", 2L, "0")}";
                _shots.Add((name, t + i * 0.5));
                _cams[name] = (eye, look);
            }
            _note(($"árbol de {D.ToStringAsFixed(h, 1L)} u a " + $"{D.ToStringAsFixed(best.Base.DistanceTo(player), 0L)} u"));
            t += 12L * 0.5 + 3L;
        }
        else
        {
            _note("sin árbol a < 140 u");
        }
        // Los hilos de viento: junto al viajero, mirando a favor del viento.
        var hEye = over(player - (dir * 2.2) - (side * 0.8), 0.55);
        var hLook = over(player + (dir * 3.0), 0.35);
        for (long i = 0; i < 16; i++)
        {
            var name = $"hilos_{DartString.PadLeft($"{i}", 2L, "0")}";
            _shots.Add((name, t + i * 0.5));
            _cams[name] = (hEye, hLook);
        }
    }

    public void _finish()
    {
        _done = true;
        _eye = null;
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
        var leaves = (Game.Leaves is { } t4_ ? t4_.Census : default(string));
        _note(($"{name} · raster {D.ToStringAsFixed(avg, 2L)} ms (p95 " + $"{D.ToStringAsFixed(p95, 2L)}) · {ms.Length} cuadros" + $"{((leaves is null) ? "" : $" · hojas: {leaves}")}"));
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
