// Traducido de features/coop/domain/world_owner.dart.
#nullable disable
namespace Worldloom.Features.Coop.Domain;


/// <summary>
/// De quién es el mundo cargado (`coop.md` §9): el de un amigo nunca se
/// escribe sobre el propio, aunque tengan la misma semilla y aunque ya se
/// haya salido de la sala.
/// </summary>
public partial class WorldGate
{
    public long? _guestSeed;
    public (long?, DartMap<WorldOwner, bool>)? _before;
    public readonly DartList<WorldOwner> _owners = new DartList<WorldOwner>();

    /// <summary>
    /// Antes de entrar a la sala de otro, con el mundo propio todavía
    /// entero: cada parte guarda lo suyo y desde ahí no escribe más.
    /// </summary>
    public void EnterAsGuest(long seed)
    {
        _before = (_guestSeed, D.Build(new DartMap<WorldOwner, bool>(), l1_ =>
        {
            foreach (var o in _owners)
            {
                l1_[o] = o._mine;
            }
        }));
        foreach (var o in _owners)
        {
            o._lend();
        }
        _guestSeed = seed;
    }

    /// <summary>
    /// No se llegó a entrar y sigue cargado el mundo de antes: vuelve a ser
    /// de quien era.
    /// </summary>
    public void Cancel()
    {
        (long?, DartMap<WorldOwner, bool>)? b = _before;
        if (b is null)
        {
            return;
        }
        _before = null;
        _guestSeed = b.Value.Item1;
        b.Value.Item2.ForEach((WorldOwner o, bool mine) => { o._mine = mine; });
    }

    /// <summary>Si el mundo de semilla [seed] es el de la sala a la que se entró.</summary>
    public bool IsGuestWorld(long? seed)
    {
        return (_guestSeed is not null) && (seed == _guestSeed);
    }
}

/// <summary>Una parte del mundo (obra, huerta, terreno…) que se guarda sola.</summary>
public partial class WorldOwner
{
    public readonly WorldGate _gate;
    /// <summary>Guarda lo pendiente de esta parte.</summary>
    public readonly System.Action _save;
    public bool _mine = true;

    public WorldOwner(WorldGate _gate, System.Action _save)
    {
        this._gate = _gate;
        this._save = _save;
        _gate._owners.Add(this);
    }

    /// <summary>Si lo cargado es del jugador: solo entonces se escribe.</summary>
    public bool Mine
    {
        get => _mine;
    }

    public void _lend()
    {
        if (_mine)
        {
            _save();
        }
        _mine = false;
    }

    /// <summary>Se cargó el mundo de semilla [seed] (después de guardar el anterior).</summary>
    public void Loaded(long seed)
    {
        _mine = !_gate.IsGuestWorld(seed);
    }

    public void Dispose()
    {
        _gate._owners.Remove(this);
    }
}
