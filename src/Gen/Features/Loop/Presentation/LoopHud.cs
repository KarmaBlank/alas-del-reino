// Traducido de features/loop/presentation/loop_hud.dart.
#nullable disable
namespace Worldloom.Features.Loop.Presentation;


/// <summary>
/// Plumas, faroles y avisos de nivel (`coop_loop.md` §2), en la columna de
/// arriba al centro (zona B, `ui.md` §6). Tarjeta de papel que aparece
/// unos segundos y se va con fundido; al subir de nivel, borde de oro.
/// </summary>
public partial class LoopHudView : StatelessWidget
{
    public readonly ValueListenable<(string Detail, bool LevelUp, string Line)?> Hud;

    public LoopHudView(ValueListenable<(string Detail, bool LevelUp, string Line)?> hud, Key key = null) : base(key: key)
    {
        this.Hud = hud;
    }

    public override Widget Build(BuildContext context)
    {
        double k = UiScale.Of(context);
        return new ValueListenableBuilder<(string Detail, bool LevelUp, string Line)?>(valueListenable: Hud, builder: (BuildContext context2, (string Detail, bool LevelUp, string Line)? h, Widget _1) => new AnimatedSwitcher(duration: UiMotion.Change, child: (h is null) ? (Widget)(new SizedBox(default(SizedBox.CtorShrink))) : (Widget)(new UiCard(key: new ValueKey<bool>(h.Value.LevelUp), highlight: h.Value.LevelUp ? 1.0 : 0.0, child: new Column(crossAxisAlignment: CrossAxisAlignment.Start, mainAxisSize: MainAxisSize.Min, children: D.Build(new DartList<Widget>(), l1_ =>
        {
            l1_.Add(new Row(mainAxisSize: MainAxisSize.Min, children: DartList<Widget>.Of(new Widget[]
            {
                new Icon(Icons.AutoAwesome, size: 22L * k, color: UiColors.Gold),
                new SizedBox(width: UiSpace.Sm * k),
                new Text(h.Value.Line, style: h.Value.LevelUp ? UiText.Subtitle(k, color: UiColors.GoldInk) : UiText.Body(k).CopyWith(fontWeight: FontWeight.W700)),
            })));
            if (h.Value.Detail is not null)
            {
                l1_.Add(new Text(h.Value.Detail, style: UiText.Detail(k)));
            }
        }))))));
    }
}
