// Traducido de features/villages/data/person_mesh.dart.
#nullable disable
namespace Worldloom.Features.Villages.Data;


/// <summary>
/// El aldeano de una pieza (`aldeas_y_liga.md` §10), en su marco propio:
/// +Y arriba, +Z al frente, pies en y = 0, ~0,21 u de alto. Dos mallas
/// para dos `InstancedMesh`: el cuerpo (blanco, se tiñe con el color de
/// cada instancia: la ropa) y la cabeza con el sombrero (sus colores).
/// </summary>
public partial class PersonMesh
{
    public const double Height = 0.21;

    public static (VillageMesh, VillageMesh) Build()
    {
        var body = new Faceted();
        var head = new Faceted();
        var cloth = DartList<double>.Unmodifiable(new double[] { 1.0, 1.0, 1.0 });
        var boots = DartList<double>.Unmodifiable(new double[] { 0.35, 0.3, 0.28 });
        // Piernas.
        foreach (double x in DartList<double>.Of(new double[] { -0.016, 0.016 }))
        {
            body.Prism(Vector3.Create(x, 0.0, 0.0), 0.012, 0.012, 0.0, 0.07, 5L, boots);
        }
        // Túnica: más ancha abajo.
        body.Frustum(Vector3.Create(0.0, 0.0, 0.0), 0.042, 0.03, 0.06, 0.14, 7L, cloth);
        // Brazos.
        foreach (double x in DartList<double>.Of(new double[] { -0.04, 0.04 }))
        {
            body.Prism(Vector3.Create(x, 0.0, 0.004), 0.009, 0.009, 0.085, 0.135, 4L, cloth);
        }
        // Cabeza y sombrero (o pelo).
        var skin = DartList<double>.Unmodifiable(new double[] { 0.86, 0.66, 0.5 });
        var hat = DartList<double>.Unmodifiable(new double[] { 0.3, 0.22, 0.16 });
        head.Frustum(Vector3.Create(0.0, 0.0, 0.0), 0.022, 0.026, 0.14, 0.165, 7L, skin);
        head.Frustum(Vector3.Create(0.0, 0.0, 0.0), 0.026, 0.018, 0.165, 0.185, 7L, skin);
        head.Frustum(Vector3.Create(0.0, 0.0, 0.0), 0.044, 0.02, 0.18, 0.2, 8L, hat);
        head.Frustum(Vector3.Create(0.0, 0.0, 0.0), 0.02, 0.004, 0.2, 0.215, 8L, hat);
        // Ojos (dos puntitos al frente).
        foreach (double x in DartList<double>.Of(new double[] { -0.009, 0.009 }))
        {
            head.Prism(Vector3.Create(x, 0.0, 0.024), 0.003, 0.002, 0.162, 0.168, 4L, DartList<double>.Unmodifiable(new double[] { 0.08, 0.06, 0.05 }));
        }
        return (body.Finish(), head.Finish());
    }

    /// <summary>
    /// El hacha en la mano (`progresion_y_automatizacion.md` §4.1): el mango
    /// (sus colores) y la cabeza (blanca: se tiñe con el tier). Marco de la
    /// mano: el puño en el origen, el mango hacia +Y y el filo hacia +Z.
    /// </summary>
    public static (VillageMesh, VillageMesh) Axe()
    {
        var handle = new Faceted();
        var head = new Faceted();
        handle.Prism(Vector3.Create(0.0, 0.0, 0.0), 0.004, 0.004, -0.012, 0.075, 5L, DartList<double>.Unmodifiable(new double[] { 0.42, 0.27, 0.14 }));
        // La cabeza: una cuña chata hacia el frente.
        head.Prism(Vector3.Create(0.0, 0.0, 0.01), 0.006, 0.018, 0.054, 0.082, 4L, DartList<double>.Unmodifiable(new double[] { 1.0, 1.0, 1.0 }));
        head.Frustum(Vector3.Create(0.0, 0.0, 0.026), 0.007, 0.007, 0.05, 0.086, 4L, DartList<double>.Unmodifiable(new double[] { 0.92, 0.92, 0.92 }));
        return (handle.Finish(), head.Finish());
    }
}

public partial class Faceted
{
    public readonly DartList<double> _pos = new DartList<double>();
    public readonly DartList<double> _nor = new DartList<double>();
    public readonly DartList<double> _col = new DartList<double>();
    public readonly DartList<double> _uv = new DartList<double>();
    public readonly DartList<long> _idx = new DartList<long>();

    public void _face(DartList<Vector3> pts, Vector3 outward, DartList<double> c)
    {
        var n = (pts[1] - pts[0]).Cross(pts[2] - pts[0]);
        if (n.Length2 < 1e-16)
        {
            return;
        }
        n.Normalize();
        var order = pts;
        if (n.Dot(outward) < 0L)
        {
            order = pts.Reversed.ToList();
            n.Negate();
        }
        long first = D.DivInt(_pos.Length, 3);
        foreach (var p in order)
        {
            _pos.AddAll(DartList<double>.Of(new double[] { p.X, p.Y, p.Z }));
            _nor.AddAll(DartList<double>.Of(new double[] { n.X, n.Y, n.Z }));
            _col.AddAll(DartList<double>.Of(new double[] { c[0], c[1], c[2], 1.0 }));
            _uv.AddAll(DartList<double>.Of(new double[] { 0.0, 0.0 }));
        }
        for (long k = 1; k < order.Length - 1; k++)
        {
            _idx.AddAll(DartList<long>.Of(new long[] { first, first + k, first + k + 1 }));
        }
    }

    /// <summary>Tronco de cono de [sides] lados, con tapa arriba.</summary>
    public void Frustum(Vector3 c, double r0, double r1, double y0, double y1, long sides, DartList<double> col)
    {
        for (long k = 0; k < sides; k++)
        {
            double a0 = ((double)k / sides) * System.Math.PI * 2L;
            double a1 = ((double)(k + 1) / sides) * System.Math.PI * 2L;
            Vector3 p(double r, double a, double y)
            {
                return Vector3.Create(c.X + System.Math.Sin(a) * r, y, c.Z + System.Math.Cos(a) * r);
            }
            double mid = (a0 + a1) / 2L;
            _face(DartList<Vector3>.Of(new Vector3[] { p(r0, a0, y0), p(r0, a1, y0), p(r1, a1, y1), p(r1, a0, y1) }), Vector3.Create(System.Math.Sin(mid), 0.2, System.Math.Cos(mid)), col);
            _face(DartList<Vector3>.Of(new Vector3[] { p(r1, a0, y1), p(r1, a1, y1), Vector3.Create(c.X, y1, c.Z) }), Vector3.Create(0.0, 1.0, 0.0), col);
        }
    }

    /// <summary>Prisma recto de [sides] lados (piernas, brazos).</summary>
    public void Prism(Vector3 c, double rx, double rz, double y0, double y1, long sides, DartList<double> col)
    {
        for (long k = 0; k < sides; k++)
        {
            double a0 = ((double)k / sides) * System.Math.PI * 2L;
            double a1 = ((double)(k + 1) / sides) * System.Math.PI * 2L;
            Vector3 p(double a, double y)
            {
                return Vector3.Create(c.X + System.Math.Sin(a) * rx, y, c.Z + System.Math.Cos(a) * rz);
            }
            double mid = (a0 + a1) / 2L;
            _face(DartList<Vector3>.Of(new Vector3[] { p(a0, y0), p(a1, y0), p(a1, y1), p(a0, y1) }), Vector3.Create(System.Math.Sin(mid), 0.0, System.Math.Cos(mid)), col);
        }
    }

    public VillageMesh Finish()
    {
        return new VillageMesh(positions: DartTyped.Float32ListFromList(_pos), normals: DartTyped.Float32ListFromList(_nor), colors: DartTyped.Float32ListFromList(_col), uvs: DartTyped.Float32ListFromList(_uv), indices: DartTyped.Uint32ListFromList(_idx));
    }
}
