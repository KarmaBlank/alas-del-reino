// Traducido de features/building/data/plan_meshes.dart.
#nullable disable
namespace Worldloom.Features.Building.Data;
using Pieces = global::Worldloom.Features.Building.Domain.Pieces;


/// <summary>
/// Una malla unida para un plano entero o un andamio (`construccion.md`
/// §9.2, §13): las mallas de sus piezas, cada una con su matriz, en una
/// sola (un nodo, un dibujo). Sin motor gráfico.
/// </summary>
public static partial class PlanMeshes
{
    [System.ThreadStatic] static DartMap<string, MeshArraysOfMeshArrays> _piecesOwn; [System.ThreadStatic] static bool _piecesHas;
    public static DartMap<string, MeshArraysOfMeshArrays> _pieces
    {
        get { if (!_piecesHas) { _piecesOwn = new DartMap<string, MeshArraysOfMeshArrays>(); _piecesHas = true; } return _piecesOwn; }
        set { _piecesOwn = value; _piecesHas = true; }
    }

    /// <summary>Une las piezas (tipo, matriz al mundo).</summary>
    public static MeshArraysOfMeshArrays Merge(IEnumerable<(string, Matrix4)> parts)
    {
        var list = D.Build(new DartList<(MeshArraysOfMeshArrays, Matrix4)>(), l1_ =>
        {
            foreach (var it2_ in parts)
            {
                var type = it2_.Item1;
                var m = it2_.Item2;
                l1_.Add((_pieces.PutIfAbsent(type, () => PieceMeshes.Build(type)), m));
            }
        });
        long verts = 0;
        long idx = 0;
        foreach (var it3_ in list)
        {
            var a = it3_.Item1;
            verts += a.VertexCount;
            idx += a.Indices.Length;
        }
        float[] pos = new float[verts * 3];
        float[] nor = new float[verts * 3];
        float[] col = new float[verts * 4];
        float[] uv = new float[verts * 2];
        uint[] ind = new uint[idx];
        long v0 = 0;
        long i0 = 0;
        var p = new Vector3(default(Vector3.CtorZero));
        var n = new Vector3(default(Vector3.CtorZero));
        foreach (var it4_ in list)
        {
            var a = it4_.Item1;
            var m = it4_.Item2;
            for (long k = 0; k < a.VertexCount; k++)
            {
                p.SetValues((double)a.Positions[k * 3], (double)a.Positions[k * 3 + 1], (double)a.Positions[k * 3 + 2]);
                m.Transform3(p);
                n.SetValues((double)a.Normals[k * 3], (double)a.Normals[k * 3 + 1], (double)a.Normals[k * 3 + 2]);
                m.Rotate3(n);
                n.Normalize();
                long o = (v0 + k) * 3;
                pos[o] = (float)(p.X);
                pos[o + 1] = (float)(p.Y);
                pos[o + 2] = (float)(p.Z);
                nor[o] = (float)(n.X);
                nor[o + 1] = (float)(n.Y);
                nor[o + 2] = (float)(n.Z);
            }
            col.SetRange(v0 * 4, (v0 + a.VertexCount) * 4, a.Colors);
            if (a.Uvs.Length == (a.VertexCount * 2))
            {
                uv.SetRange(v0 * 2, (v0 + a.VertexCount) * 2, a.Uvs);
            }
            for (long k = 0; k < a.Indices.Length; k++)
            {
                ind[i0 + k] = (uint)((long)a.Indices[k] + v0);
            }
            v0 += a.VertexCount;
            i0 += a.Indices.Length;
        }
        return new MeshArraysOfMeshArrays(pos, nor, col, uv, ind);
    }

    /// <summary>La matriz del marco de una base: del marco (x, h, z) al mundo.</summary>
    public static Matrix4 FrameMatrix(BaseFrame f)
    {
        return Matrix4.Columns(Vector4.Create(f.East.X, f.East.Y, f.East.Z, 0.0), Vector4.Create(f.Up.X, f.Up.Y, f.Up.Z, 0.0), Vector4.Create(f.North.X, f.North.Y, f.North.Z, 0.0), Vector4.Create(f.Center.X, f.Center.Y, f.Center.Z, 1.0));
    }

    /// <summary>
    /// La matriz de [p] dentro del marco (sin inclinación): la misma que
    /// `PieceRecords.matrix` sin el marco.
    /// </summary>
    public static Matrix4 LocalMatrix((double H, string Type, double X, double Yaw, double Z) p)
    {
        double cs = System.Math.Cos(p.Yaw);
        double sn = System.Math.Sin(p.Yaw);
        return Matrix4.Columns(Vector4.Create(cs, 0.0, sn, 0.0), Vector4.Create(0.0, 1.0, 0.0, 0.0), Vector4.Create(-sn, 0.0, cs, 0.0), Vector4.Create(p.X, p.H, p.Z, 1.0));
    }

    /// <summary>
    /// El cuerpo del fantasma de un plano (§13): sus piezas sin caminos, en
    /// el marco del plano (esquina en 0, piso en 0), opaco. Se une una vez
    /// por plano y giro y se mueve con la matriz del nodo.
    /// </summary>
    public static MeshArraysOfMeshArrays PlanBody(Blueprint bp, long quarter)
    {
        return Opaque(Merge(D.Build(new DartList<(string, Matrix4)>(), l5_ =>
        {
            foreach ((double H, string Type, double X, double Yaw, double Z) p in bp.Placed(0.0, 0.0, 0.0, quarter))
            {
                if (!Pieces.Of(p.Type).IsPath)
                {
                    l5_.Add((p.Type, LocalMatrix(p)));
                }
            }
        })));
    }

    /// <summary>[m] llevada por [t] (posiciones y normales).</summary>
    public static MeshArraysOfMeshArrays Moved(MeshArraysOfMeshArrays m, Matrix4 t)
    {
        float[] pos = DartTyped.Float32ListFromList(m.Positions);
        float[] nor = DartTyped.Float32ListFromList(m.Normals);
        var v = new Vector3(default(Vector3.CtorZero));
        for (long k = 0; k < m.VertexCount; k++)
        {
            v.SetValues((double)pos[k * 3], (double)pos[k * 3 + 1], (double)pos[k * 3 + 2]);
            t.Transform3(v);
            pos.SetAll(k * 3, DartList<double>.Of(new double[] { v.X, v.Y, v.Z }));
            v.SetValues((double)nor[k * 3], (double)nor[k * 3 + 1], (double)nor[k * 3 + 2]);
            t.Rotate3(v);
            v.Normalize();
            nor.SetAll(k * 3, DartList<double>.Of(new double[] { v.X, v.Y, v.Z }));
        }
        return new MeshArraysOfMeshArrays(pos, nor, m.Colors, m.Uvs, m.Indices);
    }

    /// <summary>Varias mallas en una (ya en su lugar).</summary>
    public static MeshArraysOfMeshArrays Join(DartList<MeshArraysOfMeshArrays> ms)
    {
        long verts = 0;
        long idx = 0;
        foreach (var a in ms)
        {
            verts += a.VertexCount;
            idx += a.Indices.Length;
        }
        float[] pos = new float[verts * 3];
        float[] nor = new float[verts * 3];
        float[] col = new float[verts * 4];
        float[] uv = new float[verts * 2];
        uint[] ind = new uint[idx];
        long v0 = 0;
        long i0 = 0;
        foreach (var a in ms)
        {
            pos.SetAll(v0 * 3, a.Positions);
            nor.SetAll(v0 * 3, a.Normals);
            col.SetAll(v0 * 4, a.Colors);
            if (a.Uvs.Length == (a.VertexCount * 2))
            {
                uv.SetAll(v0 * 2, a.Uvs);
            }
            for (long k = 0; k < a.Indices.Length; k++)
            {
                ind[i0 + k] = (uint)((long)a.Indices[k] + v0);
            }
            v0 += a.VertexCount;
            i0 += a.Indices.Length;
        }
        return new MeshArraysOfMeshArrays(pos, nor, col, uv, ind);
    }

    /// <summary>
    /// El contorno del piso de un plano de [w] × [d] celdas con esquina en
    /// (ox, oz) y una flecha afuera de cada puerta que apunta hacia ella
    /// (§9.2), pegados al suelo ([groundAt]) en el marco de la base. Cinta
    /// plana con una aleta parada, por las dos caras.
    /// </summary>
    public static MeshArraysOfMeshArrays Outline(long w, long d, double ox, double oz, DartList<(double Cx, double Cz, double Nx, double Nz, double X, double Z)> doors, System.Func<double, double, double> groundAt, double width = 0.08, double fin = 0.06, double lift = 0.03)
    {
        const double c = 0.7;
        DartList<double> pos = new DartList<double>();
        DartList<long> ind = new DartList<long>();
        void quad(Vector3 a, Vector3 b, Vector3 cc, Vector3 dd)
        {
            long v = D.DivInt(pos.Length, 3);
            foreach (var p in DartList<Vector3>.Of(new Vector3[] { a, b, cc, dd }))
            {
                pos.AddAll(DartList<double>.Of(new double[] { p.X, p.Y, p.Z }));
            }
            ind.AddAll(DartList<long>.Of(new long[] { v, v + 1, v + 2, v, v + 2, v + 3 }));
            ind.AddAll(DartList<long>.Of(new long[] { v, v + 2, v + 1, v, v + 3, v + 2 }));
        }
        void tri(Vector3 a, Vector3 b, Vector3 cc)
        {
            long v = D.DivInt(pos.Length, 3);
            foreach (var p in DartList<Vector3>.Of(new Vector3[] { a, b, cc }))
            {
                pos.AddAll(DartList<double>.Of(new double[] { p.X, p.Y, p.Z }));
            }
            ind.AddAll(DartList<long>.Of(new long[] { v, v + 1, v + 2, v, v + 2, v + 1 }));
        }
        double y(double x, double z)
        {
            return groundAt(x, z) + lift;
        }
        // El borde, de a media celda: cinta plana y aleta.
        var corners = DartList<(double, double)>.Of(new (double, double)[]
        {
            (ox, oz),
            (ox + w * c, oz),
            (ox + w * c, oz + d * c),
            (ox, oz + d * c),
        });
        for (long k = 0; k < 4; k++)
        {
            var (x0, z0) = corners[k];
            var (x1, z1) = corners[D.Mod((k + 1), 4)];
            double len = System.Math.Sqrt((x1 - x0) * (x1 - x0) + (z1 - z0) * (z1 - z0));
            long n = System.Math.Max(1L, D.Round((len / (c / 2L))));
            double px = (((-(z1 - z0)) / len) * width) / 2L;
            double pz = (((x1 - x0) / len) * width) / 2L;
            for (long s = 0; s < n; s++)
            {
                double ax = x0 + (((x1 - x0) * s) / n);
                double az = z0 + (((z1 - z0) * s) / n);
                double bx = x0 + (((x1 - x0) * (s + 1)) / n);
                double bz = z0 + (((z1 - z0) * (s + 1)) / n);
                double ya = y(ax, az);
                double yb = y(bx, bz);
                quad(Vector3.Create(ax - px, ya, az - pz), Vector3.Create(bx - px, yb, bz - pz), Vector3.Create(bx + px, yb, bz + pz), Vector3.Create(ax + px, ya, az + pz));
                quad(Vector3.Create(ax, ya, az), Vector3.Create(bx, yb, bz), Vector3.Create(bx, yb + fin, bz), Vector3.Create(ax, ya + fin, az));
            }
        }
        // La flecha: de 1,6 u afuera hasta 0,8 u de la puerta.
        foreach ((double Cx, double Cz, double Nx, double Nz, double X, double Z) e in doors)
        {
            double ux = -e.Nx;
            double uz = -e.Nz;
            // hacia la puerta
            double sx = -uz;
            double sz = ux;
            // a un lado
            (double, double) tail = (e.X + e.Nx * 1.6, e.Z + e.Nz * 1.6);
            (double, double) neck = (e.X + e.Nx * 1.1, e.Z + e.Nz * 1.1);
            (double, double) tip = (e.X + e.Nx * 0.8, e.Z + e.Nz * 0.8);
            double h = DartList<(double, double)>.Of(new (double, double)[] { tail, neck, tip }).Map(((double, double) p) => y(p.Item1, p.Item2)).Reduce(System.Math.Max);
            Vector3 at((double, double) p, double side)
            {
                return Vector3.Create(p.Item1 + sx * side, h, p.Item2 + sz * side);
            }
            quad(at(tail, -0.06), at(neck, -0.06), at(neck, 0.06), at(tail, 0.06));
            tri(at(neck, -0.18), at(tip, 0.0), at(neck, 0.18));
        }
        long vc = D.DivInt(pos.Length, 3);
        float[] nor = new float[vc * 3];
        for (long k = 0; k < vc; k++)
        {
            nor[k * 3 + 1] = (float)(1.0);
        }
        return new MeshArraysOfMeshArrays(DartTyped.Float32ListFromList(pos), nor, D.Also(new float[vc * 4], o6_ => { o6_.FillRange(0L, vc * 4, 1.0); }), new float[vc * 2], DartTyped.Uint32ListFromList(ind));
    }

    /// <summary>
    /// La misma malla con el alfa de cada vértice en 1: el alfa del color
    /// marca la superficie (0,3 corteza, 0,6 piedra) y el material sin luz
    /// lo multiplica, así un fantasma de madera casi no se veía.
    /// </summary>
    public static MeshArraysOfMeshArrays Opaque(MeshArraysOfMeshArrays m)
    {
        float[] col = DartTyped.Float32ListFromList(m.Colors);
        for (long i = 3; i < col.Length; i += 4L)
        {
            col[i] = (float)(1.0);
        }
        return new MeshArraysOfMeshArrays(m.Positions, m.Normals, col, m.Uvs, m.Indices);
    }

    /// <summary>
    /// Caja de selección en alambre (12 barras de grosor [bar]) entre [lo] y
    /// [hi], con un alto mínimo [minHeight]: asoma sobre el pasto aunque la
    /// pieza sea un suelo de 4 cm (`construccion.md` §2).
    /// </summary>
    public static MeshArraysOfMeshArrays SelectionBox(Vector3 lo, Vector3 hi, double bar = 0.012, double minHeight = 0.3, double pad = 0.01)
    {
        var a = lo - Vector3.All(pad);
        var b = hi + Vector3.All(pad);
        if (b.Y - lo.Y < minHeight)
        {
            b.Y = lo.Y + minHeight;
        }
        var xs = DartList<double>.Of(new double[] { a.X, b.X });
        var ys = DartList<double>.Of(new double[] { a.Y, b.Y });
        var zs = DartList<double>.Of(new double[] { a.Z, b.Z });
        DartList<(Vector3, Vector3)> boxes = new DartList<(Vector3, Vector3)>();
        double h = bar / 2L;
        foreach (double y in ys)
        {
            foreach (double z in zs)
            {
                boxes.Add((Vector3.Create(a.X - h, y - h, z - h), Vector3.Create(b.X + h, y + h, z + h)));
            }
        }
        foreach (double x in xs)
        {
            foreach (double z in zs)
            {
                boxes.Add((Vector3.Create(x - h, a.Y - h, z - h), Vector3.Create(x + h, b.Y + h, z + h)));
            }
        }
        foreach (double x in xs)
        {
            foreach (double y in ys)
            {
                boxes.Add((Vector3.Create(x - h, y - h, a.Z - h), Vector3.Create(x + h, y + h, b.Z + h)));
            }
        }
        long n = boxes.Length;
        float[] pos = new float[n * 24 * 3];
        float[] nor = new float[n * 24 * 3];
        float[] col = new float[n * 24 * 4];
        col.FillRange(0L, n * 24 * 4, 1.0);
        float[] uv = new float[n * 24 * 2];
        uint[] ind = new uint[n * 36];
        // Cara: normal y sus 4 esquinas (bits x, y, z de la caja).
        var faces = DartList<(DartList<double>, DartList<long>)>.Unmodifiable(new (DartList<double>, DartList<long>)[]
        {
            (DartList<double>.Unmodifiable(new double[] { 1.0, 0.0, 0.0 }), DartList<long>.Unmodifiable(new long[] { 1L, 3L, 7L, 5L })),
            (DartList<double>.Unmodifiable(new double[] { -1.0, 0.0, 0.0 }), DartList<long>.Unmodifiable(new long[] { 0L, 4L, 6L, 2L })),
            (DartList<double>.Unmodifiable(new double[] { 0.0, 1.0, 0.0 }), DartList<long>.Unmodifiable(new long[] { 2L, 6L, 7L, 3L })),
            (DartList<double>.Unmodifiable(new double[] { 0.0, -1.0, 0.0 }), DartList<long>.Unmodifiable(new long[] { 0L, 1L, 5L, 4L })),
            (DartList<double>.Unmodifiable(new double[] { 0.0, 0.0, 1.0 }), DartList<long>.Unmodifiable(new long[] { 4L, 5L, 7L, 6L })),
            (DartList<double>.Unmodifiable(new double[] { 0.0, 0.0, -1.0 }), DartList<long>.Unmodifiable(new long[] { 0L, 2L, 3L, 1L })),
        });
        long v = 0;
        long k = 0;
        foreach (var it7_ in boxes)
        {
            var l = it7_.Item1;
            var u = it7_.Item2;
            foreach (var it8_ in faces)
            {
                var nn = it8_.Item1;
                var q = it8_.Item2;
                long @base = v;
                foreach (long c in q)
                {
                    pos[v * 3] = (float)(((c & 1) == 0) ? l.X : u.X);
                    pos[v * 3 + 1] = (float)(((c & 2) == 0) ? l.Y : u.Y);
                    pos[v * 3 + 2] = (float)(((c & 4) == 0) ? l.Z : u.Z);
                    nor.SetAll(v * 3, nn);
                    v++;
                }
                ind.SetAll(k, DartList<long>.Of(new long[] { @base, @base + 1, @base + 2, @base, @base + 2, @base + 3 }));
                k += 6L;
            }
        }
        return new MeshArraysOfMeshArrays(pos, nor, col, uv, ind);
    }
}
