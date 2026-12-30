// Traducido de features/combat/domain/bow_tiers.dart.
#nullable disable
namespace Worldloom.Features.Combat.Domain;


/// <summary>
/// Los arcos por tier (dueño, 2026-12-15: «hoy no hay tiers: se hace con
/// madera y cuerda y siempre rinde como uno bueno»):
///
/// | Tier | Arco | Salida floja → a tope | Daño |
/// |---|---|---|---|
/// | 0 madera | rústico (`arco`, el de siempre) | 3 → 30 u/s | ×0,8 |
/// | 2 cobre | reforzado (`arco_cobre`) | 6 → 40 u/s | ×1 |
/// | 3 hierro | compuesto (`arco_hierro`) | 12 → 52 u/s | ×1,25 |
///
/// El rústico con poca tensión cae casi al frente y a tope llega lejos,
/// pero no tanto; el compuesto (como el de antes, 8 → 50) ya sale
/// disparado con poca tensión y a tope llega muy lejos. Más adelante, uno
/// de material raro (ámbar de albor, tier 4).
/// </summary>
public static partial class BowTiers
{
    public const string Rustico = "arco";
    public const string Reforzado = "arco_cobre";
    public const string Compuesto = "arco_hierro";
    public static readonly (double Curve, double Damage, string Id, double MaxSpeed, double MinSpeed, string Name, long Tier, DartList<double> Tint) Rustic = (Curve: 2.0, Damage: 0.8, Id: Rustico, MaxSpeed: 30.0, MinSpeed: 3.0, Name: "Arco rústico", Tier: 0L, Tint: (DartList<double>)(null));
    public static readonly (double Curve, double Damage, string Id, double MaxSpeed, double MinSpeed, string Name, long Tier, DartList<double> Tint) Reinforced = (Curve: 1.7, Damage: 1.0, Id: Reforzado, MaxSpeed: 40.0, MinSpeed: 6.0, Name: "Arco reforzado", Tier: 2L, Tint: DartList<double>.Unmodifiable(new double[] { 0.78, 0.45, 0.22 }));
    public static readonly (double Curve, double Damage, string Id, double MaxSpeed, double MinSpeed, string Name, long Tier, DartList<double> Tint) Composite = (Curve: 1.4, Damage: 1.25, Id: Compuesto, MaxSpeed: 52.0, MinSpeed: 12.0, Name: "Arco compuesto", Tier: 3L, Tint: DartList<double>.Unmodifiable(new double[] { 0.55, 0.58, 0.64 }));
    public static readonly DartList<(double Curve, double Damage, string Id, double MaxSpeed, double MinSpeed, string Name, long Tier, DartList<double> Tint)> All = DartList<(double Curve, double Damage, string Id, double MaxSpeed, double MinSpeed, string Name, long Tier, DartList<double> Tint)>.Unmodifiable(new (double Curve, double Damage, string Id, double MaxSpeed, double MinSpeed, string Name, long Tier, DartList<double> Tint)[]
    {
        Rustic,
        Reinforced,
        Composite,
    });
    public static readonly DartMap<string, (double Curve, double Damage, string Id, double MaxSpeed, double MinSpeed, string Name, long Tier, DartList<double> Tint)> _byId = D.Build(new DartMap<string, (double Curve, double Damage, string Id, double MaxSpeed, double MinSpeed, string Name, long Tier, DartList<double> Tint)>(), l1_ =>
    {
        foreach ((double Curve, double Damage, string Id, double MaxSpeed, double MinSpeed, string Name, long Tier, DartList<double> Tint) b in All)
        {
            l1_[b.Id] = b;
        }
    });

    public static (double Curve, double Damage, string Id, double MaxSpeed, double MinSpeed, string Name, long Tier, DartList<double> Tint)? Of(string id)
    {
        return (id is null) ? ((double Curve, double Damage, string Id, double MaxSpeed, double MinSpeed, string Name, long Tier, DartList<double> Tint)?)(null) : ((double Curve, double Damage, string Id, double MaxSpeed, double MinSpeed, string Name, long Tier, DartList<double> Tint)?)(_byId.Get(id));
    }

    public static bool IsBow(string id)
    {
        return Of(id) is not null;
    }

    /// <summary>Velocidad de salida (u/s) de [b] con tensión [draw] (0–1).</summary>
    public static double Speed((double Curve, double Damage, string Id, double MaxSpeed, double MinSpeed, string Name, long Tier, DartList<double> Tint) b, double draw)
    {
        double d = D.Clamp((double)draw, 0.0, 1.0);
        return b.MinSpeed + (b.MaxSpeed - b.MinSpeed) * D.Pow(d, b.Curve);
    }
}
