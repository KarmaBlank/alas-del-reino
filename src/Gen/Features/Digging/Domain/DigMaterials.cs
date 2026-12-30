// Traducido de features/digging/domain/dig_materials.dart.
#nullable disable
namespace Worldloom.Features.Digging.Domain;


/// <summary>
/// De qué es un cubito (`picar.md` §3). El índice es el código que se
/// guarda: no reordenar; se agrega al final.
/// </summary>
public sealed partial class DigMaterial : DartEnum
{
    /// <summary>Aire (picado). Código 0.</summary>
    public static readonly DigMaterial Air = new("air", 0);
    /// <summary>La capa de arriba de las praderas y bosques: tierra con pasto.</summary>
    public static readonly DigMaterial Sod = new("sod", 1);
    public static readonly DigMaterial Soil = new("soil", 2);
    public static readonly DigMaterial Sand = new("sand", 3);
    public static readonly DigMaterial Stone = new("stone", 4);
    public static readonly DigMaterial Snow = new("snow", 5);
    /// <summary>Barro del pantano.</summary>
    public static readonly DigMaterial Mud = new("mud", 6);
    /// <summary>
    /// Arcilla: bajo la arena de la playa y el barro del pantano
    /// (`construccion.md` §5.1). Se cuece en ladrillos y tejas.
    /// </summary>
    public static readonly DigMaterial Clay = new("clay", 7);
    /// <summary>
    /// Menas en la capa de piedra (`picar.md` §14): vetas de cobre y de
    /// hierro y racimos de cristal. Nunca son la capa natural de un bioma:
    /// salen de `DigOres` donde la piedra está a la vista.
    /// </summary>
    public static readonly DigMaterial Copper = new("copper", 8);
    public static readonly DigMaterial Iron = new("iron", 9);
    public static readonly DigMaterial Crystal = new("crystal", 10);
    /// <summary>
    /// Carbón de piedra: vetas negras en la roca
    /// (`progresion_y_automatizacion.md` §2). Código 11.
    /// </summary>
    public static readonly DigMaterial Coal = new("coal", 11);

    public static readonly DartList<DigMaterial> Values = DartList<DigMaterial>.Unmodifiable(new DigMaterial[] { Air, Sod, Soil, Sand, Stone, Snow, Mud, Clay, Copper, Iron, Crystal, Coal });

    private DigMaterial(string enumName, long enumIndex) : base(enumName, enumIndex) { }
}

/// <summary>Lo que se recoge y lo que se pone (`picar.md` §3).</summary>
public static partial class DigItems
{
    public const string Pico = "pico_piedra";
    public const string Tierra = "tierra";
    public const string Arena = "arena";
    public const string Nieve = "nieve";
    public const string Barro = "barro";
    /// <summary>
    /// Lo que dan las menas (`picar.md` §14). Los objetos los declara
    /// `estaciones.md` §2 (`MetalItems`); el cristal es el de la obra.
    /// </summary>
    public const string MenaCobre = "mena_cobre";
    public const string MenaHierro = "mena_hierro";
    public static readonly string Cristal = BuildingItems.Cristal;
    public const string CarbonMineral = "carbon_mineral";
    public static readonly DartList<ItemDef> All = DartList<ItemDef>.Of(new ItemDef[]
    {
        new ItemDef(Pico, "Pico de piedra", ItemKind.Tool),
        new ItemDef(Tierra, "Tierra", ItemKind.Material),
        new ItemDef(Arena, "Arena", ItemKind.Material),
        new ItemDef(Nieve, "Nieve", ItemKind.Material),
        new ItemDef(Barro, "Barro", ItemKind.Material),
    });
    /// <summary>
    /// Lo que se puede poner como cubito: el objeto y su material. La
    /// piedra (que ya existe para fogatas) también se pone.
    /// </summary>
    public static readonly DartMap<string, DigMaterial> Blocks = new DartMap<string, DigMaterial>
    {
        { Tierra, DigMaterial.Soil },
        { Arena, DigMaterial.Sand },
        { Nieve, DigMaterial.Snow },
        { Barro, DigMaterial.Mud },
        { Items.Piedra, DigMaterial.Stone },
        { BuildMaterials.Arcilla, DigMaterial.Clay },
    };
    /// <summary>El pico se hace a mano y se aprende al recoger piedra.</summary>
    public static readonly DartList<Recipe> Recipes = DartList<Recipe>.Unmodifiable(new Recipe[]
    {
        new Recipe(result: Pico, ingredients: new DartMap<string, long> { { Items.Palo, 3L }, { Items.Piedra, 3L }, { Items.Fibra, 2L } }, learnedBy: DartSet<string>.Of(new string[] { Items.Piedra }), group: RecipeGroup.Tools),
    });

    public static bool IsBlock(string id)
    {
        return Blocks.ContainsKey(id);
    }
}

/// <summary>Reglas de cada material (Dart puro).</summary>
public static partial class DigRules
{

    /// <summary>Golpes de pico para romper un cubito.</summary>
    public static long Hits(DigMaterial m)
    {
        return ((long)(m switch
        {
            var c1_ when c1_ == DigMaterial.Air => 0L,
            var c2_ when ((c2_ == DigMaterial.Sod || c2_ == DigMaterial.Soil) || c2_ == DigMaterial.Sand) => 1L,
            var c3_ when ((c3_ == DigMaterial.Snow || c3_ == DigMaterial.Mud) || c3_ == DigMaterial.Clay) => 1L,
            var c4_ when c4_ == DigMaterial.Stone => 3L,
            var c5_ when c5_ == DigMaterial.Crystal => 3L,
            var c6_ when c6_ == DigMaterial.Copper => 4L,
            var c7_ when c7_ == DigMaterial.Iron => 5L,
            var c8_ when c8_ == DigMaterial.Coal => 3L,
        }));
    }

    /// <summary>Piedra o mena: suena a piedra, no se ara, sale al picar hondo.</summary>
    public static bool IsRock(DigMaterial m)
    {
        return (m == DigMaterial.Stone) || (m == DigMaterial.Copper) || (m == DigMaterial.Iron) || (m == DigMaterial.Crystal) || (m == DigMaterial.Coal);
    }

    /// <summary>Lo que da al romperse (un objeto).</summary>
    public static string YieldOf(DigMaterial m)
    {
        return ((string)(m switch
        {
            var c9_ when c9_ == DigMaterial.Air => null,
            var c10_ when (c10_ == DigMaterial.Sod || c10_ == DigMaterial.Soil) => DigItems.Tierra,
            var c11_ when c11_ == DigMaterial.Sand => DigItems.Arena,
            var c12_ when c12_ == DigMaterial.Stone => Items.Piedra,
            var c13_ when c13_ == DigMaterial.Snow => DigItems.Nieve,
            var c14_ when c14_ == DigMaterial.Mud => DigItems.Barro,
            var c15_ when c15_ == DigMaterial.Clay => BuildMaterials.Arcilla,
            var c16_ when c16_ == DigMaterial.Copper => DigItems.MenaCobre,
            var c17_ when c17_ == DigMaterial.Iron => DigItems.MenaHierro,
            var c18_ when c18_ == DigMaterial.Crystal => DigItems.Cristal,
            var c19_ when c19_ == DigMaterial.Coal => DigItems.CarbonMineral,
        }));
    }

    /// <summary>
    /// La capa de arriba **como se ve** (`granja.md` §4.2): el bioma no
    /// alcanza, porque las dunas del interior son tierra seca pintada de
    /// arena (meseta con el tinte del continente) y la nieve se pinta por
    /// altura sobre cualquier bioma. Por el color lineal [c] de la
    /// superficie: casi blanco → nieve; amarillo o tostado claro (rojo
    /// ≥ 0,3, verde 0,5–0,9 del rojo, azul ≤ 0,5 del rojo; la roca y los
    /// acantilados son más grises) → arena; si no, la capa natural de [b].
    /// </summary>
    public static DigMaterial Top(Biome b, LinearColor c)
    {
        return Looks(c) ?? Natural(b, 0L);
    }

    /// <summary>
    /// Nieve o arena si el color lineal [c] de la superficie lo parece; si
    /// no, null (ver [top]).
    /// </summary>
    public static DigMaterial Looks(LinearColor c)
    {
        double lo = System.Math.Min(c.R, System.Math.Min(c.G, c.B));
        if (lo >= 0.55 && c.B >= c.R * 0.8)
        {
            return DigMaterial.Snow;
        }
        if (c.R >= 0.3 && c.G >= c.R * 0.5 && c.G <= c.R * 0.9 && c.B <= c.R * 0.5)
        {
            return DigMaterial.Sand;
        }
        return null;
    }

    /// <summary>
    /// El perfil del suelo **como se ve** a [depth] capas (`picar.md`,
    /// `granja.md` §4.2): donde la tierra se ve de arena ([top]) es arena
    /// hasta la capa 6 y donde se ve nevada, nieve en las 2 de arriba; lo
    /// de abajo (y lo que no es tierra) sigue el perfil de [b].
    /// </summary>
    public static DigMaterial Layer(Biome b, LinearColor c, long depth)
    {
        var n = Natural(b, depth);
        // Una pared pelada en la zona nevada se ve de roca: es piedra. Con
        // nieve abajo, las bocas de las cuevas salían con un borde de dientes
        // blancos (2026-12-25).
        if ((n == DigMaterial.Snow) && (Looks(c) != DigMaterial.Snow))
        {
            return DigMaterial.Stone;
        }
        if ((n != DigMaterial.Sod) && (n != DigMaterial.Soil))
        {
            return n;
        }
        return ((DigMaterial)(Top(b, c) switch
        {
            var c20_ when c20_ == DigMaterial.Sand && (depth < 6) => DigMaterial.Sand,
            var c21_ when c21_ == DigMaterial.Snow && (depth < 2) => DigMaterial.Snow,
            _ => n,
        }));
    }

    /// <summary>
    /// Material natural a [depth] capas bajo la superficie (0 la de
    /// arriba) en el bioma [b]: el perfil del suelo de cada bioma.
    /// </summary>
    public static DigMaterial Natural(Biome b, long depth)
    {
        switch (b)
        {
            case var c23_ when c23_ == Biome.Beach:
            case var c24_ when c24_ == Biome.DeepSea:
            case var c25_ when c25_ == Biome.ShallowSea:
                return (depth < 6) ? DigMaterial.Sand : (depth < 8) ? DigMaterial.Clay : DigMaterial.Stone;
            case var c26_ when c26_ == Biome.Meadow:
            case var c27_ when c27_ == Biome.Forest:
            case var c28_ when c28_ == Biome.DryGrass:
            case var c29_ when c29_ == Biome.Plateau:
                return (depth == 0) ? DigMaterial.Sod : (depth < 5) ? DigMaterial.Soil : DigMaterial.Stone;
            case var c30_ when c30_ == Biome.ColdForest:
            case var c31_ when c31_ == Biome.Tundra:
                return (depth == 0) ? DigMaterial.Sod : (depth < 3) ? DigMaterial.Soil : DigMaterial.Stone;
            case var c32_ when c32_ == Biome.Swamp:
                return (depth < 4) ? DigMaterial.Mud : (depth < 6) ? DigMaterial.Clay : DigMaterial.Soil;
            case var c33_ when c33_ == Biome.Hills:
                // 2 de tierra antes de la piedra (2026-12-09: el primer golpe ya
                // sacaba piedra).
                return (depth == 0) ? DigMaterial.Sod : (depth < 3) ? DigMaterial.Soil : DigMaterial.Stone;
            case var c34_ when c34_ == Biome.Rock:
            case var c35_ when c35_ == Biome.Cliffs:
                return DigMaterial.Stone;
            case var c36_ when c36_ == Biome.Snow:
                return (depth < 2) ? DigMaterial.Snow : DigMaterial.Stone;
            default: throw new DartStateError("switch");
        }
    }

    /// <summary>
    /// La capa que deja aplanar (`picar.md` §1.1): la de arriba del lugar
    /// como se ve, sin pasto (tierra donde hay pasto).
    /// </summary>
    public static DigMaterial FlatTop(Biome b, LinearColor c)
    {
        var m = Layer(b, c, 0L);
        return (m == DigMaterial.Sod) ? DigMaterial.Soil : m;
    }

    /// <summary>
    /// Color lineal del cubito: [top] es el color del bioma en la superficie
    /// (el del terreno), para que el pasto de un cubito sea el del prado. La
    /// arena y la nieve que se ven ([looks]) son del color de su suelo: la
    /// duna tostada no abre un hoyo amarillo claro.
    /// </summary>
    public static (double, double, double) Color(DigMaterial m, LinearColor top)
    {
        return (((double, double, double))(m switch
        {
            var c37_ when c37_ == DigMaterial.Sod => (top.R, top.G, top.B),
            var c38_ when (c38_ == DigMaterial.Sand || c38_ == DigMaterial.Snow) && (Looks(top) == m) => (top.R, top.G, top.B),
            var c39_ when c39_ == DigMaterial.Soil => (0.26, 0.17, 0.10),
            var c40_ when c40_ == DigMaterial.Sand => (0.78, 0.68, 0.46),
            var c41_ when c41_ == DigMaterial.Stone => (0.20, 0.185, 0.165),
            var c42_ when c42_ == DigMaterial.Snow => (0.92, 0.94, 0.97),
            var c43_ when c43_ == DigMaterial.Mud => (0.24, 0.19, 0.12),
            var c44_ when c44_ == DigMaterial.Clay => (0.42, 0.24, 0.15),
            var c45_ when c45_ == DigMaterial.Copper => (0.62, 0.30, 0.12),
            var c46_ when c46_ == DigMaterial.Iron => (0.40, 0.14, 0.08),
            var c47_ when c47_ == DigMaterial.Crystal => (0.55, 0.80, 0.95),
            var c48_ when c48_ == DigMaterial.Coal => (0.06, 0.06, 0.07),
            var c49_ when c49_ == DigMaterial.Air => (0.0, 0.0, 0.0),
        }));
    }
}
