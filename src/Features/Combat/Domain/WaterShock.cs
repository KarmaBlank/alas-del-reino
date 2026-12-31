#nullable disable
namespace Worldloom.Features.Combat.Domain;

public partial class Fighter
{
    /// <summary>Con las patas en el agua, y bajo la lluvia (lo escribe el controlador).</summary>
    public bool InWater, InRain;
    internal double Soak;
}

public partial class FightPlayer
{
    public bool InWater;
}

/// <summary>
/// El lugar cuenta (`combate_v3.md` §6.1): el agua y la lluvia mojan, y el rayo
/// corre por el agua hasta todo el que la toca, también tú.
/// </summary>
public partial class ActionFight
{
    /// <summary>Hasta dónde corre el rayo por el agua (u), y lo que llega pegado y en el borde.</summary>
    public const double ShockReach = 12.0, ShockNear = 0.75, ShockFar = 0.25;
    /// <summary>Lo que te llega a ti de tu propio rayo o del de un amigo: avisa, no mata.</summary>
    public const double ShockToPlayer = 0.35;
    /// <summary>Cada cuánto vuelve a mojar (s): en el agua, seguido; la lluvia tarda.</summary>
    public const double SoakWater = 1.0, SoakRain = 8.0;

    public static double ShockAt(double d) =>
        d >= ShockReach ? 0 : ShockNear + (ShockFar - ShockNear) * d / ShockReach;

    void Soak(Fighter f, double dt)
    {
        if (!f.InWater && !f.InRain) { f.Soak = 0; return; }
        f.Soak += dt;
        if (f.Soak < (f.InWater ? SoakWater : SoakRain)) return;
        f.Soak = 0;
        if (f.C.Statuses.Get(Status.Burn) is > 0) f.C.Statuses.RemoveOrNull(Status.Burn);
        _addStatus(f, Status.Wet);
    }

    /// <summary>Un golpe de rayo sobre [hit]: si está en el agua, corre por ella.</summary>
    void Conduct(Fighter hit, double dmg, string source)
    {
        if (!hit.InWater || dmg <= 0) return;
        bool wild = !source.StartsWith("j:") && Fighters[source] is { Wild: true };
        foreach (var o in Fighters.Values.ToList())
        {
            if (o == hit || !o.InWater || o.Tired) continue;
            double part = ShockAt(o.Pos.DistanceTo(hit.Pos));
            if (part <= 0) continue;
            // A los del mismo lado les llega menos: se avisa, no se castiga.
            if (o.Wild == wild) part *= ShockToPlayer;
            _hitElement = CreatureElement.Wind;
            _damage(o, System.Math.Max(1, D.RoundToDouble(dmg * part)), source);
            _stagger(o, 0.4);
            Events.Add(new FightEvent(FightEventKind.Shock, actor: hit.Id, target: o.Id, at: o.Pos.Clone(), value: part));
        }
        foreach (var p in Players.Values)
        {
            if (!p.InWater) continue;
            double part = ShockAt(p.Pos.DistanceTo(hit.Pos)) * (wild ? 1 : ShockToPlayer);
            if (part > 0) Events.Add(new FightEvent(FightEventKind.Shock, actor: hit.Id, target: p.Key, at: hit.Pos.Clone(), value: D.RoundToDouble(System.Math.Min(20, dmg * part))));
        }
        _hitElement = null;
    }

    /// <summary>De qué elemento es el golpe que se está aplicando y si le dolió más o menos.</summary>
    internal CreatureElement _hitElement;
    internal double _hitAffinity = 1;

    /// <summary>Lo que cuenta el número: `elemento|afinidad`.</summary>
    string HitTag() => _hitElement is null ? "" : $"{_hitElement.Index}|{(_hitAffinity > 1.01 ? 1 : _hitAffinity < 0.99 ? -1 : 0)}";

    public static (CreatureElement Element, int Affinity) ReadTag(string tag)
    {
        var p = (tag ?? "").Split('|');
        return p.Length == 2 && int.TryParse(p[0], out int e) && int.TryParse(p[1], out int a) && e >= 0 && e < CreatureElement.Values.Length ? (CreatureElement.Values[e], a) : (null, 0);
    }
}
