#nullable disable
namespace Worldloom.Features.Guide.Presentation;

/// <summary>
/// El panel de controles (F1, `guia.md` §4): lo de lo que estás haciendo,
/// abierto; el resto, plegado con un clic para abrirlo.
/// </summary>
public class ControlsPanel(GuideController guide, Key key = null) : StatelessWidget(key)
{
    public override Widget Build(BuildContext context) =>
        new ValueListenableBuilder<bool>(valueListenable: guide.ControlsOpen, builder: (c, open, _) =>
            new UiPanel(open: open, title: "Controles", closeHint: "F1 o Esc cerrar", onClose: () => guide.CloseControls(),
                maxWidth: 1100.0, maxHeight: 760.0,
                child: open ? new ControlsList(guide.Doing(), guide.AskAdvice()) : new SizedBox(default(SizedBox.CtorShrink))));
}

/// <summary>Las secciones, con [first] adelante y abiertas.</summary>
public class ControlsList(DartList<string> first, string advice = null, Key key = null) : StatefulWidget(key)
{
    readonly DartList<string> _first = first;
    readonly string _advice = advice;

    public override State CreateState() => new S();

    /// <summary>Las secciones en el orden en que se ven: primero las de [first].</summary>
    public static System.Collections.Generic.List<(string Title, DartList<(string, string)> Rows)> Order(DartList<string> first)
    {
        var all = System.Linq.Enumerable.ToList(System.Linq.Enumerable.Select(ControlsLib.ControlSections, s => (s.Item1, s.Item2)));
        int Rank(string t) { int i = System.Linq.Enumerable.ToList(first).IndexOf(t); return i < 0 ? int.MaxValue : i; }
        return System.Linq.Enumerable.ToList(System.Linq.Enumerable.OrderBy(all, s => Rank(s.Item1)));
    }

    sealed class S : State<ControlsList>
    {
        readonly System.Collections.Generic.HashSet<string> _open = [];

        public override void InitState()
        {
            base.InitState();
            foreach (var t in Widget._first) _open.Add(t);
        }

        public override Widget Build(BuildContext context)
        {
            double k = UiScale.Of(context);
            // Las abiertas arriba, en columnas; los títulos plegados, juntos debajo.
            DartList<Widget> cols = new(), shut = new();
            foreach (var (title, rows) in Order(Widget._first))
            {
                bool open = _open.Contains(title);
                var col = new DartList<Widget>
                {
                    new GestureDetector(onTap: () => SetState(() => { if (!_open.Remove(title)) _open.Add(title); }),
                        child: new MouseRegion(cursor: SystemMouseCursors.Click, child: new UiSectionTitle(open ? title : $"{title}  +"))),
                };
                if (open)
                {
                    foreach (var (keys, what) in rows)
                    {
                        col.Add(new Padding(padding: new EdgeInsets(default(EdgeInsets.CtorOnly), bottom: UiSpace.Xs * k), child: new Row(crossAxisAlignment: CrossAxisAlignment.Center, children: DartList<Widget>.Of(new Widget[]
                        {
                            new SizedBox(width: 128 * k, child: new Align(alignment: Alignment.CenterLeft, child: new UiKey(keys, raw: title == "Control"))),
                            new SizedBox(width: UiSpace.Sm * k),
                            new Expanded(child: new Text(what, style: UiText.Detail(k, color: UiColors.Ink))),
                        }))));
                    }
                }
                (open ? cols : shut).Add(new SizedBox(width: (open ? 320 : 230) * k, child: new Column(crossAxisAlignment: CrossAxisAlignment.Start, mainAxisSize: MainAxisSize.Min, children: col)));
            }
            Widget Flow(DartList<Widget> w) => new Wrap(spacing: UiSpace.Xl * k, runSpacing: UiSpace.Lg * k, children: w);
            return new SingleChildScrollView(child: new Column(crossAxisAlignment: CrossAxisAlignment.Start, mainAxisSize: MainAxisSize.Min,
                children: DartList<Widget>.Of(new Widget[]
                {
                    Widget._advice is { } tip ? new Padding(padding: new EdgeInsets(default(EdgeInsets.CtorOnly), bottom: UiSpace.Lg * k), child: new Text($"Un consejo: {tip}", style: UiText.Body(k))) : new SizedBox(default(SizedBox.CtorShrink)),
                    Flow(cols), new SizedBox(height: UiSpace.Lg * k), Flow(shut),
                })));
        }
    }
}
