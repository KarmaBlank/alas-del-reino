// Traducido de features/world/presentation/key_notice.dart.
#nullable disable
namespace Worldloom.Features.World.Presentation;


/// <summary>
/// Aviso chico centrado abajo (`ui.md` §13.9): «HUD oculto · F10 para
/// mostrar» o «Herramientas de desarrollo: prendelas en Ajustes». Se ve
/// [show] segundos y se desvanece en el último 0,4 s. Solo lo prende una
/// tecla del jugador: las fotos (`--foto`) ocultan el HUD por código y no
/// lo llaman, así que no sale en ellas.
/// </summary>
public partial class KeyNoticeController : ChangeNotifier
{
    public string Text = "";
    public DartDuration Duration = DartDuration.Zero;
    public long _pulse = 0;

    public long Pulse
    {
        get => _pulse;
    }

    public void Show(string message, DartDuration d)
    {
        Text = message;
        Duration = d;
        _pulse++;
        NotifyListeners();
    }
}

public partial class KeyNotice : StatefulWidget
{
    public readonly KeyNoticeController Controller;

    public KeyNotice(KeyNoticeController controller, Key key = null) : base(key: key)
    {
        this.Controller = controller;
    }

    public override State<KeyNotice> CreateState()
    {
        return new KeyNoticeState();
    }
}

public partial class KeyNoticeState : TickerState<KeyNotice>
{
    private AnimationController _tLate;
    private bool _tLateSet;
    public AnimationController _t
    {
        get
        {
            if (!_tLateSet) { _tLate = new AnimationController(vsync: this); _tLateSet = true; }
            return _tLate;
        }
        set { _tLate = value; _tLateSet = true; }
    }

    public override void InitState()
    {
        base.InitState();
        ((KeyNotice)(object)Widget).Controller.AddListener(_restart);
    }

    public void _restart()
    {
        _t.Duration = ((KeyNotice)(object)Widget).Controller.Duration;
        _t.Forward(from: 0.0);
        SetState(() =>
        {
        });
    }

    public override void Dispose()
    {
        ((KeyNotice)(object)Widget).Controller.RemoveListener(_restart);
        _t.Dispose();
        base.Dispose();
    }

    public override global::Worldloom.Interfaz.Widget Build(BuildContext context)
    {
        return new IgnorePointer(child: new AnimatedBuilder(animation: _t, builder: (BuildContext context2, global::Worldloom.Interfaz.Widget _1) =>
        {
            long ms = ((KeyNotice)(object)Widget).Controller.Duration.InMilliseconds;
            if ((!_t.IsAnimating) || (ms == 0))
            {
                return new SizedBox(default(SizedBox.CtorShrink));
            }
            // Opaco hasta 0,4 s antes del final; después se desvanece.
            double left = (1L - _t.Value) * ms;
            double a = D.Clamp((double)(left / 400L), 0.0, 1.0);
            return new Align(alignment: new Alignment(0.0, 0.86), child: new Opacity(opacity: a, child: new DecoratedBox(decoration: new BoxDecoration(color: new Color(0xAA15171CL), borderRadius: new BorderRadius(default(BorderRadius.CtorCircular), 8.0)), child: new Padding(padding: new EdgeInsets(default(EdgeInsets.CtorSymmetric), horizontal: 14.0, vertical: 7.0), child: new Text(((KeyNotice)(object)Widget).Controller.Text, style: new TextStyle(color: new Color(0xFFEDEBE4L), fontSize: 14.0))))));
        }));
    }
}
public static partial class KeyNoticeLib
{
    /// <summary>Lo que dice el aviso al ocultar el HUD.</summary>
    public const string HudHiddenNotice = "HUD oculto · F10 para mostrar";
    /// <summary>Lo que dice el aviso de F9 con las herramientas apagadas.</summary>
    public const string DevToolsOffNotice = "Herramientas de desarrollo: prendelas en Ajustes";
}
