// Traducido de features/colossi/data/titan_stone_mesh.dart.
#nullable disable
namespace Worldloom.Features.Colossi.Data;


/// <summary>
/// La piedra del lomo (`colosales.md` §11.2): un menhir facetado de seis
/// caras, ~3,5 u de alto, un poco torcido, y sus runas aparte (la malla
/// que brilla). Pie en el origen, arriba +y, la cara de las runas hacia +z.
/// Sin motor gráfico.
/// </summary>
public static partial class TitanStoneMesh
{
    public const double Height = 3.5;
    public const double Radius = 0.75;

    public static (VillageMesh Runes, VillageMesh Stone) Build()
    {
        var stone = new Arrays();
        var runes = new Arrays();
        const long sides = 6;
        var rng = new DartRandom(11L);
        // Anillos: pie, medio y punta (se angosta y se tuerce apenas).
        DartList<DartList<Vector3>> rings = new DartList<DartList<Vector3>>();
        foreach (var it1_ in DartList<(double, double, double)>.Of(new (double, double, double)[]
        {
            (-0.4, Radius * 1.05, 0.0),
            (Height * 0.55, Radius * 0.88, 0.08),
            (Height * 0.92, Radius * 0.55, 0.15),
        }))
        {
            double h = it1_.Item1;
            double r = it1_.Item2;
            double twist = it1_.Item3;
            rings.Add(D.Build(new DartList<Vector3>(), l2_ =>
            {
                for (long k = 0; k < sides; k++)
                {
                    l2_.Add(Vector3.Create(System.Math.Cos(((double)k / sides) * 2L * System.Math.PI + twist) * r * (0.9 + rng.NextDouble() * 0.2), h, System.Math.Sin(((double)k / sides) * 2L * System.Math.PI + twist) * r * (0.9 + rng.NextDouble() * 0.2)));
                }
            }));
        }
        var tip = Vector3.Create(0.05, Height, -0.04);
        var grey = Vector3.Create(0.5, 0.5, 0.47);
        var dark = Vector3.Create(0.36, 0.37, 0.35);
        for (long r = 0; r < rings.Length - 1; r++)
        {
            for (long k = 0; k < sides; k++)
            {
                var a = rings[r][k];
                var b = rings[r][D.Mod((k + 1), sides)];
                var c = rings[r + 1][D.Mod((k + 1), sides)];
                var d = rings[r + 1][k];
                Vector3 col = D.IsEven((k + r)) ? grey : dark * 1.15;
                stone.Tri(a, c, b, col);
                stone.Tri(a, d, c, col * 0.96);
            }
        }
        for (long k = 0; k < sides; k++)
        {
            stone.Tri(((DartList<Vector3>)(object)rings.Last)[k], tip, ((DartList<Vector3>)(object)rings.Last)[D.Mod((k + 1), sides)], grey * 1.05);
        }
        // Runas: tres marcas en la cara que mira adelante, apenas afuera.
        var gold = Vector3.Create(1.0, 1.0, 1.0);
        for (long i = 0; i < 3; i++)
        {
            double y = 0.9 + i * 0.75;
            double z = Radius * (0.98 - i * 0.07) + 0.03;
            double w = 0.22 - i * 0.03;
            runes.Tri(Vector3.Create(-w, y, z), Vector3.Create(w, y, z), Vector3.Create(0.0, y + 0.42, z - 0.03), gold);
            runes.Tri(Vector3.Create((-w) * 0.4, y - 0.18, z), Vector3.Create(w * 0.4, y - 0.18, z), Vector3.Create(0.0, y + 0.05, z), gold);
        }
        return D.Let<(VillageMesh, VillageMesh), (VillageMesh Runes, VillageMesh Stone)>((stone.Mesh(), runes.Mesh()), static r_ => (Runes: r_.Item2, Stone: r_.Item1));
    }
}

public partial class Arrays
{
    public readonly DartList<double> P = new DartList<double>();
    public readonly DartList<double> N = new DartList<double>();
    public readonly DartList<double> C = new DartList<double>();

    /// <summary>
    /// Un triángulo facetado (normal de la cara, hacia afuera de a→b→c
    /// según la mano derecha).
    /// </summary>
    public void Tri(Vector3 a, Vector3 b, Vector3 c, Vector3 col)
    {
        var nor = (b - a).Cross(c - a);
        nor.Normalize();
        foreach (var v in DartList<Vector3>.Of(new Vector3[] { a, b, c }))
        {
            P.AddAll(DartList<double>.Of(new double[] { v.X, v.Y, v.Z }));
            N.AddAll(DartList<double>.Of(new double[] { nor.X, nor.Y, nor.Z }));
            this.C.AddAll(DartList<double>.Of(new double[] { col.X, col.Y, col.Z, 1.0 }));
        }
    }

    public VillageMesh Mesh()
    {
        long count = D.DivInt(P.Length, 3);
        return new VillageMesh(positions: DartTyped.Float32ListFromList(P), normals: DartTyped.Float32ListFromList(N), colors: DartTyped.Float32ListFromList(C), uvs: new float[count * 2], indices: DartTyped.Uint32ListFromList(D.Build(new DartList<long>(), l3_ =>
        {
            for (long i = 0; i < count; i++)
            {
                l3_.Add(i);
            }
        })));
    }
}
