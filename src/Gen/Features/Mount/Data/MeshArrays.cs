// Traducido de features/mount/data/mesh_arrays.dart.
#nullable disable
namespace Worldloom.Features.Mount.Data;


/// <summary>
/// Arma una malla facetada (cada triángulo con su normal) con color por
/// vértice, como arreglos planos: sin motor gráfico, para probarse y
/// construirse donde sea.
/// </summary>
public partial class MeshArrays
{
    public readonly DartList<double> _p = new DartList<double>();
    public readonly DartList<double> _n = new DartList<double>();
    public readonly DartList<double> _c = new DartList<double>();
    public readonly DartList<long> _i = new DartList<long>();

    public long TriangleCount
    {
        get => D.DivInt(_i.Length, 3);
    }

    /// <summary>El color medio de sus vértices.</summary>
    public Vector3 MeanColor()
    {
        double r = 0, g = 0, b = 0, n = System.Math.Max(1, _c.Length / 4);
        for (long k = 0; k + 3 < _c.Length; k += 4) { r += _c[k]; g += _c[k + 1]; b += _c[k + 2]; }
        return Vector3.Create(r / n, g / n, b / n);
    }

    /// <summary>La Y más alta de la malla (0 si está vacía).</summary>
    public double MaxY
    {
        get
        {
            double m = 0.0;
            for (long k = 1; k < _p.Length; k += 3L)
            {
                if (_p[k] > m)
                {
                    m = _p[k];
                }
            }
            return m;
        }
    }

    /// <summary>Un triángulo (a, b, c en sentido antihorario visto desde afuera).</summary>
    public void Tri(Vector3 a, Vector3 b, Vector3 c, Vector3 ca, Vector3 cb, Vector3 cc)
    {
        var n = (b - a).Cross(c - a);
        if (n.Length2 < 1e-14)
        {
            return;
        }
        n.Normalize();
        long @base = D.DivInt(_p.Length, 3);
        foreach (var it1_ in DartList<(Vector3, Vector3)>.Of(new (Vector3, Vector3)[] { (a, ca), (b, cb), (c, cc) }))
        {
            var v = it1_.Item1;
            var col = it1_.Item2;
            _p.AddAll(DartList<double>.Of(new double[] { v.X, v.Y, v.Z }));
            _n.AddAll(DartList<double>.Of(new double[] { n.X, n.Y, n.Z }));
            _c.AddAll(DartList<double>.Of(new double[] { col.X, col.Y, col.Z, 1.0 }));
        }
        _i.AddAll(DartList<long>.Of(new long[] { @base, @base + 1, @base + 2 }));
    }

    /// <summary>Triángulo por las dos caras (plumas finas).</summary>
    public void Tri2(Vector3 a, Vector3 b, Vector3 c, Vector3 ca, Vector3 cb, Vector3 cc)
    {
        Tri(a, b, c, ca, cb, cc);
        Tri(a, c, b, ca * 0.8, cc * 0.8, cb * 0.8);
    }

    /// <summary>Agrega otra malla movida por [transform].</summary>
    public void AddAll(MeshArrays o, Matrix4 transform = null)
    {
        long @base = D.DivInt(_p.Length, 3);
        var m = transform ?? Matrix4.Identity();
        var rot = m.GetRotation();
        for (long k = 0; k < o._p.Length; k += 3L)
        {
            var v = m.Transformed3(Vector3.Create(o._p[k], o._p[k + 1], o._p[k + 2]));
            var n = rot.Transformed(Vector3.Create(o._n[k], o._n[k + 1], o._n[k + 2]));
            n.Normalize();
            _p.AddAll(DartList<double>.Of(new double[] { v.X, v.Y, v.Z }));
            _n.AddAll(DartList<double>.Of(new double[] { n.X, n.Y, n.Z }));
        }
        _c.AddAll(o._c);
        _i.AddAll(o._i.Map((long i) => i + @base));
    }

    public float[] Positions
    {
        get => DartTyped.Float32ListFromList(_p);
    }

    public float[] Normals
    {
        get => DartTyped.Float32ListFromList(_n);
    }

    public float[] Colors
    {
        get => DartTyped.Float32ListFromList(_c);
    }

    public uint[] Indices
    {
        get => DartTyped.Uint32ListFromList(_i);
    }

    public Aabb3 Bounds
    {
        get
        {
            if (_p.IsEmpty)
            {
                return new Aabb3();
            }
            var min = Vector3.All(DartDouble.Infinity);
            var max = -min;
            for (long k = 0; k < _p.Length; k += 3L)
            {
                var v = Vector3.Create(_p[k], _p[k + 1], _p[k + 2]);
                Vector3.Min(min, v, min);
                Vector3.Max(max, v, max);
            }
            return new Aabb3(default(Aabb3.CtorMinMax), min, max);
        }
    }
}
