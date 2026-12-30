// Traducido de features/inventory/presentation/loot_feed_view.dart.
#nullable disable
namespace Worldloom.Features.Inventory.Presentation;


/// <summary>
/// La pila de avisos de botín, abajo a la izquierda (`recursos.md` §8.2):
/// ícono, «+N Nombre» y el total. Se redibuja solo mientras hay avisos.
/// </summary>
public partial class LootFeedView : StatelessWidget
{
    public readonly LootFeed Feed;
    /// <summary>Sube cada cuadro mientras haya avisos.</summary>
    public readonly ValueNotifier<long> Frame;
    /// <summary>El reloj con el que se cargan los avisos.</summary>
    public readonly System.Func<double> Clock;

    public LootFeedView(LootFeed feed, ValueNotifier<long> frame, System.Func<double> clock, Key key = null) : base(key: key)
    {
        this.Feed = feed;
        this.Frame = frame;
        this.Clock = clock;
    }

    public override Widget Build(BuildContext context)
    {
        double k = InventoryUiLib.UiScaleOf(context);
        return new RepaintBoundary(child: new ValueListenableBuilder<long>(valueListenable: Frame, builder: (BuildContext context2, long _1, Widget _2) =>
        {
            double now = Clock();
            return new Column(mainAxisSize: MainAxisSize.Min, crossAxisAlignment: CrossAxisAlignment.Start, children: D.Build(new DartList<Widget>(), l1_ =>
            {
                foreach (var e in Feed.Entries)
                {
                    l1_.Add(_row(e, now, k));
                }
            }));
        }));
    }

    public Widget _row(LootEntry e, double now, double k)
    {
        double a = LootFeed.Alpha(e, now);
        double pulse = LootFeed.Pulse(e, now);
        var name = Items.Of(e.Id).Name;
        return new Opacity(opacity: a, child: new Transform(default(Transform.CtorTranslate), offset: new Offset((-14L) * k * (1L - a), 0.0), child: new Padding(padding: new EdgeInsets(default(EdgeInsets.CtorOnly), top: 4L * k), child: new Container(padding: new EdgeInsets(default(EdgeInsets.CtorFromLTRB), 6L * k, 3L * k, 12L * k, 3L * k), decoration: new BoxDecoration(color: Notebook.Paper, borderRadius: new BorderRadius(default(BorderRadius.CtorCircular), 10.0), border: Border.All(color: Color.Lerp(Notebook.InkSoft, Notebook.Gold, pulse), width: 1.6 + pulse * 1.2)), child: new Row(mainAxisSize: MainAxisSize.Min, children: DartList<Widget>.Of(new Widget[]
        {
            new ItemIcon(e.Id, size: 28L * k),
            new SizedBox(width: 8L * k),
            new Transform(default(Transform.CtorScale), scale: 1L + 0.12 * pulse, alignment: Alignment.CenterLeft, child: new Text($"+{e.Amount} {name}", style: Notebook.Text(15L * k, bold: true))),
            new SizedBox(width: 10L * k),
            new Text($"{e.Total}", style: Notebook.Text(13L * k, color: Notebook.InkSoft)),
        }))))));
    }
}
