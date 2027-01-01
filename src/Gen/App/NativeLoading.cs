// Traducido de app/native_loading.dart.
#nullable disable
namespace Worldloom.App;


/// <summary>
/// La ventana de carga del runner de Windows (`rendimiento.md` §7.0.1).
///
/// Mientras el juego carga, el hilo de Flutter (que en Windows también
/// atiende la ventana) se traba segundos seguidos compilando shaders. La
/// animación de carga la dibuja el runner en otro hilo y la ventana del
/// juego queda oculta hasta que se llama a [ready]. En otras plataformas,
/// o con `--sin-ventana-carga`, no hace nada.
/// </summary>
public static partial class NativeLoading
{
    public static readonly MethodChannel _channel = new MethodChannel("worldloom/carga");
    public static bool _ready = false;
    static DartCompleter<bool> _shown = new DartCompleter<bool>();
    /// <summary>Termina cuando el juego ya se ve: la carga se fundió.</summary>
    public static Task Shown => _shown.Future;
    public static string _last;
    /// <summary>
    /// La carga la dibuja Flutter (`LoadingScreen`) y no el runner: el
    /// cambio de mundo dentro del proceso (`mundos.md` §8), con la ventana
    /// del juego ya a la vista.
    /// </summary>
    public static bool _inFlutter = false;
    /// <summary>La etapa que muestra la carga de Flutter (null: no se ve).</summary>
    public static readonly ValueNotifier<string> Overlay = new ValueNotifier<string>(null);
    /// <summary>
    /// `--tiempos-carga &lt;archivo&gt;`: al avisar «listo» se anotan en
    /// `&lt;archivo&gt;.etapas.json` los ms de cada etapa de la carga, más la
    /// espera de cuadros tranquilos (`calma`) y el total desde que arrancó
    /// Dart (`total_dart`).
    /// </summary>
    public static string TimesPath;
    public static readonly DartStopwatch _sinceStart = new DartStopwatch();

    /// <summary>Si la carga de ahora es la de Flutter.</summary>
    public static bool InFlutter
    {
        get => _inFlutter;
    }

    /// <summary>
    /// Vuelve a cargar con la ventana del juego a la vista (cambio de
    /// mundo): la carga de Flutter tapa todo desde ya con [text], y [stage]
    /// y [ready] pasan a ella.
    /// </summary>
    public static void Again(string text)
    {
        _ready = false;
        if (_shown.IsCompleted) _shown = new DartCompleter<bool>();
        _inFlutter = true;
        _last = text;
        Overlay.Value = text;
    }

    /// <summary>Desde dónde cuenta `total_dart` (llamar al empezar `main`).</summary>
    public static void MarkStart()
    {
        _sinceStart.Start();
    }

    /// <summary>El texto de la etapa que muestra la ventana de carga.</summary>
    public static void Stage(string text)
    {
        if (_ready || (text == _last))
        {
            return;
        }
        _last = text;
        if (_inFlutter)
        {
            Overlay.Value = text;
            return;
        }
        _call("etapa", text);
    }

    /// <summary>
    /// Cargó: se muestra el juego y la ventana de carga se funde. Antes,
    /// con la ventana todavía oculta, espera [calm] cuadros seguidos de
    /// menos de [calmMs] ms (los primeros de la escena compilan lo que
    /// faltaba y traban segundos) con lo de alrededor ya armado ([settled],
    /// `rendimiento.md` §12.2), hasta [maxWait] como mucho.
    /// </summary>
    public static async Task Ready(long calm = 10, long calmMs = 40, DartDuration maxWait = null, DartMap<string, long> loadTimes = null, System.Func<bool> settled = null)
    {
        maxWait ??= new DartDuration(seconds: 6L);
        if (_ready)
        {
            return;
        }
        _ready = true;
        var total = new DartStopwatch();
        total.Start();
        var frame = new DartStopwatch();
        frame.Start();
        long inARow = 0;
        // El primer cuadro tarda segundos (Godot prepara los gráficos): no cuenta para
        // el tope, o se abría con todo a medio armar.
        long stalled = 0;
        while (inARow < calm && total.ElapsedMilliseconds - stalled < maxWait.InMilliseconds)
        {
            SchedulerBinding.Instance.ScheduleFrame();
            await SchedulerBinding.Instance.EndOfFrame;
            inARow = (frame.ElapsedMilliseconds < calmMs && (settled is null || settled())) ? inARow + 1 : 0L;
            stalled += System.Math.Max(0L, frame.ElapsedMilliseconds - 300);
            frame.Reset();
        }
        var path = TimesPath;
        if (path is not null)
        {
            try
            {
                new DartFile($"{path}.etapas.json").WriteAsStringSync(D.JsonEncode(D.Build(new DartMap<string, long>(), l1_ =>
                {
                    if (loadTimes is { } s2_) l1_.AddAll(s2_);
                    l1_["calma"] = total.ElapsedMilliseconds;
                    l1_["total_dart"] = _sinceStart.ElapsedMilliseconds;
                })));
            }
            catch (DartFileSystemException)
            {
            }
        }
        if (_inFlutter)
        {
            // La carga de Flutter se funde (lo mismo que la del runner).
            _inFlutter = false;
            Overlay.Value = null;
        }
        else
        {
            await _call("listo");
        }
        if (!_shown.IsCompleted) _shown.Complete(true);
    }

    public static async Task _call(string method, object argument = null)
    {
        if (!DartPlatform.IsWindows)
        {
            return;
        }
        try
        {
            await _channel.InvokeMethod<object>(method, argument);
        }
        catch (MissingPluginException)
        {
        }
        catch (PlatformException)
        {
        }
    }
}
