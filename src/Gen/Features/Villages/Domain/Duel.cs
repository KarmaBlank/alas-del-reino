// Traducido de features/villages/domain/duel.dart.
#nullable disable
namespace Worldloom.Features.Villages.Domain;


/// <summary>Quién pelea del otro lado (`aldeas_y_liga.md` §8).</summary>
public sealed partial class DuelKind : DartEnum
{
    public static readonly DuelKind Trainer = new("trainer", 0);
    public static readonly DuelKind Master = new("master", 1);
    public static readonly DuelKind Council = new("council", 2);
    public static readonly DuelKind Champion = new("champion", 3);
    public static readonly DuelKind Guardian = new("guardian", 4);
    /// <summary>El guardián de la arena de una aldea (`carreras_tierra_agua.md` §6).</summary>
    public static readonly DuelKind Arena = new("arena", 5);

    public static readonly DartList<DuelKind> Values = DartList<DuelKind>.Unmodifiable(new DuelKind[] { Trainer, Master, Council, Champion, Guardian, Arena });

    private DuelKind(string enumName, long enumIndex) : base(enumName, enumIndex) { }
}

/// <summary>
/// Una criatura del equipo rival: número del Códice, nivel y semilla del
/// individuo (para su cuerpo y sus colores).
/// </summary>
public partial class DuelCreature
{
    public readonly long Species;
    public readonly long Level;
    public readonly long Seed;

    public DuelCreature(long species, long level, long seed)
    {
        this.Species = species;
        this.Level = level;
        this.Seed = seed;
    }

    public DartMap<string, object> ToJson()
    {
        return new DartMap<string, object> { { "s", Species }, { "l", Level }, { "k", Seed } };
    }

    public override string ToString()
    {
        return $"#{Species} Nv {Level}";
    }
}

/// <summary>
/// Lo que se le pide al combate (fase 6): abrir una zona en [center] con
/// radio [zoneRadius] y pelear contra [team] con la regla «Por fases».
/// </summary>
public partial class DuelRequest
{
    /// <summary>Estable (para el estado y el coop): «maestro:3», «entrenador:12:1».</summary>
    public readonly string Id;
    public readonly DuelKind Kind;
    /// <summary>Lo que se muestra: «Maestra Shiraki (agua)».</summary>
    public readonly string Title;
    public readonly Vector3 Center;
    public readonly double ZoneRadius;
    public readonly DartList<DuelCreature> Team;
    /// <summary>Si otros jugadores pueden entrar (los maestros y guardianes, sí).</summary>
    public readonly bool Coop;

    public DuelRequest(string id, DuelKind kind, string title, Vector3 center, double zoneRadius, DartList<DuelCreature> team, bool coop = true)
    {
        this.Id = id;
        this.Kind = kind;
        this.Title = title;
        this.Center = center;
        this.ZoneRadius = zoneRadius;
        this.Team = team;
        this.Coop = coop;
    }
}

/// <summary>
/// Cómo terminó: si ganamos y quiénes estaban dentro (en coop, la
/// insignia es para todos ellos).
/// </summary>
public partial class DuelOutcome
{
    public readonly bool Won;
    public readonly DartSet<string> PlayersInside;

    public DuelOutcome(bool won, DartSet<string> playersInside = null)
    {
        playersInside ??= new DartSet<string>();
        this.Won = won;
        this.PlayersInside = playersInside;
    }
}

/// <summary>
/// El enganche con el combate. Lo implementa la fase 6 (`combate.md`);
/// hasta entonces se usa [PendingDuelHost].
/// </summary>
public interface DuelHost
{

    /// <summary>Hay una pelea en curso (no se aceptan otras).</summary>
    bool Busy { get; }

    /// <summary>Abre la pelea; [onEnd] se llama una vez al terminar.</summary>
    void RequestDuel(DuelRequest request, System.Action<DuelOutcome> onEnd);
}

/// <summary>Mientras no hay combate: no pelea, solo avisa (y no da premios).</summary>
public partial class PendingDuelHost : DuelHost
{
    /// <summary>Muestra el aviso en el HUD.</summary>
    public readonly System.Action<string> Notice;

    public PendingDuelHost(System.Action<string> notice)
    {
        this.Notice = notice;
    }

    public bool Busy
    {
        get => false;
    }

    public void RequestDuel(DuelRequest request, System.Action<DuelOutcome> onEnd)
    {
        Notice($"{request.Title}: los duelos llegan con el combate (fase 6)");
    }
}
