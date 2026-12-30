// Traducido de features/scenery/data/conifer_geometry.dart.
#nullable disable
namespace Worldloom.Features.Scenery.Data;


/// <summary>
/// Parámetros de una fronda de abeto (`vegetacion_matematica.md` §3.11):
/// una placa maciza plegada en «V», de borde aserrado (las puntas de las
/// agujas), clara arriba y oscura abajo.
/// </summary>
public partial class FrondParams
{
    /// <summary>Largo del tallo y cuánto cae la punta (`y = −droop·s²`).</summary>
    public readonly double Length;
    /// <summary>Largo del tallo y cuánto cae la punta (`y = −droop·s²`).</summary>
    public readonly double Droop;
    /// <summary>
    /// Una aguja a cada lado cada [spacing], de [needleLength] (en el medio
    /// del tallo), a [needleAngle] rad hacia adelante del tallo.
    /// </summary>
    public readonly double Spacing;
    /// <summary>
    /// Una aguja a cada lado cada [spacing], de [needleLength] (en el medio
    /// del tallo), a [needleAngle] rad hacia adelante del tallo.
    /// </summary>
    public readonly double NeedleLength;
    /// <summary>
    /// Una aguja a cada lado cada [spacing], de [needleLength] (en el medio
    /// del tallo), a [needleAngle] rad hacia adelante del tallo.
    /// </summary>
    public readonly double NeedleAngle;
    /// <summary>Cuánto baja cada lado (rad): las dos filas hacen el chevrón.</summary>
    public readonly double Fold;
    /// <summary>
    /// Ramillas laterales: cuántos pares (una a cada lado, enfrentadas, así
    /// se tocan y la placa queda maciza), a qué ángulo del tallo y su largo
    /// relativo en la base.
    /// </summary>
    public readonly long SideTwigs;
    public readonly double SideAngle;
    public readonly double SideShare;
    /// <summary>
    /// La capa oscura de abajo: una tira maciza bajo cada eje, más angosta
    /// que las agujas, que tapa los huecos y es la cara de abajo de la placa.
    /// </summary>
    public readonly bool Underlay;
    /// <summary>
    /// Color de esa capa (por defecto, verde azulado muy oscuro). En el
    /// atlas va un verde medio: vista de arriba se asoma entre ramillas y,
    /// oscura, las marcaba como costillas.
    /// </summary>
    public readonly Vector3 UnderColor;

    public FrondParams(double length = 1.0, double droop = 0.22, double spacing = 0.009, double needleLength = 0.12, double needleAngle = 0.75, double fold = 0.45, long sideTwigs = 10, double sideAngle = 0.9, double sideShare = 0.7, bool underlay = true, Vector3 underColor = null)
    {
        this.Length = length;
        this.Droop = droop;
        this.Spacing = spacing;
        this.NeedleLength = needleLength;
        this.NeedleAngle = needleAngle;
        this.Fold = fold;
        this.SideTwigs = sideTwigs;
        this.SideAngle = sideAngle;
        this.SideShare = sideShare;
        this.Underlay = underlay;
        this.UnderColor = underColor;
    }
}
public static partial class ConiferGeometryLib
{

    /// <summary>
    /// Una fronda (§3.11): el tallo sobre +x, la cara de arriba hacia +y. Las
    /// agujas son las de §3.1 ([LeafParams.needle]); el color va del verde
    /// azulado oscuro en la base al verde claro en la punta de cada ramilla.
    /// </summary>
    public static MeshArraysOfMeshArrays BuildFrond(FrondParams p, long seed = 1)
    {
        var rng = new DartRandom(seed * 7907 + 13);
        // En blanco: cada aguja se tiñe con su color (la luz del pliegue queda).
        var needle = LeafGeometryLib.BuildLeaf(LeafParams.Needle, color: Vector3.Create(1.0, 1.0, 1.0), petiole: 0.02);
        var b = new MeshBuilder();
        var dark = Vector3.Create(0.2, 0.46, 0.32);
        var light = Vector3.Create(0.6, 0.86, 0.36);
        // La cara de abajo de la placa: verde azulado muy oscuro.
        var under = p.UnderColor ?? Vector3.Create(0.05, 0.16, 0.13);
        // Oliva oscuro: en la referencia el tallo no se ve.
        var stemColor = Vector3.Create(0.2, 0.24, 0.12);
        // Un eje con agujas: de [from] en dirección [dir] (en el plano de la
        // fronda), con su propia caída; [scale] achica las agujas.
        void axis(Vector3 from, Vector3 dir, double len, double drop, double scale, double tipLight)
        {
            var d0 = Vector3.Create(dir.X, 0.0, dir.Z);
            d0.Normalize();
            var side0 = Vector3.Create(0.0, 1.0, 0.0).Cross(d0);
            side0.Normalize();
            // a la izquierda
            Vector3 at(double s)
            {
                return from + (d0 * (len * s)) - Vector3.Create(0.0, drop * s * s, 0.0);
            }
            Vector3 tangent(double s)
            {
                var o1_ = ((d0 * len) - Vector3.Create(0.0, 2L * drop * s, 0.0));
                o1_.Normalize();
                return o1_;
            }
            // El tallo: una tira fina (2 triángulos por tramo), solo para verlo.
            const long segs = 6;
            for (long k = 0; k < segs; k++)
            {
                double s0 = (double)k / segs;
                double s1 = (double)(k + 1) / segs;
                double w0 = 0.004 * (1L - 0.7 * s0) * scale;
                double w1 = 0.004 * (1L - 0.7 * s1) * scale;
                long a0 = b.Vertex(at(s0) + (side0 * w0), Vector3.Create(0.0, 1.0, 0.0), stemColor, 1.0);
                long a1 = b.Vertex(at(s0) - (side0 * w0), Vector3.Create(0.0, 1.0, 0.0), stemColor, 1.0);
                long a2 = b.Vertex(at(s1) + (side0 * w1), Vector3.Create(0.0, 1.0, 0.0), stemColor, 1.0);
                long a3 = b.Vertex(at(s1) - (side0 * w1), Vector3.Create(0.0, 1.0, 0.0), stemColor, 1.0);
                b.Triangle(a0, a1, a2);
                b.Triangle(a1, a3, a2);
            }
            // La capa de abajo: en cada lado, de la línea del tallo (0,012 abajo)
            // hasta el 80 % del alcance de las agujas, bajando con la «V».
            if (p.Underlay)
            {
                const long strips = 10;
                DartList<long> edge(double s, double sign)
                {
                    double reach = p.NeedleLength * scale * System.Math.Sin(p.NeedleAngle) * 0.8 * (0.55 + 0.45 * System.Math.Sin(System.Math.PI * (0.15 + 0.85 * s))) * ((s > 0.9) ? (double)((1L - s) / 0.1) : (double)(1L));
                    var c = at(s) - Vector3.Create(0.0, 0.012, 0.0);
                    var o = c + (side0 * (sign * reach * System.Math.Cos(p.Fold))) - Vector3.Create(0.0, reach * System.Math.Sin(p.Fold), 0.0);
                    var nrm = (Vector3.Create(0.0, 1.0, 0.0) + (side0 * (sign * System.Math.Sin(p.Fold) * 0.5)));
                    nrm.Normalize();
                    return DartList<long>.Of(new long[]
                    {
                        b.Vertex(c, nrm, under, SurfaceMark.Leaves),
                        b.Vertex(o, nrm, under, SurfaceMark.Leaves),
                    });
                }
                foreach (double sign in DartList<double>.Unmodifiable(new double[] { 1.0, -1.0 }))
                {
                    var prev = edge(0.0, sign);
                    for (long k = 1; k <= strips; k++)
                    {
                        var cur = edge((double)k / strips, sign);
                        b.Triangle(prev[0], prev[1], cur[0]);
                        b.Triangle(prev[1], cur[1], cur[0]);
                        prev = cur;
                    }
                }
            }
            long n = System.Math.Max(2L, D.Round((len / p.Spacing)));
            for (long i = 0; i < n; i++)
            {
                double s = (i + 0.5) / n;
                var @base = at(s);
                var t = tangent(s);
                var sideT = Vector3.Create(0.0, 1.0, 0.0).Cross(t);
                sideT.Normalize();
                double size = p.NeedleLength * scale * (0.55 + 0.45 * System.Math.Sin(System.Math.PI * (0.15 + 0.85 * s)));
                foreach (double sign in DartList<double>.Unmodifiable(new double[] { 1.0, -1.0 }))
                {
                    double a = p.NeedleAngle + (rng.NextDouble() - 0.5) * 0.12;
                    // Hacia adelante y al costado, y el lado baja (la «V»).
                    var @out = (sideT * (sign * System.Math.Cos(p.Fold))) - Vector3.Create(0.0, System.Math.Sin(p.Fold), 0.0);
                    var ax = ((t * System.Math.Cos(a)) + (@out * System.Math.Sin(a)));
                    ax.Normalize();
                    double k = D.Clamp((double)(0.35 + 0.55 * s * tipLight + 0.15 * rng.NextDouble()), 0.0, 1.0);
                    var c = dark + ((light - dark) * k);
                    // Contraste: la cara que mira arriba, clara; la de abajo, oscura.
                    ClusterGeometryLib.AppendLeaf(b, needle, new LeafPlacement(@base, ax, ClusterGeometryLib.Skyward(ax, Vector3.Create(0.0, 1.0, 0.0)), size), shade: (Vector3 _1, Vector3 nn, Vector3 cc) =>
                    {
                        double up = D.Clamp((double)(nn.Y * 0.5 + 0.5), 0.0, 1.0);
                        double f = 0.55 + 0.6 * up;
                        return (nn, Vector3.Create(cc.X * c.X * f, cc.Y * c.Y * f, cc.Z * c.Z * f));
                    });
                }
            }
        }
        axis(new Vector3(default(Vector3.CtorZero)), Vector3.Create(1.0, 0.0, 0.0), p.Length, p.Droop, 1.0, 1.0);
        for (long k = 0; k < p.SideTwigs; k++)
        {
            double s = 0.04 + ((0.76 * k) / System.Math.Max((double)1L, (double)(p.SideTwigs - 1)));
            foreach (double sign in DartList<double>.Unmodifiable(new double[] { 1.0, -1.0 }))
            {
                var from = Vector3.Create(p.Length * s, (-p.Droop) * s * s, 0.0);
                var dir = Vector3.Create(System.Math.Cos(p.SideAngle), 0.0, (-sign) * System.Math.Sin(p.SideAngle));
                axis(from, dir, p.Length * p.SideShare * (1L - 0.7 * s), p.Droop * 0.5, 0.85, 0.9);
            }
        }
        return b.Build();
    }
}
