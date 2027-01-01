#nullable disable
namespace Worldloom.Features.Inventory.Presentation;

/// <summary>Recetas nuevas: sus dibujos y dos palabras, chico y a la derecha (`ui.md` §12.7).</summary>
public class RecipeNewsView(RecipeNews news, ValueNotifier<long> tick, System.Func<double> clock) : StatelessWidget
{
    public override Widget Build(BuildContext context)
    {
        var k = UiScale.Of(context);
        return new RepaintBoundary(child: new ValueListenableBuilder<long>(valueListenable: tick, builder: (_, _, _) =>
        {
            if (news.Now.Count == 0) return new SizedBox(default(SizedBox.CtorShrink));
            var row = new DartList<Widget>();
            for (int i = 0; i < news.Now.Count && i < RecipeNews.MaxIcons; i++) row.Add(new ItemIcon(news.Now[i], size: 26 * k));
            row.Add(new SizedBox(width: 8 * k));
            row.Add(new Text(news.Title, style: UiText.Detail(k, color: UiColors.OnWorld).CopyWith(shadows: UiShadows.Text)));
            return new Opacity(opacity: news.Alpha(clock()), child: new Row(mainAxisSize: MainAxisSize.Min, children: row));
        }));
    }
}

/// <summary>Una línea suelta sobre la barra, sin tarjeta: por qué no se pudo lo que intentaste (`ui.md` §12.7).</summary>
public class PlainNotice(string line, string detail = null, Key key = null) : StatelessWidget(key)
{
    public override Widget Build(BuildContext context)
    {
        var k = UiScale.Of(context);
        var l = DartList<Widget>.Of([new Text(KeyMap.InText(line), textAlign: TextAlign.Center, style: UiText.Body(k, color: UiColors.OnWorld).CopyWith(shadows: UiShadows.Text))]);
        if (detail is not null) l.Add(new Text(KeyMap.InText(detail), textAlign: TextAlign.Center, style: UiText.Detail(k, color: UiColors.OnWorld).CopyWith(shadows: UiShadows.Text)));
        return new Column(mainAxisSize: MainAxisSize.Min, children: l);
    }
}
