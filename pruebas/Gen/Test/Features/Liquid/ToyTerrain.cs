// Traducido de test/features/liquid/toy_terrain.dart.
#nullable disable
namespace Worldloom.Test.Features.Liquid;


/// <summary>
/// Un terreno de juguete: suelo plano con la capa de arriba en [top],
/// celdas picadas y puestas, y columnas con agua natural.
/// </summary>
public partial class ToyTerrain : LiquidTerrain
{
    public long Top = 0;
    public bool Stone = false;
    public readonly DartSet<long> Dug = new DartSet<long>();
    public readonly DartSet<long> Placed = new DartSet<long>();
    /// <summary>Columna → (capa de arriba del fondo, última capa bajo el agua).</summary>
    public readonly DartMap<long, (long, long)> Wet = new DartMap<long, (long, long)>();

    public virtual long TopOf(long col)
    {
        return (Wet.Get(col) is { } t1_ ? t1_.Item1 : default(long?)) ?? Top;
    }

    public long SourceBottom(long column)
    {
        return -100000;
    }

    public bool Ready(long cell)
    {
        return true;
    }

    public bool Solid(long cell)
    {
        if (Placed.Contains(cell))
        {
            return true;
        }
        if (Dug.Contains(cell))
        {
            return false;
        }
        return VoxelGrid.LayerOf(cell) <= TopOf(VoxelGrid.ColumnOf(cell));
    }

    public long? SourceTop(long column)
    {
        return (Wet.Get(column) is { } t2_ ? t2_.Item2 : default(long?));
    }

    public bool Soaks(long cell)
    {
        return (!Stone) && (!Dug.Contains(cell)) && (!Placed.Contains(cell)) && (VoxelGrid.LayerOf(cell) == TopOf(VoxelGrid.ColumnOf(cell)));
    }
}
public static partial class ToyTerrainLib
{

    public static long Col(long i, long j)
    {
        return VoxelGrid.ColumnKey(0L, 5000 + i, 5000 + j);
    }

    public static long CellOf(long i, long j, long l)
    {
        return VoxelGrid.CellKey(ToyTerrainLib.Col(i, j), l);
    }
}
