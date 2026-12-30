// Traducido de features/menu/presentation/window_focus.dart.
#nullable disable
namespace Worldloom.Features.Menu.Presentation;


/// <summary>
/// La ventana del juego con o sin foco (`ui.md` §13.8). Al perderlo
/// (Alt+Tab, otra ventana al frente) avisa con [onLost] para soltar lo que
/// se mantenía, y las teclas que estaban apretadas dejan de contar
/// ([HeldKeys]) hasta que se suelten o se vuelvan a apretar: Windows no
/// manda su «soltar» si se sueltan en otra ventana, y el viajero seguía
/// caminando solo.
/// </summary>
public partial class WindowFocus
{
    /// <summary>
    /// Render sin foco: el mundo quieto (o el coop sin entrada) no necesita
    /// más, y la PC queda libre para lo otro (cuadros por segundo).
    /// </summary>
    public const double AwayFrameRate = 10.0;
    /// <summary>
    /// El paso del primer cuadro al volver (s): sin el salto del tiempo que
    /// estuvo afuera.
    /// </summary>
    public const double ResumeStep = 0.016666666666666666;
    /// <summary>Al perder el foco: soltar lo que se mantiene (H, V, C, E, F…).</summary>
    public readonly System.Action OnLost;
    /// <summary>Si la ventana tiene el foco.</summary>
    public readonly ValueNotifier<bool> Focused = new ValueNotifier<bool>(true);
    public AppLifecycleListener _life;
    public bool _back = false;

    public WindowFocus(System.Action onLost)
    {
        this.OnLost = onLost;
    }

    public void Start()
    {
        _life ??= new AppLifecycleListener(onStateChange: _onState);
        HeldKeys.Start();
    }

    public void Dispose()
    {
        if (_life is { } t1_) t1_.Dispose();
        _life = null;
        Focused.Dispose();
    }

    /// <summary>El paso de este cuadro: el primero al volver, a lo sumo [resumeStep].</summary>
    public double Step(double dt)
    {
        if (!_back)
        {
            return dt;
        }
        _back = false;
        return (dt < ResumeStep) ? dt : ResumeStep;
    }

    public void _onState(AppLifecycleState s)
    {
        bool now = s == AppLifecycleState.Resumed;
        if (now == ((bool)(object)Focused.Value))
        {
            return;
        }
        Focused.Value = now;
        if (now)
        {
            _back = true;
        }
        else
        {
            HeldKeys.ForgetAll();
            OnLost();
        }
    }
}
