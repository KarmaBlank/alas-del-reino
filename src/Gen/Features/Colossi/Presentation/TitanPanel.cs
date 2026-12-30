// Traducido de features/colossi/presentation/titan_panel.dart.
#nullable disable
namespace Worldloom.Features.Colossi.Presentation;


/// <summary>Lo que muestra el panel del titán domado (`colosales.md` §11.4).</summary>
public partial class TitanPanel
{
    /// <summary>«Tortuga de montaña».</summary>
    public readonly string Title;
    /// <summary>«Parada», «Va a su destino · 2,1 km», «Pasea a su aire».</summary>
    public readonly string State;
    /// <summary>Ir, Parar/Seguir y Pasear (1–3): nombre y detalle.</summary>
    public readonly DartList<(string Detail, string Label)> Options;
    /// <summary>Un aviso de la última orden (o null).</summary>
    public readonly string Message;

    public TitanPanel(string title, string state, DartList<(string Detail, string Label)> options, string message = null)
    {
        this.Title = title;
        this.State = state;
        this.Options = options;
        this.Message = message;
    }
}

/// <summary>
/// El panel del titán: abajo al centro (zona E, `ui.md` §6), como el del
/// altar. 1–3 eligen y Esc o E cierran.
/// </summary>
public partial class TitanPanelView : StatelessWidget
{
    public readonly ValueListenable<TitanPanel> Panel;

    public TitanPanelView(ValueListenable<TitanPanel> panel, Key key = null) : base(key: key)
    {
        this.Panel = panel;
    }

    public override Widget Build(BuildContext context)
    {
        return new ValueListenableBuilder<TitanPanel>(valueListenable: Panel, builder: (BuildContext context2, TitanPanel p, Widget _1) => new AnimatedSwitcher(duration: UiMotion.Change, child: (p is null) ? (Widget)(new SizedBox(default(SizedBox.CtorShrink))) : (Widget)(new TitanPanelCard(p, key: new ValueKey<string>("titan")))));
    }
}

public partial class TitanPanelCard : StatelessWidget
{
    public readonly TitanPanel P;

    public TitanPanelCard(TitanPanel p, Key key = null) : base(key: key)
    {
        this.P = p;
    }

    public override Widget Build(BuildContext context)
    {
        double k = UiScale.Of(context);
        return new UiCard(width: 480.0, padding: new EdgeInsets(default(EdgeInsets.CtorFromLTRB), UiSpace.Lg * k, UiSpace.Md * k, UiSpace.Lg * k, UiSpace.Md * k), child: new Column(mainAxisSize: MainAxisSize.Min, crossAxisAlignment: CrossAxisAlignment.Start, children: D.Build(new DartList<Widget>(), l1_ =>
        {
            l1_.Add(new Text(P.Title, style: UiText.Subtitle(k)));
            l1_.Add(new Text(P.State, style: UiText.Detail(k)));
            l1_.Add(new SizedBox(height: UiSpace.Sm * k));
            for (long i = 0; i < P.Options.Length; i++)
            {
                l1_.Add(new Padding(padding: new EdgeInsets(default(EdgeInsets.CtorSymmetric), vertical: 3L * k), child: new Row(crossAxisAlignment: CrossAxisAlignment.Start, children: DartList<Widget>.Of(new Widget[]
                {
                    new UiKey($"{i + 1}"),
                    new SizedBox(width: UiSpace.Sm * k),
                    new Expanded(child: new Column(crossAxisAlignment: CrossAxisAlignment.Start, children: DartList<Widget>.Of(new Widget[]
                    {
                        new Text(P.Options[i].Label, style: UiText.Body(k)),
                        new Text(P.Options[i].Detail, style: UiText.Detail(k)),
                    }))),
                }))));
            }
            if (P.Message is not null)
            {
                l1_.AddAll(DartList<Widget>.Of(new Widget[]
                {
                    new SizedBox(height: UiSpace.Xs * k),
                    new Text(P.Message, style: UiText.Body(k, color: UiColors.Moss)),
                }));
            }
            l1_.Add(new SizedBox(height: UiSpace.Sm * k));
            l1_.Add(new UiKeyLegend(DartList<(string, string)>.Unmodifiable(new (string, string)[] { ("1–3", "elegir"), ("Esc / E", "cerrar") })));
        })));
    }
}
