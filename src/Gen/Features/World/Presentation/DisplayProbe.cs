// Traducido de features/world/presentation/display_probe.dart.
#nullable disable
namespace Worldloom.Features.World.Presentation;


/// <summary>
/// `--prueba-pantalla &lt;carpeta&gt;` (`ui.md` §13.3): con `--prueba`, pasa por
/// ventana, pantalla completa, ventana, maximizada, pantalla completa y
/// ventana. En cada paso espera a que se asiente, mide los FPS medios y el
/// tamaño de la vista (`medidas.txt`) y anuncia el paso en `estado.txt`
/// para que la captura de afuera mire la ventana.
/// </summary>
public partial class DisplayProbe
{
    /// <summary>Carpeta (null: apagado). La pone `main.dart`.</summary>
    public static string On;
    public static readonly DartList<DisplayMode> Steps = DartList<DisplayMode>.Unmodifiable(new DisplayMode[]
    {
        DisplayMode.Window,
        DisplayMode.Fullscreen,
        DisplayMode.Window,
        DisplayMode.Maximized,
        DisplayMode.Fullscreen,
        DisplayMode.Window,
    });
    public readonly string Dir;
    public double _clock = 0.0;
    public double _at = 0.0;
    public double _sum = 0.0;
    public long _step = -1;
    public long _n = 0;
    public bool _measuring = false;

    public struct CtorPrivate { }
    public DisplayProbe(CtorPrivate _, string dir)
    {
        this.Dir = dir;
    }

    public static void Start()
    {
        var d = On;
        if (d is null)
        {
            return;
        }
        var run = new DisplayProbe(default(DisplayProbe.CtorPrivate), d);
        var last = DartDateTime.Now();
        DartTimer.Periodic(new DartDuration(milliseconds: 100L), (DartTimer t) =>
        {
            var now = DartDateTime.Now();
            double dt = now.Difference(last).InMicroseconds / 1e6;
            last = now;
            if (!run._tick(D.Clamp((double)dt, 0.0, 0.5)))
            {
                t.Cancel();
            }
        });
    }

    public bool _tick(double dt)
    {
        var camp = CampController.Live;
        var display = DisplayController.Live;
        if ((camp is null) || (display is null))
        {
            return true;
        }
        var game = camp.Game;
        if (!game.LoadTimes.ContainsKey("shaders"))
        {
            return true;
        }
        _clock += dt;
        double since = _clock - _at;
        if (_step < 0)
        {
            if (_clock < 12L)
            {
                return true;
            }
            // que el mundo termine de asentarse
            _next(display);
            return true;
        }
        if (!_measuring)
        {
            // 3 s para que el cambio de tamaño y la calidad se asienten.
            if (since < 3L)
            {
                return true;
            }
            _measuring = true;
            _at = _clock;
            _sum = 0.0;
            _n = 0L;
            _write("estado.txt", $"{_step}_{Steps[_step].Key}");
            return true;
        }
        _sum += D.R(game.Fps.Value);
        _n++;
        if (since < 5L)
        {
            return true;
        }
        var view = ((FlutterView)(object)PlatformDispatcher.Instance.Views.First).PhysicalSize;
        _write("medidas.txt", ($"paso {_step} {Steps[_step].Key}: " + $"{D.ToStringAsFixed((_sum / _n), 1L)} FPS medios, " + $"vista {D.Round(view.Width)}×{D.Round(view.Height)}, " + $"escala {D.ToStringAsFixed(D.R(game.RenderScale.Value), 2L)}\n"), append: true);
        if (_step + 1 >= Steps.Length)
        {
            _write("estado.txt", "fin");
            return false;
        }
        _next(display);
        return true;
    }

    public void _next(DisplayController display)
    {
        _step++;
        _measuring = false;
        _at = _clock;
        display.Set(Steps[_step]);
    }

    public void _write(string name, string text, bool append = false)
    {
        new DartDirectory(Dir).CreateSync(recursive: true);
        new DartFile($"{Dir}{DartPlatform.PathSeparator}{name}").WriteAsStringSync(text, mode: append ? DartFileMode.Append : DartFileMode.Write);
    }
}
