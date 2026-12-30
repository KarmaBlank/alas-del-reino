// Traducido de features/dungeons/domain/temple_plan.dart.
#nullable disable
namespace Worldloom.Features.Dungeons.Domain;
using Pieces = global::Worldloom.Features.Building.Domain.Pieces;


/// <summary>Las salas del templo, de la entrada al fondo (`mazmorras.md` §2).</summary>
public sealed partial class TempleRoom : DartEnum
{
    public static readonly TempleRoom Atrio = new("atrio", 0, 8L);
    public static readonly TempleRoom Galerias = new("galerias", 1, 14L);
    public static readonly TempleRoom Foso = new("foso", 2, 14L);
    public static readonly TempleRoom Guardia = new("guardia", 3, 16L);
    public static readonly TempleRoom Fuego = new("fuego", 4, 10L);
    public static readonly TempleRoom Tesoro = new("tesoro", 5, 6L);

    public static readonly DartList<TempleRoom> Values = DartList<TempleRoom>.Unmodifiable(new TempleRoom[] { Atrio, Galerias, Foso, Guardia, Fuego, Tesoro });
    /// <summary>Fondo en celdas.</summary>
    public readonly long Depth;

    public TempleRoom(string enumName, long enumIndex, long depth) : base(enumName, enumIndex)
    {
        this.Depth = depth;
    }

    /// <summary>La fila de celdas donde empieza.</summary>
    public long Start
    {
        get
        {
            long z = 0;
            foreach (var r in Values)
            {
                if (r == this)
                {
                    return z;
                }
                z += r.Depth;
            }
            return z;
        }
    }

    public long End
    {
        get => Start + Depth;
    }
}

/// <summary>
/// El plano del templo antiguo: piezas de construcción por sala. Puro: lo
/// mismo en todas las máquinas.
/// </summary>
public static partial class TemplePlan
{
    public const double C = 0.7;
    public const double L = 0.735;
    /// <summary>
    /// Ancho y fondo en celdas; alto de las salas, del podio y de la torre en
    /// niveles.
    /// </summary>
    public const long Width = 14;
    /// <summary>
    /// Ancho y fondo en celdas; alto de las salas, del podio y de la torre en
    /// niveles.
    /// </summary>
    public const long Height = 4;
    /// <summary>
    /// Ancho y fondo en celdas; alto de las salas, del podio y de la torre en
    /// niveles.
    /// </summary>
    public const long Podium = 3;
    /// <summary>
    /// Ancho y fondo en celdas; alto de las salas, del podio y de la torre en
    /// niveles.
    /// </summary>
    public const long Tower = 28;
    public static readonly long Depth = ((TempleRoom)(object)TempleRoom.Values.Last).End;
    /// <summary>Las dos columnas de celdas del paso entre salas y su alto (niveles).</summary>
    public const long GapFrom = 6;
    /// <summary>Las dos columnas de celdas del paso entre salas y su alto (niveles).</summary>
    public const long GapTo = 8;
    /// <summary>Las dos columnas de celdas del paso entre salas y su alto (niveles).</summary>
    public const long GapLevels = 2;
    /// <summary>La abertura del techo de la guardia: columnas y filas (desde la sala).</summary>
    public const long SkyFrom = 4;
    /// <summary>La abertura del techo de la guardia: columnas y filas (desde la sala).</summary>
    public const long SkyTo = 10;
    /// <summary>Las losas que cierran un paso: la fila de cada una.</summary>
    public static readonly DartMap<TempleRoom, long> Slabs = new DartMap<TempleRoom, long>
    {
        { TempleRoom.Guardia, TempleRoom.Guardia.End },
        { TempleRoom.Fuego, TempleRoom.Fuego.End },
        { TempleRoom.Tesoro, TempleRoom.Tesoro.End },
    };
    /// <summary>
    /// Los pilares del foso, (columna, fila desde la sala): saltos rectos de
    /// una celda de hueco; entre salto y salto se camina de costado.
    /// </summary>
    public static readonly DartList<(long, long)> Pillars = DartList<(long, long)>.Unmodifiable(new (long, long)[]
    {
        (6L, 2L),
        (6L, 3L),
        (6L, 5L),
        (7L, 5L),
        (8L, 5L),
        (8L, 7L),
        (7L, 7L),
        (6L, 7L),
        (5L, 7L),
        (5L, 9L),
        (6L, 9L),
        (7L, 9L),
        (7L, 11L),
        (6L, 11L),
    });
    /// <summary>Alto de la llama de una antorcha de pie (u).</summary>
    public const double TorchFlame = 0.775;
    /// <summary>Alto de la llama sobre el piso (u).</summary>
    public const double Flame = 0.5;
    /// <summary>Los pasillos: muros de tres niveles y su techo bajo.</summary>
    public const long _low = 3;

    public static double HalfWidth
    {
        get => (Width * C) / 2L;
    }

    public static double HalfDepth
    {
        get => (Depth * C) / 2L;
    }

    /// <summary>El laberinto de la mazmorra [seed], y su cofre escondido.</summary>
    public static (double H, double X, double Z) Nook(long seed)
    {
        var (a, b) = new TempleMaze(seed).Nook;
        return _at(2 * a + 1.0, TempleRoom.Galerias.Start + 2 * b + 1.0);
    }

    /// <summary>
    /// Las antorchas de pie, siempre encendidas: marcan el camino por las
    /// galerías y alumbran el foso y la guardia.
    /// </summary>
    public static DartList<(double H, double X, double Z)> Torches(long seed)
    {
        const double wall = 0.8;
        long g = TempleRoom.Galerias.Start;
        var f = TempleRoom.Foso;
        long w = TempleRoom.Guardia.Start;
        return D.Build(new DartList<(double H, double X, double Z)>(), l1_ =>
        {
            foreach (var it2_ in new TempleMaze(seed).Torches)
            {
                long a = it2_.Item1;
                long b = it2_.Item2;
                long da = it2_.Item3;
                long db = it2_.Item4;
                l1_.Add(_at(2 * a + 1 + da * wall, g + 2 * b + 1 + db * wall));
            }
            foreach (double x in DartList<double>.Unmodifiable(new double[] { 4.4, 9.6 }))
            {
                l1_.AddAll(DartList<(double H, double X, double Z)>.Of(new (double H, double X, double Z)[]
                {
                    _at(x, f.Start + 0.4),
                    _at(x, f.End - 0.4),
                }));
            }
            foreach (double x in DartList<double>.Unmodifiable(new double[] { 0.4, 13.6 }))
            {
                foreach (double j in DartList<double>.Unmodifiable(new double[] { 3.5, 12.5 }))
                {
                    l1_.Add(_at(x, w + j));
                }
            }
        });
    }

    /// <summary>
    /// Cuánto tapa la luz de afuera cada sala (0–1): adentro mandan las
    /// llamas. El atrio se oscurece hacia el fondo; la guardia tiene cielo.
    /// </summary>
    public static double Dark(double x, double z, double h)
    {
        var r = RoomAt(x, z);
        if ((r is null) || h > Height * L || h < (-Podium) * L - 0.5)
        {
            return 0.0;
        }
        return ((double)(r switch
        {
            var c3_ when c3_ == TempleRoom.Atrio => 0.55 * D.Clamp((double)(z / (r.End * C)), 0.0, 1.0),
            var c4_ when c4_ == TempleRoom.Guardia => 0.62,
            var c5_ when c5_ == TempleRoom.Tesoro => 0.85,
            _ => 1.0,
        }));
    }

    /// <summary>Los braseros del atrio (encendidos) y los de la sala del fuego.</summary>
    public static DartList<(double H, double X, double Z)> Lit
    {
        get => D.Build(new DartList<(double H, double X, double Z)>(), l7_ =>
        {
            foreach (double x in DartList<double>.Unmodifiable(new double[] { 2.5, 11.5 }))
            {
                l7_.Add(_at(x, 4.5));
            }
        });
    }

    public static DartList<(double H, double X, double Z)> Braziers
    {
        get
        {
            double z = (double)TempleRoom.Fuego.Start;
            return DartList<(double H, double X, double Z)>.Of(new (double H, double X, double Z)[]
            {
                _at(2.5, z + 2.5),
                _at(11.5, z + 2.5),
                _at(2.5, z + 7.5),
                _at(11.5, z + 7.5),
            });
        }
    }

    /// <summary>Dónde esperan las de la guardia, el cofre y el medio de cada sala.</summary>
    public static DartList<(double H, double X, double Z)> Guards
    {
        get
        {
            double z = (double)TempleRoom.Guardia.Start;
            return DartList<(double H, double X, double Z)>.Of(new (double H, double X, double Z)[]
            {
                _at(4.0, z + 9L),
                _at(10.0, z + 9L),
                _at(7.0, z + 12L),
            });
        }
    }

    public static (double H, double X, double Z) Chest
    {
        get => _at(7.0, TempleRoom.Tesoro.Start + 3.5);
    }

    public static (double H, double X, double Z) Middle(TempleRoom r)
    {
        return _at((double)Width / 2, r.Start + ((double)r.Depth / 2));
    }

    public static (double H, double X, double Z) _at(double i, double j)
    {
        return (H: 0.04, X: i * C, Z: j * C);
    }

    /// <summary>En qué sala está (x, z), o null afuera.</summary>
    public static TempleRoom RoomAt(double x, double z)
    {
        if (x < 0L || x > Width * C || z < 0L)
        {
            return null;
        }
        foreach (var r in TempleRoom.Values)
        {
            if (z < r.End * C)
            {
                return r;
            }
        }
        return null;
    }

    /// <summary>
    /// Las piezas de [r]. [steps]: niveles de la escalinata del frente.
    /// [skirt]: niveles de muro bajo el piso, hasta pasar el suelo.
    /// [seed]: la mazmorra (su laberinto y dónde está gastada la piedra).
    /// </summary>
    public static DartList<(double H, string Type, double X, double Yaw, double Z)> Room(TempleRoom r, long steps = 3, long skirt = 6, long seed = 0)
    {
        var p = new TemplePlanGrid(seed);
        long z0 = r.Start;
        long z1 = r.End;
        bool pit = r == TempleRoom.Foso;
        // Piso: en el foso, el fondo del podio y una banda en cada punta.
        for (long i = 0; i < Width; i++)
        {
            for (long j = z0; j < z1; j++)
            {
                bool ledge = j < z0 + 1 || j >= z1 - 1;
                p.Cell(p.Worn(i, j) ? Pieces.SueloPiedra : Pieces.SueloSillar, i, j, level: (pit && (!ledge)) ? -Podium : 0L);
            }
        }
        if (pit)
        {
            foreach (var it8_ in Pillars)
            {
                long i = it8_.Item1;
                long j = it8_.Item2;
                for (long k = -Podium; k < 0; k++)
                {
                    p.Cell(Pieces.BloqueSillar, i, z0 + j, level: k);
                }
            }
            // El borde de cada banda y la escalera para volver a la entrada.
            for (long i = 0; i < Width; i++)
            {
                for (long k = -Podium; k < 0; k++)
                {
                    p.EdgeX(Pieces.ParedSillar, i, z0 + 1, level: k);
                    p.EdgeX(Pieces.ParedSillar, i, z1 - 1, level: k);
                }
            }
            for (long k = -Podium; k < 0; k++)
            {
                p.EdgeX(Pieces.EscaleraMano, 2L, z0 + 1, level: k);
            }
        }
        // Muros de los lados, con ventanas altas, y el zócalo hasta el suelo.
        long top = (r == TempleRoom.Tesoro) ? Tower : Height;
        for (long j = z0; j < z1; j++)
        {
            for (long k = (-Podium) - skirt; k < top; k++)
            {
                // Sin ventanas en las salas: solo la torre tiene.
                bool slit = k > Height && ((D.Mod(k, 4)) == 2) && D.IsOdd(j);
                string t = slit ? Pieces.MarcoVentanaSillar : p.Wall(k);
                p.EdgeZ(t, 0L, j, level: k);
                p.EdgeZ(t, Width, j, level: k);
            }
        }
        // El frente y el muro del fondo de cada sala, con su paso.
        if (r == TempleRoom.Atrio)
        {
            _front(p, steps, skirt);
        }
        for (long i = 0; i < Width; i++)
        {
            bool gap = i >= GapFrom && i < GapTo;
            bool last = r == TempleRoom.Tesoro;
            for (long k = last ? (-Podium) - skirt : 0L; k < (last ? Tower : Height); k++)
            {
                if (gap && k >= 0 && k < GapLevels)
                {
                    continue;
                }
                p.EdgeX(p.Wall(k), i, z1, level: k);
            }
            // El frente de la torre asoma sobre el techo de la sala de antes.
            if (last)
            {
                for (long k = Height; k < Tower; k++)
                {
                    bool window = (k == (Tower - 3)) && i >= 5 && i < 9;
                    p.EdgeX(window ? Pieces.Arco : Pieces.ParedSillar, i, z0, level: k);
                }
            }
        }
        // Techo plano; la guardia, con su abertura.
        for (long i = 0; i < Width; i++)
        {
            for (long j = z0; j < z1; j++)
            {
                bool sky = (r == TempleRoom.Guardia) && i >= SkyFrom && i < SkyTo && j - z0 >= SkyFrom + 1 && j - z0 < SkyTo + 1;
                if (sky)
                {
                    continue;
                }
                p.Cell(Pieces.SueloSillar, i, j, level: Height);
                if (r == TempleRoom.Tesoro)
                {
                    p.Cell(Pieces.SueloSillar, i, j, level: Tower);
                }
            }
        }
        // Columnas de piso a techo.
        foreach (var it9_ in _columns(r))
        {
            long i = it9_.Item1;
            long j = it9_.Item2;
            for (long k = 0; k < Height; k++)
            {
                p.Vertex(Pieces.Columna, i, z0 + j, level: k);
            }
        }
        if (r == TempleRoom.Galerias)
        {
            _galleries(p, z0);
        }
        // Las antorchas de pie de esta sala.
        foreach ((double H, double X, double Z) t in Torches(seed))
        {
            if (t.Z < z0 * C || t.Z >= z1 * C)
            {
                continue;
            }
            p.Add(Pieces.Poste, t.X, t.Z, 0.0, 0.0);
        }
        _rubble(p, r);
        // Los braseros: cuatro muros bajos con la llama en el medio.
        foreach ((double H, double X, double Z) b in D.Build(new DartList<(double H, double X, double Z)>(), l10_ =>
        {
            if (r == TempleRoom.Atrio)
            {
                l10_.AddAll(Lit);
            }
            if (r == TempleRoom.Fuego)
            {
                l10_.AddAll(Braziers);
            }
        }))
        {
            long i = D.Floor((b.X / C));
            long j = D.Floor((b.Z / C));
            p.EdgeX(Pieces.MuroBajo, i, j);
            p.EdgeX(Pieces.MuroBajo, i, j + 1);
            p.EdgeZ(Pieces.MuroBajo, i, j);
            p.EdgeZ(Pieces.MuroBajo, i + 1, j);
        }
        if (r == TempleRoom.Tesoro)
        {
            p.Add(Pieces.Cofre, Chest.X, Chest.Z, Chest.H, System.Math.PI);
        }
        return p.Out;
    }

    public static void _galleries(TemplePlanGrid p, long z0)
    {
        var m = new TempleMaze(p.Seed);
        const long n = 7;
        for (long a = 0; a < n; a++)
        {
            for (long b = 0; b < n; b++)
            {
                for (long k = 0; k < _low; k++)
                {
                    for (long s = 0; s < 2; s++)
                    {
                        if (a + 1 < n && (!m.Open(a, b, a + 1, b)))
                        {
                            long j = z0 + 2 * b + s;
                            p.EdgeZ(p.Wall(k), 2 * a + 2, j, level: k);
                        }
                        if (b + 1 < n && (!m.Open(a, b, a, b + 1)))
                        {
                            long i = 2 * a + s;
                            p.EdgeX(p.Wall(k), i, z0 + 2 * b + 2, level: k);
                        }
                    }
                }
            }
        }
        for (long i = 0; i < Width; i++)
        {
            for (long j = z0; j < z0 + 2 * n; j++)
            {
                p.Cell(Pieces.SueloSillar, i, j, level: _low);
            }
        }
        (double H, double X, double Z) at = Nook(p.Seed);
        p.Add(Pieces.Cofre, at.X, at.Z, at.H, System.Math.PI);
    }

    /// <summary>
    /// Lo que se cayó con los siglos: columnas rotas y bloques sueltos,
    /// pegados a los muros para no estorbar.
    /// </summary>
    public static void _rubble(TemplePlanGrid p, TempleRoom r)
    {
        if ((r == TempleRoom.Galerias) || (r == TempleRoom.Foso))
        {
            return;
        }
        for (long jLoop = r.Start + 1; jLoop < r.End - 1; jLoop++)
        {
            long j = jLoop;
            foreach (long i in DartList<long>.Unmodifiable(new long[] { 0L, Width - 1 }))
            {
                double h = p.Hash(i, j);
                // Las esquinas de los braseros y antorchas, libres.
                bool busy = D.Build(new DartList<(double H, double X, double Z)>(), l11_ =>
                {
                    l11_.AddAll(Torches(p.Seed));
                    l11_.AddAll(Lit);
                    l11_.AddAll(Braziers);
                }).Any(((double H, double X, double Z) t) => System.Math.Abs(((t.X / C) - i - 0.5)) < 1.3 && System.Math.Abs(((t.Z / C) - j - 0.5)) < 1.3);
                if (busy)
                {
                    continue;
                }
                if (h < 0.16)
                {
                    p.Cell(Pieces.MedioSillar, i, j, yaw: (D.Floor((h * 40L)) * System.Math.PI) / 2L);
                }
                else if (h > 0.9)
                {
                    p.Vertex(Pieces.PilarPiedra, (i == 0) ? 1L : Width - 1, j);
                }
            }
        }
    }

    public static void _front(TemplePlanGrid p, long steps, long skirt)
    {
        for (long i = 0; i < Width; i++)
        {
            bool door = i >= 5 && i < 9;
            // El frontón sube en escalones hacia el medio.
            double crest = Height + System.Math.Max((double)0L, (double)(4 - D.Floor(System.Math.Abs(((i + 0.5) - ((double)Width / 2))))));
            for (long k = (-Podium) - skirt; k < crest; k++)
            {
                if (door && k >= 0 && k < Height - 1)
                {
                    continue;
                }
                p.EdgeX(p.Wall(k), i, 0L, level: k);
            }
            // La escalinata: un nivel por celda, del ancho del portal y dos más.
            if (i >= 3 && i < 11)
            {
                for (long s = 0; s < steps; s++)
                {
                    p.Cell(Pieces.EscaleraSillar, i, (-1) - s, level: (-1) - s);
                    for (long k = (-Podium) - skirt; k < (-1) - s; k++)
                    {
                        // Lleno por los bordes y al frente, y justo debajo de cada
                        // peldaño: que no se vea el suelo por las juntas.
                        if ((i == 3) || (i == 10) || (s == (steps - 1)) || (k == ((-2) - s)))
                        {
                            p.Cell(Pieces.BloqueSillar, i, (-1) - s, level: k);
                        }
                    }
                }
            }
        }
    }

    public static DartList<(long, long)> _columns(TempleRoom r)
    {
        return ((DartList<(long, long)>)(r switch
        {
            var c12_ when c12_ == TempleRoom.Atrio => DartList<(long, long)>.Unmodifiable(new (long, long)[] { (4L, 2L), (10L, 2L), (4L, 6L), (10L, 6L) }),
            var c13_ when c13_ == TempleRoom.Guardia => DartList<(long, long)>.Unmodifiable(new (long, long)[]
            {
                (3L, 4L),
                (11L, 4L),
                (3L, 8L),
                (11L, 8L),
                (3L, 12L),
                (11L, 12L),
            }),
            var c14_ when c14_ == TempleRoom.Fuego => DartList<(long, long)>.Unmodifiable(new (long, long)[] { (5L, 5L), (9L, 5L) }),
            _ => new DartList<(long, long)>(),
        }));
    }
}

public partial class TemplePlanGrid
{
    public const double C = 0.7;
    public const double L = 0.735;
    public readonly long Seed;
    public readonly DartList<(double H, string Type, double X, double Yaw, double Z)> Out = new DartList<(double H, string Type, double X, double Yaw, double Z)>();

    public TemplePlanGrid(long seed)
    {
        this.Seed = seed;
    }

    /// <summary>Azar fijo por lugar (0–1).</summary>
    public double Hash(long a, long b)
    {
        long h = (a * 374761393 + b * 668265263 + Seed * 1274126177) & 0x7fffffff;
        h = ((h ^ (D.Shr(h, 13))) * 1103515245) & 0x7fffffff;
        return (double)((h ^ (D.Shr(h, 16))) & 0xffff) / 65536;
    }

    /// <summary>La piedra gastada sale en manchas, no salteada.</summary>
    public bool Worn(long a, long b)
    {
        return Hash(D.Shr(a, 1), D.Shr(b, 1)) * 0.7 + Hash(a + 91, b) * 0.3 > 0.6;
    }

    /// <summary>
    /// Los muros: una hilada de piedra tosca al pie y sillar encima. Bajo el
    /// piso, sillar: la tosca asoma y trababa el umbral.
    /// </summary>
    public string Wall(long k)
    {
        return (k == 0) ? Pieces.ParedPiedra : Pieces.ParedSillar;
    }

    public void Add(string t, double x, double z, double h, double yaw)
    {
        Out.Add((H: h, Type: t, X: x, Yaw: yaw, Z: z));
    }

    public void Cell(string t, long i, long j, long level = 0, double yaw = 0.0)
    {
        Add(t, (i + 0.5) * C, (j + 0.5) * C, level * L, yaw);
    }

    public void EdgeX(string t, long i, long j, long level = 0, double yaw = 0.0)
    {
        Add(t, (i + 0.5) * C, j * C, level * L, yaw);
    }

    public void EdgeZ(string t, long i, long j, long level = 0)
    {
        Add(t, i * C, (j + 0.5) * C, level * L, System.Math.PI / 2L);
    }

    public void Vertex(string t, long i, long j, long level = 0)
    {
        Add(t, i * C, j * C, level * L, 0.0);
    }
}
