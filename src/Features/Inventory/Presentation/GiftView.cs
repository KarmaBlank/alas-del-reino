#nullable disable
namespace Worldloom.Features.Inventory.Presentation;

/// <summary>Lo que te acaban de dar, grande y al medio, con rayos de luz detrás (`ui.md` §12.4).</summary>
public class GiftView(Gifts gifts) : StatelessWidget
{
    public override Widget Build(BuildContext context)
    {
        var k = UiScale.Of(context);
        return new RepaintBoundary(child: new ValueListenableBuilder<long>(valueListenable: gifts.Tick, builder: (_, _, _) =>
        {
            if (gifts.Now is not { } g) return new SizedBox(default(SizedBox.CtorShrink));
            var words = new DartList<Widget> { new Text(g.Title, style: UiText.Title(k), textAlign: TextAlign.Center) };
            if (g.Detail is not null) words.Add(new Text(KeyMap.InText(g.Detail), style: UiText.Body(k), textAlign: TextAlign.Center));
            return new Align(alignment: new Alignment(0.0, -0.3), child: new Opacity(opacity: Gifts.Alpha(gifts.T), child: new Column(mainAxisSize: MainAxisSize.Min, children: DartList<Widget>.Of(
            [
                new SizedBox(width: 420 * k, height: 200 * k, child: new CustomPaint(painter: new Rays(gifts.T), child: new Center(child: Picture(g, 112 * k * Gifts.Scale(gifts.T), k)))),
                new ConstrainedBox(constraints: new BoxConstraints(maxWidth: 520 * k), child: new UiCard(highlight: 1.0, padding: new EdgeInsets(default(EdgeInsets.CtorSymmetric), horizontal: UiSpace.Xl * k, vertical: UiSpace.Md * k), child: new Column(mainAxisSize: MainAxisSize.Min, children: words))),
            ]))));
        }));
    }

    static Widget Picture(Gift g, double size, double k)
    {
        if (g.Pal is not null) return new PortraitView(g.Pal, null, g.Pal.Species.Palette.Base, size * 1.5);
        if (g.Power is "vida" or "estamina") return new HudIconView(g.Power == "vida" ? HudIcon.Vida : HudIcon.Estamina, size: size);
        if (g.Power is not null) return new ItemIcon(g.Power, size: size);
        var l = new DartList<Widget>();
        var each = g.Items.Length > 1 ? size * 0.75 : size;
        foreach (var e in g.Items.Entries)
        {
            var one = new DartList<Widget> { new ItemIcon((string)e.Key, size: each) };
            if (D.L(e.Value) > 1) one.Add(new Positioned(right: 0.0, bottom: 0.0, child: new Text($"{D.L(e.Value)}", style: UiText.Title(k, color: UiColors.OnWorld).CopyWith(shadows: UiShadows.Text))));
            l.Add(new Padding(padding: new EdgeInsets(default(EdgeInsets.CtorAll), 6 * k), child: new Stack(children: one)));
        }
        return new Row(mainAxisSize: MainAxisSize.Min, children: l);
    }
}

/// <summary>
/// Doce rayos que giran lento: cada uno se abre desde el centro, y su largo late
/// con r = 0,8 + 0,2 sen(3a + t). Se apagan hacia afuera en cuatro capas.
/// </summary>
public class Rays(double t) : CustomPainter
{
    public override void Paint(Canvas canvas, Size size)
    {
        double cx = size.Width / 2, cy = size.Height / 2, reach = size.Height * 0.62;
        for (int layer = 4; layer >= 1; layer--)
        {
            var p = new Path();
            for (int i = 0; i < 12; i++)
            {
                double a = i * System.Math.PI / 6 + t * 0.18, r = reach * layer / 4 * (0.8 + 0.2 * System.Math.Sin(3 * a + t)), w = 0.1;
                p.MoveTo(cx, cy);
                p.LineTo(cx + System.Math.Cos(a - w) * r, cy + System.Math.Sin(a - w) * r);
                p.LineTo(cx + System.Math.Cos(a + w) * r, cy + System.Math.Sin(a + w) * r);
                p.Close();
            }
            canvas.DrawPath(p, new global::Worldloom.Interfaz.Paint { Color = UiColors.Gold.WithValues(alpha: 0.16) });
        }
        for (int i = 4; i >= 1; i--) canvas.DrawCircle(new Offset(cx, cy), reach * 0.2 * i, new global::Worldloom.Interfaz.Paint { Color = UiColors.PaperSolid.WithValues(alpha: 0.13) });
    }

    public override bool ShouldRepaint(CustomPainter old) => true;
}
