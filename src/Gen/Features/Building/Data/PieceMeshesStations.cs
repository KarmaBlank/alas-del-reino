// Traducido de features/building/data/piece_meshes_stations.dart.
#nullable disable
namespace Worldloom.Features.Building.Data;

public static partial class PieceMeshesLib
{
    // Las estaciones de crafteo (`estaciones.md` §1, §3): mesa de trabajo,
    // telar y yunque, y lo que se suma al horno y a la mesa de cantero.
    // Facetadas como el resto de la obra; unidades de modelo, +z al frente.
    public static readonly Vector3 _rope = Vector3.Create(0.84, 0.74, 0.52);
    public static readonly Vector3 _wool = Vector3.Create(0.9, 0.86, 0.78);
    public static readonly Vector3 _clothBlue = Vector3.Create(0.32, 0.48, 0.62);
    public static readonly Vector3 _leather = Vector3.Create(0.5, 0.32, 0.2);
    public static readonly Vector3 _coal = Vector3.Create(0.16, 0.14, 0.13);
    public static readonly Vector3 _steel = Vector3.Create(0.42, 0.44, 0.5);
    public static readonly Vector3 _edge = Vector3.Create(0.78, 0.8, 0.84);

    /// <summary>
    /// Un cilindro acostado a lo largo de x, de [x0] a [x1], con eje en
    /// (y, z).
    /// </summary>
    public static void _stLog(MeshBuilder b, double x0, double x1, double y, double z, double r, Vector3 color, double mark, long sides = 6)
    {
        var m = new MeshBuilder();
        PieceMeshes._cylinder(m, r, r, x0, x1, sides, color, mark);
        // y del cilindro → x del mundo: giro de −90° en z, luego al eje.
        PieceMeshes._appendTransformed(b, m.Build(), D.Also(Matrix4.TranslationValues(0.0, y, z), o1_ => { o1_.Multiply(Matrix4.RotationZ((-System.Math.PI) / 2L)); }));
    }

    /// <summary>Una caja delgada entre dos puntos (un hilo o una vara).</summary>
    public static void _stBar(MeshBuilder b, Vector3 a, Vector3 c, double w, Vector3 color, double mark)
    {
        var d = c - a;
        double len = d.Length;
        if (len < 1e-6)
        {
            return;
        }
        var m = new MeshBuilder();
        PieceMeshes.Box(m, Vector3.Create(-w, 0.0, -w), Vector3.Create(w, len, w), color, mark);
        var y = d / len;
        Vector3 @ref = (System.Math.Abs(y.X) < 0.9) ? Vector3.Create(1.0, 0.0, 0.0) : Vector3.Create(0.0, 0.0, 1.0);
        var z = @ref.Cross(y);
        z.Normalize();
        var x = y.Cross(z);
        x.Normalize();
        PieceMeshes._appendTransformed(b, m.Build(), Matrix4.Columns(Vector4.Create(x.X, x.Y, x.Z, 0.0), Vector4.Create(y.X, y.Y, y.Z, 0.0), Vector4.Create(z.X, z.Y, z.Z, 0.0), Vector4.Create(a.X, a.Y, a.Z, 1.0)));
    }

    /// <summary>
    /// Mesa de trabajo: tablero de tres tablones, patas con travesaños,
    /// estante con una tabla, prensa en una punta y herramientas encima
    /// (serrucho, mazo, formón) con virutas.
    /// </summary>
    public static void _stWorkbench(MeshBuilder b)
    {
        const double hx = 0.13;
        const double hz = 0.08;
        const double top = 0.14;
        // Tablero: tres tablones de tono distinto.
        for (long k = 0; k < 3; k++)
        {
            double z0 = (-hz) + k * ((2L * hz) / 3L);
            double z1 = z0 + ((2L * hz) / 3L) - 0.002;
            PieceMeshes.Box(b, Vector3.Create(-hx, top - 0.024, z0), Vector3.Create(hx, top - 0.001 * k, z1), PieceMeshes._woodLight * (0.94 + 0.05 * k), SurfaceMark.Bark);
        }
        // Patas y travesaños.
        foreach (double x in DartList<double>.Of(new double[] { (-hx) + 0.02, hx - 0.02 }))
        {
            foreach (double z in DartList<double>.Of(new double[] { (-hz) + 0.018, hz - 0.018 }))
            {
                PieceMeshes.Box(b, Vector3.Create(x - 0.012, -0.05, z - 0.012), Vector3.Create(x + 0.012, top - 0.024, z + 0.012), PieceMeshes._woodDark, SurfaceMark.Bark);
            }
            PieceMeshes.Box(b, Vector3.Create(x - 0.008, 0.05, (-hz) + 0.02), Vector3.Create(x + 0.008, 0.062, hz - 0.02), PieceMeshes._woodDark, SurfaceMark.Bark);
        }
        // Estante con una tabla de repuesto.
        PieceMeshes.Box(b, Vector3.Create((-hx) + 0.02, 0.04, (-hz) + 0.02), Vector3.Create(hx - 0.02, 0.05, hz - 0.02), PieceMeshes._wood, SurfaceMark.Bark);
        PieceMeshes.Box(b, Vector3.Create(-0.09, 0.05, -0.04), Vector3.Create(0.07, 0.062, 0.0), PieceMeshes._woodLight * 1.05, SurfaceMark.Bark);
        // Prensa en la punta derecha: mordaza y husillo.
        PieceMeshes.Box(b, Vector3.Create(hx - 0.012, top - 0.05, hz - 0.03), Vector3.Create(hx + 0.012, top, hz + 0.002), PieceMeshes._woodDark, SurfaceMark.Bark);
        PieceMeshesLib._stLog(b, hx - 0.02, hx + 0.04, top - 0.03, hz - 0.014, 0.005, PieceMeshes._iron, SurfaceMark.Plain);
        // Serrucho: hoja con dientes y mango.
        PieceMeshes.Box(b, Vector3.Create(-0.11, top, 0.012), Vector3.Create(-0.03, top + 0.004, 0.05), PieceMeshesLib._edge, SurfaceMark.Plain);
        for (long k = 0; k < 6; k++)
        {
            double x = (-0.105) + k * 0.013;
            PieceMeshes._triOut(b, Vector3.Create(x, top + 0.004, 0.05), Vector3.Create(x + 0.012, top + 0.004, 0.05), Vector3.Create(x + 0.006, top + 0.004, 0.056), Vector3.Create(x + 0.006, top, 0.05), PieceMeshesLib._edge * 0.9, SurfaceMark.Plain);
        }
        PieceMeshes.Box(b, Vector3.Create(-0.03, top, 0.016), Vector3.Create(-0.006, top + 0.012, 0.046), PieceMeshes._woodDark, SurfaceMark.Bark);
        // Mazo: cabeza y mango.
        PieceMeshesLib._stLog(b, 0.035, 0.075, top + 0.016, -0.035, 0.016, PieceMeshes._wood, SurfaceMark.Bark, sides: 7L);
        PieceMeshesLib._stBar(b, Vector3.Create(0.055, top + 0.006, -0.03), Vector3.Create(0.11, top + 0.006, 0.02), 0.005, PieceMeshes._woodDark, SurfaceMark.Bark);
        // Formón.
        PieceMeshesLib._stBar(b, Vector3.Create(-0.01, top + 0.004, -0.06), Vector3.Create(0.03, top + 0.004, -0.06), 0.003, PieceMeshesLib._steel, SurfaceMark.Plain);
        PieceMeshesLib._stBar(b, Vector3.Create(-0.035, top + 0.005, -0.06), Vector3.Create(-0.01, top + 0.005, -0.06), 0.005, PieceMeshes._woodDark, SurfaceMark.Bark);
        // Virutas: rizos chicos sobre el tablero.
        for (long k = 0; k < 5; k++)
        {
            double x = 0.0 + PieceMeshes._hash(k, 41L) * 0.09;
            double z = (-0.06) + PieceMeshes._hash(k, 42L) * 0.1;
            PieceMeshes._rough(b, Vector3.Create(x, top, z), Vector3.Create(x + 0.012, top + 0.006, z + 0.008), PieceMeshes._woodLight * 1.15, SurfaceMark.Plain, 900 + k, jitter: 0.35);
        }
    }

    /// <summary>
    /// Telar: dos montantes, plegadores de atrás (urdimbre) y de adelante
    /// (tela enrollada), los hilos de la urdimbre, el lizo, la tela a medio
    /// tejer, la lanzadera y un ovillo en el piso.
    /// </summary>
    public static void _stLoom(MeshBuilder b)
    {
        const double hx = 0.1;
        const double top = 0.22;
        foreach (double x in DartList<double>.Of(new double[] { -hx, hx }))
        {
            // Montante con pie en cruz.
            PieceMeshes.Box(b, Vector3.Create(x - 0.012, -0.05, -0.01), Vector3.Create(x + 0.012, top, 0.01), PieceMeshes._woodDark, SurfaceMark.Bark);
            PieceMeshes.Box(b, Vector3.Create(x - 0.014, 0.0, -0.09), Vector3.Create(x + 0.014, 0.02, 0.09), PieceMeshes._woodDark, SurfaceMark.Bark);
            // Brazos que llevan los plegadores.
            PieceMeshes.Box(b, Vector3.Create(x - 0.008, 0.09, -0.08), Vector3.Create(x + 0.008, 0.102, 0.08), PieceMeshes._wood, SurfaceMark.Bark);
        }
        // Viga de arriba (lleva el lizo).
        PieceMeshesLib._stLog(b, (-hx) - 0.015, hx + 0.015, top - 0.008, 0.0, 0.011, PieceMeshes._wood, SurfaceMark.Bark);
        // Plegador de urdimbre atrás, con hilo enrollado.
        PieceMeshesLib._stLog(b, -hx, hx, 0.11, -0.072, 0.012, PieceMeshes._woodDark, SurfaceMark.Bark);
        PieceMeshesLib._stLog(b, (-hx) + 0.012, hx - 0.012, 0.11, -0.072, 0.017, PieceMeshesLib._wool, SurfaceMark.Plain, sides: 8L);
        // Plegador de tela adelante, con la tela enrollada.
        PieceMeshesLib._stLog(b, -hx, hx, 0.11, 0.072, 0.012, PieceMeshes._woodDark, SurfaceMark.Bark);
        PieceMeshesLib._stLog(b, (-hx) + 0.012, hx - 0.012, 0.11, 0.072, 0.02, PieceMeshesLib._clothBlue, SurfaceMark.Plain, sides: 8L);
        // Urdimbre: hilos de atrás al lizo y del lizo a la tela.
        const long threads = 9;
        for (long k = 0; k < threads; k++)
        {
            double x = (-hx) + 0.02 + ((k * (2L * hx - 0.04)) / (threads - 1));
            double up = D.IsEven(k) ? 0.012 : -0.012;
            PieceMeshesLib._stBar(b, Vector3.Create(x, 0.128, -0.072), Vector3.Create(x, 0.13 + up, -0.005), 0.0016, PieceMeshesLib._wool, SurfaceMark.Plain);
            PieceMeshesLib._stBar(b, Vector3.Create(x, 0.13 + up, -0.005), Vector3.Create(x, 0.122, 0.03), 0.0016, PieceMeshesLib._wool, SurfaceMark.Plain);
        }
        // Lizo: un marco colgado de la viga.
        PieceMeshes.Box(b, Vector3.Create((-hx) + 0.01, 0.15, -0.012), Vector3.Create(hx - 0.01, 0.158, 0.0), PieceMeshes._woodLight, SurfaceMark.Bark);
        foreach (double x in DartList<double>.Of(new double[] { (-hx) + 0.015, hx - 0.015 }))
        {
            PieceMeshesLib._stBar(b, Vector3.Create(x, 0.158, -0.006), Vector3.Create(x, top - 0.012, -0.006), 0.002, PieceMeshesLib._rope, SurfaceMark.Plain);
        }
        // La tela a medio tejer, a rayas, hasta el plegador.
        for (long k = 0; k < 4; k++)
        {
            double z0 = 0.03 + k * 0.01;
            PieceMeshes.Box(b, Vector3.Create((-hx) + 0.016, 0.118 - k * 0.002, z0), Vector3.Create(hx - 0.016, 0.124 - k * 0.002, z0 + 0.0105), D.IsEven(k) ? PieceMeshesLib._clothBlue : PieceMeshesLib._wool, SurfaceMark.Plain);
        }
        // Lanzadera sobre la tela.
        PieceMeshes._rough(b, Vector3.Create(-0.03, 0.124, 0.035), Vector3.Create(0.03, 0.134, 0.047), PieceMeshes._woodLight, SurfaceMark.Bark, 911L, jitter: 0.1);
        // Ovillo y un cesto de lana al pie.
        PieceMeshes._gem(b, Vector3.Create(0.07, 0.02, 0.1), 0.02, PieceMeshesLib._wool);
        PieceMeshes._gem(b, Vector3.Create(0.095, 0.016, 0.085), 0.015, PieceMeshesLib._clothBlue);
        PieceMeshes._cylinder(b, 0.03, 0.035, -0.01, 0.03, 8L, PieceMeshes._straw * 0.9, SurfaceMark.Bark);
    }

    /// <summary>
    /// Yunque y forja: el yunque de hierro (cintura, mesa y cuerno) sobre un
    /// tocón, con martillo y tenazas; a un lado, el fuelle de cuero.
    /// </summary>
    public static void _stAnvil(MeshBuilder b)
    {
        // Tocón.
        PieceMeshes._cylinder(b, 0.05, 0.045, -0.05, 0.055, 8L, PieceMeshes._woodDark, SurfaceMark.Bark);
        PieceMeshes._cylinder(b, 0.045, 0.045, 0.055, 0.058, 8L, PieceMeshes._woodLight, SurfaceMark.Bark);
        // Pie, cintura y mesa del yunque.
        PieceMeshes.Box(b, Vector3.Create(-0.035, 0.058, -0.025), Vector3.Create(0.035, 0.07, 0.025), PieceMeshes._iron, SurfaceMark.Plain);
        PieceMeshes.Box(b, Vector3.Create(-0.02, 0.07, -0.015), Vector3.Create(0.02, 0.09, 0.015), PieceMeshes._iron * 0.9, SurfaceMark.Plain);
        PieceMeshes.Box(b, Vector3.Create(-0.045, 0.09, -0.022), Vector3.Create(0.04, 0.11, 0.022), PieceMeshes._iron * 1.15, SurfaceMark.Plain);
        // La cara de arriba, gastada y clara.
        PieceMeshes.Box(b, Vector3.Create(-0.043, 0.11, -0.02), Vector3.Create(0.038, 0.112, 0.02), PieceMeshesLib._steel, SurfaceMark.Plain);
        // Cuerno: cono acostado hacia +x.
        var horn = new MeshBuilder();
        PieceMeshes._cylinder(horn, 0.018, 0.003, 0.0, 0.05, 6L, PieceMeshes._iron * 1.15, SurfaceMark.Plain);
        PieceMeshes._appendTransformed(b, horn.Build(), D.Also(Matrix4.TranslationValues(0.04, 0.101, 0.0), o2_ => { o2_.Multiply(Matrix4.RotationZ((-System.Math.PI) / 2L)); }));
        // Martillo sobre la mesa.
        PieceMeshes.Box(b, Vector3.Create(-0.03, 0.112, -0.012), Vector3.Create(-0.012, 0.124, 0.004), PieceMeshesLib._steel * 0.8, SurfaceMark.Plain);
        PieceMeshesLib._stBar(b, Vector3.Create(-0.021, 0.118, -0.004), Vector3.Create(-0.021, 0.118, 0.045), 0.004, PieceMeshes._wood, SurfaceMark.Bark);
        // Tenazas apoyadas en el tocón.
        foreach (double s in DartList<double>.Of(new double[] { -1.0, 1.0 }))
        {
            PieceMeshesLib._stBar(b, Vector3.Create(0.05 + s * 0.004, -0.01, 0.03), Vector3.Create(0.035 + s * 0.002, 0.085, 0.02), 0.0025, PieceMeshes._iron, SurfaceMark.Plain);
        }
        // Fuelle de cuero con tapas de madera y boquilla, a la izquierda.
        PieceMeshes.Box(b, Vector3.Create(-0.1, 0.0, -0.035), Vector3.Create(-0.055, 0.008, 0.035), PieceMeshes._wood, SurfaceMark.Bark);
        PieceMeshes._rough(b, Vector3.Create(-0.098, 0.008, -0.03), Vector3.Create(-0.058, 0.03, 0.03), PieceMeshesLib._leather, SurfaceMark.Plain, 920L, jitter: 0.18);
        PieceMeshes.Box(b, Vector3.Create(-0.1, 0.03, -0.035), Vector3.Create(-0.055, 0.037, 0.035), PieceMeshes._wood, SurfaceMark.Bark);
        PieceMeshesLib._stBar(b, Vector3.Create(-0.055, 0.018, 0.0), Vector3.Create(-0.035, 0.03, 0.0), 0.005, PieceMeshes._iron, SurfaceMark.Plain);
        // Carbón al pie.
        for (long k = 0; k < 4; k++)
        {
            double x = 0.02 + PieceMeshes._hash(k, 51L) * 0.05;
            double z = 0.045 + PieceMeshes._hash(k, 52L) * 0.03;
            PieceMeshes._rough(b, Vector3.Create(x, -0.002, z), Vector3.Create(x + 0.016, 0.012, z + 0.014), PieceMeshesLib._coal, SurfaceMark.Stone, 930 + k, jitter: 0.3, keepBottom: true);
        }
    }

    /// <summary>
    /// Leñera (`progresion_y_automatizacion.md` §4): un tajo con el hacha
    /// clavada, leña partida al pie y una pila de troncos atrás.
    /// </summary>
    public static void _stWoodpile(MeshBuilder b)
    {
        // El tajo.
        PieceMeshes._cylinder(b, 0.04, 0.036, -0.04, 0.05, 8L, PieceMeshes._woodDark, SurfaceMark.Bark);
        PieceMeshes._cylinder(b, 0.036, 0.036, 0.05, 0.052, 8L, PieceMeshes._woodLight, SurfaceMark.Bark);
        // El hacha clavada: mango inclinado y cabeza de piedra.
        PieceMeshesLib._stBar(b, Vector3.Create(0.004, 0.05, 0.0), Vector3.Create(0.03, 0.12, 0.012), 0.004, PieceMeshes._wood, SurfaceMark.Bark);
        PieceMeshes.Box(b, Vector3.Create(-0.012, 0.046, -0.004), Vector3.Create(0.012, 0.064, 0.004), PieceMeshesLib._steel * 0.75, SurfaceMark.Plain);
        // La pila de troncos acostados, en dos camadas.
        for (long row = 0; row < 2; row++)
        {
            for (long k = 0; k < 4 - row; k++)
            {
                var log = new MeshBuilder();
                double r = 0.018 + PieceMeshes._hash(k + row * 7, 71L) * 0.004;
                PieceMeshes._cylinder(log, r, r, -0.06, 0.06, 7L, D.IsEven(k) ? PieceMeshes._wood : PieceMeshes._woodDark, SurfaceMark.Bark);
                PieceMeshes._appendTransformed(b, log.Build(), D.Also(Matrix4.TranslationValues((-0.055) + (k + row * 0.5) * 0.038, 0.018 + row * 0.032, -0.075), o3_ => { o3_.Multiply(Matrix4.RotationZ(System.Math.PI / 2L)); }));
            }
        }
        // Leña partida al pie del tajo.
        for (long k = 0; k < 4; k++)
        {
            double x = 0.045 + PieceMeshes._hash(k, 73L) * 0.04;
            double z = 0.02 + PieceMeshes._hash(k, 74L) * 0.05;
            PieceMeshes.Box(b, Vector3.Create(x, -0.002, z), Vector3.Create(x + 0.03, 0.012, z + 0.012), PieceMeshes._woodLight, SurfaceMark.Bark);
        }
    }

    /// <summary>Lo que se suma al horno: carbón y leña junto a la boca.</summary>
    public static void _stKilnExtras(MeshBuilder b)
    {
        for (long k = 0; k < 5; k++)
        {
            double x = (-0.05) + PieceMeshes._hash(k, 61L) * 0.1;
            double z = 0.125 + PieceMeshes._hash(k, 62L) * 0.02;
            PieceMeshes._rough(b, Vector3.Create(x, -0.002, z), Vector3.Create(x + 0.018, 0.014, z + 0.016), PieceMeshesLib._coal, SurfaceMark.Stone, 940 + k, jitter: 0.3, keepBottom: true);
        }
        for (long k = 0; k < 3; k++)
        {
            PieceMeshesLib._stLog(b, 0.13, 0.2, 0.012 + k * 0.02 - ((k == 2) ? (double)(0.01) : (double)(0L)), (-0.05) + ((k == 2) ? 0.0 : k * 0.024), 0.011, PieceMeshes._wood, SurfaceMark.Bark);
        }
    }

    /// <summary>Lo que se suma a la mesa de cantero: mazo de cantero y lascas.</summary>
    public static void _stMasonExtras(MeshBuilder b)
    {
        PieceMeshesLib._stLog(b, 0.06, 0.09, 0.168, 0.045, 0.014, PieceMeshes._woodDark, SurfaceMark.Bark, sides: 7L);
        PieceMeshesLib._stBar(b, Vector3.Create(0.075, 0.158, 0.045), Vector3.Create(0.11, 0.158, -0.01), 0.004, PieceMeshes._wood, SurfaceMark.Bark);
        for (long k = 0; k < 4; k++)
        {
            double x = (-0.11) + PieceMeshes._hash(k, 71L) * 0.06;
            double z = (-0.07) + PieceMeshes._hash(k, 72L) * 0.12;
            PieceMeshes._rough(b, Vector3.Create(x, 0.15, z), Vector3.Create(x + 0.012, 0.156, z + 0.01), PieceMeshesLib._ashlar * 0.95, SurfaceMark.Stone, 950 + k, jitter: 0.3);
        }
    }
}
