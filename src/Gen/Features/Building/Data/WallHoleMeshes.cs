// Traducido de features/building/data/wall_hole_meshes.dart.
#nullable disable
namespace Worldloom.Features.Building.Data;
using Pieces = global::Worldloom.Features.Building.Domain.Pieces;


/// <summary>
/// La malla de una pared con huecos (`construccion_v3.md` §5): la de la
/// pieza con los cuadros abiertos recortados, un marco del material en
/// los bordes de cada hueco y, donde lo hay, el panel de vidrio. Una
/// malla por (tipo, máscara); la vista las guarda en caché.
/// </summary>
public static partial class WallHoleMeshes
{
    /// <summary>
    /// El hueco de un marco de puerta (columnas 1–2, filas 0–2): justo la
    /// hoja de la puerta de madera (`PieceMeshes.doorOpen`).
    /// </summary>
    public static readonly long DoorMask = ((((WallHoles.Bit(0L, 1L) | WallHoles.Bit(0L, 2L)) | WallHoles.Bit(1L, 1L)) | WallHoles.Bit(1L, 2L)) | WallHoles.Bit(2L, 1L)) | WallHoles.Bit(2L, 2L);
    /// <summary>
    /// El de un marco de ventana (½ × ½, columnas 1–2, filas 1–2), con
    /// vidrio.
    /// </summary>
    public static readonly long WindowMask = (((WallHoles.Bit(1L, 1L) | WallHoles.Bit(1L, 2L)) | WallHoles.Bit(2L, 1L)) | WallHoles.Bit(2L, 2L)) * 0x10001;
    [System.ThreadStatic] static DartMap<(string, long), MeshArraysOfMeshArrays> _basesOwn; [System.ThreadStatic] static bool _basesHas;
    public static DartMap<(string, long), MeshArraysOfMeshArrays> _bases
    {
        get { if (!_basesHas) { _basesOwn = new DartMap<(string, long), MeshArraysOfMeshArrays>(); _basesHas = true; } return _basesOwn; }
        set { _basesOwn = value; _basesHas = true; }
    }

    /// <summary>
    /// La pared [type] con la máscara [mask], en el mundo (escala de la
    /// pieza, como `PieceMeshes.build`).
    /// </summary>
    public static MeshArraysOfMeshArrays Build(string type, long mask, long joints = 0)
    {
        double s = (Pieces.Of(type) is { } t1_ ? ((double?)t1_.Scale) : default(double?)) ?? 1.0;
        var m = Model(type, mask, joints: joints);
        if (s == 1)
        {
            return m;
        }
        float[] pos = DartTyped.Float32ListFromList(m.Positions);
        for (long i = 0; i < pos.Length; i++)
        {
            pos[i] = (float)((double)pos[i] * s);
        }
        return new MeshArraysOfMeshArrays(pos, m.Normals, m.Colors, m.Uvs, m.Indices);
    }

    /// <summary>
    /// Un marco de puerta o de ventana (2b, `Pieces.frames`): la pared de
    /// su material con el hueco y un marco más grueso que el automático
    /// (jambas, dintel y, en la ventana, alféizar), que asoma de la pared.
    /// </summary>
    public static MeshArraysOfMeshArrays FrameModel(string id)
    {
        (bool Door, string Wall) f = Pieces.Frames.Get(id).Value;
        var b = new MeshBuilder();
        var wall = Model(f.Wall, f.Door ? DoorMask : WindowMask);
        PieceMeshes.AppendMesh(b, wall);
        bool wood = (f.Wall == Pieces.ParedTroncos) || (f.Wall == Pieces.ParedAdobe);
        Vector3 col = wood ? Vector3.Create(0.42, 0.28, 0.17) : Vector3.Create(0.7, 0.68, 0.62);
        double mark = wood ? SurfaceMark.Bark : SurfaceMark.Stone;
        const double x = 0.1;
        const double top = 0.315;
        const double j = 0.024;
        const double z = 0.05;
        double bottom = f.Door ? 0.0 : WallHoles.CellH;
        foreach (double s in DartList<double>.Of(new double[] { -1.0, 1.0 }))
        {
            double a = s * x;
            double c = s * (x + j);
            PieceMeshes.Box(b, Vector3.Create(System.Math.Min(a, c), bottom, -z), Vector3.Create(System.Math.Max(a, c), top, z), col, mark);
        }
        PieceMeshes.Box(b, Vector3.Create((-x) - j - 0.01, top, (-z) - 0.004), Vector3.Create(x + j + 0.01, top + 0.03, z + 0.004), col * 0.92, mark);
        if (!f.Door)
        {
            PieceMeshes.Box(b, Vector3.Create((-x) - j - 0.006, bottom - 0.018, (-z) - 0.01), Vector3.Create(x + j + 0.006, bottom, z + 0.01), col * 0.95, mark);
        }
        return b.Build();
    }

    /// <summary>
    /// En unidades de modelo. [joints]: las uniones con paredes apiladas
    /// (`WallJoints`, §2.4 de v3).
    /// </summary>
    public static MeshArraysOfMeshArrays Model(string type, long mask, long joints = 0)
    {
        // El pilar a la medida del terreno (§2.1 v3).
        if (PillarDepth.Applies(type))
        {
            double s = (Pieces.Of(type) is { } t2_ ? ((double?)t2_.Scale) : default(double?)) ?? 1.0;
            double down = PillarDepth.DepthOf(mask) / s;
            return ((MeshArraysOfMeshArrays)(type switch
            {
                var c3_ when c3_ == Pieces.CimientoPiedra => PieceMeshesLib.V3FootingModel(down),
                var c4_ when c4_ == Pieces.PiloteTronco => PieceMeshesLib.V3LogPileModel(down),
                _ => PieceMeshesLib.V3PillarModel(down),
            }));
        }
        // La malla entera de la pared, una vez por tipo (son pocos tipos que
        // se abren; armarla era la mitad del tiempo de cada variante).
        var @base = (_bases[(type, joints)] ??= PieceMeshes.Model(type, joints: joints));
        long holes = WallHoles.Holes(mask);
        if (holes == 0)
        {
            return @base;
        }
        long rows = WallHoles.RowsOf(type);
        const double half = 0.2;
        const double cw = 0.1;
        const double ch = 0.105;
        bool open(long r, long c)
        {
            return r >= 0 && r < rows && c >= 0 && c < WallHoles.Cols && ((holes & WallHoles.Bit(r, c)) != 0);
        }
        // Los rectángulos abiertos, por fila juntando columnas seguidas.
        DartList<(double, double, double, double)> rects = new DartList<(double, double, double, double)>();
        for (long r = 0; r < rows; r++)
        {
            long c = 0;
            while (c < WallHoles.Cols)
            {
                if (!open(r, c))
                {
                    c++;
                    continue;
                }
                long c0 = c;
                while (c < WallHoles.Cols && open(r, c))
                {
                    c++;
                }
                // Un hueco en el borde de la pared se lleva también lo que sale
                // de ella (el canto, la moldura); uno abajo, el zócalo no.
                double x0 = (c0 == 0) ? (-half) - 0.05 : (-half) + c0 * cw;
                double x1 = (c == WallHoles.Cols) ? half + 0.05 : (-half) + c * cw;
                double y0 = r * ch;
                double y1 = (r == (rows - 1)) ? r * ch + ch + 0.05 : (r + 1) * ch;
                rects.Add((x0, x1, y0, y1));
            }
        }
        var b = new MeshBuilder();
        _carve(@base, rects, b);
        // El grueso de la pared: lo que ocupa en z dentro de su cuerpo.
        double z0 = 0.0;
        double z1 = 0.0;
        for (long i = 0; i < @base.VertexCount; i++)
        {
            double y = (double)@base.Positions[i * 3 + 1];
            if (y < 0.03 || y > rows * ch - 0.03)
            {
                continue;
            }
            double z = (double)@base.Positions[i * 3 + 2];
            z0 = System.Math.Min(z0, z);
            z1 = System.Math.Max(z1, z);
        }
        z0 = System.Math.Max(z0, -0.06) - 0.004;
        z1 = System.Math.Min(z1, 0.06) + 0.004;
        // El marco: en cada borde entre un hueco y un cuadro con material.
        bool wood = (type == Pieces.Pared) || (type == Pieces.MediaPared) || (type == Pieces.ParedAdobe) || (type == Pieces.MediaParedAdobe) || (type == Pieces.ParedTroncos) || (type == Pieces.MediaParedTroncos);
        Vector3 side = wood ? Vector3.Create(0.45, 0.3, 0.18) : Vector3.Create(0.6, 0.58, 0.54);
        Vector3 lintel = wood ? Vector3.Create(0.4, 0.27, 0.16) : Vector3.Create(0.68, 0.66, 0.6);
        double mark = wood ? SurfaceMark.Bark : SurfaceMark.Stone;
        const double t = 0.016;
        for (long r = 0; r < rows; r++)
        {
            for (long c = 0; c < WallHoles.Cols; c++)
            {
                if (!open(r, c))
                {
                    continue;
                }
                double x0 = (-half) + c * cw;
                double x1 = x0 + cw;
                double y0 = r * ch;
                double y1 = y0 + ch;
                // Izquierda y derecha (con material al lado).
                if (c > 0 && (!open(r, c - 1)))
                {
                    PieceMeshes.Box(b, Vector3.Create(x0, y0, z0), Vector3.Create(x0 + t, y1, z1), side, mark);
                }
                if (c < WallHoles.Cols - 1 && (!open(r, c + 1)))
                {
                    PieceMeshes.Box(b, Vector3.Create(x1 - t, y0, z0), Vector3.Create(x1, y1, z1), side, mark);
                }
                // Arriba: el dintel, un poco más ancho que el hueco.
                if (r < rows - 1 && (!open(r + 1, c)))
                {
                    PieceMeshes.Box(b, Vector3.Create(x0 - ((c > 0 && (!open(r, c - 1))) ? (double)(0L) : (double)(0.004)), y1 - t * 1.4, z0 - 0.004), Vector3.Create(x1 + ((c < WallHoles.Cols - 1 && (!open(r, c + 1))) ? (double)(0L) : (double)(0.004)), y1, z1 + 0.004), lintel, mark);
                }
                // Abajo: el alféizar (no en la fila del suelo: ahí es puerta).
                if (r > 0 && (!open(r - 1, c)))
                {
                    PieceMeshes.Box(b, Vector3.Create(x0, y0, z0 - 0.006), Vector3.Create(x1, y0 + t, z1 + 0.006), lintel, mark);
                }
                // El vidrio: un panel fino al medio del grueso.
                if ((WallHoles.Glass(mask) & WallHoles.Bit(r, c)) != 0)
                {
                    PieceMeshes.Box(b, Vector3.Create(x0, y0, -0.003), Vector3.Create(x1, y1, 0.003), Vector3.Create(0.72, 0.84, 0.9), SurfaceMark.Plain);
                }
            }
        }
        return b.Build();
    }

    /// <summary>
    /// Copia [m] en [b] sin lo que cae dentro de los rectángulos [rects]
    /// (x0, x1, y0, y1; todo el grueso en z). Cada triángulo se parte en
    /// polígonos convexos fuera de cada rectángulo.
    /// </summary>
    public static void _carve(MeshArraysOfMeshArrays m, DartList<(double, double, double, double)> rects, MeshBuilder b)
    {
        for (long t = 0; t < m.Indices.Length; t += 3L)
        {
            var polys = DartList<DartList<V>>.Of(new DartList<V>[]
            {
                D.Build(new DartList<V>(), l6_ =>
                {
                    for (long k = 0; k < 3; k++)
                    {
                        l6_.Add(V.Of(m, (long)m.Indices[t + k]));
                    }
                }),
            });
            // Si ningún rectángulo lo toca, el triángulo pasa entero (sin
            // medir su área: es de la malla original).
            bool cut = false;
            foreach (var it7_ in rects)
            {
                double x0 = it7_.Item1;
                double x1 = it7_.Item2;
                double y0 = it7_.Item3;
                double y1 = it7_.Item4;
                DartList<DartList<V>> next = new DartList<DartList<V>>();
                foreach (var p in polys)
                {
                    double minX = DartDouble.Infinity;
                    double maxX = -DartDouble.Infinity;
                    double minY = DartDouble.Infinity;
                    double maxY = -DartDouble.Infinity;
                    foreach (var v in p)
                    {
                        minX = System.Math.Min(minX, v.P[0]);
                        maxX = System.Math.Max(maxX, v.P[0]);
                        minY = System.Math.Min(minY, v.P[1]);
                        maxY = System.Math.Max(maxY, v.P[1]);
                    }
                    if (maxX <= x0 || minX >= x1 || maxY <= y0 || minY >= y1)
                    {
                        next.Add(p);
                        continue;
                    }
                    // Las 4 partes de afuera: x < x0; x > x1; y < y0 y y > y1 (con
                    // x entre x0 y x1).
                    void keep(DartList<V> q)
                    {
                        if (q.Length >= 3)
                        {
                            next.Add(q);
                        }
                    }
                    cut = true;
                    keep(_clip(p, 0L, x0, below: true));
                    keep(_clip(p, 0L, x1, below: false));
                    var mid = _clip(_clip(p, 0L, x0, below: false), 0L, x1, below: true);
                    keep(_clip(mid, 1L, y0, below: true));
                    keep(_clip(mid, 1L, y1, below: false));
                }
                polys = next;
                if (polys.IsEmpty)
                {
                    break;
                }
            }
            foreach (var p in polys)
            {
                if (cut && _area(p) < 1e-9)
                {
                    continue;
                }
                var ids = D.Build(new DartList<long>(), l8_ =>
                {
                    foreach (var v in p)
                    {
                        l8_.Add(v.Add(b));
                    }
                });
                for (long k = 1; k + 1 < ids.Length; k++)
                {
                    b.Triangle(ids[0], ids[k], ids[k + 1]);
                }
            }
        }
    }

    /// <summary>
    /// Sutherland–Hodgman contra el plano eje [axis] = [at]: se queda con
    /// lo de abajo ([below]) o lo de arriba.
    /// </summary>
    public static DartList<V> _clip(DartList<V> p, long axis, double at, bool below)
    {
        if (p.IsEmpty)
        {
            return p;
        }
        bool inside(V v)
        {
            return below ? v.P[axis] <= at : v.P[axis] >= at;
        }
        DartList<V> @out = new DartList<V>();
        for (long i = 0; i < p.Length; i++)
        {
            var a = p[i];
            var c = p[D.Mod((i + 1), p.Length)];
            bool ia = inside(a);
            bool ic = inside(c);
            if (ia)
            {
                @out.Add(a);
            }
            if (ia != ic)
            {
                double t = (at - a.P[axis]) / (c.P[axis] - a.P[axis]);
                @out.Add(V.Lerp(a, c, t));
            }
        }
        return @out;
    }

    public static double _area(DartList<V> p)
    {
        var sum = new Vector3(default(Vector3.CtorZero));
        var o = Vector3.Create(p[0].P[0], p[0].P[1], p[0].P[2]);
        for (long k = 1; k + 1 < p.Length; k++)
        {
            var a = Vector3.Create(p[k].P[0], p[k].P[1], p[k].P[2]) - o;
            var c = Vector3.Create(p[k + 1].P[0], p[k + 1].P[1], p[k + 1].P[2]) - o;
            sum = sum + a.Cross(c);
        }
        return sum.Length * 0.5;
    }
}

/// <summary>Un vértice con todo lo que lleva (posición, normal, color, uv).</summary>
public partial class V
{
    public readonly DartList<double> P;
    public readonly DartList<double> N;
    public readonly DartList<double> C;
    public readonly DartList<double> Uv;

    public V(DartList<double> p, DartList<double> n, DartList<double> c, DartList<double> uv)
    {
        this.P = p;
        this.N = n;
        this.C = c;
        this.Uv = uv;
    }

    public static V Of(MeshArraysOfMeshArrays m, long i)
    {
        return new V(D.Build(new DartList<double>(), l9_ =>
        {
            for (long k = 0; k < 3; k++)
            {
                l9_.Add((double)m.Positions[i * 3 + k]);
            }
        }), D.Build(new DartList<double>(), l10_ =>
        {
            for (long k = 0; k < 3; k++)
            {
                l10_.Add((double)m.Normals[i * 3 + k]);
            }
        }), D.Build(new DartList<double>(), l11_ =>
        {
            for (long k = 0; k < 4; k++)
            {
                l11_.Add((double)m.Colors[i * 4 + k]);
            }
        }), DartList<double>.Of(new double[] { (double)m.Uvs[i * 2], (double)m.Uvs[i * 2 + 1] }));
    }

    public static V Lerp(V a, V b, double t)
    {
        DartList<double> mix(DartList<double> x, DartList<double> y)
        {
            return D.Build(new DartList<double>(), l12_ =>
            {
                for (long k = 0; k < x.Length; k++)
                {
                    l12_.Add(x[k] + (y[k] - x[k]) * t);
                }
            });
        }
        return new V(mix(a.P, b.P), mix(a.N, b.N), mix(a.C, b.C), mix(a.Uv, b.Uv));
    }

    public long Add(MeshBuilder b)
    {
        var nn = Vector3.Create(N[0], N[1], N[2]);
        if (nn.Length2 > 1e-12)
        {
            nn.Normalize();
        }
        return b.Vertex(Vector3.Create(P[0], P[1], P[2]), nn, Vector3.Create(C[0], C[1], C[2]), C[3], u: Uv[0], v: Uv[1]);
    }
}
