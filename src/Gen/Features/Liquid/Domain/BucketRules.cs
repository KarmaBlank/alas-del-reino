// Traducido de features/liquid/domain/bucket_rules.dart.
#nullable disable
namespace Worldloom.Features.Liquid.Domain;


/// <summary>Lo que mira el balde (`water.md` §12.4).</summary>
public sealed partial class BucketAim : DartEnum
{
    /// <summary>Nada a la vista (cielo, muy lejos).</summary>
    public static readonly BucketAim None = new("none", 0);
    /// <summary>Agua, pero más lejos que el alcance.</summary>
    public static readonly BucketAim FarWater = new("farWater", 1);
    /// <summary>Agua de celdas con menos de `LiquidItems.minTake`.</summary>
    public static readonly BucketAim FewWater = new("fewWater", 2);
    /// <summary>Agua de celdas que alcanza para llenarlo.</summary>
    public static readonly BucketAim CellWater = new("cellWater", 3);
    /// <summary>
    /// El mar, un río o un lago (con el balde lleno, también más allá del
    /// alcance: se tira al agua desde la orilla).
    /// </summary>
    public static readonly BucketAim NaturalWater = new("naturalWater", 4);
    /// <summary>Suelo a tu alcance (con aire delante donde echarla).</summary>
    public static readonly BucketAim Ground = new("ground", 5);
    /// <summary>
    /// Huerta arada a tu alcance (la riega el balde lleno, `granja.md`
    /// §4.4).
    /// </summary>
    public static readonly BucketAim Crops = new("crops", 6);

    public static readonly DartList<BucketAim> Values = DartList<BucketAim>.Unmodifiable(new BucketAim[] { None, FarWater, FewWater, CellWater, NaturalWater, Ground, Crops });

    private BucketAim(string enumName, long enumIndex) : base(enumName, enumIndex) { }
}

/// <summary>
/// Las pistas del balde (`water.md` §12.4): con el balde en la mano, el
/// aviso dice qué hace el clic según lo que miras. Así se descubre solo.
/// </summary>
public static partial class BucketRules
{
    /// <summary>
    /// Más allá del alcance, hasta aquí se mira el agua para decir
    /// «Acércate al agua» (u, desde el viajero).
    /// </summary>
    public const double SightRange = 8.0;
    /// <summary>
    /// El cuadro que moja un balde volcado en la huerta (celdas por lado;
    /// la regadera moja 3 × 3 por carga).
    /// </summary>
    public const long CropSide = 5;

    /// <summary>
    /// El aviso para el balde [full] mirando [aim]: solo la acción que hace
    /// el clic ahora, con su tecla; null si el clic no hace nada (`ui.md`
    /// R11, `water.md` §12.4).
    ///
    /// El lleno siempre se vacía: en el agua natural que miras (aunque esté
    /// lejos, desde la orilla), en el suelo a tu alcance o a tus pies.
    /// </summary>
    public static string Hint(bool full, BucketAim aim)
    {
        if (!full)
        {
            return ((string)(aim switch
            {
                var c1_ when (c1_ == BucketAim.CellWater || c1_ == BucketAim.NaturalWater) => "Clic  Llenar el balde",
                _ => null,
            }));
        }
        return ((string)(aim switch
        {
            var c3_ when c3_ == BucketAim.Crops => "Clic  Regar la huerta con el balde",
            var c4_ when c4_ == BucketAim.NaturalWater => "Clic  Vaciar el balde en el agua",
            _ => "Clic  Vaciar el balde",
        }));
    }
}
