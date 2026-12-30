// Traducido de features/villages/data/smoke_mesh.dart.
#nullable disable
namespace Worldloom.Features.Villages.Data;


/// <summary>
/// Bocanada de humo y punto de luz lejano (`aldeas_y_liga.md` §14.5):
/// mallas de radio 1 para una `InstancedMesh` cada una. Facetadas, como
/// todo el mundo.
/// </summary>
public partial class SmokeMesh
{

    /// <summary>
    /// Icosaedro (20 caras), barato: blanco cálido arriba y gris azulado
    /// abajo (el sol dorado y la sombra azul de las nubes). Se dibuja chico
    /// y translúcido.
    /// </summary>
    public static VillageMesh Puff()
    {
        var tris = _icosphere(0L);
        var top = DartList<double>.Unmodifiable(new double[] { 1.0, 0.97, 0.9 });
        var bottom = DartList<double>.Unmodifiable(new double[] { 0.62, 0.68, 0.8 });
        return _faceted(tris, (double y) =>
        {
            double t = D.Clamp((double)(y * 0.5 + 0.5), 0.0, 1.0);
            return D.Build(new DartList<double>(), l1_ =>
            {
                for (long i = 0; i < 3; i++)
                {
                    l1_.Add(bottom[i] + (top[i] - bottom[i]) * t);
                }
            });
        });
    }

    /// <summary>Octaedro blanco (8 caras): la luz de una casa, vista de lejos.</summary>
    public static VillageMesh Light()
    {
        return _faceted(_icosphere(0L, octa: true), (double _1) => { return DartList<double>.Unmodifiable(new double[] { 1.0, 1.0, 1.0 }); });
    }

    public static DartList<DartList<Vector3>> _icosphere(long subdiv, bool octa = false)
    {
        DartList<DartList<Vector3>> tris = default;
        if (octa)
        {
            var p = DartList<Vector3>.Of(new Vector3[]
            {
                Vector3.Create(1.0, 0.0, 0.0),
                Vector3.Create(-1.0, 0.0, 0.0),
                Vector3.Create(0.0, 1.0, 0.0),
                Vector3.Create(0.0, -1.0, 0.0),
                Vector3.Create(0.0, 0.0, 1.0),
                Vector3.Create(0.0, 0.0, -1.0),
            });
            tris = D.Build(new DartList<DartList<Vector3>>(), l2_ =>
            {
                foreach (long y in DartList<long>.Of(new long[] { 2L, 3L }))
                {
                    foreach (var it3_ in DartList<(long, long)>.Of(new (long, long)[] { (0L, 4L), (4L, 1L), (1L, 5L), (5L, 0L) }))
                    {
                        long a = it3_.Item1;
                        long b = it3_.Item2;
                        l2_.Add(DartList<Vector3>.Of(new Vector3[] { p[y], p[a], p[b] }));
                    }
                }
            });
        }
        else
        {
            double t = (1L + System.Math.Sqrt(5L)) / 2L;
            var v = DartList<Vector3>.Of(new Vector3[]
            {
                Vector3.Create(-1.0, t, 0.0),
                Vector3.Create(1.0, t, 0.0),
                Vector3.Create(-1.0, -t, 0.0),
                Vector3.Create(1.0, -t, 0.0),
                Vector3.Create(0.0, -1.0, t),
                Vector3.Create(0.0, 1.0, t),
                Vector3.Create(0.0, -1.0, -t),
                Vector3.Create(0.0, 1.0, -t),
                Vector3.Create(t, 0.0, -1.0),
                Vector3.Create(t, 0.0, 1.0),
                Vector3.Create(-t, 0.0, -1.0),
                Vector3.Create(-t, 0.0, 1.0),
            });
            v.ForEach((Vector3 e) => { e.Normalize(); });
            var f = DartList<DartList<long>>.Unmodifiable(new DartList<long>[]
            {
                DartList<long>.Unmodifiable(new long[] { 0L, 11L, 5L }),
                DartList<long>.Unmodifiable(new long[] { 0L, 5L, 1L }),
                DartList<long>.Unmodifiable(new long[] { 0L, 1L, 7L }),
                DartList<long>.Unmodifiable(new long[] { 0L, 7L, 10L }),
                DartList<long>.Unmodifiable(new long[] { 0L, 10L, 11L }),
                DartList<long>.Unmodifiable(new long[] { 1L, 5L, 9L }),
                DartList<long>.Unmodifiable(new long[] { 5L, 11L, 4L }),
                DartList<long>.Unmodifiable(new long[] { 11L, 10L, 2L }),
                DartList<long>.Unmodifiable(new long[] { 10L, 7L, 6L }),
                DartList<long>.Unmodifiable(new long[] { 7L, 1L, 8L }),
                DartList<long>.Unmodifiable(new long[] { 3L, 9L, 4L }),
                DartList<long>.Unmodifiable(new long[] { 3L, 4L, 2L }),
                DartList<long>.Unmodifiable(new long[] { 3L, 2L, 6L }),
                DartList<long>.Unmodifiable(new long[] { 3L, 6L, 8L }),
                DartList<long>.Unmodifiable(new long[] { 3L, 8L, 9L }),
                DartList<long>.Unmodifiable(new long[] { 4L, 9L, 5L }),
                DartList<long>.Unmodifiable(new long[] { 2L, 4L, 11L }),
                DartList<long>.Unmodifiable(new long[] { 6L, 2L, 10L }),
                DartList<long>.Unmodifiable(new long[] { 8L, 6L, 7L }),
                DartList<long>.Unmodifiable(new long[] { 9L, 8L, 1L }),
            });
            tris = D.Build(new DartList<DartList<Vector3>>(), l4_ =>
            {
                foreach (var i in f)
                {
                    l4_.Add(DartList<Vector3>.Of(new Vector3[] { v[i[0]], v[i[1]], v[i[2]] }));
                }
            });
        }
        for (long s = 0; s < subdiv; s++)
        {
            DartList<DartList<Vector3>> next = new DartList<DartList<Vector3>>();
            foreach (var t in tris)
            {
                var ab = ((t[0] + t[1]) * 0.5);
                ab.Normalize();
                var bc = ((t[1] + t[2]) * 0.5);
                bc.Normalize();
                var ca = ((t[2] + t[0]) * 0.5);
                ca.Normalize();
                next.Add(DartList<Vector3>.Of(new Vector3[] { t[0], ab, ca }));
                next.Add(DartList<Vector3>.Of(new Vector3[] { t[1], bc, ab }));
                next.Add(DartList<Vector3>.Of(new Vector3[] { t[2], ca, bc }));
                next.Add(DartList<Vector3>.Of(new Vector3[] { ab, bc, ca }));
            }
            tris = next;
        }
        return tris;
    }

    public static VillageMesh _faceted(DartList<DartList<Vector3>> tris, System.Func<double, DartList<double>> color)
    {
        DartList<double> pos = new DartList<double>();
        DartList<double> nor = new DartList<double>();
        DartList<double> col = new DartList<double>();
        DartList<long> idx = new DartList<long>();
        foreach (var t in tris)
        {
            var a = t[0];
            var b = t[1];
            var c = t[2];
            var n = (b - a).Cross(c - a);
            n.Normalize();
            var mid = (a + b + c) / 3.0;
            if (n.Dot(mid) < 0L)
            {
                var tmp = b;
                b = c;
                c = tmp;
                n.Negate();
            }
            var k = color(mid.Y);
            long first = D.DivInt(pos.Length, 3);
            foreach (var p in DartList<Vector3>.Of(new Vector3[] { a, b, c }))
            {
                pos.AddAll(DartList<double>.Of(new double[] { p.X, p.Y, p.Z }));
                nor.AddAll(DartList<double>.Of(new double[] { n.X, n.Y, n.Z }));
                col.AddAll(DartList<double>.Of(new double[] { k[0], k[1], k[2], 1.0 }));
            }
            idx.AddAll(DartList<long>.Of(new long[] { first, first + 1, first + 2 }));
        }
        return new VillageMesh(positions: DartTyped.Float32ListFromList(pos), normals: DartTyped.Float32ListFromList(nor), colors: DartTyped.Float32ListFromList(col), uvs: new float[(D.DivInt(pos.Length, 3)) * 2], indices: DartTyped.Uint32ListFromList(idx));
    }
}
