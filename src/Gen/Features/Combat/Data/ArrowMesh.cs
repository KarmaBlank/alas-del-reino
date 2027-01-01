// Traducido de features/combat/data/arrow_mesh.dart.
#nullable disable
namespace Worldloom.Features.Combat.Data;


/// <summary>
/// La flecha que vuela y se clava (`combate.md` §18.17): astil, punta de
/// pedernal y dos plumas cruzadas, facetada. La punta en el origen y el
/// astil hacia −Z ([length] u del mundo); un solo dibujo instanciado.
/// [scale] la achica para la mano del cuerpo (unidades del modelo).
/// </summary>
public static partial class ArrowMesh
{
    /// <summary>
    /// Largo (u del mundo): ~55 % del alto del viajero, un poco más que una
    /// de verdad para que se lea lejos (antes era un óvalo de 0,7 u).
    /// </summary>
    public const double Length = 0.2;
    public const double ShaftRadius = 0.0035;
    public const double HeadLength = 0.026;
    public const double HeadRadius = 0.0075;
    public const double FeatherLength = 0.05;
    public const double FeatherHeight = 0.015;
    public static readonly Vector3 Shaft = Vector3.Create(0.8, 0.64, 0.4);
    public static readonly Vector3 ShaftDark = Vector3.Create(0.62, 0.47, 0.28);
    public static readonly Vector3 Head = Vector3.Create(0.46, 0.48, 0.53);
    public static readonly Vector3 HeadDark = Vector3.Create(0.3, 0.31, 0.35);
    public static readonly Vector3 Feather = Vector3.Create(1.0, 0.4, 0.28);

    /// <summary>Colores de la punta y las plumas de cada una: se distinguen en la mano y en vuelo.</summary>
    public static (Vector3 Head, Vector3 HeadDark, Vector3 Feather) Look(ArrowKind k)
    {
        if (k == ArrowKind.Heavy) return (Vector3.Create(0.72, 0.75, 0.82), Vector3.Create(0.42, 0.45, 0.52), Vector3.Create(0.3, 0.38, 0.55));
        if (k == ArrowKind.Burning) return (Vector3.Create(1.0, 0.5, 0.12), Vector3.Create(0.75, 0.25, 0.06), Vector3.Create(1.0, 0.7, 0.2));
        if (k == ArrowKind.Whistling) return (Vector3.Create(0.95, 0.9, 0.78), Vector3.Create(0.72, 0.66, 0.54), Vector3.Create(0.45, 0.8, 0.75));
        return (ArrowMesh.Head, ArrowMesh.HeadDark, ArrowMesh.Feather);
    }

    public static MeshArrays Build(double scale = 1.0, ArrowKind kind = null)
    {
        var (Head, HeadDark, Feather) = Look(kind ?? ArrowKind.Normal);
        // La punta pesada y la silbadora son más gruesas.
        double fat = (kind == ArrowKind.Heavy || kind == ArrowKind.Whistling) ? 1.5 : 1.0;
        var m = new MeshArrays();
        const long sides = 5;
        double l = Length * scale;
        double r = ShaftRadius * scale;
        double hl = HeadLength * scale;
        double hr = HeadRadius * scale * fat;
        Vector3 ring(double z, double rad, long k)
        {
            double a = (k * 2 * System.Math.PI) / sides;
            return Vector3.Create(System.Math.Cos(a) * rad, System.Math.Sin(a) * rad, z);
        }
        // El astil: un prisma de la punta hacia atrás, con tapa atrás.
        for (long k = 0; k < sides; k++)
        {
            var a0 = ring((-hl) * 0.6, r, k);
            var a1 = ring((-hl) * 0.6, r, k + 1);
            var b0 = ring(-l, r, k);
            var b1 = ring(-l, r, k + 1);
            Vector3 c = D.IsEven(k) ? Shaft : ShaftDark;
            m.Tri(a0, b0, b1, c, c, c);
            m.Tri(a0, b1, a1, c, c, c);
            m.Tri(Vector3.Create(0.0, 0.0, -l), b1, b0, ShaftDark, ShaftDark, ShaftDark);
        }
        // La punta: una pirámide de 4 caras (rombo) hacia +Z.
        var tip = new Vector3(default(Vector3.CtorZero));
        for (long k = 0; k < 4; k++)
        {
            double a = (k * System.Math.PI) / 2L;
            double b = ((k + 1) * System.Math.PI) / 2L;
            var p = Vector3.Create(System.Math.Cos(a) * hr, System.Math.Sin(a) * hr, -hl);
            var q = Vector3.Create(System.Math.Cos(b) * hr, System.Math.Sin(b) * hr, -hl);
            Vector3 c = D.IsEven(k) ? Head : HeadDark;
            m.Tri(p, q, tip, c, c, c);
            m.Tri(q, p, Vector3.Create(0.0, 0.0, (-hl) * 1.15), HeadDark, HeadDark, HeadDark);
        }
        // Las plumas: dos aletas cruzadas cerca de la cola, más altas atrás.
        double f0 = (-l) + 0.008 * scale;
        double f1 = f0 + FeatherLength * scale;
        double fh = FeatherHeight * scale;
        foreach (var it1_ in DartList<(double, double)>.Of(new (double, double)[] { (1.0, 0.0), (0.0, 1.0) }))
        {
            double x = it1_.Item1;
            double y = it1_.Item2;
            foreach (double s in DartList<double>.Of(new double[] { 1.0, -1.0 }))
            {
                var @out = Vector3.Create(x * s, y * s, 0.0);
                m.Tri2(Vector3.Create(0.0, 0.0, f1), (@out * r) + Vector3.Create(0.0, 0.0, f0), (@out * (r + fh)) + Vector3.Create(0.0, 0.0, f0 - 0.004 * scale), Feather, Feather, Feather * 0.85);
                m.Tri2(Vector3.Create(0.0, 0.0, f1), (@out * (r + fh)) + Vector3.Create(0.0, 0.0, f0 - 0.004 * scale), (@out * (r + fh * 0.35)) + Vector3.Create(0.0, 0.0, f1 - 0.012 * scale), Feather, Feather * 0.85, Feather);
            }
        }
        return m;
    }
}
