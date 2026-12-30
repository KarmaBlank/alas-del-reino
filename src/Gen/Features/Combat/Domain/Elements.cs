// Traducido de features/combat/domain/elements.dart.
#nullable disable
namespace Worldloom.Features.Combat.Domain;


/// <summary>Estados que dejan los elementos (`combate.md` §5.1, portados de Ecos).</summary>
public sealed partial class Status : DartEnum
{
    /// <summary>Fuego: acumula; 1 de daño por pila al empezar su turno.</summary>
    public static readonly Status Burn = new("burn", 0);
    /// <summary>Agua: dura 2 turnos (se renueva, no acumula).</summary>
    public static readonly Status Wet = new("wet", 1);
    /// <summary>Viento: dura 1 turno (se renueva).</summary>
    public static readonly Status Charged = new("charged", 2);
    /// <summary>Planta: acumula; 1 de daño por pila al empezar su turno.</summary>
    public static readonly Status Spores = new("spores", 3);
    /// <summary>Tierra: acumula hasta 5 (−6 % rapidez, +10 % quiebre por pila).</summary>
    public static readonly Status Mud = new("mud", 4);
    /// <summary>Luz: acumula hasta 9; cura al aliado que la lleva.</summary>
    public static readonly Status Light = new("light", 5);
    /// <summary>Aturdida: pierde su próximo turno.</summary>
    public static readonly Status Stun = new("stun", 6);

    public static readonly DartList<Status> Values = DartList<Status>.Unmodifiable(new Status[] { Burn, Wet, Charged, Spores, Mud, Light, Stun });

    private Status(string enumName, long enumIndex) : base(enumName, enumIndex) { }
}

/// <summary>Reacciones (`combate.md` §5.2). Una por golpe, antes del daño.</summary>
public sealed partial class Reaction : DartEnum
{
    public static readonly Reaction Storm = new("storm", 0, "Tormenta");
    public static readonly Reaction Blast = new("blast", 1, "Estallido");
    public static readonly Reaction Mudlock = new("mudlock", 2, "Barro");
    public static readonly Reaction Bake = new("bake", 3, "Cocer");
    public static readonly Reaction ShortCircuit = new("shortCircuit", 4, "Cortocircuito");
    public static readonly Reaction Combustion = new("combustion", 5, "Combustión");

    public static readonly DartList<Reaction> Values = DartList<Reaction>.Unmodifiable(new Reaction[] { Storm, Blast, Mudlock, Bake, ShortCircuit, Combustion });
    public readonly string Label;

    public Reaction(string enumName, long enumIndex, string label) : base(enumName, enumIndex)
    {
        this.Label = label;
    }

    public bool IsConvergence
    {
        get => (this == Blast) || (this == Combustion);
    }
}

/// <summary>Tablas de elementos: estado, tipo, afinidades y reacciones.</summary>
public static partial class Elements
{
    /// <summary>A qué es débil cada elemento (§5.3).</summary>
    public static readonly DartMap<CreatureElement, DartSet<CreatureElement>> WeakTo = new DartMap<CreatureElement, DartSet<CreatureElement>>
    {
        { CreatureElement.Fire, DartSet<CreatureElement>.Of(new CreatureElement[] { CreatureElement.Water, CreatureElement.Stone }) },
        { CreatureElement.Water, DartSet<CreatureElement>.Of(new CreatureElement[] { CreatureElement.Plant, CreatureElement.Wind }) },
        { CreatureElement.Plant, DartSet<CreatureElement>.Of(new CreatureElement[] { CreatureElement.Fire, CreatureElement.Wind }) },
        { CreatureElement.Wind, DartSet<CreatureElement>.Of(new CreatureElement[] { CreatureElement.Stone }) },
        { CreatureElement.Earth, DartSet<CreatureElement>.Of(new CreatureElement[] { CreatureElement.Water, CreatureElement.Plant }) },
        { CreatureElement.Stone, DartSet<CreatureElement>.Of(new CreatureElement[] { CreatureElement.Earth, CreatureElement.Water }) },
        { CreatureElement.Light, new DartSet<CreatureElement>() },
    };

    /// <summary>Estado que deja cada elemento (null: ninguno).</summary>
    public static Status StatusOf(CreatureElement e)
    {
        return ((Status)(e switch
        {
            var c1_ when c1_ == CreatureElement.Fire => Status.Burn,
            var c2_ when c2_ == CreatureElement.Water => Status.Wet,
            var c3_ when c3_ == CreatureElement.Wind => Status.Charged,
            var c4_ when c4_ == CreatureElement.Plant => Status.Spores,
            var c5_ when c5_ == CreatureElement.Earth => Status.Mud,
            var c6_ when c6_ == CreatureElement.Stone => null,
            var c7_ when c7_ == CreatureElement.Light => Status.Light,
        }));
    }

    /// <summary>Físico (tierra y piedra) o mágico.</summary>
    public static bool IsPhysical(CreatureElement e)
    {
        return (e == CreatureElement.Earth) || (e == CreatureElement.Stone);
    }

    /// <summary>Tope de pilas (los «de turnos» guardan turnos).</summary>
    public static long Cap(Status s)
    {
        return ((long)(s switch
        {
            var c8_ when (c8_ == Status.Burn || c8_ == Status.Spores) => 30L,
            var c9_ when c9_ == Status.Mud => 5L,
            var c10_ when c10_ == Status.Light => 9L,
            var c11_ when c11_ == Status.Wet => 2L,
            var c12_ when c12_ == Status.Charged => 1L,
            var c13_ when c13_ == Status.Stun => 1L,
        }));
    }

    /// <summary>Si el estado guarda turnos (se renueva) en vez de pilas.</summary>
    public static bool Timed(Status s)
    {
        return (s == Status.Wet) || (s == Status.Charged) || (s == Status.Stun);
    }

    /// <summary>
    /// Multiplicador de afinidad de un golpe de [attack] contra una criatura
    /// de [defense] (débil ×1,5, su propio elemento ×0,5; se multiplican).
    /// </summary>
    public static double Affinity(CreatureElement attack, DartList<CreatureElement> defense)
    {
        double m = 1.0;
        foreach (var d in defense)
        {
            if (WeakTo[d].Contains(attack))
            {
                m *= 1.5;
            }
            if (d == attack)
            {
                m *= 0.5;
            }
        }
        return m;
    }

    /// <summary>
    /// La reacción que dispara un golpe de [hit] sobre estos [statuses]
    /// (en orden de prioridad, como `kReactionTable` de Ecos).
    /// </summary>
    public static global::Worldloom.Features.Combat.Domain.Reaction Reaction(CreatureElement hit, DartMap<Status, long> statuses)
    {
        bool has(Status s)
        {
            return (statuses.Get(s) ?? 0) > 0;
        }
        if (has(Status.Wet) && (hit == CreatureElement.Wind))
        {
            return global::Worldloom.Features.Combat.Domain.Reaction.Storm;
        }
        if (has(Status.Spores) && (hit == CreatureElement.Fire))
        {
            return global::Worldloom.Features.Combat.Domain.Reaction.Blast;
        }
        if (has(Status.Wet) && (hit == CreatureElement.Earth))
        {
            return global::Worldloom.Features.Combat.Domain.Reaction.Mudlock;
        }
        if (has(Status.Mud) && (hit == CreatureElement.Fire))
        {
            return global::Worldloom.Features.Combat.Domain.Reaction.Bake;
        }
        if (has(Status.Charged) && (hit == CreatureElement.Water))
        {
            return global::Worldloom.Features.Combat.Domain.Reaction.ShortCircuit;
        }
        if (has(Status.Burn) && (hit == CreatureElement.Plant))
        {
            return global::Worldloom.Features.Combat.Domain.Reaction.Combustion;
        }
        return null;
    }

    public static string Label(CreatureElement e)
    {
        return ((string)(e switch
        {
            var c14_ when c14_ == CreatureElement.Fire => "Fuego",
            var c15_ when c15_ == CreatureElement.Water => "Agua",
            var c16_ when c16_ == CreatureElement.Wind => "Viento",
            var c17_ when c17_ == CreatureElement.Plant => "Planta",
            var c18_ when c18_ == CreatureElement.Earth => "Tierra",
            var c19_ when c19_ == CreatureElement.Stone => "Piedra",
            var c20_ when c20_ == CreatureElement.Light => "Luz",
        }));
    }
}
