#nullable disable
namespace Worldloom.Features.Villages.Domain;

/// <summary>Cómo construye una raza (`aldeas_y_liga.md` §19.1).</summary>
public enum FolkCraftKind { Timber, Rock, Grove, Shell, Wing, Mushroom, Horn, Hide }

/// <summary>El oficio de construir de una raza: forma y color propio.</summary>
public sealed record FolkCraft(FolkCraftKind Kind, long Accent, long Second)
{
    public static readonly FolkCraft Plain = new(FolkCraftKind.Timber, 0xd9b45a, 0x8a5a34);

    /// <summary>De qué son sus casas de piezas; null: lo de su cultura (§19.3).</summary>
    public FolkStyle Style => Kind switch
    {
        FolkCraftKind.Rock or FolkCraftKind.Wing => FolkStyle.Stone,
        FolkCraftKind.Grove or FolkCraftKind.Hide => FolkStyle.Wood,
        FolkCraftKind.Shell or FolkCraftKind.Mushroom or FolkCraftKind.Horn => FolkStyle.Adobe,
        _ => null,
    };

    public static FolkCraft Of(FolkRoster roster, long id)
    {
        if (roster is null || id < 0 || id >= roster.All.Length) return Plain;
        var f = roster[id];
        var b = FolkForm.Of(roster, id);
        if (f.Base)
            return f.Home == FolkHome.Mountains ? new(FolkCraftKind.Rock, 0x6fc4c8, 0x7d7a76)
                : f.Home == FolkHome.Forest ? new(FolkCraftKind.Grove, 0x6d9a3e, 0x6b4a30)
                : f.Home == FolkHome.Coast ? new(FolkCraftKind.Shell, 0x2f8f94, 0xf0d9c4)
                : f.Home == FolkHome.Peaks ? new(FolkCraftKind.Wing, 0x8fb0cf, 0xf2efe6)
                : Plain;
        return b.Crown switch
        {
            FolkCrown.Mushroom => new(FolkCraftKind.Mushroom, b.Accent, 0xe6dcc6),
            FolkCrown.Horns => new(FolkCraftKind.Horn, b.Accent, 0xe2d3b4),
            _ => new(FolkCraftKind.Hide, b.Accent, 0xc49a6c),
        };
    }
}
