#nullable disable
namespace Worldloom.Features.Villages.Presentation;
using Paint = global::Worldloom.Interfaz.Paint;

/// <summary>La charla y el comercio a pantalla completa (`ui.md` §12.6).</summary>
public sealed class TalkView(VillageController c, Gifts gifts) : StatelessWidget
{
    static readonly Color Cream = new(0xFFF3E6C4L), Dim = new(0xB8FFF8EAL), Dark = new(0xC0101A26L), Half = new(0xC8101A26L), Clear = new(0x00101A26L);
    static readonly DartList<Shadow> Soft = DartList<Shadow>.Of([new Shadow(color: new Color(0xCC0E1722L), blurRadius: 12.0), new Shadow(color: new Color(0x990E1722L), blurRadius: 3.0, offset: new Offset(0.0, 1.0))]);

    public override Widget Build(BuildContext context) => new ListenableBuilder(listenable: Listenable.Merge(DartList<Listenable>.Of([c.Panel, c.MenuTick])), builder: (b, _) =>
    {
        double k = UiScale.Of(b);
        var p = c.Panel.Value;
        return new AnimatedSwitcher(duration: UiMotion.Change, child: p is null ? new SizedBox(default(SizedBox.CtorShrink), key: new ValueKey<string>("nada")) : new GestureDetector(key: new ValueKey<string>("charla"), behavior: HitTestBehavior.Opaque, onTap: c.Whole, child: new Listener(onPointerSignal: e => { if (e is PointerScrollEvent w) { c.Menu.Move(w.ScrollDelta.Dy > 0 ? 1 : -1); c.MenuTick.Value++; } }, child: new Stack(children: DartList<Widget>.Of(
        [
            Shade(new Alignment(0.0, 1.0), new Alignment(0.0, 0.0)),
            Shade(new Alignment(1.0, 0.0), new Alignment(-0.1, 0.0), Half),
            new Positioned(left: 110 * k, bottom: 74 * k, width: 900 * k, height: 250 * k, child: Said(k, p)),
            new Positioned(right: 110 * k, top: 110 * k, bottom: 110 * k, width: (p.Deals ? 620 : 520) * k, child: new Align(alignment: new Alignment(0.0, 0.25), child: p.Deals ? Deals(k, p) : List(k, p))),
            new Positioned(right: 110 * k, bottom: 44 * k, child: Keys(k, p)),
            new Positioned(default(Positioned.CtorFill), child: new IgnorePointer(child: new GiftView(gifts))),
        ])))));
    });

    static Widget Shade(Alignment from, Alignment to, Color color = null) => new Positioned(default(Positioned.CtorFill), child: new IgnorePointer(child: new DecoratedBox(decoration: new BoxDecoration(gradient: new LinearGradient(colors: DartList<Color>.Of([color ?? Dark, Clear]), begin: from, end: to)))));

    // ── Lo que dice ────────────────────────────────────────────────────
    Widget Said(double k, VillagePanel p)
    {
        string line = p.Deals ? p.Talk : p.Message ?? p.Talk;
        bool whole = c.LineWhole;
        var big = new TextStyle(fontFamily: "Georgia", fontSize: 29 * k, color: Cream, height: 1.32, shadows: Soft);
        var head = new DartList<Widget> { new Text(p.Title, style: new TextStyle(fontFamily: "Georgia", fontSize: 42 * k, color: Cream, shadows: Soft)) };
        if (p.Friend is { } f)
        {
            head.Add(new SizedBox(width: 20 * k));
            head.Add(new SizedBox(width: TalkMenu.Hearts * 26 * k, height: 26 * k, child: new CustomPaint(painter: new FriendHearts(TalkMenu.Filled(f), k))));
        }
        return new Column(crossAxisAlignment: CrossAxisAlignment.Start, children: DartList<Widget>.Of(
        [
            new Row(mainAxisSize: MainAxisSize.Min, children: head),
            new Text(p.Subtitle, style: UiText.Detail(k, color: Dim).CopyWith(shadows: Soft)),
            new SizedBox(height: 14 * k),
            // Lo que falta por decir ocupa su lugar sin verse: el texto no salta de renglón.
            new TweenAnimationBuilder<double>(key: new ValueKey<string>($"{whole} {line}"), tween: new Tween<double>(begin: whole ? line.Length : 0.0, end: line.Length), duration: new DartDuration(milliseconds: whole ? 1 : (long)(line.Length * 1000 / TalkMenu.LettersPerSecond)), curve: Curves.Linear, builder: (_, n, _) =>
            {
                int at = System.Math.Clamp((int)n, 0, line.Length);
                return new Text(default(Text.CtorRich), new TextSpan(children: DartList<InlineSpan>.Of([new TextSpan(line[..at], style: big), new TextSpan(line[at..], style: big.CopyWith(color: new Color(0x00F3E6C4L), shadows: new DartList<Shadow>()))])));
            }),
        ]));
    }

    // ── Opciones ───────────────────────────────────────────────────────
    Widget List(double k, VillagePanel p)
    {
        var l = new DartList<Widget>();
        for (int n = 0; n < c.Menu.Choices.Count; n++)
        {
            int i = n;
            var o = c.Menu.Choices[i];
            bool on = i == c.Menu.Selected;
            var ink = on ? Cream : o.Ready ? UiColors.OnWorld : Dim;
            var words = new DartList<Widget> { new Text(o.Label, style: UiText.Title(k, color: ink).CopyWith(fontSize: 25 * k, shadows: Soft)) };
            if (o.Detail is not null) words.Add(new Text(o.Detail, style: UiText.Detail(k, color: Dim).CopyWith(shadows: Soft)));
            var row = new DartList<Widget> { new AnimatedContainer(duration: UiMotion.Quick, width: (on ? 26 : 0) * k, height: 2.5 * k, margin: new EdgeInsets(default(EdgeInsets.CtorOnly), right: (on ? 12 : 0) * k), color: UiColors.Gold) };
            if (o.Item is not null) { row.Add(new ItemIcon(o.Item, size: 42 * k)); row.Add(new SizedBox(width: 12 * k)); }
            row.Add(new Expanded(child: new Column(mainAxisSize: MainAxisSize.Min, crossAxisAlignment: CrossAxisAlignment.Start, children: words)));
            l.Add(Tap(i, () => { c.Mark(i); c.Accept(); }, new Padding(padding: new EdgeInsets(default(EdgeInsets.CtorSymmetric), vertical: 8 * k), child: new Row(children: row)), hover: true));
        }
        return new Column(mainAxisSize: MainAxisSize.Min, crossAxisAlignment: CrossAxisAlignment.Start, children: l);
    }

    Widget Tap(int i, System.Action tap, Widget child, bool hover) => new MouseRegion(cursor: SystemMouseCursors.Click, onEnter: hover ? _ => c.Mark(i) : null, child: new GestureDetector(behavior: HitTestBehavior.Opaque, onTap: tap, child: child));

    // ── Comerciar ──────────────────────────────────────────────────────
    Widget Deals(double k, VillagePanel p)
    {
        var l = new DartList<Widget> { new Text("Comerciar", style: UiText.Title(k)), new SizedBox(height: UiSpace.Md * k) };
        for (int n = 0; n < c.Menu.Choices.Count; n++) { int i = n; l.Add(Tap(i, () => c.Mark(i), Deal(k, c.Menu.Choices[i].Deal, i == c.Menu.Selected), hover: false)); l.Add(new SizedBox(height: UiSpace.Sm * k)); }
        if (p.More) l.Add(new Padding(padding: new EdgeInsets(default(EdgeInsets.CtorOnly), left: UiSpace.Md * k, top: 2 * k), child: new Text("Tendrá más ofertas cuando sean amigos", style: UiText.Detail(k))));
        l.Add(new Container(height: 1 * k, color: UiColors.InkFaint, margin: new EdgeInsets(default(EdgeInsets.CtorSymmetric), vertical: UiSpace.Md * k)));
        var s = c.Menu.Choices[c.Menu.Selected].Deal;
        var about = new DartList<Widget> { new Text($"{Items.Of(s.Get).Name} ×{s.GetCount}", style: UiText.Subtitle(k)) };
        if (ItemUse.What(s.Get) is { } what) about.Add(new Text(what, style: UiText.Detail(k, color: UiColors.Ink)));
        about.Add(new SizedBox(height: UiSpace.Xs * k));
        about.Add(new Text($"{Items.Of(s.Give).Name}: {s.Have} / {s.GiveCount}", style: UiText.Detail(k, color: s.Have >= s.GiveCount ? UiColors.Ink : UiColors.Ember)));
        // Un renglón fijo: el botón no se mueve al cambiar.
        string told = c.SaidFor == c.Menu.Selected ? p.Message : null, say = told ?? (s.Left <= 0 ? s.Why : null);
        about.Add(new Text(say ?? " ", style: UiText.Detail(k, color: told is not null && told != s.Why ? UiColors.Moss : UiColors.Ember)));
        l.Add(new Row(crossAxisAlignment: CrossAxisAlignment.Center, children: DartList<Widget>.Of(
        [
            new ItemIcon(s.Get, size: 72 * k),
            new SizedBox(width: UiSpace.Lg * k),
            new Expanded(child: new Column(mainAxisSize: MainAxisSize.Min, crossAxisAlignment: CrossAxisAlignment.Start, children: about)),
            new SizedBox(width: UiSpace.Md * k),
            new UiButton(label: "Cambiar", primary: true, enabled: s.Why is null, onTap: () => c.Choose(c.Menu.Selected)),
        ])));
        return new UiCard(width: 620.0, padding: new EdgeInsets(default(EdgeInsets.CtorAll), UiSpace.Xl * k), child: new Column(mainAxisSize: MainAxisSize.Min, crossAxisAlignment: CrossAxisAlignment.Start, children: l));
    }

    static Widget Deal(double k, TalkDeal d, bool on)
    {
        Widget Thing(string item, long n, bool ok) => new SizedBox(width: 158 * k, child: new Row(children: DartList<Widget>.Of(
        [
            new ItemIcon(item, size: 46 * k),
            new SizedBox(width: 8 * k),
            new Text($"×{n}", style: UiText.Subtitle(k, color: ok ? UiColors.Ink : UiColors.Ember)),
        ])));
        var row = new DartList<Widget>
        {
            Thing(d.Give, d.GiveCount, d.Have >= d.GiveCount),
            new SizedBox(width: 46 * k, height: 18 * k, child: new CustomPaint(painter: new DealArrow(k))),
            new SizedBox(width: 18 * k),
            Thing(d.Get, d.GetCount, true),
            new Expanded(child: d.Market == 0 ? new SizedBox(default(SizedBox.CtorShrink)) : new Text(d.Market > 0 ? "Escasea" : "Abunda", style: UiText.Detail(k, color: d.Market > 0 ? UiColors.GoldInk : UiColors.Moss))),
            new SizedBox(width: VillageRules.TradesPerDay * 15 * k, height: 14 * k, child: new CustomPaint(painter: new UsesLeft(d.Left, k))),
        };
        return new AnimatedContainer(duration: UiMotion.Quick, padding: new EdgeInsets(default(EdgeInsets.CtorSymmetric), horizontal: UiSpace.Md * k, vertical: UiSpace.Sm * k), decoration: new BoxDecoration(color: on ? UiColors.Gold.WithValues(alpha: 0.24) : UiColors.PaperDeep.WithValues(alpha: 0.6), borderRadius: new BorderRadius(default(BorderRadius.CtorCircular), UiRadius.Md * k), border: Border.All(color: on ? UiColors.Gold : UiColors.InkFaint, width: 2 * k)),
            child: new Opacity(opacity: d.Left > 0 ? 1.0 : 0.45, child: new Row(children: row)));
    }

    static Widget Keys(double k, VillagePanel p)
    {
        Widget One(string key, string what) => new Row(mainAxisSize: MainAxisSize.Min, children: DartList<Widget>.Of([new UiKey(key), new SizedBox(width: 6 * k), new Text(what, style: UiText.Detail(k, color: UiColors.OnWorld).CopyWith(shadows: Soft))]));
        return new Row(mainAxisSize: MainAxisSize.Min, children: DartList<Widget>.Of([One("E", p.Deals ? "cambiar" : "elegir"), new SizedBox(width: 22 * k), One("Esc", p.Root ? "salir" : "volver")]));
    }
}

/// <summary>Lo que dice alguien al pasar: un subtítulo, sin tarjeta (`ui.md` §12.5).</summary>
public sealed class PassingLine(string who, string line, Key key = null) : StatelessWidget(key)
{
    static readonly DartList<Shadow> Soft = DartList<Shadow>.Of([new Shadow(color: new Color(0xE60E1722L), blurRadius: 9.0), new Shadow(color: new Color(0xCC0E1722L), blurRadius: 3.0, offset: new Offset(0.0, 1.0))]);
    public override Widget Build(BuildContext context)
    {
        double k = UiScale.Of(context);
        return new ConstrainedBox(constraints: new BoxConstraints(maxWidth: 760 * k), child: new Text(default(Text.CtorRich), new TextSpan(children: DartList<InlineSpan>.Of(
        [
            new TextSpan($"{who}: ", style: UiText.Subtitle(k, color: new Color(0xFFF0CE86L)).CopyWith(shadows: Soft)),
            new TextSpan(line, style: UiText.Subtitle(k, color: UiColors.OnWorld).CopyWith(shadows: Soft)),
        ])), textAlign: TextAlign.Center));
    }
}

/// <summary>Cinco corazones, llenos hasta [value].</summary>
public sealed class FriendHearts(double value, double k) : CustomPainter
{
    public override void Paint(Canvas canvas, Size size)
    {
        double w = size.Width / TalkMenu.Hearts;
        for (int i = 0; i < TalkMenu.Hearts; i++) HeartsPainter.Part(canvas, w * (i + 0.5), size.Height / 2, w * 0.4, 1.6 * k, System.Math.Clamp(value - i, 0, 1), UiColors.OnWorld.WithValues(alpha: 0.28));
    }
    public override bool ShouldRepaint(CustomPainter old) => true;
}

/// <summary>Una flecha: el trazo y dos rectas a 40° de su punta.</summary>
public sealed class DealArrow(double k) : CustomPainter
{
    public override void Paint(Canvas canvas, Size size)
    {
        double y = size.Height / 2, x = size.Width - 2 * k, h = 10 * k;
        var p = new Path();
        p.MoveTo(2 * k, y); p.LineTo(x, y);
        p.MoveTo(x - h * System.Math.Cos(0.7), y - h * System.Math.Sin(0.7)); p.LineTo(x, y); p.LineTo(x - h * System.Math.Cos(0.7), y + h * System.Math.Sin(0.7));
        canvas.DrawPath(p, new Paint { Color = UiColors.InkMuted, Style = PaintingStyle.Stroke, StrokeWidth = 2.6 * k });
    }
    public override bool ShouldRepaint(CustomPainter old) => false;
}

/// <summary>Los cambios que quedan hoy, en puntos.</summary>
public sealed class UsesLeft(long left, double k) : CustomPainter
{
    public override void Paint(Canvas canvas, Size size)
    {
        for (int i = 0; i < VillageRules.TradesPerDay; i++) canvas.DrawCircle(new Offset((i + 0.5) * size.Width / VillageRules.TradesPerDay, size.Height / 2), 4.5 * k, new Paint { Color = i < left ? UiColors.GoldInk : UiColors.InkFaint, Style = i < left ? PaintingStyle.Fill : PaintingStyle.Stroke, StrokeWidth = 1.4 * k });
    }
    public override bool ShouldRepaint(CustomPainter old) => true;
}
