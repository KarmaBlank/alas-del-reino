// Traducido de features/planet/domain/biome.dart.
#nullable disable
namespace Worldloom.Features.Planet.Domain;


/// <summary>
/// Tipos de terreno del planeta (`worldgen.md` §5). El color de cada uno
/// vive en `BiomePalette` para que la paleta se pueda ajustar sin tocar la
/// lógica.
/// </summary>
public sealed partial class Biome : DartEnum
{
    public static readonly Biome DeepSea = new("deepSea", 0);
    public static readonly Biome ShallowSea = new("shallowSea", 1);
    public static readonly Biome Beach = new("beach", 2);
    /// <summary>Pradera de viento.</summary>
    public static readonly Biome Meadow = new("meadow", 3);
    /// <summary>Pradera seca, cálida.</summary>
    public static readonly Biome DryGrass = new("dryGrass", 4);
    /// <summary>Bosque de alas (árboles altos, húmedo).</summary>
    public static readonly Biome Forest = new("forest", 5);
    /// <summary>Bosque frío de las tierras altas o del norte.</summary>
    public static readonly Biome ColdForest = new("coldForest", 6);
    /// <summary>Pradera fría y rala.</summary>
    public static readonly Biome Tundra = new("tundra", 7);
    /// <summary>Pantano bajo, al ras del agua.</summary>
    public static readonly Biome Swamp = new("swamp", 8);
    /// <summary>Meseta seca y alta.</summary>
    public static readonly Biome Plateau = new("plateau", 9);
    /// <summary>Colinas de piedra.</summary>
    public static readonly Biome Hills = new("hills", 10);
    /// <summary>Roca de montaña.</summary>
    public static readonly Biome Rock = new("rock", 11);
    /// <summary>Acantilados de la costa.</summary>
    public static readonly Biome Cliffs = new("cliffs", 12);
    /// <summary>Cordillera nevada.</summary>
    public static readonly Biome Snow = new("snow", 13);

    public static readonly DartList<Biome> Values = DartList<Biome>.Unmodifiable(new Biome[] { DeepSea, ShallowSea, Beach, Meadow, DryGrass, Forest, ColdForest, Tundra, Swamp, Plateau, Hills, Rock, Cliffs, Snow });

    private Biome(string enumName, long enumIndex) : base(enumName, enumIndex) { }
}

/// <summary>Color lineal RGB (no sRGB): es lo que espera el motor en vertex colors.</summary>
public partial class LinearColor
{
    public readonly double R;
    public readonly double G;
    public readonly double B;

    public LinearColor(double r, double g, double b)
    {
        this.R = r;
        this.G = g;
        this.B = b;
    }

    public LinearColor Lerp(LinearColor o, double t)
    {
        return new LinearColor(R + (o.R - R) * t, G + (o.G - G) * t, B + (o.B - B) * t);
    }

    public LinearColor Scale(double s)
    {
        return new LinearColor(R * s, G * s, B * s);
    }
}

/// <summary>Paleta de fantasía clásica: prados verdes, bosques oscuros, playas claras.</summary>
public static partial class BiomePalette
{
    public static readonly LinearColor DeepSea = new LinearColor(0.14, 0.27, 0.27);
    public static readonly LinearColor ShallowSea = new LinearColor(0.74, 0.66, 0.44);
    public static readonly LinearColor Beach = new LinearColor(0.72, 0.61, 0.30);
    public static readonly LinearColor Meadow = new LinearColor(0.27, 0.56, 0.05);
    public static readonly LinearColor LushMeadow = new LinearColor(0.15, 0.42, 0.05);
    public static readonly LinearColor DryGrass = new LinearColor(0.4, 0.55, 0.08);
    public static readonly LinearColor Forest = new LinearColor(0.05, 0.2, 0.04);
    public static readonly LinearColor ColdForest = new LinearColor(0.025, 0.075, 0.05);
    public static readonly LinearColor Tundra = new LinearColor(0.22, 0.42, 0.12);
    public static readonly LinearColor Swamp = new LinearColor(0.07, 0.14, 0.05);
    public static readonly LinearColor Plateau = new LinearColor(0.42, 0.30, 0.14);
    public static readonly LinearColor Hills = new LinearColor(0.2, 0.4, 0.07);
    public static readonly LinearColor Rock = new LinearColor(0.17, 0.155, 0.14);
    /// <summary>
    /// Tierra ocre: lo que asoma donde la ladera pierde el pasto, antes de la
    /// roca (`iluminacion.md` §10).
    /// </summary>
    public static readonly LinearColor Soil = new LinearColor(0.27, 0.155, 0.07);
    public static readonly LinearColor Cliffs = new LinearColor(0.30, 0.27, 0.22);
    public static readonly LinearColor Snow = new LinearColor(0.87, 0.91, 0.95);
    public static readonly LinearColor Water = new LinearColor(0.02, 0.13, 0.26);
}
