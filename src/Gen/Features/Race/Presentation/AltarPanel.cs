// Traducido de features/race/presentation/altar_panel.dart.
#nullable disable
namespace Worldloom.Features.Race.Presentation;


/// <summary>
/// Lo que muestra el panel del altar de carreras
/// (`carreras_tierra_agua.md` §5.1).
/// </summary>
public partial class AltarPanel
{
    /// <summary>Aérea, de tierra y de agua (1–3).</summary>
    public readonly DartList<(string Detail, string Label, bool Ready)> Options;
    /// <summary>Las pistas abiertas más cercanas: «Pista de agua · 820 u, adelante ✓».</summary>
    public readonly DartList<string> Tracks;
    /// <summary>Un aviso de la última elección (o null).</summary>
    public readonly string Message;

    public AltarPanel(DartList<(string Detail, string Label, bool Ready)> options, DartList<string> tracks, string message = null)
    {
        this.Options = options;
        this.Tracks = tracks;
        this.Message = message;
    }
}

/// <summary>
/// El panel del altar: va en la columna de abajo al centro (zona E,
/// `ui.md` §6), sobre la barra, como el de un aldeano. 1–3 eligen y Esc o
/// E cierran.
/// </summary>
public partial class AltarPanelView : StatelessWidget
{
    public readonly ValueListenable<AltarPanel> Panel;

    public AltarPanelView(ValueListenable<AltarPanel> panel, Key key = null) : base(key: key)
    {
        this.Panel = panel;
    }

    public override Widget Build(BuildContext context)
    {
        return new ValueListenableBuilder<AltarPanel>(valueListenable: Panel, builder: (BuildContext context2, AltarPanel p, Widget _1) => new AnimatedSwitcher(duration: UiMotion.Change, child: (p is null) ? (Widget)(new SizedBox(default(SizedBox.CtorShrink))) : (Widget)(new AltarPanelCard(p, key: new ValueKey<string>("altar")))));
    }
}

public partial class AltarPanelCard : StatelessWidget
{
    public readonly AltarPanel P;

    public AltarPanelCard(AltarPanel p, Key key = null) : base(key: key)
    {
        this.P = p;
    }

    public override Widget Build(BuildContext context)
    {
        double k = UiScale.Of(context);
        return new UiCard(width: 540.0, padding: new EdgeInsets(default(EdgeInsets.CtorFromLTRB), UiSpace.Lg * k, UiSpace.Md * k, UiSpace.Lg * k, UiSpace.Md * k), child: new Column(mainAxisSize: MainAxisSize.Min, crossAxisAlignment: CrossAxisAlignment.Start, children: D.Build(new DartList<Widget>(), l1_ =>
        {
            l1_.Add(new Text("Altar de carreras", style: UiText.Subtitle(k)));
            l1_.Add(new Text("Corre desde tu base, solo o con la sala", style: UiText.Detail(k)));
            l1_.Add(new SizedBox(height: UiSpace.Sm * k));
            for (long i = 0; i < P.Options.Length; i++)
            {
                l1_.Add(new Padding(padding: new EdgeInsets(default(EdgeInsets.CtorSymmetric), vertical: 3L * k), child: _option(k, i, P.Options[i])));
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
            l1_.Add(new Text("Pistas abiertas", style: UiText.Label(k)));
            if (P.Tracks.IsEmpty)
            {
                l1_.Add(new Text("Ninguna cerca todavía", style: UiText.Detail(k)));
            }
            else
            {
                foreach (var t in P.Tracks)
                {
                    l1_.Add(new Text(t, style: UiText.Detail(k)));
                }
            }
            l1_.Add(new SizedBox(height: UiSpace.Sm * k));
            l1_.Add(new UiKeyLegend(DartList<(string, string)>.Unmodifiable(new (string, string)[] { ("1–3", "elegir"), ("Esc / E", "cerrar") })));
        })));
    }

    public Widget _option(double k, long i, (string Detail, string Label, bool Ready) o)
    {
        return new Row(crossAxisAlignment: CrossAxisAlignment.Start, children: DartList<Widget>.Of(new Widget[]
        {
            new Opacity(opacity: o.Ready ? 1.0 : 0.45, child: new UiKey($"{i + 1}")),
            new SizedBox(width: UiSpace.Sm * k),
            new Expanded(child: new Column(crossAxisAlignment: CrossAxisAlignment.Start, children: DartList<Widget>.Of(new Widget[]
            {
                new Text(o.Label, style: UiText.Body(k, color: o.Ready ? UiColors.Ink : UiColors.InkMuted)),
                new Text(o.Detail, style: UiText.Detail(k)),
            }))),
        }));
    }
}
