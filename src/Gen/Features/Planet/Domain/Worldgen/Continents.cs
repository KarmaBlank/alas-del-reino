// Traducido de features/planet/domain/worldgen/continents.dart.
#nullable disable
namespace Worldloom.Features.Planet.Domain.Worldgen;


/// <summary>
/// El carácter de un continente (`worldgen.md` §11): empuja los ruidos
/// climáticos y tiñe la paleta, sin reemplazar el generador de la parte 1.
/// </summary>
public sealed partial class ContinentCharacter : DartEnum
{
    /// <summary>Praderas y bosques suaves: donde se empieza.</summary>
    public static readonly ContinentCharacter Meadows = new("meadows", 0);
    /// <summary>Cordillera alta, con picos-nido y niebla.</summary>
    public static readonly ContinentCharacter Highlands = new("highlands", 1);
    /// <summary>Islas con arcos de roca, lagunas y arrecifes.</summary>
    public static readonly ContinentCharacter Archipelago = new("archipelago", 2);
    /// <summary>Tierras volcánicas suaves (fuego, sin peligro).</summary>
    public static readonly ContinentCharacter Volcanic = new("volcanic", 3);
    /// <summary>Mesetas secas y cañones de estratos rojos.</summary>
    public static readonly ContinentCharacter Mesas = new("mesas", 4);
    /// <summary>Fiordos fríos, hacia un polo.</summary>
    public static readonly ContinentCharacter Fjords = new("fjords", 5);
    /// <summary>Mar abierto, con islotes sueltos.</summary>
    public static readonly ContinentCharacter OpenSea = new("openSea", 6);

    public static readonly DartList<ContinentCharacter> Values = DartList<ContinentCharacter>.Unmodifiable(new ContinentCharacter[] { Meadows, Highlands, Archipelago, Volcanic, Mesas, Fjords, OpenSea });

    private ContinentCharacter(string enumName, long enumIndex) : base(enumName, enumIndex) { }
}

/// <summary>Cuánto empuja un carácter cada ruido (§11, tabla).</summary>
public partial class ContinentPush
{
    public static readonly DartMap<ContinentCharacter, ContinentPush> Of = new DartMap<ContinentCharacter, ContinentPush>
    {
        { ContinentCharacter.Meadows, new ContinentPush(continentalness: 0.25, erosion: 0.30, temperature: 0.10, humidity: 0.20) },
        { ContinentCharacter.Highlands, new ContinentPush(continentalness: 0.20, erosion: -0.55, temperature: -0.10, humidity: 0.10, land: DartList<double>.Unmodifiable(new double[] { 0.94, 1.0, 1.04 }), rock: DartList<double>.Unmodifiable(new double[] { 0.9, 0.97, 1.1 })) },
        { ContinentCharacter.Archipelago, new ContinentPush(continentalness: -0.45, erosion: 0.10, temperature: 0.20, humidity: 0.30, islands: 1.7, land: DartList<double>.Unmodifiable(new double[] { 1.04, 1.04, 0.96 })) },
        { ContinentCharacter.Volcanic, new ContinentPush(continentalness: 0.10, erosion: -0.20, temperature: 0.30, humidity: -0.30, land: DartList<double>.Unmodifiable(new double[] { 1.12, 1.0, 0.7 }), rock: DartList<double>.Unmodifiable(new double[] { 0.55, 0.52, 0.52 })) },
        { ContinentCharacter.Mesas, new ContinentPush(continentalness: 0.15, erosionTarget: 0.5, temperature: 0.20, humidity: -0.55, land: DartList<double>.Unmodifiable(new double[] { 1.15, 0.97, 0.75 }), rock: DartList<double>.Unmodifiable(new double[] { 1.35, 0.85, 0.62 })) },
        { ContinentCharacter.Fjords, new ContinentPush(continentalness: 0.05, erosion: -0.35, temperature: -0.35, humidity: 0.15, land: DartList<double>.Unmodifiable(new double[] { 0.88, 0.97, 0.95 }), rock: DartList<double>.Unmodifiable(new double[] { 0.92, 0.95, 1.02 })) },
        { ContinentCharacter.OpenSea, new ContinentPush(continentalness: -0.80, islands: 0.4) },
    };
    public readonly double Continentalness;
    public readonly double Erosion;
    public readonly double Temperature;
    public readonly double Humidity;
    /// <summary>Si no es null, la erosión se acerca a este valor (mesetas: 0,5).</summary>
    public readonly double? ErosionTarget;
    /// <summary>Multiplica la altura de las islas del mar medio.</summary>
    public readonly double Islands;
    /// <summary>Tinte del suelo y de la roca (multiplica el color lineal).</summary>
    public readonly DartList<double> Land;
    /// <summary>Tinte del suelo y de la roca (multiplica el color lineal).</summary>
    public readonly DartList<double> Rock;

    public ContinentPush(double continentalness = 0.0, double erosion = 0.0, double? erosionTarget = default, double temperature = 0.0, double humidity = 0.0, double islands = 1.0, DartList<double> land = null, DartList<double> rock = null)
    {
        land ??= DartList<double>.Unmodifiable(new double[] { 1.0, 1.0, 1.0 });
        rock ??= DartList<double>.Unmodifiable(new double[] { 1.0, 1.0, 1.0 });
        this.Continentalness = continentalness;
        this.Erosion = erosion;
        this.ErosionTarget = erosionTarget;
        this.Temperature = temperature;
        this.Humidity = humidity;
        this.Islands = islands;
        this.Land = land;
        this.Rock = rock;
    }
}

/// <summary>Un continente: una placa de la esfera con su carácter.</summary>
public partial class Continent
{
    public static readonly DartMap<ContinentCharacter, string> _names = new DartMap<ContinentCharacter, string>
    {
        { ContinentCharacter.Meadows, "Praderas del Albor" },
        { ContinentCharacter.Highlands, "Cordillera" },
        { ContinentCharacter.Archipelago, "Archipiélago" },
        { ContinentCharacter.Volcanic, "Tierras de Brasa" },
        { ContinentCharacter.Mesas, "Mesetas" },
        { ContinentCharacter.Fjords, "Fiordos" },
        { ContinentCharacter.OpenSea, "Mar Abierto" },
    };
    public readonly long Id;
    /// <summary>Centro de la placa (dirección unitaria).</summary>
    public readonly double Cx;
    /// <summary>Centro de la placa (dirección unitaria).</summary>
    public readonly double Cy;
    /// <summary>Centro de la placa (dirección unitaria).</summary>
    public readonly double Cz;
    public readonly ContinentCharacter Character;

    public Continent(long id, double cx, double cy, double cz, ContinentCharacter character)
    {
        this.Id = id;
        this.Cx = cx;
        this.Cy = cy;
        this.Cz = cz;
        this.Character = character;
    }

    /// <summary>Nombre provisorio hasta el generador de nombres (`mundo_vivo.md` §4).</summary>
    public string Name
    {
        get => $"{D.S(_names[Character])} {Id + 1}";
    }
}

/// <summary>El empuje mezclado en un punto (resultado de [Continents.at]).</summary>
public partial class ContinentMix
{
    public double Continentalness = 0.0;
    public double Erosion = 0.0;
    public double Temperature = 0.0;
    public double Humidity = 0.0;
    public double ErosionPull = 0.0;
    public double ErosionTarget = 0.0;
    public double Islands = 1.0;
    public double LandR = 1.0;
    public double LandG = 1.0;
    public double LandB = 1.0;
    public double RockR = 1.0;
    public double RockG = 1.0;
    public double RockB = 1.0;
    /// <summary>La placa con más peso.</summary>
    public long Dominant = 0;
}

/// <summary>
/// Las placas del planeta (`worldgen.md` §11). Deterministas por semilla;
/// [start] es la dirección donde se prefiere aparecer: su placa es la de
/// inicio.
/// </summary>
public partial class Continents
{
    /// <summary>Qué tan suave es el borde: más alto, más angosto (~1500 u).</summary>
    public const double _sharpness = 34.0;
    public DartList<Continent> Plates;
    public long StartId;
    public DartList<ContinentPush> _pushes;
    public double[] _weights;
    public readonly double[] _bent = new double[3L];
    public readonly FastNoiseLite _warp;

    public Continents(long seed, double startX = 0.0, double startY = 0.0, double startZ = 1.0)
    {
        this._warp = D.Also(new FastNoiseLite(seed: seed * 31 + 40), o1_ =>
        {
            o1_.DomainWarpType = DomainWarpType.OpenSimplex2;
            o1_.DomainWarpAmp = 0.07;
            o1_.Frequency = 2.2;
        });
        var rng = new DartRandom(seed * 7919 + 17);
        long n = 10 + (seed & 1);
        // Fibonacci sobre la esfera, girado y sacudido por la semilla.
        double turn = rng.NextDouble() * System.Math.PI * 2L;
        DartList<DartList<double>> pts = new DartList<DartList<double>>();
        for (long i = 0; i < n; i++)
        {
            double y = 1L - ((i + 0.5) / n) * 2L;
            double r = System.Math.Sqrt(1L - y * y);
            double a = i * System.Math.PI * (3L - System.Math.Sqrt(5L)) + turn;
            double x = System.Math.Cos(a) * r + (rng.NextDouble() - 0.5) * 0.25;
            double yy = y + (rng.NextDouble() - 0.5) * 0.25;
            double z = System.Math.Sin(a) * r + (rng.NextDouble() - 0.5) * 0.25;
            double l = System.Math.Sqrt(x * x + yy * yy + z * z);
            x /= l;
            yy /= l;
            z /= l;
            pts.Add(DartList<double>.Of(new double[] { x, yy, z }));
        }
        // Vecinas: más cerca que 1,35 veces el espaciado medio.
        double spacing = System.Math.Sqrt((4L * System.Math.PI) / n);
        bool near(long a, long b)
        {
            double d = pts[a][0] * pts[b][0] + pts[a][1] * pts[b][1] + pts[a][2] * pts[b][2];
            return System.Math.Acos(D.Clamp((double)d, -1.0, 1.0)) < spacing * 1.35;
        }
        var chars = DartList<ContinentCharacter>.Filled(n, null);
        // Inicio: la placa más cercana a [start].
        long start = 0;
        double best = -2.0;
        for (long i = 0; i < n; i++)
        {
            double d = pts[i][0] * startX + pts[i][1] * startY + pts[i][2] * startZ;
            if (d > best)
            {
                best = d;
                start = i;
            }
        }
        chars[start] = ContinentCharacter.Meadows;
        // Fiordos: hacia los polos (uno por polo si son dos).
        long fjords = (n == 11) ? 2L : 1L;
        for (long f = 0; f < fjords; f++)
        {
            double sign = (f == 0) ? (rng.NextBool() ? 1.0 : -1.0) : 0.0;
            long pick = -1;
            double top = -2.0;
            for (long i = 0; i < n; i++)
            {
                if (chars[i] is not null)
                {
                    continue;
                }
                double v = (f == 0) ? pts[i][1] * sign : System.Math.Abs(pts[i][1]);
                if (v > top)
                {
                    top = v;
                    pick = i;
                }
            }
            chars[pick] = ContinentCharacter.Fjords;
        }
        // Mar abierto: dos placas que no tocan el inicio.
        var free = D.Build(new DartList<long>(), l2_ =>
        {
            for (long i = 0; i < n; i++)
            {
                if ((chars[i] is null) && (!near(i, start)))
                {
                    l2_.Add(i);
                }
            }
        });
        free.Shuffle(rng);
        foreach (long i in free.Take(2L))
        {
            chars[i] = ContinentCharacter.OpenSea;
        }
        // El resto, barajado.
        var rest = DartList<ContinentCharacter>.Of(new ContinentCharacter[]
        {
            ContinentCharacter.Highlands,
            ContinentCharacter.Highlands,
            ContinentCharacter.Archipelago,
            ContinentCharacter.Archipelago,
            ContinentCharacter.Volcanic,
            ContinentCharacter.Mesas,
            ContinentCharacter.OpenSea,
        });
        rest.Shuffle(rng);
        // Si no hubo dos placas de mar lejos del inicio, falta una de mar:
        // queda al final de la lista y se usa solo si sobra lugar.
        long seaPlaced = chars.Where((ContinentCharacter c) => c == ContinentCharacter.OpenSea).Length;
        if (seaPlaced >= 2)
        {
            rest.Remove(ContinentCharacter.OpenSea);
        }
        long k = 0;
        for (long i = 0; i < n; i++)
        {
            if (chars[i] is not null)
            {
                continue;
            }
            var c = rest[D.Mod(k++, rest.Length)];
            // El inicio nunca tiene mar abierto al lado.
            if ((c == ContinentCharacter.OpenSea) && near(i, start))
            {
                c = ContinentCharacter.Archipelago;
            }
            chars[i] = c;
        }
        Plates = D.Build(new DartList<Continent>(), l3_ =>
        {
            for (long i = 0; i < n; i++)
            {
                l3_.Add(new Continent(i, pts[i][0], pts[i][1], pts[i][2], chars[i]));
            }
        });
        StartId = start;
        _pushes = D.Build(new DartList<ContinentPush>(), l4_ =>
        {
            foreach (var p in Plates)
            {
                l4_.Add(ContinentPush.Of[p.Character]);
            }
        });
        _weights = new double[n];
    }

    /// <summary>
    /// Mezcla los empujes de las placas en la dirección (x, y, z) (unitaria)
    /// y los deja en [out]. ~0,4 µs.
    /// </summary>
    public void At(double x, double y, double z, ContinentMix @out)
    {
        // Bordes ondulados: se tuerce la dirección antes de buscar la placa.
        _warp.DomainWarp3Into(x, y, z, _bent);
        double wx = _bent[0];
        double wy = _bent[1];
        double wz = _bent[2];
        double maxDot = -2.0;
        for (long i = 0; i < Plates.Length; i++)
        {
            var p = Plates[i];
            double d = p.Cx * wx + p.Cy * wy + p.Cz * wz;
            _weights[i] = d;
            if (d > maxDot)
            {
                maxDot = d;
                @out.Dominant = i;
            }
        }
        double sum = 0.0;
        for (long i = 0; i < Plates.Length; i++)
        {
            double e = _weights[i] - maxDot;
            double v = (e < (-0.25)) ? 0.0 : System.Math.Exp(e * _sharpness);
            _weights[i] = v;
            sum += v;
        }
        var o5_ = @out;
        o5_.Continentalness = 0.0;
        o5_.Erosion = 0.0;
        o5_.Temperature = 0.0;
        o5_.Humidity = 0.0;
        o5_.ErosionPull = 0.0;
        o5_.ErosionTarget = 0.0;
        o5_.Islands = 0.0;
        o5_.LandR = 0.0;
        o5_.LandG = 0.0;
        o5_.LandB = 0.0;
        o5_.RockR = 0.0;
        o5_.RockG = 0.0;
        o5_.RockB = 0.0;
        for (long i = 0; i < Plates.Length; i++)
        {
            double v = _weights[i] / sum;
            if (v == 0)
            {
                continue;
            }
            var p = _pushes[i];
            var o6_ = @out;
            o6_.Continentalness += p.Continentalness * v;
            o6_.Erosion += p.Erosion * v;
            o6_.Temperature += p.Temperature * v;
            o6_.Humidity += p.Humidity * v;
            o6_.Islands += p.Islands * v;
            o6_.LandR += p.Land[0] * v;
            o6_.LandG += p.Land[1] * v;
            o6_.LandB += p.Land[2] * v;
            o6_.RockR += p.Rock[0] * v;
            o6_.RockG += p.Rock[1] * v;
            o6_.RockB += p.Rock[2] * v;
            double? t = p.ErosionTarget;
            if (t is not null)
            {
                var o7_ = @out;
                o7_.ErosionPull += 0.7 * v;
                o7_.ErosionTarget += t.Value * v;
            }
        }
        if (@out.ErosionPull > 0L)
        {
            @out.ErosionTarget /= @out.ErosionPull / 0.7;
        }
    }

    /// <summary>El continente en esa dirección (la placa con más peso).</summary>
    public Continent ContinentAt(double x, double y, double z)
    {
        var mix = new ContinentMix();
        At(x, y, z, mix);
        return Plates[mix.Dominant];
    }

    /// <summary>Si dos placas son vecinas (para las reglas del reparto y los tests).</summary>
    public bool Neighbors(long a, long b)
    {
        var pa = Plates[a];
        var pb = Plates[b];
        double d = pa.Cx * pb.Cx + pa.Cy * pb.Cy + pa.Cz * pb.Cz;
        return System.Math.Acos(D.Clamp((double)d, -1.0, 1.0)) < System.Math.Sqrt((4L * System.Math.PI) / Plates.Length) * 1.35;
    }
}
