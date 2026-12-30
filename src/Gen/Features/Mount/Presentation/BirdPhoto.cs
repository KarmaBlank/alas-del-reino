// Traducido de features/mount/presentation/bird_photo.dart.
#nullable disable
namespace Worldloom.Features.Mount.Presentation;


/// <summary>
/// `--foto-ave &lt;carpeta&gt;` (`rendimiento.md` §4.5): con `--prueba`, el ave
/// posada vista de costado y el viajero a pie en 3.ª y 1.ª persona, de día
/// y de noche, para comparar el look antes y después de un cambio de
/// dibujo. Cada vista se anuncia en `estado.txt` (el script de afuera
/// saca la foto) y lo que pasa va a `medidas.txt`.
/// </summary>
public partial class BirdPhoto
{
    /// <summary>Carpeta de las fotos (null: apagado). La pone `main.dart`.</summary>
    public static string Dir;
    public static BirdPhoto _run;
    /// <summary>Las vistas, en orden: nombre, hora y qué cámara.</summary>
    public static readonly DartList<(string, double, Cam)> _views = DartList<(string, double, Cam)>.Unmodifiable(new (string, double, Cam)[]
    {
        ("1_ave_posada_dia", 11.0, Cam.Bird),
        ("2_viajero_3a_dia", 11.0, Cam.Third),
        ("3_viajero_1a_dia", 11.0, Cam.First),
        ("4_ave_posada_noche", 22.0, Cam.Bird),
        ("5_viajero_3a_noche", 22.0, Cam.Third),
        ("6_viajero_1a_noche", 22.0, Cam.First),
    });
    public double _clock = 0.0;
    public double _at = 0.0;
    public long _phase = 0;
    public Cam _cam;
    public System.Action<double> _hook;
    public string _lastShot;

    public struct CtorPrivate { }
    public BirdPhoto(CtorPrivate _)
    {
    }

    public static void Start()
    {
        if ((Dir is null) || (_run is not null))
        {
            return;
        }
        var run = _run = new BirdPhoto(default(BirdPhoto.CtorPrivate));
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
        // La cámara se pone en cada cuadro (si no, la de seguir la pisa).
        if ((_hook is null) || (!D.Identical(game.OnBuildFrame, _hook)))
        {
            System.Action<double> previous = game.OnBuildFrame;
            _hook = (double dt2) =>
            {
                if (previous is { } t1_) t1_(dt2);
                var cam = _cam;
                if (cam is not null)
                {
                    _aim(game, cam);
                }
            };
            game.OnBuildFrame = _hook;
        }
        double t = _clock - _at;
        switch (_phase)
        {
            case 0:
                if (_clock < 10L)
                {
                    return true;
                }
                // A pie: si arranca montado, se baja.
                if (game.LocalState.Mounted)
                {
                    if (t > 2L)
                    {
                        game.Interact();
                        _at = _clock;
                    }
                    return true;
                }
                game.SetHour(11.0);
                game.CallBird();
                _log("A pie; llamo al ave.");
                _next(1L);
                break;
            case 1:
                // Que llegue y se pose.
                if (t > 15L)
                {
                    _next(2L);
                }
                break;
            default:
                long i = _phase - 2;
                if (i >= _views.Length)
                {
                    _cam = null;
                    game.FollowOverride(null, null, 0.0);
                    game.FirstPersonView = false;
                    _write("estado.txt", "fin");
                    return false;
                }
                var (name, hour, cam) = _views[i];
                if (t < 0.1)
                {
                    game.SetHour(hour);
                }
                _cam = cam;
                // 3 s para que asiente la cámara, la luz y la foto de afuera.
                if (t > 3L)
                {
                    _shot(name);
                }
                if (t > 5.5)
                {
                    _next(_phase + 1);
                }
                break;
        }
        return true;
    }

    public void _aim(WorldGame game, Cam cam)
    {
        switch (cam)
        {
            case var c2_ when c2_ == Cam.Bird:
                game.FirstPersonView = false;
                var body = game.LocalState.Bird.Body;
                var b = body.Position;
                var up = b.Normalized();
                // De costado, a la altura del lomo.
                var side = up.Cross(body.Forward);
                side.Normalize();
                var eye = b + (side * 4.5) + (up * 1.4);
                game.FollowOverride(eye, D.Also((b + (up * 0.6) - eye), o3_ => { o3_.Normalize(); }), 1.0);
                break;
            case var c4_ when c4_ == Cam.Third:
                var o5_ = game;
                o5_.FollowOverride(null, null, 0.0);
                o5_.FirstPersonView = false;
                break;
            case var c6_ when c6_ == Cam.First:
                var o7_ = game;
                o7_.FollowOverride(null, null, 0.0);
                o7_.FirstPersonView = true;
                break;
            default: throw new DartStateError("switch");
        }
    }

    public void _next(long phase)
    {
        _phase = phase;
        _at = _clock;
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

public sealed partial class Cam : DartEnum
{
    public static readonly Cam Bird = new("bird", 0);
    public static readonly Cam Third = new("third", 1);
    public static readonly Cam First = new("first", 2);

    public static readonly DartList<Cam> Values = DartList<Cam>.Unmodifiable(new Cam[] { Bird, Third, First });

    private Cam(string enumName, long enumIndex) : base(enumName, enumIndex) { }
}
