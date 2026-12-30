// Traducido de features/creatures/presentation/codex_hints_view.dart.
#nullable disable
namespace Worldloom.Features.Creatures.Presentation;


/// <summary>
/// La tarjeta «Pistas» (`codice_v2.md` §3): el mismo papel y ancho que la
/// guía, en su lugar, cuando la guía terminó. Solo se rearma cuando
/// cambia el texto de las pistas.
/// </summary>
public partial class CodexHintsCard : StatelessWidget
{
    public const double Width = 280.0;
    public readonly CodexHintsController Hints;

    public CodexHintsCard(CodexHintsController hints, Key key = null) : base(key: key)
    {
        this.Hints = hints;
    }

    public override Widget Build(BuildContext context)
    {
        return new ValueListenableBuilder<DartList<CodexHint>>(valueListenable: Hints.View, builder: (BuildContext context2, DartList<CodexHint> v, Widget _1) => new AnimatedSwitcher(duration: UiMotion.Change * 2L, switchInCurve: new Interval(0.5, 1.0, curve: Curves.EaseOut), switchOutCurve: new Interval(0.5, 1.0, curve: Curves.EaseIn), layoutBuilder: (Widget current, DartList<Widget> previous) => new Stack(alignment: Alignment.TopRight, children: D.Build(new DartList<Widget>(), l1_ =>
        {
            l1_.AddAll(previous);
            if (current is { } t2_) l1_.Add(t2_);
        })), child: ((v is null) || v.IsEmpty) ? (Widget)(new SizedBox(default(SizedBox.CtorShrink))) : (Widget)(_card(context2, v))));
    }

    public Widget _card(BuildContext context, DartList<CodexHint> v)
    {
        double k = UiScale.Of(context);
        return new UiCard(key: new ValueKey<string>(v.Map((System.Func<CodexHint, string>)((CodexHint h) => h.Text)).Join("|")), width: Width, padding: new EdgeInsets(default(EdgeInsets.CtorFromLTRB), UiSpace.Md * k, UiSpace.Sm * k, UiSpace.Md * k, UiSpace.Sm * k), child: new Column(crossAxisAlignment: CrossAxisAlignment.Start, mainAxisSize: MainAxisSize.Min, children: D.Build(new DartList<Widget>(), l3_ =>
        {
            l3_.Add(new Text("Pistas del Códice", style: UiText.Label(k)));
            foreach (var h in v)
            {
                l3_.AddAll(DartList<Widget>.Of(new Widget[]
                {
                    new SizedBox(height: UiSpace.Xs * k),
                    new Row(crossAxisAlignment: CrossAxisAlignment.Start, children: DartList<Widget>.Of(new Widget[]
                    {
                        new Text(_icon(h.Kind), style: UiText.Detail(k, color: UiColors.Moss)),
                        new SizedBox(width: UiSpace.Xs * k),
                        new Expanded(child: new Text(h.Text, style: UiText.Detail(k, color: UiColors.Ink))),
                    })),
                }));
            }
            l3_.Add(new SizedBox(height: UiSpace.Xs * k));
            l3_.Add(new Text("F2 ocultar · J el Códice", style: UiText.Detail(k, color: UiColors.Sky)));
        })));
    }

    /// <summary>Forma además del color (`ui.md` R5).</summary>
    public static string _icon(HintKind k)
    {
        return ((string)(k switch
        {
            var c4_ when c4_ == HintKind.Species => "?",
            var c5_ when c5_ == HintKind.Task_ => "○",
            var c6_ when c6_ == HintKind.Legend => "✦",
        }));
    }
}
