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
    /// <summary>
    /// La página que se monte abre en el menú principal aunque venga de un
    /// cambio de mundo (`menu_principal.md` §4, §6).
    /// </summary>
    public static bool ToMenu = false;
    public static long _switches = 0;

    public static WorldList List
    {
        get => _list;
    }

    /// <summary>El mundo propio (de visita, al que se vuelve).</summary>
    public static WorldEntry Current
    {
        get => _current;
    }

    /// <summary>El mundo de un amigo en el que se está (`coop.md` §9.2), o null.</summary>
    public static WorldVisit Visiting { get; private set; }

    /// <summary>`--terreno`: solo para probar.</summary>
    public static long? TerrainOverride;

    /// <summary>El terreno del mundo abierto, propio o de visita (`worldgen.md` §22.5).</summary>
    public static long Terrain => TerrainOverride ?? Visiting?.Terrain ?? Current.Terrain;

    /// <summary>
    /// El identificador del mundo propio abierto, para el saludo del coop; null
    /// de visita o si no se pudo guardar.
    /// </summary>
    public static string Identity { get; private set; }

    /// <summary>
    /// Elige el mundo de [args] (o el último) y apunta los guardados a su
    /// carpeta. La primera vez crea la lista con «Mi primer mundo» (la
    /// partida de siempre, sin moverla).
    /// </summary>
    public static void Choose(DartList<string> args)
    {
        if (WorldReset.Run(SavePaths.Root, System.DateTime.Now))
        {
            // Empieza de cero, en un mundo que no es el de los demás (§9).
            _store.Save(WorldList.Initial(global::Worldloom.Features.Planet.Domain.PlanetConfig.LatestTerrain, WorldList.RandomSeed()));
        }
        _list = _store.Load();
        long i = args.IndexOf("--mundo");
        WorldEntry asked = (i >= 0 && i + 1 < args.Length) ? (WorldEntry)(_list.ById(args[i + 1])) : (WorldEntry)(null);
        _current = asked ?? _list.Last;
        _useOwn(_current);
        _list.Played(_current.Id);
        _store.Save(_list);
    }

    public static void _useOwn(WorldEntry w)
    {
        Visiting = null;
        SavePaths.UseWorld(w.Folder);
        Identity = WorldIdentityStore.Ensure(SavePaths.World);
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
    public static async Task<bool> Open(string id, bool again = false, bool toMenu = false)
    {
        var next = _list.ById(id);
        if (((id == _current.Id) && (!again) && (Visiting is null)) || (next is null))
        {
            return false;
        }
        return await _swap(() =>
        {
            ToMenu = toMenu;
            _current = next;
            _useOwn(next);
            _list.Played(next.Id);
            _store.Save(_list);
            return $"Despertando {next.Name}…";
        });
    }

    /// <summary>
    /// Entra de visita al mundo de un amigo (`coop.md` §9.2): lo propio se
    /// guarda y se desmonta, y se monta el juego con lo mío de ese mundo.
    /// </summary>
    public static Task<bool> Visit(WorldVisit visit)
    {
        return _swap(() =>
        {
            ToMenu = false;
            SavePaths.UseVisit(visit.Id);
            Visiting = visit;
            Identity = null;
            return "Entrando al mundo de tu amigo…";
        });
    }

    /// <summary>
    /// Los pasos de un cambio (`mundos.md` §8.2); [enter] apunta los guardados
    /// a la carpeta nueva y dice la etapa.
    /// </summary>
    public static async Task<bool> _swap(System.Func<string> enter)
    {
        if (_switching)
        {
            return false;
        }
        _switching = true;
        try
        {
            await _close();
            foreach (var reset in Resets)
            {
                await reset();
            }
            var stage = enter();
            _switches++;
            NativeLoading.Stage(stage);
            await _frames(1L);
            Page.Value = _switches;
            return true;
        }
        finally
        {
            _switching = false;
        }
    }

    /// <summary>Tapa con la carga, desmonta (cada sistema guarda al soltarse) y espera a que terminen de escribir.</summary>
    public static async Task _close()
    {
        var name = (Visiting is null) ? _current.Name : "lo tuyo de este mundo";
        NativeLoading.Again($"Guardando {name}…");
        await _frames(2L);
        // que la carga tape antes de soltar nada
        Page.Value = null;
        await _frames(2L);
        NativeLoading.Stage((Visiting is null) ? $"Cerrando {name}…" : "Cerrando este mundo…");
        await SaveFence.Drain();
    }

    /// <summary>
    /// Cierra el juego guardando todo (`menu_principal.md` §6). Si ya estaba
    /// cambiando de mundo o cerrando, cierra ya.
    /// </summary>
    public static async Task Quit()
    {
        if (_switching)
        {
            D.Exit(0L);
            return;
        }
        _switching = true;
        try
        {
            await _close();
        }
        finally
        {
            D.Exit(0L);
        }
    }

    /// <summary>«Mi primer mundo» comparte carpeta con los ajustes: no se borra.</summary>
    public static bool CanDelete(WorldEntry w)
    {
        return DartString.IsNotEmpty(w.Folder);
    }

    /// <summary>
    /// Borra [id] (`menu_principal.md` §4): su carpeta va a la Papelera. Si es
    /// el abierto, antes abre el más reciente de los otros y queda en el menú.
    /// </summary>
    public static async Task<bool> Delete(string id)
    {
        var w = _list.ById(id);
        if ((w is null) || (!CanDelete(w)) || _switching)
        {
            return false;
        }
        if (id == _current.Id)
        {
            if (!await Open(System.Linq.Enumerable.First(_list.Sorted, (WorldEntry o) => o.Id != id).Id, toMenu: true))
            {
                return false;
            }
        }
        if (!_store.Recycle(w))
        {
            return false;
        }
        _list.Worlds.Remove(w);
        _store.Save(_list);
        return true;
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
