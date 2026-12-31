// Traducido de features/planet/presentation/olas_photo.dart.
#nullable disable
namespace Worldloom.Features.Planet.Presentation;


/// <summary>
/// `--foto-olas &lt;carpeta&gt;` (`water.md` §19.3): con `--prueba`, busca mar
/// abierto y lo fotografía en cada etapa de las olas ([SeaWaves.stage])
/// desde los mismos lugares. Cada foto se anuncia en `estado.txt`; el lugar
/// y las alturas van a `medidas.txt`. Al final prende y apaga las olas cada
/// 3 s para medir su costo (`costo.txt`).
/// </summary>
public partial class OlasPhoto
{
    /// <summary>Carpeta de las fotos (null: apagado). La pone `main.dart`.</summary>
    public static string Dir;
    public static OlasPhoto _run;
    /// <summary>Con `WL_CLIMA=tormenta` se deja el cielo del temporal.</summary>
    public static readonly bool _storm = DartPlatform.Environment["WL_CLIMA"] == "tormenta";
    public static readonly DartList<long> _stages = System.Environment.GetEnvironmentVariable("WL_ETAPA") is { } only ? DartList<long>.Of(new long[] { long.Parse(only) }) : DartList<long>.Unmodifiable(new long[] { 0L, 1L, 2L, 3L });
    public static readonly DartList<(string, double)> _views = DartList<(string, double)>.Unmodifiable(new (string, double)[]
    {
        ("ras", 10.0),
        ("frente", 10.0),
        ("alto", 10.0),
        ("contraluz", 16.5),
        ("lejos", 10.0),
        ("costa_llegada", 10.0),
        ("costa", 10.0),
        ("costa_tierra", 10.0),
    });
    public double _clock = 0.0;
    public double _at = 0.0;
    public long _phase = 0;
    public System.Action<double> _hook;
    public Vector3 _eye;
    public Vector3 _look;
    public Vector3 _sea;
    public long _shown = -1;
    public long _turn = -1;
    public long _logged = -1;
    public (Vector3, Vector3)? _coast;
    public string _last;

    public struct CtorPrivate { }
    public OlasPhoto(CtorPrivate _)
    {
    }

    public static void Start()
    {
        if ((Dir is null) || (_run is not null))
        {
            return;
        }
        var run = _run = new OlasPhoto(default(OlasPhoto.CtorPrivate));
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
        if (((bool)(object)camp.HudVisible.Value))
        {
            camp.HudVisible.Value = false;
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
                if (_clock < 12L || game.LocalState.Mounted)
                {
                    return true;
                }
                _sea = _openSea(game, game.LocalState.Rider.Position.Normalized());
                if (_sea is null)
                {
                    _log("No encontré mar abierto.");
                    _write("estado.txt", "fin");
                    return false;
                }
                _log($"Mar abierto: hondura {D.ToStringAsFixed(_depth(game, _sea), 1L)} u.");
                // Con poca nube: su reflejo gris tapaba la forma de las olas.
                if (!_storm)
                {
                    WeatherRig.PhotoCoverage = 0.0;
                }
                game.SetHour(10.0);
                _next(1L);
                break;
            case 1:
                // Llegar: que se arme el lugar.
                _aim(game, "alto");
                if (t > (_storm ? 24L : ((System.Environment.GetEnvironmentVariable("WL_ETAPA") is null) ? 14L : 6L)))
                {
                    _next(2L);
                }
                break;
            case 2:
                const double each = 2.6;
                long i = D.Floor((t / each));
                if (i >= _views.Length * _stages.Length)
                {
                    SeaWaves.Stage = 3L;
                    if (_stages.Length == 1L)
                    {
                        // Solo mirar: sin medir el costo.
                        _write("estado.txt", "fin");
                        return false;
                    }
                    _next(3L);
                    return true;
                }
                var (name, hour) = _views[D.DivInt(i, _stages.Length)];
                long stage = _stages[D.Mod(i, _stages.Length)];
                if (_shown != i)
                {
                    _shown = i;
                    SeaWaves.Stage = stage;
                    // Cambiar la hora vuelve a empezar el temporal.
                    if (!_storm)
                    {
                        game.SetHour(hour);
                    }
                }
                _aim(game, name);
                if (_logged != i)
                {
                    _logged = i;
                    _log(($"{name}_{stage}: tormenta " + $"{D.ToStringAsFixed(game.FlightWorld.Waves.Storm, 2L)}"));
                }
                if (t - i * each > each - 0.5)
                {
                    _shot($"{name}_{stage}");
                }
                break;
            case 3:
                // El costo: el mar llena la pantalla.
                _aim(game, "alto");
                if (t < 3L)
                {
                    return true;
                }
                long turn = D.Floor(((t - 3L) / 3L));
                if (turn >= 14)
                {
                    SeaWaves.Stage = 3L;
                    _write("costo.txt", $"{DartDateTime.Now().ToIso8601String()} fin\n", append: true);
                    _write("estado.txt", "fin");
                    return false;
                }
                if (turn != _turn)
                {
                    _turn = turn;
                    SeaWaves.Stage = D.IsOdd(turn) ? 3L : 0L;
                    _write("costo.txt", ($"{DartDateTime.Now().ToIso8601String()} " + $"{(D.IsOdd(turn) ? "con" : "sin")}\n"), append: true);
                }
                break;
        }
        return true;
    }

    public static double _depth(WorldGame game, Vector3 d)
    {
        var s = game.FlightWorld.Sampler;
        return (-s.Elevation(d.X, d.Y, d.Z)) * s.Config.MaxElevation;
    }

    /// <summary>El lugar más cercano con más de 16 u de hondura a 250 u a la redonda.</summary>
    public static Vector3 _openSea(WorldGame game, Vector3 from)
    {
        double r = game.FlightWorld.Sampler.Config.Radius;
        var e1 = _side(from);
        var e2 = from.Cross(e1);
        bool deep(Vector3 c)
        {
            if (_depth(game, c) < 16L)
            {
                return false;
            }
            for (long k = 0; k < 12; k++)
            {
                double a = (k * System.Math.PI) / 6L;
                var p = (c + (((e1 * System.Math.Cos(a)) + (e2 * System.Math.Sin(a))) * (250L / r)));
                p.Normalize();
                if (_depth(game, p) < 14L)
                {
                    return false;
                }
            }
            return true;
        }
        for (double arc = 200.0; arc < 9000L; arc += 120L)
        {
            for (long k = 0; k < 32; k++)
            {
                double a = (k * System.Math.PI) / 16L;
                var c = ((from * System.Math.Cos(arc / r)) + (((e1 * System.Math.Cos(a)) + (e2 * System.Math.Sin(a))) * System.Math.Sin(arc / r)));
                c.Normalize();
                if (deep(c))
                {
                    return c;
                }
            }
        }
        return null;
    }

    /// <summary>La playa más cercana: un punto con 2–5 u de agua y tierra a ≤ 40 u.</summary>
    public static (Vector3, Vector3)? _findCoast(WorldGame game, Vector3 from)
    {
        double r = game.FlightWorld.Sampler.Config.Radius;
        var e1 = _side(from);
        var e2 = from.Cross(e1);
        for (double arc = 100.0; arc < 9000L; arc += 20L)
        {
            for (long k = 0; k < 32; k++)
            {
                double a = (k * System.Math.PI) / 16L;
                var way = (e1 * System.Math.Cos(a)) + (e2 * System.Math.Sin(a));
                Vector3 at(double s)
                {
                    var o4_ = ((from * System.Math.Cos(s / r)) + (way * System.Math.Sin(s / r)));
                    o4_.Normalize();
                    return o4_;
                }
                double d = _depth(game, at(arc));
                if (d < 2L || d > 5L)
                {
                    continue;
                }
                var land = at(arc + 40L);
                if (_depth(game, land) < (-0.5) && _depth(game, at(arc - 150L)) > 8L)
                {
                    return (at(arc), land);
                }
            }
        }
        return null;
    }

    public void _aimCoast(WorldGame game, bool fromLand)
    {
        var (sea, land) = (_coast ??= _findCoast(game, _sea) ?? (_sea, _sea));
        double r = game.FlightWorld.Sampler.Config.Radius;
        // Desde la arena hacia el mar, o desde el mar hacia la playa.
        var (at, to) = fromLand ? (land, sea) : (sea, land);
        var up = at.Normalized();
        var ahead = (to - at) - (up * (to - at).Dot(up));
        if (ahead.Length2 < 1e-12)
        {
            ahead.SetFrom(_side(up));
        }
        ahead.Normalize();
        _eye = up * (System.Math.Max(game.FlightWorld.SurfaceRadius(up), r) + 3L);
        _look = _eye + (ahead * 10.0) - (up * 1.6);
        var rider = game.LocalState.Rider;
        rider.Position.SetFrom(_eye + (up * 60.0) - (ahead * 60.0));
        rider.Speed = 0.0;
        rider.Mode = MotionMode.Grounded;
    }

    public static Vector3 _side(Vector3 up)
    {
        var o5_ = up.Cross((System.Math.Abs(up.Y) < 0.9) ? Vector3.Create(0.0, 1.0, 0.0) : Vector3.Create(1.0, 0.0, 0.0));
        o5_.Normalize();
        return o5_;
    }

    public void _aim(WorldGame game, string name)
    {
        if (DartString.StartsWith(name, "costa"))
        {
            _aimCoast(game, fromLand: name == "costa_tierra");
            return;
        }
        var up = _sea;
        var sun = game.SunDirection;
        double sea = game.FlightWorld.Sampler.Config.Radius;
        var flat = sun - (up * sun.Dot(up));
        Vector3 toSun = (flat.Length2 < 1e-6) ? _side(up) : (D.Also(flat, o6_ => { o6_.Normalize(); }));
        // De costado al sol se lee el volumen; el contraluz lo mira de frente.
        // 'frente' mira hacia donde vienen las olas, a la altura de una montura.
        var roll = game.FlightWorld.Waves.Waves[2].Direction;
        Vector3 ahead = ((Vector3)(name switch
        {
            "contraluz" => toSun,
            "frente" => D.Also((roll - (up * roll.Dot(up))), o7_ => { o7_.Normalize(); }),
            _ => D.Also(up.Cross(toSun), o9_ => { o9_.Normalize(); }),
        }));
        // La altura del ojo sigue al agua en 'ras' (como quien flota) y es fija
        // en las demás.
        double water = game.FlightWorld.SurfaceRadius(up);
        var (high, drop) = (((double, double))(name switch
        {
            "ras" => (water - sea + 0.6, 0.05),
            var c10_ when (c10_ == "frente" || c10_ == "contraluz") => (water - sea + 1.6, 0.06),
            "lejos" => (22.0, 0.22),
            _ => (6.0, 0.16),
        }));
        _eye = up * (sea + high);
        _look = _eye + (ahead * 10.0) - (up * (10L * drop));
        var rider = game.LocalState.Rider;
        // Lejos y en el aire: flotando, sus ondas salían en la foto.
        rider.Position.SetFrom(_eye + (up * 60.0) - (ahead * 60.0));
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
