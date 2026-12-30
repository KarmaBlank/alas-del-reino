// Traducido de features/scenery/data/tree_cut.dart.
#nullable disable
namespace Worldloom.Features.Scenery.Data;


/// <summary>
/// La tala en la **misma malla** del árbol (`recursos.md` §5.11, pedido
/// del dueño 2026-12-09: «debería irse quebrando el modelo que está, y
/// cuando caiga, que caiga el mismo modelo»).
///
/// Trabaja en el marco **derecho** del árbol: el origen en el pie, y = su
/// "arriba", en unidades del mundo (la malla de la variante ya pasada por
/// la escala y el giro de la instancia; ver `uprightTree`).
///
/// - [TreeTrunk.carve]: le saca al tronco las **mordidas** del hacha
///   ([TreeNotch]), cada una donde entró el filo (`golpes_reales.md` §2).
///   Lo que queda a la vista es **madera clara** (color liso).
/// - [TreeTrunk.fell]: al último golpe, el árbol mordido se parte por la
///   altura del corte: **tocón** (abajo) y lo de arriba, en **madera**
///   (tronco y ramas) y **hojas** (la copa se deshace sola al caer).
/// </summary>
public static partial class TreeCutter
{
    /// <summary>Madera recién cortada (clara y cálida; color liso del material).</summary>
    public static readonly Vector3 WoodColor = Vector3.Create(0.93, 0.72, 0.42);
    /// <summary>Anillo un poco más oscuro en la cara del tocón.</summary>
    public static readonly Vector3 WoodRing = Vector3.Create(0.78, 0.55, 0.32);
    /// <summary>
    /// La cara de arriba de la muesca mira hacia abajo, al suelo: más
    /// oscura que la de abajo, que mira al cielo (§5.11.6). Así la V se lee
    /// por sus dos tonos aun en la sombra, donde no hay sol que las separe.
    /// </summary>
    public const double UpperTone = 0.74;
    /// <summary>
    /// Lo que se oscurece la madera en la arista del fondo de la V
    /// (oclusión: le llega menos cielo), hasta nada en el borde de afuera.
    /// </summary>
    public const double CreaseDark = 0.42;
    /// <summary>
    /// Los costados de la mordida, entre el tono de la cara de arriba y el de
    /// la de abajo.
    /// </summary>
    public const double SideTone = 0.86;
    /// <summary>Margen de la franja de [split], en radios del tronco.</summary>
    public const double CutBandRadii = 2.0;

    /// <summary>
    /// Reparte [m] una sola vez, al primer golpe, para cortar un tronco de
    /// radio [radius] entre las alturas [y] y [top] (`recursos.md` §5.11.3):
    /// - [TreeSplit.band]: los tramos de corteza que cruzan esa franja (con
    ///   [cutBandRadii]·[radius] de margen). Es lo único que tocan los
    ///   golpes: rehacen esto y no el árbol entero.
    /// - [TreeSplit.below] / [TreeSplit.aboveWood]: el resto de la madera,
    ///   abajo y arriba de la franja (el tocón y lo que cae).
    /// - [TreeSplit.leaves]: hojas y ramitas sueltas, que se van con la
    ///   copa.
    ///
    /// Cada tramo de corteza va entero a un lado: cortarlo necesita saber su
    /// forma completa ([TreeTrunk]).
    /// </summary>
    public static TreeSplit Split(MeshArraysOfMeshArrays m, double y, double radius, double? top = default)
    {
        double half = CutBandRadii * radius + 0.05;
        double y0 = y - half;
        double y1 = (top ?? y) + half;
        var band = new Out();
        var below = new Out();
        var above = new Out();
        var leaves = new Out();
        var twig = _twigs(m);
        var piece = _pieces(m);
        var lo = new DartMap<long, double>();
        var hi = new DartMap<long, double>();
        for (long t = 0; t < piece.Length; t++)
        {
            for (long k = 0; k < 3; k++)
            {
                double v = (double)m.Positions[(long)m.Indices[t * 3 + k] * 3 + 1];
                lo[piece[t]] = System.Math.Min(lo.Get(piece[t]) ?? v, v);
                hi[piece[t]] = System.Math.Max(hi.Get(piece[t]) ?? v, v);
            }
        }
        for (long t = 0; t < piece.Length; t++)
        {
            bool leaf = twig[t] || _all(m, t, _isLeaf);
            Out @out = leaf ? leaves : (hi.Get(piece[t]).Value < y0) ? below : (lo.Get(piece[t]).Value > y1) ? above : band;
            @out.Copy(m, t);
        }
        return new TreeSplit(y: y, top: top ?? y, half: half, band: band.Build(), below: below.Build(), aboveWood: above.Build(), leaves: leaves.Build());
    }

    /// <summary>
    /// El tramo de cada triángulo de corteza: lo que va de un anillo al
    /// siguiente (o la punta en cono), que es convexo aunque la cadena
    /// entera doble o se abra al pie, como el tronco del roble. Las mallas
    /// los emiten seguidos: una tira de T triángulos tiene T + 2 vértices, y
    /// T cuando da la vuelta y se cierra (una punta en cono, T + 1).
    /// </summary>
    public static DartList<long> _pieces(MeshArraysOfMeshArrays m)
    {
        var @out = DartList<long>.Filled(D.DivInt(m.Indices.Length, 3), 0L);
        long id = 0;
        long count = 0;
        var seen = new DartMap<long, long>();
        void close()
        {
            id++;
            count = 0L;
            seen.Clear();
        }
        for (long t = 0; t < @out.Length; t++)
        {
            if (!_all(m, t, _isBark))
            {
                if (count > 0)
                {
                    close();
                }
                @out[t] = id;
                close();
                continue;
            }
            var v = D.Build(new DartList<long>(), l1_ =>
            {
                for (long k = 0; k < 3; k++)
                {
                    l1_.Add((long)m.Indices[t * 3 + k]);
                }
            });
            if (count > 0 && (!v.Any(((a0) => seen.ContainsKey(a0)))))
            {
                close();
            }
            @out[t] = id;
            count++;
            foreach (long i in v)
            {
                seen[i] = (seen.Get(i) ?? 0) + 1;
            }
            bool tube = seen.Length == count;
            // En una punta, todos comparten el vértice de la punta y los demás
            // están en dos.
            bool cone = count >= 3 && (seen.Length == (count + 1)) && (seen.Values.Where((long n) => n == 2).Length == count);
            if (tube || cone)
            {
                close();
            }
        }
        return @out;
    }

    public static bool _all(MeshArraysOfMeshArrays m, long t, System.Func<double, bool> f)
    {
        for (long k = 0; k < 3; k++)
        {
            if (!f((double)m.Colors[(long)m.Indices[t * 3 + k] * 4 + 3]))
            {
                return false;
            }
        }
        return true;
    }

    /// <summary>
    /// La malla [m] de una variante (en su marco, escalable) pasada al marco
    /// derecho del árbol: [linear] es la parte 3×3 de la matriz de la
    /// instancia; [basis] las columnas (x, arriba, z) ortonormales del
    /// marco. Las normales se pasan con la inversa traspuesta.
    /// </summary>
    public static MeshArraysOfMeshArrays UprightTree(MeshArraysOfMeshArrays m, Matrix3 linear, Matrix3 basis)
    {
        var toFrame = basis.Transposed();
        toFrame.Multiply(linear);
        var normalM = Matrix3.Copy(toFrame);
        normalM.Invert();
        normalM.Transpose();
        long n = m.VertexCount;
        float[] pos = new float[n * 3];
        float[] nor = new float[n * 3];
        var p = new Vector3(default(Vector3.CtorZero));
        for (long i = 0; i < n; i++)
        {
            p.SetValues((double)m.Positions[i * 3], (double)m.Positions[i * 3 + 1], (double)m.Positions[i * 3 + 2]);
            var q = toFrame.Transformed(p);
            pos[i * 3] = (float)(q.X);
            pos[i * 3 + 1] = (float)(q.Y);
            pos[i * 3 + 2] = (float)(q.Z);
            p.SetValues((double)m.Normals[i * 3], (double)m.Normals[i * 3 + 1], (double)m.Normals[i * 3 + 2]);
            var r = normalM.Transformed(p);
            if (r.Length2 > 1e-20)
            {
                r.Normalize();
            }
            nor[i * 3] = (float)(r.X);
            nor[i * 3 + 1] = (float)(r.Y);
            nor[i * 3 + 2] = (float)(r.Z);
        }
        // Lo que el shader saca de la matriz de la instancia y la copia ya no
        // tiene (su matriz es el marco, sin escala; el dueño vio el árbol
        // golpeado «plano», 2026-12-17):
        // - la normal del plano de hojas sueltas y frondas (0,8–0,845) va en
        //   la UV en el modelo: se pasa al marco;
        // - el ancho de las matas que miran a la cámara se escalaba con el
        //   largo de la columna x: se hornea.
        float[] uvs = DartTyped.Float32ListFromList(m.Uvs);
        double widthScale = linear.GetColumn(0L).Length;
        for (long i = 0; i < n; i++)
        {
            double a = (double)m.Colors[i * 4 + 3];
            double u = (double)uvs[i * 2];
            double v = (double)uvs[i * 2 + 1];
            if (a > 0.845 && a < 0.875)
            {
                var (w, roll) = LeafAtlasLib.UnpackBillboard(u, v);
                var q = LeafAtlasLib.PackBillboardUv(Vector2.Create(LeafAtlasLib.CardAtlasCoord(u), LeafAtlasLib.CardAtlasCoord(v)), w * widthScale, roll);
                uvs[i * 2] = (float)(q.X);
                uvs[i * 2 + 1] = (float)(q.Y);
            }
            else if (a > 0.8 && a < 0.845)
            {
                var o = toFrame.Transformed(LeafAtlasLib.UnpackCardNormal(u, v));
                if (o.Length2 < 1e-12)
                {
                    continue;
                }
                var q = LeafAtlasLib.PackCardUv(Vector2.Create(LeafAtlasLib.CardAtlasCoord(u), LeafAtlasLib.CardAtlasCoord(v)), o);
                uvs[i * 2] = (float)(q.X);
                uvs[i * 2 + 1] = (float)(q.Y);
            }
        }
        return new MeshArraysOfMeshArrays(pos, nor, DartTyped.Float32ListFromList(m.Colors), uvs, DartTyped.Uint32ListFromList(m.Indices));
    }

    /// <summary>Un vértice: posición (3), normal (3), color (4), uv (2).</summary>
    public static DartList<double> _vertex(MeshArraysOfMeshArrays m, long i)
    {
        return DartList<double>.Of(new double[]
        {
            (double)m.Positions[i * 3],
            (double)m.Positions[i * 3 + 1],
            (double)m.Positions[i * 3 + 2],
            (double)m.Normals[i * 3],
            (double)m.Normals[i * 3 + 1],
            (double)m.Normals[i * 3 + 2],
            (double)m.Colors[i * 4],
            (double)m.Colors[i * 4 + 1],
            (double)m.Colors[i * 4 + 2],
            (double)m.Colors[i * 4 + 3],
            (double)m.Uvs[i * 2],
            (double)m.Uvs[i * 2 + 1],
        });
    }

    public static bool _isLeaf(double a)
    {
        return a > 0.8 && a < 0.97;
    }

    public static bool _isBark(double a)
    {
        return a < 0.45;
    }

    /// <summary>Lo de [poly] donde [f] ≥ 0 (Sutherland–Hodgman, con atributos).</summary>
    public static DartList<DartList<double>> _clip(DartList<DartList<double>> poly, System.Func<DartList<double>, double> f)
    {
        if (poly.IsEmpty)
        {
            return poly;
        }
        DartList<DartList<double>> @out = new DartList<DartList<double>>();
        for (long i = 0; i < poly.Length; i++)
        {
            var a = poly[i];
            var b = poly[D.Mod((i + 1), poly.Length)];
            double fa = f(a);
            double fb = f(b);
            if (fa >= 0L)
            {
                @out.Add(a);
            }
            if ((fa >= 0L) != (fb >= 0L))
            {
                double t = fa / (fa - fb);
                @out.Add(DartList<double>.Generate(a.Length, (long k) => a[k] + (b[k] - a[k]) * t, growable: false));
            }
        }
        return @out;
    }

    /// <summary>[poly] partido por [f]: lo de afuera (≤ 0) y lo de adentro.</summary>
    public static (DartList<DartList<double>>, DartList<DartList<double>>) _split(DartList<DartList<double>> poly, Plane f)
    {
        DartList<DartList<double>> @out = new DartList<DartList<double>>();
        DartList<DartList<double>> inside = new DartList<DartList<double>>();
        var a = ((DartList<double>)(object)poly.Last);
        double fa = f.AtV(a);
        foreach (var b in poly)
        {
            double fb = f.AtV(b);
            if ((fa >= 0L) != (fb >= 0L))
            {
                double t = fa / (fa - fb);
                var m = DartList<double>.Filled(a.Length, 0.0);
                for (long k = 0; k < m.Length; k++)
                {
                    m[k] = a[k] + (b[k] - a[k]) * t;
                }
                @out.Add(m);
                inside.Add(m);
            }
            ((fb >= 0L) ? inside : @out).Add(b);
            a = b;
            fa = fb;
        }
        return (@out, inside);
    }

    /// <summary>
    /// Por triángulo: si es una ramita suelta dentro de una mata de hojas
    /// (una pieza de corteza chica, &lt; 15 % del alto, con su centro dentro
    /// de una mata). Sin las hojas quedaría flotando: se va con la copa.
    /// </summary>
    public static DartList<bool> _twigs(MeshArraysOfMeshArrays m)
    {
        long count = D.DivInt(m.Indices.Length, 3);
        var ids = new DartMap<(long, long, long), long>();
        long weld(long i)
        {
            return ids.PutIfAbsent((D.Round(((double)m.Positions[i * 3] * 1e4)), D.Round(((double)m.Positions[i * 3 + 1] * 1e4)), D.Round(((double)m.Positions[i * 3 + 2] * 1e4))), () => ids.Length);
        }
        var key = DartList<long>.Generate(m.VertexCount, weld);
        var parent = DartList<long>.Generate(ids.Length, (long i) => i);
        long find(long a)
        {
            while (parent[a] != a)
            {
                parent[a] = parent[parent[a]];
                a = parent[a];
            }
            return a;
        }
        var leafTri = DartList<bool>.Generate(count, (long t) =>
        {
            for (long k = 0; k < 3; k++)
            {
                if (!_isLeaf((double)m.Colors[(long)m.Indices[t * 3 + k] * 4 + 3]))
                {
                    return false;
                }
            }
            return true;
        });
        for (long t = 0; t < count; t++)
        {
            long a = find(key[(long)m.Indices[t * 3]]);
            parent[find(key[(long)m.Indices[t * 3 + 1]])] = a;
            parent[find(key[(long)m.Indices[t * 3 + 2]])] = a;
        }
        // Cajas de cada pieza (de hojas y de corteza).
        var lo = new DartMap<long, Vector3>();
        var hi = new DartMap<long, Vector3>();
        var isLeaf = new DartMap<long, bool>();
        double top = 0.0;
        for (long t = 0; t < count; t++)
        {
            long c = find(key[(long)m.Indices[t * 3]]);
            isLeaf[c] = (isLeaf.Get(c) ?? true) && leafTri[t];
            for (long k = 0; k < 3; k++)
            {
                var p = m.Position((long)m.Indices[t * 3 + k]);
                top = System.Math.Max(top, p.Y);
                var l = lo[c];
                var h = hi[c];
                if ((l is null) || (h is null))
                {
                    lo[c] = p.Clone();
                    hi[c] = p.Clone();
                }
                else
                {
                    Vector3.Min(l, p, l);
                    Vector3.Max(h, p, h);
                }
            }
        }
        var clumps = D.Build(new DartList<(Vector3, Vector3)>(), l2_ =>
        {
            foreach (long c in lo.Keys)
            {
                if (isLeaf.Get(c).Value)
                {
                    l2_.Add((lo[c], hi[c]));
                }
            }
        });
        var loose = new DartSet<long>();
        foreach (long c in lo.Keys)
        {
            if (isLeaf.Get(c).Value)
            {
                continue;
            }
            double size = (hi[c] - lo[c]).Length;
            if (size > top * 0.15)
            {
                continue;
            }
            // Un tramo del fuste (parado y alrededor del eje) nunca es ramita:
            // el tronco del pino va en tramos sueltos y el del primer piso caía
            // dentro de la caja de sus frondas. Se iba con la copa, la franja
            // quedaba sin fuste y no había mordida: cubitos y tala trabada
            // (dueño, 2026-12-18).
            var l = lo[c];
            var h = hi[c];
            double wide = System.Math.Max(h.X - l.X, h.Z - l.Z);
            if (l.X <= 0L && h.X >= 0L && l.Z <= 0L && h.Z >= 0L && h.Y - l.Y > wide * 1.2)
            {
                continue;
            }
            var mid = (lo[c] + hi[c]) * 0.5;
            foreach (var it3_ in clumps)
            {
                var l2 = it3_.Item1;
                var h2 = it3_.Item2;
                if (mid.X >= l2.X && mid.Y >= l2.Y && mid.Z >= l2.Z && mid.X <= h2.X && mid.Y <= h2.Y && mid.Z <= h2.Z)
                {
                    loose.Add(c);
                    break;
                }
            }
        }
        return D.Build(new DartList<bool>(), l4_ =>
        {
            for (long t = 0; t < count; t++)
            {
                l4_.Add((!leafTri[t]) && loose.Contains(find(key[(long)m.Indices[t * 3]])));
            }
        });
    }
}

/// <summary>
/// Una mordida del hacha en el marco derecho del árbol: una V acostada con
/// la arista del fondo a la altura del filo, que entra por [entry] (donde
/// pegó, en la corteza) contra [side] (horizontal, unitario) y es simétrica
/// a los dos lados de esa línea.
///
/// Es convexa (6 planos): lo quitado es la suma de las mordidas.
/// </summary>
public partial class TreeNotch
{
    /// <summary>Lo que pasa de la corteza, en radios.</summary>
    public const double Outer = 0.6;
    /// <summary>Donde entró el filo: en la corteza o en una raíz.</summary>
    public readonly Vector3 Entry;
    /// <summary>Hacia afuera de la mordida; a los costados, [across].</summary>
    public readonly Vector3 Side;
    /// <summary>Hacia afuera de la mordida; a los costados, [across].</summary>
    public readonly Vector3 Across;
    /// <summary>El medio de la arista del fondo.</summary>
    public readonly Vector3 Apex;
    /// <summary>El radio del tronco, lo que entró y la media boca de lado a lado.</summary>
    public readonly double Radius;
    /// <summary>El radio del tronco, lo que entró y la media boca de lado a lado.</summary>
    public readonly double Depth;
    /// <summary>El radio del tronco, lo que entró y la media boca de lado a lado.</summary>
    public readonly double HalfWidth;
    /// <summary>
    /// ≥ 0 adentro: la cara de arriba, la de abajo, los dos costados y el
    /// borde de afuera.
    /// </summary>
    public DartList<Plane> _faces;
    /// <summary>Entre qué alturas quita.</summary>
    public double Lo;
    /// <summary>Entre qué alturas quita.</summary>
    public double Hi;
    public double _far;

    public TreeNotch(Vector3 entry, Vector3 side, double radius, double depth, double halfWidth)
    {
        this.Side = side;
        this.Radius = radius;
        this.Depth = depth;
        this.HalfWidth = halfWidth;
        this.Entry = entry.Clone();
        this.Apex = entry - (side * depth);
        this.Across = D.Also(Vector3.Create(0.0, 1.0, 0.0).Cross(side), o5_ => { o5_.Normalize(); });
        // 45° arriba y ~31° abajo; en una raíz larga, más cerrada, para que la
        // boca no pase de 0,9 radios.
        double up = System.Math.Min(1.0, (0.9 * Radius) / System.Math.Max(Depth, 1e-6));
        // La cara de abajo no entra en la tierra (el pie del tronco es un tubo
        // abierto): pegada al suelo, queda casi plana.
        double reach = Depth + Outer * Radius;
        double low = System.Math.Min(0.6 * up, System.Math.Max(0.02, (entry.Y + 0.02) / reach));
        // Los costados se cierran un poco hacia el fondo.
        double k = System.Math.Min(0.35, (0.5 * HalfWidth) / System.Math.Max(Depth, 1e-6));
        var y = Vector3.Create(0.0, 1.0, 0.0);
        _faces = DartList<Plane>.Of(new Plane[]
        {
            new Plane((Side * up) - y, Apex),
            new Plane((Side * low) + y, Apex),
            new Plane((Side * k) + Across, entry - (Across * HalfWidth)),
            new Plane((Side * k) - Across, entry + (Across * HalfWidth)),
            new Plane(-Side, entry + (Side * (Outer * Radius))),
        });
        _far = Depth * System.Math.Sqrt(1L + up * up);
        Lo = entry.Y - reach * low;
        Hi = entry.Y + reach * up;
    }

    /// <summary>Dentro de la mordida (lo que se quitó), con [margin] de aire.</summary>
    public bool Removes(Vector3 p, double margin = 0.000001)
    {
        return _faces.Every((Plane f) => f.At(p) > margin);
    }

    /// <summary>Qué tan lejos de la arista del fondo está [p] (u).</summary>
    public double CreaseDistance(Vector3 p)
    {
        double x = p.X - Apex.X;
        double y = p.Y - Apex.Y;
        double z = p.Z - Apex.Z;
        double l = x * Across.X + y * Across.Y + z * Across.Z;
        return System.Math.Sqrt(System.Math.Max((double)0L, x * x + y * y + z * z - l * l));
    }

    /// <summary>
    /// La oclusión de la arista en [p] (§5.11.6): `1 − creaseDark·(1 − s)²`,
    /// con `s` la distancia a la arista sobre la del borde de la boca.
    /// </summary>
    public double CreaseShade(Vector3 p)
    {
        double s = D.Clamp((double)(CreaseDistance(p) / _far), 0.0, 1.0);
        return 1L - TreeCutter.CreaseDark * (1L - s) * (1L - s);
    }

    /// <summary>El tono de la madera de la cara [face] en [p].</summary>
    public double Tone(long face, Vector3 p)
    {
        return CreaseShade(p) * ((double)(face switch
        {
            0 => TreeCutter.UpperTone,
            1 => 1.0,
            _ => TreeCutter.SideTone,
        }));
    }
}

/// <summary>Un plano con su normal unitaria: [at] ≥ 0 del lado de la normal.</summary>
public partial class Plane
{
    public readonly Vector3 N;
    public double X;
    public double Y;
    public double Z;
    public double D_;

    public Plane(Vector3 normal, Vector3 point)
    {
        this.N = normal.Normalized();
        X = N.X;
        Y = N.Y;
        Z = N.Z;
        D_ = -(X * point.X + Y * point.Y + Z * point.Z);
    }

    public double At(Vector3 p)
    {
        float[] q = p.Storage;
        return X * (double)q[0] + Y * (double)q[1] + Z * (double)q[2] + D_;
    }

    public double AtV(DartList<double> v)
    {
        return X * v[0] + Y * v[1] + Z * v[2] + D_;
    }
}

/// <summary>
/// Un tramo de corteza (del tronco, de una raíz o de una rama), con sus
/// triángulos y la superficie cerrada (con sus dos bocas) que lo encierra.
/// </summary>
public partial class TreeCutPiece
{
    public readonly DartList<DartList<DartList<double>>> Tris = new DartList<DartList<DartList<double>>>();
    public readonly DartList<DartList<DartList<double>>> Lids = new DartList<DartList<DartList<double>>>();
    public readonly DartList<Vector3> Points = new DartList<Vector3>();
    /// <summary>Los lados que usa un solo triángulo del tramo: sus dos bocas.</summary>
    public readonly DartMap<(long, long), (DartList<double>, DartList<double>)> _rims = new DartMap<(long, long), (DartList<double>, DartList<double>)>();
    public double Lo = DartDouble.Infinity;
    public double Hi = -DartDouble.Infinity;
    /// <summary>La superficie cerrada: ternas de [points], hacia afuera.</summary>
    public readonly DartList<long> _shell = new DartList<long>();
    public readonly DartMap<Vector3, long> _index = new DartMap<Vector3, long>();

    /// <summary>Agrega el triángulo de vértices [i] con sus datos [v].</summary>
    public void Add(DartList<long> i, DartList<DartList<double>> v)
    {
        Tris.Add(v);
        for (long k = 0; k < 3; k++)
        {
            long j = D.Mod((k + 1), 3);
            if (_rims.RemoveOrNull((i[j], i[k])) is null)
            {
                _rims[(i[k], i[j])] = (v[k], v[j]);
            }
            var p = _at(v[k]);
            _index.PutIfAbsent(p, () =>
            {
                Points.Add(p);
                Lo = System.Math.Min(Lo, p.Y);
                Hi = System.Math.Max(Hi, p.Y);
                return Points.Length - 1;
            });
        }
    }

    /// <summary>
    /// Las bocas, cada una como la recorre su tapa (mira hacia afuera), y si
    /// siguen en otro tramo ([joined]) o quedan abiertas.
    /// </summary>
    public DartList<(DartList<DartList<double>>, bool)> _mouths(System.Func<long, long, bool> joined)
    {
        var next = D.Build(new DartMap<long, (long, DartList<double>, bool)>(), l7_ =>
        {
            foreach (var it8_ in _rims.Entries)
            {
                (long, long) key = it8_.Key;
                (DartList<double>, DartList<double>) value = it8_.Value;
                l7_[key.Item2] = (key.Item1, value.Item2, joined(key.Item1, key.Item2));
            }
        });
        DartList<(DartList<DartList<double>>, bool)> @out = new DartList<(DartList<DartList<double>>, bool)>();
        while (next.IsNotEmpty)
        {
            DartList<DartList<double>> ring = new DartList<DartList<double>>();
            bool open = false;
            long at = D.L(next.Keys.First);
            for ((long, DartList<double>, bool)? e = next.RemoveOrNull(at); e is not null; e = next.RemoveOrNull(at))
            {
                ring.Add(e.Value.Item2);
                open = open || (!e.Value.Item3);
                at = e.Value.Item1;
            }
            if (ring.Length >= 3)
            {
                @out.Add((ring, open));
            }
        }
        return @out;
    }

    /// <summary>
    /// Cierra la superficie con las bocas.
    ///
    /// Una boca abierta va metida en otro tramo y no se ve, pero una mordida
    /// puede dejarla al aire: lleva su tapa, de su misma corteza ([lids]).
    /// </summary>
    public void Close(System.Func<long, long, bool> joined)
    {
        void shell(DartList<double> a, DartList<double> b, DartList<double> c)
        {
            _shell.AddAll(DartList<long>.Of(new long[]
            {
                _index.Get(_at(a)).Value,
                _index.Get(_at(b)).Value,
                _index.Get(_at(c)).Value,
            }));
        }
        foreach (var t in Tris)
        {
            shell(t[0], t[1], t[2]);
        }
        foreach (var it9_ in _mouths(joined))
        {
            var ring = it9_.Item1;
            bool open = it9_.Item2;
            for (long k = 1; k + 1 < ring.Length; k++)
            {
                shell(ring[0], ring[k], ring[k + 1]);
                if (!open)
                {
                    continue;
                }
                var n = (_at(ring[k]) - _at(ring[0])).Cross(_at(ring[k + 1]) - _at(ring[0]));
                if (n.Length2 < 1e-16)
                {
                    continue;
                }
                n.Normalize();
                Lids.Add(D.Build(new DartList<DartList<double>>(), l10_ =>
                {
                    foreach (var v in DartList<DartList<double>>.Of(new DartList<double>[] { ring[0], ring[k], ring[k + 1] }))
                    {
                        l10_.Add(D.Also(D.Build(new DartList<double>(), l12_ =>
                        {
                            l12_.AddAll(v);
                        }), o11_ => { o11_.SetRange(3L, 6L, DartList<double>.Of(new double[] { n.X, n.Y, n.Z })); }));
                    }
                }));
            }
        }
    }

    public static Vector3 _at(DartList<double> v)
    {
        return Vector3.Create(v[0], v[1], v[2]);
    }

    /// <summary>
    /// Dónde lo corta [f], en polígonos convexos: la vuelta que da el plano
    /// por la superficie. Casi siempre es una sola y convexa; la de un tramo
    /// torcido (las aletas del roble), si no lo es, va en triángulos.
    /// </summary>
    public DartList<DartList<Vector3>> Section(Plane f)
    {
        double[] d = new double[Points.Length];
        double lo = DartDouble.Infinity;
        double hi = -DartDouble.Infinity;
        for (long i = 0; i < d.Length; i++)
        {
            double v = d[i] = f.At(Points[i]);
            if (v < lo)
            {
                lo = v;
            }
            if (v > hi)
            {
                hi = v;
            }
        }
        if (lo >= 0L || hi < 0L)
        {
            return new DartList<DartList<Vector3>>();
        }
        // De qué arista a cuál cruza cada triángulo; en la de al lado sigue el
        // vecino. Son pocas: se buscan de corrido.
        DartList<long> froms = new DartList<long>();
        DartList<long> tos = new DartList<long>();
        long key(long a, long b)
        {
            return (a < b) ? (D.Shl(a, 16)) | b : (D.Shl(b, 16)) | a;
        }
        for (long t = 0; t < _shell.Length; t += 3L)
        {
            long? from = default;
            long? to = default;
            for (long k = 0; k < 3; k++)
            {
                long a = _shell[t + k];
                long b = _shell[t + (D.Mod((k + 1), 3))];
                bool ina = d[a] >= 0L;
                if (ina == (d[b] >= 0L))
                {
                    continue;
                }
                if (ina)
                {
                    from = key(a, b);
                }
                else
                {
                    to = key(a, b);
                }
            }
            if ((from is not null) && (to is not null))
            {
                froms.Add(from.Value);
                tos.Add(to.Value);
            }
        }
        DartList<DartList<Vector3>> @out = new DartList<DartList<Vector3>>();
        for (long left = froms.Length; left > 0; )
        {
            DartList<Vector3> ring = new DartList<Vector3>();
            long at = froms.IndexWhere((long e) => e >= 0);
            while (at >= 0)
            {
                long e = froms[at];
                long a = D.Shr(e, 16);
                long b = e & 0xffff;
                float[] p = Points[a].Storage;
                float[] q = Points[b].Storage;
                double t = d[a] / (d[a] - d[b]);
                var v = Vector3.Create((double)p[0] + ((double)q[0] - (double)p[0]) * t, (double)p[1] + ((double)q[1] - (double)p[1]) * t, (double)p[2] + ((double)q[2] - (double)p[2]) * t);
                if (ring.IsEmpty || ((Vector3)(object)ring.Last).DistanceToSquared(v) > 1e-14)
                {
                    ring.Add(v);
                }
                froms[at] = -1L;
                left--;
                at = froms.IndexOf(tos[at]);
            }
            if (ring.Length > 1 && ((Vector3)(object)ring.First).DistanceToSquared(((Vector3)(object)ring.Last)) <= 1e-14)
            {
                ring.RemoveLast();
            }
            _convex(ring, f, @out);
        }
        return @out;
    }

    /// <summary>
    /// Si [q] está adentro (un rayo hacia arriba cruza la superficie un
    /// número impar de veces).
    /// </summary>
    public bool Contains(Vector3 q)
    {
        if (q.Y < Lo || q.Y > Hi)
        {
            return false;
        }
        bool odd = false;
        for (long t = 0; t < _shell.Length; t += 3L)
        {
            var a = Points[_shell[t]];
            var b = Points[_shell[t + 1]];
            var c = Points[_shell[t + 2]];
            double side(Vector3 p, Vector3 r)
            {
                return (r.X - p.X) * (q.Z - p.Z) - (r.Z - p.Z) * (q.X - p.X);
            }
            double u = side(b, c);
            double v = side(c, a);
            double w = side(a, b);
            if (!((u >= 0L && v >= 0L && w >= 0L) || (u < 0L && v < 0L && w < 0L)))
            {
                continue;
            }
            double all = u + v + w;
            if (all == 0)
            {
                continue;
            }
            if (((a.Y * u + b.Y * v + c.Y * w) / all) > q.Y)
            {
                odd = !odd;
            }
        }
        return odd;
    }

    /// <summary>
    /// [ring] tal cual si es convexo; si no, sin orejas de a una hasta que lo
    /// que queda lo es.
    /// </summary>
    public static void _convex(DartList<Vector3> ring, Plane f, DartList<DartList<Vector3>> @out)
    {
        double turn(Vector3 a, Vector3 b, Vector3 c)
        {
            return (b - a).Cross(c - b).Dot(f.N);
        }
        if (ring.Length < 3)
        {
            return;
        }
        double area = 0.0;
        for (long i = 1; i + 1 < ring.Length; i++)
        {
            area += turn(ring[0], ring[i], ring[i + 1]);
        }
        if (System.Math.Abs(area) < 1e-9)
        {
            return;
        }
        double s = D.Sign(area);
        // Sin los puntos de en medio de un lado recto.
        var left = D.Build(new DartList<Vector3>(), l13_ =>
        {
            for (long i = 0; i < ring.Length; i++)
            {
                if (System.Math.Abs(turn(ring[D.Mod((i + ring.Length - 1), ring.Length)], ring[i], ring[D.Mod((i + 1), ring.Length)])) > 1e-9)
                {
                    l13_.Add(ring[i]);
                }
            }
        });
        if (left.Length < 3)
        {
            return;
        }
        while (left.Length > 3)
        {
            long n = left.Length;
            bool convex = true;
            for (long i = 0; i < n && convex; i++)
            {
                convex = turn(left[i], left[D.Mod((i + 1), n)], left[D.Mod((i + 2), n)]) * s >= (-1e-9);
            }
            if (convex)
            {
                break;
            }
            long ear = -1;
            for (long i = 0; i < n && ear < 0; i++)
            {
                var a = left[D.Mod((i + n - 1), n)];
                var b = left[i];
                var c = left[D.Mod((i + 1), n)];
                if (turn(a, b, c) * s <= 0L)
                {
                    continue;
                }
                bool free = left.Every((Vector3 p) => D.Identical(p, a) || D.Identical(p, b) || D.Identical(p, c) || turn(a, b, p) * s < 0L || turn(b, c, p) * s < 0L || turn(c, a, p) * s < 0L);
                if (free)
                {
                    ear = i;
                }
            }
            if (ear < 0)
            {
                break;
            }
            @out.Add(DartList<Vector3>.Of(new Vector3[] { left[D.Mod((ear + n - 1), n)], left[ear], left[D.Mod((ear + 1), n)] }));
            left.RemoveAt(ear);
        }
        @out.Add(left);
    }
}

/// <summary>
/// La madera de un árbol lista para cortarla (`golpes_reales.md` §2): la
/// malla suelta en sus tramos ([_Piece]). Quitar una mordida (convexa) de un
/// cuerpo convexo y tapar cada cara con el corte del cuerpo es exacto: no
/// quedan caras que falten ni láminas sueltas, tampoco en las raíces.
/// </summary>
public partial class TreeTrunk
{
    /// <summary>Lo que nunca llega a cortar un lado, en radios desde el centro.</summary>
    public const double CoreLeft = 0.15;
    /// <summary>Hasta qué tamaño es una astilla, en radios del tronco.</summary>
    public const double ChipSize = 0.8;
    public const double _eps = 1e-7;
    public readonly MeshArraysOfMeshArrays Mesh;
    public DartList<TreeCutPiece> _bark;
    /// <summary>Los demás triángulos y si son de la copa (hojas y ramitas).</summary>
    public readonly DartList<(long, bool)> _rest = new DartList<(long, bool)>();
    public readonly DartMap<(double, double), (DartList<DartList<Vector3>>, Vector3)?> _levels = new DartMap<(double, double), (DartList<DartList<Vector3>>, Vector3)?>();

    public TreeTrunk(MeshArraysOfMeshArrays mesh)
    {
        this.Mesh = mesh;
        var twig = TreeCutter._twigs(Mesh);
        var of = TreeCutter._pieces(Mesh);
        var byId = new DartMap<long, TreeCutPiece>();
        // En cuántos tramos está cada arista.
        var uses = new DartMap<(long, long), long>();
        (long, long) key(long a, long b)
        {
            return (System.Math.Min(a, b), System.Math.Max(a, b));
        }
        for (long t = 0; t < of.Length; t++)
        {
            if (twig[t] || (!TreeCutter._all(Mesh, t, TreeCutter._isBark)))
            {
                _rest.Add((t, twig[t] || TreeCutter._all(Mesh, t, TreeCutter._isLeaf)));
                continue;
            }
            var i = D.Build(new DartList<long>(), l14_ =>
            {
                for (long k = 0; k < 3; k++)
                {
                    l14_.Add((long)Mesh.Indices[t * 3 + k]);
                }
            });
            (byId[of[t]] ??= new TreeCutPiece()).Add(i, D.Build(new DartList<DartList<double>>(), l15_ =>
            {
                foreach (long v in i)
                {
                    l15_.Add(TreeCutter._vertex(Mesh, v));
                }
            }));
        }
        foreach (var p in byId.Values)
        {
            foreach (var it16_ in p._rims.Keys)
            {
                long a = it16_.Item1;
                long b = it16_.Item2;
                uses[key(a, b)] = (uses.Get(key(a, b)) ?? 0) + 1;
            }
        }
        foreach (var p in byId.Values)
        {
            p.Close((long a, long b) => uses.Get(key(a, b)).Value > 1);
        }
        _bark = byId.Values.ToList();
    }

    /// <summary>
    /// Los cortes de la madera a la altura [y] de un tronco de [radius] y el
    /// centro del tronco ahí: el del tramo de corte más grande de los que
    /// están sobre el eje. Null si ahí no hay tronco.
    ///
    /// Se guardan por altura: cada golpe vuelve a pedir los de antes.
    /// </summary>
    public (DartList<DartList<Vector3>>, Vector3)? _level(double y, double radius)
    {
        return _levels.PutIfAbsent((y, radius), () => _cutAt(y, radius));
    }

    public (DartList<DartList<Vector3>>, Vector3)? _cutAt(double y, double radius)
    {
        var level = new Plane(Vector3.Create(0.0, 1.0, 0.0), Vector3.Create(0.0, y, 0.0));
        DartList<DartList<Vector3>> cuts = new DartList<DartList<Vector3>>();
        Vector3 center = default;
        double best = 0.0;
        foreach (var p in _bark)
        {
            if (p.Lo >= y || p.Hi <= y)
            {
                continue;
            }
            double total = 0.0;
            var m = new Vector3(default(Vector3.CtorZero));
            foreach (var c in p.Section(level))
            {
                cuts.Add(c);
                double a = _area(c);
                total += a;
                // El centro del corte, por área (no pesa cuántos vértices tiene
                // cada lado).
                for (long i = 1; i + 1 < c.Length; i++)
                {
                    double w = (c[i] - c[0]).Cross(c[i + 1] - c[0]).Length / 2L;
                    m.Add((c[0] + c[i] + c[i + 1]) * (w / 3L));
                }
            }
            if (total <= best)
            {
                continue;
            }
            m.Scale(1L / total);
            if (System.Math.Sqrt(m.X * m.X + m.Z * m.Z) > radius * 1.8)
            {
                continue;
            }
            best = total;
            center = m;
        }
        if (center is null)
        {
            return null;
        }
        center.Y = y;
        return (cuts, center);
    }

    /// <summary>El centro del tronco que se ve a la altura [y], o null.</summary>
    public Vector3 CenterAt(double y, double radius)
    {
        return (_level(y, radius) is { } t17_ ? t17_.Item2.Clone() : default(Vector3));
    }

    /// <summary>
    /// La mordida del filo que entró a la altura [y] por el lado [side]
    /// (horizontal, unitario, visto desde el eje del árbol) de un tronco de
    /// [radius], con [depth01] (0..1) de hondura. Null si ahí no hay tronco.
    ///
    /// El contacto es el punto del cilindro del tronco donde pegó el hacha;
    /// de ahí el filo va derecho al centro del tronco que se ve (algo
    /// inclinado) y entra en lo primero que encuentra: si hay una raíz, en
    /// la raíz. La boca se abre a los dos lados de ese punto, de frente a la
    /// corteza: contra el centro, en un tronco de caras planas, se llevaba la
    /// esquina de al lado y la grieta se veía hasta 22° corrida. Al ahondar
    /// gira hacia el centro.
    /// </summary>
    public TreeNotch Bite(double y, double radius, Vector3 side, double depth01)
    {
        (DartList<DartList<Vector3>>, Vector3)? level = _level(y, radius);
        if (level is null)
        {
            return null;
        }
        var (cuts, center) = level.Value;
        var e = Vector3.Create(side.X, 0.0, side.Z);
        e.Normalize();
        var v = Vector3.Create(e.X * radius, y, e.Z * radius) - center;
        v = (v.Dot(e) > radius * 0.1) ? v.Normalized() : e;
        // Lo más afuera que hay por esa línea (las raíces llegan a 3,2 radios).
        double limit = radius * 3.3;
        double surface = 0.0;
        foreach (var c in cuts)
        {
            (double, double)? t = _ray(c, center, v);
            if ((t is not null) && t.Value.Item1 <= limit)
            {
                surface = System.Math.Max(surface, System.Math.Min(t.Value.Item2, limit));
            }
        }
        double core = radius * CoreLeft;
        if (surface <= core)
        {
            return null;
        }
        double k = D.Clamp((double)depth01, 0.0, 1.0);
        double halfWidth = radius * (0.28 + 1.02 * k * k * k);
        // Hacia dónde mira la corteza ahí: lo que sobresale a cada lado.
        var across = Vector3.Create(0.0, 1.0, 0.0).Cross(v);
        across.Normalize();
        double? beside(double l)
        {
            double? near = default;
            foreach (var c in cuts)
            {
                (double, double)? t = _ray(c, center + (across * l), v);
                if (t is null)
                {
                    continue;
                }
                if ((near is null) || System.Math.Abs((t.Value.Item2 - surface)) < System.Math.Abs((near.Value - surface)))
                {
                    near = t.Value.Item2;
                }
            }
            return near;
        }
        double w = System.Math.Min(halfWidth, radius * 0.4);
        double? a = beside(-w);
        double? b = beside(w);
        double tilt = ((a is null) || (b is null)) ? 0.0 : System.Math.Atan2(a.Value - b.Value, 2L * w);
        tilt = D.Clamp((double)tilt, (-System.Math.PI) / 4L, System.Math.PI / 4L) * (1L - k * k * k);
        return new TreeNotch(entry: center + (v * surface), side: (v * System.Math.Cos(tilt)) + (across * System.Math.Sin(tilt)), radius: radius, depth: System.Math.Max(k, 0.2) * (surface - core), halfWidth: halfWidth);
    }

    public static double _area(DartList<Vector3> c)
    {
        var a = new Vector3(default(Vector3.CtorZero));
        for (long i = 1; i + 1 < c.Length; i++)
        {
            a = a + (c[i] - c[0]).Cross(c[i + 1] - c[0]);
        }
        return a.Length / 2L;
    }

    /// <summary>
    /// Entre qué distancias de [o] hacia [v] (horizontales) está el corte
    /// convexo [c], o null.
    /// </summary>
    public static (double, double)? _ray(DartList<Vector3> c, Vector3 o, Vector3 v)
    {
        var w = Vector3.Create(-v.Z, 0.0, v.X);
        double? lo = default;
        double? hi = default;
        for (long i = 0; i < c.Length; i++)
        {
            var a = c[i] - o;
            var b = c[D.Mod((i + 1), c.Length)] - o;
            double fa = a.Dot(w);
            double fb = b.Dot(w);
            if ((fa >= 0L) == (fb >= 0L))
            {
                continue;
            }
            double k = fa / (fa - fb);
            double t = a.Dot(v) * (1L - k) + b.Dot(v) * k;
            lo = (lo is null) ? t : System.Math.Min(lo.Value, t);
            hi = (hi is null) ? t : System.Math.Max(hi.Value, t);
        }
        return ((lo is null) || hi.Value <= 0L) ? ((double, double)?)(null) : ((double, double)?)((lo.Value, hi.Value));
    }

    /// <summary>La malla sin las mordidas [notches].</summary>
    public MeshArraysOfMeshArrays Carve(DartList<TreeNotch> notches)
    {
        var @out = new Out();
        foreach (var it18_ in _rest)
        {
            long t = it18_.Item1;
            @out.Copy(Mesh, t);
        }
        foreach ((long Face, TreeNotch Notch, long Piece, DartList<DartList<double>> Poly) f in _surface(notches))
        {
            var n = f.Notch;
            if (n is null)
            {
                @out.Polygon(f.Poly);
            }
            else
            {
                @out.Cap(D.Build(new DartList<Vector3>(), l19_ =>
                {
                    foreach (var v in f.Poly)
                    {
                        l19_.Add(Vector3.Create(v[0], v[1], v[2]));
                    }
                }), n._faces[f.Face].N, TreeCutter.WoodColor, tone: (Vector3 q) => n.Tone(f.Face, q));
            }
        }
        return @out.Build();
    }

    /// <summary>
    /// Lo que queda a la vista de la madera sin las mordidas: su corteza y las
    /// paredes de cada una, sin las astillas sueltas.
    /// </summary>
    public DartList<(long Face, TreeNotch Notch, long Piece, DartList<DartList<double>> Poly)> _surface(DartList<TreeNotch> notches)
    {
        DartList<(long Face, TreeNotch Notch, long Piece, DartList<DartList<double>> Poly)> whole = new DartList<(long Face, TreeNotch Notch, long Piece, DartList<DartList<double>> Poly)>();
        DartList<(long Face, TreeNotch Notch, long Piece, DartList<DartList<double>> Poly)> cut = new DartList<(long Face, TreeNotch Notch, long Piece, DartList<DartList<double>> Poly)>();
        for (long iLoop = 0; iLoop < _bark.Length; iLoop++)
        {
            long i = iLoop;
            var near = _near(_bark[i], notches);
            DartList<(long Face, TreeNotch Notch, long Piece, DartList<DartList<double>> Poly)> to = near.IsEmpty ? whole : cut;
            foreach (var poly in _left(_bark[i], near))
            {
                to.Add((Face: 0L, Notch: (TreeNotch)(null), Piece: i, Poly: poly));
            }
            _walls(_bark[i], near, (DartList<DartList<double>> poly, long k, TreeNotch n) => { to.Add((Face: k, Notch: n, Piece: i, Poly: poly)); });
        }
        whole.AddAll(notches.IsEmpty ? cut : _withoutChips(cut, notches));
        return whole;
    }

    /// <summary>
    /// [faces] sin las astillas: entre dos mordidas puede quedar un pedacito
    /// en el aire. Solo se quita lo que es una superficie cerrada entera (sus
    /// áreas orientadas suman cero), así que nunca abre un hueco, y chica
    /// ([chipSize] radios), lejos del suelo y fuera de los demás tramos.
    /// </summary>
    public DartList<(long Face, TreeNotch Notch, long Piece, DartList<DartList<double>> Poly)> _withoutChips(DartList<(long Face, TreeNotch Notch, long Piece, DartList<DartList<double>> Poly)> faces, DartList<TreeNotch> notches)
    {
        var up = DartList<long>.Generate(faces.Length, (long i) => i);
        long root(long i)
        {
            while (up[i] != i)
            {
                i = up[i] = up[up[i]];
            }
            return i;
        }
        // Los puntos, a 0,05 mm, en un entero (21 bits por eje).
        long cell(double v)
        {
            return D.Round((v * 2e4)) & 0x1fffff;
        }
        var at = new DartMap<long, long>();
        for (long i = 0; i < faces.Length; i++)
        {
            foreach (var v in faces[i].Poly)
            {
                long key = ((D.Shl(cell(v[0]), 42)) | (D.Shl(cell(v[1]), 21))) | cell(v[2]);
                long? j = at.Get(key);
                if (j is null)
                {
                    at[key] = i;
                }
                else if (j.Value != i)
                {
                    up[root(i)] = root(j.Value);
                }
            }
        }
        var groups = new DartMap<long, DartList<(long Face, TreeNotch Notch, long Piece, DartList<DartList<double>> Poly)>>();
        for (long i = 0; i < faces.Length; i++)
        {
            (groups[root(i)] ??= new DartList<(long Face, TreeNotch Notch, long Piece, DartList<DartList<double>> Poly)>()).Add(faces[i]);
        }
        if (groups.Length < 2)
        {
            return faces;
        }
        double limit = ((TreeNotch)(object)notches.First).Radius * ChipSize;
        return D.Build(new DartList<(long Face, TreeNotch Notch, long Piece, DartList<DartList<double>> Poly)>(), l20_ =>
        {
            foreach (var g in groups.Values)
            {
                if (!_isChip(g, limit))
                {
                    l20_.AddAll(g);
                }
            }
        });
    }

    public bool _isChip(DartList<(long Face, TreeNotch Notch, long Piece, DartList<DartList<double>> Poly)> g, double limit)
    {
        if (g.Length < 4)
        {
            return false;
        }
        var lo = Vector3.All(DartDouble.Infinity);
        var hi = -lo;
        var sum = new Vector3(default(Vector3.CtorZero));
        var mid = new Vector3(default(Vector3.CtorZero));
        double area = 0.0;
        long count = 0;
        foreach ((long Face, TreeNotch Notch, long Piece, DartList<DartList<double>> Poly) f in g)
        {
            var pts = D.Build(new DartList<Vector3>(), l21_ =>
            {
                foreach (var v in f.Poly)
                {
                    l21_.Add(Vector3.Create(v[0], v[1], v[2]));
                }
            });
            var a = new Vector3(default(Vector3.CtorZero));
            for (long i = 0; i < pts.Length; i++)
            {
                Vector3.Min(lo, pts[i], lo);
                Vector3.Max(hi, pts[i], hi);
                mid.Add(pts[i]);
                count++;
                if (i > 1)
                {
                    a.Add((pts[i - 1] - pts[0]).Cross(pts[i] - pts[0]));
                }
            }
            // Las paredes miran hacia donde estaba la mordida.
            var n = f.Notch;
            if ((n is not null) && a.Dot(n._faces[f.Face].N) < 0L)
            {
                a.Negate();
            }
            sum.Add(a);
            area += a.Length;
        }
        if (lo.Y < 0.02 || (hi - lo).Length > limit)
        {
            return false;
        }
        if (sum.Length > area * 1e-3)
        {
            return false;
        }
        mid.Scale((double)1 / count);
        var own = D.Build(new DartSet<long>(), l22_ =>
        {
            foreach ((long Face, TreeNotch Notch, long Piece, DartList<DartList<double>> Poly) f in g)
            {
                l22_.Add(f.Piece);
            }
        });
        for (long i = 0; i < _bark.Length; i++)
        {
            var p = _bark[i];
            if (own.Contains(i) || p.Lo > hi.Y || p.Hi < lo.Y)
            {
                continue;
            }
            if (p.Contains(mid))
            {
                return false;
            }
            foreach ((long Face, TreeNotch Notch, long Piece, DartList<DartList<double>> Poly) f in g)
            {
                foreach (var v in f.Poly)
                {
                    if (p.Contains(Vector3.Create(v[0], v[1], v[2])))
                    {
                        return false;
                    }
                }
            }
        }
        return true;
    }

    /// <summary>
    /// El árbol con las mordidas [notches] partido a la altura [y]: tocón,
    /// madera de arriba y copa.
    /// </summary>
    public (MeshArraysOfMeshArrays Leaves, MeshArraysOfMeshArrays Stump, MeshArraysOfMeshArrays Wood) Fell(DartList<TreeNotch> notches, double y)
    {
        var stump = new Out();
        var wood = new Out();
        var leaves = new Out();
        var up = new Plane(Vector3.Create(0.0, 1.0, 0.0), Vector3.Create(0.0, y, 0.0));
        var down = new Plane(Vector3.Create(0.0, -1.0, 0.0), Vector3.Create(0.0, y, 0.0));
        void halves(DartList<DartList<double>> poly, System.Action<Out, DartList<DartList<double>>> put)
        {
            var a = TreeCutter._clip(poly, up.AtV);
            if (_solid(a))
            {
                put(wood, a);
            }
            var b = TreeCutter._clip(poly, down.AtV);
            if (_solid(b))
            {
                put(stump, b);
            }
        }
        foreach (var it23_ in _rest)
        {
            long t = it23_.Item1;
            bool crown = it23_.Item2;
            // Las hojas se van enteras con la copa, aunque cuelguen debajo del
            // corte: el primer piso del pino quedaba flotando sobre el tocón.
            if (crown)
            {
                leaves.Copy(Mesh, t);
            }
            else
            {
                halves(D.Build(new DartList<DartList<double>>(), l24_ =>
                {
                    for (long k = 0; k < 3; k++)
                    {
                        l24_.Add(TreeCutter._vertex(Mesh, (long)Mesh.Indices[t * 3 + k]));
                    }
                }), (Out o, DartList<DartList<double>> q) => { o.Polygon(q); });
            }
        }
        DartList<DartList<Vector3>> tops = new DartList<DartList<Vector3>>();
        foreach ((long Face, TreeNotch Notch, long Piece, DartList<DartList<double>> Poly) f in _surface(notches))
        {
            var n = f.Notch;
            halves(f.Poly, (Out o, DartList<DartList<double>> q) =>
            {
                if (n is null)
                {
                    o.Polygon(q);
                }
                else
                {
                    o.Cap(D.Build(new DartList<Vector3>(), l25_ =>
                    {
                        foreach (var v in q)
                        {
                            l25_.Add(Vector3.Create(v[0], v[1], v[2]));
                        }
                    }), n._faces[f.Face].N, TreeCutter.WoodColor, tone: (Vector3 q2) => n.Tone(f.Face, q2));
                }
            });
        }
        foreach (var p in _bark)
        {
            if (p.Lo < y && p.Hi > y)
            {
                tops.AddAll(p.Section(up));
            }
        }
        // La cara del corte. El anillo de madera más oscura, solo en el tramo
        // más grueso; los demás que cruzan esa altura (la punta del tramo de
        // abajo, las raíces), un pelo adentro para no pelear con él.
        tops.Sort((DartList<Vector3> a, DartList<Vector3> b) => D.Compare(_area(b), _area(a)));
        for (long i = 0; i < tops.Length; i++)
        {
            var axis = tops[i].Fold(new Vector3(default(Vector3.CtorZero)), (System.Func<Vector3, Vector3, Vector3>)((Vector3 s, Vector3 p) => s + p)) / (double)tops[i].Length;
            var sink = Vector3.Create(0.0, (i == 0) ? 0.0 : 5e-4, 0.0);
            var whole = D.Build(new DartList<DartList<double>>(), l26_ =>
            {
                foreach (var q in tops[i])
                {
                    l26_.Add(DartList<double>.Of(new double[] { q.X, q.Y, q.Z }));
                }
            });
            foreach (var q in _minus(whole, notches))
            {
                var face = D.Build(new DartList<Vector3>(), l27_ =>
                {
                    foreach (var v in q)
                    {
                        l27_.Add(Vector3.Create(v[0], v[1], v[2]));
                    }
                });
                stump.Cap(D.Build(new DartList<Vector3>(), l28_ =>
                {
                    foreach (var v in face)
                    {
                        l28_.Add(v - sink);
                    }
                }), up.N, TreeCutter.WoodColor, ring: (i == 0) ? (Vector3)(TreeCutter.WoodRing) : (Vector3)(null), center: axis);
                wood.Cap(D.Build(new DartList<Vector3>(), l29_ =>
                {
                    foreach (var v in face)
                    {
                        l29_.Add(v + sink);
                    }
                }), down.N, TreeCutter.WoodColor);
            }
        }
        return D.Let<(MeshArraysOfMeshArrays, MeshArraysOfMeshArrays, MeshArraysOfMeshArrays), (MeshArraysOfMeshArrays Leaves, MeshArraysOfMeshArrays Stump, MeshArraysOfMeshArrays Wood)>((stump.Build(), wood.Build(), leaves.Build()), static r_ => (Leaves: r_.Item3, Stump: r_.Item1, Wood: r_.Item2));
    }

    /// <summary>Las mordidas que tocan el tramo [p] (las demás no le quitan nada).</summary>
    public static DartList<TreeNotch> _near(TreeCutPiece p, DartList<TreeNotch> notches)
    {
        return D.Build(new DartList<TreeNotch>(), l30_ =>
        {
            foreach (var n in notches)
            {
                if (n.Lo < p.Hi && n.Hi > p.Lo && n._faces.Every((Plane f) => p.Points.Any((Vector3 q) => f.At(q) > _eps)))
                {
                    l30_.Add(n);
                }
            }
        });
    }

    /// <summary>La corteza de [p] que queda fuera de las mordidas [near].</summary>
    public static DartList<DartList<DartList<double>>> _left(TreeCutPiece p, DartList<TreeNotch> near)
    {
        return D.Build(new DartList<DartList<DartList<double>>>(), l31_ =>
        {
            foreach (var tri in p.Tris)
            {
                l31_.AddAll(_minus(tri, near));
            }
            foreach (var tri in p.Lids)
            {
                l31_.AddAll(_minus(tri, near));
            }
        });
    }

    /// <summary>
    /// Las paredes que cada mordida de [near] deja en [p]: el corte del tubo
    /// por cada cara, dentro de la mordida y fuera de las demás.
    /// </summary>
    public static void _walls(TreeCutPiece p, DartList<TreeNotch> near, System.Action<DartList<DartList<double>>, long, TreeNotch> put)
    {
        foreach (var n in near)
        {
            var others = D.Build(new DartList<TreeNotch>(), l32_ =>
            {
                foreach (var o in near)
                {
                    if (!D.Identical(o, n))
                    {
                        l32_.Add(o);
                    }
                }
            });
            for (long k = 0; k < n._faces.Length; k++)
            {
                foreach (var c in p.Section(n._faces[k]))
                {
                    var poly = D.Build(new DartList<DartList<double>>(), l33_ =>
                    {
                        foreach (var q in c)
                        {
                            l33_.Add(DartList<double>.Of(new double[] { q.X, q.Y, q.Z }));
                        }
                    });
                    for (long j = 0; j < n._faces.Length && poly.Length >= 3; j++)
                    {
                        if (j != k)
                        {
                            poly = TreeCutter._clip(poly, n._faces[j].AtV);
                        }
                    }
                    if (!_solid(poly))
                    {
                        continue;
                    }
                    foreach (var q in _minus(poly, others))
                    {
                        put(q, k, n);
                    }
                }
            }
        }
    }

    /// <summary>
    /// El polígono convexo [poly] menos las mordidas, en polígonos convexos.
    /// El que ninguna toca sale entero, sin partir.
    /// </summary>
    public static DartList<DartList<DartList<double>>> _minus(DartList<DartList<double>> poly, DartList<TreeNotch> notches)
    {
        var left = DartList<DartList<DartList<double>>>.Of(new DartList<DartList<double>>[] { poly });
        foreach (var n in notches)
        {
            DartList<DartList<DartList<double>>> next = new DartList<DartList<DartList<double>>>();
            foreach (var q in left)
            {
                if (_apart(q, n))
                {
                    next.Add(q);
                    continue;
                }
                DartList<DartList<DartList<double>>> parts = new DartList<DartList<DartList<double>>>();
                var inside = q;
                foreach (var f in n._faces)
                {
                    double lo = DartDouble.Infinity;
                    double hi = -DartDouble.Infinity;
                    foreach (var v in inside)
                    {
                        double d = f.AtV(v);
                        lo = System.Math.Min(lo, d);
                        hi = System.Math.Max(hi, d);
                    }
                    if (lo >= (-_eps))
                    {
                        continue;
                    }
                    if (hi <= _eps)
                    {
                        inside = new DartList<DartList<double>>();
                        break;
                    }
                    var (@out, rest) = TreeCutter._split(inside, f);
                    if (_solid(@out))
                    {
                        parts.Add(@out);
                    }
                    inside = rest;
                }
                if (_solid(inside))
                {
                    next.AddAll(parts);
                }
                else
                {
                    next.Add(q);
                }
            }
            left = next;
        }
        return left;
    }

    /// <summary>Si alguna cara de la mordida deja todo [q] afuera.</summary>
    public static bool _apart(DartList<DartList<double>> q, TreeNotch n)
    {
        foreach (var f in n._faces)
        {
            bool @out = true;
            foreach (var v in q)
            {
                if (f.AtV(v) > _eps)
                {
                    @out = false;
                    break;
                }
            }
            if (@out)
            {
                return true;
            }
        }
        return false;
    }

    /// <summary>Un polígono con algo de área (no una línea).</summary>
    public static bool _solid(DartList<DartList<double>> q)
    {
        if (q.Length < 3)
        {
            return false;
        }
        double x = 0.0;
        double y = 0.0;
        double z = 0.0;
        var o = q[0];
        for (long i = 1; i + 1 < q.Length; i++)
        {
            var a = q[i];
            var b = q[i + 1];
            double ax = a[0] - o[0];
            double ay = a[1] - o[1];
            double az = a[2] - o[2];
            double bx = b[0] - o[0];
            double by = b[1] - o[1];
            double bz = b[2] - o[2];
            x += ay * bz - az * by;
            y += az * bx - ax * bz;
            z += ax * by - ay * bx;
        }
        return x * x + y * y + z * z > 1e-16;
    }
}

/// <summary>El árbol repartido por [TreeCutter.split].</summary>
public partial class TreeSplit
{
    /// <summary>Entre qué alturas del filo sirve la franja, y su margen.</summary>
    public readonly double Y;
    /// <summary>Entre qué alturas del filo sirve la franja, y su margen.</summary>
    public readonly double Top;
    /// <summary>Entre qué alturas del filo sirve la franja, y su margen.</summary>
    public readonly double Half;
    public readonly MeshArraysOfMeshArrays Band;
    public readonly MeshArraysOfMeshArrays Below;
    public readonly MeshArraysOfMeshArrays AboveWood;
    public readonly MeshArraysOfMeshArrays Leaves;

    public TreeSplit(double y, double top, double half, MeshArraysOfMeshArrays band, MeshArraysOfMeshArrays below, MeshArraysOfMeshArrays aboveWood, MeshArraysOfMeshArrays leaves)
    {
        this.Y = y;
        this.Top = top;
        this.Half = half;
        this.Band = band;
        this.Below = below;
        this.AboveWood = aboveWood;
        this.Leaves = leaves;
    }

    /// <summary>
    /// Si un golpe a la altura [h] cae en la franja (si no, se reparte de
    /// nuevo).
    /// </summary>
    public bool Covers(double h)
    {
        return h >= Y - 1e-6 && h <= Top + 1e-6;
    }
}

/// <summary>Junta polígonos (con atributos) y tapas en una malla.</summary>
public partial class Out
{
    public readonly DartList<double> Pos = new DartList<double>();
    public readonly DartList<double> Nor = new DartList<double>();
    public readonly DartList<double> Col = new DartList<double>();
    public readonly DartList<double> Uv = new DartList<double>();
    public readonly DartList<long> Idx = new DartList<long>();
    public readonly DartMap<long, long> _from = new DartMap<long, long>();

    /// <summary>
    /// El triángulo [t] de [m] tal cual, compartiendo sus vértices (siempre
    /// de la misma malla).
    /// </summary>
    public void Copy(MeshArraysOfMeshArrays m, long t)
    {
        for (long k = 0; k < 3; k++)
        {
            long i = (long)m.Indices[t * 3 + k];
            Idx.Add(_from.PutIfAbsent(i, () =>
            {
                var v = TreeCutter._vertex(m, i);
                Pos.AddAll(v.GetRange(0L, 3L));
                Nor.AddAll(v.GetRange(3L, 6L));
                Col.AddAll(v.GetRange(6L, 10L));
                Uv.AddAll(v.GetRange(10L, 12L));
                return (D.DivInt(Pos.Length, 3)) - 1;
            }));
        }
    }

    public void Polygon(DartList<DartList<double>> poly)
    {
        long @base = D.DivInt(Pos.Length, 3);
        foreach (var v in poly)
        {
            double l2 = v[3] * v[3] + v[4] * v[4] + v[5] * v[5];
            double k = (l2 > 1e-20) ? 1L / System.Math.Sqrt(l2) : 1.0;
            var o34_ = Pos;
            o34_.Add(v[0]);
            o34_.Add(v[1]);
            o34_.Add(v[2]);
            var o35_ = Nor;
            o35_.Add(v[3] * k);
            o35_.Add(v[4] * k);
            o35_.Add(v[5] * k);
            var o36_ = Col;
            o36_.Add(v[6]);
            o36_.Add(v[7]);
            o36_.Add(v[8]);
            o36_.Add(v[9]);
            var o37_ = Uv;
            o37_.Add(v[10]);
            o37_.Add(v[11]);
        }
        for (long i = 1; i + 1 < poly.Length; i++)
        {
            var o38_ = Idx;
            o38_.Add(@base);
            o38_.Add(@base + i);
            o38_.Add(@base + i + 1);
        }
    }

    /// <summary>
    /// Una tapa plana de madera (color liso) con normal [n]: el polígono
    /// [face] en el orden que tenga, girado para mirar hacia [n]. Con
    /// [ring], un anillo más oscuro a media distancia del centro.
    /// </summary>
    public void Cap(DartList<Vector3> face, Vector3 n, Vector3 color, Vector3 ring = null, Vector3 center = null, System.Func<Vector3, double> tone = null)
    {
        if (face.Length < 3)
        {
            return;
        }
        var poly = face;
        // Antihoraria vista desde [n].
        double cx = 0.0;
        double cy = 0.0;
        double cz = 0.0;
        foreach (var p in poly)
        {
            cx += p.X;
            cy += p.Y;
            cz += p.Z;
        }
        var c = Vector3.Create(cx, cy, cz);
        c.Scale((double)1 / poly.Length);
        var o0 = poly[0];
        double turn = 0.0;
        for (long i = 1; i + 1 < poly.Length; i++)
        {
            var a = poly[i];
            var b = poly[i + 1];
            double ax = a.X - o0.X;
            double ay = a.Y - o0.Y;
            double az = a.Z - o0.Z;
            double bx = b.X - o0.X;
            double by = b.Y - o0.Y;
            double bz = b.Z - o0.Z;
            turn += (ay * bz - az * by) * n.X + (az * bx - ax * bz) * n.Y + (ax * by - ay * bx) * n.Z;
        }
        if (turn < 0L)
        {
            poly = poly.Reversed.ToList();
        }
        long @base = D.DivInt(Pos.Length, 3);
        void put(Vector3 p, Vector3 rgb)
        {
            double k2 = (tone is { } t39_ ? t39_(p) : default(double?)) ?? 1.0;
            var o40_ = Pos;
            o40_.Add(p.X);
            o40_.Add(p.Y);
            o40_.Add(p.Z);
            var o41_ = Nor;
            o41_.Add(n.X);
            o41_.Add(n.Y);
            o41_.Add(n.Z);
            var o42_ = Col;
            o42_.Add(rgb.X * k2);
            o42_.Add(rgb.Y * k2);
            o42_.Add(rgb.Z * k2);
            o42_.Add(SurfaceMark.CutWood);
            var o43_ = Uv;
            o43_.Add(0.0);
            o43_.Add(0.0);
        }
        // El anillo, solo en la pieza que tiene el eje adentro (el fuste).
        if ((ring is not null) && (center is not null))
        {
            for (long i = 0; i < poly.Length; i++)
            {
                var a = poly[i];
                var b = poly[D.Mod((i + 1), poly.Length)];
                if ((b - a).Cross(center - a).Dot(n) < 0L)
                {
                    ring = null;
                    break;
                }
            }
        }
        if ((ring is null) && (tone is not null) && poly.Length > 4)
        {
            // Con tono, en abanico desde el centro: el degradé hacia la arista
            // no depende de qué vértice abre el abanico.
            put(c, color);
            long k2 = poly.Length;
            foreach (var p in poly)
            {
                put(p, color);
            }
            for (long i = 0; i < k2; i++)
            {
                Idx.AddAll(DartList<long>.Of(new long[] { @base, @base + 1 + i, @base + 1 + (D.Mod((i + 1), k2)) }));
            }
            return;
        }
        if (ring is null)
        {
            foreach (var p in poly)
            {
                put(p, color);
            }
            for (long i = 1; i + 1 < poly.Length; i++)
            {
                Idx.AddAll(DartList<long>.Of(new long[] { @base, @base + i, @base + i + 1 }));
            }
            return;
        }
        // Centro claro, anillo oscuro y borde claro: tres coronas (alrededor
        // de [center], el del tronco, si es un gajo del abanico).
        var o = center ?? c;
        put(o, color);
        long k = poly.Length;
        foreach (double f in DartList<double>.Unmodifiable(new double[] { 0.45, 0.6, 1.0 }))
        {
            foreach (var p in poly)
            {
                put(o + ((p - o) * f), (f == 0.6) ? ring : color);
            }
        }
        for (long i = 0; i < k; i++)
        {
            long j = D.Mod((i + 1), k);
            Idx.AddAll(DartList<long>.Of(new long[] { @base, @base + 1 + i, @base + 1 + j }));
            for (long r = 0; r < 2; r++)
            {
                long a = @base + 1 + r * k;
                long b = a + k;
                Idx.AddAll(DartList<long>.Of(new long[] { a + i, b + i, b + j, a + i, b + j, a + j }));
            }
        }
    }

    public MeshArraysOfMeshArrays Build()
    {
        return new MeshArraysOfMeshArrays(DartTyped.Float32ListFromList(Pos), DartTyped.Float32ListFromList(Nor), DartTyped.Float32ListFromList(Col), DartTyped.Float32ListFromList(Uv), DartTyped.Uint32ListFromList(Idx));
    }
}
