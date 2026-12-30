// Traducido de features/combat/domain/hit_parts.dart.
#nullable disable
namespace Worldloom.Features.Combat.Domain;


/// <summary>Dónde toca un golpe a una criatura (`combate.md` §18.12).</summary>
public sealed partial class BodyPart : DartEnum
{
    public static readonly BodyPart Head = new("head", 0, damage: 1.3, poise: 1.2, label: "Cabeza");
    public static readonly BodyPart Torso = new("torso", 1, damage: 1.0, poise: 1.0, label: "");
    public static readonly BodyPart Leg = new("leg", 2, damage: 0.85, poise: 1.3, label: "Pata");
    public static readonly BodyPart Tail = new("tail", 3, damage: 0.7, poise: 0.6, label: "Cola");

    public static readonly DartList<BodyPart> Values = DartList<BodyPart>.Unmodifiable(new BodyPart[] { Head, Torso, Leg, Tail });
    /// <summary>Multiplicador del daño y del desequilibrio.</summary>
    public readonly double Damage;
    /// <summary>Multiplicador del daño y del desequilibrio.</summary>
    public readonly double Poise;
    /// <summary>Lo que se lee sobre el número (vacío: el torso no se anuncia).</summary>
    public readonly string Label;

    public BodyPart(string enumName, long enumIndex, double damage, double poise, string label) : base(enumName, enumIndex)
    {
        this.Damage = damage;
        this.Poise = poise;
        this.Label = label;
    }
}

/// <summary>El contacto contra las partes del cuerpo (§18.12). Dart puro.</summary>
public static partial class HitParts
{

    /// <summary>
    /// El primer contacto del barrido de la hoja con alguna de [parts]: en
    /// el primer subpaso que toca, la parte más metida (menos distancia
    /// menos radio). Null si no toca ninguna.
    /// </summary>
    public static (Vector3 At, Vector3 Center, BodyPart Part)? Sweep(Vector3 eye, Vector3 hand0, Vector3 tip0, Vector3 hand1, Vector3 tip1, double reach, DartList<(Vector3 Center, BodyPart Part, double Radius)> parts)
    {
        var h = new Vector3(default(Vector3.CtorZero));
        var t = new Vector3(default(Vector3.CtorZero));
        for (long i = 0; i <= BladeSweep.Substeps; i++)
        {
            double k = (double)i / BladeSweep.Substeps;
            _lerpDir(hand0, hand1, k, h);
            _lerpDir(tip0, tip1, k, t);
            var (a, b) = BladeSweep.Segment(eye, h, t, reach);
            (Vector3 At, Vector3 Center, BodyPart Part)? best = default;
            double bestIn = DartDouble.Infinity;
            foreach ((Vector3 Center, BodyPart Part, double Radius) p in parts)
            {
                var q = BladeSweep.ClosestOnSegment(a, b, p.Center);
                double inside = q.DistanceTo(p.Center) - p.Radius;
                if (inside <= BladeSweep.Thickness && inside < bestIn)
                {
                    bestIn = inside;
                    best = (At: q, Center: p.Center, Part: p.Part);
                }
            }
            if (best is not null)
            {
                return best.Value;
            }
        }
        return null;
    }

    /// <summary>La parte más cercana a [at] (flechas y lo que ya sabe dónde tocó).</summary>
    public static BodyPart Nearest(DartList<(Vector3 Center, BodyPart Part, double Radius)> parts, Vector3 at)
    {
        var best = BodyPart.Torso;
        double d = DartDouble.Infinity;
        foreach ((Vector3 Center, BodyPart Part, double Radius) p in parts)
        {
            double x = at.DistanceTo(p.Center) - p.Radius;
            if (x < d)
            {
                d = x;
                best = p.Part;
            }
        }
        return best;
    }

    public static void _lerpDir(Vector3 a, Vector3 b, double k, Vector3 @out)
    {
        @out.SetValues(a.X + (b.X - a.X) * k, a.Y + (b.Y - a.Y) * k, a.Z + (b.Z - a.Z) * k);
        if (@out.Length2 < 1e-12)
        {
            @out.SetFrom(b);
        }
        @out.Normalize();
    }
}
