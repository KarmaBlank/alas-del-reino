// Traducido de features/combat/domain/mount_moves.dart.
#nullable disable
namespace Worldloom.Features.Combat.Domain;


/// <summary>Lo que hace la montura cuando peleas montado (`combate.md` §9).</summary>
public sealed partial class MountMove : DartEnum
{
    /// <summary>Clic izquierdo: su técnica básica hacia delante.</summary>
    public static readonly MountMove Basic = new("basic", 0);
    /// <summary>Clic derecho: su segunda técnica (golpe a distancia o área).</summary>
    public static readonly MountMove Second = new("second", 1);
    /// <summary>Q: la habilidad cargada (embestida si la sabe).</summary>
    public static readonly MountMove Charged = new("charged", 2);

    public static readonly DartList<MountMove> Values = DartList<MountMove>.Unmodifiable(new MountMove[] { Basic, Second, Charged });

    private MountMove(string enumName, long enumIndex) : base(enumName, enumIndex) { }
}

/// <summary>Recargas y alcances de §9 (la carga de Q es la de §7.3).</summary>
public static partial class MountMoves
{
    public const double BasicCooldown = 0.7;
    public const double SecondCooldown = 4.0;
    public const double SecondRange = 12.0;
    public const double AreaRadius = 3.0;
    public const double ChargeDistance = 6.0;
    public const double ChargedStagger = 1.5;

    /// <summary>Alcance del golpe básico montado (u desde el centro de la montura).</summary>
    public static double BasicReach(double size)
    {
        return 1.6 + 0.8 * size;
    }

    /// <summary>
    /// La técnica de [move] entre las que lleva ([loadout], en orden de
    /// aprendizaje). null si no sabe ninguna que sirva.
    /// </summary>
    public static Technique TechniqueFor(MountMove move, DartList<Technique> loadout)
    {
        if (loadout.IsEmpty)
        {
            return null;
        }
        Technique kind(TechniqueKind k)
        {
            foreach (var t in loadout.Reversed)
            {
                if (t.Kind == k)
                {
                    return t;
                }
            }
            return null;
        }
        return ((Technique)(move switch
        {
            var c1_ when c1_ == MountMove.Basic => kind(TechniqueKind.Basic) ?? ((Technique)(object)loadout.First),
            var c2_ when c2_ == MountMove.Second => kind(TechniqueKind.Strike) ?? kind(TechniqueKind.Area),
            var c3_ when c3_ == MountMove.Charged => Strongest(loadout),
        }));
    }

    /// <summary>La más fuerte que sepa (§7.3): embestida, área, golpe o la básica.</summary>
    public static Technique Strongest(DartList<Technique> loadout)
    {
        foreach (var k in DartList<TechniqueKind>.Of(new TechniqueKind[]
        {
            TechniqueKind.Charge,
            TechniqueKind.Area,
            TechniqueKind.Strike,
            TechniqueKind.Basic,
        }))
        {
            foreach (var t in loadout.Reversed)
            {
                if (t.Kind == k)
                {
                    return t;
                }
            }
        }
        return loadout.IsEmpty ? (Technique)(null) : (Technique)(((Technique)(object)loadout.First));
    }

    /// <summary>Si el golpe es de área (todas las de alrededor).</summary>
    public static bool IsArea(Technique t)
    {
        return t.Kind == TechniqueKind.Area;
    }
}
