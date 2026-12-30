// Traducido de features/creatures/presentation/taming_view.dart.
#nullable disable
namespace Worldloom.Features.Creatures.Presentation;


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
