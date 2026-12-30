// Traducido de features/player/data/hand_mesh.dart.
#nullable disable
namespace Worldloom.Features.Player.Data;


/// <summary>
/// Las manos de la vista en 1.ª persona (`combate.md` §18.24), como
/// mallas planas con la luz **horneada** en el color de cada cara: la
/// vista se dibuja sin luz del mundo (a contraluz salía negra), así que
/// la forma la dan estos tonos. Ejes del brazo: el puño en el origen,
/// los dedos hacia +Z, el codo hacia −Z, el dorso hacia +Y. Unidades de
/// la malla (las escala la vista). Dart puro.
/// </summary>
public static partial class HandMesh
{
    /// <summary>
    /// De dónde viene la luz horneada (ejes del brazo): de arriba y de la
    /// cámara (que mira el puño desde atrás, −Z).
    /// </summary>
    public static readonly Vector3 Light = D.Also(Vector3.Create(0.35, 0.75, -0.55), o1_ => { o1_.Normalize(); });
    /// <summary>Lo más oscuro de una cara de espaldas a la luz (0–1).</summary>
    public const double Ambient = 0.45;
    /// <summary>Los cuatro dedos: su centro en x y su ancho.</summary>
    public static readonly DartList<double> FingerX = DartList<double>.Unmodifiable(new double[] { -0.0066, -0.0022, 0.0022, 0.0066 });
    public const double FingerW = 0.0039;
    /// <summary>
    /// Largo del antebrazo a la vista desde el puño (unidades de malla):
    /// corto, sale por el borde de la pantalla.
    /// </summary>
    public const double ForearmLength = 0.15;
    /// <summary>
    /// Lo más oscuro del lado en sombra de lo que llevan las manos: la luz
    /// clave contra la sombra queda ~1:2,4 (§18.26).
    /// </summary>
    public const double ItemAmbient = 0.42;

    /// <summary>El tono de una cara con normal [n].</summary>
    public static double Shade(Vector3 n)
    {
        return Ambient + (1L - Ambient) * System.Math.Max(0.0, n.Dot(Light));
    }

    /// <summary>Una caja de [lo] a [hi] con [c] y su luz por cara.</summary>
    public static void Box(MeshArrays m, Vector3 lo, Vector3 hi, Vector3 c)
    {
        Vector3 p(long i)
        {
            return Vector3.Create(((i & 1) == 0) ? lo.X : hi.X, ((i & 2) == 0) ? lo.Y : hi.Y, ((i & 4) == 0) ? lo.Z : hi.Z);
        }
        foreach (var f in DartList<DartList<long>>.Unmodifiable(new DartList<long>[]
        {
            DartList<long>.Unmodifiable(new long[] { 0L, 2L, 3L, 1L }),
            DartList<long>.Unmodifiable(new long[] { 4L, 5L, 7L, 6L }),
            DartList<long>.Unmodifiable(new long[] { 0L, 1L, 5L, 4L }),
            DartList<long>.Unmodifiable(new long[] { 2L, 6L, 7L, 3L }),
            DartList<long>.Unmodifiable(new long[] { 0L, 4L, 6L, 2L }),
            DartList<long>.Unmodifiable(new long[] { 1L, 3L, 7L, 5L }),
        }))
        {
            _quad(m, p(f[0]), p(f[1]), p(f[2]), p(f[3]), c);
        }
    }

    /// <summary>
    /// Un tubo de [sides] lados a lo largo de Z, de [z0] (radio [r0]) a
    /// [z1] (radio [r1]), con tapas.
    /// </summary>
    public static void Tube(MeshArrays m, double z0, double z1, double r0, double r1, Vector3 c, long sides = 8, double x = 0.0, double y = 0.0)
    {
        Vector3 at(long k, double z, double r)
        {
            double a = ((k + 0.5) / sides) * 2L * System.Math.PI;
            return Vector3.Create(x + System.Math.Cos(a) * r, y + System.Math.Sin(a) * r, z);
        }
        var mid = Vector3.Create(x, y, (z0 + z1) / 2L);
        for (long k = 0; k < sides; k++)
        {
            var a0 = at(k, z0, r0);
            var a1 = at(k + 1, z0, r0);
            var b0 = at(k, z1, r1);
            var b1 = at(k + 1, z1, r1);
            var @out = ((a0 + b1) / 2.0) - mid;
            @out.Z = 0.0;
            _tri(m, a0, a1, b1, c, @out: @out);
            _tri(m, a0, b1, b0, c, @out: @out);
        }
        var c0 = Vector3.Create(x, y, z0);
        var c1 = Vector3.Create(x, y, z1);
        var s0 = Vector3.Create(0.0, 0.0, z0 - z1);
        var s1 = Vector3.Create(0.0, 0.0, z1 - z0);
        for (long k = 0; k < sides; k++)
        {
            _tri(m, c0, at(k + 1, z0, r0), at(k, z0, r0), c, @out: s0);
            _tri(m, c1, at(k, z1, r1), at(k + 1, z1, r1), c, @out: s1);
        }
    }

    public static void _quad(MeshArrays m, Vector3 a, Vector3 b, Vector3 c, Vector3 d, Vector3 col)
    {
        _tri(m, a, b, c, col);
        _tri(m, a, c, d, col);
    }

    public static void _tri(MeshArrays m, Vector3 a, Vector3 b, Vector3 c, Vector3 col, Vector3 @out = null)
    {
        var n = (b - a).Cross(c - a);
        if (n.Length2 < 1e-20)
        {
            return;
        }
        // Hacia afuera (antihorario visto desde afuera).
        if ((@out is not null) && n.Dot(@out) < 0L)
        {
            var t = b;
            b = c;
            c = t;
            n.Negate();
        }
        n.Normalize();
        var k = col * Shade(n);
        m.Tri(a, b, c, k, k, k);
    }

    /// <summary>
    /// El puño cerrado: la palma y cuatro dedos que envuelven el mango en
    /// tres tramos (nudillos arriba al frente, el medio bajando por delante
    /// y las puntas recogidas abajo), alternando dos tonos para que se lea
    /// cada dedo. El pulgar va aparte ([thumb]).
    /// </summary>
    public static MeshArrays Fist(Vector3 skin, Vector3 finger)
    {
        var m = new MeshArrays();
        Box(m, Vector3.Create(-0.009, -0.0095, -0.012), Vector3.Create(0.009, 0.0095, 0.004), skin);
        for (long i = 0; i < 4; i++)
        {
            double x = FingerX[i];
            double h = FingerW / 2L;
            Vector3 c = D.IsEven(i) ? finger : skin * 0.94;
            Box(m, Vector3.Create(x - h, 0.002, 0.003), Vector3.Create(x + h, 0.0098, 0.0115), c);
            Box(m, Vector3.Create(x - h * 0.95, -0.0075, 0.0085), Vector3.Create(x + h * 0.95, 0.0035, 0.0145), c);
            Box(m, Vector3.Create(x - h * 0.9, -0.0098, 0.002), Vector3.Create(x + h * 0.9, -0.0045, 0.0095), c * 0.92);
        }
        return m;
    }

    /// <summary>
    /// El pulgar: cruza por delante de los dedos desde el costado de
    /// adentro (origen en su base; el costado lo pone la vista).
    /// </summary>
    public static MeshArrays Thumb(Vector3 skin)
    {
        var m = new MeshArrays();
        Box(m, Vector3.Create(-0.003, -0.0035, -0.006), Vector3.Create(0.003, 0.0035, 0.004), skin);
        Box(m, Vector3.Create(-0.0015, -0.003, 0.003), Vector3.Create(0.0065, 0.003, 0.0085), skin * 0.95);
        return m;
    }

    /// <summary>
    /// El antebrazo: un brazal de cuero con su correa clara y la manga,
    /// más fina que antes, hasta [forearmLength]: sale siempre por el borde (más corta, en el tajo se veía el corte).
    /// </summary>
    public static MeshArrays Forearm(Vector3 leather, Vector3 strap, Vector3 sleeve, double length = 0.15)
    {
        var m = new MeshArrays();
        Tube(m, -0.006, -0.034, 0.0092, 0.0104, leather);
        Tube(m, -0.016, -0.021, 0.0106, 0.0108, strap);
        Tube(m, -0.03, -0.036, 0.0118, 0.0118, leather * 0.85);
        Tube(m, -0.034, -length, 0.0112, 0.0128 + 0.01 * (length - ForearmLength), sleeve);
        return m;
    }

    /// <summary>
    /// El brazo de la muñeca al codo, de largo 1 en −Z ([Bone] lo estira): el
    /// brazal y la manga que se ensancha hacia el codo (`primera_persona_v2.md`).
    /// </summary>
    public static MeshArrays LowerArm(Vector3 leather, Vector3 strap, Vector3 sleeve)
    {
        var m = new MeshArrays();
        Tube(m, 0.02, -0.3, 0.0092, 0.0104, leather);
        Tube(m, -0.12, -0.17, 0.0108, 0.011, strap);
        Tube(m, -0.27, -0.33, 0.0118, 0.0118, leather * 0.85);
        Tube(m, -0.3, -1.0, 0.0112, 0.0132, sleeve);
        return m;
    }

    /// <summary>El brazo del codo al hombro, de largo 1 en −Z, con el codo redondeado.</summary>
    public static MeshArrays UpperArm(Vector3 sleeve)
    {
        var m = new MeshArrays();
        Tube(m, 0.05, 0.0, 0.0085, 0.0132, sleeve);
        Tube(m, 0.0, -1.0, 0.0132, 0.0155, sleeve);
        return m;
    }

    /// <summary>
    /// [src] con la luz clave [toLight] (hacia la luz, en los ejes de la
    /// malla) horneada por cara sobre su color: el lado de la luz entero y
    /// el otro hasta [itemAmbient]. Las caras casi de frente a la luz
    /// suman un brillo (el filo del acero).
    /// </summary>
    public static MeshArrays Relit(MeshArrays src, Vector3 toLight)
    {
        var l = toLight.Normalized();
        float[] p = src.Positions;
        float[] c = src.Colors;
        uint[] idx = src.Indices;
        long stride = D.DivInt(c.Length, (D.DivInt(p.Length, 3)));
        var m = new MeshArrays();
        Vector3 v(long i)
        {
            return Vector3.Create((double)p[3 * i], (double)p[3 * i + 1], (double)p[3 * i + 2]);
        }
        Vector3 col(long i)
        {
            return Vector3.Create((double)c[stride * i], (double)c[stride * i + 1], (double)c[stride * i + 2]);
        }
        for (long k = 0; k + 2 < idx.Length; k += 3L)
        {
            var a = v((long)idx[k]);
            var b = v((long)idx[k + 1]);
            var d = v((long)idx[k + 2]);
            var n = (b - a).Cross(d - a);
            if (n.Length2 < 1e-24)
            {
                continue;
            }
            n.Normalize();
            double lambert = System.Math.Max(0.0, n.Dot(l));
            double k1 = ItemAmbient + (1L - ItemAmbient) * lambert;
            double shine = D.Pow(lambert, 12L) * 0.25;
            Vector3 lit(Vector3 x)
            {
                return Vector3.Create(x.X * k1 + shine, x.Y * k1 + shine, x.Z * k1 + shine);
            }
            m.Tri(a, b, d, lit(col((long)idx[k])), lit(col((long)idx[k + 1])), lit(col((long)idx[k + 2])));
        }
        return m;
    }
}
