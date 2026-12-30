// Traducido de app/loading_screen.dart.
#nullable disable
namespace Worldloom.App;


/// <summary>
/// La pantalla de carga dibujada por Flutter (`mundos.md` §8): la del
/// cambio de mundo dentro del proceso, igual a la ventana de carga del
/// runner (cielo de noche, resplandor, «Worldloom», el telar a todo el
/// ancho y la etapa). Se ve mientras [NativeLoading.overlay] tiene texto y
/// se funde en [fade] al quedar en null.
/// </summary>
public partial class LoadingScreen : StatefulWidget
{
    /// <summary>Lo mismo que tarda en fundirse la del runner (`kFadeSeconds`).</summary>
    public static readonly DartDuration Fade = new DartDuration(milliseconds: 350L);

    public LoadingScreen(Key key = null) : base(key: key)
    {
    }

    public override State<LoadingScreen> CreateState()
    {
        return new LoadingScreenState();
    }
}

public partial class LoadingScreenState : TickerState<LoadingScreen>
{
    private Ticker _tickerLate;
    private bool _tickerLateSet;
    public Ticker _ticker
    {
        get
        {
            if (!_tickerLateSet) { _tickerLate = CreateTicker(_tick); _tickerLateSet = true; }
            return _tickerLate;
        }
        set { _tickerLate = value; _tickerLateSet = true; }
    }
    public readonly ValueNotifier<double> _t = new ValueNotifier<double>(0.0);
    public string _stage = "";
    public bool _shown = false;
    /// <summary>1 = opaca; baja a 0 al fundirse.</summary>
    public double _opacity = 0.0;
    public DartDuration _fadeFrom = DartDuration.Zero;
    public bool _fading = false;
    public DartDuration _lastElapsed = DartDuration.Zero;

    public override void InitState()
    {
        base.InitState();
        NativeLoading.Overlay.AddListener(_changed);
        _changed();
    }

    public override void Dispose()
    {
        NativeLoading.Overlay.RemoveListener(_changed);
        _ticker.Dispose();
        _t.Dispose();
        base.Dispose();
    }

    public void _changed()
    {
        var text = ((string)(object)NativeLoading.Overlay.Value);
        if (text is not null)
        {
            SetState(() =>
            {
                _stage = text;
                _shown = true;
                _fading = false;
                _opacity = 1.0;
            });
            if (!_ticker.IsActive)
            {
                _ticker.Start();
            }
        }
        else if (_shown && (!_fading))
        {
            _fading = true;
            _fadeFrom = _lastElapsed;
        }
    }

    public void _tick(DartDuration elapsed)
    {
        _lastElapsed = elapsed;
        _t.Value = elapsed.InMicroseconds / 1e6;
        if (!_fading)
        {
            return;
        }
        double k = (double)(elapsed - _fadeFrom).InMicroseconds / LoadingScreen.Fade.InMicroseconds;
        if (k >= 1L)
        {
            _ticker.Stop();
            SetState(() =>
            {
                _shown = false;
                _fading = false;
                _opacity = 0.0;
            });
        }
        else
        {
            SetState(() => { _opacity = 1L - k; });
        }
    }

    public override global::Worldloom.Interfaz.Widget Build(BuildContext context)
    {
        if (!_shown)
        {
            return new SizedBox(default(SizedBox.CtorShrink));
        }
        return new Positioned(default(Positioned.CtorFill), child: new Opacity(opacity: D.Clamp((double)_opacity, 0.0, 1.0), child: new AbsorbPointer(child: new RepaintBoundary(child: new CustomPaint(painter: new LoomPainter(_t, _stage), size: Size.Infinite)))));
    }
}

/// <summary>
/// Lo que pinta [LoadingScreen]: los mismos colores, letras y medidas que
/// `BuildBase`, `BuildStage` y `Paint` del runner.
/// </summary>
public partial class LoomPainter : CustomPainter
{
    public readonly ValueListenable<double> Time;
    public readonly string Stage;

    public LoomPainter(ValueListenable<double> time, string stage) : base(repaint: time)
    {
        this.Time = time;
        this.Stage = stage;
    }

    public override void Paint(Canvas canvas, Size size)
    {
        double w = size.Width;
        double h = size.Height;
        if (w <= 0L || h <= 0L)
        {
            return;
        }
        var all = Offset.Zero & size;
        // Cielo de noche.
        canvas.DrawRect(all, D.Also(new global::Worldloom.Interfaz.Paint(), o1_ =>
        {
            o1_.Shader = new Gradient(default(Gradient.CtorLinear), Offset.Zero, new Offset(0.0, h), DartList<Color>.Unmodifiable(new Color[]
            {
                new Color(default(Color.CtorFromARGB), 255L, 13L, 24L, 40L),
                new Color(default(Color.CtorFromARGB), 255L, 34L, 50L, 72L),
            }));
        }));
        // El resplandor tibio detrás del título (elipse de 0,7 × 0,5).
        var glow = new Rect(default(Rect.CtorFromCenter), center: new Offset(w * 0.5, h * 0.42), width: w * 0.7, height: h * 0.5);
        canvas.Save();
        canvas.Translate(glow.Center.Dx, glow.Center.Dy);
        canvas.Scale(glow.Width / 2L, glow.Height / 2L);
        canvas.DrawCircle(Offset.Zero, 1.0, D.Also(new global::Worldloom.Interfaz.Paint(), o2_ =>
        {
            o2_.Shader = new Gradient(default(Gradient.CtorRadial), Offset.Zero, 1.0, DartList<Color>.Unmodifiable(new Color[]
            {
                new Color(default(Color.CtorFromARGB), 46L, 240L, 200L, 140L),
                new Color(default(Color.CtorFromARGB), 0L, 240L, 200L, 140L),
            }));
        }));
        canvas.Restore();
        // «Worldloom».
        _text(canvas, "Worldloom", new TextStyle(fontFamily: "Georgia", fontSize: System.Math.Max(18.0, h * 0.085), color: new Color(default(Color.CtorFromARGB), 255L, 243L, 230L, 196L)), new Rect(default(Rect.CtorFromLTWH), 0.0, h * 0.27, w, h * 0.16), middle: true);
        // La etapa.
        _text(canvas, Stage, new TextStyle(fontFamily: "Segoe UI", fontSize: System.Math.Max(11.0, h * 0.026), color: new Color(default(Color.CtorFromARGB), 255L, 175L, 194L, 214L)), new Rect(default(Rect.CtorFromLTWH), 0.0, h * 0.72, w, h * 0.2), middle: false);
        // El telar, de borde a borde.
        double t = D.R(Time.Value);
        long steps = System.Math.Max(24L, D.ToInt((double)w / 10L));
        double stroke = System.Math.Max(1.5, h * 0.0028);
        for (long i = 0; i < LoomAnimation.Threads; i++)
        {
            var path = new Path();
            for (long k = 0; k <= steps; k++)
            {
                double u2 = (double)k / steps;
                double x = w * LoomAnimation.X(u2);
                double y = h * LoomAnimation.Y(i, u2, t);
                if (k == 0)
                {
                    path.MoveTo(x, y);
                }
                else
                {
                    path.LineTo(x, y);
                }
            }
            canvas.DrawPath(path, D.Also(new global::Worldloom.Interfaz.Paint(), o3_ =>
            {
                o3_.Style = PaintingStyle.Stroke;
                o3_.StrokeWidth = stroke;
                o3_.IsAntiAlias = true;
                o3_.Color = new Color(default(Color.CtorFromARGB), LoomAnimation.Alpha(i), 238L, 205L, 140L);
            }));
        }
        // La lanzadera, sobre el hilo del medio.
        double u = LoomAnimation.ShuttleU(t);
        double sx = w * LoomAnimation.X(u);
        double sy = h * LoomAnimation.Y(D.DivInt(LoomAnimation.Threads, 2), u, t);
        double r = System.Math.Max(3.0, h * 0.009);
        canvas.DrawCircle(new Offset(sx, sy), r * 2.5, D.Also(new global::Worldloom.Interfaz.Paint(), o4_ => { o4_.Color = new Color(default(Color.CtorFromARGB), 60L, 255L, 236L, 190L); }));
        canvas.DrawCircle(new Offset(sx, sy), r, D.Also(new global::Worldloom.Interfaz.Paint(), o5_ => { o5_.Color = new Color(default(Color.CtorFromARGB), 255L, 255L, 240L, 205L); }));
    }

    public static void _text(Canvas canvas, string text, TextStyle style, Rect box, bool middle)
    {
        var p = new TextPainter(text: new TextSpan(text: text, style: style), textAlign: TextAlign.Center, textDirection: TextDirection.Ltr);
        p.Layout(minWidth: box.Width, maxWidth: box.Width);
        double dy = middle ? (box.Height - p.Height) / 2L : 0.0;
        p.Paint(canvas, new Offset(box.Left, box.Top + dy));
        p.Dispose();
    }

    public override bool ShouldRepaint(CustomPainter old_)
    {
        LoomPainter old = (LoomPainter)old_;
        return old.Stage != Stage;
    }
}
