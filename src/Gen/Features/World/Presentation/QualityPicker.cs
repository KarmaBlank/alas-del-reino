// Traducido de features/world/presentation/quality_picker.dart.
#nullable disable
namespace Worldloom.Features.World.Presentation;


/// <summary>
/// Los botones de calidad de los ajustes (`render_quality.md`, `ui.md`).
///
/// Eligen **al apretar** el botón del mouse (`onPointerDown`), no al
/// soltar: un tap común esperaba el pointer-up y competía en la arena de
/// gestos con el desplazamiento del panel y con la captura del mouse del
/// mundo, y en la prueba del build «no respondían». Además se tragan el
/// clic (opaco): nunca llega al mundo ni lo captura.
/// </summary>
public partial class QualityPicker : StatelessWidget
{
    public readonly QualityMode Selected;
    public readonly System.Action<QualityMode> OnPick;

    public QualityPicker(QualityMode selected, System.Action<QualityMode> onPick, Key key = null) : base(key: key)
    {
        this.Selected = selected;
        this.OnPick = onPick;
    }

    public override Widget Build(BuildContext context)
    {
        return new Wrap(spacing: 4.0, runSpacing: 4.0, children: D.Build(new DartList<Widget>(), l1_ =>
        {
            foreach (var m in QualityMode.Values)
            {
                l1_.Add(new QualityButton(mode: m, selected: m == Selected, onPick: OnPick));
            }
        }));
    }
}

public partial class QualityButton : StatefulWidget
{
    public readonly QualityMode Mode;
    public readonly bool Selected;
    public readonly System.Action<QualityMode> OnPick;

    public QualityButton(QualityMode mode, bool selected, System.Action<QualityMode> onPick)
    {
        this.Mode = mode;
        this.Selected = selected;
        this.OnPick = onPick;
    }

    public override State<QualityButton> CreateState()
    {
        return new QualityButtonState();
    }
}

public partial class QualityButtonState : State<QualityButton>
{
    public bool _hover = false;

    public override global::Worldloom.Interfaz.Widget Build(BuildContext context)
    {
        double k = UiScale.Of(context);
        bool on = ((QualityButton)(object)Widget).Selected;
        return new MouseRegion(cursor: SystemMouseCursors.Click, onEnter: (PointerEnterEvent _1) => { SetState(() => { _hover = true; }); }, onExit: (PointerExitEvent _1) => { SetState(() => { _hover = false; }); }, child: new Listener(behavior: HitTestBehavior.Opaque, onPointerDown: (PointerDownEvent _1) =>
        {
            if (!on)
            {
                ((QualityButton)(object)Widget).OnPick(((QualityButton)(object)Widget).Mode);
            }
        }, child: new Semantics(button: true, selected: on, label: $"Calidad {((QualityButton)(object)Widget).Mode.Label}", child: new AnimatedContainer(duration: UiMotion.Quick, padding: new EdgeInsets(default(EdgeInsets.CtorSymmetric), horizontal: 10.0 * k, vertical: 4.0 * k), decoration: new BoxDecoration(color: on ? UiColors.Gold.WithValues(alpha: 0.28) : _hover ? UiColors.Ink.WithValues(alpha: 0.08) : Colors.Transparent, borderRadius: new BorderRadius(default(BorderRadius.CtorCircular), 12.0 * k), border: Border.All(color: on ? UiColors.Gold : UiColors.InkMuted, width: (on ? 1.5 : 1.0) * k)), child: new Text(on ? $"✓ {((QualityButton)(object)Widget).Mode.Label}" : ((QualityButton)(object)Widget).Mode.Label, style: new TextStyle(fontSize: UiFontSize.Tiny * k, color: UiColors.Ink))))));
    }
}
