// Traducido de features/creatures/presentation/taming_view.dart.
#nullable disable
namespace Worldloom.Features.Creatures.Presentation;


/// <summary>
/// La doma que se entiende (`criaturas.md` §17.10): los corazones grandes
/// sobre una salvaje y el «¡Le encanta!».
/// </summary>
public partial class HeartRow : StatelessWidget
{
    /// <summary>Lado de un corazón a 1080p (px, × `UiScale`).</summary>
    public const double Side = 30.0;
    public readonly (Vector3 At, double Far, long Hearts, string Hint, double Loved, double Progress, double Pulse, string Ride, long Which) Tag;

    public HeartRow((Vector3 At, double Far, long Hearts, string Hint, double Loved, double Progress, double Pulse, string Ride, long Which) tag, Key key = null) : base(key: key)
    {
        this.Tag = tag;
    }

    public override Widget Build(BuildContext context)
    {
        double k = UiScale.Of(context);
        double s = Side * k;
        double gap = UiSpace.Xs * k;
        return new Opacity(opacity: 1L - 0.6 * Tag.Far, child: new Column(mainAxisSize: MainAxisSize.Min, children: D.Build(new DartList<Widget>(), l1_ =>
        {
            if (Tag.Loved > 0L)
            {
                l1_.Add(new Opacity(opacity: D.Clamp((double)System.Math.Min(1.0, System.Math.Min((1L - Tag.Loved) * 9L, Tag.Loved * 6L)), 0.0, 1.0), child: new Padding(padding: new EdgeInsets(default(EdgeInsets.CtorOnly), bottom: UiSpace.Xs * k), child: new Text("¡Le encanta!", style: UiText.Title(k, color: UiColors.OnWorld).CopyWith(shadows: UiShadows.Text)))));
            }
            if (Tag.Hint is var s2_ && s2_ is { } t3_ && t3_ is var hint)
            {
                l1_.Add(new Padding(padding: new EdgeInsets(default(EdgeInsets.CtorOnly), bottom: UiSpace.Xs * k), child: new Text(hint, textAlign: TextAlign.Center, style: UiText.Body(k, color: UiColors.OnWorld).CopyWith(shadows: UiShadows.Text))));
            }
            l1_.Add(new CustomPaint(size: new Size(s * Hearts.Max + gap * (Hearts.Max - 1), s * 1.8), painter: new HeartsPainter(Tag, s, gap)));
            if (Tag.Ride is var s4_ && s4_ is { } t5_ && t5_ is var ride)
            {
                l1_.Add(new Text(ride, style: UiText.Detail(k, color: UiColors.OnWorld).CopyWith(shadows: UiShadows.Text)));
            }
        })));
    }
}

public partial class HeartsPainter : CustomPainter
{
    public readonly (Vector3 At, double Far, long Hearts, string Hint, double Loved, double Progress, double Pulse, string Ride, long Which) Tag;
    public readonly double Side;
    public readonly double Gap;

    public HeartsPainter((Vector3 At, double Far, long Hearts, string Hint, double Loved, double Progress, double Pulse, string Ride, long Which) tag, double side, double gap)
    {
        this.Tag = tag;
        this.Side = side;
        this.Gap = gap;
    }

    /// <summary>Un corazón de lado [s] con la punta abajo, centrado en el origen.</summary>
    public static Path _heart(double s)
    {
        double h = s / 2L;
        var o6_ = new Path();
        o6_.MoveTo(0.0, h * 0.9);
        o6_.CubicTo((-h) * 1.15, h * 0.05, (-h) * 0.95, (-h) * 0.95, 0.0, (-h) * 0.42);
        o6_.CubicTo(h * 0.95, (-h) * 0.95, h * 1.15, h * 0.05, 0.0, h * 0.9);
        o6_.Close();
        return o6_;
    }

    public override void Paint(Canvas canvas, Size size)
    {
        double cy = size.Height / 2L;
        var fill = new global::Worldloom.Interfaz.Paint();
        fill.Color = UiColors.Ember;
        var empty = new global::Worldloom.Interfaz.Paint();
        empty.Color = UiColors.Paper.WithValues(alpha: 0.55);
        var ink = new global::Worldloom.Interfaz.Paint();
        ink.Style = PaintingStyle.Stroke;
        ink.StrokeWidth = System.Math.Max(1.5, Side * 0.08);
        ink.StrokeJoin = StrokeJoin.Round;
        ink.Color = UiColors.Ink;
        var heart = _heart(Side);
        for (long i = 0; i < Hearts.Max; i++)
        {
            double cx = (Side / 2L) + i * (Side + Gap);
            double pulse = (i == Tag.Which) ? Tag.Pulse : 0.0;
            var o7_ = canvas;
            o7_.Save();
            o7_.Translate(cx, cy);
            if (pulse > 0L)
            {
                // Aro de brillo que se abre y se apaga.
                var glow = new global::Worldloom.Interfaz.Paint();
                glow.Style = PaintingStyle.Stroke;
                glow.StrokeWidth = Side * 0.12 * (1L - pulse);
                glow.Color = UiColors.Gold.WithValues(alpha: 0.9 * (1L - pulse));
                canvas.DrawCircle(Offset.Zero, Side * (0.5 + 0.9 * pulse), glow);
                // Salta: 1 → 1,7 → 1.
                double scale = 1L + 0.7 * System.Math.Sin(System.Math.PI * pulse);
                canvas.Scale(scale);
            }
            canvas.DrawPath(heart, empty);
            bool full = i < Tag.Hearts;
            double part = (i == Tag.Hearts) ? Tag.Progress : 0.0;
            if (full || part > 0L)
            {
                // El siguiente se llena desde abajo con lo que lleva.
                canvas.Save();
                if (!full)
                {
                    double top = (Side / 2L) - Side * part;
                    canvas.ClipRect(new Rect(default(Rect.CtorFromLTRB), -Side, top, Side, Side));
                }
                var o8_ = canvas;
                o8_.DrawPath(heart, fill);
                o8_.Restore();
            }
            var o9_ = canvas;
            o9_.DrawPath(heart, ink);
            o9_.Restore();
        }
    }

    public override bool ShouldRepaint(CustomPainter old_)
    {
        HeartsPainter old = (HeartsPainter)old_;
        return (!D.Eq(old.Tag, Tag)) || (old.Side != Side) || (old.Gap != Gap);
    }
}

/// <summary>
/// El aviso grande de la primera vez (`criaturas.md` §17.10.1): los tres
/// caminos, cada uno con su tecla; se cierra solo, con «Entendido»
/// (Enter) o con la X.
/// </summary>
public partial class TameIntroCard : StatelessWidget
{
    /// <summary>La tecla que lo cierra, como se escribe en el botón.</summary>
    public const string CloseKey = "Enter";
    public readonly ValueNotifier<bool> Show;
    /// <summary>Lo cierra (el botón y la X; la tecla la atiende la página).</summary>
    public readonly System.Action OnClose;

    public TameIntroCard(ValueNotifier<bool> show, Key key = null, System.Action onClose = null) : base(key: key)
    {
        this.Show = show;
        this.OnClose = onClose;
    }

    public override Widget Build(BuildContext context)
    {
        double k = UiScale.Of(context);
        return new ValueListenableBuilder<bool>(valueListenable: Show, builder: (BuildContext context2, bool visible, Widget _1) => new Align(alignment: new Alignment(0.0, -0.38), child: new IgnorePointer(ignoring: !visible, child: new UiFade(visible: visible, child: new UiCard(highlight: 1.0, padding: new EdgeInsets(default(EdgeInsets.CtorAll), UiSpace.Xl * k), child: new Stack(clipBehavior: Clip.None, children: DartList<Widget>.Of(new Widget[]
        {
            _body(k),
            new Positioned(top: (-UiSpace.Md) * k, right: (-UiSpace.Md) * k, child: new CloseX(k: k, onTap: OnClose)),
        })))))));
    }

    public Widget _body(double k)
    {
        return new Column(mainAxisSize: MainAxisSize.Min, crossAxisAlignment: CrossAxisAlignment.Start, children: DartList<Widget>.Of(new Widget[]
        {
            new Text("Así se gana a una criatura", style: UiText.Title(k)),
            new SizedBox(height: UiSpace.Lg * k),
            new UiKeyHint(keyLabel: "C", action: "Agáchate cerca y quédate tranquilo"),
            new SizedBox(height: UiSpace.Sm * k),
            new UiKeyHint(keyLabel: "Clic", action: "Con bayas o un pez en la mano, cerca, se lo das (lo que le encanta sale en el Códice, J)"),
            new SizedBox(height: UiSpace.Sm * k),
            new UiKeyHint(keyLabel: "Arma", action: "Si te ataca, véncela"),
            new SizedBox(height: UiSpace.Lg * k),
            new Text("Con 3 ♥: súbete y aguanta · si no se monta, mantén H", style: UiText.Subtitle(k)),
            new SizedBox(height: UiSpace.Lg * k),
            new Row(mainAxisSize: MainAxisSize.Min, children: DartList<Widget>.Of(new Widget[]
            {
                new UiButton(label: "Entendido", primary: true, onTap: OnClose),
                new SizedBox(width: UiSpace.Sm * k),
                new UiKey(CloseKey),
            })),
        }));
    }
}

/// <summary>
/// La X de arriba a la derecha del aviso: un círculo de papel con la
/// cruz de tinta.
/// </summary>
public partial class CloseX : StatelessWidget
{
    public readonly double K;
    public readonly System.Action OnTap;

    public CloseX(double k, System.Action onTap = null)
    {
        this.K = k;
        this.OnTap = onTap;
    }

    public override Widget Build(BuildContext context)
    {
        double s = 26L * K;
        return new MouseRegion(cursor: SystemMouseCursors.Click, child: new GestureDetector(onTap: OnTap, child: new Container(width: s, height: s, decoration: new BoxDecoration(color: UiColors.PaperSolid, shape: BoxShape.Circle, border: Border.All(color: UiColors.Ink, width: 1.4 * K)), child: new CustomPaint(painter: new CrossPainter(1.6 * K)))));
    }
}

/// <summary>La cruz de la X: dos trazos de tinta.</summary>
public partial class CrossPainter : CustomPainter
{
    public readonly double Width;

    public CrossPainter(double width)
    {
        this.Width = width;
    }

    public override void Paint(Canvas canvas, Size size)
    {
        var p = new global::Worldloom.Interfaz.Paint();
        p.Color = UiColors.Ink;
        p.StrokeWidth = Width;
        p.StrokeCap = StrokeCap.Round;
        double a = size.ShortestSide * 0.32;
        var c = size.Center(Offset.Zero);
        var o10_ = canvas;
        o10_.DrawLine(c + new Offset(-a, -a), c + new Offset(a, a), p);
        o10_.DrawLine(c + new Offset(a, -a), c + new Offset(-a, a), p);
    }

    public override bool ShouldRepaint(CustomPainter old_)
    {
        CrossPainter old = (CrossPainter)old_;
        return old.Width != Width;
    }
}
