// Traducido de features/digging/domain/vadose_canyon.dart.
#nullable disable
namespace Worldloom.Features.Digging.Domain;


/// <summary>
/// Un cañón vadoso (`cuevas_v3.md` §4, etapa 3): cuando el nivel del agua
/// bajó, el arroyo siguió cortando hacia abajo el piso de la galería
/// freática. Queda una ranura angosta y alta que serpentea, y con el tubo
/// arriba forma la **cerradura** ([KeyholeCave]).
///
/// - **Eje:** el de la galería más un serpenteo de onda
///   [minMeanderWave]–[maxMeanderWave] u y amplitud
///   [minMeanderAmp]–[maxMeanderAmp] u, que crece con la profundidad (arriba
///   el cañón nace en el medio del tubo) y **migra** con ella: cada nivel
///   está corrido respecto del de arriba, como las curvas encajadas reales.
/// - **Sección:** paredes casi verticales a ±W (semiancho
///   [minHalfWidth]–[maxHalfWidth] u), con las mismas láminas en escalón
///   que la galería, y un piso plano de cantos a [minDepth]–[maxDepth] u
///   bajo el piso de sedimento del tubo.
///
/// [distance] es un SDF (negativo en el aire). La distancia de costado al
/// serpenteo es exacta (Newton sobre la curva de cada nivel): con esta
/// curvatura la de primer orden no alcanza.
/// </summary>
public partial class VadoseCanyon
{
    // Constantes del spec (§4).
    public const double MinHalfWidth = 0.4;
    // Constantes del spec (§4).
    public const double MaxHalfWidth = 1.0;
    public const double MinDepth = 3.0;
    public const double MaxDepth = 6.0;
    public const double MinMeanderWave = 6.0;
    public const double MaxMeanderWave = 14.0;
    public const double MinMeanderAmp = 1.0;
    public const double MaxMeanderAmp = 2.2;
    /// <summary>
    /// Cuánto migra el serpenteo a lo largo por unidad de profundidad
    /// ([migration]) y cuánto crece su amplitud ([growthSlope]). La pared se
    /// corre en vertical con pendiente ≤ A·k·migration (≤ 0,18) más
    /// [growthSlope] mientras crece; las láminas (× [recessShare]) y la
    /// irregularidad suman el resto, y todo queda ≤ 0,45 para |∇| ≤ 1,1.
    /// </summary>
    public const double Migration = 0.06;
    /// <summary>
    /// Cuánto migra el serpenteo a lo largo por unidad de profundidad
    /// ([migration]) y cuánto crece su amplitud ([growthSlope]). La pared se
    /// corre en vertical con pendiente ≤ A·k·migration (≤ 0,18) más
    /// [growthSlope] mientras crece; las láminas (× [recessShare]) y la
    /// irregularidad suman el resto, y todo queda ≤ 0,45 para |∇| ≤ 1,1.
    /// </summary>
    public const double GrowthSlope = 0.2;
    /// <summary>
    /// Cuánto migra el serpenteo a lo largo por unidad de profundidad
    /// ([migration]) y cuánto crece su amplitud ([growthSlope]). La pared se
    /// corre en vertical con pendiente ≤ A·k·migration (≤ 0,18) más
    /// [growthSlope] mientras crece; las láminas (× [recessShare]) y la
    /// irregularidad suman el resto, y todo queda ≤ 0,45 para |∇| ≤ 1,1.
    /// </summary>
    public const double RecessShare = 0.6;
    /// <summary>Hasta dónde sube el cañón sobre el piso del tubo (u).</summary>
    public const double TopAbove = 0.5;
    /// <summary>El radio de las esquinas del fondo (u).</summary>
    public const double FloorRadius = 0.3;
    /// <summary>Un poco más corto que la galería en cada punta.</summary>
    public const double EndInset = 4.0;
    /// <summary>
    /// Las puntas del cañón suben en rampa hasta el piso del tubo: largo
    /// de la rampa por u de hondura (1,8: ~29°, se sube caminando; §7). Sin
    /// ella, quien cae al cañón queda frente a una pared de 3–6 u.
    /// </summary>
    public const double RampRun = 1.8;
    public readonly PhreaticGallery Gallery;
    public DartList<(double Amp, double K, double Phase)> _waves;
    public double Amplitude;
    public double Depth;
    public double HalfWidth;
    public double Growth;
    public double StartShare;
    public FastNoiseLite _width;
    public FastNoiseLite _width2;
    public FastNoiseLite _wall;

    public VadoseCanyon(PhreaticGallery gallery, long id = 0)
    {
        this.Gallery = gallery;
        var g = Gallery.Geology;
        long h = (g.Seed * 7349 + id * 31 + 0xCA10) & 0x7FFFFFFF;
        double next()
        {
            h = (h * 1103515245 + 12345) & 0x7FFFFFFF;
            return (double)h / 0x7FFFFFFF;
        }
        double between(double a, double b)
        {
            return a + next() * (b - a);
        }
        // Dos senos: el principal y uno más corto y chico.
        double k1 = (2L * System.Math.PI) / between(MinMeanderWave, MaxMeanderWave);
        double k2 = k1 * between(1.6, 2.4);
        double a1 = between(MinMeanderAmp, MaxMeanderAmp);
        _waves = DartList<(double Amp, double K, double Phase)>.Of(new (double Amp, double K, double Phase)[]
        {
            (Amp: a1, K: k1, Phase: next() * 2L * System.Math.PI),
            (Amp: a1 * between(0.15, 0.3), K: k2, Phase: next() * 2L * System.Math.PI),
        });
        Amplitude = _waves.Fold(0.0, (double s, (double Amp, double K, double Phase) w) => s + w.Amp);
        Depth = between(MinDepth, MaxDepth);
        HalfWidth = between(MinHalfWidth, MaxHalfWidth);
        // Arriba el cañón ya puede serpentear dentro del ancho del tubo
        // ([startShare] de la amplitud); el resto crece en los primeros
        // [growth] u bajo el tubo, con pendiente [growthSlope].
        double room = 0.5 * Gallery.BaseWidth - HalfWidth - 0.4;
        StartShare = D.Clamp((double)(room / Amplitude), 0.0, 1.0);
        Growth = System.Math.Max(0.01, (Amplitude * (1L - StartShare)) / GrowthSlope);
        var o1_ = new FastNoiseLite(seed: g.Seed * 523 + id * 11 + 1);
        o1_.NoiseType = NoiseType.OpenSimplex2;
        o1_.Frequency = (double)1L / 12L;
        _width = o1_;
        var o2_ = new FastNoiseLite(seed: g.Seed * 523 + id * 11 + 3);
        o2_.NoiseType = NoiseType.OpenSimplex2;
        o2_.Frequency = (double)1L / 4L;
        _width2 = o2_;
        var o3_ = new FastNoiseLite(seed: g.Seed * 523 + id * 11 + 2);
        o3_.NoiseType = NoiseType.OpenSimplex2;
        o3_.Frequency = (double)1L / 6L;
        _wall = o3_;
    }

    /// <summary>
    /// El corrimiento de costado del cañón a [a] u del medio y [z] u bajo el
    /// piso del tubo, y sus derivadas en a.
    /// </summary>
    public (double, double, double) _meander(double a, double z)
    {
        double g = StartShare + (1L - StartShare) * D.Clamp((double)(z / Growth), 0.0, 1.0);
        double shift = Migration * z;
        double f = 0.0;
        double f1 = 0.0;
        double f2 = 0.0;
        foreach ((double Amp, double K, double Phase) w in _waves)
        {
            double x = w.K * (a + shift) + w.Phase;
            double sn = System.Math.Sin(x);
            double cs = System.Math.Cos(x);
            f += w.Amp * sn;
            f1 += w.Amp * w.K * cs;
            f2 -= w.Amp * w.K * w.K * sn;
        }
        var (b0, b1, b2) = Gallery.Meander.Eval(a);
        return (b0 + g * f, b1 + g * f1, b2 + g * f2);
    }

    /// <summary>
    /// El semiancho a [a] u del medio.
    /// Dos escalas: ±25 % en ~12 u y ±10 % en ~4 u.
    /// </summary>
    public double WidthAt(double a)
    {
        return HalfWidth * (1L + 0.25 * _width.GetNoise2(a, 0.0) + 0.1 * _width2.GetNoise2(a, 0.0));
    }

    /// <summary>El piso del cañón, desde el techo del tubo (negativo).</summary>
    public double FloorAt(double a)
    {
        return Gallery.FloorAt(a) - Depth;
    }

    /// <summary>
    /// La distancia de costado exacta en el nivel [z] al serpenteo (con
    /// signo), y dónde cae a lo largo.
    /// </summary>
    public (double Along, double Lateral) _nearest(double a, double b, double z, double? start = default)
    {
        return Meander.Nearest(a, b, (double x) => _meander(x, z), start);
    }

    public double Distance(double px, double py, double pz)
    {
        return Evaluate(px, py, pz).Distance;
    }

    /// <summary>
    /// La distancia y la superficie (pared o piso de cantos), y [slab]: la
    /// distancia de costado a la pared (positiva en la roca), para el labio.
    /// </summary>
    public (double Distance, double Slab, GallerySurface Surface) Evaluate(double px, double py, double pz, (double A, double B, (double Along, double Lateral) Nearest, double T)? at = default)
    {
        (double A, double B, (double Along, double Lateral) Nearest, double T) l = at ?? Gallery.Coords(px, py, pz);
        double x0 = l.Nearest.Along;
        double top = Gallery.FloorAt(x0);
        double bottom = FloorAt(x0);
        // El nivel: cuánto bajo el piso del tubo, recortado al cañón.
        double tc = D.Clamp((double)l.T, bottom, top + TopAbove);
        double z = D.Clamp((double)(top - tc), 0.0, Depth);
        // Newton desde el punto del tubo: el serpenteo del cañón se aparta
        // poco del de la galería.
        (double Along, double Lateral) n = _nearest(l.A, l.B, z, x0);
        double half = (Gallery.Length / 2L) - EndInset;
        double s = System.Math.Abs(n.Lateral);
        double side = (n.Lateral < 0L) ? -1.0 : 1.0;
        // Las láminas en escalón, como en la galería (corridas a lo largo),
        // apagadas donde el serpenteo todavía crece.
        double fade = D.Clamp((double)(z / Growth), 0.0, 1.0);
        double hw = WidthAt(n.Along);
        double w = hw + fade * RecessShare * Gallery.RecessAt(tc + Gallery.Ceiling, n.Along) + 0.08 * hw * _wall.GetNoise2(n.Along, (side * tc) / 12L);
        // Sección: rectángulo con las esquinas del fondo redondas; arriba
        // termina [topAbove] sobre el piso del tubo (ahí ya es aire).
        double sec = CaveShapingLib.RoundRect(s, l.T, w, bottom, top + TopAbove, 0.05, System.Math.Min(FloorRadius, 0.8 * hw));
        // La rampa de la punta: un plano de piso que sube del fondo al piso
        // del tubo (distancia al plano, |∇| = 1).
        double e = half - System.Math.Abs(n.Along);
        double run = Depth * RampRun;
        double body = sec;
        double floor = bottom;
        if (e < run)
        {
            floor = top - Depth * D.Clamp((double)(e / run), 0.0, 1.0);
            const double k = 0.5555555555555556;
            body = System.Math.Max(sec, (floor - l.T) / System.Math.Sqrt(1L + k * k));
        }
        double d = CaveShapingLib.CapEnds(body, System.Math.Abs(n.Along) - half);
        GallerySurface kind = (l.T < floor + 0.3 && s < w) ? GallerySurface.Sediment : GallerySurface.Wall;
        return (Distance: d, Slab: s - w, Surface: kind);
    }
}

/// <summary>
/// La cerradura (`cuevas_v3.md` §4, etapa 3): el tubo freático arriba y el
/// cañón vadoso abajo, unidos (min de los dos SDF). Los bloques caídos que
/// quedarían sobre el cañón se sacan (caen al fondo del cañón en la
/// etapa 4).
/// </summary>
public partial class KeyholeCave
{
    /// <summary>El radio del labio donde el cañón corta el piso del tubo (u).</summary>
    public const double LipRadius = 0.4;
    public readonly PhreaticGallery Gallery;
    public readonly VadoseCanyon Canyon;
    /// <summary>La roca quebrada de las paredes del tubo y del cañón (§4.3).</summary>
    public FacetRock Facets;
    public DartList<(double Along, DartList<(double, double, double)> Axes, (double, double, double) C, (double, double, double) Cut, (double, double, double) Half)> _blocks;

    public KeyholeCave(PhreaticGallery gallery, VadoseCanyon canyon)
    {
        this.Gallery = gallery;
        this.Canyon = canyon;
        _blocks = D.Build(new DartList<(double Along, DartList<(double, double, double)> Axes, (double, double, double) C, (double, double, double) Cut, (double, double, double) Half)>(), l4_ =>
        {
            foreach ((double Along, DartList<(double, double, double)> Axes, (double, double, double) C, (double, double, double) Cut, (double, double, double) Half) b in Gallery.Blocks)
            {
                if (Canyon.Distance(b.C.Item1, b.C.Item2, b.C.Item3) > b.Half.Item1 + b.Half.Item2 + b.Half.Item3)
                {
                    l4_.Add(b);
                }
            }
        });
        var g = Gallery.Geology;
        Facets = new FacetRock(seed: g.Seed * 977 + 31, @base: (double x, double y, double z) => EvaluateBase(x, y, z).Distance, kindOf: (double x, double y, double z) =>
        {
            (double A, double B, (double Along, double Lateral) Nearest, double T) at = Gallery.Coords(x, y, z);
            (double Distance, GallerySurface Surface) t = Gallery.EvaluateBase(x, y, z, only: _blocks, at: at);
            (double Distance, double Slab, GallerySurface Surface) c = Canyon.Evaluate(x, y, z, at: at);
            (double Distance, GallerySurface Surface) k = EvaluateBase(x, y, z);
            if (k.Surface != GallerySurface.Wall)
            {
                return PhreaticGallery.FacetKindOf(k.Surface);
            }
            // La pared del cañón, el labio y lo que queda a menos de un
            // semilado de losa grande de la ranura: facetas de cañón (solo la
            // escala grande, sobresalen ≤ 0,12 u), para no cerrarla.
            if (c.Distance < t.Distance || c.Distance < 1.8)
            {
                return FacetKind.Canyon;
            }
            return FacetKind.Wall;
        }, bias: D.Build(new DartList<(double, double, double)>(), l5_ =>
        {
            l5_.Add(Gallery.Normal);
            foreach (((double, double, double) E1, (double, double, double) E2, (double, double, double) Pole, double Presence, double Spacing) f in g.Families)
            {
                l5_.Add(f.Pole);
            }
        }), nearJoint: (double x, double y, double z) => g.FractureAt(x, y, z).Distance < PhreaticGallery.BlockFracture);
    }

    public DartList<(double Along, DartList<(double, double, double)> Axes, (double, double, double) C, (double, double, double) Cut, (double, double, double) Half)> Blocks
    {
        get => _blocks;
    }

    public double Distance(double px, double py, double pz)
    {
        return Evaluate(px, py, pz).Distance;
    }

    public GallerySurface SurfaceAt(double px, double py, double pz)
    {
        return Evaluate(px, py, pz).Surface;
    }

    public (double Distance, GallerySurface Surface) Evaluate(double px, double py, double pz)
    {
        (double Distance, GallerySurface Surface) b = EvaluateBase(px, py, pz);
        if (b.Surface == GallerySurface.Block)
        {
            return b;
        }
        (double Distance, bool Facet) f = Facets.Apply(px, py, pz, b.Distance);
        return f.Facet ? (Distance: f.Distance, Surface: GallerySurface.Wall) : b;
    }

    /// <summary>La cerradura sin facetas.</summary>
    public (double Distance, GallerySurface Surface) EvaluateBase(double px, double py, double pz)
    {
        (double A, double B, (double Along, double Lateral) Nearest, double T) at = Gallery.Coords(px, py, pz);
        (double Distance, GallerySurface Surface) t = Gallery.EvaluateBase(px, py, pz, only: _blocks, at: at);
        // Un bloque del tubo es roca: si el punto está en un bloque, manda.
        if ((t.Surface == GallerySurface.Block) && t.Distance > 0L)
        {
            return t;
        }
        // Arriba del cañón (que termina [VadoseCanyon.topAbove] sobre el piso
        // del tubo) su distancia es al menos lo que el punto pasa de ese tope:
        // si eso ya no le gana al tubo, no se evalúa (ni el labio, que queda
        // bajo el piso).
        double over = at.T - (Gallery.FloorAt(at.Nearest.Along) + VadoseCanyon.TopAbove);
        if (over >= t.Distance && over > 0.1)
        {
            return t;
        }
        (double Distance, double Slab, GallerySurface Surface) c = Canyon.Evaluate(px, py, pz, at: at);
        double d = System.Math.Min(t.Distance, c.Distance);
        GallerySurface kind = (c.Distance < t.Distance) ? c.Surface : t.Surface;
        // El labio redondeado, exacto: la roca del labio es un cuarto de plano
        // (bajo el piso del tubo y fuera de la ranura); se le redondea la
        // arista con radio [lipRadius] y el pedacito que se saca (dentro del
        // cuadrado r × r) se une al aire. Una unión suave (smin) bajaba |∇| al
        // 95 %.
        double xs = c.Slab;
        // fuera de la ranura (+ en la roca)
        double yf = Gallery.FloorAt(at.Nearest.Along) - at.T;
        // bajo el piso
        if (xs > (-0.1) && yf > (-0.1) && xs < LipRadius + 0.5 && yf < LipRadius + 0.5)
        {
            double qx = LipRadius - xs;
            double qy = LipRadius - yf;
            double ox = System.Math.Max(qx, 0.0);
            double oy = System.Math.Max(qy, 0.0);
            // SDF de la roca redondeada (negativo adentro de la roca).
            double rock = System.Math.Sqrt(ox * ox + oy * oy) + System.Math.Min(System.Math.Max(qx, qy), 0.0) - LipRadius;
            // El aire del filete: dentro del cuadrado y fuera de la roca nueva.
            double square = System.Math.Max(System.Math.Max(-xs, xs - LipRadius), System.Math.Max(-yf, yf - LipRadius));
            // Con tapas donde termina el cañón: sin esto, el filete seguía más
            // allá de su punta (y de la del tubo) y dejaba burbujas de aire en
            // la roca, con saltos de 3 u en el SDF.
            double ends = System.Math.Abs(at.Nearest.Along) - ((Gallery.Length / 2L) - VadoseCanyon.EndInset);
            double fillet = System.Math.Max(System.Math.Max(square, -rock), ends);
            if (fillet < d)
            {
                d = fillet;
                kind = GallerySurface.Wall;
            }
        }
        return (Distance: d, Surface: kind);
    }
}
