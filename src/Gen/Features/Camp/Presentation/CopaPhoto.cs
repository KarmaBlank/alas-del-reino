// Traducido de features/camp/presentation/copa_photo.dart.
#nullable disable
namespace Worldloom.Features.Camp.Presentation;


/// <summary>
/// `--foto-copa &lt;carpeta&gt;` (`vegetacion_matematica.md` §3.17): con
/// `--prueba`, busca el árbol de hoja ancha más alto de la pradera y lo mira
/// desde abajo, como quien se acuesta al pie, a contraluz y con el sol alto.
/// Cada vista sale dos veces, sin y con el sol a través de las hojas. Cada
/// una se anuncia en `estado.txt`; desde dónde se sacó va a `medidas.txt`.
/// </summary>
public partial class CopaPhoto
{
    /// <summary>Carpeta de las fotos (null: apagado). La pone `main.dart`.</summary>
    public static string Dir;
    public static CopaPhoto _run;
    /// <summary>Nombre y hora local de cada vista.</summary>
    public static readonly DartList<(string, double)> _views = DartList<(string, double)>.Unmodifiable(new (string, double)[]
    {
        ("llegada", 10.0),
        ("contraluz", 10.0),
        ("tronco", 12.0),
        ("lado", 9.0),
        ("tarde", 16.5),
        ("suelo", 11.0),
        ("lejos", 9.0),
        ("malla", 9.0),
        ("impostor", 9.0),
    });
    public double _clock = 0.0;
    public double _at = 0.0;
    public long _phase = 0;
    public System.Action<double> _hook;
    public Vector3 _eye;
    public Vector3 _look;
    public SceneryTreeSource _trees;
    public long _turn = -1;
    public ResourceNode _tree;
    public long _framed = -1;
    public string _last;

    public struct CtorPrivate { }
    public CopaPhoto(CtorPrivate _)
    {
    }

    public static void Start()
    {
        if ((Dir is null) || (_run is not null))
        {
            return;
        }
        var run = _run = new CopaPhoto(default(CopaPhoto.CtorPrivate));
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
                if (_clock < 14L || game.LocalState.Mounted)
                {
                    return true;
                }
                if (game.Weather is { } t4_) t4_.WindBaseOverride = 0.15;
                WeatherRig.PhotoCoverage = 0.0;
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
                var broad = D.Build(new DartList<long>(), l6_ =>
                {
                    foreach (var k in DartList<PlantKind>.Unmodifiable(new PlantKind[] { PlantKind.TallForest, PlantKind.Oak }))
                    {
                        l6_.Add(k.Index + 1);
                    }
                });
                ResourceNode best = default;
                foreach (var n in all)
                {
                    if (!broad.Contains(n.Species))
                    {
                        continue;
                    }
                    if (game.FlightWorld.IsWater(n.Base.Normalized()))
                    {
                        continue;
                    }
                    if ((best is null) || n.Height > best.Height)
                    {
                        best = n;
                    }
                }
                if (((best is null) || reach < 400L) && _clock < 40L)
                {
                    return true;
                }
                if (best is null)
                {
                    _log("No encontré un árbol de hoja ancha.");
                    _write("estado.txt", "fin");
                    return false;
                }
                _tree = best;
                _log(($"Árbol {best.Id}, especie {best.Species}, alto " + $"{D.ToStringAsFixed(best.Height, 1L)} u."));
                _put(game, best.Base + (_side(best.Up) * 1.5));
                _next(1L);
                break;
            case 1:
                // Cada vista: 3 s sin y 3 s con.
                long i = D.Floor((t / 6L));
                if (i >= _views.Length)
                {
                    game.SetHour(12.0);
                    _next(2L);
                    return true;
                }
                var (name, hour) = _views[i];
                double s = t - i * 6;
                if (_framed != i)
                {
                    _framed = i;
                    game.SetHour(hour);
                }
                bool on = s >= 3L;
                SceneryRenderer.LeafGlow = on ? 1.0 : 0.0;
                _aim(game, name);
                if (s > 2.4 && (!on) || s > 5.4)
                {
                    _shot($"{name}_{(on ? "con" : "sin")}");
                }
                break;
            case 2:
                // El costo: la copa llena la pantalla y la luz se prende y se
                // apaga cada 3 s. `costo.txt` anota cuándo; quien saca las fotos lo
                // cruza con el uso de la placa de video.
                _aim(game, "tronco");
                if (t < 3L)
                {
                    return true;
                }
                long turn = D.Floor(((t - 3L) / 3L));
                if (turn >= 14)
                {
                    SceneryRenderer.LeafGlow = 1.0;
                    _write("costo.txt", $"{DartDateTime.Now().ToIso8601String()} fin\n", append: true);
                    _write("estado.txt", "fin");
                    return false;
                }
                if (turn != _turn)
                {
                    _turn = turn;
                    bool on2 = D.IsOdd(turn);
                    SceneryRenderer.LeafGlow = on2 ? 1.0 : 0.0;
                    _write("costo.txt", $"{DartDateTime.Now().ToIso8601String()} {(on2 ? "con" : "sin")}\n", append: true);
                }
                break;
        }
        return true;
    }

    public static Vector3 _side(Vector3 up)
    {
        var o7_ = up.Cross((System.Math.Abs(up.Y) < 0.9) ? Vector3.Create(0.0, 1.0, 0.0) : Vector3.Create(1.0, 0.0, 0.0));
        o7_.Normalize();
        return o7_;
    }

    /// <summary>Pone el ojo y la mira de la vista [name], según dónde está el sol.</summary>
    public void _aim(WorldGame game, string name)
    {
        var o = _tree;
        var up = o.Up;
        var sun = game.SunDirection;
        var flat = sun - (up * sun.Dot(up));
        Vector3 away = (flat.Length2 < 1e-6) ? _side(up) : (D.Also(flat, o8_ => { o8_.Normalize(); }));
        var crown = o.Base + (up * (o.Height * 0.66));
        Vector3 at(double d, double h)
        {
            return _lift(game, o.Base - (away * d), h);
        }
        switch (name)
        {
            case var c9_ when ((c9_ == "llegada" || c9_ == "contraluz") || c9_ == "tarde"):
                double high = System.Math.Max(sun.Dot(up), 0.2);
                double run = (o.Height * 0.66 * System.Math.Sqrt(1L - high * high)) / high;
                _eye = at(D.Clamp((double)run, 1.2, 5.0), 0.5);
                _look = crown;
                break;
            case "tronco":
                _eye = at(0.9, 0.4);
                _look = o.Base + (up * (o.Height * 0.9)) + (away * 0.6);
                break;
            case "lado":
                _eye = at(o.Height * 1.3, 1.5);
                _look = o.Base + (up * (o.Height * 0.55));
                break;
            case "suelo":
                _eye = at(7.0, 3.0);
                _look = o.Base - (away * 1.5);
                break;
            case var c10_ when ((c10_ == "lejos" || c10_ == "malla") || c10_ == "impostor"):
                _eye = at((name == "malla") ? 76.0 : ((name == "impostor") ? 96.0 : 84.0), 8.0);
                _look = crown;
                break;
        }
        _put(game, _eye);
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
