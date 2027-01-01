// Traducido de features/digging/data/dig_base.dart.
#nullable disable
namespace Worldloom.Features.Digging.Data;


/// <summary>
/// Un vértice de la retícula del parche fino: radio del suelo, color,
/// bioma y si es agua (mar o lago).
/// </summary>
public partial class LatticeVertex
{
    public readonly double Radius;
    public readonly LinearColor Color;
    public readonly global::Worldloom.Features.Planet.Domain.Biome Biome;
    public readonly bool Wet;

    public LatticeVertex(double radius, LinearColor color, global::Worldloom.Features.Planet.Domain.Biome biome, bool wet)
    {
        this.Radius = radius;
        this.Color = color;
        this.Biome = biome;
        this.Wet = wet;
    }
}

/// <summary>
/// El suelo natural del picado (`picar.md` §2): la superficie del parche
/// fino, leída de la semilla vértice a vértice (con caché). Igual en el
/// hilo principal y en los isolates (mismo cálculo, mismos números).
/// </summary>
public partial class DigBase
{
    [System.ThreadStatic] public static DigBase _shared;
    public readonly TerrainSampler Sampler;
    public readonly DigLattice Lattice;
    public readonly DartMap<long, LatticeVertex> _cache = new DartMap<long, LatticeVertex>();

    public DigBase(TerrainSampler sampler)
    {
        this.Sampler = sampler;
        this.Lattice = new DigLattice(maxLevel: sampler.Config.MaxLevel, patchResolution: sampler.Config.PatchResolution);
    }

    public static DigBase Of(PlanetConfig config)
    {
        return new DigBase(new TerrainSampler(config));
    }

    /// <summary>
    /// El de [config] guardado en este isolate (el último): los hilos fijos
    /// del picado ([DigWorkers]) no lo rehacen en cada trabajo.
    /// </summary>
    public static DigBase Shared(PlanetConfig config)
    {
        var b = _shared;
        var c = (b is { } t1_ ? t1_.Sampler.Config : default(PlanetConfig));
        if ((b is not null) && (c.Seed == config.Seed) && (c.Radius == config.Radius) && (c.MaxElevation == config.MaxElevation) && (c.PatchResolution == config.PatchResolution) && (c.MaxLevel == config.MaxLevel) && ((c.Atlas is null) == (config.Atlas is null)) && (c.Terrain == config.Terrain) && ReferenceEquals(c.Massifs, config.Massifs))
        {
            return b;
        }
        return _shared = DigBase.Of(config);
    }

    public double PlanetRadius
    {
        get => Sampler.Config.Radius;
    }

    /// <summary>El vértice (a, b) de la cara [face].</summary>
    public LatticeVertex Vertex(long face, long a, long b)
    {
        long key = ((D.Shl(face, 34)) | (D.Shl(a, 17))) | b;
        var hit = _cache[key];
        if (hit is not null)
        {
            return hit;
        }
        if (_cache.Length > 20000)
        {
            _cache.Clear();
        }
        var d = VoxelGrid.Direction(face, Lattice.UOf(a), Lattice.UOf(b));
        var s = Sampler.Sample(d.X, d.Y, d.Z);
        double top = Sampler.Config.MaxElevation;
        // Como `buildTerrainPatch`: el radio sale de la elevación tal cual.
        double r = Sampler.Config.Radius + s.Elevation * top;
        double? lake = Sampler.LakeLevel(d.X, d.Y, d.Z);
        bool wet = s.Elevation * top <= 0.1 || ((lake is not null) && s.Elevation * top < lake.Value);
        return _cache[key] = new LatticeVertex(r, s.Color, s.Biome, wet);
    }

    /// <summary>
    /// El suelo natural en (u, v) de la cara [face]: radio, color, bioma (el
    /// del vértice más cercano) y agua.
    /// </summary>
    public (Biome Biome, LinearColor Color, double Radius, bool Wet) At(long face, double u, double v)
    {
        // La celda y la fracción de [DigLattice.locate] y los pesos de
        // [DigLattice.weights], sin sus registros: corre por vértice y por
        // columna (`rendimiento.md` §10.21).
        double x = (u + 1L) / Lattice.UvStep;
        double y = (v + 1L) / Lattice.UvStep;
        long a = _cell(x);
        long b = _cell(y);
        double s = x - a;
        double t = y - b;
        var v00 = Vertex(face, a, b);
        var v10 = Vertex(face, a + 1, b);
        var v01 = Vertex(face, a, b + 1);
        var v11 = Vertex(face, a + 1, b + 1);
        bool low = s + t <= 1L;
        double w00 = low ? 1L - s - t : 0.0;
        double w10 = low ? s : 1L - t;
        double w01 = low ? t : 1L - s;
        double w11 = low ? 0.0 : s + t - 1L;
        double r = DigLattice.Interp(v00.Radius, v10.Radius, v01.Radius, v11.Radius, s, t);
        var color = new LinearColor(v00.Color.R * w00 + v10.Color.R * w10 + v01.Color.R * w01 + v11.Color.R * w11, v00.Color.G * w00 + v10.Color.G * w10 + v01.Color.G * w01 + v11.Color.G * w11, v00.Color.B * w00 + v10.Color.B * w10 + v01.Color.B * w01 + v11.Color.B * w11);
        LatticeVertex near = (s < 0.5) ? ((t < 0.5) ? v00 : v01) : ((t < 0.5) ? v10 : v11);
        return (Biome: near.Biome, Color: color, Radius: r, Wet: v00.Wet || v10.Wet || v01.Wet || v11.Wet);
    }

    public long _cell(double x)
    {
        return System.Math.Min(Lattice.Steps - 1, System.Math.Max(0L, D.Floor(x)));
    }

    /// <summary>Solo el radio del suelo natural en (u, v).</summary>
    public double RadiusAt(long face, double u, double v)
    {
        double x = (u + 1L) / Lattice.UvStep;
        double y = (v + 1L) / Lattice.UvStep;
        long a = _cell(x);
        long b = _cell(y);
        double s = x - a;
        double t = y - b;
        return DigLattice.Interp(Vertex(face, a, b).Radius, Vertex(face, a + 1, b).Radius, Vertex(face, a, b + 1).Radius, Vertex(face, a + 1, b + 1).Radius, s, t);
    }

    /// <summary>El material natural a [depth] capas bajo la superficie en (u, v).</summary>
    public DigMaterial NaturalAt(long face, double u, double v, long depth)
    {
        (Biome Biome, LinearColor Color, double Radius, bool Wet) g = At(face, u, v);
        return DigRules.Layer(g.Biome, g.Color, depth);
    }
}
