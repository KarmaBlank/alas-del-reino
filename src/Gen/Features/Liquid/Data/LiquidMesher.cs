// Traducido de features/liquid/data/liquid_mesher.dart.
#nullable disable
namespace Worldloom.Features.Liquid.Data;


/// <summary>
/// La malla del agua de un trozo (`water.md` §12.6), relativa a [origin].
/// [feet]: los pies de las cascadas (donde salpica).
/// </summary>
public partial class LiquidMesh
{
    public readonly Vector3 Origin;
    public readonly float[] Positions;
    public readonly float[] Normals;
    public readonly float[] Colors;
    public readonly uint[] Indices;
    public readonly DartList<Vector3> Feet;

    public LiquidMesh(Vector3 origin, float[] positions, float[] normals, float[] colors, uint[] indices, DartList<Vector3> feet)
    {
        this.Origin = origin;
        this.Positions = positions;
        this.Normals = normals;
        this.Colors = colors;
        this.Indices = indices;
        this.Feet = feet;
    }

    public bool IsEmpty
    {
        get => Indices.IsEmpty;
    }
}

/// <summary>Tipo de cara en el alfa del color (lo lee `liquid.fmat`).</summary>
public static partial class LiquidFace
{
    public const double Top = 1.0;
    public const double Side = 0.5;
    public const double Fall = 0.0;
}
public static partial class LiquidMesherLib
{

    /// <summary>
    /// Arma la malla del agua del trozo [chunk]: tapa a la altura del nivel
    /// de cada celda (sin tapa si hay agua encima), costados donde la vecina
    /// tiene menos agua y no es sólida, y cortinas en las celdas que caen (la
    /// cascada). El color lleva la corriente en el mundo (rgb = v / tope ×
    /// ½ + ½) y el tipo de cara en el alfa.
    /// </summary>
    public static LiquidMesh BuildLiquidMesh(long chunk, LiquidSim sim, double radius)
    {
        DartList<double> pos = new DartList<double>();
        DartList<double> nor = new DartList<double>();
        DartList<double> col = new DartList<double>();
        DartList<long> idx = new DartList<long>();
        DartList<Vector3> feet = new DartList<Vector3>();
        const double h = 0.15;
        var cells = sim.CellsIn(chunk).ToList();
        if (cells.IsEmpty)
        {
            return new LiquidMesh(new Vector3(default(Vector3.CtorZero)), new float[0L], new float[0L], new float[0L], new uint[0L], feet);
        }
        long c0 = VoxelGrid.ColumnOf(D.L(cells.First));
        var origin = VoxelGrid.ColumnDirection(c0) * VoxelGrid.LayerBottom(radius, VoxelGrid.LayerOf(D.L(cells.First)));
        var a = new Vector3(default(Vector3.CtorZero));
        var b = new Vector3(default(Vector3.CtorZero));
        var c = new Vector3(default(Vector3.CtorZero));
        var d = new Vector3(default(Vector3.CtorZero));
        void quad(Vector3 n, Vector3 flow, double kind)
        {
            long @base = D.DivInt(pos.Length, 3);
            foreach (var p in DartList<Vector3>.Of(new Vector3[] { a, b, c, d }))
            {
                pos.AddAll(DartList<double>.Of(new double[] { p.X - origin.X, p.Y - origin.Y, p.Z - origin.Z }));
                nor.AddAll(DartList<double>.Of(new double[] { n.X, n.Y, n.Z }));
                col.AddAll(DartList<double>.Of(new double[] { 0.5 + 0.5 * flow.X, 0.5 + 0.5 * flow.Y, 0.5 + 0.5 * flow.Z, kind }));
            }
            idx.AddAll(DartList<long>.Of(new long[] { @base, @base + 1, @base + 2, @base, @base + 2, @base + 3 }));
        }
        double heightOf(long cell)
        {
            long? up = LiquidSim.Above(cell);
            if ((up is not null) && sim.StoredAt(up.Value) > 0)
            {
                return h;
            }
            if (sim.IsSource(cell))
            {
                return h;
            }
            long l = sim.LevelAt(cell);
            if (l == 0)
            {
                return 0.0;
            }
            return D.Clamp((double)(((double)l / LiquidSim.Full) * h), 0.012, h);
        }
        foreach (long cell in cells)
        {
            long column = VoxelGrid.ColumnOf(cell);
            long face = VoxelGrid.FaceOfColumn(column);
            long i = VoxelGrid.IOf(column);
            long j = VoxelGrid.JOf(column);
            long l = VoxelGrid.LayerOf(cell);
            double u0 = VoxelGrid.Edge(i);
            double u1 = VoxelGrid.Edge(i + 1);
            double v0 = VoxelGrid.Edge(j);
            double v1 = VoxelGrid.Edge(j + 1);
            var d00 = VoxelGrid.Direction(face, u0, v0);
            var d10 = VoxelGrid.Direction(face, u1, v0);
            var d11 = VoxelGrid.Direction(face, u1, v1);
            var d01 = VoxelGrid.Direction(face, u0, v1);
            var up = VoxelGrid.ColumnDirection(column);
            double bottom = VoxelGrid.LayerBottom(radius, l);
            bool fall = sim.Falling(cell);
            Vector3 flow = fall ? -up : sim.CurrentOf(cell, radius) / LiquidSim.MaxCurrent;
            double top = fall ? h : heightOf(cell);
            if (fall)
            {
                // El pie de la cascada: abajo hay agua quieta o suelo.
                long? below = LiquidSim.Below(cell);
                if ((below is not null) && feet.Length < 8)
                {
                    long? under = LiquidSim.Below(below.Value);
                    bool landing = sim.StoredAt(below.Value) > 0 && (!sim.Falling(below.Value)) && ((under is null) || (sim.StoredAt(under.Value) == 0));
                    if (landing || sim.Terrain.Solid(below.Value))
                    {
                        feet.Add(up * bottom);
                    }
                }
            }
            // Tapa.
            long? upCell = LiquidSim.Above(cell);
            bool covered = (upCell is not null) && sim.StoredAt(upCell.Value) > 0;
            if ((!covered) && (!fall))
            {
                double r = bottom + top;
                a.SetFrom(d00 * r);
                b.SetFrom(d10 * r);
                c.SetFrom(d11 * r);
                d.SetFrom(d01 * r);
                quad(up, flow, LiquidFace.Top);
            }
            // Costados: −i, +i, −j, +j.
            for (long k = 0; k < 4; k++)
            {
                long? n = LiquidSim.SideOf(cell, k);
                if ((n is null) || sim.Terrain.Solid(n.Value))
                {
                    continue;
                }
                double nh = sim.Falling(n.Value) ? 0.0 : heightOf(n.Value);
                if (nh >= top - 1e-4)
                {
                    continue;
                }
                var (p, q) = (((Vector3, Vector3))(k switch
                {
                    0 => (d00, d01),
                    1 => (d10, d11),
                    2 => (d00, d10),
                    _ => (d01, d11),
                }));
                double lo = bottom + nh;
                double hi = bottom + top;
                a.SetFrom(p * lo);
                b.SetFrom(q * lo);
                c.SetFrom(q * hi);
                d.SetFrom(p * hi);
                Vector3 @out = ((Vector3)(k switch
                {
                    0 => d00 - d10,
                    1 => d10 - d00,
                    2 => d00 - d01,
                    _ => d01 - d00,
                }));
                @out.Normalize();
                quad(@out, flow, fall ? LiquidFace.Fall : LiquidFace.Side);
            }
        }
        return new LiquidMesh(origin, DartTyped.Float32ListFromList(pos), DartTyped.Float32ListFromList(nor), DartTyped.Float32ListFromList(col), DartTyped.Uint32ListFromList(idx), feet);
    }
}
