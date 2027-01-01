// Traducido de features/camp/domain/fire_recall.dart.
#nullable disable
namespace Worldloom.Features.Camp.Domain;


/// <summary>Si se puede empezar a volver a la fogata (`volver_a_la_fogata.md` §3).</summary>
public sealed partial class RecallStart : DartEnum
{
    public static readonly RecallStart Ok = new("ok", 0);
    public static readonly RecallStart Cooling = new("cooling", 1);
    public static readonly RecallStart NotGrounded = new("notGrounded", 2);
    public static readonly RecallStart Mounted = new("mounted", 3);
    public static readonly RecallStart Already = new("already", 4);

    public static readonly DartList<RecallStart> Values = DartList<RecallStart>.Unmodifiable(new RecallStart[] { Ok, Cooling, NotGrounded, Mounted, Already });

    private RecallStart(string enumName, long enumIndex) : base(enumName, enumIndex) { }
}

/// <summary>Lo que pasó en un paso de [FireRecall.step].</summary>
public sealed partial class RecallEvent : DartEnum
{
    public static readonly RecallEvent None = new("none", 0);
    public static readonly RecallEvent MovedAway = new("movedAway", 1);
    public static readonly RecallEvent Hurt = new("hurt", 2);
    public static readonly RecallEvent Arrive = new("arrive", 3);

    public static readonly DartList<RecallEvent> Values = DartList<RecallEvent>.Unmodifiable(new RecallEvent[] { None, MovedAway, Hurt, Arrive });

    private RecallEvent(string enumName, long enumIndex) : base(enumName, enumIndex) { }
}

/// <summary>
/// Volver a la fogata (`volver_a_la_fogata.md`): canalizar
/// [channelSeconds] quieto y llegar; un golpe o moverse lo cortan; espera
/// de [cooldownSeconds] desde que llegas. Dart puro, uno por jugador.
/// </summary>
public partial class FireRecall
{
    /// <summary>Lo que dura la canalización (s).</summary>
    public const double ChannelSeconds = 3.0;
    /// <summary>La espera desde que llegas (s).</summary>
    public const double CooldownSeconds = 240.0;
    /// <summary>Cuánto puedes correrte del punto de inicio (u) sin cortarla.</summary>
    public const double MoveTolerance = 0.3;
    /// <summary>El velo blanco al final de la canalización (0..1).</summary>
    public const double GlowPeak = 0.55;
    public double _channel = -1.0;
    public double _cool = 0.0;
    public readonly Vector3 _from = new Vector3(default(Vector3.CtorZero));
    public double _health = 0.0;

    public bool Channeling
    {
        get => _channel >= 0L;
    }

    /// <summary>Lo que falta de espera (s); 0 si está lista.</summary>
    public double CooldownLeft
    {
        get => _cool;
    }

    public bool Ready
    {
        get => (!Channeling) && _cool <= 0L;
    }

    /// <summary>Lo que falta de canalización (s).</summary>
    public double ChannelLeft
    {
        get => Channeling ? D.Clamp((double)(ChannelSeconds - _channel), 0.0, ChannelSeconds) : 0.0;
    }

    /// <summary>El velo de luz mientras canaliza (0 → [glowPeak], suave).</summary>
    public double Glow
    {
        get
        {
            if (!Channeling)
            {
                return 0.0;
            }
            double t = D.Clamp((double)(_channel / ChannelSeconds), 0.0, 1.0);
            return GlowPeak * t * t * (3L - 2L * t);
        }
    }

    /// <summary>Empieza a canalizar en [at] con [health] de vida, si se puede.</summary>
    public RecallStart Start(Vector3 at, double health, bool grounded, bool mounted)
    {
        if (Channeling)
        {
            return RecallStart.Already;
        }
        if (_cool > 0L)
        {
            return RecallStart.Cooling;
        }
        if (mounted)
        {
            return RecallStart.Mounted;
        }
        if (!grounded)
        {
            return RecallStart.NotGrounded;
        }
        _channel = 0.0;
        _from.SetFrom(at);
        _health = health;
        return RecallStart.Ok;
    }

    /// <summary>Un paso de [dt] s, con el jugador en [at] y [health] de vida.</summary>
    public RecallEvent Step(double dt, Vector3 at, double health)
    {
        if (!Channeling)
        {
            if (_cool > 0L)
            {
                _cool = D.Clamp((double)(_cool - dt), 0.0, CooldownSeconds);
            }
            return RecallEvent.None;
        }
        if (health < _health)
        {
            _channel = -1.0;
            return RecallEvent.Hurt;
        }
        // La vida que sube (se recupera sola) no corta; la que baja, sí.
        _health = health;
        if (at.DistanceTo(_from) > MoveTolerance)
        {
            _channel = -1.0;
            return RecallEvent.MovedAway;
        }
        _channel += dt;
        if (_channel < ChannelSeconds)
        {
            return RecallEvent.None;
        }
        _channel = -1.0;
        _cool = CooldownSeconds;
        return RecallEvent.Arrive;
    }

    /// <summary>Corta sin gastar la espera (al morir, al montar…).</summary>
    public void Cancel()
    {
        _channel = -1.0;
    }
}

/// <summary>
/// Los textos de la habilidad, en español (la fuente) e inglés. Cuando
/// entre slang (i18n), pasan a sus archivos.
/// </summary>
public partial class FireRecallText
{
    /// <summary>`es` o `en`.</summary>
    public readonly string Lang;

    public FireRecallText(string lang)
    {
        this.Lang = lang;
    }

    public bool _en
    {
        get => Lang == "en";
    }

    public string Key
    {
        get => "P";
    }

    public string Name
    {
        get => _en ? "Return to the campfire" : "Volver a la fogata";
    }

    /// <summary>El cartel del HUD con la tecla.</summary>
    public string Prompt
    {
        get => $"{Key}  {Name}";
    }

    /// <summary>Mientras canaliza, con lo que falta.</summary>
    public string Channeling(double left)
    {
        var s = D.ToStringAsFixed(left, 1L);
        return _en ? $"Returning to the campfire… {s} s" : $"Volviendo a la fogata… {DartString.ReplaceAll(s, ".", ",")} s";
    }

    public string Cooling(double left)
    {
        long total = D.Ceil(left);
        long m = D.DivInt(total, 60);
        var s = DartString.PadLeft(D.S((D.Mod(total, 60))), 2L, "0");
        return _en ? $"Return to the campfire: ready in {m}:{s}" : $"Volver a la fogata: lista en {m}:{s}";
    }

    public string Mounted
    {
        get => _en ? "Get down first to return to the campfire" : "Bájate primero para volver a la fogata";
    }

    public string NotGrounded
    {
        get => _en ? "Stand on the ground to return to the campfire" : "Párate en el suelo para volver a la fogata";
    }

    public string MovedAway
    {
        get => _en ? "You moved: the return was cut short" : "Regreso cancelado: te moviste";
    }

    public string Hurt
    {
        get => _en ? "A hit cut the return short" : "Regreso cancelado: recibiste daño";
    }

    public string ArrivedFire
    {
        get => _en ? "Back at your campfire" : "De vuelta en tu fogata";
    }

    public string ArrivedStart
    {
        get => _en ? "No campfire used yet: back at the start" : "Aún no usaste una fogata: de vuelta al inicio";
    }
}
