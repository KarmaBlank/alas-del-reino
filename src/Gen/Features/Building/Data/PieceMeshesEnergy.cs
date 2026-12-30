// Traducido de features/building/data/piece_meshes_energy.dart.
#nullable disable
namespace Worldloom.Features.Building.Data;
using Pieces = global::Worldloom.Features.Building.Domain.Pieces;


/// <summary>Lo que se mueve, cada parte con su origen en el eje de giro.</summary>
public sealed partial class EnergyPart : DartEnum
{
    /// <summary>Las cuatro aspas: giran en z.</summary>
    public static readonly EnergyPart Sails = new("sails", 0);
    /// <summary>El capuchón del molino, con el eje hacia +z.</summary>
    public static readonly EnergyPart Cap = new("cap", 1);
    /// <summary>La rueda de agua: gira en z.</summary>
    public static readonly EnergyPart Wheel = new("wheel", 2);
    /// <summary>El cabezal del taladro: apunta a +z.</summary>
    public static readonly EnergyPart Head = new("head", 3);
    /// <summary>La barrena: gira en z y avanza hacia +z.</summary>
    public static readonly EnergyPart Bit = new("bit", 4);

    public static readonly DartList<EnergyPart> Values = DartList<EnergyPart>.Unmodifiable(new EnergyPart[] { Sails, Cap, Wheel, Head, Bit });

    private EnergyPart(string enumName, long enumIndex) : base(enumName, enumIndex) { }
}

/// <summary>Dónde va cada parte sobre el pie de su pieza (modelo).</summary>
public static partial class EnergyMounts
{
    public const double MillAxle = 2.22;
    public const double MillNose = 0.36;
    public const double WheelAxle = 0.42;
    public const double DrillHead = 0.62;
    /// <summary>La boca del fuego y la punta de la chimenea de la caldera (x, y, z).</summary>
    public const double FireY = 0.15;
    /// <summary>La boca del fuego y la punta de la chimenea de la caldera (x, y, z).</summary>
    public const double FireZ = 0.25;
    /// <summary>La boca del fuego y la punta de la chimenea de la caldera (x, y, z).</summary>
    public const double SmokeX = -0.14;
    /// <summary>La boca del fuego y la punta de la chimenea de la caldera (x, y, z).</summary>
    public const double SmokeY = 1.0;

    /// <summary>Cuánto se aparta el carrete del eje, hacia el costado (modelo).</summary>
    public static double TieSide(string type)
    {
        return ((double)(type switch
        {
            var c1_ when c1_ == Pieces.Caldera => 0.38,
            var c2_ when c2_ == Pieces.Molino => 0.25,
            _ => 0.0,
        }));
    }

    /// <summary>Dónde se ata el hilo (alto, modelo).</summary>
    public static double Tie(string type)
    {
        return ((double)(type switch
        {
            var c4_ when c4_ == Pieces.CorazonTorre => 0.72,
            var c5_ when c5_ == Pieces.Caldera => 0.5,
            var c6_ when c6_ == Pieces.Molino => 1.5,
            var c7_ when c7_ == Pieces.RuedaAgua => 0.86,
            var c8_ when c8_ == Pieces.PosteHilo => 1.5,
            var c9_ when c9_ == Pieces.PosteHierro => 2.4,
            var c10_ when c10_ == Pieces.Taladro => 0.9,
            _ => ((Pieces.Of(type) is { } t12_ ? ((double?)t12_.ModelHeight) : default(double?)) ?? 0.3) + 0.02,
        }));
    }
}
public static partial class PieceMeshesLib
{
    public static readonly Vector3 _amber = Vector3.Create(1.0, 0.74, 0.32);
    public static readonly Vector3 _canvas = Vector3.Create(0.88, 0.82, 0.68);
    [System.ThreadStatic] static DartMap<EnergyPart, MeshArraysOfMeshArrays> _enPartsOwn; [System.ThreadStatic] static bool _enPartsHas;
    public static DartMap<EnergyPart, MeshArraysOfMeshArrays> _enParts
    {
        get { if (!_enPartsHas) { _enPartsOwn = new DartMap<EnergyPart, MeshArraysOfMeshArrays>(); _enPartsHas = true; } return _enPartsOwn; }
        set { _enPartsOwn = value; _enPartsHas = true; }
    }

    /// <summary>Un tronco de cono con caras planas y vetas (tablas) entre dos alturas.</summary>
    public static void _enTower(MeshBuilder b, double r0, double r1, double y0, double y1, long rows, Vector3 color, double mark)
    {
        for (long k = 0; k < rows; k++)
        {
            double r(double t)
            {
                return r0 + (r1 - r0) * t;
            }
            double a = (double)k / rows;
            double c = (double)(k + 1) / rows;
            double h = y1 - y0;
            // Cada hilera monta un poco sobre la de abajo, como tejuelas.
            PieceMeshes._cylinder(b, r(a) + 0.012, r(c), y0 + h * a, y0 + h * c, 8L, color * (0.9 + 0.14 * PieceMeshesLib._v2Hash(k, 211L)), mark);
        }
    }

    public static void _enMill(MeshBuilder b)
    {
        // Zócalo de piedra en dos hiladas.
        PieceMeshes._cylinder(b, 0.4, 0.38, (-PieceMeshes.Skirt) * 2L, 0.14, 8L, PieceMeshes._stone * 0.82, SurfaceMark.Stone);
        PieceMeshes._cylinder(b, 0.37, 0.35, 0.14, 0.28, 8L, PieceMeshes._stone * 0.96, SurfaceMark.Stone);
        PieceMeshesLib._enTower(b, 0.32, 0.2, 0.28, 2.08, 9L, PieceMeshes._woodLight, SurfaceMark.Bark);
        // Aro de arriba, donde se apoya el capuchón.
        PieceMeshes._cylinder(b, 0.23, 0.23, 2.05, 2.1, 8L, PieceMeshes._woodDark, SurfaceMark.Plain);
        // Puerta y dos ventanitas.
        PieceMeshes.Box(b, Vector3.Create(-0.085, 0.0, 0.3), Vector3.Create(0.085, 0.42, 0.385), PieceMeshes._woodDark, SurfaceMark.Bark);
        PieceMeshes.Box(b, Vector3.Create(-0.065, 0.02, 0.38), Vector3.Create(0.065, 0.39, 0.392), PieceMeshes._wood, SurfaceMark.Bark);
        foreach (var it13_ in DartList<(double, double)>.Unmodifiable(new (double, double)[] { (0.98, 0.262), (1.5, 0.228) }))
        {
            double y = it13_.Item1;
            double z = it13_.Item2;
            PieceMeshes.Box(b, Vector3.Create(-0.05, y, z - 0.05), Vector3.Create(0.05, y + 0.12, z), PieceMeshes._woodDark, SurfaceMark.Plain);
            PieceMeshes.Box(b, Vector3.Create(-0.034, y + 0.016, z - 0.04), Vector3.Create(0.034, y + 0.104, z + 0.004), PieceMeshes._glow, SurfaceMark.Plain);
        }
        PieceMeshesLib._enBobbin(b, Vector3.Create(0.25, 1.5, 0.0));
    }

    /// <summary>El carrete de cobre donde se ata el hilo.</summary>
    public static void _enBobbin(MeshBuilder b, Vector3 at)
    {
        var m = new MeshBuilder();
        PieceMeshes._cylinder(m, 0.05, 0.05, -0.055, -0.04, 8L, PieceMeshes._copper, SurfaceMark.Plain);
        PieceMeshes._cylinder(m, 0.028, 0.028, -0.04, 0.04, 8L, PieceMeshesLib._amber, SurfaceMark.Plain);
        PieceMeshes._cylinder(m, 0.05, 0.05, 0.04, 0.055, 8L, PieceMeshes._copper, SurfaceMark.Plain);
        PieceMeshes._appendTransformed(b, m.Build(), Matrix4.TranslationValues(at.X, at.Y, at.Z));
    }

    /// <summary>
    /// La caldera: hogar de piedra con la boca al frente, olla de cobre con
    /// zunchos, chimenea y el carrete donde nace el hilo.
    /// </summary>
    public static void _enBoiler(MeshBuilder b)
    {
        const double s = 0.29;
        const double m = 0.3;
        var stone = PieceMeshes._stone;
        void block(double x0, double x1, double y0, double y1, double z0, double z1, long k)
        {
            PieceMeshes.Box(b, Vector3.Create(x0, y0, z0), Vector3.Create(x1, y1, z1), stone * (0.8 + 0.2 * PieceMeshesLib._v2Hash(k, 229L)), SurfaceMark.Stone);
        }
        block((-s) - 0.03, s + 0.03, (-PieceMeshes.Skirt) * 2L, 0.05, (-s) - 0.03, s + 0.03, 0L);
        // Dos lados y el fondo por hiladas trabadas; al frente, la boca.
        for (long row = 0; row < 3; row++)
        {
            double y = 0.05 + row * 0.09;
            double cut = D.IsEven(row) ? 0.04 : -0.06;
            foreach (double side in DartList<double>.Unmodifiable(new double[] { -1.0, 1.0 }))
            {
                double x0 = (side < 0L) ? -s : 0.15;
                double x1 = (side < 0L) ? -0.15 : s;
                block(x0, x1, y, y + 0.086, cut, s, row * 7 + ((side < 0L) ? 1L : 2L));
                block(x0, x1, y, y + 0.086, -s, cut - 0.004, row * 7 + ((side < 0L) ? 3L : 4L));
            }
            block(-0.15, 0.15, y, y + 0.086, -s, -0.16, row * 7 + 5);
        }
        // El hueco, tiznado, y el dintel.
        PieceMeshes.Box(b, Vector3.Create(-0.15, 0.05, -0.16), Vector3.Create(0.15, 0.06, 0.2), Vector3.Create(0.05, 0.04, 0.04), SurfaceMark.Plain);
        PieceMeshes.Box(b, Vector3.Create(-0.15, 0.06, -0.165), Vector3.Create(0.15, 0.32, -0.155), Vector3.Create(0.06, 0.045, 0.04), SurfaceMark.Plain);
        block((-s) - 0.015, s + 0.015, 0.32, 0.4, (-s) - 0.015, s + 0.015, 40L);
        // La olla: cobre abombado con dos zunchos de hierro y su tapa.
        var pot = DartList<(double, double)>.Unmodifiable(new (double, double)[]
        {
            (0.4, 0.2),
            (0.48, 0.25),
            (0.62, 0.26),
            (0.72, 0.22),
            (0.78, 0.1),
        });
        for (long i = 0; i + 1 < pot.Length; i++)
        {
            PieceMeshes._cylinder(b, pot[i].Item2, pot[i + 1].Item2, pot[i].Item1, pot[i + 1].Item1, 10L, PieceMeshes._copper * (0.94 + 0.05 * i), SurfaceMark.Plain);
        }
        foreach (double y in DartList<double>.Unmodifiable(new double[] { 0.47, 0.61 }))
        {
            PieceMeshes._cylinder(b, 0.268, 0.268, y, y + 0.022, 10L, PieceMeshes._iron, SurfaceMark.Plain);
        }
        PieceMeshes._cylinder(b, 0.045, 0.03, 0.78, 0.84, 8L, PieceMeshes._iron, SurfaceMark.Plain);
        // La chimenea, atrás a un lado, y el brazo del carrete al otro.
        var flue = new MeshBuilder();
        PieceMeshes._cylinder(flue, 0.05, 0.045, 0.38, 0.93, 8L, PieceMeshes._iron, SurfaceMark.Plain);
        PieceMeshes._cylinder(flue, 0.065, 0.065, 0.93, 0.98, 8L, PieceMeshes._iron * 0.8, SurfaceMark.Plain);
        PieceMeshes._appendTransformed(b, flue.Build(), Matrix4.TranslationValues(EnergyMounts.SmokeX, 0.0, -0.24));
        PieceMeshesLib._stBar(b, Vector3.Create(m - 0.06, 0.5, 0.0), Vector3.Create(m + 0.08, 0.5, 0.0), 0.014, PieceMeshes._iron, SurfaceMark.Plain);
        PieceMeshesLib._enBobbin(b, Vector3.Create(m + 0.08, 0.5, 0.0));
    }

    /// <summary>
    /// El corazón de una torre: pedestal hondo de sillar, cuatro costillas de
    /// piedra que se abren y sostienen la luz, y el aro de cobre del hilo.
    /// </summary>
    public static void _enHeart(MeshBuilder b)
    {
        var stone = PieceMeshes._stone;
        void drum(double r0, double r1, double y0, double y1, double shade)
        {
            PieceMeshes._cylinder(b, r0, r1, y0, y1, 8L, stone * shade, SurfaceMark.Stone);
        }
        drum(0.3, 0.3, (-PieceMeshes.Skirt) * 4L, 0.04, 0.72);
        drum(0.3, 0.24, 0.04, 0.12, 0.86);
        drum(0.17, 0.13, 0.12, 0.5, 0.94);
        drum(0.13, 0.21, 0.5, 0.62, 0.86);
        PieceMeshes._cylinder(b, 0.215, 0.215, 0.62, 0.66, 12L, PieceMeshes._copper, SurfaceMark.Plain);
        for (long i = 0; i < 4; i++)
        {
            double a = ((i * System.Math.PI) / 2L) + (System.Math.PI / 4L);
            var d = Vector3.Create(System.Math.Cos(a), 0.0, System.Math.Sin(a));
            var p = (d * 0.17) + Vector3.Create(0.0, 0.64, 0.0);
            // Un arco que sale y vuelve: cinco tramos de un seno.
            for (long k = 1; k <= 5; k++)
            {
                double t = (double)k / 5;
                var q = (d * (0.17 + 0.09 * System.Math.Sin(System.Math.PI * t) - 0.05 * t)) + Vector3.Create(0.0, 0.64 + 0.36 * t, 0.0);
                PieceMeshesLib._stBar(b, p, q, 0.032 - 0.014 * t, stone * (0.9 + 0.1 * t), SurfaceMark.Stone);
                p = q;
            }
        }
    }

    /// <summary>
    /// El rodillo de las cintas (`cintas.md` §4): un disco de madera que asoma
    /// apenas sobre la banda, su eje de cobre y tres patas abiertas.
    /// </summary>
    public static void _enRoller(MeshBuilder b)
    {
        var wood = Vector3.Create(0.5, 0.31, 0.16);
        PieceMeshes._cylinder(b, 0.17, 0.17, 0.31, 0.365, 14L, wood, SurfaceMark.Bark);
        PieceMeshes._cylinder(b, 0.05, 0.05, 0.365, 0.43, 10L, PieceMeshes._copper, SurfaceMark.Plain);
        for (long i = 0; i < 3; i++)
        {
            double a = ((i * 2 * System.Math.PI) / 3L) + (System.Math.PI / 6L);
            var d = Vector3.Create(System.Math.Cos(a), 0.0, System.Math.Sin(a));
            PieceMeshesLib._stBar(b, (d * 0.09) + Vector3.Create(0.0, 0.32, 0.0), (d * 0.18) + Vector3.Create(0.0, -PieceMeshes.Skirt, 0.0), 0.02, wood * 0.8, SurfaceMark.Bark);
        }
    }

    public static void _enPost(MeshBuilder b)
    {
        PieceMeshes._cylinder(b, 0.07, 0.055, -PieceMeshes.Skirt, 0.07, 6L, PieceMeshes._stone * 0.9, SurfaceMark.Stone);
        PieceMeshes._cylinder(b, 0.034, 0.024, 0.05, 1.44, 6L, PieceMeshes._wood, SurfaceMark.Bark);
        // Dos riostras y la cruz de arriba.
        PieceMeshes.Box(b, Vector3.Create(-0.13, 1.3, -0.014), Vector3.Create(0.13, 1.33, 0.014), PieceMeshes._woodDark, SurfaceMark.Bark);
        foreach (double s in DartList<double>.Unmodifiable(new double[] { -1.0, 1.0 }))
        {
            PieceMeshesLib._stBar(b, Vector3.Create(0.0, 1.17, 0.0), Vector3.Create(0.1 * s, 1.31, 0.0), 0.008, PieceMeshes._woodDark, SurfaceMark.Plain);
        }
        PieceMeshesLib._enBobbin(b, Vector3.Create(0.0, 1.5, 0.0));
    }

    /// <summary>
    /// El poste de hierro (§5.2): zócalo de piedra, cuatro montantes que se
    /// cierran hacia arriba, aros de cobre y dos crucetas cruzadas.
    /// </summary>
    public static void _enIronPost(MeshBuilder b)
    {
        // Hierro negro de forja: el gris azulado de las herramientas, a este
        // tamaño, se veía azul.
        var iron = Vector3.Create(0.17, 0.165, 0.165);
        var copper = PieceMeshes._copper;
        PieceMeshes._cylinder(b, 0.17, 0.14, -PieceMeshes.Skirt, 0.1, 8L, PieceMeshes._stone * 0.9, SurfaceMark.Stone);
        // Medio ancho a una altura: se cierra de 0,1 a 0,022.
        double half(double y)
        {
            return 0.1 - 0.078 * (y / 2.2);
        }
        Vector3 leg(long k, double y)
        {
            double a = (System.Math.PI / 4L) + ((k * System.Math.PI) / 2L);
            double r = half(y) * D.Sqrt2;
            return Vector3.Create(System.Math.Cos(a) * r, y, System.Math.Sin(a) * r);
        }
        const long rows = 5;
        for (long k = 0; k < 4; k++)
        {
            PieceMeshesLib._stBar(b, leg(k, 0.06), leg(k, 2.2), 0.016, iron, SurfaceMark.Plain);
            // Las riostras suben en zigzag, cada cara a contramano de la de al lado.
            for (long i = 0; i < rows; i++)
            {
                double y0 = 0.1 + i * 0.4;
                double y1 = y0 + 0.4;
                bool flip = D.IsEven((i + k));
                PieceMeshesLib._stBar(b, leg(flip ? k : k + 1, y0), leg(flip ? k + 1 : k, y1), 0.007, iron * 0.85, SurfaceMark.Plain);
            }
        }
        foreach (double y in DartList<double>.Unmodifiable(new double[] { 0.72, 1.5, 2.16 }))
        {
            double r = half(y) * D.Sqrt2 + 0.012;
            PieceMeshes._cylinder(b, r, r, y, y + 0.035, 8L, copper, SurfaceMark.Plain);
        }
        PieceMeshes.Box(b, Vector3.Create(-0.24, 2.04, -0.014), Vector3.Create(0.24, 2.07, 0.014), iron, SurfaceMark.Plain);
        PieceMeshes.Box(b, Vector3.Create(-0.014, 2.0, -0.24), Vector3.Create(0.014, 2.03, 0.24), iron, SurfaceMark.Plain);
        PieceMeshes._cylinder(b, 0.02, 0.016, 2.19, 2.36, 6L, iron, SurfaceMark.Plain);
        PieceMeshesLib._enBobbin(b, Vector3.Create(0.0, 2.4, 0.0));
    }

    /// <summary>Las patas de la rueda de agua: bajan hasta el fondo.</summary>
    public static void _enWheelStand(MeshBuilder b)
    {
        const double deep = -1.3;
        foreach (double z in DartList<double>.Unmodifiable(new double[] { -0.2, 0.2 }))
        {
            foreach (double s in DartList<double>.Unmodifiable(new double[] { -1.0, 1.0 }))
            {
                PieceMeshesLib._stBar(b, Vector3.Create(s * 0.72, deep, z * 1.25), Vector3.Create(s * 0.02, 0.5, z), 0.028, PieceMeshes._woodDark, SurfaceMark.Bark);
            }
            PieceMeshes.Box(b, Vector3.Create(-0.09, 0.36, z - 0.035), Vector3.Create(0.09, 0.5, z + 0.035), PieceMeshes._wood, SurfaceMark.Bark);
            PieceMeshes.Box(b, Vector3.Create(-0.02, 0.5, z - 0.018), Vector3.Create(0.02, 0.8, z + 0.018), PieceMeshes._woodDark, SurfaceMark.Bark);
        }
        PieceMeshes.Box(b, Vector3.Create(-0.022, 0.78, -0.24), Vector3.Create(0.022, 0.82, 0.24), PieceMeshes._woodDark, SurfaceMark.Bark);
        PieceMeshesLib._enBobbin(b, Vector3.Create(0.0, 0.86, 0.0));
    }

    public static void _enDrillStand(MeshBuilder b)
    {
        // Tres patas abiertas, un aro y la torre corta.
        for (long k = 0; k < 3; k++)
        {
            double a = (System.Math.PI / 2L) + ((k * 2 * System.Math.PI) / 3L);
            var foot = Vector3.Create(System.Math.Cos(a) * 0.3, -0.08, System.Math.Sin(a) * 0.3);
            PieceMeshesLib._stBar(b, foot, Vector3.Create(foot.X * 0.25, 0.52, foot.Z * 0.25), 0.024, PieceMeshes._woodDark, SurfaceMark.Bark);
            PieceMeshes.Box(b, Vector3.Create(foot.X - 0.05, -PieceMeshes.Skirt, foot.Z - 0.05), Vector3.Create(foot.X + 0.05, 0.03, foot.Z + 0.05), PieceMeshes._stone * 0.85, SurfaceMark.Stone);
        }
        PieceMeshes._cylinder(b, 0.12, 0.12, 0.42, 0.47, 8L, PieceMeshes._iron, SurfaceMark.Plain);
        PieceMeshes._cylinder(b, 0.06, 0.05, 0.47, 0.86, 8L, PieceMeshes._copper, SurfaceMark.Plain);
        PieceMeshesLib._enBobbin(b, Vector3.Create(0.0, 0.9, 0.0));
    }

    /// <summary>Una vara redonda de [a] a [c].</summary>
    public static void _enRod(MeshBuilder b, Vector3 a, Vector3 c, double r, Vector3 color, double mark = 1.0)
    {
        PieceMeshesLib._stBar(b, a, c, r, color, mark);
    }

    public static MeshBuilder _enSails()
    {
        var b = new MeshBuilder();
        const double @long = 1.02;
        for (long k = 0; k < 4; k++)
        {
            double a = (k * System.Math.PI) / 2L;
            var u = Vector3.Create(System.Math.Cos(a), System.Math.Sin(a), 0.0);
            var v = Vector3.Create(-System.Math.Sin(a), System.Math.Cos(a), 0.0);
            PieceMeshesLib._enRod(b, u * 0.02, u * @long, 0.016, PieceMeshes._woodDark);
            // El paño: tres franjas alabeadas (más inclinadas cerca del eje) sobre
            // un enrejado, como un molino de verdad.
            const long n = 5;
            Vector3 at(long i, double w)
            {
                double t = (double)i / n;
                double twist = 0.42 - 0.3 * t;
                return (u * (0.2 + (@long - 0.24) * t)) + (v * (w * System.Math.Cos(twist))) + Vector3.Create(0.0, 0.0, 0.018 - w * System.Math.Sin(twist));
            }
            for (long i = 0; i < n; i++)
            {
                var p = DartList<Vector3>.Of(new Vector3[] { at(i, 0.012), at(i + 1, 0.012), at(i + 1, 0.2), at(i, 0.2) });
                var col = PieceMeshesLib._canvas * (D.IsEven(i) ? 1.0 : 0.93);
                PieceMeshes._tri(b, p[0], p[1], p[2], col);
                PieceMeshes._tri(b, p[0], p[2], p[3], col);
                PieceMeshes._tri(b, p[2], p[1], p[0], col * 0.9);
                PieceMeshes._tri(b, p[3], p[2], p[0], col * 0.9);
                PieceMeshesLib._enRod(b, at(i, 0.0), at(i, 0.21), 0.006, PieceMeshes._wood);
            }
            PieceMeshesLib._enRod(b, at(n, 0.0), at(n, 0.21), 0.006, PieceMeshes._wood);
            PieceMeshesLib._enRod(b, at(0L, 0.205), at(n, 0.205), 0.006, PieceMeshes._wood);
        }
        // El cubo de cobre.
        var hub = new MeshBuilder();
        PieceMeshes._cylinder(hub, 0.075, 0.05, -0.03, 0.06, 8L, PieceMeshes._copper, SurfaceMark.Plain);
        PieceMeshes._appendTransformed(b, hub.Build(), Matrix4.RotationX(System.Math.PI / 2L));
        return b;
    }

    public static MeshBuilder _enCap()
    {
        var b = new MeshBuilder();
        PieceMeshes._cylinder(b, 0.25, 0.23, -0.12, 0.06, 8L, PieceMeshes._wood, SurfaceMark.Plain);
        PieceMeshes._cylinder(b, 0.28, 0.0, 0.06, 0.36, 8L, PieceMeshes._cloth * 0.9, SurfaceMark.Plain);
        PieceMeshesLib._enRod(b, Vector3.Create(0.0, 0.0, 0.1), Vector3.Create(0.0, 0.0, 0.36), 0.026, PieceMeshes._iron);
        // La cola que lo pone de cara al viento.
        PieceMeshesLib._enRod(b, Vector3.Create(0.0, 0.02, -0.2), Vector3.Create(0.0, 0.02, -0.5), 0.012, PieceMeshes._woodDark);
        PieceMeshes.Box(b, Vector3.Create(-0.008, -0.06, -0.62), Vector3.Create(0.008, 0.12, -0.44), PieceMeshes._cloth, SurfaceMark.Plain);
        return b;
    }

    public static MeshBuilder _enWheel()
    {
        var b = new MeshBuilder();
        const long n = 12;
        const double r = 0.62;
        const double half = 0.13;
        Vector3 p(double a, double k, double z)
        {
            return Vector3.Create(System.Math.Cos(a) * k, System.Math.Sin(a) * k, z);
        }
        for (long i = 0; i < n; i++)
        {
            double a = (i * 2 * System.Math.PI) / n;
            double c = ((i + 1) * 2 * System.Math.PI) / n;
            foreach (double z in DartList<double>.Unmodifiable(new double[] { -half, half }))
            {
                PieceMeshesLib._enRod(b, p(a, r, z), p(c, r, z), 0.018, PieceMeshes._woodDark);
                PieceMeshesLib._enRod(b, p(a, r * 0.76, z), p(c, r * 0.76, z), 0.012, PieceMeshes._wood);
                if (D.IsEven(i))
                {
                    PieceMeshesLib._enRod(b, p(a, 0.03, z), p(a, r, z), 0.014, PieceMeshes._wood);
                }
            }
            // Las paletas, un poco echadas: así se ve hacia dónde gira.
            var q = DartList<Vector3>.Of(new Vector3[]
            {
                p(a, r * 0.74, -half),
                p(a, r * 0.74, half),
                p(a + 0.14, r * 1.06, half),
                p(a + 0.14, r * 1.06, -half),
            });
            var col = PieceMeshes._woodLight * (0.86 + 0.16 * PieceMeshesLib._v2Hash(i, 223L));
            PieceMeshes._tri(b, q[0], q[1], q[2], col);
            PieceMeshes._tri(b, q[0], q[2], q[3], col);
            PieceMeshes._tri(b, q[2], q[1], q[0], col * 0.88);
            PieceMeshes._tri(b, q[3], q[2], q[0], col * 0.88);
        }
        PieceMeshesLib._enRod(b, Vector3.Create(0.0, 0.0, -0.27), Vector3.Create(0.0, 0.0, 0.27), 0.028, PieceMeshes._iron);
        return b;
    }

    public static MeshBuilder _enHead()
    {
        var b = new MeshBuilder();
        PieceMeshes.Box(b, Vector3.Create(-0.085, -0.085, -0.2), Vector3.Create(0.085, 0.085, 0.12), PieceMeshes._copper, SurfaceMark.Plain);
        foreach (double z in DartList<double>.Unmodifiable(new double[] { -0.15, -0.04, 0.07 }))
        {
            PieceMeshes.Box(b, Vector3.Create(-0.094, -0.094, z - 0.014), Vector3.Create(0.094, 0.094, z + 0.014), PieceMeshes._iron, SurfaceMark.Plain);
        }
        PieceMeshes.Box(b, Vector3.Create(-0.055, -0.055, 0.12), Vector3.Create(0.055, 0.055, 0.2), PieceMeshes._iron, SurfaceMark.Plain);
        return b;
    }

    public static MeshBuilder _enBit()
    {
        var b = new MeshBuilder();
        // El eje y una hélice que se afina hacia la punta, en z de −0,5 a 0.
        PieceMeshesLib._enRod(b, Vector3.Create(0.0, 0.0, -0.95), Vector3.Create(0.0, 0.0, -0.02), 0.02, PieceMeshesLib._steel);
        const double turns = 3.5;
        const long n = 28;
        Vector3 at(long i, double k)
        {
            double t = (double)i / n;
            double a = t * turns * 2L * System.Math.PI;
            double r = 0.085 * (1L - 0.8 * t * t) * k;
            return Vector3.Create(System.Math.Cos(a) * r, System.Math.Sin(a) * r, (-0.5) + 0.5 * t);
        }
        for (long i = 0; i < n; i++)
        {
            var p = DartList<Vector3>.Of(new Vector3[] { at(i, 0.1), at(i, 1.0), at(i + 1, 1.0), at(i + 1, 0.1) });
            Vector3 col = ((D.Mod(i, 4)) < 2) ? PieceMeshesLib._edge : PieceMeshesLib._steel;
            PieceMeshes._tri(b, p[0], p[1], p[2], col);
            PieceMeshes._tri(b, p[0], p[2], p[3], col);
            PieceMeshes._tri(b, p[2], p[1], p[0], col * 0.8);
            PieceMeshes._tri(b, p[3], p[2], p[0], col * 0.8);
        }
        return b;
    }

    /// <summary>La malla de una parte móvil, en unidades de modelo.</summary>
    public static MeshArraysOfMeshArrays EnergyPartOf(EnergyPart p)
    {
        return (PieceMeshesLib._enParts[p] ??= ((MeshBuilder)(p switch
        {
            var c14_ when c14_ == EnergyPart.Sails => PieceMeshesLib._enSails(),
            var c15_ when c15_ == EnergyPart.Cap => PieceMeshesLib._enCap(),
            var c16_ when c16_ == EnergyPart.Wheel => PieceMeshesLib._enWheel(),
            var c17_ when c17_ == EnergyPart.Head => PieceMeshesLib._enHead(),
            var c18_ when c18_ == EnergyPart.Bit => PieceMeshesLib._enBit(),
        })).Build());
    }
}
