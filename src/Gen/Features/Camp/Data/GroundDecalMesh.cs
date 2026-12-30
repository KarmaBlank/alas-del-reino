// Traducido de features/camp/data/ground_decal_mesh.dart.
#nullable disable
namespace Worldloom.Features.Camp.Data;


/// <summary>
/// Una mancha pegada al terreno (`recursos.md` §9.2): el charco de luz de
/// la antorcha y la sombra falsa del viajero. Un disco (o elipse) de
/// anillos cuyos vértices se apoyan uno a uno en el suelo, así nunca queda
/// medio enterrado ni flotando (un disco plano se cortaba de golpe en las
/// lomas). El alfa cae como `(1 − s²)²` hasta 0 en el borde.
///
/// Dart puro: arreglos planos relativos a [center] (para la precisión de
/// float a radio 12 500).
/// </summary>
public static partial class GroundDecalMesh
{

    /// <summary>
    /// Caída del alfa a la fracción [s] del radio (1 en el centro, 0 en el
    /// borde, sin escalón).
    /// </summary>
    public static double Falloff(double s)
    {
        double k = 1L - s * s;
        return (k <= 0L) ? 0.0 : k * k;
    }

    /// <summary>
    /// Arma la mancha alrededor de [center] con arriba [up]: eje mayor
    /// [major] (de largo [rMajor]) y menor de largo [rMinor]. [surface]
    /// devuelve el radio del suelo en una dirección unitaria; cada vértice
    /// queda [lift] sobre él.
    /// </summary>
    public static (DartList<double> Col, DartList<long> Idx, DartList<double> Pos) Build(Vector3 center, Vector3 up, Vector3 major, double rMajor, double rMinor, System.Func<Vector3, double> surface, long rings = 5, long segments = 18, double lift = 0.02)
    {
        var u = up.Normalized();
        var a = (major - (u * major.Dot(u)));
        if (a.Length2 < 1e-12)
        {
            // Sin eje: cualquiera perpendicular al arriba.
            a.SetFrom(u.Cross((System.Math.Abs(u.X) < 0.9) ? Vector3.Create(1.0, 0.0, 0.0) : Vector3.Create(0.0, 0.0, 1.0)));
        }
        a.Normalize();
        var b = u.Cross(a);
        b.Normalize();
        DartList<double> pos = new DartList<double>();
        DartList<double> col = new DartList<double>();
        var p = new Vector3(default(Vector3.CtorZero));
        var dir = new Vector3(default(Vector3.CtorZero));
        void put(double s, double cs, double sn)
        {
            p.SetFrom(center);
            p.AddScaled(a, cs * rMajor * s);
            p.AddScaled(b, sn * rMinor * s);
            dir.SetFrom(p);
            dir.Normalize();
            double r = surface(dir);
            if (!double.IsFinite(r))
            {
                r = p.Length;
            }
            p.SetFrom(dir);
            p.Scale(r + lift);
            p.Sub(center);
            pos.AddAll(DartList<double>.Of(new double[] { p.X, p.Y, p.Z }));
            col.AddAll(DartList<double>.Of(new double[] { 1.0, 1.0, 1.0, Falloff(s) }));
        }
        put(0.0, 0.0, 0.0);
        for (long ring = 1; ring <= rings; ring++)
        {
            double s = (double)ring / rings;
            for (long k = 0; k < segments; k++)
            {
                double t = (k * 2 * System.Math.PI) / segments;
                put(s, System.Math.Cos(t), System.Math.Sin(t));
            }
        }
        DartList<long> idx = new DartList<long>();
        for (long k = 0; k < segments; k++)
        {
            long n = D.Mod((k + 1), segments);
            idx.AddAll(DartList<long>.Of(new long[] { 0L, 1 + n, 1 + k }));
        }
        for (long ring = 0; ring < rings - 1; ring++)
        {
            long o = 1 + ring * segments;
            long q = o + segments;
            for (long k = 0; k < segments; k++)
            {
                long n = D.Mod((k + 1), segments);
                idx.AddAll(DartList<long>.Of(new long[] { o + k, o + n, q + k, o + n, q + n, q + k }));
            }
        }
        return (Col: col, Idx: idx, Pos: pos);
    }
}
