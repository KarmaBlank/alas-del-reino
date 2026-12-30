#nullable disable
namespace Worldloom.Features.Creatures.Presentation;

/// <summary>La criatura equipada, para la esquina: qué hace V ahora (null: nada).</summary>
public sealed record EquippedCreature(string Name, long Color, string Key);

/// <summary>
/// La criatura equipada (`criaturas.md` §7.4), sobre el radar: su color, su
/// nombre y lo que hace V con ella. Sin criaturas no se dibuja nada.
/// </summary>
public class EquippedCreatureView(ValueNotifier<EquippedCreature> now, Key key = null) : StatelessWidget(key)
{
    public override Widget Build(BuildContext context) => new ValueListenableBuilder<EquippedCreature>(valueListenable: now, builder: (c, e, _) =>
    {
        if (e is null) return new SizedBox(default(SizedBox.CtorShrink));
        double k = UiScale.Of(c);
        var row = new DartList<Widget>
        {
            new Dot(e.Color, k),
            new SizedBox(width: UiSpace.Sm * k),
            new Text(e.Name, style: UiText.Body(k)),
        };
        if (e.Key != null)
        {
            row.Add(new SizedBox(width: UiSpace.Md * k));
            row.Add(new UiKey("V"));
            row.Add(new SizedBox(width: UiSpace.Xs * k));
            row.Add(new Text(e.Key, style: UiText.Detail(k)));
        }
        return new AnimatedSwitcher(duration: UiMotion.Enter, child: new UiCard(key: new ValueKey<string>($"{e.Name}{e.Key}"), radius: UiRadius.Lg,
            padding: new EdgeInsets(default(EdgeInsets.CtorSymmetric), horizontal: UiSpace.Md * k, vertical: UiSpace.Xs * k),
            child: new Row(mainAxisSize: MainAxisSize.Min, children: row)));
    });
}
