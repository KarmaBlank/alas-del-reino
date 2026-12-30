// Traducido de features/voxels/domain/voxel_material.dart.
#nullable disable
namespace Worldloom.Features.Voxels.Domain;


/// <summary>
/// Materiales de los voxels (`docs/specs/micro_voxels.md` §4).
///
/// Cada voxel guarda un byte con su material; el agua va aparte (cuánta
/// agua hay en una celda de aire).
/// </summary>
public static partial class VoxelMaterial
{
    public const long Air = 0;
    public const long Stone = 1;
    public const long Dirt = 2;
    public const long Grass = 3;
    public const long Sand = 4;
    public const long Wood = 5;
    public const long Leaves = 6;
    /// <summary>
    /// Briznas de pasto: un cubito suelto sobre el pasto. Se ve, pero no
    /// estorba (no es sólido para la física) y se cae si le quitan el piso.
    /// </summary>
    public const long TallGrass = 7;
    public const long Gravel = 8;
    public const long Flower = 9;
    public const long Count = 10;
    /// <summary>
    /// Color lineal (r, g, b) de cada material, pintado como la referencia
    /// del dueño: pasto lima, tierra cálida, piedra gris azulada.
    /// </summary>
    public static readonly DartList<DartList<double>> Palette = DartList<DartList<double>>.Unmodifiable(new DartList<double>[]
    {
        DartList<double>.Unmodifiable(new double[] { 0.0, 0.0, 0.0 }),
        DartList<double>.Unmodifiable(new double[] { 0.2, 0.22, 0.25 }),
        DartList<double>.Unmodifiable(new double[] { 0.22, 0.12, 0.06 }),
        DartList<double>.Unmodifiable(new double[] { 0.2, 0.45, 0.05 }),
        DartList<double>.Unmodifiable(new double[] { 0.62, 0.52, 0.3 }),
        DartList<double>.Unmodifiable(new double[] { 0.2, 0.11, 0.05 }),
        DartList<double>.Unmodifiable(new double[] { 0.1, 0.3, 0.04 }),
        DartList<double>.Unmodifiable(new double[] { 0.32, 0.6, 0.08 }),
        DartList<double>.Unmodifiable(new double[] { 0.3, 0.29, 0.27 }),
        DartList<double>.Unmodifiable(new double[] { 0.8, 0.75, 0.3 }),
    });

    /// <summary>Lo que se dibuja como cubo (todo menos el aire).</summary>
    public static bool Visible(long m)
    {
        return m != Air;
    }

    /// <summary>Lo que tapa el paso del agua, la arena y el viajero.</summary>
    public static bool Solid(long m)
    {
        return (m != Air) && (m != TallGrass) && (m != Flower);
    }

    /// <summary>
    /// Lo que cae si no tiene apoyo: arena y grava se deslizan en talud,
    /// la tierra cae derecho.
    /// </summary>
    public static bool Loose(long m)
    {
        return (m == Sand) || (m == Gravel);
    }

    public static bool Falls(long m)
    {
        return (m == Dirt) || (m == Grass);
    }
}
