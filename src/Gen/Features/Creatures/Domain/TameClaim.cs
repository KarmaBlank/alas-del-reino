// Traducido de features/creatures/domain/tame_claim.dart.
#nullable disable
namespace Worldloom.Features.Creatures.Domain;


/// <summary>
/// Qué está haciendo un invitado con una salvaje (`doma_ganada.md` §6).
/// El orden no cambia: viaja por la sala como número.
/// </summary>
public sealed partial class TameMode : DartEnum
{
    /// <summary>Se la está ganando: que no se vaya.</summary>
    public static readonly TameMode Near = new("near", 0);
    /// <summary>Le dio de comer: lo sigue.</summary>
    public static readonly TameMode Follow = new("follow", 1);
    /// <summary>La asustó.</summary>
    public static readonly TameMode Scare = new("scare", 2);
    /// <summary>La está aguantando encima: solo existe en su PC.</summary>
    public static readonly TameMode Ride = new("ride", 3);
    /// <summary>Se cayó o se soltó: vuelve a ser de todos.</summary>
    public static readonly TameMode LetGo = new("letGo", 4);
    /// <summary>Ya es suya.</summary>
    public static readonly TameMode Mine = new("mine", 5);

    public static readonly DartList<TameMode> Values = DartList<TameMode>.Unmodifiable(new TameMode[] { Near, Follow, Scare, Ride, LetGo, Mine });

    private TameMode(string enumName, long enumIndex) : base(enumName, enumIndex) { }
}

/// <summary>
/// Lo que el anfitrión sabe de las salvajes que se están ganando los
/// invitados. Cada aviso vale [ttl] s: si se le corta la conexión, la
/// criatura vuelve sola. Dart puro.
/// </summary>
public partial class TameClaims
{
    public const double Ttl = 4.0;
    public readonly DartMap<string, (long From, TameMode Mode, double Until)> _of = new DartMap<string, (long From, TameMode Mode, double Until)>();

    /// <summary>Anota el aviso. False si no cuenta: otro ya va encima de ella.</summary>
    public bool Apply(long from, string key, TameMode mode, double now)
    {
        (long From, TameMode Mode, double Until)? old = _of.Get(key);
        bool live = (old is not null) && old.Value.Until > now;
        if (live && (old.Value.From != from))
        {
            if (old.Value.Mode == TameMode.Ride)
            {
                return false;
            }
            // La sigue teniendo quien le dio de comer; mirarla no se la quita.
            if ((old.Value.Mode == TameMode.Follow) && (mode == TameMode.Near))
            {
                return true;
            }
        }
        if ((mode == TameMode.LetGo) || (mode == TameMode.Mine))
        {
            _of.RemoveOrNull(key);
        }
        else if (mode != TameMode.Scare)
        {
            _of[key] = (From: from, Mode: mode, Until: now + Ttl);
        }
        return true;
    }

    /// <summary>A qué invitado sigue (null: a ninguno).</summary>
    public long? Leader(string key, double now)
    {
        return _is(key, TameMode.Follow, now);
    }

    /// <summary>Quién va encima (null: nadie).</summary>
    public long? Rider(string key, double now)
    {
        return _is(key, TameMode.Ride, now);
    }

    public long? _is(string key, TameMode mode, double now)
    {
        (long From, TameMode Mode, double Until)? c = _of.Get(key);
        return ((c is not null) && (c.Value.Mode == mode) && c.Value.Until > now) ? (long?)(c.Value.From) : (long?)(null);
    }

    /// <summary>
    /// Si alguien se la está ganando: no se va por la hora ni por la
    /// distancia.
    /// </summary>
    public bool Held(string key, double now)
    {
        return ((_of.Get(key) is { } t1_ ? t1_.Until : default(double?)) ?? 0.0) > now;
    }

    public void Clear()
    {
        _of.Clear();
    }
}

/// <summary>
/// La confianza de cada salvaje con este jugador, por su clave: la
/// criatura se puede ir y volver a armarse (lejos, o con la sala
/// entrecortada) y los corazones siguen donde estaban (`criaturas.md`
/// §17.1).
/// </summary>
public partial class TrustBook
{
    public readonly DartMap<string, TrustState> _of = new DartMap<string, TrustState>();

    public TrustState Of(string key)
    {
        return (_of[key] ??= new TrustState());
    }

    /// <summary>
    /// Pasan [dt] s para las que no están ([here]: las que sí, que ya
    /// cuentan solas): se enfrían como las lejanas y las de cero se olvidan.
    /// </summary>
    public void Rest(double dt, System.Func<string, bool> here)
    {
        _of.RemoveWhere((string key, TrustState s) =>
        {
            if (here(key))
            {
                return false;
            }
            TrustRules.Away(s, dt);
            return s.Value <= 0L;
        });
    }

    public long Length
    {
        get => _of.Length;
    }

    public void Clear()
    {
        _of.Clear();
    }
}
