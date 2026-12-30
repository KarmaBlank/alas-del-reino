// Traducido de features/digging/domain/phreatic_gallery.dart.
#nullable disable
namespace Worldloom.Features.Digging.Domain;


/// <summary>
/// Una galería freática (`cuevas_v3.md` §4.1, etapa 2): el agua disolvió
/// el estrato blando justo debajo de uno duro, así que el **techo es el
/// plano del estrato** (plano, inclinado con el pliegue).
///
/// - **Eje:** sigue el rumbo de la familia principal de fracturas, con un
///   serpenteo suave, en el plano del estrato.
/// - **Sección:** paredes verticales en escalón por láminas (erosión
///   diferencial, [recessAt]), techo plano y piso de sedimento plano.
///   Ancho [minWidth]–[maxWidth] u, alto [minRatio]–[maxRatio] del ancho.
/// - **Bloques caídos** del techo donde lo cruza una fractura ([blocks]).
///
/// [distance] es un SDF: negativo en el aire, |∇| entre 0,9 y 1,1 cerca de
/// la pared (las piezas son SDF exactos o casi y se combinan con `max`).
/// </summary>
public partial class PhreaticGallery
{
    // Constantes del spec (§4).
    public const double MinWidth = 3.0;
    // Constantes del spec (§4).
    public const double MaxWidth = 6.0;
    public const double MinRatio = 0.4;
    public const double MaxRatio = 0.7;
    public const double Step = 1.5;
    /// <summary>
    /// Erosión diferencial: las paredes se arman en láminas de
    /// [bedSpacing] ± [bedJitter] u (dentro de cada estrato). Las láminas
    /// blandas se retraen [softRecessMin]–[softRecessMax] u y las duras hasta
    /// [hardRecessMax], así que las duras quedan de repisa. Entre lámina y
    /// lámina el retroceso cambia con pendiente [recessSlope]: sumada a la de
    /// la irregularidad (~0,1 en vertical) queda ≤ 0,45, así |∇| ≤ 1,1 en
    /// cuadratura. Solo en la parte vertical de la
    /// pared: en el piso y el techo el cambio iría a lo largo de la normal.
    /// </summary>
    public const double BedSpacing = 1.4;
    /// <summary>
    /// Erosión diferencial: las paredes se arman en láminas de
    /// [bedSpacing] ± [bedJitter] u (dentro de cada estrato). Las láminas
    /// blandas se retraen [softRecessMin]–[softRecessMax] u y las duras hasta
    /// [hardRecessMax], así que las duras quedan de repisa. Entre lámina y
    /// lámina el retroceso cambia con pendiente [recessSlope]: sumada a la de
    /// la irregularidad (~0,1 en vertical) queda ≤ 0,45, así |∇| ≤ 1,1 en
    /// cuadratura. Solo en la parte vertical de la
    /// pared: en el piso y el techo el cambio iría a lo largo de la normal.
    /// </summary>
    public const double BedJitter = 0.1;
    public const double SoftRecessMin = 0.3;
    public const double SoftRecessMax = 0.45;
    public const double HardRecessMax = 0.06;
    public const double RecessSlope = 0.36;
    public const double FirmShare = 0.45;
    /// <summary>El piso de sedimento: plano, a [floorDepth] del alto bajo el techo.</summary>
    public const double FloorDepth = 0.75;
    /// <summary>
    /// Bloques caídos del techo: se miran cada [blockStep] u a lo largo; donde
    /// una fractura pasa a menos de [blockFracture] u del techo caen 1–3
    /// bloques de [blockMin]–[blockMax] u de semilado, apoyados en el piso.
    /// </summary>
    public const double BlockStep = 4.0;
    /// <summary>
    /// Bloques caídos del techo: se miran cada [blockStep] u a lo largo; donde
    /// una fractura pasa a menos de [blockFracture] u del techo caen 1–3
    /// bloques de [blockMin]–[blockMax] u de semilado, apoyados en el piso.
    /// </summary>
    public const double BlockFracture = 1.2;
    public const double BlockMin = 0.15;
    public const double BlockMax = 0.45;
    /// <summary>
    /// El ancho cambia ±[widthShare] despacio (onda [widthWave] u); los
    /// cambios cortos los dan las celdas de roca quebrada que se retraen o
    /// sobresalen ([FacetRock]).
    /// </summary>
    public const double WidthWave = 16.0;
    /// <summary>
    /// El ancho cambia ±[widthShare] despacio (onda [widthWave] u); los
    /// cambios cortos los dan las celdas de roca quebrada que se retraen o
    /// sobresalen ([FacetRock]).
    /// </summary>
    public const double WidthShare = 0.2;
    public const double WallWave = 9.0;
    public const double WallIrregularity = 0.1;
    public const double WallStretch = 5.0;
    /// <summary>
    /// Cada lámina se corre además por su cuenta a lo largo del eje, hasta
    /// [bedSwing] u (onda [bedWave] u): la pared no queda a plomo.
    /// </summary>
    public const double BedSwing = 0.12;
    /// <summary>
    /// Cada lámina se corre además por su cuenta a lo largo del eje, hasta
    /// [bedSwing] u (onda [bedWave] u): la pared no queda a plomo.
    /// </summary>
    public const double BedWave = 7.0;
    /// <summary>La roca quebrada de las paredes y el techo (§4.3).</summary>
    public FacetRock Facets;
    public readonly CaveGeology Geology;
    public readonly double Length;
    /// <summary>
    /// [up]: la vertical del lugar; [normal]: la del estrato; [e1], [e2]:
    /// el plano del estrato.
    /// </summary>
    public (double, double, double) Origin;
    /// <summary>
    /// [up]: la vertical del lugar; [normal]: la del estrato; [e1], [e2]:
    /// el plano del estrato.
    /// </summary>
    public (double, double, double) Up;
    /// <summary>
    /// [up]: la vertical del lugar; [normal]: la del estrato; [e1], [e2]:
    /// el plano del estrato.
    /// </summary>
    public (double, double, double) Normal;
    /// <summary>
    /// [up]: la vertical del lugar; [normal]: la del estrato; [e1], [e2]:
    /// el plano del estrato.
    /// </summary>
    public (double, double, double) E1;
    /// <summary>
    /// [up]: la vertical del lugar; [normal]: la del estrato; [e1], [e2]:
    /// el plano del estrato.
    /// </summary>
    public (double, double, double) E2;
    /// <summary>
    /// El estrato duro que hace de techo y su borde inferior (altura
    /// estratigráfica).
    /// </summary>
    public long CeilingLayer;
    public double Ceiling;
    /// <summary>Alto / ancho de esta galería, y su ancho medio (u).</summary>
    public double Ratio;
    /// <summary>Alto / ancho de esta galería, y su ancho medio (u).</summary>
    public double BaseWidth;
    /// <summary>
    /// El eje en el plano local (x sobre e1, y sobre e2), desde el origen,
    /// un punto cada [step] u: para dibujar y probar.
    /// </summary>
    public DartList<(double, double)> Axis;
    /// <summary>El rumbo en el plano local (sobre e1, e2).</summary>
    public (double, double) Dir;
    public FastNoiseLite _width;
    public FastNoiseLite _wall;
    public FastNoiseLite _bed;
    /// <summary>El serpenteo del eje (exacto).</summary>
    public global::Worldloom.Features.Digging.Domain.Meander Meander;
    /// <summary>Radios de las esquinas techo-pared y piso-pared.</summary>
    public double RoofRadius;
    /// <summary>Radios de las esquinas techo-pared y piso-pared.</summary>
    public double FloorRadius;
    /// <summary>
    /// Los bloques caídos: centro, ejes (en el mundo), semilados y su
    /// posición a lo largo del rumbo (para descartar rápido).
    /// </summary>
    public DartList<(double Along, DartList<(double, double, double)> Axes, (double, double, double) C, (double, double, double) Cut, (double, double, double) Half)> Blocks;

    public PhreaticGallery(CaveGeology geology, double ox, double oy, double oz, double length = 90.0, long id = 0, (double, double, double)? direction = default)
    {
        this.Geology = geology;
        this.Length = length;
        var g = Geology;
        long h = _mix(g.Seed * 31 + id, 0x6A11L);
        double next()
        {
            h = _mix(h, 0x9E37L);
            return (double)(h & 0xFFFFF) / 0x100000;
        }
        // El marco local: la normal del estrato (el gradiente de la altura
        // estratigráfica, casi «arriba» pero inclinada con el pliegue) y dos
        // direcciones en el plano del estrato. Medir lo lateral en ese plano
        // deja lo lateral ⟂ a lo vertical: el SDF sigue exacto con 12° de
        // inclinación.
        double l = System.Math.Sqrt(ox * ox + oy * oy + oz * oz);
        Up = (ox / l, oy / l, oz / l);
        const double fe = 1.0;
        double nx = g.StrataHeight(ox + fe, oy, oz) - g.StrataHeight(ox - fe, oy, oz);
        double ny = g.StrataHeight(ox, oy + fe, oz) - g.StrataHeight(ox, oy - fe, oz);
        double nz = g.StrataHeight(ox, oy, oz + fe) - g.StrataHeight(ox, oy, oz - fe);
        double nl = System.Math.Sqrt(nx * nx + ny * ny + nz * nz);
        nx /= nl;
        ny /= nl;
        nz /= nl;
        Normal = (nx, ny, nz);
        (double, double, double) e1 = (System.Math.Abs(nz) < 0.9) ? (-ny, nx, 0.0) : (0.0, -nz, ny);
        double m = System.Math.Sqrt(e1.Item1 * e1.Item1 + e1.Item2 * e1.Item2 + e1.Item3 * e1.Item3);
        e1 = (e1.Item1 / m, e1.Item2 / m, e1.Item3 / m);
        this.E1 = e1;
        E2 = (ny * e1.Item3 - nz * e1.Item2, nz * e1.Item1 - nx * e1.Item3, nx * e1.Item2 - ny * e1.Item1);
        Origin = (ox, oy, oz);
        // El techo: el borde inferior del primer estrato duro (sobre uno
        // blando) por encima del origen.
        double h0 = g.StrataHeight(ox, oy, oz);
        long k = g.StratumAt(ox, oy, oz).Layer + 1;
        while (!(g.IsHard(k) && (!g.IsHard(k - 1))))
        {
            k++;
        }
        CeilingLayer = k;
        Ceiling = g.LayerBottom(k);
        // El rumbo: a lo largo de los planos de la familia principal (⟂ a la
        // dirección al polo), proyectado al horizonte local.
        // [direction]: otro rumbo (en el mundo; la red, §6.1, cruza galerías
        // por otra familia).
        (double, double, double) pole = ((((double, double, double) E1, (double, double, double) E2, (double, double, double) Pole, double Presence, double Spacing))(object)g.Families.First).Pole;
        (double, double, double) along = direction ?? (pole.Item2 * Up.Item3 - pole.Item3 * Up.Item2, pole.Item3 * Up.Item1 - pole.Item1 * Up.Item3, pole.Item1 * Up.Item2 - pole.Item2 * Up.Item1);
        double heading = System.Math.Atan2(_dot(along, E2), _dot(along, e1));
        Ratio = MinRatio + next() * (MaxRatio - MinRatio);
        BaseWidth = MinWidth + next() * (MaxWidth - MinWidth);
        double between(double a, double b)
        {
            return a + next() * (b - a);
        }
        var o1_ = new FastNoiseLite(seed: g.Seed * 131 + id * 7 + 1);
        o1_.NoiseType = NoiseType.OpenSimplex2;
        o1_.Frequency = 1L / WidthWave;
        _width = o1_;
        var o2_ = new FastNoiseLite(seed: g.Seed * 131 + id * 7 + 2);
        o2_.NoiseType = NoiseType.OpenSimplex2;
        o2_.Frequency = 1L / WallWave;
        _wall = o2_;
        var o3_ = new FastNoiseLite(seed: g.Seed * 131 + id * 7 + 4);
        o3_.NoiseType = NoiseType.OpenSimplex2;
        o3_.Frequency = 1L / BedWave;
        _bed = o3_;
        // El serpenteo: una curva larga y otra corta (curvas de 15–40° cada
        // 8–15 u).
        Meander = new global::Worldloom.Features.Digging.Domain.Meander(DartList<(double Amp, double K, double Phase)>.Of(new (double Amp, double K, double Phase)[]
        {
            D.Let<(double, double, double), (double Amp, double K, double Phase)>(((2L * System.Math.PI) / between(50.0, 65.0), between(2.2, 3.0), next() * 2L * System.Math.PI), static r_ => (Amp: r_.Item2, K: r_.Item1, Phase: r_.Item3)),
            D.Let<(double, double, double), (double Amp, double K, double Phase)>(((2L * System.Math.PI) / between(18.0, 26.0), between(0.6, 1.0), next() * 2L * System.Math.PI), static r_ => (Amp: r_.Item2, K: r_.Item1, Phase: r_.Item3)),
        }));
        RoofRadius = between(0.3, 0.4);
        FloorRadius = between(0.35, 0.5);
        Dir = (System.Math.Cos(heading), System.Math.Sin(heading));
        // El eje para dibujar y probar: un punto cada [step] u.
        long n = D.Round((Length / Step));
        Axis = D.Build(new DartList<(double, double)>(), l4_ =>
        {
            for (long iLoop = 0; iLoop <= n; iLoop++)
            {
                long i = iLoop;
                l4_.Add(((System.Func<(double, double)>)(() =>
                {
                    double a = ((-Length) / 2L) + i * Step;
                    double b = MeanderAt(a);
                    return (a * Dir.Item1 - b * Dir.Item2, a * Dir.Item2 + b * Dir.Item1);
                }))());
            }
        });
        Blocks = _fallenBlocks();
        Facets = new FacetRock(seed: g.Seed * 977 + id * 13 + 5, @base: (double x, double y, double z) => EvaluateBase(x, y, z).Distance, kindOf: (double x, double y, double z) => FacetKindOf(EvaluateBase(x, y, z).Surface), bias: D.Build(new DartList<(double, double, double)>(), l5_ =>
        {
            l5_.Add(Normal);
            foreach (((double, double, double) E1, (double, double, double) E2, (double, double, double) Pole, double Presence, double Spacing) f in g.Families)
            {
                l5_.Add(f.Pole);
            }
        }), nearJoint: (double x, double y, double z) => g.FractureAt(x, y, z).Distance < BlockFracture);
    }

    /// <summary>
    /// La faceta de cada superficie: pared y techo; el sedimento y los
    /// bloques, no.
    /// </summary>
    public static FacetKind FacetKindOf(GallerySurface s)
    {
        return ((FacetKind)(s switch
        {
            var c6_ when c6_ == GallerySurface.Wall => FacetKind.Wall,
            var c7_ when c7_ == GallerySurface.Roof => FacetKind.Roof,
            _ => FacetKind.None,
        }));
    }

    /// <summary>El corrimiento lateral del eje a [a] u del medio.</summary>
    public double MeanderAt(double a)
    {
        return Meander.Eval(a).Item1;
    }

    /// <summary>
    /// El ancho en el punto del eje a [v] u del principio: ±[widthShare]
    /// alrededor de [baseWidth], despacio (un ancho que cambia rápido rompe el
    /// SDF; lo corto lo hacen los nichos).
    /// </summary>
    public double WidthAt(double v)
    {
        return BaseWidth * (1L + WidthShare * _width.GetNoise2(v, 0.0));
    }

    /// <summary>
    /// Un punto del mundo a [a] a lo largo del rumbo, [b] de costado y [t]
    /// desde el techo (en la normal del estrato).
    /// </summary>
    public (double, double, double) PointAt(double a, double b, double t)
    {
        return _at(a, b, t);
    }

    /// <summary>
    /// Un punto del mundo a [x] a lo largo de la curva, [lat] de costado de
    /// ella (en su normal) y [t] desde el techo. También la tangente y la
    /// normal de costado en el mundo.
    /// </summary>
    public ((double, double, double) P, (double, double, double) Side, (double, double, double) Tangent) OnCurve(double x, double lat, double t)
    {
        var (f, f1, _) = Meander.Eval(x);
        double inv = 1L / System.Math.Sqrt(1L + f1 * f1);
        double ta = inv;
        double tb = f1 * inv;
        // tangente en (a, b)
        double na = -tb;
        double nb = ta;
        // normal de costado
        (double, double, double) p = _at(x + na * lat, f + nb * lat, t);
        (double, double, double) world(double a, double b)
        {
            double lx = a * Dir.Item1 - b * Dir.Item2;
            double ly = a * Dir.Item2 + b * Dir.Item1;
            return (E1.Item1 * lx + E2.Item1 * ly, E1.Item2 * lx + E2.Item2 * ly, E1.Item3 * lx + E2.Item3 * ly);
        }
        return D.Let<((double, double, double), (double, double, double), (double, double, double)), ((double, double, double) P, (double, double, double) Side, (double, double, double) Tangent)>((p, world(ta, tb), world(na, nb)), static r_ => (P: r_.Item1, Side: r_.Item3, Tangent: r_.Item2));
    }

    /// <summary>
    /// Un punto del mundo a [a] a lo largo, [b] de costado y [t] desde el
    /// techo (en la normal del estrato).
    /// </summary>
    public (double, double, double) _at(double a, double b, double t)
    {
        double lx = a * Dir.Item1 - b * Dir.Item2;
        double ly = a * Dir.Item2 + b * Dir.Item1;
        double x = Origin.Item1 + E1.Item1 * lx + E2.Item1 * ly;
        double y = Origin.Item2 + E1.Item2 * lx + E2.Item2 * ly;
        double z = Origin.Item3 + E1.Item3 * lx + E2.Item3 * ly;
        // Corregir por la normal hasta la altura estratigráfica pedida (dos
        // pasos: |∇h| ≈ 1).
        for (long i = 0; i < 2; i++)
        {
            double off = Ceiling + t - Geology.StrataHeight(x, y, z);
            x += Normal.Item1 * off;
            y += Normal.Item2 * off;
            z += Normal.Item3 * off;
        }
        return (x, y, z);
    }

    public DartList<(double Along, DartList<(double, double, double)> Axes, (double, double, double) C, (double, double, double) Cut, (double, double, double) Half)> _fallenBlocks()
    {
        DartList<(double Along, DartList<(double, double, double)> Axes, (double, double, double) C, (double, double, double) Cut, (double, double, double) Half)> @out = new DartList<(double Along, DartList<(double, double, double)> Axes, (double, double, double) C, (double, double, double) Cut, (double, double, double) Half)>();
        var g = Geology;
        // El rumbo y el costado en el mundo.
        double tx = E1.Item1 * Dir.Item1 + E2.Item1 * Dir.Item2;
        double ty = E1.Item2 * Dir.Item1 + E2.Item2 * Dir.Item2;
        double tz = E1.Item3 * Dir.Item1 + E2.Item3 * Dir.Item2;
        double sx = (-E1.Item1) * Dir.Item2 + E2.Item1 * Dir.Item1;
        double sy = (-E1.Item2) * Dir.Item2 + E2.Item2 * Dir.Item1;
        double sz = (-E1.Item3) * Dir.Item2 + E2.Item3 * Dir.Item1;
        var (nx, ny, nz) = Normal;
        for (double aLoop = ((-Length) / 2L) + 3L; aLoop < (Length / 2L) - 3L; aLoop += BlockStep)
        {
            double a = aLoop;
            (double, double, double) roof = OnCurve(a, 0.0, -0.1).P;
            if (g.FractureAt(roof.Item1, roof.Item2, roof.Item3).Distance > BlockFracture)
            {
                continue;
            }
            double w = 0.5 * WidthAt(a + (Length / 2L));
            double floorT = (-FloorDepth) * Ratio * 2L * w;
            long n = 1 + D.Floor((g.Unit(SeedOf(a, 0L)) * 2L));
            for (long iLoop = 0; iLoop < n; iLoop++)
            {
                long i = iLoop;
                double u(long k)
                {
                    return g.Unit(SeedOf(a, i * 7 + k));
                }
                double hx = BlockMin + u(1L) * (BlockMax - BlockMin);
                double hy = BlockMin + u(2L) * (BlockMax - BlockMin) * 0.5;
                double hz = BlockMin + u(3L) * (BlockMax - BlockMin);
                double da = (u(4L) - 0.5) * BlockStep * 0.8;
                double db = (u(5L) - 0.5) * 1.2 * w;
                // Medio enterrado en el sedimento.
                (double, double, double) c = OnCurve(a + da, db, floorT + hy * 0.1).P;
                double yaw = u(6L) * System.Math.PI;
                double tilt = (u(7L) - 0.5) * 0.5;
                double cy = System.Math.Cos(yaw);
                double sy2 = System.Math.Sin(yaw);
                // Ejes: girar el rumbo por yaw en el plano y tumbar por tilt.
                (double, double, double) ax = (tx * cy + sx * sy2, ty * cy + sy * sy2, tz * cy + sz * sy2);
                (double, double, double) bx0 = ((-tx) * sy2 + sx * cy, (-ty) * sy2 + sy * cy, (-tz) * sy2 + sz * cy);
                double ct = System.Math.Cos(tilt);
                double st = System.Math.Sin(tilt);
                (double, double, double) bx = (bx0.Item1 * ct + nx * st, bx0.Item2 * ct + ny * st, bx0.Item3 * ct + nz * st);
                (double, double, double) up = ((-bx0.Item1) * st + nx * ct, (-bx0.Item2) * st + ny * ct, (-bx0.Item3) * st + nz * ct);
                // Un plano que corta una esquina (en coordenadas del bloque, sobre
                // el octante de arriba): se ve partido, no una caja.
                double cx = (u(8L) < 0.5) ? 1.0 : -1.0;
                double cz = (u(9L) < 0.5) ? 1.0 : -1.0;
                double cl = System.Math.Sqrt(cx * cx + 1L + cz * cz);
                @out.Add((Along: a + da, Axes: DartList<(double, double, double)>.Of(new (double, double, double)[] { ax, up, bx }), C: c, Cut: (cx / cl, 1L / cl, cz / cl), Half: (hx, hy, hz)));
            }
        }
        return @out;
    }

    public long SeedOf(double a, long k)
    {
        return (D.Round((a * 10L)) * 7919 + k * 131 + 977);
    }

    /// <summary>
    /// El retroceso de la pared por erosión diferencial a la altura
    /// estratigráfica [h] (ver [bedSpacing]).
    /// </summary>
    public double RecessAt(double h, double along = 0.0)
    {
        double bed(long j2)
        {
            return j2 * BedSpacing + (Geology.Unit(j2 * 3 + 11) - 0.5) * 2L * BedJitter;
        }
        long j = D.Floor((h / BedSpacing));
        if (bed(j) > h)
        {
            j--;
        }
        if (bed(j + 1) <= h)
        {
            j++;
        }
        double value(long j2)
        {
            double mid = 0.5 * (bed(j2) + bed(j2 + 1));
            bool hard = Geology.IsHard(Geology.LayerAtHeight(mid));
            double u = Geology.Unit(j2 * 5 + 29);
            // Cada lámina se corre por su cuenta a lo largo del eje.
            double swing = BedSwing * _bed.GetNoise2(along, j2 * 13.7);
            if (hard)
            {
                return HardRecessMax * u + System.Math.Abs(swing) * 0.5;
            }
            // En los estratos blandos alternan láminas más firmes (margas
            // calcáreas, casi no se retraen) y más blandas: de ahí las repisas.
            if (Geology.Unit(j2 * 13 + 3) < FirmShare)
            {
                return HardRecessMax * u + System.Math.Abs(swing) * 0.5;
            }
            return SoftRecessMin + (SoftRecessMax - SoftRecessMin) * u + swing;
        }
        double r = value(j);
        // El borde más cercano y la lámina del otro lado.
        double lo = h - bed(j);
        double hi = bed(j + 1) - h;
        double other = (lo < hi) ? value(j - 1) : value(j + 1);
        double dist = System.Math.Min(lo, hi);
        double diff = other - r;
        if (diff == 0)
        {
            return r;
        }
        // Rampa centrada en el borde, de pendiente [recessSlope].
        double halfWidth = System.Math.Abs(diff) / (2L * RecessSlope);
        if (dist >= halfWidth)
        {
            return r;
        }
        double k = 0.5 * (1L - (dist / halfWidth));
        return r + diff * k;
    }

    /// <summary>
    /// Las coordenadas locales de (px, py, pz): a lo largo del rumbo (a), de
    /// costado (b) y desde el techo en la normal del estrato (t).
    /// </summary>
    public (double A, double B, double T) Local(double px, double py, double pz)
    {
        double dx = px - Origin.Item1;
        double dy = py - Origin.Item2;
        double dz = pz - Origin.Item3;
        double lx = dx * E1.Item1 + dy * E1.Item2 + dz * E1.Item3;
        double ly = dx * E2.Item1 + dy * E2.Item2 + dz * E2.Item3;
        return (A: lx * Dir.Item1 + ly * Dir.Item2, B: (-lx) * Dir.Item2 + ly * Dir.Item1, T: Geology.StrataHeight(px, py, pz) - Ceiling);
    }

    /// <summary>
    /// Como [local] pero solo en planta (a lo largo y de costado), sin la
    /// altura del estrato (que es ruido): para descartes baratos.
    /// </summary>
    public (double A, double B) Plan(double px, double py, double pz)
    {
        double dx = px - Origin.Item1;
        double dy = py - Origin.Item2;
        double dz = pz - Origin.Item3;
        double lx = dx * E1.Item1 + dy * E1.Item2 + dz * E1.Item3;
        double ly = dx * E2.Item1 + dy * E2.Item2 + dz * E2.Item3;
        return (A: lx * Dir.Item1 + ly * Dir.Item2, B: (-lx) * Dir.Item2 + ly * Dir.Item1);
    }

    /// <summary>El piso de sedimento a [a] u del medio (desde el techo, negativo).</summary>
    public double FloorAt(double a)
    {
        return (-FloorDepth) * Ratio * WidthAt(D.Clamp((double)a, (-Length) / 2L, Length / 2L) + (Length / 2L));
    }

    /// <summary>
    /// Las coordenadas de (px, py, pz) respecto de la galería, con el punto
    /// más cercano de la curva del eje (exacto, por Newton). Calcularlas una
    /// vez y pasarlas ([evaluate] `at:`) ahorra los Newton repetidos.
    /// </summary>
    public (double A, double B, (double Along, double Lateral) Nearest, double T) Coords(double px, double py, double pz)
    {
        (double A, double B, double T) l = Local(px, py, pz);
        return (A: l.A, B: l.B, Nearest: global::Worldloom.Features.Digging.Domain.Meander.Nearest(l.A, l.B, (a0) => Meander.Eval(a0)), T: l.T);
    }

    /// <summary>Dónde cae (a, b) a lo largo de la curva del eje.</summary>
    public double AlongOf(double a, double b)
    {
        return global::Worldloom.Features.Digging.Domain.Meander.Nearest(a, b, (a0) => Meander.Eval(a0)).Along;
    }

    /// <summary>La distancia con signo a la pared (negativa en el aire).</summary>
    public double Distance(double px, double py, double pz)
    {
        return Evaluate(px, py, pz).Distance;
    }

    /// <summary>
    /// Qué superficie es la más cercana en (px, py, pz), para pintar:
    /// la pared, el techo, el piso de sedimento o un bloque caído.
    /// </summary>
    public GallerySurface SurfaceAt(double px, double py, double pz)
    {
        return Evaluate(px, py, pz).Surface;
    }

    /// <summary>
    /// La distancia y la superficie. [only]: los bloques a usar (por defecto
    /// todos; una cerradura saca los que caerían sobre el cañón).
    /// La galería con la roca quebrada (§4.3): [evaluateBase] más las
    /// facetas. Un bloque caído no se faceta (ya es partido).
    /// </summary>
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

    /// <summary>La galería sin facetas: la sección, las láminas y los bloques.</summary>
    public (double Distance, GallerySurface Surface) EvaluateBase(double px, double py, double pz, DartList<(double Along, DartList<(double, double, double)> Axes, (double, double, double) C, (double, double, double) Cut, (double, double, double) Half)> only = null, (double A, double B, (double Along, double Lateral) Nearest, double T)? at = default)
    {
        (double A, double B, (double Along, double Lateral) Nearest, double T) c0 = at ?? Coords(px, py, pz);
        double t = c0.T;
        (double Along, double Lateral) n = c0.Nearest;
        double x = n.Along;
        double lat = n.Lateral;
        double side = (lat < 0L) ? -1.0 : 1.0;
        double s = System.Math.Abs(lat);
        double v = D.Clamp((double)x, (-Length) / 2L, Length / 2L) + (Length / 2L);
        // La sección: un rectángulo de esquinas redondas (techo-pared
        // [roofRadius], piso-pared [floorRadius]) con el techo en el plano del
        // estrato y el piso de sedimento a −0,75 H. El semiancho W suma la
        // erosión de cada lámina (que también se corre a lo largo) y la
        // irregularidad, evaluadas a la altura recortada entre piso y techo:
        // adentro solo corren la pared de costado (|∇| = √(1 + W′²)) y afuera
        // no cambian.
        double w = 0.5 * WidthAt(v);
        double hh = Ratio * 2L * w;
        double floorT = (-FloorDepth) * hh;
        double tc = D.Clamp((double)t, floorT, 0.0);
        double wall = w + RecessAt(tc + Ceiling, x) + WallIrregularity * w * _wall.GetNoise2(x, (side * (w + tc)) / WallStretch);
        double section = CaveShapingLib.RoundRect(s, t, wall, floorT, 0.0, RoofRadius, FloorRadius);
        double d = CaveShapingLib.CapEnds(section, System.Math.Abs(x) - (Length / 2L));
        var kind = GallerySurface.Wall;
        // Qué es: techo o piso si está más cerca de ellos que de la pared.
        double toWall = System.Math.Abs((s - wall));
        if (t > (floorT / 2L) && System.Math.Abs(t) < toWall)
        {
            kind = GallerySurface.Roof;
        }
        if (t < (floorT / 2L) && System.Math.Abs((t - floorT)) < toWall)
        {
            kind = (t > floorT - 0.3 * hh && s < wall) ? GallerySurface.Sediment : GallerySurface.Wall;
        }
        // Bloques caídos.
        foreach ((double Along, DartList<(double, double, double)> Axes, (double, double, double) C, (double, double, double) Cut, (double, double, double) Half) bl in only ?? Blocks)
        {
            // Un bloque es roca dentro del aire: d = max(d, −caja). Está a
            // ≥ |Δa| − 1,2 (su semidiagonal): si −caja no puede ganarle a d, no se
            // mira.
            if (System.Math.Abs((bl.Along - x)) - 1.2 > (-d))
            {
                continue;
            }
            double qx = px - bl.C.Item1;
            double qy = py - bl.C.Item2;
            double qz = pz - bl.C.Item3;
            var (u1, u2, u3) = (bl.Axes[0], bl.Axes[1], bl.Axes[2]);
            double kx = System.Math.Abs((qx * u1.Item1 + qy * u1.Item2 + qz * u1.Item3)) - bl.Half.Item1;
            double ky = System.Math.Abs((qx * u2.Item1 + qy * u2.Item2 + qz * u2.Item3)) - bl.Half.Item2;
            double kz = System.Math.Abs((qx * u3.Item1 + qy * u3.Item2 + qz * u3.Item3)) - bl.Half.Item3;
            double ox = System.Math.Max(kx, 0.0);
            double oy = System.Math.Max(ky, 0.0);
            double oz = System.Math.Max(kz, 0.0);
            double box = System.Math.Sqrt(ox * ox + oy * oy + oz * oz) + System.Math.Min(System.Math.Max(kx, System.Math.Max(ky, kz)), 0.0);
            // La esquina cortada: un semiespacio a 0,3 de la suma de semilados
            // (se lleva casi un tercio del bloque).
            double lx2 = qx * u1.Item1 + qy * u1.Item2 + qz * u1.Item3;
            double ly2 = qx * u2.Item1 + qy * u2.Item2 + qz * u2.Item3;
            double lz2 = qx * u3.Item1 + qy * u3.Item2 + qz * u3.Item3;
            double plane = lx2 * bl.Cut.Item1 + ly2 * bl.Cut.Item2 + lz2 * bl.Cut.Item3 - 0.3 * (bl.Half.Item1 + bl.Half.Item2 + bl.Half.Item3);
            box = System.Math.Max(box, plane);
            if ((-box) > d)
            {
                d = -box;
                kind = GallerySurface.Block;
            }
        }
        return (Distance: d, Surface: kind);
    }

    public static double _dot((double, double, double) a, (double, double, double) b)
    {
        return a.Item1 * b.Item1 + a.Item2 * b.Item2 + a.Item3 * b.Item3;
    }

    public static long _mix(long a, long b)
    {
        long h = (a * 0x27D4EB2D) ^ (b * 0x165667B1);
        h = ((h ^ (D.Shr(h, 15))) * 0x2C1B3C6D) & 0x7FFFFFFF;
        return h ^ (D.Shr(h, 13));
    }
}

/// <summary>
/// Las superficies de una galería (para pintarlas).
/// [ground]: el suelo de afuera, en una boca (§5).
/// </summary>
public sealed partial class GallerySurface : DartEnum
{
    public static readonly GallerySurface Wall = new("wall", 0);
    public static readonly GallerySurface Roof = new("roof", 1);
    public static readonly GallerySurface Sediment = new("sediment", 2);
    public static readonly GallerySurface Block = new("block", 3);
    public static readonly GallerySurface Ground = new("ground", 4);

    public static readonly DartList<GallerySurface> Values = DartList<GallerySurface>.Unmodifiable(new GallerySurface[] { Wall, Roof, Sediment, Block, Ground });

    private GallerySurface(string enumName, long enumIndex) : base(enumName, enumIndex) { }
}
