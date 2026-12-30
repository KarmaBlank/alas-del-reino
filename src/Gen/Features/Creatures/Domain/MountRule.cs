#nullable disable
namespace Worldloom.Features.Creatures.Domain;

/// <summary>
/// El cuerpo decide quién se monta (`criaturas.md` §19.4): la especie que mide
/// desde [MinSize] y tiene lomo o cuello donde sentarse. Las aves del jugador
/// van aparte (`mount.md`).
/// </summary>
public static class MountRule
{
    /// <summary>Tamaño medio de la especie desde el que lleva al viajero.</summary>
    public const double MinSize = 1.1;

    /// <summary>Tiene un lomo que va a lo largo: los peces y las aves, no.</summary>
    public static bool HasSeat(BodyPlan plan) => plan == BodyPlan.Quadruped || plan == BodyPlan.Biped || plan == BodyPlan.Serpent || plan == BodyPlan.Manta;

    /// <summary>
    /// Por dónde la lleva su cuerpo: las nadadoras, por el agua; las de patas y
    /// aletas, por tierra y agua; el resto, por tierra. None: no se monta.
    /// </summary>
    public static MountKind KindOf(SpeciesDef s)
    {
        if (!HasSeat(s.Plan) || (s.MinSize + s.MaxSize) / 2 < MinSize - 1e-9) return MountKind.None;
        if (s.Aquatic) return MountKind.Water;
        return s.FinCount > 0 && s.LegCount > 0 ? MountKind.Amphibious : MountKind.Land;
    }

    /// <summary>
    /// [s] con lo que gana por su cuerpo. La que ya se montaba queda igual, y
    /// de la que gana solo cambia que se monta ([SpeciesDef.MountByBody]).
    /// </summary>
    public static SpeciesDef Grant(SpeciesDef s)
    {
        if (s.Rideable || !s.Implemented) return s;
        var kind = KindOf(s);
        return kind == MountKind.None ? s : s.WithBodyMount(kind);
    }

    public static DartList<SpeciesDef> GrantAll(DartList<SpeciesDef> species)
    {
        var all = new DartList<SpeciesDef>();
        foreach (var s in species) all.Add(Grant(s));
        return all;
    }
}
