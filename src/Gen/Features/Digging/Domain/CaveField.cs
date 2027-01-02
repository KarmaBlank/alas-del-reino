// Traducido de features/digging/domain/cave_field.dart.
#nullable disable
namespace Worldloom.Features.Digging.Domain;
using System.Runtime.Intrinsics;
using Worldloom.Core.Noise;


/// <summary>
/// Las cuevas v2 (`cuevas_v2.md` §3): queso, espagueti y fideos como un
/// campo 3D que sale solo de la semilla. Dart puro: lo mismo en el hilo
/// del juego y en los isolates.
///
/// [air] &gt; 0 es hueco (en u, aproximadamente la distancia a la roca); la
/// densidad del suelo queda `min(suelo − |p|, −air)` y después se aplican
/// las operaciones del jugador.
///
/// El ruido se evalúa en los vértices de una rejilla cartesiana global de
/// [step] u y se mezcla con un B-spline cuadrático: la mezcla *es* la
/// definición (la malla, la física y las pruebas leen el mismo campo).
/// </summary>
public partial class CaveField
{
    [System.ThreadStatic] public static CaveField _last;
    /// <summary>El terreno del mundo ([PlanetConfig.Terrain]): dos mundos con la misma semilla no comparten campo.</summary>
    public long Terrain = 1;
    /// <summary>La rejilla de muestras (u).</summary>
    public const double Step = 0.6;
    /// <summary>
    /// Las cuevas empiezan a [top] u bajo el suelo natural (fundido hasta
    /// [topFull]) y se cierran antes de la roca dura ([bottomFull] a
    /// [bottom]).
    /// </summary>
    public const double Top = 14.0;
    /// <summary>
    /// Las cuevas empiezan a [top] u bajo el suelo natural (fundido hasta
    /// [topFull]) y se cierran antes de la roca dura ([bottomFull] a
    /// [bottom]).
    /// </summary>
    public const double TopFull = 20.0;
    /// <summary>
    /// Las cuevas empiezan a [top] u bajo el suelo natural (fundido hasta
    /// [topFull]) y se cierran antes de la roca dura ([bottomFull] a
    /// [bottom]).
    /// </summary>
    public const double BottomFull = 74.0;
    /// <summary>
    /// Las cuevas empiezan a [top] u bajo el suelo natural (fundido hasta
    /// [topFull]) y se cierran antes de la roca dura ([bottomFull] a
    /// [bottom]).
    /// </summary>
    public const double Bottom = 80.0;
    /// <summary>
    /// Ondas (u) del queso, de la zona que cambia su umbral, del espagueti y
    /// de los fideos.
    /// </summary>
    public const double CheeseWave = 56.0;
    /// <summary>
    /// Ondas (u) del queso, de la zona que cambia su umbral, del espagueti y
    /// de los fideos.
    /// </summary>
    public const double RegionWave = 300.0;
    public const double SpaghettiWave = 40.0;
    /// <summary>Ondas (u) del serpenteo de las grutas y de los nichos de sus cavernas (§15).</summary>
    public const double SwayWave = 24.0, LobeWave = 9.0;
    /// <summary>
    /// Aplastado vertical: la frecuencia radial se multiplica por esto. El
    /// queso, parejo (v2.1: cavernas de hasta 25–30 u de alto; lo de «más
    /// anchas que altas» lo dan las capas); el espagueti, más ancho que alto.
    /// </summary>
    public const double CheeseSquash = 1.0;
    /// <summary>
    /// Aplastado vertical: la frecuencia radial se multiplica por esto. El
    /// queso, parejo (v2.1: cavernas de hasta 25–30 u de alto; lo de «más
    /// anchas que altas» lo dan las capas); el espagueti, más ancho que alto.
    /// </summary>
    public const double SpaghettiSquash = 1.3;
    /// <summary>
    /// Las capas (`cuevas_v2.md` §3, v2.1): un ruido de onda [layerWave] en
    /// el plano y [layerWave] / [layerSquash] en la vertical; el queso pierde
    /// `layerAmp · capa²` u de hueco. Donde la capa pasa por 0 (hojas casi
    /// horizontales) el queso queda entero: salones anchos, con piso y techo,
    /// en vez de burbujas.
    /// </summary>
    public const double LayerWave = 70.0;
    /// <summary>
    /// Las capas (`cuevas_v2.md` §3, v2.1): un ruido de onda [layerWave] en
    /// el plano y [layerWave] / [layerSquash] en la vertical; el queso pierde
    /// `layerAmp · capa²` u de hueco. Donde la capa pasa por 0 (hojas casi
    /// horizontales) el queso queda entero: salones anchos, con piso y techo,
    /// en vez de burbujas.
    /// </summary>
    public const double LayerSquash = 4.0;
    /// <summary>
    /// Las capas (`cuevas_v2.md` §3, v2.1): un ruido de onda [layerWave] en
    /// el plano y [layerWave] / [layerSquash] en la vertical; el queso pierde
    /// `layerAmp · capa²` u de hueco. Donde la capa pasa por 0 (hojas casi
    /// horizontales) el queso queda entero: salones anchos, con piso y techo,
    /// en vez de burbujas.
    /// </summary>
    public const double LayerAmp = 28.0;
    /// <summary>
    /// Pilares: un ruido fino en el plano ([pillarWave]) y largo en la
    /// vertical (× [pillarSquash] de frecuencia) vuelve a poner roca en el
    /// queso donde pasa [pillarCut], solo en las zonas de un ruido lento.
    /// </summary>
    public const double PillarWave = 9.0;
    /// <summary>
    /// Pilares: un ruido fino en el plano ([pillarWave]) y largo en la
    /// vertical (× [pillarSquash] de frecuencia) vuelve a poner roca en el
    /// queso donde pasa [pillarCut], solo en las zonas de un ruido lento.
    /// </summary>
    public const double PillarSquash = 0.22;
    /// <summary>
    /// Pilares: un ruido fino en el plano ([pillarWave]) y largo en la
    /// vertical (× [pillarSquash] de frecuencia) vuelve a poner roca en el
    /// queso donde pasa [pillarCut], solo en las zonas de un ruido lento.
    /// </summary>
    public const double PillarCut = 0.42;
    /// <summary>
    /// Deformación del dominio (domain warp) del queso y del espagueti: las
    /// coordenadas se corren hasta [warpAmp] u con un ruido de onda
    /// [warpWave]; así no se lee «ruido».
    /// </summary>
    public const double WarpWave = 34.0;
    /// <summary>
    /// Deformación del dominio (domain warp) del queso y del espagueti: las
    /// coordenadas se corren hasta [warpAmp] u con un ruido de onda
    /// [warpWave]; así no se lee «ruido».
    /// </summary>
    public const double WarpAmp = 4.5;
    /// <summary>
    /// Gradiente medio del ruido de una octava (y de dos) a frecuencia 1:
    /// para pasar el valor a «u de distancia» (medido, `cave_field_test`).
    /// </summary>
    public const double _grad1 = 2.87;
    /// <summary>
    /// Gradiente medio del ruido de una octava (y de dos) a frecuencia 1:
    /// para pasar el valor a «u de distancia» (medido, `cave_field_test`).
    /// </summary>
    public const double _grad2 = 2.7;
    /// <summary>Umbral del queso: hueco donde el ruido pasa `cheeseCut − 0,10·zona`.</summary>
    public const double CheeseCut = 0.12;
    /// <summary>Umbral del queso: hueco donde el ruido pasa `cheeseCut − 0,10·zona`.</summary>
    public const double RegionShift = 0.1;
    /// <summary>
    /// Grosor del espagueti y de los fideos (en valor de ruido): el
    /// espagueti, de 3 a 6 u de ancho (v2.1).
    /// </summary>
    public const double SpaghettiWidth = 0.165;
    /// <summary>Lo más hueco que cuenta [air] (u): más adentro no importa.</summary>
    public const double MaxAir = 6.0;
    /// <summary>
    /// Aspereza de la roca: un ruido corto que corre la pared hasta
    /// [roughAmp] u. Sin él un espagueti era un tubo perfecto y, con las
    /// caras planas de la malla, se leía con anillos (`cuevas_v2.md` §7).
    /// </summary>
    public const double RoughWave = 3.5;
    /// <summary>
    /// Aspereza de la roca: un ruido corto que corre la pared hasta
    /// [roughAmp] u. Sin él un espagueti era un tubo perfecto y, con las
    /// caras planas de la malla, se leía con anillos (`cuevas_v2.md` §7).
    /// </summary>
    public const double RoughAmp = 0.4;
    /// <summary>Valores crudos por vértice de la rejilla.</summary>
    public const long Raw = 12;
    /// <summary>
    /// Celdas de [entranceCell] u (en la esfera del mar), a lo sumo una
    /// entrada cada una: un punto al azar de la celda donde el ruido de
    /// entradas pasa [entranceCut]. Ahí el techo de las cuevas sube de
    /// [top] a [entranceTop] (sobre el suelo) en un disco de
    /// [entranceRadius] u: el queso o el espagueti que pasa por debajo
    /// rompe la superficie con su propia forma. Sin tubo ni sala.
    /// </summary>
    public const double EntranceCell = 90.0;
    /// <summary>
    /// Celdas de [entranceCell] u (en la esfera del mar), a lo sumo una
    /// entrada cada una: un punto al azar de la celda donde el ruido de
    /// entradas pasa [entranceCut]. Ahí el techo de las cuevas sube de
    /// [top] a [entranceTop] (sobre el suelo) en un disco de
    /// [entranceRadius] u: el queso o el espagueti que pasa por debajo
    /// rompe la superficie con su propia forma. Sin tubo ni sala.
    /// </summary>
    public const double EntranceRadius = 11.0;
    public const double EntranceTop = -6.0;
    public const double EntranceWave = 420.0;
    public const double EntranceCut = 0.2;
    /// <summary>
    /// Hasta dónde llega el techo bajo de una entrada (de 1 en el medio a 0
    /// en [entranceRadius]): pleno hasta esta parte del radio.
    /// </summary>
    public const double EntranceCore = 0.45;
    /// <summary>
    /// Las entradas solo abren donde el suelo natural está a esto o más
    /// sobre el mar (u): más abajo, el mar no se descarta bajo tierra
    /// (`water.md` §16) y se veía en el fondo del pozo.
    /// </summary>
    public const double EntranceGround = 14.0;
    public const double EntranceBand = 4.0;
    public const double EntranceBandOut = 7.0;
    /// <summary>Sin agua a menos de [aquiferDry] u bajo el suelo (ni en las bocas).</summary>
    public const double AquiferDry = 16.0;
    /// <summary>
    /// La roca (u) bajo el lecho de un lago (2026-12-29, «hay agua en el
    /// techo»): el agua nunca queda sobre un túnel.
    /// </summary>
    public const double LakeBed = 2.0;
    /// <summary>Las honduras (u bajo el suelo) que mira [openAt].</summary>
    public static readonly DartList<double> OpenDepths = DartList<double>.Unmodifiable(new double[] { 0.15, 0.5, 1.0 });
    public readonly long Seed;
    /// <summary>
    /// Las cuevas v3 (`cuevas_v3.md` §6.1, paso 3, `ALAS_CUEVAS_V3=1`): si
    /// está, reemplaza al ruido de v2 en todo lo que lee el campo ([air],
    /// [airCoarse], [density], el techo y las entradas). Los acuíferos
    /// siguen (§9), sin los diques de v2 (cortaban las galerías con
    /// paredes planas).
    /// </summary>
    public CaveWorldV3 V3;
    /// <summary>Radio del nivel del mar (u).</summary>
    public readonly double Sea;
    public FastNoiseLite _cheese;
    public FastNoiseLite _region;
    public FastNoiseLite _spA;
    public FastNoiseLite _spB;
    public FastNoiseLite _spW;
    public FastNoiseLite _noA;
    public FastNoiseLite _noB;
    public FastNoiseLite _noGate;
    public FastNoiseLite _rough;
    public FastNoiseLite _layer;
    public FastNoiseLite _pillar;
    public FastNoiseLite _pillarGate;
    public FastNoiseLite _warpX;
    public FastNoiseLite _warpY;
    public FastNoiseLite _warpZ;
    public FastNoiseLite _entrance;
    /// <summary>
    /// Qué término mandó en el último [airFrom] (para medir, `cuevas_v2.md`
    /// §11): 0 roca, 1 queso, 2 espagueti, 3 fideos.
    /// </summary>
    public long LastTerm = 0;
    public readonly DartMap<long, Vector3> _sites = new DartMap<long, Vector3>();
    /// <summary>
    /// El suelo natural (un radio) en una dirección, para saber a qué altura
    /// está el sitio de cada entrada (lo pone `caveFieldOf`). Sin él, las
    /// entradas abren en toda su columna.
    /// </summary>
    public System.Func<double, double, double, double> GroundAt;
    // ── Un punto (física) ──────────────────────────────────────────────
    public readonly DartMap<long, double[]> _cache = new DartMap<long, double[]>();
    public readonly double[] _tmp = new double[Raw];
    /// <summary>
    /// Lo que se suma a cada vértice de la mezcla de [spline] para tener los
    /// valores un paso (0,6 u) más arriba, a primer orden.
    /// </summary>
    public readonly double[] _up = new double[27L];
    public readonly double[] _dw = new double[9L];
    public readonly double[] _coarse = new double[Raw];
    public double _qx = DartDouble.Nan;
    public double _qy = 0.0;
    public double _qz = 0.0;
    public double _qLevel = 0.0;
    public double _qBed = 0.0;
    public readonly double[] _w = new double[9L];

    public CaveField(long seed, double sea)
    {
        this.Seed = seed;
        this.Sea = sea;
        FastNoiseLite n(long k, double wavelength, long octaves = 1)
        {
            var o1_ = new FastNoiseLite(seed: Seed * 131 + 7919 * k);
            o1_.NoiseType = NoiseType.OpenSimplex2;
            o1_.FractalType = (octaves > 1) ? FractalType.Fbm : FractalType.None;
            o1_.Octaves = octaves;
            o1_.Frequency = 1L / wavelength;
            return o1_;
        }
        _cheese = n(1L, CheeseWave, octaves: 2L);
        _region = n(2L, RegionWave);
        _spA = n(3L, SpaghettiWave);
        _spB = n(4L, SpaghettiWave);
        _spW = n(5L, 60.0);
        _noA = n(6L, SwayWave);
        _noB = n(7L, SwayWave);
        _noGate = n(8L, LobeWave);
        _rough = n(9L, RoughWave);
        _layer = n(10L, LayerWave);
        _pillar = n(11L, PillarWave);
        _pillarGate = n(12L, 110.0);
        _warpX = n(13L, WarpWave);
        _warpY = n(14L, WarpWave);
        _warpZ = n(15L, WarpWave);
        _entrance = n(16L, EntranceWave);
        _lanes();
    }

    /// <summary>El de esta semilla y este mar (uno por isolate).</summary>
    public static CaveField Of(long seed, double sea, long terrain = 1)
    {
        var c = _last;
        if ((c is not null) && (c.Seed == seed) && (c.Sea == sea) && (c.Terrain == terrain))
        {
            return c;
        }
        return _last = new CaveField(seed, sea) { Terrain = terrain };
    }

    /// <summary>
    /// El techo de las cuevas (u bajo el suelo natural) para decidir dónde
    /// mirar: [top] en v2, [CaveWorldV3.top] en v3.
    /// </summary>
    public double Ceiling
    {
        get => (V3 is not null) ? CaveWorldV3.Top : Top;
    }

    /// <summary>El fondo de las cuevas (u bajo el suelo natural).</summary>
    public double FloorDepth
    {
        get => (V3 is not null) ? CaveWorldV3.Bottom : Bottom;
    }

    /// <summary>[inLayer] con el techo de este campo.</summary>
    public bool InCaveLayer(double depth)
    {
        return depth > Ceiling - 2L;
    }

    /// <summary>
    /// Hasta dónde (u, en la esfera del mar) abre el suelo una boca: el
    /// disco de [entrancesNear] y de las ventanas del picado.
    /// </summary>
    public double MouthRadius
    {
        get => (V3 is not null) ? CaveWorldV3.MouthRadius : EntranceRadius;
    }

    /// <summary>
    /// Los [raw] valores crudos en el punto (x, y, z) (un vértice de la
    /// rejilla), en [out] desde [o].
    /// </summary>
    public void Sample(double x, double y, double z, double[] @out, long o)
    {
        double len = System.Math.Sqrt(x * x + y * y + z * z);
        if (SimplexLanes.On)
        {
            _sampleLanes(x, y, z, len, @out, (int)o);
            return;
        }
        double ux = x / len;
        double uy = y / len;
        double uz = z / len;
        double h = len - Sea;
        // Coordenadas aplastadas en lo radial: el punto sobre la esfera del mar
        // más la altura escalada (tangencialmente casi igual que el real).
        double rl = Sea + h * LayerSquash;
        double rp = Sea + h * PillarSquash;
        // El queso y el espagueti, en el punto corrido (domain warp).
        double wx = x + WarpAmp * _warpX.GetNoise3(x, y, z);
        double wy = y + WarpAmp * _warpY.GetNoise3(x, y, z);
        double wz = z + WarpAmp * _warpZ.GetNoise3(x, y, z);
        double wl = System.Math.Sqrt(wx * wx + wy * wy + wz * wz);
        double vx = wx / wl;
        double vy = wy / wl;
        double vz = wz / wl;
        double wh = wl - Sea;
        double rc = Sea + wh * CheeseSquash;
        double rs = Sea + wh * SpaghettiSquash;
        @out[o] = _cheese.GetNoise3(vx * rc, vy * rc, vz * rc);
        @out[o + 1] = _region.GetNoise3(x, y, z);
        @out[o + 2] = _spA.GetNoise3(vx * rs, vy * rs, vz * rs);
        @out[o + 3] = _spB.GetNoise3(vx * rs, vy * rs, vz * rs);
        @out[o + 4] = _spW.GetNoise3(x, y, z);
        @out[o + 5] = _noA.GetNoise3(x, y, z);
        @out[o + 6] = _noB.GetNoise3(x, y, z);
        @out[o + 7] = _noGate.GetNoise3(x, y, z);
        @out[o + 8] = _rough.GetNoise3(x, y, z);
        @out[o + 9] = _layer.GetNoise3(ux * rl, uy * rl, uz * rl);
        @out[o + 10] = _pillar.GetNoise3(ux * rp, uy * rp, uz * rp);
        @out[o + 11] = _pillarGate.GetNoise3(x, y, z);
    }

    Vector256<double> _freqA, _freqB, _freqC, _freqD;
    Vector128<int> _seedA, _seedB, _seedC, _seedD;

    /// <summary>Las semillas y las ondas de los 16 ruidos, de a cuatro ([_sampleLanes]).</summary>
    void _lanes()
    {
        static (Vector256<double>, Vector128<int>) four(FastNoiseLite a, FastNoiseLite b, FastNoiseLite c, FastNoiseLite d, int more = 0) =>
            (Vector256.Create(a.Frequency, b.Frequency, c.Frequency, d.Frequency), Vector128.Create((int)a.Seed, (int)b.Seed + more, (int)c.Seed, (int)d.Seed));
        (_freqA, _seedA) = four(_warpX, _warpY, _warpZ, _region);
        (_freqB, _seedB) = four(_noA, _noB, _noGate, _rough);
        (_freqC, _seedC) = four(_spW, _pillarGate, _layer, _pillar);
        (_freqD, _seedD) = four(_cheese, _cheese, _spA, _spB, 1);
    }

    /// <summary>[Sample] de a cuatro ruidos: los mismos valores, bit a bit.</summary>
    void _sampleLanes(double x, double y, double z, double len, double[] @out, int o)
    {
        static Vector256<double> run(Vector128<int> seed, Vector256<double> f, Vector256<double> px, Vector256<double> py, Vector256<double> pz)
        {
            (px, py, pz) = (px * f, py * f, pz * f);
            SimplexLanes.Turn(ref px, ref py, ref pz);
            return SimplexLanes.Four(seed, px, py, pz);
        }
        double ux = x / len, uy = y / len, uz = z / len, h = len - Sea;
        double rl = Sea + h * LayerSquash, rp = Sea + h * PillarSquash;
        Vector256<double> ax = Vector256.Create(x), ay = Vector256.Create(y), az = Vector256.Create(z);
        var a = run(_seedA, _freqA, ax, ay, az);
        var b = run(_seedB, _freqB, ax, ay, az);
        var c = run(_seedC, _freqC, Vector256.Create(x, x, ux * rl, ux * rp), Vector256.Create(y, y, uy * rl, uy * rp), Vector256.Create(z, z, uz * rl, uz * rp));
        double wx = x + WarpAmp * a[0], wy = y + WarpAmp * a[1], wz = z + WarpAmp * a[2];
        double wl = System.Math.Sqrt(wx * wx + wy * wy + wz * wz);
        double vx = wx / wl, vy = wy / wl, vz = wz / wl, wh = wl - Sea;
        double rc = Sea + wh * CheeseSquash, rs = Sea + wh * SpaghettiSquash;
        Vector256<double> dx = Vector256.Create(vx * rc, vx * rc, vx * rs, vx * rs) * _freqD, dy = Vector256.Create(vy * rc, vy * rc, vy * rs, vy * rs) * _freqD, dz = Vector256.Create(vz * rc, vz * rc, vz * rs, vz * rs) * _freqD;
        SimplexLanes.Turn(ref dx, ref dy, ref dz);
        // La segunda octava del queso, con el punto ya girado.
        var twice = Vector256.Create(1.0, _cheese.Lacunarity, 1.0, 1.0);
        var d = SimplexLanes.Four(_seedD, dx * twice, dy * twice, dz * twice);
        double amp = _cheese._fractalBounding;
        @out[o] = d[0] * amp + d[1] * (amp * _cheese._gain);
        @out[o + 1] = a[3];
        @out[o + 2] = d[2];
        @out[o + 3] = d[3];
        @out[o + 4] = c[0];
        @out[o + 5] = b[0];
        @out[o + 6] = b[1];
        @out[o + 7] = b[2];
        @out[o + 8] = b[3];
        @out[o + 9] = c[2];
        @out[o + 10] = c[3];
        @out[o + 11] = c[1];
    }

    /// <summary>
    /// El hueco (u, &gt; 0 hueco) con los valores crudos [v] (desde [o]) ya
    /// interpolados, a [depth] u bajo el suelo natural que está a [ground]
    /// (un radio).
    /// </summary>
    public double AirFrom(double[] v, long o, double depth, double ground, double t = 14.0)
    {
        double mask = _mask(depth, ground, t);
        if (mask <= 0L)
        {
            return (-MaxAir) * 2L;
        }
        // Queso, partido en capas y con pilares.
        double cut = CheeseCut - RegionShift * v[o + 1];
        double l = v[o + 9];
        double cheese = (v[o] - cut) * (CheeseWave / _grad2) - LayerAmp * l * l;
        double pg = v[o + 11];
        if (pg > 0L)
        {
            double pc = PillarCut + 0.35 * (1L - _smooth(0.0, 0.4, pg));
            cheese = System.Math.Min(cheese, (pc - v[o + 10]) * (PillarWave / _grad1));
        }
        // Espagueti.
        double sw = SpaghettiWidth * (1L + 0.3 * v[o + 4]);
        double sa = v[o + 2];
        double sb = v[o + 3];
        double spaghetti = (sw - System.Math.Sqrt(sa * sa + sb * sb)) * (SpaghettiWave / _grad1);
        double a = System.Math.Max(cheese, spaghetti);
        LastTerm = (a <= 0L) ? 0L : (a == cheese) ? 1L : 2L;
        a = System.Math.Min(a + RoughAmp * v[o + 8], MaxAir);
        return a - (1L - mask) * MaxAir * 2L;
    }

    readonly System.Collections.Generic.Dictionary<Vector3, Grotto> _grottos = new();
    readonly System.Collections.Generic.Dictionary<long, Grotto[]> _grottoCells = new();
    long _grottoKey = long.MinValue;
    Grotto[] _grottoHere = [];

    /// <summary>La gruta de la entrada en [site] (`cuevas_v2.md` §15), o null si ahí no cabe.</summary>
    /// <summary>Si las bocas llevan peñasco (`cuevas_v2.md` §15.11): los mundos de antes quedan como estaban.</summary>
    public bool Crags => Terrain >= 5;

    public Grotto GrottoOf(Vector3 site)
    {
        if (site is null || GroundAt is null || V3 is not null) return null;
        if (_grottos.TryGetValue(site, out var hit)) return hit;
        if (_grottos.Count > 2048) _grottos.Clear();
        var g = _alone(site);
        if (g is not null)
        {
            // De dos que se pisan queda la de la boca con menor X.
            const int most = 3;
            long ci = D.Floor(site.X / EntranceCell), cj = D.Floor(site.Y / EntranceCell), ck = D.Floor(site.Z / EntranceCell);
            for (int a = -most; a <= most && g is not null; a++)
                for (int b = -most; b <= most && g is not null; b++)
                    for (int e = -most; e <= most; e++)
                    {
                        var other = EntranceSite(ci + a, cj + b, ck + e);
                        if (other is null || other.X >= site.X || other.DistanceTo(site) > GrottoApart || _alone(other) is not { } o || !g.Clashes(o)) continue;
                        g = null;
                        break;
                    }
            // Otra cueva se mete en la guarida: se queda sin ella (`mazmorras_v2.md` §12.1).
            for (int a = -most; a <= most && g is { HasDen: true }; a++)
                for (int b = -most; b <= most && g.HasDen; b++)
                    for (int e = -most; e <= most; e++)
                    {
                        var other = EntranceSite(ci + a, cj + b, ck + e);
                        if (other is null || other.Equals(site) || other.DistanceTo(site) > GrottoApart || _alone(other) is not { } o || !g.DenClashes(o)) continue;
                        g.DropDen();
                        break;
                    }
        }
        return _grottos[site] = g;
    }

    readonly System.Collections.Generic.Dictionary<Vector3, Grotto> _alones = new();

    /// <summary>La que cabría en [site] si no hubiera otra cerca.</summary>
    Grotto _alone(Vector3 site)
    {
        if (_alones.TryGetValue(site, out var hit)) return hit;
        if (_alones.Count > 4096) _alones.Clear();
        return _alones[site] = Grotto.Of(site, Seed, Sea, GroundAt, Crags);
    }

    /// <summary>Entre bocas más lejos que esto no se pisan (u).</summary>
    const double GrottoApart = 260.0;

    /// <summary>Lo más lejos que llega una gruta de su boca (u).</summary>
    public const double GrottoReach = 175.0;
    const double GrottoCell = 24.0;

    /// <summary>Las grutas que pueden tocar la celda de 24 u de (x, y, z).</summary>
    public Grotto[] GrottosAt(double x, double y, double z)
    {
        if (GroundAt is null || V3 is not null) return [];
        double len = System.Math.Sqrt(x * x + y * y + z * z), k = Sea / len / GrottoCell;
        long i = D.Floor(x * k), j = D.Floor(y * k), m = D.Floor(z * k), key = _key(i, j, m);
        if (key == _grottoKey) return _grottoHere;
        if (!_grottoCells.TryGetValue(key, out var here))
        {
            if (_grottoCells.Count > 8192) _grottoCells.Clear();
            var c = Vector3.Create((i + 0.5) * GrottoCell, (j + 0.5) * GrottoCell, (m + 0.5) * GrottoCell);
            var d = c.Normalized();
            var found = new System.Collections.Generic.List<Grotto>();
            int most = (int)System.Math.Ceiling(GrottoReach / EntranceCell);
            long ci = D.Floor(c.X / EntranceCell), cj = D.Floor(c.Y / EntranceCell), ck = D.Floor(c.Z / EntranceCell);
            for (int a = -most; a <= most; a++)
                for (int b = -most; b <= most; b++)
                    for (int e = -most; e <= most; e++)
                    {
                        var site = EntranceSite(ci + a, cj + b, ck + e);
                        if (site is null || site.DistanceTo(c) > GrottoReach + GrottoCell) continue;
                        var gr = GrottoOf(site);
                        // La mitad de la diagonal de la celda.
                        if (gr is not null && gr.Near(d.X, d.Y, d.Z, GrottoCell * 0.87)) found.Add(gr);
                    }
            _grottoCells[key] = here = found.ToArray();
        }
        _grottoKey = key;
        return _grottoHere = here;
    }

    /// <summary>El camino de [g] de la boca a la caverna, con su serpenteo (un punto cada ~2–4 u).</summary>
    public Vector3[] PathOf(Grotto g) => System.Array.ConvertAll(g.Path, p => SwayOf(g, p));

    /// <summary>Dónde queda [p] de [g] con su serpenteo.</summary>
    public Vector3 SwayOf(Grotto g, Vector3 p)
    {
        var q = p;
        for (int t = 0; t < 8; t++)
        {
            double[] v = _corner(D.Round(q.X / Step), D.Round(q.Y / Step), D.Round(q.Z / Step));
            q = (q + g.Swayed(p, q, v[5], v[6])) * 0.5;
        }
        return q;
    }

    /// <summary>
    /// El hueco [air] del ruido unido al de las grutas (§15), con los valores
    /// crudos [v] ya interpolados.
    /// </summary>
    public double WithGrottos(double air, double[] v, double x, double y, double z)
    {
        var here = GrottosAt(x, y, z);
        if (here.Length == 0) return air;
        double len = System.Math.Sqrt(x * x + y * y + z * z), ux = x / len, uy = y / len, uz = z / len;
        foreach (var g in here)
        {
            if (!g.Near(ux, uy, uz)) continue;
            var (a, slab) = g.Air(ux, uy, uz, len, v[5], v[6], v[7], RoughAmp * v[8]);
            if (a > air) LastTerm = a > 0 ? 3L : LastTerm;
            air = System.Math.Min(Grotto.Join(air, a), slab);
        }
        return System.Math.Min(air, MaxAir);
    }

    /// <summary>
    /// 1 donde puede haber cuevas, 0 donde no (la hondura y la costa). [t]:
    /// el techo de las cuevas ahí ([topAt]: más arriba en una entrada).
    /// </summary>
    public double _mask(double depth, double ground, double t = 14.0)
    {
        if (depth <= t || depth >= Bottom)
        {
            return 0.0;
        }
        double coast = _smooth(Sea + 2L, Sea + 6L, ground);
        if (coast <= 0L)
        {
            return 0.0;
        }
        return coast * _smooth(t, t + (TopFull - Top), depth) * (1L - _smooth(BottomFull, Bottom, depth));
    }

    public static double _smooth(double e0, double e1, double x)
    {
        // Sin `clamp`: devuelve un `num` y cada llamada dejaba basura
        // (`rendimiento.md` §10.21).
        double t = (x - e0) / (e1 - e0);
        if (t <= 0L)
        {
            t = 0.0;
        }
        else if (t > 1L)
        {
            t = 1.0;
        }
        return t * t * (3L - 2L * t);
    }

    /// <summary>
    /// Si a [depth] u bajo el suelo natural se está en la capa de las cuevas
    /// de ruido (desde 2 u antes de [top]): ahí el suelo de quien esté (el
    /// viajero o una criatura) se busca en la densidad con las cuevas, haya
    /// o no operaciones en el trozo.
    /// </summary>
    public static bool InLayer(double depth)
    {
        return depth > Top - 2L;
    }

    /// <summary>
    /// Si a [depth] u bajo el suelo (que está a [ground]) puede haber cueva
    /// (con el techo [t], `topAt`).
    /// </summary>
    public bool Possible(double depth, double ground, double t = 14.0)
    {
        return (V3 is not null) ? depth > CaveWorldV3.Top && depth < CaveWorldV3.Bottom : _mask(depth, ground) > 0L || (depth > t && depth < Bottom);
    }

    /// <summary>
    /// La entrada de la celda (ci, cj, ck), o null: su punto sobre la esfera
    /// del mar.
    /// </summary>
    public Vector3 EntranceSite(long ci, long cj, long ck)
    {
        // En v3 las bocas son otras (§5).
        if (V3 is not null)
        {
            return null;
        }
        long key = ((D.Shl((ci + 512), 20)) | (D.Shl((cj + 512), 10))) | (ck + 512);
        if (_sites.ContainsKey(key))
        {
            return _sites[key];
        }
        Vector3 site = default;
        long h = (((Seed * 0x27D4EB2D) ^ (ci * 0x165667B1)) ^ (cj * 0x61C88647)) ^ (ck * 0x1E3779B1);
        double next()
        {
            h = ((h ^ (D.Shr(h, 15))) * 0x2C1B3C6D) & 0x7FFFFFFF;
            h = ((h ^ (D.Shr(h, 12))) * 0x297A2D39) & 0x7FFFFFFF;
            return (double)(h & 0xFFFFF) / 0x100000;
        }
        var p = Vector3.Create((ci + 0.15 + 0.7 * next()) * EntranceCell, (cj + 0.15 + 0.7 * next()) * EntranceCell, (ck + 0.15 + 0.7 * next()) * EntranceCell);
        double len = p.Length;
        if (len > 1e-6)
        {
            var q = p * (Sea / len);
            // Que el punto sobre la esfera siga en la celda (si no, otra lo
            // tendría también).
            if ((D.Floor((q.X / EntranceCell)) == ci) && (D.Floor((q.Y / EntranceCell)) == cj) && (D.Floor((q.Z / EntranceCell)) == ck) && _entrance.GetNoise3(q.X, q.Y, q.Z) > EntranceCut)
            {
                site = q;
            }
        }
        if (_sites.Length > 4096)
        {
            _sites.Clear();
        }
        return _sites[key] = site;
    }

    /// <summary>
    /// Las entradas a menos de [range] u (en la esfera del mar) de la
    /// dirección de (x, y, z).
    /// </summary>
    public DartList<Vector3> EntrancesNear(double x, double y, double z, double? range = default)
    {
        // En v3, las bocas de la red de la región del punto (§5.2).
        var w = V3;
        if (w is not null)
        {
            return w.MouthsNear(x, y, z, range ?? MouthRadius);
        }
        range ??= EntranceRadius;
        DartList<Vector3> @out = new DartList<Vector3>();
        double len = System.Math.Sqrt(x * x + y * y + z * z);
        double k = Sea / len;
        double px = x * k;
        double py = y * k;
        double pz = z * k;
        double fx = px / EntranceCell;
        double fy = py / EntranceCell;
        double fz = pz / EntranceCell;
        long ci = D.Floor(fx);
        long cj = D.Floor(fy);
        long ck = D.Floor(fz);
        double m = range.Value / EntranceCell;
        double ax = fx - ci;
        double ay = fy - cj;
        double az = fz - ck;
        long i1 = (ax > 1L - m) ? 1L : 0L;
        long j1 = (ay > 1L - m) ? 1L : 0L;
        long k1 = (az > 1L - m) ? 1L : 0L;
        for (long di = (ax < m) ? -1L : 0L; di <= i1; di++)
        {
            for (long dj = (ay < m) ? -1L : 0L; dj <= j1; dj++)
            {
                for (long dk = (az < m) ? -1L : 0L; dk <= k1; dk++)
                {
                    var s = EntranceSite(ci + di, cj + dj, ck + dk);
                    if (s is null)
                    {
                        continue;
                    }
                    double dx = s.X - px;
                    double dy = s.Y - py;
                    double dz = s.Z - pz;
                    if (dx * dx + dy * dy + dz * dz < range.Value * range.Value)
                    {
                        @out.Add(s);
                    }
                }
            }
        }
        return @out;
    }

    /// <summary>
    /// El techo de las cuevas (u bajo el suelo) en la dirección de (x, y, z)
    /// con el suelo natural a [ground]: [top], o más arriba cerca de una
    /// entrada (si el suelo está a [entranceGround] o más sobre el mar).
    /// </summary>
    public double TopAt(double x, double y, double z, double ground)
    {
        var w = V3;
        if (w is not null)
        {
            // Junto a una boca (§5.2) el campo se lee hasta sobre el suelo.
            return w.MouthsNear(x, y, z, CaveWorldV3.MouthRadius).IsEmpty ? CaveWorldV3.Top : EntranceTop;
        }
        if (ground < Sea + EntranceGround * 0.5) return Top;
        double len = System.Math.Sqrt(x * x + y * y + z * z);
        foreach (var g in GrottosAt(x, y, z))
            if (g.Opens(x / len, y / len, z / len)) return EntranceTop;
        return Top;
    }

    public static long _key(long i, long j, long k)
    {
        return ((D.Shl((i + (D.Shl(1L, 16))), 34)) | (D.Shl((j + (D.Shl(1L, 16))), 17))) | (k + (D.Shl(1L, 16)));
    }

    public double[] _corner(long i, long j, long k)
    {
        long key = _key(i, j, k);
        double[] hit = _cache[key];
        if (hit is not null)
        {
            return hit;
        }
        if (_cache.Length > 50000)
        {
            _cache.Clear();
        }
        double[] @out = new double[Raw];
        Sample(i * Step, j * Step, k * Step, @out, 0L);
        return _cache[key] = @out;
    }

    /// <summary>
    /// El hueco en (x, y, z) con el suelo natural a [ground] (un radio).
    /// Los valores de la rejilla se mezclan con un B-spline cuadrático (27
    /// vértices): sin los quiebres de la mezcla lineal en cada plano de la
    /// rejilla, que en un túnel se leían como anillos (`cuevas_v2.md` §3).
    /// </summary>
    public double Air(double x, double y, double z, double ground)
    {
        var w = V3;
        if (w is not null)
        {
            return -w.Distance(x, y, z);
        }
        double len = System.Math.Sqrt(x * x + y * y + z * z);
        double depth = ground - len;
        double tp = (depth < TopFull) ? TopAt(x, y, z, ground) : Top;
        if (!Possible(depth, ground, tp))
        {
            return (-MaxAir) * 2L;
        }
        double[] ws = _w;
        long i = Spline(x / Step, ws, 0L);
        long j = Spline(y / Step, ws, 3L);
        long k = Spline(z / Step, ws, 6L);
        double[] t = _tmp;
        t.FillRange(0L, Raw, 0.0);
        for (long c = 0; c < 27; c++)
        {
            long di = D.Mod(c, 3);
            long dj = D.Mod((D.DivInt(c, 3)), 3);
            long dk = D.DivInt(c, 9);
            double w2 = ws[di] * ws[3 + dj] * ws[6 + dk];
            if (w2 == 0)
            {
                continue;
            }
            double[] v = _corner(i + di - 1, j + dj - 1, k + dk - 1);
            for (long r = 0; r < Raw; r++)
            {
                t[r] += v[r] * w2;
            }
        }
        double a = WithGrottos(AirFrom(t, 0L, depth, ground), t, x, y, z);
        if (RockShape.On && a > 0L && a < RockShape.Cavern)
        {
            // Lo mismo que [CaveLattice.air], bit a bit.
            Slope(ws, (x / Step) - i, (y / Step) - j, (z / Step) - k, x / len, y / len, z / len);
            for (long c = 0; c < 27; c++)
            {
                double[] v = _corner(i + (D.Mod(c, 3)) - 1, j + (D.Mod((D.DivInt(c, 3)), 3)) - 1, k + (D.DivInt(c, 9)) - 1);
                double w2 = _up[c];
                for (long r = 0; r < Raw; r++)
                {
                    t[r] += v[r] * w2;
                }
            }
            a = Rocky(a, WithGrottos(AirFrom(t, 0L, depth, ground), t, x * (1 + Step / len), y * (1 + Step / len), z * (1 + Step / len)), x, y, z);
        }
        return Dammed(a, x, y, z, len);
    }

    public double[] Up
    {
        get => _up;
    }

    public void Slope(double[] ws, double fx, double fy, double fz, double ux, double uy, double uz)
    {
        void axis(double f, long o)
        {
            double t = f + 0.5;
            _dw[o] = t - 1L;
            _dw[o + 1] = 1L - 2L * t;
            _dw[o + 2] = t;
        }
        axis(fx, 0L);
        axis(fy, 3L);
        axis(fz, 6L);
        for (long c = 0; c < 27; c++)
        {
            long a = D.Mod(c, 3);
            long b = 3 + (D.Mod((D.DivInt(c, 3)), 3));
            long e = 6 + (D.DivInt(c, 9));
            _up[c] = ux * _dw[a] * ws[b] * ws[e] + uy * ws[a] * _dw[b] * ws[e] + uz * ws[a] * ws[b] * _dw[e];
        }
    }

    /// <summary>
    /// [air] con la roca quebrada ([RockShape]); [above], el hueco 0,6 u más
    /// arriba.
    /// </summary>
    public static double Rocky(double air, double above, double x, double y, double z)
    {
        return air - RockShape.Cavern * RockShape.Wall(air, above) * RockShape.At(x, y, z);
    }

    /// <summary>
    /// El hueco aproximado en (x, y, z), con el vértice de la rejilla más
    /// cercano (sin el suavizado de 27 ni el caché): para la rejilla de luz
    /// de 2 u (`cuevas_v2.md` §13.1), donde [air] recalculaba 27 vértices
    /// por celda y vaciaba el caché del mallado. Determinista por punto.
    /// </summary>
    public double AirCoarse(double x, double y, double z, double ground)
    {
        var w = V3;
        if (w is not null)
        {
            return -w.Distance(x, y, z);
        }
        double len = System.Math.Sqrt(x * x + y * y + z * z);
        double depth = ground - len;
        double tp = (depth < TopFull) ? TopAt(x, y, z, ground) : Top;
        if (!Possible(depth, ground, tp))
        {
            return (-MaxAir) * 2L;
        }
        double[] t = _coarse;
        Sample(D.Round((x / Step)) * Step, D.Round((y / Step)) * Step, D.Round((z / Step)) * Step, t, 0L);
        return Dammed(WithGrottos(AirFrom(t, 0L, depth, ground), t, x, y, z), x, y, z, len);
    }

    /// <summary>El nivel y el lecho del lago en la dirección de (x, y, z); el último se recuerda.</summary>
    public void _lake(double x, double y, double z, double len)
    {
        double dx = x / len, dy = y / len, dz = z / len;
        // Con tolerancia: x / |p| cambia en el último bit de capa a capa.
        if (System.Math.Abs(dx - _qx) < 1e-9 && System.Math.Abs(dy - _qy) < 1e-9 && System.Math.Abs(dz - _qz) < 1e-9) return;
        (_qx, _qy, _qz) = (dx, dy, dz);
        _qLevel = _qBed = DartDouble.NegativeInfinity;
        foreach (var g in GrottosAt(x, y, z))
        {
            var (level, bed) = g.Lake(dx, dy, dz);
            if (bed > _qBed) (_qLevel, _qBed) = (level, bed);
        }
    }

    /// <summary>
    /// El nivel del agua en la dirección de (x, y, z) (un radio; −∞ sin
    /// agua). Hay agua donde hay hueco bajo ese nivel y a más de
    /// [aquiferDry] u bajo el suelo.
    /// </summary>
    public double WaterLevel(double x, double y, double z)
    {
        double len = System.Math.Sqrt(x * x + y * y + z * z);
        _lake(x, y, z, len);
        return _qLevel;
    }

    /// <summary>El lecho del lago de la última dirección pedida a [WaterLevel].</summary>
    public double LastBed => _qBed;

    /// <summary>
    /// [air] con el lecho del lago ([lakeDepth]) y el dique del acuífero:
    /// roca bajo su tope (con 0,5 u de
    /// margen) cerca del borde entre dos celdas de nivel distinto.
    /// </summary>
    public double Dammed(double air, double x, double y, double z, double len)
    {
        if (air <= 0L)
        {
            return air;
        }
        _lake(x, y, z, len);
        // El lecho, como distancia con signo (negativa adentro).
        return _qBed < 0L ? air : System.Math.Min(air, System.Math.Max(len - _qBed, _qBed - LakeBed - len));
    }

    /// <summary>
    /// El vértice del medio y los 3 pesos del B-spline cuadrático en [f] (en
    /// pasos de la rejilla): vértices medio − 1, medio y medio + 1.
    /// Los pesos quedan en [w] desde [o]: una lista nueva por eje y por punto
    /// era basura que frenaba a todos los hilos (`rendimiento.md` §10.13).
    /// </summary>
    public static long Spline(double f, double[] w, long o)
    {
        long i = D.Round(f);
        double t = f - i + 0.5;
        double u = 1L - t;
        w[o] = 0.5 * u * u;
        w[o + 1] = 0.5 + t * u;
        w[o + 2] = 0.5 * t * t;
        return i;
    }

    /// <summary>
    /// Si la cueva abrió la superficie en la columna de (x, y, z): hay aire
    /// entre el suelo natural ([ground], un radio) y 1 u por debajo (una
    /// boca de v3, §5.2, o una entrada de ruido de v2, §13.7). Para no
    /// dejar pasto, flores, matas, rocas ni árboles flotando sobre el hoyo.
    ///
    /// Pura y determinista por semilla: no mira lo picado (eso lo lleva la
    /// física aparte). Lejos de toda boca (casi siempre) sale enseguida;
    /// junto a una, tres muestras del campo. En v3, la primera consulta de
    /// una región arma su red (20–60 ms, una vez por isolate).
    /// </summary>
    public bool OpenAt(double x, double y, double z, double ground)
    {
        if (EntrancesNear(x, y, z).IsEmpty)
        {
            return false;
        }
        double len = System.Math.Sqrt(x * x + y * y + z * z);
        foreach (double s in OpenDepths)
        {
            double k = (ground - s) / len;
            if (Density(x * k, y * k, z * k, ground) < 0L)
            {
                return true;
            }
        }
        return false;
    }

    /// <summary>
    /// La densidad del suelo con cuevas en (x, y, z) (&gt; 0 sólido), antes de
    /// las operaciones del jugador.
    /// </summary>
    public double Density(double x, double y, double z, double ground)
    {
        double len = System.Math.Sqrt(x * x + y * y + z * z);
        double f = ground - len;
        var w = V3;
        if (w is not null)
        {
            if (f > CaveWorldV3.Bottom || f < EntranceTop)
            {
                return f;
            }
            if (f < CaveWorldV3.Top && f <= TopAt(x, y, z, ground))
            {
                return f;
            }
            return System.Math.Min(f, w.Distance(x, y, z));
        }
        if (f < EntranceTop || (f < Top && f <= TopAt(x, y, z, ground)))
        {
            return f;
        }
        return System.Math.Min(f, -Air(x, y, z, ground));
    }
}

/// <summary>
/// La rejilla de [CaveField] precalculada en una caja (para mallar en el
/// isolate): los vértices de (i0, j0, k0) a (i0 + ni, …), [CaveField.raw]
/// valores cada uno.
/// </summary>
public partial class CaveLattice
{
    public readonly CaveField Field;
    public readonly long I0;
    public readonly long J0;
    public readonly long K0;
    public readonly long Ni;
    public readonly long Nj;
    public readonly long Nk;
    public double[] Values;
    public readonly double[] _t = new double[CaveField.Raw];
    public readonly double[] _w = new double[9L];

    public CaveLattice(CaveField @field, double minX, double minY, double minZ, double maxX, double maxY, double maxZ, System.Func<long, double[]> room = null)
    {
        this.Field = @field;
        this.I0 = D.Round((minX / CaveField.Step)) - 1;
        this.J0 = D.Round((minY / CaveField.Step)) - 1;
        this.K0 = D.Round((minZ / CaveField.Step)) - 1;
        this.Ni = D.Round((maxX / CaveField.Step)) - D.Round((minX / CaveField.Step)) + 3;
        this.Nj = D.Round((maxY / CaveField.Step)) - D.Round((minY / CaveField.Step)) + 3;
        this.Nk = D.Round((maxZ / CaveField.Step)) - D.Round((minZ / CaveField.Step)) + 3;
        // En v3 no hay rejilla de ruido que precalcular: [air] lee el campo.
        if (Field.V3 is not null)
        {
            Values = new double[0L];
            return;
        }
        // [room]: la memoria ya reservada por quien arma muchas seguidas.
        long size = Ni * Nj * Nk * CaveField.Raw;
        Values = (room is null) ? new double[size] : room(size);
        for (long k = 0; k < Nk; k++)
        {
            for (long j = 0; j < Nj; j++)
            {
                for (long i = 0; i < Ni; i++)
                {
                    Field.Sample((I0 + i) * CaveField.Step, (J0 + j) * CaveField.Step, (K0 + k) * CaveField.Step, Values, _at(i, j, k));
                }
            }
        }
    }

    public long _at(long i, long j, long k)
    {
        return ((k * Nj + j) * Ni + i) * CaveField.Raw;
    }

    public static long _in(long i, long most)
    {
        return (i < 0) ? 0L : ((i > most) ? most : i);
    }

    readonly double[] _w27 = new double[27];

    /// <summary>
    /// Suma a [t] los 27 vértices desde (a, b, c) con sus pesos [w], de a cuatro
    /// valores por instrucción. Mismo orden y sin fundir producto y suma: da lo
    /// mismo, bit a bit, que de a uno (`cuevas_v2.md` §15.10).
    /// </summary>
    void _blend(double[] t, long a, long b, long c, double[] w)
    {
        ref double v = ref System.Runtime.InteropServices.MemoryMarshal.GetArrayDataReference(Values);
        ref double to = ref System.Runtime.InteropServices.MemoryMarshal.GetArrayDataReference(t);
        // Una caja fuera de la rejilla no puede pasar: [_in] la recorta.
        System.ArgumentOutOfRangeException.ThrowIfGreaterThan(_at(a + 2, b + 2, c + 2) + CaveField.Raw, Values.Length);
        System.ArgumentOutOfRangeException.ThrowIfNegative(_at(a, b, c));
        var s0 = Vector256.LoadUnsafe(ref to);
        var s1 = Vector256.LoadUnsafe(ref to, 4);
        var s2 = Vector256.LoadUnsafe(ref to, 8);
        int n = 0;
        for (long k = c; k < c + 3; k++)
            for (long j = b; j < b + 3; j++)
            {
                nuint o = (nuint)_at(a, j, k);
                for (int i = 0; i < 3; i++, o += (nuint)CaveField.Raw)
                {
                    var q = Vector256.Create(w[n++]);
                    s0 += Vector256.LoadUnsafe(ref v, o) * q;
                    s1 += Vector256.LoadUnsafe(ref v, o + 4) * q;
                    s2 += Vector256.LoadUnsafe(ref v, o + 8) * q;
                }
            }
        s0.StoreUnsafe(ref to);
        s1.StoreUnsafe(ref to, 4);
        s2.StoreUnsafe(ref to, 8);
    }

    /// <summary>El hueco en (x, y, z) (dentro de la caja) con el suelo a [ground].</summary>
    public double Air(double x, double y, double z, double ground)
    {
        var w = Field.V3;
        if (w is not null)
        {
            return -w.Distance(x, y, z);
        }
        double len = System.Math.Sqrt(x * x + y * y + z * z);
        double depth = ground - len;
        double tp = (depth < CaveField.TopFull) ? Field.TopAt(x, y, z, ground) : CaveField.Top;
        if (!Field.Possible(depth, ground, tp))
        {
            return (-CaveField.MaxAir) * 2L;
        }
        double[] ws = _w;
        long i = CaveField.Spline(x / CaveField.Step, ws, 0L);
        long j = CaveField.Spline(y / CaveField.Step, ws, 3L);
        long k = CaveField.Spline(z / CaveField.Step, ws, 6L);
        long a = _in(i - 1 - I0, Ni - 3);
        long b = _in(j - 1 - J0, Nj - 3);
        long c0 = _in(k - 1 - K0, Nk - 3);
        // Los 27 pesos, en el mismo orden de siempre.
        double[] w27 = _w27;
        for (int dk = 0, c = 0; dk < 3; dk++)
            for (int dj = 0; dj < 3; dj++)
                for (int di = 0; di < 3; di++) w27[c++] = ws[di] * ws[3 + dj] * ws[6 + dk];
        double[] t = _t;
        System.Array.Clear(t);
        _blend(t, a, b, c0, w27);
        double air = Field.WithGrottos(Field.AirFrom(t, 0L, depth, ground), t, x, y, z);
        if (RockShape.On && air > 0L && air < RockShape.Cavern)
        {
            Field.Slope(ws, (x / CaveField.Step) - i, (y / CaveField.Step) - j, (z / CaveField.Step) - k, x / len, y / len, z / len);
            _blend(t, a, b, c0, Field.Up);
            air = CaveField.Rocky(air, Field.WithGrottos(Field.AirFrom(t, 0L, depth, ground), t, x * (1 + CaveField.Step / len), y * (1 + CaveField.Step / len), z * (1 + CaveField.Step / len)), x, y, z);
        }
        return Field.Dammed(air, x, y, z, len);
    }
}
public static partial class CaveFieldLib
{
    /// <summary>
    /// Lo que mide una vuelta de uv del agua de las cuevas (u): la de un lago
    /// de 30 u de radio (`lake.fmat` lleva los rizos por el disco entero).
    /// </summary>
    public const double CaveWaterSpan = 60.0;
}
