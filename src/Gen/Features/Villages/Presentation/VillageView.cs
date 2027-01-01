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

/// <summary>Lo que dice un vecino al pasar (§14.4): uno a la vez, y nada mientras se habla.</summary>
public partial class VillagePanelView : StatelessWidget
{
    public readonly VillageController Controller;

    public VillagePanelView(VillageController controller, Key key = null) : base(key: key)
    {
        this.Controller = controller;
    }

    public override Widget Build(BuildContext context)
    {
        return new ValueListenableBuilder<(string Line, string Who)?>(valueListenable: Controller.Speech, builder: (BuildContext context2, (string Line, string Who)? say, Widget _1) => new AnimatedSwitcher(duration: UiMotion.Change, child: say is { } s ? (Widget)new PassingLine(s.Who, s.Line, key: new ValueKey<string>(s.Line)) : new SizedBox(default(SizedBox.CtorShrink))));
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
