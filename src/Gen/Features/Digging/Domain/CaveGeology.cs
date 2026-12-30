// Traducido de features/digging/domain/cave_geology.dart.
#nullable disable
namespace Worldloom.Features.Digging.Domain;


/// <summary>
/// La geología de las cuevas v3 (`cuevas_v3.md` §3): estratos y fracturas
/// desde la semilla, deterministas y continuos en todo el planeta (sin
/// costuras entre regiones). Las cuevas se disuelven a lo largo de estas
/// superficies (etapas siguientes); acá solo se dice dónde están.
///
/// - **Estratos:** capas casi horizontales de [minThickness]–[maxThickness]
///   u, apiladas por la altura sobre el mar corrida por un pliegue lento
///   (onda [foldWave] u, hasta [foldAmp] u): la inclinación queda en
///   0–[maxDip]°. Dureza alternada: blanda, dura, con alguna doble.
/// - **Fracturas:** [familiesMin]–[familiesMax] familias de planos
///   verticales, cada una con su rumbo y su separación
///   ([minSpacing]–[maxSpacing] u), un poco onduladas.
/// </summary>
public partial class CaveGeology
{
    /// <summary>Espesor medio de un estrato y su variación (u): de 2,4 a 5,6.</summary>
    public const double MeanThickness = 4.0;
    /// <summary>Espesor medio de un estrato y su variación (u): de 2,4 a 5,6.</summary>
    public const double ThicknessJitter = 1.6;
    public const double MinThickness = 2.4;
    public const double MaxThickness = 5.6;
    /// <summary>El pliegue: onda y amplitud (u). Pendiente máxima ≈ amp·2,9/onda.</summary>
    public const double FoldWave = 900.0;
    /// <summary>El pliegue: onda y amplitud (u). Pendiente máxima ≈ amp·2,9/onda.</summary>
    public const double FoldAmp = 30.0;
    /// <summary>La inclinación más grande que deja el pliegue (grados, medida).</summary>
    public const double MaxDip = 12.0;
    // ── Fracturas ──────────────────────────────────────────────────────
    public const long FamiliesMin = 2;
    // ── Fracturas ──────────────────────────────────────────────────────
    public const long FamiliesMax = 3;
    public const double MinSpacing = 8.0;
    public const double MaxSpacing = 30.0;
    /// <summary>Ondulación de los planos de fractura: onda y amplitud (u).</summary>
    public const double FractureWaveLength = 220.0;
    /// <summary>Ondulación de los planos de fractura: onda y amplitud (u).</summary>
    public const double FractureWaveAmp = 2.5;
    /// <summary>
    /// Las fracturas van en tramos (`cuevas_v3.md` §3): cada plano se parte
    /// en tramos de [segmentLength] u (± 35 %); cada tramo existe con la
    /// probabilidad de su familia, gira hasta ±[segmentTurn] rad y se corre
    /// de costado hasta ±[segmentShift] de la separación (en escalón). Se
    /// estiran [segmentOverlap] de su largo en cada punta para solaparse con
    /// el vecino, como las grietas en échelon.
    /// </summary>
    public const double SegmentLength = 26.0;
    /// <summary>
    /// Las fracturas van en tramos (`cuevas_v3.md` §3): cada plano se parte
    /// en tramos de [segmentLength] u (± 35 %); cada tramo existe con la
    /// probabilidad de su familia, gira hasta ±[segmentTurn] rad y se corre
    /// de costado hasta ±[segmentShift] de la separación (en escalón). Se
    /// estiran [segmentOverlap] de su largo en cada punta para solaparse con
    /// el vecino, como las grietas en échelon.
    /// </summary>
    public const double SegmentTurn = 0.23;
    public const double SegmentShift = 0.12;
    public const double SegmentOverlap = 0.15;
    /// <summary>
    /// La familia principal: separación hasta [mainMaxSpacing] u y casi
    /// entera; las otras, desde [minorMinSpacing] u y ralas.
    /// </summary>
    public const double MainMaxSpacing = 16.0;
    /// <summary>
    /// La familia principal: separación hasta [mainMaxSpacing] u y casi
    /// entera; las otras, desde [minorMinSpacing] u y ralas.
    /// </summary>
    public const double MinorMinSpacing = 18.0;
    public const double MainPresence = 0.8;
    public const double MinorPresence = 0.35;
    /// <summary>La distancia que se devuelve cuando no hay ningún plano cerca (u).</summary>
    public const double NoFracture = 60.0;
    /// <summary>Corrimiento de cada plano (en separaciones): hasta ±0,4.</summary>
    public const double FractureJitter = 0.8;
    public readonly long Seed;
    public readonly double Sea;
    public FastNoiseLite _fold;
    public FastNoiseLite _wave;
    /// <summary>
    /// Las familias de fracturas: un polo y la separación (u). Los planos de
    /// una familia son los círculos de ángulo constante alrededor de su polo:
    /// verticales en todo el planeta (contienen la vertical del lugar), con
    /// el rumbo perpendicular a la dirección al polo.
    /// </summary>
    public DartList<((double, double, double) E1, (double, double, double) E2, (double, double, double) Pole, double Presence, double Spacing)> Families;

    public CaveGeology(long seed, double sea)
    {
        this.Seed = seed;
        this.Sea = sea;
        FastNoiseLite n(long k, double wavelength)
        {
            var o1_ = new FastNoiseLite(seed: Seed * 977 + 6151 * k);
            o1_.NoiseType = NoiseType.OpenSimplex2;
            o1_.FractalType = FractalType.None;
            o1_.Frequency = 1L / wavelength;
            return o1_;
        }
        _fold = n(1L, FoldWave);
        _wave = n(2L, FractureWaveLength);
        long h = _mix(Seed, 0x5EEDL);
        double next()
        {
            h = _mix(h, 0x9E37L);
            return (double)(h & 0xFFFFF) / 0x100000;
        }
        long count = FamiliesMin + D.Floor((next() * (FamiliesMax - FamiliesMin + 1)));
        Families = D.Build(new DartList<((double, double, double) E1, (double, double, double) E2, (double, double, double) Pole, double Presence, double Spacing)>(), l2_ =>
        {
            for (long iLoop = 0; iLoop < count; iLoop++)
            {
                long i = iLoop;
                l2_.Add(((System.Func<((double, double, double) E1, (double, double, double) E2, (double, double, double) Pole, double Presence, double Spacing)>)(() =>
                {
                    // Un polo al azar (uniforme en la esfera) y una base a su
                    // alrededor para medir a lo largo de los planos.
                    double z = next() * 2L - 1L;
                    double a = next() * 2L * System.Math.PI;
                    double r = System.Math.Sqrt(1L - z * z);
                    (double, double, double) c = (r * System.Math.Cos(a), r * System.Math.Sin(a), z);
                    // e1 ⟂ c, e2 = c × e1.
                    (double, double, double) e1 = (System.Math.Abs(z) < 0.9) ? (-c.Item2, c.Item1, 0.0) : (0.0, -c.Item3, c.Item2);
                    double l = System.Math.Sqrt(e1.Item1 * e1.Item1 + e1.Item2 * e1.Item2 + e1.Item3 * e1.Item3);
                    e1 = (e1.Item1 / l, e1.Item2 / l, e1.Item3 / l);
                    (double, double, double) e2 = (c.Item2 * e1.Item3 - c.Item3 * e1.Item2, c.Item3 * e1.Item1 - c.Item1 * e1.Item3, c.Item1 * e1.Item2 - c.Item2 * e1.Item1);
                    // La primera familia manda: más junta y casi entera; las otras,
                    // separadas y ralas.
                    bool main = i == 0;
                    return (E1: e1, E2: e2, Pole: c, Presence: main ? MainPresence : MinorPresence, Spacing: main ? MinSpacing + next() * (MainMaxSpacing - MinSpacing) : MinorMinSpacing + next() * (MaxSpacing - MinorMinSpacing));
                }))());
            }
        });
    }

    /// <summary>
    /// La altura estratigráfica en (x, y, z): la altura sobre el mar más el
    /// pliegue. Los estratos son rebanadas de esta altura.
    /// </summary>
    public double StrataHeight(double x, double y, double z)
    {
        double len = System.Math.Sqrt(x * x + y * y + z * z);
        // El pliegue se mide en la esfera del mar: no cambia con la altura, así
        // que |∇h| = 1/cos(inclinación) (casi 1; las galerías lo usan de SDF).
        double k = Sea / len;
        return len - Sea + FoldAmp * _fold.GetNoise3(x * k, y * k, z * k);
    }

    /// <summary>El borde inferior del estrato [k] (en altura estratigráfica).</summary>
    public double LayerBottom(long k)
    {
        return _bottom(k);
    }

    public double _bottom(long k)
    {
        return k * MeanThickness + ThicknessJitter * (_unit(k) - 0.5) * 2L * 0.5;
    }

    /// <summary>
    /// El estrato en (x, y, z): su índice, dónde está el punto dentro de él
    /// (0 abajo, 1 arriba), su espesor y si es duro.
    /// </summary>
    public (double Along, bool Hard, long Layer, double Thickness) StratumAt(double x, double y, double z)
    {
        double h = StrataHeight(x, y, z);
        long k = D.Floor((h / MeanThickness));
        if (_bottom(k) > h)
        {
            k--;
        }
        if (_bottom(k + 1) <= h)
        {
            k++;
        }
        double b0 = _bottom(k);
        double b1 = _bottom(k + 1);
        double t = b1 - b0;
        return (Along: (h - b0) / t, Hard: IsHard(k), Layer: k, Thickness: t);
    }

    /// <summary>El estrato que contiene la altura estratigráfica [h].</summary>
    public long LayerAtHeight(double h)
    {
        long k = D.Floor((h / MeanThickness));
        if (_bottom(k) > h)
        {
            k--;
        }
        if (_bottom(k + 1) <= h)
        {
            k++;
        }
        return k;
    }

    /// <summary>
    /// Un número de 0 a 1 fijo por entero [k] (y la semilla), para quien
    /// necesite decidir algo por capa, lámina o bloque.
    /// </summary>
    public double Unit(long k)
    {
        return _unit(k);
    }

    /// <summary>Si el estrato [k] es duro: alternan, y uno de cada ~5 repite.</summary>
    public bool IsHard(long k)
    {
        bool alt = D.IsOdd(k);
        return (_unit(k * 7 + 3) < 0.2) ? !alt : alt;
    }

    /// <summary>
    /// La fractura más cercana a (x, y, z): su familia y la distancia (u)
    /// en el plano al plano más cercano de esa familia.
    /// </summary>
    public (double Distance, long Family) FractureAt(double x, double y, double z)
    {
        double len = System.Math.Sqrt(x * x + y * y + z * z);
        double ux = x / len;
        double uy = y / len;
        double uz = z / len;
        // En la esfera del mar: la ondulación no cambia con la altura (el plano
        // sigue vertical).
        double w = FractureWaveAmp * _wave.GetNoise3(ux * Sea, uy * Sea, uz * Sea);
        double best = DartDouble.Infinity;
        long fam = 0;
        for (long i = 0; i < Families.Length; i++)
        {
            ((double, double, double) E1, (double, double, double) E2, (double, double, double) Pole, double Presence, double Spacing) f = Families[i];
            double c = D.Clamp((double)(ux * f.Pole.Item1 + uy * f.Pole.Item2 + uz * f.Pole.Item3), -1.0, 1.0);
            // Través: distancia sobre el mar desde el polo, más la ondulación.
            double theta = System.Math.Acos(c);
            double u = Sea * theta + w;
            // A lo largo: el ángulo alrededor del polo por el radio del círculo.
            double v = Sea * System.Math.Sin(theta) * System.Math.Atan2(ux * f.E2.Item1 + uy * f.E2.Item2 + uz * f.E2.Item3, ux * f.E1.Item1 + uy * f.E1.Item2 + uz * f.E1.Item3);
            double s = f.Spacing;
            long j0 = D.Floor((u / s));
            for (long j = j0 - 1; j <= j0 + 1; j++)
            {
                double at = (j + (_unit(j * 131 + i * 17 + 5) - 0.5) * FractureJitter) * s;
                // Los tramos del plano j: largo propio por plano.
                double sl = SegmentLength * (0.65 + 0.7 * _unit(j * 53 + i * 29 + 1));
                long k0 = D.Floor((v / sl));
                for (long k = k0 - 1; k <= k0 + 1; k++)
                {
                    long id = j * 7919 + k * 31 + i * 104729;
                    if (_unit(id) >= f.Presence)
                    {
                        continue;
                    }
                    double mid = (k + 0.5) * sl;
                    double half = sl * (0.5 + SegmentOverlap);
                    double dv = v - mid;
                    if (System.Math.Abs(dv) > half)
                    {
                        continue;
                    }
                    double turn = (_unit(id + 1) - 0.5) * 2L * SegmentTurn;
                    double shift = (_unit(id + 2) - 0.5) * 2L * SegmentShift * s;
                    // Recta girada por el medio del tramo: distancia perpendicular.
                    double d = System.Math.Abs((u - at - shift - dv * System.Math.Tan(turn))) * System.Math.Cos(turn);
                    if (d < best)
                    {
                        best = d;
                        fam = i;
                    }
                }
            }
        }
        // Sin tramo cerca: lejos.
        return (Distance: System.Math.Min(best, NoFracture), Family: fam);
    }

    /// <summary>Un número de 0 a 1 por entero (y la semilla).</summary>
    public double _unit(long k)
    {
        return (double)(_mix(Seed, k) & 0xFFFFF) / 0x100000;
    }

    public static long _mix(long a, long b)
    {
        long h = (a * 0x27D4EB2D) ^ (b * 0x165667B1);
        h = ((h ^ (D.Shr(h, 15))) * 0x2C1B3C6D) & 0x7FFFFFFF;
        h = ((h ^ (D.Shr(h, 12))) * 0x297A2D39) & 0x7FFFFFFF;
        return h ^ (D.Shr(h, 15));
    }
}
