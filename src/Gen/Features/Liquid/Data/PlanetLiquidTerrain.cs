// Traducido de features/liquid/data/planet_liquid_terrain.dart.
#nullable disable
namespace Worldloom.Features.Liquid.Data;


/// <summary>
/// El terreno que ve el agua de celdas (`water.md` §12.1): lo natural de
/// la semilla (capa de arriba, agua natural, si el suelo absorbe) más los
/// cubitos cambiados del picado ([edit]). Lo natural de cada columna se
/// calcula una vez y se guarda; las columnas nuevas, de a
/// [newPerFrame] por cuadro (`water.md` §12.8).
/// </summary>
public partial class PlanetLiquidTerrain : LiquidTerrain
{
    /// <summary>Columnas nuevas por cuadro como mucho.</summary>
    public const long NewPerFrame = 24;
    /// <summary>Columnas guardadas como mucho (pasado esto se olvidan todas).</summary>
    public const long MaxColumns = 100000;
    /// <summary>
    /// Cuánto por debajo del lecho sigue contando como agua (capas, 1,5 u):
    /// un canal cavado en la orilla más hondo que el lecho de al lado se
    /// llena igual.
    /// </summary>
    public const long BedMargin = 10;
    public readonly TerrainSampler Sampler;
    /// <summary>El material cambiado de un cubito (null: el natural).</summary>
    public readonly System.Func<long, DigMaterial> Edit;
    // Columna → capa de arriba + 4096 (13 bits) | última capa bajo el agua
    // natural + 4096 (13 bits, << 13) | 1 << 26 con agua | 1 << 27 absorbe.
    public readonly DartMap<long, long> _info = new DartMap<long, long>();
    public long _left = NewPerFrame;

    public PlanetLiquidTerrain(TerrainSampler sampler, System.Func<long, DigMaterial> edit)
    {
        this.Sampler = sampler;
        this.Edit = edit;
    }

    /// <summary>Al empezar cada cuadro: vuelve a dar presupuesto.</summary>
    public void BeginFrame()
    {
        _left = NewPerFrame;
    }

    public double Radius
    {
        get => Sampler.Config.Radius;
    }

    public long _column(long col)
    {
        long? hit = _info.Get(col);
        if (hit is not null)
        {
            return hit.Value;
        }
        if (_info.Length >= MaxColumns)
        {
            _info.Clear();
        }
        var d = VoxelGrid.ColumnDirection(col);
        var s = Sampler.Sample(d.X, d.Y, d.Z);
        double r = Radius;
        double top = Sampler.Config.MaxElevation;
        double ground = r + System.Math.Max(s.Elevation, 0.0) * top;
        long natural = VoxelGrid.NaturalTop(r, ground);
        double? lake = Sampler.LakeLevel(d.X, d.Y, d.Z);
        double? surface = default;
        if (s.Elevation * top <= 0.1)
        {
            surface = r;
        }
        else if ((lake is not null) && s.Elevation * top < lake.Value)
        {
            surface = r + lake.Value;
        }
        long source = (surface is null) ? 0L : D.Clamp(D.Floor((((surface.Value - r) / VoxelGrid.Layer) - 0.5)), -4095L, 4095L);
        bool soaks = DigRules.Natural(s.Biome, 0L) != DigMaterial.Stone;
        long packed = (((D.Clamp(natural, -4095L, 4095L) + 4096) | (D.Shl((source + 4096), 13))) | ((surface is not null) ? D.Shl(1L, 26) : 0L)) | (soaks ? D.Shl(1L, 27) : 0L);
        return _info[col] = packed;
    }

    public static long _top(long p)
    {
        return (p & 0x1fff) - 4096;
    }

    public static long _source(long p)
    {
        return ((D.Shr(p, 13)) & 0x1fff) - 4096;
    }

    /// <summary>La capa natural de arriba de la columna [col].</summary>
    public long NaturalTop(long col)
    {
        return _top(_column(col));
    }

    public bool _known(long col)
    {
        if (_info.ContainsKey(col))
        {
            return true;
        }
        if (_left <= 0)
        {
            return false;
        }
        _left--;
        _column(col);
        return true;
    }

    public bool Ready(long cell)
    {
        if (!_known(VoxelGrid.ColumnOf(cell)))
        {
            return false;
        }
        for (long k = 0; k < 4; k++)
        {
            long? s = LiquidSim.SideOf(cell, k);
            if ((s is not null) && (!_known(VoxelGrid.ColumnOf(s.Value))))
            {
                return false;
            }
        }
        return true;
    }

    public bool Solid(long cell)
    {
        var e = Edit(cell);
        if (e is not null)
        {
            return e != DigMaterial.Air;
        }
        return VoxelGrid.LayerOf(cell) <= _top(_column(VoxelGrid.ColumnOf(cell)));
    }

    public long? SourceTop(long column)
    {
        long p = _column(column);
        return (((D.Shr(p, 26)) & 1) == 1) ? (long?)(_source(p)) : (long?)(null);
    }

    public long SourceBottom(long column)
    {
        return NaturalTop(column) - BedMargin;
    }

    public bool Soaks(long cell)
    {
        if (Edit(cell) is not null)
        {
            return false;
        }
        long p = _column(VoxelGrid.ColumnOf(cell));
        if ((((D.Shr(p, 27)) & 1) == 0) || (((D.Shr(p, 26)) & 1) == 1))
        {
            return false;
        }
        return VoxelGrid.LayerOf(cell) == _top(p);
    }

    public void Clear()
    {
        _info.Clear();
    }
}
