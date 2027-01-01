// Traducido de features/creatures/presentation/taming_view.dart.
#nullable disable
namespace Worldloom.Features.Creatures.Presentation;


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
