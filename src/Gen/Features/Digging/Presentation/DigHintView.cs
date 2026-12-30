// Traducido de features/digging/presentation/dig_hint_view.dart.
#nullable disable
namespace Worldloom.Features.Digging.Presentation;


/// <summary>La pista del pico (`picar.md` §1): cómo picar y aplanar.</summary>
public partial class DigHintView : StatelessWidget
{
    public readonly DigController Controller;

    public DigHintView(DigController controller, Key key = null) : base(key: key)
    {
        this.Controller = controller;
    }

    public override Widget Build(BuildContext context)
    {
        return new ValueListenableBuilder<string>(valueListenable: Controller.Hint, builder: (BuildContext context2, string text, Widget _1) => new AnimatedSwitcher(duration: UiMotion.Quick, child: (text is null) ? (Widget)(new SizedBox(default(SizedBox.CtorShrink))) : (Widget)(new UiPrompt(text, key: new ValueKey<string>(text)))));
    }
}
