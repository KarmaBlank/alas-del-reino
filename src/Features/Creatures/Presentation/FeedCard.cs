#nullable disable
namespace Worldloom.Features.Creatures.Presentation;

/// <summary>
/// Cómo sube el cariño al darle de comer (`criaturas.md` §17.10.8): cinco
/// corazones que se llenan de abajo hacia arriba cuando traga. En la pantalla, no
/// sobre la criatura (`ui.md` §12.1).
/// </summary>
public class FeedCard(CreatureController c) : StatelessWidget
{
    public override Widget Build(BuildContext context)
    {
        var k = UiScale.Of(context);
        return new RepaintBoundary(child: new ValueListenableBuilder<long>(valueListenable: c.FeedTick, builder: (_, _, _) =>
        {
            if (c.Fed is not { } f) return new SizedBox(default(SizedBox.CtorShrink));
            var ate = f.T >= FeedGesture.End;
            var fill = FeedGesture.Fill(f.T, f.Before, f.After);
            return new Align(alignment: new Alignment(0.0, 0.5), child: new Opacity(opacity: FeedGesture.Alpha(f.T), child: new UiCard(highlight: f.Loved && ate ? 1.0 : 0.0, padding: new EdgeInsets(default(EdgeInsets.CtorAll), UiSpace.Lg * k), child: new Column(mainAxisSize: MainAxisSize.Min, children: DartList<Widget>.Of(
            [
                new Text(!ate ? $"{f.Name} está comiendo" : f.Loved ? $"¡A {f.Name} le encanta!" : $"A {f.Name} le gustó", style: UiText.Title(k)),
                new SizedBox(height: UiSpace.Md * k),
                new SizedBox(width: 5 * 46 * k, height: 44 * k, child: new CustomPaint(painter: new HeartsPainter(fill, f.T - FeedGesture.End, f.Before, k))),
                new SizedBox(height: UiSpace.Sm * k),
                new Text(ate ? f.Line : " ", style: UiText.Subtitle(k)),
            ])))));
        }));
    }
}

/// <summary>
/// Los corazones: la curva del corazón (x = 16 sen³t, y = 13 cos t − 5 cos 2t −
/// 2 cos 3t − cos 4t), cortada a la altura de lo que lleva.
/// </summary>
public class HeartsPainter(double value, double since, double before, double k) : CustomPainter
{
    static readonly (double X, double Y)[] _curve = Curve();

    static (double, double)[] Curve()
    {
        var o = new (double, double)[48];
        for (int i = 0; i < o.Length; i++)
        {
            var t = 2 * System.Math.PI * i / o.Length;
            // De −1 a 1 de ancho; y hacia abajo, como la pantalla.
            o[i] = (System.Math.Pow(System.Math.Sin(t), 3), -(13 * System.Math.Cos(t) - 5 * System.Math.Cos(2 * t) - 2 * System.Math.Cos(3 * t) - System.Math.Cos(4 * t)) / 16 - 0.16);
        }
        return o;
    }

    /// <summary>El corazón de por debajo de [top] (−1 arriba, 1 abajo).</summary>
    static Path Below(double cx, double cy, double r, double top)
    {
        var p = new Path();
        var first = true;
        void Add(double x, double y) { if (first) p.MoveTo(cx + x * r, cy + y * r); else p.LineTo(cx + x * r, cy + y * r); first = false; }
        for (int i = 0; i < _curve.Length; i++)
        {
            var (ax, ay) = _curve[i];
            var (bx, by) = _curve[(i + 1) % _curve.Length];
            if (ay >= top) Add(ax, ay);
            if (ay >= top != by >= top) Add(ax + (bx - ax) * (top - ay) / (by - ay), top);
        }
        if (!first) p.Close();
        return p;
    }

    /// <summary>Un corazón lleno en ([cx], [cy]).</summary>
    public static void Full(Canvas canvas, double cx, double cy, double r, double line)
    {
        canvas.DrawPath(Below(cx, cy, r, -2), new global::Worldloom.Interfaz.Paint { Color = UiColors.StatHp });
        canvas.DrawPath(Below(cx, cy, r, -2), new global::Worldloom.Interfaz.Paint { Color = UiColors.Ink, Style = PaintingStyle.Stroke, StrokeWidth = line });
    }

    /// <summary>Uno lleno hasta [fill] (0 a 1), con lo vacío en [empty].</summary>
    public static void Part(Canvas canvas, double cx, double cy, double r, double line, double fill, Color empty)
    {
        canvas.DrawPath(Below(cx, cy, r, -2), new global::Worldloom.Interfaz.Paint { Color = empty });
        if (fill > 0) canvas.DrawPath(Below(cx, cy, r, fill >= 1 ? -2 : 0.93 - 1.8 * fill), new global::Worldloom.Interfaz.Paint { Color = UiColors.StatHp });
        canvas.DrawPath(Below(cx, cy, r, -2), new global::Worldloom.Interfaz.Paint { Color = UiColors.Ink, Style = PaintingStyle.Stroke, StrokeWidth = line });
    }

    public override void Paint(Canvas canvas, Size size)
    {
        var step = size.Width / Hearts.Max;
        for (int i = 0; i < Hearts.Max; i++)
        {
            var fill = System.Math.Clamp((value - i * Hearts.Each) / Hearts.Each, 0, 1);
            // El que se acaba de llenar salta.
            var done = fill >= 1 && before < (i + 1) * Hearts.Each && since > 0;
            var jump = done ? 0.35 * System.Math.Max(0, System.Math.Sin(System.Math.PI * System.Math.Clamp((since - 0.5) / 0.6, 0, 1))) : 0;
            double cx = step * (i + 0.5), cy = size.Height / 2, r = 16 * k * (1 + jump);
            canvas.DrawPath(Below(cx, cy, r, -2), new global::Worldloom.Interfaz.Paint { Color = UiColors.Ink.WithValues(alpha: 0.12) });
            if (fill > 0) canvas.DrawPath(Below(cx, cy, r, 0.93 - 1.8 * fill), new global::Worldloom.Interfaz.Paint { Color = UiColors.StatHp });
            canvas.DrawPath(Below(cx, cy, r, -2), new global::Worldloom.Interfaz.Paint { Color = UiColors.Ink, Style = PaintingStyle.Stroke, StrokeWidth = 1.8 * k });
        }
    }

    public override bool ShouldRepaint(CustomPainter old) => true;
}
