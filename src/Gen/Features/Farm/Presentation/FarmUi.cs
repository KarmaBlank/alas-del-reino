// Traducido de features/farm/presentation/farm_ui.dart.
#nullable disable
namespace Worldloom.Features.Farm.Presentation;


/// <summary>
/// El aviso de la granja (`granja.md` §4): qué hace el clic con la azada,
/// la semilla, la regadera o lo que llevas.
/// </summary>
public partial class FarmHintView : StatelessWidget
{
    public readonly FarmController Controller;

    public FarmHintView(FarmController controller, Key key = null) : base(key: key)
    {
        this.Controller = controller;
    }

    public override Widget Build(BuildContext context)
    {
        return new ValueListenableBuilder<string>(valueListenable: Controller.Hint, builder: (BuildContext context2, string text, Widget _1) => new AnimatedSwitcher(duration: UiMotion.Quick, child: (text is null) ? (Widget)(new SizedBox(default(SizedBox.CtorShrink))) : (Widget)(new UiPrompt(text, key: new ValueKey<string>(text)))));
    }
}
