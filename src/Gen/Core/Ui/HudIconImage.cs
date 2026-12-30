// Traducido de core/ui/hud_icon_image.dart.
#nullable disable
namespace Worldloom.Core.Ui;


/// <summary>
/// Los íconos del HUD ya rasterizados (`docs/specs/iconografia.md` §4):
/// cada (ícono, tamaño en px físicos, variante) se rasteriza una sola vez
/// y se guarda como imagen. Nada se calcula por cuadro.
/// </summary>
public static partial class HudIconImages
{
    public static readonly DartMap<(HudIcon, long, bool), Image> _cache = new DartMap<(HudIcon, long, bool), Image>();
    public static readonly DartSet<(HudIcon, long, bool)> _pending = new DartSet<(HudIcon, long, bool)>();
    /// <summary>Sube cada vez que una imagen nueva queda lista (para repintar).</summary>
    public static readonly ValueNotifier<long> Ready = new ValueNotifier<long>(0L);

    /// <summary>
    /// La imagen de [icon] a [px] × [px] px físicos, o null si se está
    /// preparando (llega en el próximo cuadro y avisa con [ready]).
    /// </summary>
    public static Image Get(HudIcon icon, long px, bool mono = false)
    {
        (HudIcon, long, bool) key = (icon, D.Clamp(px, 8L, 256L), mono);
        var hit = _cache[key];
        if ((hit is not null) || _pending.Contains(key))
        {
            return hit;
        }
        _pending.Add(key);
        byte[] pixels = HudIconSdfLib.RasterHudIcon(icon, key.Item2, mono: mono);
        // Los píxeles van premultiplicados, como los toma el motor.
        UiLib.DecodeImageFromPixels(pixels, key.Item2, key.Item2, PixelFormat.Rgba8888, (Image img) =>
        {
            _pending.Remove(key);
            _cache[key] = img;
            Ready.Value++;
        });
        return null;
    }

    /// <summary>
    /// Pinta [icon] en [dst] con opacidad [alpha]; [dpr]: píxeles físicos
    /// por lógico, para rasterizar al tamaño real.
    /// </summary>
    public static void Paint(Canvas canvas, HudIcon icon, Rect dst, double alpha = 1.0, double dpr = 1.0, bool mono = false)
    {
        if (alpha < 0.01)
        {
            return;
        }
        var img = Get(icon, D.Round((dst.ShortestSide * dpr)), mono: mono);
        if (img is null)
        {
            return;
        }
        canvas.DrawImageRect(img, new Rect(default(Rect.CtorFromLTWH), 0.0, 0.0, (double)img.Width, (double)img.Height), dst, D.Also(new global::Worldloom.Interfaz.Paint(), o1_ =>
        {
            o1_.Color = new Color(default(Color.CtorFromRGBO), 0L, 0L, 0L, D.Clamp((double)alpha, 0.0, 1.0));
            o1_.FilterQuality = FilterQuality.Medium;
        }));
    }
}

/// <summary>Un ícono del HUD como widget, de [size] px lógicos.</summary>
public partial class HudIconView : StatelessWidget
{
    public readonly HudIcon Icon;
    public readonly double Size;
    /// <summary>Variante papel (§2 I5).</summary>
    public readonly bool Mono;

    public HudIconView(HudIcon icon, Key key = null, double size = 24.0, bool mono = false) : base(key: key)
    {
        this.Icon = icon;
        this.Size = size;
        this.Mono = mono;
    }

    public override Widget Build(BuildContext context)
    {
        double dpr = MediaQuery.MaybeDevicePixelRatioOf(context) ?? 1.0;
        return new ValueListenableBuilder<long>(valueListenable: HudIconImages.Ready, builder: (BuildContext _1, long _2, Widget _3) => new CustomPaint(size: new global::Worldloom.Interfaz.Size(default(global::Worldloom.Interfaz.Size.CtorSquare), Size), painter: new HudIconPainter(Icon, Mono, dpr, D.L(HudIconImages.Ready.Value))));
    }
}

public partial class HudIconPainter : CustomPainter
{
    public readonly HudIcon Icon;
    public readonly bool Mono;
    public readonly double Dpr;
    public readonly long Version;

    public HudIconPainter(HudIcon icon, bool mono, double dpr, long version)
    {
        this.Icon = icon;
        this.Mono = mono;
        this.Dpr = dpr;
        this.Version = version;
    }

    public override void Paint(Canvas canvas, Size size)
    {
        HudIconImages.Paint(canvas, Icon, Offset.Zero & size, dpr: Dpr, mono: Mono);
    }

    public override bool ShouldRepaint(CustomPainter old_)
    {
        HudIconPainter old = (HudIconPainter)old_;
        return (old.Icon != Icon) || (old.Mono != Mono) || (old.Dpr != Dpr) || (old.Version != Version);
    }
}
