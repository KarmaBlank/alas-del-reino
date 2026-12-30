// Traducido de features/combat/data/practice_prop_meshes.dart.
#nullable disable
namespace Worldloom.Features.Combat.Data;


/// <summary>
/// Las piezas del claro de práctica en **una malla cada una**
/// (`tutorial_combate.md` §2, presupuesto de ≤ 12 draws): cada pieza era
/// de 4 a 9 nodos con su draw. Colores por vértice, facetado; el pie en
/// el origen, +Y arriba y +Z al frente. Las medidas son las de antes.
/// </summary>
public static partial class PracticePropMeshes
{
    public static readonly Vector3 Wood = Vector3.Create(0.36, 0.23, 0.13);
    public static readonly Vector3 Straw = Vector3.Create(0.86, 0.72, 0.38);
    public static readonly Vector3 Rope = Vector3.Create(0.55, 0.42, 0.25);
    public static readonly Vector3 Paint = Vector3.Create(0.78, 0.16, 0.12);
    public static readonly Vector3 Ring = Vector3.Create(0.75, 0.18, 0.14);
    public static readonly Vector3 Bull = Vector3.Create(0.95, 0.85, 0.5);
    public static readonly Vector3 Steel = Vector3.Create(0.62, 0.66, 0.7);
    public static readonly Vector3 Shield = Vector3.Create(0.55, 0.35, 0.2);
    public static readonly Vector3 BowWood = Vector3.Create(0.5, 0.32, 0.16);
    public static readonly Vector3 Orb = Vector3.Create(0.4, 0.65, 1.0);
    /// <summary>Radio de la diana del pecho (u).</summary>
    public const double DianaRadius = 0.18;
    public static readonly Vector3 Cloth = Vector3.Create(0.12, 0.28, 0.75);
    public static readonly Vector3 Awning = Vector3.Create(0.85, 0.12, 0.08);
    public static readonly Vector3 AwningLight = Vector3.Create(0.95, 0.88, 0.7);

    /// <summary>
    /// El muñeco de saco: tablas en cruz, poste, saco, cuerda y cabeza;
    /// [crossbar], el travesaño de los hombros (el muñeco de §18.5);
    /// [band], una banda roja; [diana], la diana de frente (+Z) en el
    /// centro del pecho (el muñeco de brazo, `tutorial_combate.md` §3).
    /// </summary>
    public static MeshArrays Sack(double sackAt, bool crossbar = false, bool band = false, bool rope = false, bool cross = true, bool diana = false)
    {
        var m = new MeshArrays();
        if (cross)
        {
            Box(m, Vector3.Create(0.0, 0.015, 0.0), Vector3.Create(0.32, 0.03, 0.06), Wood);
            Box(m, Vector3.Create(0.0, 0.015, 0.0), Vector3.Create(0.06, 0.03, 0.32), Wood);
        }
        else
        {
            Box(m, Vector3.Create(0.0, 0.015, 0.0), Vector3.Create(0.32, 0.03, 0.32), Wood);
        }
        Cylinder(m, Vector3.Create(0.0, 0.25, 0.0), Vector3.Create(0.0, 1.0, 0.0), 0.5, 0.025, 0.022, 6L, Wood);
        Cylinder(m, Vector3.Create(0.0, sackAt, 0.0), Vector3.Create(0.0, 1.0, 0.0), 0.26, 0.12, 0.14, 8L, Straw);
        if (rope)
        {
            Cylinder(m, Vector3.Create(0.0, sackAt + 0.06, 0.0), Vector3.Create(0.0, 1.0, 0.0), 0.03, 0.145, 0.145, 8L, PracticePropMeshes.Rope);
        }
        if (band)
        {
            Cylinder(m, Vector3.Create(0.0, sackAt + 0.04, 0.0), Vector3.Create(0.0, 1.0, 0.0), 0.05, 0.15, 0.15, 8L, Paint);
        }
        if (diana)
        {
            // Discos de frente, del más grande al centro, cada uno un poco más
            // afuera: crema, anillo rojo, crema y el centro rojo. Más ancha que
            // el saco: se ve de lejos y de frente.
            var z = Vector3.Create(0.0, 0.0, 1.0);
            const double face = 0.135;
            Cylinder(m, Vector3.Create(0.0, sackAt, face), z, 0.02, DianaRadius, DianaRadius, 16L, Bull);
            Cylinder(m, Vector3.Create(0.0, sackAt, face + 0.012), z, 0.02, 0.13, 0.13, 16L, Ring);
            Cylinder(m, Vector3.Create(0.0, sackAt, face + 0.024), z, 0.02, 0.08, 0.08, 14L, Bull);
            Cylinder(m, Vector3.Create(0.0, sackAt, face + 0.036), z, 0.02, 0.04, 0.04, 12L, Ring);
        }
        if (crossbar)
        {
            Box(m, Vector3.Create(0.0, 0.44, 0.0), Vector3.Create(0.42, 0.035, 0.035), Wood);
        }
        Ball(m, Vector3.Create(0.0, 0.55, 0.0), 0.08, Straw);
        return m;
    }

    /// <summary>
    /// El brazo del muñeco de brazo: un listón rojo desde el hombro (el
    /// origen) hacia +Z, [length] u.
    /// </summary>
    public static MeshArrays Arm(double length)
    {
        var m = new MeshArrays();
        Box(m, Vector3.Create(0.0, 0.0, (length / 2L) - 0.02), Vector3.Create(0.05, 0.05, length), Paint);
        return m;
    }

    /// <summary>
    /// La diana: caballete con el disco de paja, anillo rojo y centro, de
    /// cara a +Z, a [y] del suelo.
    /// </summary>
    public static MeshArrays Target(double radius, double y)
    {
        var m = new MeshArrays();
        Box(m, Vector3.Create(-0.22, 0.31, -0.05), Vector3.Create(0.04, 0.62, 0.04), Wood);
        Box(m, Vector3.Create(0.22, 0.31, -0.05), Vector3.Create(0.04, 0.62, 0.04), Wood);
        var z = Vector3.Create(0.0, 0.0, 1.0);
        Cylinder(m, Vector3.Create(0.0, y, 0.0), z, 0.05, radius, radius, 14L, Straw);
        Cylinder(m, Vector3.Create(0.0, y, 0.0), z, 0.055, 0.16, 0.16, 12L, Ring);
        Cylinder(m, Vector3.Create(0.0, y, 0.0), z, 0.06, 0.06, 0.06, 10L, Bull);
        return m;
    }

    /// <summary>
    /// El armero (`tutorial_combate.md` §2.1): un puesto con toldo a
    /// rayas rojas y crema (se ve de lejos y desde arriba), un estante a la
    /// altura del pecho del viajero (~0,35 u) con paño azul y los 4 estilos
    /// de pie contra el respaldo: espada y escudo, mandoble, arco y bastón,
    /// de izquierda a derecha vistos de frente (+Z).
    /// </summary>
    public static MeshArrays Rack()
    {
        var m = new MeshArrays();
        // Los 4 postes y el respaldo.
        foreach (double x in DartList<double>.Of(new double[] { -0.66, 0.66 }))
        {
            Box(m, Vector3.Create(x, 0.5, -0.18), Vector3.Create(0.06, 1.0, 0.06), Wood);
            Box(m, Vector3.Create(x, 0.47, 0.2), Vector3.Create(0.06, 0.94, 0.06), Wood);
        }
        Box(m, Vector3.Create(0.0, 0.62, -0.18), Vector3.Create(1.32, 0.05, 0.04), Wood);
        Box(m, Vector3.Create(0.0, 0.1, -0.18), Vector3.Create(1.32, 0.05, 0.04), Wood);
        // El estante con su paño (el borde azul cuelga al frente).
        Box(m, Vector3.Create(0.0, 0.33, 0.0), Vector3.Create(1.36, 0.04, 0.42), Wood);
        Box(m, Vector3.Create(0.0, 0.29, 0.215), Vector3.Create(1.36, 0.1, 0.012), Cloth);
        // El toldo: 7 rayas sobre los postes, más un faldón al frente.
        const long stripes = 7;
        const double span = 1.56;
        for (long i = 0; i < stripes; i++)
        {
            double x = ((-span) / 2L) + ((span * (i + 0.5)) / stripes);
            Vector3 c = D.IsEven(i) ? Awning : AwningLight;
            Box(m, Vector3.Create(x, 1.0, 0.0), Vector3.Create(span / stripes, 0.04, 0.62), c);
            Box(m, Vector3.Create(x, 0.93, 0.31), Vector3.Create(span / stripes, 0.12, 0.012), c);
        }
        // Espada y escudo (a la izquierda vista de frente: −X).
        _sword(m, Vector3.Create(-0.5, 0.35, -0.08), 0.42, 0.035);
        Cylinder(m, Vector3.Create(-0.38, 0.47, -0.1), Vector3.Create(0.0, 0.0, 1.0), 0.03, 0.12, 0.12, 12L, Shield);
        Cylinder(m, Vector3.Create(-0.38, 0.47, -0.08), Vector3.Create(0.0, 0.0, 1.0), 0.02, 0.035, 0.035, 8L, Steel);
        // El mandoble, largo y ancho.
        _sword(m, Vector3.Create(-0.14, 0.35, -0.08), 0.6, 0.05);
        // El arco: duela curva de 5 tramos y su cuerda.
        var bowPts = D.Build(new DartList<Vector3>(), l1_ =>
        {
            for (long kLoop = 0; kLoop <= 6; kLoop++)
            {
                long k = kLoop;
                l1_.Add(((System.Func<Vector3>)(() =>
                {
                    double t = ((double)k / 6) * 2L - 1L;
                    return Vector3.Create(0.18 + 0.07 * (1L - t * t), 0.62 + 0.27 * t, -0.08);
                }))());
            }
        });
        for (long k = 0; k < 6; k++)
        {
            _rod(m, bowPts[k], bowPts[k + 1], 0.016, BowWood);
        }
        _rod(m, ((Vector3)(object)bowPts.First), ((Vector3)(object)bowPts.Last), 0.004, Rope);
        // El bastón con su orbe.
        _rod(m, Vector3.Create(0.46, 0.35, -0.08), Vector3.Create(0.46, 0.92, -0.1), 0.018, Wood);
        Ball(m, Vector3.Create(0.46, 0.96, -0.1), 0.06, Orb);
        return m;
    }

    /// <summary>
    /// Una espada de pie con la punta arriba: hoja de [length] y ancho
    /// [width], guarda y empuñadura, apoyada en [base].
    /// </summary>
    public static void _sword(MeshArrays m, Vector3 @base, double length, double width)
    {
        Box(m, @base + Vector3.Create(0.0, 0.06, 0.0), Vector3.Create(0.025, 0.12, 0.025), Shield);
        Box(m, @base + Vector3.Create(0.0, 0.13, 0.0), Vector3.Create(width * 3L, 0.025, 0.03), Steel);
        Box(m, @base + Vector3.Create(0.0, 0.14 + (length / 2L), 0.0), Vector3.Create(width, length, 0.012), Steel);
    }

    /// <summary>Un palo de [a] a [b] de radio [r].</summary>
    public static void _rod(MeshArrays m, Vector3 a, Vector3 b, double r, Vector3 col)
    {
        var d = b - a;
        Cylinder(m, D.Also((a + b), o2_ => { o2_.Scale(0.5); }), d.Normalized(), d.Length, r, r, 6L, col);
    }

    /// <summary>
    /// El poste del estandarte (la tela y la luz van aparte: se mueven y
    /// laten).
    /// </summary>
    public static MeshArrays BannerPole(double height)
    {
        var m = new MeshArrays();
        Cylinder(m, Vector3.Create(0.0, height / 2L, 0.0), Vector3.Create(0.0, 1.0, 0.0), height, 0.045, 0.035, 6L, Wood);
        return m;
    }

    /// <summary>
    /// Caja alineada a los ejes, centro [c] y tamaño [s]; las caras de
    /// arriba un poco más claras que los lados.
    /// </summary>
    public static void Box(MeshArrays m, Vector3 c, Vector3 s, Vector3 col)
    {
        var h = s * 0.5;
        Vector3 p(double x, double y, double z)
        {
            return Vector3.Create(c.X + x * h.X, c.Y + y * h.Y, c.Z + z * h.Z);
        }
        void quad(Vector3 a, Vector3 b, Vector3 cc, Vector3 d, Vector3 k)
        {
            m.Tri(a, b, cc, k, k, k);
            m.Tri(a, cc, d, k, k, k);
        }
        var side = col * 0.9;
        var under = col * 0.75;
        quad(p(-1.0, 1.0, -1.0), p(-1.0, 1.0, 1.0), p(1.0, 1.0, 1.0), p(1.0, 1.0, -1.0), col);
        quad(p(-1.0, -1.0, -1.0), p(1.0, -1.0, -1.0), p(1.0, -1.0, 1.0), p(-1.0, -1.0, 1.0), under);
        quad(p(-1.0, -1.0, 1.0), p(1.0, -1.0, 1.0), p(1.0, 1.0, 1.0), p(-1.0, 1.0, 1.0), side);
        quad(p(1.0, -1.0, -1.0), p(-1.0, -1.0, -1.0), p(-1.0, 1.0, -1.0), p(1.0, 1.0, -1.0), side);
        quad(p(1.0, -1.0, 1.0), p(1.0, -1.0, -1.0), p(1.0, 1.0, -1.0), p(1.0, 1.0, 1.0), side);
        quad(p(-1.0, -1.0, -1.0), p(-1.0, -1.0, 1.0), p(-1.0, 1.0, 1.0), p(-1.0, 1.0, -1.0), side);
    }

    /// <summary>
    /// Cilindro (o tronco de cono) de centro [c] a lo largo de [axis]
    /// (unitario), alto [h], radio [r0] abajo y [r1] arriba, con tapas.
    /// </summary>
    public static void Cylinder(MeshArrays m, Vector3 c, Vector3 axis, double h, double r0, double r1, long sides, Vector3 col)
    {
        Vector3 helper = (System.Math.Abs(axis.Y) < 0.9) ? Vector3.Create(0.0, 1.0, 0.0) : Vector3.Create(1.0, 0.0, 0.0);
        var e1 = axis.Cross(helper);
        e1.Normalize();
        var e2 = axis.Cross(e1);
        e2.Normalize();
        var b = c - (axis * (h / 2L));
        var t = c + (axis * (h / 2L));
        Vector3 at(Vector3 o, double r, long k)
        {
            double a = (k * 2 * System.Math.PI) / sides;
            return o + (e1 * (System.Math.Cos(a) * r)) + (e2 * (System.Math.Sin(a) * r));
        }
        var dark = col * 0.85;
        for (long k = 0; k < sides; k++)
        {
            var b0 = at(b, r0, k);
            var b1 = at(b, r0, k + 1);
            var t0 = at(t, r1, k);
            var t1 = at(t, r1, k + 1);
            Vector3 s = D.IsEven(k) ? col : dark;
            // e1 × e2 = axis: k crece en sentido antihorario alrededor del
            // eje, y este orden mira hacia afuera.
            m.Tri(b0, b1, t1, s, s, s);
            m.Tri(b0, t1, t0, s, s, s);
            m.Tri(t, t0, t1, col, col, col);
            m.Tri(b, b1, b0, dark, dark, dark);
        }
    }

    /// <summary>Esfera chica facetada (8 × 6) de centro [c] y radio [r].</summary>
    public static void Ball(MeshArrays m, Vector3 c, double r, Vector3 col)
    {
        const long seg = 8;
        const long rings = 6;
        Vector3 at(long i, long j)
        {
            double th = (System.Math.PI * i) / rings;
            double ph = (2L * System.Math.PI * j) / seg;
            return c + (Vector3.Create(System.Math.Sin(th) * System.Math.Cos(ph), System.Math.Cos(th), System.Math.Sin(th) * System.Math.Sin(ph)) * r);
        }
        var dark = col * 0.88;
        for (long i = 0; i < rings; i++)
        {
            for (long j = 0; j < seg; j++)
            {
                var a = at(i, j);
                var b = at(i + 1, j);
                var cc = at(i + 1, j + 1);
                var d = at(i, j + 1);
                Vector3 s = D.IsEven((i + j)) ? col : dark;
                m.Tri(a, d, cc, s, s, s);
                m.Tri(a, cc, b, s, s, s);
            }
        }
    }
}
