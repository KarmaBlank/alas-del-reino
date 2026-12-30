// Traducido de features/trailer/presentation/trailer_capture.dart.
#nullable disable
namespace Worldloom.Features.Trailer.Presentation;


/// <summary>
/// `--video-cuadros &lt;carpeta&gt;` (`trailer.md` §6): el tráiler a paso fijo
/// de 1/60 s, aunque cada cuadro tarde más en dibujarse, guardando cada
/// uno como PNG numerado (00001.png…) a 1920×1080. La escena se dibuja a
/// ese tamaño en una capa aparte (en la ventana se ve achicada), así no
/// depende del tamaño de la ventana.
/// </summary>
public static partial class TrailerCapture
{
    /// <summary>La carpeta de los cuadros; null: tiempo real (sin capturar).</summary>
    public static string Dir;
    /// <summary>`--vertical`: 1080×1920, para los videos cortos.</summary>
    public static bool Vertical = false;
    /// <summary>Un cuadro de simulación por cuadro de video.</summary>
    public const double FrameDt = 0.016666666666666666;
    /// <summary>
    /// Cuántos PNG pueden estar codificándose a la vez antes de frenar el
    /// mundo (cada uno es una imagen de 8 MB en memoria).
    /// </summary>
    public const long MaxInFlight = 3;
    public static readonly GlobalKey<State<StatefulWidget>> _key = new GlobalKey<State<StatefulWidget>>(debugLabel: "cuadros");
    public static long _inFlight = 0;
    public static long _next = 1;
    public static double _dpr = 1.0;
    /// <summary>Cuadros guardados y el primer error (si hubo).</summary>
    public static long Written = 0;
    public static string Error;

    public static bool On
    {
        get => Dir is not null;
    }

    public static long Width
    {
        get => Vertical ? 1080L : 1920L;
    }

    public static long Height
    {
        get => Vertical ? 1920L : 1080L;
    }

    /// <summary>Hay que esperar a que se guarden cuadros antes de avanzar el mundo.</summary>
    public static bool Holding
    {
        get => On && _inFlight >= MaxInFlight;
    }

    /// <summary>Todo lo pedido ya está en disco.</summary>
    public static bool Idle
    {
        get => _inFlight == 0;
    }

    /// <summary>El paso del mundo: fijo con la captura, el real sin ella.</summary>
    public static double Step(double dt)
    {
        return On ? FrameDt : dt;
    }

    /// <summary>La resolución de la escena: con la captura, la que da 1920×1080.</summary>
    public static double? PixelRatio(BuildContext context)
    {
        return On ? (double?)(View.Of(context).DevicePixelRatio) : (double?)(null);
    }

    /// <summary>
    /// Envuelve la escena: a 1920×1080 píxeles en su propia capa, achicada
    /// para caber en la ventana.
    /// </summary>
    public static Widget Frame(BuildContext context, Widget scene)
    {
        if (!On)
        {
            return scene;
        }
        _dpr = View.Of(context).DevicePixelRatio;
        return new ColoredBox(color: new Color(0xFF000000L), child: new FittedBox(child: new SizedBox(width: Width / _dpr, height: Height / _dpr, child: new RepaintBoundary(key: _key, child: scene))));
    }

    /// <summary>
    /// Guarda el cuadro que se está armando (llamar durante el paso del
    /// mundo: se toma después de dibujarlo).
    /// Con [name], va a ese archivo y no cuenta en la numeración.
    /// </summary>
    public static void Grab(string name = null)
    {
        if (!On)
        {
            return;
        }
        var file = name ?? DartString.PadLeft(D.S((_next++)), 5L, "0");
        _inFlight++;
        SchedulerBinding.Instance.AddPostFrameCallback((DartDuration _1) => { _save(file); });
    }

    public static async Task _save(string name)
    {
        Image image = default;
        try
        {
            var box = (_key.CurrentContext is { } t1_ ? t1_.FindRenderObject() : default(RenderObject));
            if (!(box is RenderRepaintBoundary))
            {
                throw new DartStateError("sin escena");
            }
            image = ((RenderRepaintBoundary)box).ToImageSync(pixelRatio: _dpr);
            var png = await image.ToByteData(format: ImageByteFormat.Png);
            if (png is null)
            {
                throw new DartStateError("PNG vacío");
            }
            await new DartFile($"{D.S(Dir)}{DartPlatform.PathSeparator}{name}.png").WriteAsBytes(png.Buffer.AsUint8List(), flush: false);
            Written++;
        }
        catch (System.Exception e)
        {
            Error ??= $"Cuadro {name}: {D.S(e)}";
        }
        finally
        {
            if (image is { } t2_) t2_.Dispose();
            _inFlight--;
        }
    }
}
