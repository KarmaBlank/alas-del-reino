// Traducido de features/stations/domain/tool_tiers.dart.
#nullable disable
namespace Worldloom.Features.Stations.Domain;


/// <summary>Qué clase de herramienta (`progresion_y_automatizacion.md` §2.1).</summary>
public sealed partial class ToolKind : DartEnum
{
    public static readonly ToolKind Axe = new("axe", 0);
    public static readonly ToolKind Pick = new("pick", 1);
    public static readonly ToolKind Hoe = new("hoe", 2);
    public static readonly ToolKind Can = new("can", 3);

    public static readonly DartList<ToolKind> Values = DartList<ToolKind>.Unmodifiable(new ToolKind[] { Axe, Pick, Hoe, Can });

    private ToolKind(string enumName, long enumIndex) : base(enumName, enumIndex) { }
}

/// <summary>
/// Los tiers de herramientas de la fase A (`progresion_y_automatizacion.md`
/// §2–§2.1). Lógica pura: qué rompe cada pico, cuánto vale un golpe y qué
/// área ara o moja cada azada y regadera.
/// </summary>
public static partial class ToolTiers
{
    public const long Flint = 0;
    public const long Stone = 1;
    public const long Copper = 2;
    public const long Iron = 3;
    /// <summary>El metal de una herramienta: su cara y su sombra (null: piedra o pedernal). Los mismos tonos que su ícono.</summary>
    public static (Vector3 Face, Vector3 Dark)? MetalOf(string id) => (id is null ? null : Of(id))?.Tier switch
    {
        Copper => (Vector3.Create(0.76, 0.46, 0.26), Vector3.Create(0.5, 0.27, 0.15)),
        Iron => (Vector3.Create(0.7, 0.74, 0.8), Vector3.Create(0.42, 0.46, 0.53)),
        _ => null,
    };

    public static readonly DartList<string> Names = DartList<string>.Unmodifiable(new string[] { "pedernal", "piedra", "cobre", "hierro" });
    // Ids (los de antes no cambian: `hacha_piedra` es la de pedernal).
    public const string HachaPedernal = "hacha_piedra";
    public const string HachaRoca = "hacha_roca";
    public const string HachaCobre = "hacha_cobre";
    public const string HachaHierro = "hacha_hierro";
    public const string PicoPiedra = "pico_piedra";
    public const string PicoCobre = "pico_cobre";
    public const string PicoHierro = "pico_hierro";
    public const string Azada = "azada";
    public const string AzadaCobre = "azada_cobre";
    public const string AzadaHierro = "azada_hierro";
    public const string Regadera = "regadera";
    public const string RegaderaCobre = "regadera_cobre";
    public const string RegaderaHierro = "regadera_hierro";
    public static readonly DartList<(string Id, ToolKind Kind, long Tier)> All = DartList<(string Id, ToolKind Kind, long Tier)>.Unmodifiable(new (string Id, ToolKind Kind, long Tier)[]
    {
        (Id: HachaPedernal, Kind: ToolKind.Axe, Tier: Flint),
        (Id: HachaRoca, Kind: ToolKind.Axe, Tier: Stone),
        (Id: HachaCobre, Kind: ToolKind.Axe, Tier: Copper),
        (Id: HachaHierro, Kind: ToolKind.Axe, Tier: Iron),
        (Id: PicoPiedra, Kind: ToolKind.Pick, Tier: Stone),
        (Id: PicoCobre, Kind: ToolKind.Pick, Tier: Copper),
        (Id: PicoHierro, Kind: ToolKind.Pick, Tier: Iron),
        (Id: Azada, Kind: ToolKind.Hoe, Tier: Stone),
        (Id: AzadaCobre, Kind: ToolKind.Hoe, Tier: Copper),
        (Id: AzadaHierro, Kind: ToolKind.Hoe, Tier: Iron),
        (Id: Regadera, Kind: ToolKind.Can, Tier: Stone),
        (Id: RegaderaCobre, Kind: ToolKind.Can, Tier: Copper),
        (Id: RegaderaHierro, Kind: ToolKind.Can, Tier: Iron),
    });
    public static readonly DartMap<string, (string Id, ToolKind Kind, long Tier)> _byId = D.Build(new DartMap<string, (string Id, ToolKind Kind, long Tier)>(), l1_ =>
    {
        foreach ((string Id, ToolKind Kind, long Tier) t in All)
        {
            l1_[t.Id] = t;
        }
    });
    /// <summary>
    /// Golpes por árbol relativos (§2.1: 3 · 2,5 · 2 · 1,5): un golpe vale
    /// 3 / golpes del de pedernal.
    /// </summary>
    public static readonly DartList<double> AxePower = DartList<double>.Unmodifiable(new double[] { 1.0, 1.2, 1.5, 2.0 });
    /// <summary>Velocidad de picado: un golpe vale esto de uno de piedra.</summary>
    public static readonly DartList<double> PickPower = DartList<double>.Unmodifiable(new double[] { 1.0, 1.0, 1.3, 1.6 });

    public static (string Id, ToolKind Kind, long Tier)? Of(string id)
    {
        return (id is null) ? ((string Id, ToolKind Kind, long Tier)?)(null) : ((string Id, ToolKind Kind, long Tier)?)(_byId.Get(id));
    }

    public static bool IsKind(string id, ToolKind k)
    {
        return (Of(id) is { } t2_ ? t2_.Kind : default(ToolKind)) == k;
    }

    /// <summary>El tier de [id] si es de la clase [k]; si no, -1.</summary>
    public static long TierOf(string id, ToolKind k)
    {
        (string Id, ToolKind Kind, long Tier)? t = Of(id);
        return ((t is null) || (t.Value.Kind != k)) ? -1L : t.Value.Tier;
    }

    /// <summary>Lo que vale un golpe de [id] (1 si no es hacha ni pico).</summary>
    public static double Power(string id)
    {
        (string Id, ToolKind Kind, long Tier)? t = Of(id);
        if (t is null)
        {
            return 1.0;
        }
        return ((double)(t.Value.Kind switch
        {
            var c3_ when c3_ == ToolKind.Axe => AxePower[t.Value.Tier],
            var c4_ when c4_ == ToolKind.Pick => PickPower[t.Value.Tier],
            _ => 1.0,
        }));
    }

    /// <summary>
    /// El pico que hace falta para romper [m] (0: cualquiera o a mano).
    /// Con piedra se pica piedra, cobre y carbón; el hierro pide cobre; el
    /// cristal (la futura mena de ámbar, tier 4) pide hierro.
    /// </summary>
    public static long Needs(DigMaterial m)
    {
        return ((long)(m switch
        {
            var c6_ when ((c6_ == DigMaterial.Stone || c6_ == DigMaterial.Copper) || c6_ == DigMaterial.Coal) => Stone,
            var c7_ when c7_ == DigMaterial.Iron => Copper,
            var c8_ when c8_ == DigMaterial.Crystal => Iron,
            _ => 0L,
        }));
    }

    /// <summary>
    /// Si el pico [id] rompe [m]. Lo blando (tierra, arena…) se cava con
    /// cualquier pico.
    /// </summary>
    public static bool CanBreak(string id, DigMaterial m)
    {
        long need = Needs(m);
        return (need == 0) || TierOf(id, ToolKind.Pick) >= need;
    }

    /// <summary>El aviso cuando no puede: «Muy duro: necesitas un pico de cobre».</summary>
    public static string TooHard(DigMaterial m)
    {
        return $"Muy duro: necesitas un pico de {Names[Needs(m)]}";
    }

    /// <summary>
    /// La azada: lo que ara un clic sin arrastrar (§2.1: 1, 1×3, 3×3) y el
    /// lado máximo del rectángulo al arrastrar (`granja.md` §4.2).
    /// </summary>
    public static DartList<(long, long)> HoeStamp(string id, (long, long) c)
    {
        long t = TierOf(id, ToolKind.Hoe);
        var (i, j) = c;
        if (t >= Iron)
        {
            return D.Build(new DartList<(long, long)>(), l10_ =>
            {
                for (long dj = -1; dj <= 1; dj++)
                {
                    for (long di = -1; di <= 1; di++)
                    {
                        l10_.Add((i + di, j + dj));
                    }
                }
            });
        }
        if (t == Copper)
        {
            return DartList<(long, long)>.Of(new (long, long)[] { (i - 1, j), (i, j), (i + 1, j) });
        }
        return DartList<(long, long)>.Of(new (long, long)[] { c });
    }

    public static long HoeRectMax(string id)
    {
        return ((long)(TierOf(id, ToolKind.Hoe) switch
        {
            var c11_ when c11_ >= Iron => 6L,
            var c12_ when c12_ == Copper => 4L,
            _ => 3L,
        }));
    }

    /// <summary>
    /// La regadera: el lado del cuadro que moja una carga (3, 3, 5) y las
    /// cargas por llenado (10, 20, 20).
    /// </summary>
    public static long CanSide(string id)
    {
        return (TierOf(id, ToolKind.Can) >= Iron) ? 5L : 3L;
    }

    public static long CanCharges(string id)
    {
        return (TierOf(id, ToolKind.Can) >= Copper) ? 20L : 10L;
    }

    /// <summary>El cuadro de [side] × [side] alrededor de [c].</summary>
    public static DartList<(long, long)> Square((long, long) c, long side)
    {
        long r = D.DivInt(side, 2);
        return D.Build(new DartList<(long, long)>(), l14_ =>
        {
            for (long dj = -r; dj <= r; dj++)
            {
                for (long di = -r; di <= r; di++)
                {
                    l14_.Add((c.Item1 + di, c.Item2 + dj));
                }
            }
        });
    }
}
