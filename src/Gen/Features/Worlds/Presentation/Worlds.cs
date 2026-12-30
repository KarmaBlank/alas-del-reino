// Traducido de features/worlds/presentation/worlds.dart.
#nullable disable
namespace Worldloom.Features.Worlds.Presentation;


/// <summary>
/// El mundo de esta partida (`mundos.md` §4). Se elige al arrancar, antes
/// de que nada lea un guardado: `--mundo &lt;id&gt;` o el último jugado. Cambiar
/// de mundo pasa dentro del proceso ([open], `mundos.md` §8): se desmonta
/// la página del juego entera y se vuelve a montar, así cada sistema lee
/// su guardado al arrancar y nada queda a medias de un mundo y del otro.
/// </summary>
public static partial class Worlds
{
    public static WorldList _list = WorldList.Initial();
    public static WorldEntry _current = ((WorldEntry)(object)_list.Worlds.First);
    public static readonly WorldStore _store = new WorldStore();
    /// <summary>Los argumentos de este proceso (los pone `main`).</summary>
    public static DartList<string> Args = new DartList<string>();
    /// <summary>
    /// La partida montada (`mundos.md` §8): cambia en cada cambio de mundo
    /// y es la clave de la página del juego; null mientras se desmonta el
    /// mundo viejo y se cambia de carpeta.
    /// </summary>
    public static readonly ValueNotifier<long?> Page = new ValueNotifier<long?>(0L);
    /// <summary>
    /// Lo que hay que soltar entre un mundo y otro, además de la página
    /// (estáticos con estado del mundo, hilos fijos): lo ponen los sistemas
    /// al arrancar y se corre con la página ya desmontada.
    /// </summary>
    public static readonly DartList<System.Func<Task>> Resets = new DartList<System.Func<Task>>();
    public static bool _switching = false;
    public static long _switches = 0;

    public static WorldList List
    {
        get => _list;
    }

    public static WorldEntry Current
    {
        get => _current;
    }

    /// <summary>
    /// Elige el mundo de [args] (o el último) y apunta los guardados a su
    /// carpeta. La primera vez crea la lista con «Mi primer mundo» (la
    /// partida de siempre, sin moverla).
    /// </summary>
    public static void Choose(DartList<string> args)
    {
        _list = _store.Load();
        long i = args.IndexOf("--mundo");
        WorldEntry asked = (i >= 0 && i + 1 < args.Length) ? (WorldEntry)(_list.ById(args[i + 1])) : (WorldEntry)(null);
        _current = asked ?? _list.Last;
        SavePaths.UseWorld(_current.Folder);
        _list.Played(_current.Id);
        _store.Save(_list);
    }

    /// <summary>Crea un mundo nuevo (sin jugarlo todavía).</summary>
    public static WorldEntry Create(string name, long seed)
    {
        var w = _list.Create(name, seed);
        _store.Save(_list);
        return w;
    }

    /// <summary>Renombra [id].</summary>
    public static void Rename(string id, string name)
    {
        var w = _list.ById(id);
        if ((w is null) || DartString.IsEmpty(DartString.Trim(name)))
        {
            return;
        }
        w.Name = DartString.Trim(name);
        _store.Save(_list);
    }

    /// <summary>Si está cambiando de mundo ahora.</summary>
    public static bool Switching
    {
        get => _switching;
    }

    /// <summary>Cuántos cambios de mundo van en este proceso.</summary>
    public static long Switches
    {
        get => _switches;
    }

    /// <summary>
    /// Abre [id] sin cerrar el juego (`mundos.md` §8): si es el de ahora,
    /// nada (false). Si no: la carga tapa todo, se desmonta el mundo de ahora
    /// (cada sistema guarda al soltarse), se espera a los guardados que
    /// siguen escribiendo, se apunta [SavePaths] a la carpeta nueva, se
    /// sueltan los estáticos y hilos del mundo viejo y se monta la página
    /// otra vez, que lee cada guardado y carga el planeta con la semilla
    /// nueva.
    /// </summary>
    public static async Task<bool> Open(string id)
    {
        var next = _list.ById(id);
        if ((id == _current.Id) || (next is null) || _switching)
        {
            return false;
        }
        _switching = true;
        try
        {
            NativeLoading.Again($"Guardando {_current.Name}…");
            await _frames(2L);
            // que la carga tape antes de soltar nada
            Page.Value = null;
            // desmonta: cada sistema guarda en su dispose
            await _frames(2L);
            NativeLoading.Stage($"Cerrando {_current.Name}…");
            await SaveFence.Drain();
            foreach (var reset in Resets)
            {
                await reset();
            }
            _current = next;
            SavePaths.UseWorld(next.Folder);
            _list.Played(next.Id);
            _store.Save(_list);
            _switches++;
            NativeLoading.Stage($"Despertando {next.Name}…");
            await _frames(1L);
            Page.Value = _switches;
            return true;
        }
        finally
        {
            _switching = false;
        }
    }

    public static async Task _frames(long n)
    {
        for (long i = 0; i < n; i++)
        {
            SchedulerBinding.Instance.ScheduleFrame();
            await SchedulerBinding.Instance.EndOfFrame;
        }
    }
}
