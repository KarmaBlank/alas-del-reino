#nullable disable
namespace Worldloom.Features.Combat.Domain;

/// <summary>Lo que tu criatura está haciendo en la pelea, para decirlo en pantalla.</summary>
public enum PalDuty { Alone, Sent, Heel }

public partial class Fighter
{
    /// <summary>La que le mandaste atacar y cuánto le dura la orden (s).</summary>
    public string Ordered;
    public double OrderT;
    /// <summary>Cuánto le queda de estar a tu lado sin atacar (s).</summary>
    public double Heel;
    /// <summary>Hace cuánto tiene la habilidad lista (s).</summary>
    public double ReadyT;

    public PalDuty Duty => Heel > 0 ? PalDuty.Heel : Ordered is not null ? PalDuty.Sent : PalDuty.Alone;

    void ReadOrders(DartMap<string, object> j)
    {
        Ordered = (string)j["od"];
        OrderT = D.NumOrNull(j["ot"]) ?? 0.0;
        Heel = D.NumOrNull(j["he"]) ?? 0.0;
        ReadyT = D.NumOrNull(j["rt"]) ?? 0.0;
    }

    void WriteOrders(DartMap<string, object> j)
    {
        if (Ordered is not null) { j["od"] = Ordered; j["ot"] = OrderT; }
        if (Heel > 0) j["he"] = Heel;
        if (ReadyT > 0) j["rt"] = ReadyT;
    }
}

/// <summary>
/// Pelear con tu criatura a pie (`combate.md` §7.3): pelea sola, suelta sola su
/// habilidad, y una tecla le da la orden: «¡a esa!» o «¡conmigo!».
/// </summary>
public partial class ActionFight
{
    /// <summary>Lo que dura cada orden, y cuánto espera a que tú la tambalees para el combo (s).</summary>
    public const double OrderTime = 15.0, HeelTime = 10.0, ComboWait = 4.0;

    /// <summary>
    /// La orden de [player]: a [wildId], o a su lado si es null (otra vez: que
    /// pelee). Devuelve qué hace ahora, o null si no tiene criatura en pie.
    /// </summary>
    public PalDuty? Order(string player, string wildId)
    {
        var f = CreatureOf(player);
        if (f is null || f.Tired || f.Ridden) return null;
        var t = wildId is null ? null : Fighters[wildId];
        if (t is { Wild: true, Tired: false })
        {
            (f.Ordered, f.OrderT, f.Heel) = (wildId, OrderTime, 0.0);
            // Si la tiene lista, va con todo.
            ReleaseAbility(player, wildId);
        }
        else
        {
            (f.Ordered, f.OrderT) = (null, 0.0);
            f.Heel = f.Heel > 0 ? 0.0 : HeelTime;
            if (f.Heel > 0 && f.State is var s && (s == BrainState.Windup || s == BrainState.Ability)) f.State = BrainState.Approach;
        }
        return f.Duty;
    }

    /// <summary>Pasa el tiempo de las órdenes. true: está a tu lado y no ataca.</summary>
    bool _orders(Fighter f, double dt)
    {
        f.OrderT = System.Math.Max(0.0, f.OrderT - dt);
        f.Heel = System.Math.Max(0.0, f.Heel - dt);
        f.ReadyT = f.Charge >= 1 ? f.ReadyT + dt : 0.0;
        if (f.Ordered is not null && (f.OrderT <= 0 || Fighters[f.Ordered] is not { Tired: false })) f.Ordered = null;
        if (f.Heel <= 0 || Players[f.Owner] is not { } p) return false;
        double d = f.Pos.DistanceTo(p.Pos), near = 1.0 + f.Size;
        f.Target = null;
        f.State = BrainState.Approach;
        f.Goal.SetFrom(d > near ? p.Pos + (f.Pos - p.Pos) * (near / d) : f.Pos);
        f.Look.SetFrom(p.Pos);
        f.Speed = d > near + 0.3 ? f.RunSpeed : 1.0;
        return true;
    }

    /// <summary>
    /// Suelta sola su habilidad: apenas tú la tambaleas (es el combo) o, si no
    /// pasa, después de esperarte un poco.
    /// </summary>
    bool _ownAbility(Fighter f, Fighter t, double dist)
        => f.Charge >= 1 && dist <= 10 && (t.Stagger > 0 && t.OpenByPlayer || f.ReadyT > ComboWait) && ReleaseAbility(f.Owner, t.Id);
}
