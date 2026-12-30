// Traducido de features/villages/presentation/village_view.dart.
#nullable disable
namespace Worldloom.Features.Villages.Presentation;


/// <summary>
/// Avisos e invitaciones de las aldeas (`aldeas_y_liga.md` §11): van en
/// la columna de arriba al centro (zona B, `ui.md` §6).
/// </summary>
public partial class VillageNoticeView : StatelessWidget
{
    public readonly VillageController Controller;

    public VillageNoticeView(VillageController controller, Key key = null) : base(key: key)
    {
        this.Controller = controller;
    }

    public override Widget Build(BuildContext context)
    {
        double k = UiScale.Of(context);
        return new ValueListenableBuilder<VillageHud>(valueListenable: Controller.Hud, builder: (BuildContext context2, VillageHud h, Widget _1) => new AnimatedSwitcher(duration: UiMotion.Change, child: (h is null) ? (Widget)(new SizedBox(default(SizedBox.CtorShrink))) : (Widget)(new UiCard(key: new ValueKey<string>(h.Line), child: new Column(mainAxisSize: MainAxisSize.Min, children: D.Build(new DartList<Widget>(), l1_ =>
        {
            l1_.Add(new Text(h.Line, style: UiText.Body(k, color: UiColors.GoldInk).CopyWith(fontWeight: FontWeight.W700)));
            if (h.Detail is not null)
            {
                l1_.Add(new Text(h.Detail, style: UiText.Detail(k)));
            }
        }))))));
    }
}

/// <summary>
/// El panel de un aldeano: va en la columna de abajo al centro (zona E,
/// `ui.md` §6), sobre la barra. Las opciones se eligen con 1–6.
/// </summary>
public partial class VillagePanelView : StatelessWidget
{
    public readonly VillageController Controller;

    public VillagePanelView(VillageController controller, Key key = null) : base(key: key)
    {
        this.Controller = controller;
    }

    public override Widget Build(BuildContext context)
    {
        return new ListenableBuilder(listenable: Listenable.Merge(DartList<Listenable>.Of(new Listenable[] { Controller.Panel, Controller.Speech })), builder: (BuildContext context2, Widget _1) =>
        {
            var p = ((VillagePanel)(object)Controller.Panel.Value);
            (string Line, string Who)? say = (((string Line, string Who)?)(object)Controller.Speech.Value);
            return new AnimatedSwitcher(duration: UiMotion.Change, child: (p is not null) ? (Widget)(new Panel(p, key: new ValueKey<string>(p.Title))) : (Widget)((say is not null) ? (Widget)(new Speech(say.Value.Who, say.Value.Line, key: new ValueKey<string>(say.Value.Line))) : (Widget)(new SizedBox(default(SizedBox.CtorShrink)))));
        });
    }
}

/// <summary>
/// El globo de lo que dice un vecino al pasar (§14.4): uno a la vez,
/// con fondo y letra de cuerpo, para que se lea sin acercarse.
/// </summary>
public partial class Speech : StatelessWidget
{
    public readonly string Who;
    public readonly string Line;

    public Speech(string who, string line, Key key = null) : base(key: key)
    {
        this.Who = who;
        this.Line = line;
    }

    public override Widget Build(BuildContext context)
    {
        double k = UiScale.Of(context);
        return new UiCard(width: 520.0, padding: new EdgeInsets(default(EdgeInsets.CtorFromLTRB), UiSpace.Lg * k, UiSpace.Sm * k, UiSpace.Lg * k, UiSpace.Sm * k), child: new Column(mainAxisSize: MainAxisSize.Min, children: DartList<Widget>.Of(new Widget[]
        {
            new Text(Who, style: UiText.Detail(k)),
            new SizedBox(height: UiSpace.Xs * k),
            new Text($"«{Line}»", textAlign: TextAlign.Center, style: UiText.Body(k).CopyWith(fontStyle: FontStyle.Italic)),
        })));
    }
}

/// <summary>
/// Las dos piezas juntas (avisos arriba, panel abajo), para quien quiera
/// la vista entera en una capa. `world_page` las pone por separado, cada
/// una en su zona.
/// </summary>
public partial class VillageView : StatelessWidget
{
    public readonly VillageController Controller;

    public VillageView(VillageController controller, Key key = null) : base(key: key)
    {
        this.Controller = controller;
    }

    public override Widget Build(BuildContext context)
    {
        return new IgnorePointer(child: new Stack(children: DartList<Widget>.Of(new Widget[]
        {
            new Positioned(top: 150.0, left: 0.0, right: 0.0, child: new Center(child: new VillageNoticeView(controller: Controller))),
            new Positioned(left: 0.0, right: 0.0, bottom: 120.0, child: new Center(child: new VillagePanelView(controller: Controller))),
        })));
    }
}

public partial class Panel : StatelessWidget
{
    public readonly VillagePanel P;

    public Panel(VillagePanel p, Key key = null) : base(key: key)
    {
        this.P = p;
    }

    public override Widget Build(BuildContext context)
    {
        double k = UiScale.Of(context);
        return new UiCard(width: 540.0, padding: new EdgeInsets(default(EdgeInsets.CtorFromLTRB), UiSpace.Lg * k, UiSpace.Md * k, UiSpace.Lg * k, UiSpace.Md * k), child: new Column(mainAxisSize: MainAxisSize.Min, crossAxisAlignment: CrossAxisAlignment.Start, children: D.Build(new DartList<Widget>(), l2_ =>
        {
            l2_.Add(new Text(P.Title, style: UiText.Subtitle(k)));
            l2_.Add(new Text(P.Subtitle, style: UiText.Detail(k)));
            l2_.Add(new SizedBox(height: UiSpace.Sm * k));
            l2_.Add(new Text($"«{P.Talk}»", style: UiText.Body(k).CopyWith(fontStyle: FontStyle.Italic)));
            if (P.Message is not null)
            {
                l2_.AddAll(DartList<Widget>.Of(new Widget[]
                {
                    new SizedBox(height: UiSpace.Xs * k),
                    new Text(P.Message, style: UiText.Body(k, color: UiColors.Moss)),
                }));
            }
            l2_.Add(new SizedBox(height: UiSpace.Sm * k));
            for (long i = 0; i < P.Options.Length && i < 6; i++)
            {
                l2_.Add(new Padding(padding: new EdgeInsets(default(EdgeInsets.CtorSymmetric), vertical: 2L * k), child: new UiKeyHint(keyLabel: $"{i + 1}", action: P.Options[i])));
            }
            l2_.Add(new SizedBox(height: UiSpace.Sm * k));
            l2_.Add(new UiKeyLegend(DartList<(string, string)>.Unmodifiable(new (string, string)[] { ("Esc / E", "cerrar") })));
        })));
    }
}
