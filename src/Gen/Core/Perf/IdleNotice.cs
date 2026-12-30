// Traducido de core/perf/idle_notice.dart.
#nullable disable
namespace Worldloom.Core.Perf;


/// <summary>
/// El aviso de reposo de Flutter (`rendimiento.md` §10.22).
///
/// Tras pedir cada cuadro, el motor le dice a Dart que hay un rato libre, y
/// Dart empieza una limpieza grande con solo ~1 MB nuevo: medio segundo en
/// que todo hilo que pide memoria paga de más. Jugando no hay reposo. Se
/// tapa **solo ese aviso**: el modo sin limpiezas dura lo que tarda en pasar
/// la tarea del motor, y Dart sigue limpiando cuando de verdad hace falta
/// (dejarlo puesto llevaba la memoria de 3,5 a 11 GB).
/// </summary>
public partial class IdleNotice
{
    /// <summary>`ALAS_REPOSO=1`: con el aviso, como antes (solo para medir).</summary>
    public static readonly bool _keep = DartPlatform.Environment["ALAS_REPOSO"] == "1";
    public bool _on = false;

    public void Start()
    {
        if (_on || _keep)
        {
            return;
        }
        _on = true;
        SchedulerBinding.Instance.AddPostFrameCallback(_frame);
    }

    /// <summary>Vuelve al trato normal; el último cuadro ya no lo tapa.</summary>
    public void Stop()
    {
        _on = false;
    }

    public void _frame(DartDuration _)
    {
        if (!_on)
        {
            return;
        }
        SchedulerBinding.Instance.AddPostFrameCallback(_frame);
        // Sin cuadro pedido no hay aviso que tapar, y puede que sí haya reposo.
        if (!SchedulerBinding.Instance.HasScheduledFrame)
        {
            return;
        }
        PlatformDispatcher.Instance.RequestDartPerformanceMode(DartPerformanceMode.Latency);
        // La tarea del aviso ya está en la cola; esta va detrás.
        DartTimer.Run(_restore);
    }

    public static void _restore()
    {
        PlatformDispatcher.Instance.RequestDartPerformanceMode(DartPerformanceMode.Balanced);
    }
}
