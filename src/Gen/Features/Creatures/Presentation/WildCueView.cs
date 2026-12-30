// Traducido de features/creatures/presentation/wild_cue_view.dart.
#nullable disable
namespace Worldloom.Features.Creatures.Presentation;


/// <summary>
/// Aguantar encima, bajo la mira (`doma_ganada.md` §4): la tecla del
/// tirón con un aro que se cierra, qué hacer en una línea, y las dos
/// barras con su nombre. Sale en cada tirón, no solo la primera vez.
/// </summary>
public partial class WildCueView : StatelessWidget
{
    public readonly ValueListenable<WildCue> Cue;

    public WildCueView(ValueListenable<WildCue> cue, Key key = null) : base(key: key)
    {
        this.Cue = cue;
    }

    public override Widget Build(BuildContext context)
    {
        return new RepaintBoundary(child: new ValueListenableBuilder<WildCue>(valueListenable: Cue, builder: (BuildContext context2, WildCue c, Widget _1) => (c is null) ? (SingleChildRenderObjectWidget)(new SizedBox(default(SizedBox.CtorShrink))) : (SingleChildRenderObjectWidget)(new Align(alignment: new Alignment(0.0, 0.46), child: _body(context2, c)))));
    }

    public Widget _body(BuildContext context, WildCue c)
    {
        double k = UiScale.Of(context);
        var text = UiText.Subtitle(k, color: UiColors.OnWorld).CopyWith(shadows: UiShadows.Text);
        return new Column(mainAxisSize: MainAxisSize.Min, children: DartList<Widget>.Of(new Widget[]
        {
            new SizedBox(width: 200L * k, height: 84L * k, child: new CustomPaint(painter: new CuePainter(c, k), child: new Center(child: (c.Key is null) ? (Transform)(null) : (Transform)(new Transform(default(Transform.CtorScale), scale: 1.7, child: new UiKey(c.Key)))))),
            new SizedBox(height: UiSpace.Xs * k),
            new Text(c.Line, style: text),
            new SizedBox(height: UiSpace.Sm * k),
            _bar(k, "Tu agarre", c.Grip, (c.Grip < 0.35) ? UiColors.StatHp : UiColors.StatStamina),
            new SizedBox(height: UiSpace.Xs * k),
            _bar(k, "Se calma", c.Calm, UiColors.Gold),
        }));
    }

    public Widget _bar(double k, string name, double value, Color color)
    {
        return new Row(mainAxisSize: MainAxisSize.Min, children: DartList<Widget>.Of(new Widget[]
        {
            new SizedBox(width: 92L * k, child: new Text(name, textAlign: TextAlign.Right, style: UiText.Detail(k, color: UiColors.OnWorld).CopyWith(shadows: UiShadows.Text))),
            new SizedBox(width: UiSpace.Sm * k),
            new SizedBox(width: 190L * k, height: 12L * k, child: new CustomPaint(painter: new BarPainter(value, color, k))),
            new SizedBox(width: 92L * k + UiSpace.Sm * k),
        }));
    }
}

public partial class BarPainter : CustomPainter
{
    public readonly double Value;
    public readonly double K;
    public readonly global::Worldloom.Interfaz.Color Color;

    public BarPainter(double value, global::Worldloom.Interfaz.Color color, double k)
    {
        this.Value = value;
        this.Color = color;
        this.K = k;
    }

    public override void Paint(Canvas canvas, Size size)
    {
        var r = new Radius(default(Radius.CtorCircular), size.Height / 2L);
        var all = Offset.Zero & size;
        canvas.DrawRRect(new RRect(default(RRect.CtorFromRectAndRadius), all, r), D.Also(new global::Worldloom.Interfaz.Paint(), o1_ => { o1_.Color = UiColors.Paper.WithValues(alpha: 0.6); }));
        if (Value > 0L)
        {
            var o2_ = canvas;
            o2_.Save();
            o2_.ClipRRect(new RRect(default(RRect.CtorFromRectAndRadius), all, r));
            o2_.DrawRect(new Rect(default(Rect.CtorFromLTWH), 0.0, 0.0, size.Width * Value, size.Height), D.Also(new global::Worldloom.Interfaz.Paint(), o3_ => { o3_.Color = Color; }));
            o2_.Restore();
        }
        canvas.DrawRRect(new RRect(default(RRect.CtorFromRectAndRadius), all, r), D.Also(new global::Worldloom.Interfaz.Paint(), o4_ =>
        {
            o4_.Style = PaintingStyle.Stroke;
            o4_.StrokeWidth = 1.6 * K;
            o4_.Color = UiColors.Ink;
        }));
    }

    public override bool ShouldRepaint(CustomPainter old_)
    {
        BarPainter old = (BarPainter)old_;
        return (old.Value != Value) || (old.Color != Color) || (old.K != K);
    }
}

/// <summary>El aro que se cierra sobre la tecla y las flechas hacia donde tira.</summary>
public partial class CuePainter : CustomPainter
{
    public readonly WildCue Cue;
    public readonly double K;

    public CuePainter(WildCue cue, double k)
    {
        this.Cue = cue;
        this.K = k;
    }

    public override void Paint(Canvas canvas, Size size)
    {
        var b = Cue.Buck;
        if (b is null)
        {
            return;
        }
        var c = size.Center(Offset.Zero);
        Color color = Cue.Leaning ? UiColors.StatStamina : (Cue.Pulling ? UiColors.StatHp : UiColors.Gold);
        global::Worldloom.Interfaz.Paint ring(double w, Color color2)
        {
            var o5_ = new global::Worldloom.Interfaz.Paint();
            o5_.Style = PaintingStyle.Stroke;
            o5_.StrokeWidth = w * K;
            o5_.Color = color2;
            return o5_;
        }
        // Al tocar la tecla, tira.
        double radius = (27L + 15L * Cue.Lead) * K;
        var o6_ = canvas;
        o6_.DrawCircle(c, radius, ring(7.0, UiColors.Scrim));
        o6_.DrawCircle(c, radius, ring(4.0, color));
        // Tres flechas hacia el lado del tirón (abajo si frena).
        var dir = new Offset(b.X, -b.Y);
        var side = new Offset(-dir.Dy, dir.Dx);
        if (b == Buck.Stop)
        {
            // A los dos lados de la tecla, apuntando abajo: el texto va debajo.
            foreach (double x in DartList<double>.Of(new double[] { -66.0, 66.0 }))
            {
                _arrow(canvas, c + new Offset(x * K, 0.0), dir, side, color);
            }
            return;
        }
        for (long i = 0; i < 3; i++)
        {
            _arrow(canvas, c + (dir * ((52 + 16 * i) * K)), dir, side, color);
        }
    }

    public void _arrow(Canvas canvas, Offset at, Offset dir, Offset side, Color color)
    {
        double s = 9L * K;
        var path = new Path();
        path.MoveTo((at - (dir * s) + (side * s)).Dx, (at - (dir * s) + (side * s)).Dy);
        path.LineTo(at.Dx, at.Dy);
        path.LineTo((at - (dir * s) - (side * s)).Dx, (at - (dir * s) - (side * s)).Dy);
        foreach (var it7_ in DartList<(double, Color)>.Of(new (double, Color)[] { (8.0, UiColors.Scrim), (4.5, color) }))
        {
            double w = it7_.Item1;
            var c = it7_.Item2;
            canvas.DrawPath(path, D.Also(new global::Worldloom.Interfaz.Paint(), o8_ =>
            {
                o8_.Style = PaintingStyle.Stroke;
                o8_.StrokeCap = StrokeCap.Round;
                o8_.StrokeJoin = StrokeJoin.Round;
                o8_.StrokeWidth = w * K;
                o8_.Color = c;
            }));
        }
    }

    public override bool ShouldRepaint(CustomPainter old_)
    {
        CuePainter old = (CuePainter)old_;
        return (!D.Eq(old.Cue, Cue)) || (old.K != K);
    }
}
