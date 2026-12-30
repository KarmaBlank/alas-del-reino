// Traducido de features/update/presentation/update_controller.dart.
#nullable disable
namespace Worldloom.Features.Update.Presentation;


/// <summary>En qué anda el actualizador (lo que dibuja [UpdateBanner]).</summary>
public sealed partial class UpdatePhase : DartEnum
{
    /// <summary>Todavía no buscó (build de desarrollo sin búsqueda automática).</summary>
    public static readonly UpdatePhase Idle = new("idle", 0);
    public static readonly UpdatePhase Checking = new("checking", 1);
    public static readonly UpdatePhase UpToDate = new("upToDate", 2);
    public static readonly UpdatePhase Available = new("available", 3);
    public static readonly UpdatePhase Downloading = new("downloading", 4);
    public static readonly UpdatePhase Installing = new("installing", 5);
    /// <summary>Falló la búsqueda o la descarga; [UpdateController.message] dice qué.</summary>
    public static readonly UpdatePhase Failed = new("failed", 6);

    public static readonly DartList<UpdatePhase> Values = DartList<UpdatePhase>.Unmodifiable(new UpdatePhase[] { Idle, Checking, UpToDate, Available, Downloading, Installing, Failed });

    private UpdatePhase(string enumName, long enumIndex) : base(enumName, enumIndex) { }
}

/// <summary>
/// Estado del auto-actualizador para la UI. Ver `distribution.md` §5
/// (copiado de Ecos del Tiempo).
/// </summary>
public partial class UpdateController : ChangeNotifier
{
    public readonly UpdateService Service;
    public UpdatePhase _phase = UpdatePhase.Idle;
    public ReleaseInfo _release;
    public string _message;
    public double _progress = 0.0;
    public bool _disposed = false;

    public UpdateController(UpdateService service)
    {
        this.Service = service;
    }

    public UpdatePhase Phase
    {
        get => _phase;
    }

    /// <summary>
    /// El release nuevo (desde que se detectó, también durante la descarga
    /// y si la descarga falla, para poder reintentar).
    /// </summary>
    public ReleaseInfo Release
    {
        get => _release;
    }

    /// <summary>Motivo de [UpdatePhase.failed], o detalle de [UpdatePhase.upToDate].</summary>
    public string Message
    {
        get => _message;
    }

    /// <summary>0..1 durante [UpdatePhase.downloading].</summary>
    public double Progress
    {
        get => _progress;
    }

    public bool Busy
    {
        get => (_phase == UpdatePhase.Checking) || (_phase == UpdatePhase.Downloading) || (_phase == UpdatePhase.Installing);
    }

    public void _set(UpdatePhase p, string message = null)
    {
        _phase = p;
        _message = message;
        if (!_disposed)
        {
            NotifyListeners();
        }
    }

    /// <summary>Busca un release nuevo. Nunca lanza: sin red queda en `failed`.</summary>
    public async Task Check()
    {
        if (Busy)
        {
            return;
        }
        _set(UpdatePhase.Checking);
        var r = await Service.Check();
        if (_disposed)
        {
            return;
        }
        switch (r)
        {
            case var c1_ when c1_ is UpdateAvailable t2_ && t2_.Release is var release:
                _release = release;
                _set(UpdatePhase.Available);
                break;
            case var c3_ when c3_ is UpToDate t4_ && t4_.Latest is var latest:
                _release = null;
                _set(UpdatePhase.UpToDate, message: (latest is null) ? (string)("Todavía no hay versiones publicadas.") : (string)(null));
                break;
            case var c5_ when c5_ is UpdateCheckFailed t6_ && t6_.Message is var message:
                _release = null;
                _set(UpdatePhase.Failed, message: message);
                break;
            default: throw new DartStateError("switch");
        }
    }

    /// <summary>Baja el instalador, lo verifica y lo lanza (cierra el juego).</summary>
    public async Task Update()
    {
        var rel = _release;
        if ((rel is null) || Busy)
        {
            return;
        }
        _progress = 0.0;
        _set(UpdatePhase.Downloading);
        try
        {
            var file = await Service.Download(rel, onProgress: (long got, long total) =>
            {
                _progress = (total <= 0) ? 0.0 : (double)got / total;
                if (!_disposed)
                {
                    NotifyListeners();
                }
            });
            if (_disposed)
            {
                return;
            }
            _set(UpdatePhase.Installing);
            await Service.InstallAndExit(file);
        }
        catch (UpdateFailure e)
        {
            _set(UpdatePhase.Failed, message: e.Message);
        }
    }

    public override void Dispose()
    {
        _disposed = true;
        base.Dispose();
    }
}
