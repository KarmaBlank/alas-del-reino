// Traducido de features/interaction/presentation/aim_dot_view.dart.
#nullable disable
namespace Worldloom.Features.Interaction.Presentation;


/// <summary>
/// El punto de mira en el centro exacto (`recursos.md` §5.1.1): blanco
/// con borde oscuro; dorado suave y un poco más grande si lo que está
/// bajo él tiene acción a tu alcance. Pregunta cada cuadro y se rearma
/// solo cuando algo cambia.
/// </summary>
public partial class AimDotView : StatefulWidget
{
    /// <summary>Si se ve ([AimDot.visible]).</summary>
    public readonly System.Func<bool> Visible;
    /// <summary>Si lo que está bajo el punto tiene acción a tu alcance.</summary>
    public readonly System.Func<bool> Action;

    public AimDotView(System.Func<bool> visible, System.Func<bool> action, Key key = null) : base(key: key)
    {
        this.Visible = visible;
        this.Action = action;
    }

    public override State<AimDotView> CreateState()
    {
        return new AimDotViewState();
    }
}

public partial class AimDotViewState : TickerState<AimDotView>
{
    public static readonly DartDuration _dur = new DartDuration(milliseconds: 120L);
    /// <summary>Dorado suave (como el oro del cuaderno, más claro para leerse).</summary>
    public static readonly Color _gold = new Color(0xFFFFD873L);
    public Ticker _ticker;
    public bool _visible = false;
    public bool _action = false;

    public override void InitState()
    {
        base.InitState();
        _visible = ((AimDotView)(object)Widget).Visible();
        _action = ((AimDotView)(object)Widget).Action();
        var o1_ = CreateTicker((DartDuration _1) =>
        {
            bool v = ((AimDotView)(object)Widget).Visible();
            bool a = v && ((AimDotView)(object)Widget).Action();
            if ((v != _visible) || (a != _action))
            {
                SetState(() =>
                {
                    _visible = v;
                    _action = a;
                });
            }
        });
        o1_.Start();
        _ticker = o1_;
    }

    public override void Dispose()
    {
        _ticker.Dispose();
        base.Dispose();
    }

    public override global::Worldloom.Interfaz.Widget Build(BuildContext context)
    {
        double k = UiScale.Of(context);
        double side = AimDot.SizeFor(_action) * k;
        double b = AimDot.Border * k;
        return new RepaintBoundary(child: new Center(child: new AnimatedOpacity(opacity: _visible ? 1.0 : 0.0, duration: _dur, child: new AnimatedContainer(duration: _dur, curve: Curves.EaseOut, width: side + 2L * b, height: side + 2L * b, decoration: new BoxDecoration(shape: BoxShape.Circle, color: _action ? _gold : Colors.White, border: Border.All(color: Colors.Black.WithValues(alpha: 0.45), width: b))))));
    }
}
