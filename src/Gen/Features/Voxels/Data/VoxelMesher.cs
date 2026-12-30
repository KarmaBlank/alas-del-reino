// Traducido de features/voxels/data/voxel_mesher.dart.
#nullable disable
namespace Worldloom.Features.Voxels.Data;


/// <summary>Una malla como arreglos planos (se arma en un isolate).</summary>
public partial class VoxelMesh
{
    public readonly float[] Positions;
    public readonly float[] Normals;
    /// <summary>x: material (para el shader); y: sin uso.</summary>
    public readonly float[] Uvs;
    public readonly float[] Colors;
    public readonly uint[] Indices;

    public VoxelMesh(float[] positions, float[] normals, float[] uvs, float[] colors, uint[] indices)
    {
        this.Positions = positions;
        this.Normals = normals;
        this.Uvs = uvs;
        this.Colors = colors;
        this.Indices = indices;
    }

    public long QuadCount
    {
        get => D.DivInt(Indices.Length, 6);
    }
}

public partial class VoxelMesherArrays
{
    public readonly DartList<double> Pos = new DartList<double>();
    public readonly DartList<double> Nor = new DartList<double>();
    public readonly DartList<double> Uv = new DartList<double>();
    public readonly DartList<double> Col = new DartList<double>();
    public readonly DartList<long> Idx = new DartList<long>();

    public void Quad(DartList<double> a, DartList<double> b, DartList<double> c, DartList<double> d, DartList<double> n, DartList<double> rgb, double materialId, double alpha)
    {
        // Que el frente mire hacia la normal (antihorario visto desde afuera).
        var e1 = DartList<double>.Of(new double[] { b[0] - a[0], b[1] - a[1], b[2] - a[2] });
        var e2 = DartList<double>.Of(new double[] { c[0] - a[0], c[1] - a[1], c[2] - a[2] });
        var cross = DartList<double>.Of(new double[]
        {
            e1[1] * e2[2] - e1[2] * e2[1],
            e1[2] * e2[0] - e1[0] * e2[2],
            e1[0] * e2[1] - e1[1] * e2[0],
        });
        bool flip = cross[0] * n[0] + cross[1] * n[1] + cross[2] * n[2] < 0L;
        long v0 = D.DivInt(Pos.Length, 3);
        foreach (var p in DartList<DartList<double>>.Of(new DartList<double>[] { a, b, c, d }))
        {
            Pos.AddAll(p);
            Nor.AddAll(n);
            var o1_ = Uv;
            o1_.Add(materialId);
            o1_.Add(0.0);
            var o2_ = Col;
            o2_.AddAll(rgb);
            o2_.Add(alpha);
        }
        if (flip)
        {
            Idx.AddAll(DartList<long>.Of(new long[] { v0, v0 + 2, v0 + 1, v0, v0 + 3, v0 + 2 }));
        }
        else
        {
            Idx.AddAll(DartList<long>.Of(new long[] { v0, v0 + 1, v0 + 2, v0, v0 + 2, v0 + 3 }));
        }
    }

    public VoxelMesh Build()
    {
        return Idx.IsEmpty ? (VoxelMesh)(null) : (VoxelMesh)(new VoxelMesh(positions: DartTyped.Float32ListFromList(Pos), normals: DartTyped.Float32ListFromList(Nor), uvs: DartTyped.Float32ListFromList(Uv), colors: DartTyped.Float32ListFromList(Col), indices: DartTyped.Uint32ListFromList(Idx)));
    }
}
public static partial class VoxelMesherLib
{
    public const long _p = 34;

    public static long _at(long x, long y, long z)
    {
        return ((x + 1) * VoxelMesherLib._p + (y + 1)) * VoxelMesherLib._p + (z + 1);
    }

    /// <summary>
    /// Malla de un trozo a partir de su copia con borde (34³, ver
    /// [VoxelWorld.padded]). [origin]: esquina del trozo en voxels.
    ///
    /// Sólidos: mallado *greedy* (une caras vecinas del mismo material en un
    /// solo rectángulo); cada cubito se distingue después en el shader.
    /// Agua: superficie a la altura de su llenado.
    /// </summary>
    public static (VoxelMesh Solid, VoxelMesh Water) MeshChunk(byte[] materials, byte[] water, (long, long, long) origin)
    {
        var solid = new VoxelMesherArrays();
        int[] mask = new int[VoxelWorldLib.ChunkSize * VoxelWorldLib.ChunkSize];
        const double s = 0.0125;
        long ox = origin.Item1;
        long oy = origin.Item2;
        long oz = origin.Item3;
        for (long dLoop = 0; dLoop < 3; dLoop++)
        {
            long d = dLoop;
            long u = D.Mod((d + 1), 3);
            long v = D.Mod((d + 2), 3);
            foreach (long dir in DartList<long>.Unmodifiable(new long[] { 1L, -1L }))
            {
                var n = DartList<double>.Of(new double[] { 0.0, 0.0, 0.0 });
                n[d] = (double)dir;
                var q = DartList<long>.Of(new long[] { 0L, 0L, 0L });
                q[d] = dir;
                var p = DartList<long>.Of(new long[] { 0L, 0L, 0L });
                for (long i = 0; i < VoxelWorldLib.ChunkSize; i++)
                {
                    p[d] = i;
                    long k = 0;
                    for (long b = 0; b < VoxelWorldLib.ChunkSize; b++)
                    {
                        p[v] = b;
                        for (long a = 0; a < VoxelWorldLib.ChunkSize; a++, k++)
                        {
                            p[u] = a;
                            long m = (long)materials[VoxelMesherLib._at(p[0], p[1], p[2])];
                            long o = (long)materials[VoxelMesherLib._at(p[0] + q[0], p[1] + q[1], p[2] + q[2])];
                            mask[k] = (int)(((m != 0) && (o == 0)) ? m : 0L);
                        }
                    }
                    // Rectángulos.
                    k = 0L;
                    for (long b = 0; b < VoxelWorldLib.ChunkSize; b++)
                    {
                        for (long a = 0; a < VoxelWorldLib.ChunkSize; )
                        {
                            long m = (long)mask[k];
                            if (m == 0)
                            {
                                a++;
                                k++;
                                continue;
                            }
                            long w = 1;
                            while (a + w < VoxelWorldLib.ChunkSize && ((long)mask[k + w] == m))
                            {
                                w++;
                            }
                            long h = 1;
                            while (b + h < VoxelWorldLib.ChunkSize)
                            {
                                for (long t = 0; t < w; t++)
                                {
                                    if ((long)mask[k + t + h * VoxelWorldLib.ChunkSize] != m)
                                    {
                                        goto growBreak;
                                    }
                                }
                                h++;
                                growContinue: ;
                            }
                            growBreak: ;
                            for (long hh = 0; hh < h; hh++)
                            {
                                for (long t = 0; t < w; t++)
                                {
                                    mask[k + t + hh * VoxelWorldLib.ChunkSize] = (int)(0L);
                                }
                            }
                            long plane = i + ((dir > 0) ? 1L : 0L);
                            DartList<double> corner(long ca, long cb)
                            {
                                var c = DartList<double>.Of(new double[] { 0.0, 0.0, 0.0 });
                                c[d] = (double)plane;
                                c[u] = (double)ca;
                                c[v] = (double)cb;
                                return DartList<double>.Of(new double[] { (ox + c[0]) * s, (oy + c[1]) * s, (oz + c[2]) * s });
                            }
                            solid.Quad(corner(a, b), corner(a + w, b), corner(a + w, b + h), corner(a, b + h), n, VoxelMaterial.Palette[m], (double)m, 1.0);
                            a += w;
                            k += w;
                        }
                    }
                }
            }
        }
        return (Solid: solid.Build(), Water: VoxelMesherLib._water(materials, water, origin));
    }

    public static VoxelMesh _water(byte[] materials, byte[] water, (long, long, long) origin)
    {
        var @out = new VoxelMesherArrays();
        const double s = 0.0125;
        long ox = origin.Item1;
        long oy = origin.Item2;
        long oz = origin.Item3;
        var rgb = DartList<double>.Unmodifiable(new double[] { 0.1, 0.32, 0.38 });
        var up = DartList<double>.Unmodifiable(new double[] { 0.0, 1.0, 0.0 });
        bool solidAt(long x, long y, long z)
        {
            return VoxelMaterial.Solid((long)materials[VoxelMesherLib._at(x, y, z)]);
        }
        // Arriba: superficie libre (sin agua encima). Llenas e iguales se unen.
        int[] mask = new int[VoxelWorldLib.ChunkSize * VoxelWorldLib.ChunkSize];
        for (long y = 0; y < VoxelWorldLib.ChunkSize; y++)
        {
            bool any = false;
            for (long x = 0; x < VoxelWorldLib.ChunkSize; x++)
            {
                for (long z = 0; z < VoxelWorldLib.ChunkSize; z++)
                {
                    long w = (long)water[VoxelMesherLib._at(x, y, z)];
                    long k = x * VoxelWorldLib.ChunkSize + z;
                    if (w > 0 && (!solidAt(x, y, z)) && ((long)water[VoxelMesherLib._at(x, y + 1, z)] == 0) && (!solidAt(x, y + 1, z)))
                    {
                        mask[k] = (int)(w);
                        any = true;
                    }
                    else
                    {
                        mask[k] = (int)(0L);
                    }
                }
            }
            if (!any)
            {
                continue;
            }
            for (long x = 0; x < VoxelWorldLib.ChunkSize; x++)
            {
                for (long z = 0; z < VoxelWorldLib.ChunkSize; )
                {
                    long k = x * VoxelWorldLib.ChunkSize + z;
                    long w = (long)mask[k];
                    if (w == 0)
                    {
                        z++;
                        continue;
                    }
                    long len = 1;
                    while (z + len < VoxelWorldLib.ChunkSize && ((long)mask[k + len] == w))
                    {
                        len++;
                    }
                    long wide = 1;
                    while (x + wide < VoxelWorldLib.ChunkSize)
                    {
                        for (long t = 0; t < len; t++)
                        {
                            if ((long)mask[k + t + wide * VoxelWorldLib.ChunkSize] != w)
                            {
                                goto growBreak;
                            }
                        }
                        wide++;
                        growContinue: ;
                    }
                    growBreak: ;
                    for (long a = 0; a < wide; a++)
                    {
                        for (long t = 0; t < len; t++)
                        {
                            mask[k + t + a * VoxelWorldLib.ChunkSize] = (int)(0L);
                        }
                    }
                    double h = (oy + y + ((double)w / 255)) * s;
                    double x0 = (ox + x) * s;
                    double x1 = (ox + x + wide) * s;
                    double z0 = (oz + z) * s;
                    double z1 = (oz + z + len) * s;
                    @out.Quad(DartList<double>.Of(new double[] { x0, h, z0 }), DartList<double>.Of(new double[] { x1, h, z0 }), DartList<double>.Of(new double[] { x1, h, z1 }), DartList<double>.Of(new double[] { x0, h, z1 }), up, rgb, 0.0, (double)w / 255);
                    z += len;
                }
            }
        }
        // Lados: donde el agua es más alta que la celda vecina (cae o corre).
        var sides = DartList<(long, long)>.Unmodifiable(new (long, long)[] { (1L, 0L), (-1L, 0L), (0L, 1L), (0L, -1L) });
        for (long x = 0; x < VoxelWorldLib.ChunkSize; x++)
        {
            for (long y = 0; y < VoxelWorldLib.ChunkSize; y++)
            {
                for (long z = 0; z < VoxelWorldLib.ChunkSize; z++)
                {
                    long w = (long)water[VoxelMesherLib._at(x, y, z)];
                    if ((w == 0) || solidAt(x, y, z))
                    {
                        continue;
                    }
                    bool full = (long)water[VoxelMesherLib._at(x, y + 1, z)] > 0;
                    double top = full ? 1.0 : (double)w / 255;
                    foreach (var it3_ in sides)
                    {
                        long dx = it3_.Item1;
                        long dz = it3_.Item2;
                        if (solidAt(x + dx, y, z + dz))
                        {
                            continue;
                        }
                        long nw = (long)water[VoxelMesherLib._at(x + dx, y, z + dz)];
                        bool nFull = nw > 0 && (long)water[VoxelMesherLib._at(x + dx, y + 1, z + dz)] > 0;
                        double bottom = nFull ? 1.0 : (double)nw / 255;
                        if (bottom >= top - 0.02)
                        {
                            continue;
                        }
                        long? px = (dx > 0) ? (long?)(x + 1) : (long?)(((dx < 0) ? (long?)(x) : (long?)(null)));
                        long? pz = (dz > 0) ? (long?)(z + 1) : (long?)(((dz < 0) ? (long?)(z) : (long?)(null)));
                        double y0 = (oy + y + bottom) * s;
                        double y1 = (oy + y + top) * s;
                        var n = DartList<double>.Of(new double[] { (double)dx, 0.0, (double)dz });
                        if (px is not null)
                        {
                            double fx = (ox + px.Value) * s;
                            @out.Quad(DartList<double>.Of(new double[] { fx, y0, (oz + z) * s }), DartList<double>.Of(new double[] { fx, y0, (oz + z + 1) * s }), DartList<double>.Of(new double[] { fx, y1, (oz + z + 1) * s }), DartList<double>.Of(new double[] { fx, y1, (oz + z) * s }), n, rgb, 0.0, top);
                        }
                        else
                        {
                            double fz = (oz + pz.Value) * s;
                            @out.Quad(DartList<double>.Of(new double[] { (ox + x) * s, y0, fz }), DartList<double>.Of(new double[] { (ox + x + 1) * s, y0, fz }), DartList<double>.Of(new double[] { (ox + x + 1) * s, y1, fz }), DartList<double>.Of(new double[] { (ox + x) * s, y1, fz }), n, rgb, 0.0, top);
                        }
                    }
                }
            }
        }
        return @out.Build();
    }
}
