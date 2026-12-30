// Traducido de features/coop/presentation/coop_radar.dart.
#nullable disable
namespace Worldloom.Features.Coop.Presentation;


/// <summary>
/// Radar de los demás jugadores (`coop.md` §6.1): arriba es hacia donde
/// miras; los que están lejos quedan en el borde con su distancia.
/// </summary>
public partial class CoopRadar : StatelessWidget
{
    /// <summary>Un color fijo por jugador (por su id en la sala).</summary>
    public static readonly DartList<Color> Palette = DartList<Color>.Unmodifiable(new Color[]
    {
        new Color(0xFFFFC857L),
        new Color(0xFF7FD8FFL),
        new Color(0xFFFF8FABL),
        new Color(0xFFB8F28CL),
        new Color(0xFFD7A6FFL),
    });
    public readonly ValueListenable<DartList<(double Distance, bool Edge, long Height, long Id, string Name, double X, double Y)>> Blips;
    public readonly double Size;

    public CoopRadar(ValueListenable<DartList<(double Distance, bool Edge, long Height, long Id, string Name, double X, double Y)>> blips, Key key = null, double size = 150.0) : base(key: key)
    {
        this.Blips = blips;
        this.Size = size;
    }

    public static Color ColorOf(long id)
    {
        return (id == (-2)) ? new Color(0xFFFF9E38L) : (id < 0) ? new Color(0xFFFFC94DL) : Palette[D.Mod(id, Palette.Length)];
    }

    public override Widget Build(BuildContext context)
    {
        // Crece con la ventana (`ui.md` R3); `size` es a 1080 p.
        double k = UiScale.Of(context);
        return new ValueListenableBuilder<DartList<(double Distance, bool Edge, long Height, long Id, string Name, double X, double Y)>>(valueListenable: Blips, builder: (BuildContext context2, DartList<(double Distance, bool Edge, long Height, long Id, string Name, double X, double Y)> list, Widget _1) => new AnimatedSwitcher(duration: UiMotion.Change, child: list.IsEmpty ? (SingleChildRenderObjectWidget)(new SizedBox(default(SizedBox.CtorShrink))) : (SingleChildRenderObjectWidget)(new IgnorePointer(child: new SizedBox(width: Size * k, height: Size * k, child: new CustomPaint(painter: new RadarPainter(list, k)))))));
    }
}

public partial class RadarPainter : CustomPainter
{
    public readonly DartList<(double Distance, bool Edge, long Height, long Id, string Name, double X, double Y)> Blips;
    public readonly double K;

    public RadarPainter(DartList<(double Distance, bool Edge, long Height, long Id, string Name, double X, double Y)> blips, double k)
    {
        this.Blips = blips;
        this.K = k;
    }

    public override void Paint(Canvas canvas, Size size)
    {
        var c = size.Center(Offset.Zero);
        double r = size.ShortestSide / 2L;
        // Papel del cuaderno (`ui.md`): fondo, borde de tinta y anillos tenues.
        canvas.DrawCircle(c + new Offset(0.0, 3L * K), r - 1L, D.Also(new global::Worldloom.Interfaz.Paint(), o1_ =>
        {
            o1_.Color = UiColors.Shadow;
            o1_.MaskFilter = new MaskFilter(default(MaskFilter.CtorBlur), BlurStyle.Normal, 5L * K);
        }));
        canvas.DrawCircle(c, r - 1L, D.Also(new global::Worldloom.Interfaz.Paint(), o2_ => { o2_.Color = UiColors.Paper; }));
        canvas.DrawCircle(c, r - 1L, D.Also(new global::Worldloom.Interfaz.Paint(), o3_ =>
        {
            o3_.Style = PaintingStyle.Stroke;
            o3_.StrokeWidth = 1.6 * K;
            o3_.Color = UiColors.InkSoft;
        }));
        var ring = new global::Worldloom.Interfaz.Paint();
        ring.Style = PaintingStyle.Stroke;
        ring.StrokeWidth = 1.0;
        ring.Color = UiColors.InkFaint;
        canvas.DrawCircle(c, r * 0.5, ring);
        canvas.DrawLine(c - new Offset(0.0, r - 6L), c + new Offset(0.0, r - 6L), ring);
        canvas.DrawLine(c - new Offset(r - 6L, 0.0), c + new Offset(r - 6L, 0.0), ring);
        // Tú: triángulo hacia arriba.
        var me = new Path();
        me.MoveTo(c.Dx, c.Dy - 7L);
        me.LineTo(c.Dx + 5L, c.Dy + 5L);
        me.LineTo(c.Dx, c.Dy + 2L);
        me.LineTo(c.Dx - 5L, c.Dy + 5L);
        me.Close();
        canvas.DrawPath(me, D.Also(new global::Worldloom.Interfaz.Paint(), o4_ => { o4_.Color = UiColors.Ink; }));
        double inner = r - 8L;
        foreach ((double Distance, bool Edge, long Height, long Id, string Name, double X, double Y) b in Blips)
        {
            var color = CoopRadar.ColorOf(b.Id);
            var v = new Offset(b.X * inner, (-b.Y) * inner);
            // Muy cerca: se separa un poco del centro para no tapar tu flecha.
            if (v.Distance < 14L && b.Distance > 0.5)
            {
                v = (v.Distance < 1e-6) ? new Offset(0.0, -14.0) : (v / v.Distance) * 14.0;
            }
            var p = c + v;
            var stroke = new global::Worldloom.Interfaz.Paint();
            stroke.Style = PaintingStyle.Stroke;
            stroke.StrokeWidth = 1.2;
            stroke.Color = UiColors.Ink;
            if (b.Id == (-2))
            {
                // El claro de práctica: un rombo ⟡, como en la tarjeta de la guía.
                double s = (b.Edge ? 6L : 7L) * K;
                var d = new Path();
                d.MoveTo(p.Dx, p.Dy - s);
                d.LineTo(p.Dx + s * 0.75, p.Dy);
                d.LineTo(p.Dx, p.Dy + s);
                d.LineTo(p.Dx - s * 0.75, p.Dy);
                d.Close();
                var o5_ = canvas;
                o5_.DrawPath(d, D.Also(new global::Worldloom.Interfaz.Paint(), o6_ => { o6_.Color = color; }));
                o5_.DrawPath(d, stroke);
            }
            else
            {
                var o7_ = canvas;
                o7_.DrawCircle(p, b.Edge ? 4.0 : 5.0, D.Also(new global::Worldloom.Interfaz.Paint(), o8_ => { o8_.Color = color; }));
                o7_.DrawCircle(p, b.Edge ? 4.0 : 5.0, stroke);
            }
            string arrow = ((string)(b.Height switch
            {
                1 => " ▲",
                var c9_ when c9_ == -1L => " ▼",
                _ => "",
            }));
            string label = b.Edge ? $"{b.Name}{arrow}\n{Radar.FormatDistance(b.Distance)}" : $"{b.Name}{arrow}";
            var tp = new TextPainter(text: new TextSpan(text: label, style: new TextStyle(color: UiColors.Ink, fontSize: UiFontSize.Tiny * K, fontWeight: FontWeight.W700, height: 1.1, shadows: DartList<Shadow>.Unmodifiable(new Shadow[] { new Shadow(blurRadius: 3.0, color: UiColors.PaperSolid) }))), textAlign: TextAlign.Center, textDirection: TextDirection.Ltr);
            tp.Layout(maxWidth: 90L * K);
            // Debajo del punto, o arriba si queda en la parte de abajo.
            bool below = p.Dy < c.Dy + r * 0.45;
            double x = p.Dx - (tp.Width / 2L);
            x = D.Clamp((double)x, -20.0, size.Width + 20L - tp.Width);
            double y = below ? p.Dy + 6L : p.Dy - 6L - tp.Height;
            tp.Paint(canvas, new Offset(x, y));
        }
    }

    public override bool ShouldRepaint(CustomPainter old_)
    {
        RadarPainter old = (RadarPainter)old_;
        return (!D.Identical(old.Blips, Blips)) || (old.K != K);
    }
}
