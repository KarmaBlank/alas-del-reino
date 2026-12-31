// Traducido de features/scenery/data/plant_generator.dart.
#nullable disable
namespace Worldloom.Features.Scenery.Data;


/// <summary>
/// Árboles y arbustos de la escenografía v2 (`scenery_v2.md` §2–§3).
///
/// Cada especie tiene [plantVariantsPerKind] variantes hechas una vez
/// desde la semilla del mundo; cada planta del mundo es una instancia de
/// una (giro, escala, tono).
///
/// - **Ramas**: colonización de espacio (puntos de atracción dentro de la
///   forma de copa; el tronco crece hacia ellos y se ramifica), tubos que
///   se afinan con la regla de Leonardo.
/// - **Copa** (`scenery_v2.md` §12): racimos de hojas en tarjetas de doble
///   cara, recortadas en el shader con borde de hoja ([leafKeeps]),
///   sobre la superficie de unas masas (elipsoides en las puntas de las
///   ramas). Todas llevan la normal de la copa entera, así la luz pinta
///   un degradado suave como en la referencia del dueño. El pino pone
///   ramas de agujas en pisos; el sauce, cortinas que cuelgan.
/// - Medidas en u, con el pie del tronco en el origen e y hacia arriba.
/// </summary>
public sealed partial class PlantKind : DartEnum
{
    public static readonly PlantKind TallForest = new("tallForest", 0);
    public static readonly PlantKind Oak = new("oak", 1);
    public static readonly PlantKind Pine = new("pine", 2);
    public static readonly PlantKind Birch = new("birch", 3);
    public static readonly PlantKind Willow = new("willow", 4);
    public static readonly PlantKind RoundBush = new("roundBush", 5);
    public static readonly PlantKind BerryBush = new("berryBush", 6);
    public static readonly PlantKind Fern = new("fern", 7);
    public static readonly PlantKind DryBush = new("dryBush", 8);
    /// <summary>Tronco caído del sotobosque (`scenery_v2.md` §16.3).</summary>
    public static readonly PlantKind Log = new("log", 9);

    public static readonly DartList<PlantKind> Values = DartList<PlantKind>.Unmodifiable(new PlantKind[] { TallForest, Oak, Pine, Birch, Willow, RoundBush, BerryBush, Fern, DryBush, Log });

    private PlantKind(string enumName, long enumIndex) : base(enumName, enumIndex) { }

    public bool IsTree
    {
        get => this.Index <= PlantKind.Willow.Index;
    }
}

/// <summary>
/// Una variante: [lod0] completa, [lod1] simple; medidas sin la escala de
/// la instancia.
/// </summary>
public partial class PlantVariant
{
    public readonly PlantKind Kind;
    public readonly MeshArraysOfMeshArrays Lod0;
    public readonly MeshArraysOfMeshArrays Lod1;
    /// <summary>Alto total y radio del tronco al pie.</summary>
    public readonly double Height;
    /// <summary>Alto total y radio del tronco al pie.</summary>
    public readonly double TrunkRadius;
    /// <summary>Elipsoide que envuelve la copa (para chocar y para el musgo de luz).</summary>
    public readonly Vector3 CrownCenter;
    /// <summary>Elipsoide que envuelve la copa (para chocar y para el musgo de luz).</summary>
    public readonly Vector3 CrownRadii;
    /// <summary>Esfera que envuelve toda la planta (para el impostor).</summary>
    public readonly Vector3 BoundsCenter;
    public readonly double BoundsRadius;
    public readonly bool Berries;
    /// <summary>
    /// La fruta de la mata de bayas, aparte de [lod0] (`recursos.md`
    /// §5.7.1): se dibuja en su propia capa para que se vaya al sacudir la
    /// mata y vuelva al día siguiente. Null: sin fruta.
    /// </summary>
    public readonly MeshArraysOfMeshArrays BerryMesh;
    /// <summary>Masas de la copa (hoja ancha, §16.1) y pisos (pino, §16.2).</summary>
    public readonly long Masses;
    /// <summary>Masas de la copa (hoja ancha, §16.1) y pisos (pino, §16.2).</summary>
    public readonly long Tiers;

    public PlantVariant(PlantKind kind, MeshArraysOfMeshArrays lod0, MeshArraysOfMeshArrays lod1, double height, double trunkRadius, Vector3 crownCenter, Vector3 crownRadii, Vector3 boundsCenter, double boundsRadius, bool berries, MeshArraysOfMeshArrays berryMesh = null, long masses = 0, long tiers = 0)
    {
        this.Kind = kind;
        this.Lod0 = lod0;
        this.Lod1 = lod1;
        this.Height = height;
        this.TrunkRadius = trunkRadius;
        this.CrownCenter = crownCenter;
        this.CrownRadii = crownRadii;
        this.BoundsCenter = boundsCenter;
        this.BoundsRadius = boundsRadius;
        this.Berries = berries;
        this.BerryMesh = berryMesh;
        this.Masses = masses;
        this.Tiers = tiers;
    }
}

// --- Especies -----------------------------------------------------------
public partial class Spec
{
    public readonly double Height;
    public readonly double TrunkRadius;
    public readonly double TrunkTop;
    public readonly Vector3 CrownCenter;
    public readonly Vector3 CrownRadii;
    public readonly long Attractors;
    public readonly double Step;
    public readonly double Influence;
    public readonly double Kill;
    public readonly double Blob;
    public readonly double BlobFlat;
    public readonly double MinBranch;
    public readonly double Lean;
    public readonly Vector3 Dark;
    public readonly Vector3 Light;
    public readonly Vector3 Bark;
    public readonly long MaxBranches;
    /// <summary>
    /// Cuánto se tuerce el tronco (u por u de alto) y medio lado de un
    /// racimo de hojas.
    /// </summary>
    public readonly double Twist;
    /// <summary>
    /// Cuánto se tuerce el tronco (u por u de alto) y medio lado de un
    /// racimo de hojas.
    /// </summary>
    public readonly double Card;

    public Spec(double height, double trunkRadius, double trunkTop, Vector3 crownCenter, Vector3 crownRadii, long attractors, double step, double influence, double kill, double blob, double blobFlat, double minBranch, Vector3 dark, Vector3 light, Vector3 bark, double lean = 0.0, long maxBranches = 70, double twist = 0.03, double? card = default)
    {
        this.Height = height;
        this.TrunkRadius = trunkRadius;
        this.TrunkTop = trunkTop;
        this.CrownCenter = crownCenter;
        this.CrownRadii = crownRadii;
        this.Attractors = attractors;
        this.Step = step;
        this.Influence = influence;
        this.Kill = kill;
        this.Blob = blob;
        this.BlobFlat = blobFlat;
        this.MinBranch = minBranch;
        this.Dark = dark;
        this.Light = light;
        this.Bark = bark;
        this.Lean = lean;
        this.MaxBranches = maxBranches;
        this.Twist = twist;
        this.Card = card ?? (blob * 0.75);
    }
}

/// <summary>
/// Una pieza facetada de la copa (§3.16): dónde, sus vértices de cerca
/// y de lejos (relativos), color, fase y peso del vaivén.
/// Una tira del sauce (§3.16 e2): de dónde cuelga, largo, ancho, hacia
/// afuera, color, fase del vaivén y giro de sus caras.
/// </summary>
public partial class Strand
{
    public readonly Vector3 Top;
    public readonly double Len;
    public readonly double Width;
    public readonly Vector3 Outward;
    public readonly Vector3 Color;
    public readonly double Phase;
    public readonly double Twist;

    public Strand(Vector3 top, double len, double width, Vector3 outward, Vector3 color, double phase, double twist)
    {
        this.Top = top;
        this.Len = len;
        this.Width = width;
        this.Outward = outward;
        this.Color = color;
        this.Phase = phase;
        this.Twist = twist;
    }
}

public partial class PlantGeneratorFacet
{
    public readonly Vector3 At;
    public readonly DartList<Vector3> Fine;
    public readonly DartList<Vector3> Coarse;
    public readonly Vector3 Color;
    public readonly double Phase;
    public readonly double Weight;
    /// <summary>De una cortina de sauce, y cuál de arriba abajo.</summary>
    public readonly bool Curtain;
    public readonly long Step;

    public PlantGeneratorFacet(Vector3 at, DartList<Vector3> fine, DartList<Vector3> coarse, Vector3 color, double phase, double weight, bool curtain = false, long step = 0)
    {
        this.At = at;
        this.Fine = fine;
        this.Coarse = coarse;
        this.Color = color;
        this.Phase = phase;
        this.Weight = weight;
        this.Curtain = curtain;
        this.Step = step;
    }
}

public partial class Blob
{
    public readonly Vector3 C;
    public readonly Vector3 R;
    /// <summary>Cortina de sauce (tiras que cuelgan).</summary>
    public readonly bool Curtain;
    /// <summary>
    /// Núcleo de la copa: tapa el cielo del centro; pocas tarjetas y sin
    /// luz propia.
    /// </summary>
    public readonly bool Core;
    /// <summary>Mata suelta del borde (silueta irregular).</summary>
    public readonly bool Loose;

    public Blob(Vector3 c, Vector3 r, bool curtain = false, bool core = false, bool loose = false)
    {
        this.C = c;
        this.R = r;
        this.Curtain = curtain;
        this.Core = core;
        this.Loose = loose;
    }

    /// <summary>Normal del elipsoide en [q].</summary>
    public Vector3 NormalAt(Vector3 q)
    {
        var n = Vector3.Create((q.X - C.X) / (R.X * R.X), (q.Y - C.Y) / (R.Y * R.Y), (q.Z - C.Z) / (R.Z * R.Z));
        if (n.Length2 < 1e-10)
        {
            return Vector3.Create(0.0, 1.0, 0.0);
        }
        n.Normalize();
        return n;
    }
}

public partial class Grower
{
    /// <summary>
    /// LOD1 del pino con hexágonos (antes de la tanda del 2026-12-16: 44 %
    /// del hexágono quedaba vacío). Ahora el LOD1 usa el mismo contorno
    /// ajustado de dos mitades que el LOD0.
    /// </summary>
    public const bool _pineHexLod1 = false;
    /// <summary>LOD1 con una fronda de cada dos (prueba de rendimiento).</summary>
    public const bool _pineLod1Half = true;
    public readonly PlantKind Kind;
    /// <summary>
    /// Copa de piezas facetadas en vez de tarjetas (§3.16 de
    /// vegetacion_matematica.md): los árboles del juego ([facetKinds]).
    /// </summary>
    public readonly bool Facets;
    public readonly Spec S;
    public readonly DartRandom Rng;
    public readonly long NoiseSeed;
    // Esqueleto: posición, padre y radio de cada nodo.
    public readonly DartList<double> _px = new DartList<double>();
    // Esqueleto: posición, padre y radio de cada nodo.
    public readonly DartList<double> _py = new DartList<double>();
    // Esqueleto: posición, padre y radio de cada nodo.
    public readonly DartList<double> _pz = new DartList<double>();
    public readonly DartList<long> _parent = new DartList<long>();
    public readonly DartList<double> _radius = new DartList<double>();
    public readonly DartList<Blob> _blobs = new DartList<Blob>();
    /// <summary>
    /// Pino: ramas de cada piso (pie, medio, punta, radio del piso, piso) y
    /// los pisos (alto, radio, nodo del tronco).
    /// </summary>
    public readonly DartList<(Vector3, Vector3, Vector3, double, long)> _pineBranches = new DartList<(Vector3, Vector3, Vector3, double, long)>();
    public readonly DartList<(double, double, long)> _pineTierLevels = new DartList<(double, double, long)>();
    public long _pineTrunkTop = -1;
    /// <summary>
    /// Puntas de rama dentro de la copa (las cortinas del sauce cuelgan de
    /// ellas).
    /// </summary>
    public readonly DartList<Vector3> _tips = new DartList<Vector3>();
    /// <summary>Helecho: ángulo y cuánto sube cada fronda.</summary>
    public readonly DartList<(double, double)> _fronds = new DartList<(double, double)>();
    /// <summary>
    /// Piezas facetadas de la copa de hoja ancha (§3.16), una sola vez:
    /// los dos LOD las ponen en el mismo lugar.
    /// </summary>
    public DartList<PlantGeneratorFacet> _facetPieces;
    /// <summary>Tiras del sauce (§3.16 e2), del primer armado de la copa.</summary>
    public readonly DartList<Strand> _facetStrands = new DartList<Strand>();

    public Grower(PlantKind kind, Spec s, DartRandom rng, long noiseSeed, bool facets = false)
    {
        this.Kind = kind;
        this.S = s;
        this.Rng = rng;
        this.NoiseSeed = noiseSeed;
        this.Facets = facets;
    }

    public long _count
    {
        get => _px.Length;
    }

    public long _addNode(double x, double y, double z, long parent)
    {
        _px.Add(x);
        _py.Add(y);
        _pz.Add(z);
        _parent.Add(parent);
        _radius.Add(0.0);
        return _count - 1;
    }

    public Vector3 _at(long i)
    {
        return Vector3.Create(_px[i], _py[i], _pz[i]);
    }

    public PlantVariant Grow()
    {
        if (S.TrunkTop > 0L)
        {
            _trunk();
        }
        if (S.Attractors > 0)
        {
            _colonize();
        }
        if (Kind == PlantKind.Pine)
        {
            _pineSkeleton();
        }
        _radii();
        if (Kind == PlantKind.Pine)
        {
            _pineTaper();
        }
        switch (Kind)
        {
            case var c1_ when c1_ == PlantKind.Pine:
                break;
            case var c2_ when c2_ == PlantKind.RoundBush:
            case var c3_ when c3_ == PlantKind.BerryBush:
                _bushBlobs();
                break;
            case var c4_ when c4_ == PlantKind.Fern:
                _fernFronds();
                break;
            case var c5_ when c5_ == PlantKind.DryBush:
                break;
            case var c6_ when c6_ == PlantKind.Log:
                break;
            default:
                _masses();
                if (Kind == PlantKind.Willow)
                {
                    _curtains();
                }
                break;
        }
        var fine = new MeshBuilder();
        var coarse = new MeshBuilder();
        if (_count > 1)
        {
            fine.Append(_branches(sides: 4L, minRadius: S.MinBranch, max: S.MaxBranches));
            coarse.Append(_branches(sides: 4L, minRadius: (Kind == PlantKind.DryBush) ? S.MinBranch * 3L : S.TrunkRadius * 0.45, max: 8L));
        }
        // §25: el pino sin raíces a la vista (solo el fuste oscuro).
        if (Kind.IsTree && (Kind != PlantKind.Pine))
        {
            fine.Append(_roots(coarse: false));
            coarse.Append(_roots(coarse: true));
        }
        // Racimos (topes de triángulos de §3: cada tarjeta son 4, doble cara).
        switch (Kind)
        {
            case var c7_ when c7_ == PlantKind.Pine:
                if (Facets)
                {
                    fine.Append(_pineFacets(coarse: false));
                    coarse.Append(_pineFacets(coarse: true));
                }
                else
                {
                    fine.Append(_pineFronds(coarse: false));
                    coarse.Append(_pineFronds(coarse: true));
                }
                break;
            case var c8_ when c8_ == PlantKind.Fern:
                fine.Append(_fernCards(coarse: false));
                coarse.Append(_fernCards(coarse: true));
                break;
            case var c9_ when c9_ == PlantKind.DryBush:
                break;
            case var c10_ when c10_ == PlantKind.Log:
                fine.Append(_logMesh(coarse: false));
                coarse.Append(_logMesh(coarse: true));
                break;
            case var c11_ when Facets:
                fine.Append(_crownFacets(coarse: false));
                coarse.Append(_crownFacets(coarse: true));
                break;
            default:
                bool tree = Kind.IsTree;
                // Cada tarjeta se paga en píxeles en la escena y la profundidad
                // (§14): de cerca, 150 racimos algo más grandes y más afuera.
                // Matas (§17): muchas hojitas dentadas, más chicas.
                // §18: debajo de los racimos, un domo facetado por masa (la masa
                // se lee como un grupo con su luz) y los racimos en su borde.
                // El sauce también (§22): antes solo tarjetas y se veía de papel.
                fine.Append(_massShells(coarse: false));
                // Las matas solo usan su malla completa (capa de un nivel, §13).
                if (tree)
                {
                    coarse.Append(_massShells(coarse: true));
                }
                // §24.3: las matas con más racimos chicos (antes 50 de 0,85).
                // §25: menos racimos de tarjeta y más chicos (la textura de
                // hojitas en el borde); el volumen lo dan las bolitas.
                // §25 (técnica del dueño): las matas, una esfera de rosetas de
                // hojas recortadas (se ve cada hoja) sobre un domo oscuro; el boj
                // (redonda) denso de rosetas chicas, la de bayas con menos y más
                // grandes.
                fine.Append(tree ? _clusterCards(60L, S.Card * 0.7) : _clusterCards((Kind == PlantKind.RoundBush) ? 80L : 60L, S.CrownRadii.X * ((Kind == PlantKind.RoundBush) ? 0.4 : 0.46), shape: LeafShape.Rosette));
                coarse.Append(_clusterCards(tree ? 16L : 5L, S.Card * (tree ? 1.6 : 1.5)));
                break;
        }
        bool berries = Kind == PlantKind.BerryBush;
        // Aparte de la mata (§5.7.1 de `recursos.md`); en el mismo punto de la
        // tirada que antes, para que la mata salga igual.
        MeshArraysOfMeshArrays berryMesh = berries ? (MeshArraysOfMeshArrays)(_berries()) : (MeshArraysOfMeshArrays)(null);
        var lod0 = fine.Build();
        var lod1 = coarse.Build();
        var (center, radius) = _bounds(lod0);
        return new PlantVariant(kind: Kind, lod0: lod0, lod1: lod1, height: S.Height, trunkRadius: S.TrunkRadius, crownCenter: S.CrownCenter, crownRadii: S.CrownRadii, boundsCenter: center, boundsRadius: radius, berries: berries, berryMesh: berryMesh, masses: Kind.IsTree ? _blobs.Where((Blob b) => (!b.Core) && (!b.Curtain) && (!b.Loose)).Length : 0L, tiers: _pineTierLevels.Length);
    }

    /// <summary>
    /// El tronco: de a [step] desde el pie hasta donde empieza la copa,
    /// algo inclinado y ondulado.
    /// </summary>
    public void _trunk()
    {
        double step = (S.Step > 0L) ? S.Step : 0.5;
        double lean = Rng.NextDouble() * 2L * System.Math.PI;
        double lx = System.Math.Cos(lean) * S.Lean;
        double lz = System.Math.Sin(lean) * S.Lean;
        // Torcido y algo ondulado (tronco liso de la referencia).
        double ph1 = Rng.NextDouble() * 6.283;
        double ph2 = Rng.NextDouble() * 6.283;
        long i = _addNode(0.0, 0.0, 0.0, -1L);
        double x = 0.0;
        double y = 0.0;
        double z = 0.0;
        while (y < S.TrunkTop)
        {
            double w = (Rng.NextDouble() - 0.5) * 0.04;
            var d = Vector3.Create(lx + w + S.Twist * System.Math.Sin(y * 0.8 + ph1), 1.0, lz - w + S.Twist * System.Math.Cos(y * 0.6 + ph2));
            d.Normalize();
            x += d.X * step;
            y += d.Y * step;
            z += d.Z * step;
            i = _addNode(x, y, z, i);
        }
    }

    /// <summary>Colonización de espacio.</summary>
    public void _colonize()
    {
        DartList<double> ax = new DartList<double>();
        DartList<double> ay = new DartList<double>();
        DartList<double> az = new DartList<double>();
        var c = S.CrownCenter;
        var r = S.CrownRadii;
        while (ax.Length < S.Attractors)
        {
            double u = Rng.NextDouble() * 2L - 1L;
            double v = Rng.NextDouble() * 2L - 1L;
            double w = Rng.NextDouble() * 2L - 1L;
            if (u * u + v * v + w * w > 1L)
            {
                continue;
            }
            ax.Add(c.X + u * r.X);
            ay.Add(c.Y + v * r.Y);
            az.Add(c.Z + w * r.Z);
        }
        var alive = DartList<bool>.Filled(ax.Length, true);
        double di2 = S.Influence * S.Influence;
        double dk2 = S.Kill * S.Kill;
        for (long it = 0; it < 90; it++)
        {
            var pull = new DartMap<long, Vector3>();
            for (long a = 0; a < ax.Length; a++)
            {
                if (!alive[a])
                {
                    continue;
                }
                long best = -1;
                double bestD = DartDouble.Infinity;
                for (long n = 0; n < _count; n++)
                {
                    double dx = ax[a] - _px[n];
                    double dy = ay[a] - _py[n];
                    double dz = az[a] - _pz[n];
                    double d = dx * dx + dy * dy + dz * dz;
                    if (d < bestD)
                    {
                        bestD = d;
                        best = n;
                    }
                }
                if (bestD < dk2)
                {
                    alive[a] = false;
                }
                else if (bestD < di2)
                {
                    double d = System.Math.Sqrt(bestD);
                    (pull[best] ??= new Vector3(default(Vector3.CtorZero))).Add(Vector3.Create((ax[a] - _px[best]) / d, (ay[a] - _py[best]) / d, (az[a] - _pz[best]) / d));
                }
            }
            if (pull.IsEmpty)
            {
                break;
            }
            foreach (var it12_ in pull.Entries)
            {
                long n = it12_.Key;
                var dir = it12_.Value;
                if (dir.Length2 < 1e-6)
                {
                    continue;
                }
                dir.Normalize();
                dir.Y += 0.15;
                dir.Normalize();
                _addNode(_px[n] + dir.X * S.Step, _py[n] + dir.Y * S.Step, _pz[n] + dir.Z * S.Step, n);
            }
        }
    }

    /// <summary>
    /// Radios: de las puntas hacia el pie (regla de Leonardo, exponente
    /// 2,5), escalados para que el pie mida [_Spec.trunkRadius].
    /// </summary>
    public void _radii()
    {
        if (_count == 0)
        {
            return;
        }
        var acc = DartList<double>.Filled(_count, 0.0);
        const double tip = 0.02;
        const double e = 2.5;
        for (long i = _count - 1; i >= 0; i--)
        {
            double r = (acc[i] == 0) ? tip : D.Pow(acc[i], 1L / e);
            _radius[i] = r;
            long p = _parent[i];
            if (p >= 0)
            {
                acc[p] += D.Pow(r, e);
            }
        }
        double k = S.TrunkRadius / _radius[0];
        for (long i = 0; i < _count; i++)
        {
            _radius[i] = System.Math.Max(_radius[i] * k, S.MinBranch * 0.5);
        }
    }

    /// <summary>
    /// §3.11: el tronco del pino se afina con la altura hasta la punta,
    /// `r = max(R·(1 − y/0,95H)^1,1; rama mínima)` (con Leonardo quedaba
    /// grueso hasta arriba y se veía como una línea oscura entre los pisos).
    /// </summary>
    public void _pineTaper()
    {
        double h = S.Height;
        for (long i = 0; i <= _pineTrunkTop; i++)
        {
            double f = System.Math.Max(0.0, 1L - (_py[i] / (0.95 * h)));
            _radius[i] = System.Math.Max(S.TrunkRadius * D.Pow(f, 1.1), S.MinBranch);
        }
    }

    public bool _isTip(long i, DartList<long> children)
    {
        return children[i] == 0;
    }

    public DartList<long> _children()
    {
        var c = DartList<long>.Filled(_count, 0L);
        foreach (long p in _parent)
        {
            if (p >= 0)
            {
                c[p]++;
            }
        }
        return c;
    }

    /// <summary>
    /// Copa de hoja ancha (§16.1): pocas **masas** grandes elegidas entre
    /// las puntas de las ramas (la más alta primero y luego siempre la más
    /// lejos de las elegidas: bien repartidas, en varias alturas), unas
    /// matas sueltas chicas en el borde y un núcleo chico. Entre masas
    /// quedan huecos por donde asoman las ramas.
    /// </summary>
    public void _masses()
    {
        var children = _children();
        var tips = D.Build(new DartList<long>(), l13_ =>
        {
            for (long i = 0; i < _count; i++)
            {
                if (_isTip(i, children) && _py[i] > S.TrunkTop * 0.8)
                {
                    l13_.Add(i);
                }
            }
        });
        foreach (long t in tips)
        {
            _tips.Add(_at(t));
        }
        var c = S.CrownCenter;
        var r = S.CrownRadii;
        if (tips.IsEmpty)
        {
            _blobs.Add(new Blob(c, r * 0.8));
            return;
        }
        var (lo, hi, grow) = (((long, long, double))(Kind switch
        {
            var c14_ when c14_ == PlantKind.TallForest => (9L, 12L, 1.45),
            var c15_ when c15_ == PlantKind.Oak => (8L, 11L, 1.45),
            var c16_ when c16_ == PlantKind.Birch => (6L, 8L, 1.5),
            _ => (7L, 9L, 1.4),
        }));
        long want = System.Math.Min(tips.Length, lo + Rng.NextInt(hi - lo + 1));
        // Muestreo del más lejano (con algo de azar para que no sea una
        // rejilla).
        var near = DartList<double>.Filled(tips.Length, DartDouble.Infinity);
        long pick = 0;
        for (long k = 1; k < tips.Length; k++)
        {
            if (_py[tips[k]] > _py[tips[pick]])
            {
                pick = k;
            }
        }
        DartList<long> chosen = new DartList<long>();
        while (chosen.Length < want)
        {
            chosen.Add(pick);
            var a = _at(tips[pick]);
            double best = -1.0;
            for (long k = 0; k < tips.Length; k++)
            {
                near[k] = System.Math.Min(near[k], _at(tips[k]).DistanceTo(a));
                double score = near[k] * (0.8 + 0.2 * Rng.NextDouble());
                if (score > best)
                {
                    best = score;
                    pick = k;
                }
            }
            if (best <= 1e-6)
            {
                break;
            }
        }
        // Cada masa, en su punta pero corrida hacia la superficie de la copa.
        Vector3 toSurface(Vector3 p, double depth)
        {
            var q = Vector3.Create((p.X - c.X) / r.X, (p.Y - c.Y) / r.Y, (p.Z - c.Z) / r.Z);
            if (q.Length2 < 1e-6)
            {
                q.SetValues(0.0, 1.0, 0.0);
            }
            q.Normalize();
            var onShell = c + (Vector3.Create(q.X * r.X, q.Y * r.Y, q.Z * r.Z) * depth);
            return (p * 0.45) + (onShell * 0.55);
        }
        foreach (long k in chosen)
        {
            double b = S.Blob * grow * (0.8 + 0.45 * Rng.NextDouble());
            _blobs.Add(new Blob(toSurface(_at(tips[k]), 0.62), Vector3.Create(b, b * S.BlobFlat, b)));
        }
        // Matas sueltas en el borde: la silueta irregular de la referencia.
        long loose = 2 + Rng.NextInt(4L);
        for (long n = 0; n < loose; n++)
        {
            var t = _at(tips[Rng.NextInt(tips.Length)]);
            double b = S.Blob * (0.5 + 0.25 * Rng.NextDouble());
            _blobs.Add(new Blob(toSurface(t, 0.95), Vector3.Create(b, b * S.BlobFlat, b), loose: true));
        }
        // Un núcleo chico para que no se vea el cielo por el medio.
        _blobs.Add(new Blob(c, r * 0.45, core: true));
    }

    /// <summary>
    /// Sauce: cortinas que cuelgan de las puntas altas.
    ///
    /// §22 (2026-12-09, «una gran separación, aire, y de repente están las
    /// hojas que caen»): cada cortina es un **volumen** facetado alargado
    /// que nace en la punta de su rama (arranca un poco más arriba, la
    /// envuelve) y se angosta al caer; ya no tiras planas corridas afuera.
    /// </summary>
    public void _curtains()
    {
        double floor = S.Height * 0.15;
        long every = System.Math.Max(1L, D.DivInt(_tips.Length, 18));
        for (long k = 0; k < _tips.Length; k += every)
        {
            var t = _tips[k];
            var @out = Vector3.Create(t.X, 0.0, t.Z);
            if (@out.Length < S.CrownRadii.X * 0.4)
            {
                continue;
            }
            double drop = (t.Y - floor) * (0.5 + 0.3 * Rng.NextDouble());
            double top = t.Y + 0.25;
            double w = 0.5 + 0.2 * Rng.NextDouble();
            _blobs.Add(new Blob(Vector3.Create(t.X, top - drop * 0.5, t.Z), Vector3.Create(w, drop * 0.5, w), curtain: true));
        }
    }

    /// <summary>
    /// Pino (§16.2): 6–9 pisos con separación irregular, cada uno una
    /// falda de ramas que salen del tronco y caen; a veces falta una rama.
    /// Cada piso gira medio paso respecto del de abajo (escalonados). Se
    /// agregan al esqueleto antes de los radios.
    /// </summary>
    public void _pineSkeleton()
    {
        double h = S.Height;
        double r = S.CrownRadii.X;
        long trunk = _count;
        _pineTrunkTop = trunk - 1;
        // §25: el follaje baja casi al pasto (el primer piso a ~0,08 del
        // alto; lo más bajo de sus frondas queda sobre 0,35 u). La tala solo
        // mira la corteza y corta a 0,2 u: las hojas no la estorban.
        double y0 = System.Math.Max(0.08 * h, 0.75);
        double y1 = 0.9 * h;
        // §25: radio del piso según la altura (cono limpio, punta fina).
        double radiusAt(double f)
        {
            return r * (1L - f * 0.82) + 0.2;
        }
        // Cada piso tapa el de abajo: la separación es una fracción del largo
        // de sus frondas (más juntos hacia la punta). Se escala para llegar
        // justo a [y1].
        // 12–18 pisos: si salen más, se separan un poco más.
        var ys = DartList<double>.Of(new double[] { y0 });
        for (double g = 0.36; ; g *= 1.08)
        {
            ys = DartList<double>.Of(new double[] { y0 });
            while (D.R(ys.Last) < y1 && ys.Length < 60)
            {
                double f = (D.R(ys.Last) - y0) / (y1 - y0);
                ys.Add(D.R(ys.Last) + g * radiusAt(f));
            }
            // §3.11: ≤ 13 pisos (antes 16): placas grandes que se separan y
            // dejan ver el piso de abajo, como la referencia.
            if (ys.Length <= 13)
            {
                break;
            }
        }
        double stretch = (y1 - y0) / (ys[ys.Length - 1] - y0);
        long tiers = ys.Length;
        double turn = Rng.NextDouble() * System.Math.PI;
        for (long t = 0; t < tiers; t++)
        {
            double y = y0 + (ys[t] - y0) * stretch;
            double f = D.Clamp((double)((y - y0) / (y1 - y0)), 0.0, 1.0);
            double rt = radiusAt(f) * (0.97 + 0.06 * Rng.NextDouble());
            // El nodo del tronco más cercano a esta altura.
            long at = 0;
            for (long i = 0; i < trunk; i++)
            {
                if (System.Math.Abs((_py[i] - y)) < System.Math.Abs((_py[at] - y)))
                {
                    at = i;
                }
            }
            _pineTierLevels.Add((y, rt, at));
            var @base = _at(at);
            // §3.11 de vegetacion_matematica.md: pocas frondas anchas por piso
            // (placas que se enciman), menos arriba.
            // §3.11 (rendimiento, 2026-12-16): 5 y 4, antes 6 y 4.
            long n = (f > 0.65) ? 4L : 5L;
            turn += System.Math.PI / n;
            for (long k = 0; k < n; k++)
            {
                double a = turn + (((k + 0.1 * (Rng.NextDouble() - 0.5)) * 2L * System.Math.PI) / n);
                double len = rt * (0.97 + 0.06 * Rng.NextDouble());
                // Caen más (§25), sin bajar de 0,35 u sobre el pasto.
                double droop = System.Math.Min(0.75 * rt * (0.9 + 0.2 * Rng.NextDouble()), System.Math.Max(y - 0.35 - 0.25 * rt, 0.1));
                double dx = System.Math.Cos(a);
                double dz = System.Math.Sin(a);
                var tip = @base + Vector3.Create(dx * len, -droop, dz * len);
                var mid = @base + Vector3.Create(dx * len * 0.5, (-droop) * 0.2, dz * len * 0.5);
                long m = _addNode(mid.X, mid.Y, mid.Z, at);
                _addNode(tip.X, tip.Y, tip.Z, m);
                _pineBranches.Add((@base, mid, tip, rt, t));
            }
        }
    }

    /// <summary>
    /// Arbusto (§24.3): una cúpula grande y 4–6 lóbulos más chicos sobre
    /// su mitad de arriba: de lejos una bola, de cerca abollada.
    /// </summary>
    public void _bushBlobs()
    {
        var c = S.CrownCenter;
        var r = S.CrownRadii;
        _blobs.Add(new Blob(c.Clone(), Vector3.Create(r.X * 0.92, r.Y * 0.9, r.Z * 0.92)));
        long n = 4 + Rng.NextInt(3L);
        double turn = Rng.NextDouble() * 2L * System.Math.PI;
        for (long k = 0; k < n; k++)
        {
            double a = turn + (((k + 0.3 * (Rng.NextDouble() - 0.5)) * 2L * System.Math.PI) / n);
            double up = 0.25 + 0.45 * Rng.NextDouble();
            var d = Vector3.Create(System.Math.Cos(a) * System.Math.Cos(up), System.Math.Sin(up), System.Math.Sin(a) * System.Math.Cos(up));
            double b = r.X * 0.42 * (0.85 + 0.3 * Rng.NextDouble());
            _blobs.Add(new Blob(c + (Vector3.Create(d.X * r.X, d.Y * r.Y, d.Z * r.Z) * 0.62), Vector3.Create(b, b * 0.85, b)));
        }
    }

    /// <summary>Helecho: frondas que salen en abanico y se arquean.</summary>
    public void _fernFronds()
    {
        long n = 6 + Rng.NextInt(3L);
        for (long k = 0; k < n; k++)
        {
            _fronds.Add((((k * 2 * System.Math.PI) / n) + Rng.NextDouble() * 0.5, 0.6 + 0.25 * Rng.NextDouble()));
        }
    }

    /// <summary>
    /// Tubos de [sides] lados por cada tramo de rama de radio ≥ [minRadius]
    /// (los [max] más gruesos), con corteza.
    /// </summary>
    public MeshArraysOfMeshArrays _branches(long sides, double minRadius, long max)
    {
        var b = new MeshBuilder();
        var order = D.Build(new DartList<long>(), l18_ =>
        {
            for (long i = 1; i < _count; i++)
            {
                if (_parent[i] >= 0 && _radius[i] >= minRadius && (!((Kind == PlantKind.Pine) && i > _pineTrunkTop && _py[i] < 1.8)) && (!((Kind == PlantKind.Pine) && i <= _pineTrunkTop && _py[i] > PlantGeneratorLib.PineStemShare * S.Height)))
                {
                    l18_.Add(i);
                }
            }
        });
        order.Sort((long a, long c) => D.Compare(_radius[c], _radius[a]));
        foreach (long i in order.Take(max))
        {
            long p = _parent[i];
            var a = _at(p);
            var c = _at(i);
            var dir = c - a;
            if (dir.Length2 < 1e-12)
            {
                continue;
            }
            dir.Normalize();
            // Empieza algo antes, dentro del padre: sin huecos en las uniones.
            _tube(b, a - (dir * (_radius[p] * 0.5)), _radius[p], c, _radius[i], sides);
        }
        return b.Build();
    }

    /// <summary>Un tramo de tubo con corteza de [a] (radio [ra]) a [c] (radio [rc]).</summary>
    public void _tube(MeshBuilder b, Vector3 a, double ra, Vector3 c, double rc, long sides, Vector3 color = null)
    {
        var dir = c - a;
        if (dir.Length2 < 1e-12)
        {
            return;
        }
        dir.Normalize();
        var t1 = (dir.Cross((System.Math.Abs(dir.Y) < 0.9) ? Vector3.Create(0.0, 1.0, 0.0) : Vector3.Create(1.0, 0.0, 0.0)));
        t1.Normalize();
        var t2 = dir.Cross(t1);
        // El pino varía más por tramo (corteza castaña con vetas, §3.11).
        double tone = (Kind == PlantKind.Pine) ? 0.8 + 0.3 * Rng.NextDouble() : 0.9 + 0.15 * Rng.NextDouble();
        var col = color ?? S.Bark;
        DartList<long> low = new DartList<long>();
        DartList<long> high = new DartList<long>();
        for (long k = 0; k < sides; k++)
        {
            double ang = (k * 2 * System.Math.PI) / sides;
            var n = (t1 * System.Math.Cos(ang)) + (t2 * System.Math.Sin(ang));
            low.Add(b.Vertex(a + (n * ra), n, col * (tone * 0.9), SurfaceMark.Bark));
            high.Add(b.Vertex(c + (n * rc), n, col * tone, SurfaceMark.Bark));
        }
        for (long k = 0; k < sides; k++)
        {
            long k1 = D.Mod((k + 1), sides);
            // Antihorario visto desde afuera.
            var o19_ = b;
            o19_.Triangle(low[k], low[k1], high[k1]);
            o19_.Triangle(low[k], high[k1], high[k]);
        }
    }

    /// <summary>
    /// Raíces (§16.1): 4–5 que salen del pie, se abren y se hunden; en el
    /// nivel simple, 3 de un tramo.
    /// </summary>
    public MeshArraysOfMeshArrays _roots(bool coarse)
    {
        var b = new MeshBuilder();
        double R = S.TrunkRadius;
        long n = coarse ? 3L : 4 + Rng.NextInt(2L);
        double turn = Rng.NextDouble() * 2L * System.Math.PI;
        for (long k = 0; k < n; k++)
        {
            double a = turn + (((k + 0.3 * (Rng.NextDouble() - 0.5)) * 2L * System.Math.PI) / n);
            var d = Vector3.Create(System.Math.Cos(a), 0.0, System.Math.Sin(a));
            double reach = R * (2.6 + 0.6 * Rng.NextDouble());
            var p0 = (d * (R * 0.2)) + Vector3.Create(0.0, R * 2.2, 0.0);
            var p1 = (d * (R * 1.5)) + Vector3.Create(0.0, R * 0.5, 0.0);
            var p2 = (d * reach) + Vector3.Create(0.0, -0.12, 0.0);
            if (coarse)
            {
                _tube(b, p0, R * 0.5, p2, R * 0.12, 4L);
            }
            else
            {
                _tube(b, p0, R * 0.5, p1, R * 0.38, 4L);
                _tube(b, p1, R * 0.38, p2, R * 0.1, 4L);
            }
        }
        return b.Build();
    }

    /// <summary>
    /// Tronco caído (§16.3): acostado a lo largo de x, algo curvo, con el
    /// corte claro en las puntas, muñones de ramas y musgo encima.
    /// </summary>
    public MeshArraysOfMeshArrays _logMesh(bool coarse)
    {
        var b = new MeshBuilder();
        double half = S.CrownRadii.X;
        double rad = S.TrunkRadius;
        long sides = coarse ? 4L : 6L;
        long segs = coarse ? 1L : 3L;
        double bend = (Rng.NextDouble() - 0.5) * 0.25;
        Vector3 axis(double t)
        {
            return Vector3.Create((-half) + 2L * half * t, rad * 0.75 + 0.05 * System.Math.Sin(System.Math.PI * t), bend * System.Math.Sin(System.Math.PI * t));
        }
        double radius(double t)
        {
            return rad * (1L - 0.2 * t);
        }
        for (long k = 0; k < segs; k++)
        {
            _tube(b, axis((double)k / segs), radius((double)k / segs), axis((double)(k + 1) / segs), radius((double)(k + 1) / segs), sides);
        }
        // Las puntas cortadas, de madera clara.
        var wood = Vector3.Create(0.78, 0.62, 0.42);
        foreach (double t in DartList<double>.Of(new double[] { 0.0, 1.0 }))
        {
            var c = axis(t);
            var @out = (axis((t == 0) ? 0.0 : 1.0) - axis((t == 0) ? 0.05 : 0.95));
            @out.Normalize();
            var t1 = PlantGeneratorLib.TangentTo(@out);
            var t2 = @out.Cross(t1);
            long first = b.VertexCount;
            for (long k = 0; k < sides; k++)
            {
                double ang = (k * 2 * System.Math.PI) / sides;
                b.Vertex(c + (((t1 * System.Math.Cos(ang)) + (t2 * System.Math.Sin(ang))) * radius(t)), @out, wood, SurfaceMark.Bark);
            }
            for (long k = 1; k < sides - 1; k++)
            {
                // Antihorario visto desde afuera (desde [out]).
                var pa = b.PositionOf(first);
                var pb = b.PositionOf(first + k);
                var pc = b.PositionOf(first + k + 1);
                if ((pb - pa).Cross(pc - pa).Dot(@out) >= 0L)
                {
                    b.Triangle(first, first + k, first + k + 1);
                }
                else
                {
                    b.Triangle(first, first + k + 1, first + k);
                }
            }
        }
        if (!coarse)
        {
            // Muñones de ramas rotas.
            long stubs = 2 + Rng.NextInt(2L);
            for (long k = 0; k < stubs; k++)
            {
                double t = 0.2 + 0.6 * Rng.NextDouble();
                double a = (Rng.NextDouble() - 0.5) * System.Math.PI * 1.2;
                var d = Vector3.Create(0.3, System.Math.Cos(a), System.Math.Sin(a));
                d.Normalize();
                var p = axis(t);
                _tube(b, p, rad * 0.35, p + (d * (rad * (1.4 + Rng.NextDouble()))), rad * 0.15, 4L);
            }
        }
        // Musgo encima: matas de hojas (con la luz de las copas).
        long moss = coarse ? 2L : 4L;
        for (long k = 0; k < moss; k++)
        {
            double t = ((k + 0.5) / moss) + (Rng.NextDouble() - 0.5) * 0.15;
            var p = axis(t) + Vector3.Create(0.0, radius(t) * 0.85, 0.0);
            double size = S.Card * (coarse ? 1.3 : 0.8 + 0.4 * Rng.NextDouble());
            _card(b, p, Vector3.Create(0.0, 1.0, 0.0) + (_randomDir() * 0.3), size * 1.3, size, LeafShape.Cluster, along: Vector3.Create(1.0, 0.0, 0.0));
        }
        return b.Build();
    }

    /// <summary>El campo de las masas de la copa: &lt; 0 adentro.</summary>
    public double _field(double x, double y, double z)
    {
        double d = 1e9;
        double k = System.Math.Min(0.35, System.Math.Max(S.Blob, 0.05) * 0.3);
        foreach (var b in _blobs)
        {
            double qx = (x - b.C.X) / b.R.X;
            double qy = (y - b.C.Y) / b.R.Y;
            double qz = (z - b.C.Z) / b.R.Z;
            double m = System.Math.Min(b.R.X, System.Math.Min(b.R.Y, b.R.Z));
            double e = (System.Math.Sqrt(qx * qx + qy * qy + qz * qz) - 1L) * m;
            if (e - d > k)
            {
                continue;
            }
            double h = D.Clamp((double)(0.5 + ((0.5 * (d - e)) / k)), 0.0, 1.0);
            d = d * (1L - h) + e * h - k * h * (1L - h);
        }
        return d;
    }

    /// <summary>
    /// Normal "esférica" de la copa en [p]: la del elipsoide que la envuelve.
    /// Todas las tarjetas se iluminan como una sola masa (de ahí el degradado
    /// de la referencia: arriba y al sol amarillo, abajo azulado).
    /// </summary>
    public Vector3 _sphereNormal(Vector3 p)
    {
        var c = S.CrownCenter;
        var r = S.CrownRadii;
        var n = Vector3.Create((p.X - c.X) / (r.X * r.X), (p.Y - c.Y) / (r.Y * r.Y), (p.Z - c.Z) / (r.Z * r.Z));
        if (n.Length2 < 1e-10)
        {
            return Vector3.Create(0.0, 1.0, 0.0);
        }
        n.Normalize();
        return n;
    }

    /// <summary>
    /// Una tarjeta de hojas de doble cara centrada en [p], que mira hacia
    /// [face], con medio largo [hx] (a lo largo de [along], si se da) y
    /// medio ancho [hy]; recorte [shape].
    ///
    /// Luz (§16): con [mass], la normal es 60 % la de esa masa y 40 % la de
    /// la copa (cada masa redondeada, el árbol entero como un todo); con
    /// [lightN] (los pisos del pino), 55 % esa y 45 % la de la copa.
    /// [local]: dónde queda dentro de su masa o piso (0 abajo, 1 arriba).
    /// </summary>
    public void _card(MeshBuilder b, Vector3 p, Vector3 face, double hx, double hy, long shape, Vector3 along = null, Blob mass = null, Vector3 lightN = null, double? local = default)
    {
        face = face.Normalized();
        Vector3 right = default;
        if (along is not null)
        {
            right = (along - (face * along.Dot(face)));
            if (right.Length2 < 1e-8)
            {
                right = PlantGeneratorLib.TangentTo(face);
            }
            right.Normalize();
        }
        else
        {
            var t = PlantGeneratorLib.TangentTo(face);
            double roll = Rng.NextDouble() * 2L * System.Math.PI;
            right = (t * System.Math.Cos(roll)) + (face.Cross(t) * System.Math.Sin(roll));
        }
        var up = face.Cross(right);
        up.Normalize();
        long seed = Rng.NextInt(MeshArraysLib2.LeafSeeds);
        var color = _leafColor(p, mass: mass, local: local);
        bool ownMass = (mass is not null) && (!mass.Core) && (!mass.Curtain);
        Vector3 baseNormal(Vector3 q)
        {
            var crown = _sphereNormal(q);
            // §18: cada racimo con su propia luz (arriba claro, abajo oscuro):
            // así la copa se lee por grupos y no como una sola masa.
            if (ownMass)
            {
                // §24.3: en las matas manda la cúpula entera (luz que envuelve).
                double own = Kind.IsTree ? 0.75 : 0.1;
                var o20_ = ((mass.NormalAt(q) * own) + (crown * (1L - own)));
                o20_.Normalize();
                return o20_;
            }
            if (lightN is not null)
            {
                var o21_ = ((lightN * 0.55) + (crown * 0.45));
                o21_.Normalize();
                return o21_;
            }
            return crown;
        }
        long first = b.VertexCount;
        foreach (var it22_ in DartList<(double, double)>.Unmodifiable(new (double, double)[]
        {
            (-1.0, -1.0),
            (1.0, -1.0),
            (1.0, 1.0),
            (-1.0, 1.0),
        }))
        {
            double cx = it22_.Item1;
            double cy = it22_.Item2;
            var q = p + (right * (cx * hx)) + (up * (cy * hy));
            // La normal de la masa, algo abierta hacia la esquina: cada
            // racimo se ve redondeado.
            var n = ((baseNormal(q) * 0.85) + (((right * cx) + (up * cy)) * 0.15));
            n.Normalize();
            var (u, v) = MeshArraysLib2.LeafUv(cx, cy, shape, seed);
            b.Vertex(q, n, color, SurfaceMark.Leaves, u: u, v: v);
        }
        var o23_ = b;
        o23_.Triangle(first, first + 1, first + 2);
        o23_.Triangle(first, first + 2, first + 3);
        o23_.Triangle(first, first + 2, first + 1);
        o23_.Triangle(first, first + 3, first + 2);
    }

    /// <summary>
    /// Domos facetados de las masas (§18): un elipsoide low-poly algo más
    /// chico que la masa (los racimos quedan en su borde), con la luz de la
    /// masa (arriba claro, abajo oscuro, borde neto) y caras planas a la
    /// vista. Hoja con el uv en el centro del racimo (el recorte no lo toca).
    /// Tapa los huecos sin tarjetas de más y le da sombra a lo de abajo.
    /// </summary>
    public MeshArraysOfMeshArrays _massShells(bool coarse)
    {
        var b = new MeshBuilder();
        // Lejos (LOD1): 2 anillos de 5 lados (20 triángulos). Con uno solo
        // (bipirámide) se leía como rombos o platillos. Las matas, de cerca,
        // con 6 lados (son chicas).
        var (u, v) = MeshArraysLib2.LeafUv(0.0, 0.0, LeafShape.Cluster, 0L);
        long curtains = 0;
        foreach (var bl in _blobs)
        {
            // Lejos, las matas sueltas del borde solo con sus racimos.
            if (coarse && bl.Loose)
            {
                continue;
            }
            // Las cortinas del sauce (§22), más simples: son muchas y angostas.
            // Lejos, una de cada dos y de 4 lados (gruesas, se leen igual).
            if (bl.Curtain && coarse && D.IsOdd((curtains++)))
            {
                continue;
            }
            // §25: de cerca cada masa (y cada lóbulo de la mata) es una
            // **nube de racimos**: bolitas facetadas chicas sobre su cara de
            // afuera, con un domo interior más chico detrás. La masa se lee
            // abollonada (coliflor), no como una pelota lisa.
            bool puffs = Kind.IsTree && (!coarse) && (!bl.Curtain) && (!bl.Core);
            if (puffs)
            {
                _puffs(b, bl, u, v);
            }
            // §25: la mata es un domo compacto (boj podado): una sola cáscara
            // redonda; los lóbulos solo reparten las hojitas, sin domo propio.
            bool mainBush = (!Kind.IsTree) && D.Identical(bl, ((Blob)(object)_blobs.First));
            if ((!Kind.IsTree) && (!coarse) && (!mainBush))
            {
                continue;
            }
            long rings = (bl.Curtain && coarse) ? 2L : (puffs ? 3L : (((!Kind.IsTree) && (!coarse)) ? 5L : (((!coarse) && (!bl.Curtain)) ? 4L : 3L)));
            // §24.3: las matas, más redondas (4 × 8; antes 3 × 6).
            bool bushy = (!Kind.IsTree) && (!coarse);
            long segs = bl.Curtain ? (coarse ? 4L : 6L) : (coarse ? 5L : (puffs ? 6L : (bushy ? 10L : (Kind.IsTree ? 8L : 6L))));
            double k = bl.Core ? 0.9 : (bl.Curtain ? 0.85 : (puffs ? 0.66 : (bushy ? 0.72 : 0.78)));
            var r = bl.R * k;
            if (bl.Curtain && coarse)
            {
                r.X *= 1.35;
                r.Z *= 1.35;
            }
            double turn = Rng.NextDouble() * System.Math.PI;
            DartList<long> idx = new DartList<long>();
            long top = b.Vertex(bl.C + Vector3.Create(0.0, r.Y, 0.0), _shellNormal(bl, Vector3.Create(0.0, 1.0, 0.0)), _leafColor(bl.C + Vector3.Create(0.0, r.Y, 0.0), mass: bl), SurfaceMark.Leaves, u: u, v: v);
            for (long i = 1; i < rings; i++)
            {
                double th = (System.Math.PI * i) / rings;
                for (long j = 0; j < segs; j++)
                {
                    double ph = turn + ((2L * System.Math.PI * (j + 0.5 * (D.Mod(i, 2)))) / segs);
                    // Algo de abolladura: facetas desparejas, no una pelota.
                    double w = 0.88 + 0.24 * Rng.NextDouble();
                    var d = Vector3.Create(System.Math.Sin(th) * System.Math.Cos(ph), System.Math.Cos(th), System.Math.Sin(th) * System.Math.Sin(ph));
                    // Cortina de sauce (§22): gota al revés, ancha arriba (pegada a
                    // la rama) y angosta abajo.
                    double taper = bl.Curtain ? 0.35 + ((0.65 * (1L + d.Y)) / 2L) : 1.0;
                    var p = bl.C + (Vector3.Create(d.X * r.X * taper, d.Y * r.Y, d.Z * r.Z * taper) * w);
                    idx.Add(b.Vertex(p, _shellNormal(bl, d), _leafColor(p, mass: bl), SurfaceMark.Leaves, u: u, v: v));
                }
            }
            long bot = b.Vertex(bl.C - Vector3.Create(0.0, r.Y, 0.0), _shellNormal(bl, Vector3.Create(0.0, -1.0, 0.0)), _leafColor(bl.C - Vector3.Create(0.0, r.Y, 0.0), mass: bl), SurfaceMark.Leaves, u: u, v: v);
            long at(long i, long j)
            {
                return idx[(i - 1) * segs + (D.Mod(j, segs))];
            }
            for (long j = 0; j < segs; j++)
            {
                b.Triangle(top, at(1L, j + 1), at(1L, j));
                b.Triangle(bot, at(rings - 1, j), at(rings - 1, j + 1));
                for (long i = 1; i < rings - 1; i++)
                {
                    b.Triangle(at(i, j), at(i, j + 1), at(i + 1, j + 1));
                    b.Triangle(at(i, j), at(i + 1, j + 1), at(i + 1, j));
                }
            }
        }
        return b.Build();
    }

    /// <summary>
    /// Racimos tipo nube de la masa [bl] (§25): bolitas facetadas (2
    /// anillos de 6, 24 triángulos) sobre su cara de afuera y de arriba.
    /// Luz: 35 % la de la bolita, 35 % la de la masa y 30 % la de la copa
    /// (envuelve, abollonada); abajo de cada bolita, más oscuro (oclusión).
    /// </summary>
    public void _puffs(MeshBuilder b, Blob bl, double u, double v)
    {
        bool tree = Kind.IsTree;
        long n = tree ? (bl.Loose ? 2L : 4L) : (D.Identical(bl, ((Blob)(object)_blobs.First)) ? 7L : 2L);
        var r = bl.R;
        double rad = System.Math.Min(r.X, System.Math.Min(r.Y, r.Z)) * (tree ? 0.55 : 0.5);
        var cc = S.CrownCenter;
        for (long k = 0; k < n; k++)
        {
            // Hacia afuera de la copa y hacia arriba.
            Vector3 d = default;
            long tries = 0;
            do
            {
                d = _randomDir();
                var away = (bl.C - cc);
                away.Y = 0.0;
                if (away.Length2 > 1e-6)
                {
                    away.Normalize();
                }
                if (d.Y > (-0.15) && d.Dot(away) > (-0.35))
                {
                    break;
                }
            }
            while ((++tries) < 12);
            var pc = bl.C + (Vector3.Create(d.X * r.X, d.Y * r.Y, d.Z * r.Z) * 0.72);
            double pr = rad * (0.82 + 0.36 * Rng.NextDouble());
            double turn = Rng.NextDouble() * System.Math.PI;
            long put(Vector3 dir)
            {
                var p = pc + (dir * pr);
                var nrm = ((dir * 0.35) + (bl.NormalAt(p) * 0.35) + (_sphereNormal(p) * 0.3));
                nrm.Normalize();
                double ao = 0.72 + ((0.28 * (dir.Y + 1L)) / 2L);
                return b.Vertex(p, nrm, _leafColor(p, mass: bl) * ao, SurfaceMark.Leaves, u: u, v: v);
            }
            long top = put(Vector3.Create(0.0, 1.0, 0.0));
            DartList<DartList<long>> ring = new DartList<DartList<long>>();
            for (long iLoop = 1; iLoop <= 2; iLoop++)
            {
                long i = iLoop;
                double th = (System.Math.PI * i) / 3L;
                ring.Add(D.Build(new DartList<long>(), l24_ =>
                {
                    for (long jLoop = 0; jLoop < 6; jLoop++)
                    {
                        long j = jLoop;
                        l24_.Add(put(((System.Func<Vector3>)(() =>
                        {
                            double ph = turn + ((2L * System.Math.PI * (j + 0.5 * i)) / 6L);
                            double w = 0.9 + 0.2 * Rng.NextDouble();
                            return Vector3.Create(System.Math.Sin(th) * System.Math.Cos(ph) * w, System.Math.Cos(th), System.Math.Sin(th) * System.Math.Sin(ph) * w);
                        }))()));
                    }
                }));
            }
            long bot = put(Vector3.Create(0.0, -1.0, 0.0));
            for (long j = 0; j < 6; j++)
            {
                long j1 = D.Mod((j + 1), 6);
                var o25_ = b;
                o25_.Triangle(top, ring[0][j1], ring[0][j]);
                o25_.Triangle(ring[0][j], ring[0][j1], ring[1][j1]);
                o25_.Triangle(ring[0][j], ring[1][j1], ring[1][j]);
                o25_.Triangle(bot, ring[1][j], ring[1][j1]);
            }
        }
    }

    /// <summary>La normal de la luz de un domo en la dirección [d] de su masa.</summary>
    public Vector3 _shellNormal(Blob bl, Vector3 d)
    {
        var q = bl.C + Vector3.Create(d.X * bl.R.X, d.Y * bl.R.Y, d.Z * bl.R.Z);
        if (bl.Core)
        {
            return _sphereNormal(q);
        }
        // §24.3: la mata, con la luz de la cúpula entera (envuelve, sin
        // bloques); un 30 % la de su lóbulo (abollada).
        if (!Kind.IsTree)
        {
            // §25: normal de esfera (la cúpula entera): luz suave, arriba clara.
            return _sphereNormal(q);
        }
        var o26_ = ((bl.NormalAt(q) * 0.75) + (_sphereNormal(q) * 0.25));
        o26_.Normalize();
        return o26_;
    }

    /// <summary>
    /// Copa de hoja ancha (o mata): [count] racimos de medio lado [size]
    /// sobre la superficie de las masas (el núcleo, pocos).
    /// </summary>
    public MeshArraysOfMeshArrays _clusterCards(long count, double size, long shape = 0)
    {
        var b = new MeshBuilder();
        if (_blobs.IsEmpty)
        {
            return b.Build();
        }
        var weights = D.Build(new DartList<double>(), l27_ =>
        {
            foreach (var bl in _blobs)
            {
                l27_.Add((bl.R.X * bl.R.Z + bl.R.Y * bl.R.X) * (bl.Core ? (double)(0.3) : (double)(1L)));
            }
        });
        double total = weights.Fold(0.0, (double a, double w) => a + w);
        long placed = 0;
        for (long tries = 0; placed < count && tries < count * 30; tries++)
        {
            double pick = Rng.NextDouble() * total;
            long bi = 0;
            while (bi < _blobs.Length - 1 && pick > weights[bi])
            {
                pick -= weights[bi];
                bi++;
            }
            var bl = _blobs[bi];
            var dir = _randomDir();
            // Sobre el domo (§18), algo afuera: el borde dentado.
            double depth = 0.8 + 0.22 * Rng.NextDouble();
            var p = bl.C + (Vector3.Create(dir.X * bl.R.X, dir.Y * bl.R.Y, dir.Z * bl.R.Z) * depth);
            // Lo muy hondo no se ve: mejor gastar la tarjeta en el borde.
            if (_field(p.X, p.Y, p.Z) < (-size) * 0.6)
            {
                continue;
            }
            if (bl.Curtain)
            {
                // Cortina de sauce (§22): racimos sobre su volumen, de frente
                // hacia afuera y algo largos hacia abajo (no tiras de papel).
                var q = p - bl.C;
                var face = Vector3.Create(q.X, q.Y * 0.3, q.Z);
                if (face.Length2 < 1e-6)
                {
                    face.SetValues(1.0, 0.0, 0.0);
                }
                face.Normalize();
                double k = 0.75 + 0.35 * Rng.NextDouble();
                _card(b, p, face + (_randomDir() * 0.25), size * k * 1.15, size * k * 0.8, LeafShape.Cluster, along: Vector3.Create(0.0, -1.0, 0.0), mass: bl);
            }
            else
            {
                // Mira hacia afuera de su masa, con un giro al azar.
                // §18: poco giro, casi de frente hacia afuera (como escamas). Con
                // giros grandes muchas quedaban de canto: astillas largas y ruido.
                var face = (bl.Core ? _sphereNormal(p) : bl.NormalAt(p)) + (_randomDir() * 0.35);
                double k = 0.8 + 0.4 * Rng.NextDouble();
                if (shape == LeafShape.Rosette)
                {
                    // §25: claroscuro por hoja: cada roseta con su luz (la de arriba
                    // clara, la de abajo honda) y un degradé fuerte de arriba abajo.
                    var c = S.CrownCenter;
                    var r = S.CrownRadii;
                    double hy = D.Clamp((double)((p.Y - (c.Y - r.Y)) / (2L * r.Y)), 0.0, 1.0);
                    _card(b, p, face, size * k, size * k, shape, lightN: face.Normalized(), local: D.Clamp((double)(hy * 1.2 - 0.15 + 0.2 * Rng.NextDouble()), 0.0, 1.0));
                }
                else
                {
                    _card(b, p, face, size * k, size * k, shape, mass: bl);
                }
            }
            placed++;
        }
        return b.Build();
    }

    /// <summary>
    /// Pino de planos (`vegetacion_matematica.md` §3.11, etapa 3): cada
    /// rama es una **fronda del atlas** en un plano que sigue su caída y
    /// se pliega en «V» por el tallo. Las frondas de un piso se enciman y
    /// los pisos también: de lejos, placas macizas que cuelgan.
    ///
    /// Dos caras gemelas por plano (la GPU descarta la de atrás): la de
    /// arriba con la luz del cono y la de abajo verde azulado oscuro.
    /// [coarse] (LOD1): las mismas frondas, con la misma silueta y masa
    /// que el LOD0 (con la mitad se veía ralo y con huecos); cada una en un
    /// hexágono de orillas caídas (8 triángulos en vez de ~17).
    /// </summary>
    public MeshArraysOfMeshArrays _pineFronds(bool coarse)
    {
        var b = new MeshBuilder();
        var atlas = PlantGeneratorLib.OakClumpAtlas;
        var upY = Vector3.Create(0.0, 1.0, 0.0);
        double h = S.Height;
        long lastTier = -1;
        long inTier = 0;
        foreach (var it28_ in _pineBranches)
        {
            var @base = it28_.Item1;
            var tip = it28_.Item3;
            long tier = it28_.Item5;
            long variant = Rng.NextInt(atlas.FrondVariants);
            inTier = (tier == lastTier) ? inTier + 1 : 0L;
            lastTier = tier;
            // LOD1 (§3.11, rendimiento): una fronda de cada dos, más ancha y
            // larga, para la misma masa con la mitad del relleno.
            bool thin = coarse && _pineLod1Half;
            if (thin && D.IsOdd(inTier))
            {
                continue;
            }
            double jitter = 0.92 + 0.16 * Rng.NextDouble();
            var d = tip - @base;
            var @out = Vector3.Create(d.X, 0.0, d.Z);
            double len = @out.Length;
            if (len < 1e-4)
            {
                continue;
            }
            @out.Scale(1L / len);
            // Caen la mitad que la rama del esqueleto (la de las plumas viejas):
            // placas que bajan ~25°, no cortinas.
            _frondCard(b, atlas, variant, @base, @out, len * (thin ? 1.15 : 1.1), (@base.Y - tip.Y) * 0.75, width: thin ? 1.25 : 0.85, tone: jitter * (0.9 + ((0.2 * @base.Y) / h)), coarse: coarse);
        }
        // La punta: dos pisos chicos más caídos hasta la cima y un pico de
        // dos frondas cruzadas, paradas.
        Vector3 top = (_pineTrunkTop >= 0) ? _at(_pineTrunkTop) : Vector3.Create(0.0, 0.9 * h, 0.0);
        if (_pineTierLevels.IsNotEmpty)
        {
            var (y0, r0, _) = (((double, double, long))(object)_pineTierLevels.Last);
            double y1 = top.Y;
            const long levels = 2;
            for (long k = 1; k <= levels; k++)
            {
                double f = (double)k / (levels + 1);
                double len = r0 * (1L - f * 0.7) * 0.85;
                double turn2 = Rng.NextDouble() * 2L * System.Math.PI;
                var at = Vector3.Create(top.X, y0 + (y1 - y0) * f, top.Z);
                const long m = 4;
                for (long j = 0; j < m; j++)
                {
                    double a = turn2 + ((j * 2 * System.Math.PI) / m);
                    _frondCard(b, atlas, Rng.NextInt(atlas.FrondVariants), at, Vector3.Create(System.Math.Cos(a), 0.0, System.Math.Sin(a)), len, len * 0.5, width: 0.85, tone: 1.08, coarse: coarse);
                }
            }
            double spike = 0.1 * h;
            double turn = Rng.NextDouble() * System.Math.PI;
            for (long j = 0; j < 2; j++)
            {
                double a = turn + ((j * System.Math.PI) / 2L);
                _frondCard(b, atlas, Rng.NextInt(atlas.FrondVariants), top - (upY * (spike * 0.4)), upY, spike, 0.0, width: 0.5, tone: 1.1, side: Vector3.Create(System.Math.Cos(a), 0.0, System.Math.Sin(a)), coarse: coarse, lightBack: true);
            }
        }
        return b.Build();
    }

    /// <summary>
    /// Pino facetado (§3.16, etapa 1): cada fronda de la falda son 2
    /// placas facetadas (bipirámides hexagonales estiradas a lo largo de la
    /// rama, anchas y finas: una hoja con nervio) que bajan como la fronda de §3.11: la misma
    /// silueta, los mismos pisos encimados y el verde hondo. Sin textura ni
    /// recorte; cada placa se mece entera. La punta: pisos chicos y un pico
    /// parado. LOD1: las mismas frondas con una placa ancha cada una
    /// (antiprisma), una de cada dos por piso más grandes, como el LOD1 de
    /// frondas.
    /// </summary>
    public MeshArraysOfMeshArrays _pineFacets(bool coarse)
    {
        var b = new MeshBuilder();
        var upY = Vector3.Create(0.0, 1.0, 0.0);
        double h = S.Height;
        // Verde hondo (el dueño pidió el pino oscuro): el sol del juego aclara
        // mucho más que el render aislado con el que se eligió el color.
        var dark = Vector3.Create(0.028, 0.09, 0.05);
        var light = Vector3.Create(0.085, 0.215, 0.095);
        var center = S.CrownCenter;
        var radii = S.CrownRadii;
        // Una placa de [len] × [wide] × [thick] (medios) centrada en [at], con
        // su largo hacia [along]; [tone] 0..1 de oscuro a claro.
        void plate(Vector3 at, Vector3 along, double len, double wide, double thick, double tone)
        {
            var x = along.Normalized();
            var z = x.Cross(upY);
            if (z.Length2 < 1e-6)
            {
                z = Vector3.Create(1.0, 0.0, 0.0);
            }
            z.Normalize();
            var y = z.Cross(x);
            y.Normalize();
            DartList<Vector3> pts = coarse ? TreeGeometryLib.FacetAntiprism : TreeGeometryLib.FacetBipyramid;
            var local = D.Build(new DartList<Vector3>(), l29_ =>
            {
                foreach (var v in pts)
                {
                    l29_.Add(((System.Func<Vector3>)(() =>
                    {
                        double w = coarse ? 1.0 : 0.88 + 0.24 * Rng.NextDouble();
                        // El antiprisma tiene el alto en y: tapas arriba y abajo.
                        return ((x * (v.X * len)) + (y * (v.Y * thick)) + (z * (v.Z * wide))) * w;
                    }))());
                }
            });
            double warm = Rng.NextDouble() * 2L - 1L;
            var tint = Vector3.Create(1L + 0.08 * warm, 1.0, 1L - 0.1 * warm);
            var col = (dark + ((light - dark) * D.Clamp((double)tone, 0.0, 1.0)));
            col.Multiply(tint);
            double hRel = D.Clamp((double)(at.Y / h), 0.0, 1.0);
            TreeGeometryLib.AddFacetPiece(b, at, local, coarse ? TreeGeometryLib.FacetAntiprismFaces : TreeGeometryLib.FacetBipyramidFaces, phase: Rng.NextDouble(), weight: 0.4 + 0.6 * hRel, vertex: (Vector3 q, Vector3 own) =>
            {
                // La luz del cono (afuera y arriba) mezclada con la de la placa.
                var cq = Vector3.Create((q.X - center.X) / (radii.X * radii.X), 0.55 / radii.Y, (q.Z - center.Z) / (radii.Z * radii.Z));
                Vector3 cone = (cq.Length2 > 1e-12) ? cq.Normalized() : upY;
                var n = ((own * 0.4) + (cone * 0.6));
                n.Normalize();
                // La cara de abajo de la placa, verde azulado más oscuro.
                double under = (own.Dot(y) < 0L) ? 0.72 : 1.0;
                return (n, col * under);
            });
        }
        // Una fronda: de [origin] hacia [axis], largo [len], cae [drop] en la
        // punta (parábola), como `_frondCard`.
        void frond(Vector3 origin, Vector3 axis, double len, double drop, double width, double tone)
        {
            var a = axis.Normalized();
            Vector3 at(double t)
            {
                return origin + (a * (len * t)) - (upY * (drop * t * t));
            }
            Vector3 slope(double t)
            {
                return (a * len) - (upY * (2L * drop * t));
            }
            if (coarse)
            {
                plate(at(0.52), slope(0.52), len * 0.55, len * width * 0.42, len * 0.07, tone);
                return;
            }
            // Dos placas encimadas: la de adentro ancha, la de la punta angosta.
            var ts = DartList<double>.Unmodifiable(new double[] { 0.34, 0.74 });
            var ls = DartList<double>.Unmodifiable(new double[] { 0.36, 0.3 });
            var ws = DartList<double>.Unmodifiable(new double[] { 0.4, 0.3 });
            for (long k = 0; k < 2; k++)
            {
                plate(at(ts[k]), slope(ts[k]), len * ls[k], len * width * ws[k], len * 0.07, tone + 0.08 * k);
            }
        }
        long lastTier = -1;
        long inTier = 0;
        foreach (var it30_ in _pineBranches)
        {
            var @base = it30_.Item1;
            var tip = it30_.Item3;
            long tier = it30_.Item5;
            inTier = (tier == lastTier) ? inTier + 1 : 0L;
            lastTier = tier;
            bool thin = coarse && _pineLod1Half;
            if (thin && D.IsOdd(inTier))
            {
                continue;
            }
            double jitter = 0.92 + 0.16 * Rng.NextDouble();
            var d = tip - @base;
            var @out = Vector3.Create(d.X, 0.0, d.Z);
            double len = @out.Length;
            if (len < 1e-4)
            {
                continue;
            }
            @out.Scale(1L / len);
            double hRel = @base.Y / h;
            frond(@base, @out, len * (thin ? 1.15 : 1.1), (@base.Y - tip.Y) * 0.75, width: thin ? 1.25 : 0.85, tone: (0.25 + 0.45 * hRel) * jitter);
        }
        // La punta: dos pisos chicos más caídos y un pico parado.
        Vector3 top = (_pineTrunkTop >= 0) ? _at(_pineTrunkTop) : Vector3.Create(0.0, 0.9 * h, 0.0);
        if (_pineTierLevels.IsNotEmpty)
        {
            var (y0, r0, _) = (((double, double, long))(object)_pineTierLevels.Last);
            double y1 = top.Y;
            const long levels = 2;
            for (long k = 1; k <= levels; k++)
            {
                double f = (double)k / (levels + 1);
                double len = r0 * (1L - f * 0.7) * 0.85;
                double turn = Rng.NextDouble() * 2L * System.Math.PI;
                var at = Vector3.Create(top.X, y0 + (y1 - y0) * f, top.Z);
                const long m = 4;
                for (long j = 0; j < m; j++)
                {
                    if (coarse && D.IsOdd(j))
                    {
                        continue;
                    }
                    double a = turn + ((j * 2 * System.Math.PI) / m);
                    frond(at, Vector3.Create(System.Math.Cos(a), 0.0, System.Math.Sin(a)), len, len * 0.5, width: coarse ? 1.25 : 0.85, tone: 0.8);
                }
            }
            double spike = 0.1 * h;
            plate(top + (upY * (spike * 0.1)), upY, spike * 0.55, spike * 0.16, spike * 0.16, 0.85);
        }
        return b.Build();
    }

    DartList<(Vector3 A, Vector3 B)> _drawn;

    /// <summary>Los tramos de rama que se dibujan de cerca: de ahí salen los ramitos.</summary>
    DartList<(Vector3 A, Vector3 B)> _woodDrawn()
    {
        if (_drawn is not null) return _drawn;
        _drawn = new DartList<(Vector3 A, Vector3 B)>();
        var order = new List<long>();
        for (long i = 1; i < _count; i++) if (_parent[i] >= 0 && _radius[i] >= S.MinBranch) order.Add(i);
        order.Sort((x, y) => _radius[y].CompareTo(_radius[x]));
        foreach (var i in order.GetRange(0, System.Math.Min(order.Count, (int)S.MaxBranches))) _drawn.Add((_at(_parent[i]), _at(i)));
        return _drawn;
    }

    public DartList<PlantGeneratorFacet> _crownPieces()
    {
        var c = S.CrownCenter;
        var r = S.CrownRadii;
        bool birch = Kind == PlantKind.Birch;
        // Verdes de la especie, más claros (como el roble facetado).
        var lo = S.Dark + ((S.Light - S.Dark) * 0.3);
        var hi = (S.Light * 1.3);
        hi.Clamp(new Vector3(default(Vector3.CtorZero)), Vector3.All(1.0));
        DartList<PlantGeneratorFacet> @out = new DartList<PlantGeneratorFacet>();
        var ico = TreeGeometryLib.FacetIcosahedron();
        PlantGeneratorFacet piece(Vector3 at, Vector3 size, double tone, double weight, bool curtain = false, long step = 0)
        {
            var yaw = Matrix3.RotationY(Rng.NextDouble() * 2L * System.Math.PI);
            // Las cortinas, husos (bipirámide parada, 12 caras).
            var fine = D.Build(new DartList<Vector3>(), l31_ =>
            {
                foreach (var v in curtain ? TreeGeometryLib.FacetBipyramid : ico)
                {
                    l31_.Add(D.As<Vector3>(yaw * (Vector3.Create(v.X * size.X, v.Y * size.Y, v.Z * size.Z) * (0.86 + 0.28 * Rng.NextDouble()))));
                }
            });
            var coarse = D.Build(new DartList<Vector3>(), l32_ =>
            {
                foreach (var v in TreeGeometryLib.FacetAntiprism)
                {
                    l32_.Add(yaw.Transformed(Vector3.Create(v.X * size.X, v.Y * size.Y, v.Z * size.Z)) * 1.18);
                }
            });
            double warm = Rng.NextDouble() * 2L - 1L;
            var tint = Vector3.Create(1L + 0.12 * warm, 1L + 0.04 * Rng.NextDouble(), 1L - 0.18 * warm);
            var col = (lo + ((hi - lo) * D.Clamp((double)tone, 0.0, 1.0)));
            col.Multiply(tint);
            return new PlantGeneratorFacet(at, fine, coarse, col, Rng.NextDouble(), D.Clamp((double)weight, 0.0, 1.0), curtain: curtain, step: step);
        }
        void strand(Vector3 top, double len, double width, Vector3 outward, double tone)
        {
            double warm = Rng.NextDouble() * 2L - 1L;
            var tint = Vector3.Create(1L + 0.1 * warm, 1.0, 1L - 0.14 * warm);
            _facetStrands.Add(new Strand(top, len, width, outward, D.Also((lo + ((hi - lo) * D.Clamp((double)tone, 0.0, 1.0))), o33_ => { o33_.Multiply(tint); }), Rng.NextDouble(), Rng.NextDouble() * System.Math.PI));
        }
        foreach (var bl in _blobs)
        {
            if (bl.Core)
            {
                continue;
            }
            if (bl.Curtain)
            {
                // Sauce (§22): la cortina, dos tiras lado a lado desde arriba de
                // la masa hasta abajo.
                double h2 = D.Clamp((double)((bl.C.Y - (c.Y - r.Y)) / (2L * r.Y)), 0.0, 1.0);
                var flat2 = Vector3.Create(bl.C.X - c.X, 0.0, bl.C.Z - c.Z);
                Vector3 out0 = (flat2.Length2 > 1e-6) ? flat2.Normalized() : Vector3.Create(1.0, 0.0, 0.0);
                var side = Vector3.Create(-out0.Z, 0.0, out0.X);
                foreach (double k in DartList<double>.Unmodifiable(new double[] { -1.0, 1.0 }))
                {
                    strand(bl.C + Vector3.Create(0.0, bl.R.Y, 0.0) + (side * (k * bl.R.X * 0.35)), 2L * bl.R.Y * (0.9 + 0.2 * Rng.NextDouble()), bl.R.X * 0.42, out0, 0.25 + 0.3 * h2 + 0.15 * Rng.NextDouble());
                }
                continue;
            }
            double h = D.Clamp((double)((bl.C.Y - (c.Y - r.Y)) / (2L * r.Y)), 0.0, 1.0);
            var flat = Vector3.Create(bl.C.X - c.X, 0.0, bl.C.Z - c.Z);
            var facing = (((flat.Length2 > 1e-6) ? flat.Normalized() : new Vector3(default(Vector3.CtorZero))) + Vector3.Create(0.0, 0.6, 0.0));
            facing.Normalize();
            double mean = (bl.R.X + bl.R.Y + bl.R.Z) / 3L;
            // El abedul, ralo: menos piezas y más chicas.
            long n = bl.Loose ? (birch ? 4L : 3L) : ((long)(Kind switch
            {
                var c34_ when c34_ == PlantKind.Birch => 9L,
                var c35_ when c35_ == PlantKind.Willow => 5L,
                _ => 8L,
            }));
            double size = mean * (birch ? 0.33 : 0.36);
            var dirs = D.Build(new DartList<Vector3>(), l37_ =>
            {
                foreach (var d in ClusterGeometryLib.FibonacciSphere(n * 2))
                {
                    if (d.Dot(facing) > (-0.3))
                    {
                        l37_.Add(d);
                    }
                }
            });
            dirs.Sort((Vector3 a, Vector3 b) => D.Compare(b.Dot(facing), a.Dot(facing)));
            var turn = Matrix3.RotationY(Rng.NextDouble() * 2L * System.Math.PI);
            foreach (var d0 in dirs.Take(n))
            {
                var d = turn.Transformed(d0);
                d.Normalize();
                double o = D.Clamp((double)(d.Dot(facing) * 0.5 + 0.5), 0.0, 1.0);
                var at = bl.C + (Vector3.Create(d.X * bl.R.X, d.Y * bl.R.Y, d.Z * bl.R.Z) * (0.62 + 0.16 * Rng.NextDouble()));
                double sz = size * (0.8 + 0.4 * Rng.NextDouble());
                @out.Add(piece(at, Vector3.Create(sz, sz * 0.75, sz), 0.15 + 0.35 * h + 0.35 * o + 0.25 * (Rng.NextDouble() - 0.5), (0.5 + 0.5 * o) * (0.6 + 0.4 * h)));
                // Sauce: del borde de la copa cuelgan tiras, así cae por todos
                // lados y no solo donde hay cortina.
                if ((Kind == PlantKind.Willow) && (!bl.Loose) && d.Y < 0.35 && Rng.NextDouble() < 0.6)
                {
                    double len = (at.Y - S.Height * 0.25) * (0.45 + 0.3 * Rng.NextDouble());
                    if (len > 0.5)
                    {
                        var o2 = Vector3.Create(d.X, 0.0, d.Z);
                        strand(at - Vector3.Create(0.0, sz * 0.35, 0.0), len, sz * 0.4, (o2.Length2 > 1e-6) ? o2.Normalized() : facing, 0.2 + 0.3 * h + 0.15 * Rng.NextDouble());
                    }
                }
            }
        }
        return @out;
    }

    /// <summary>
    /// Copa facetada de hoja ancha (§3.16, etapa 1 del abedul, el
    /// tallForest y el sauce): las masas de siempre ([_masses]), cada una
    /// un racimo de icosaedros chicos sobre su mitad de afuera, sin núcleo
    /// (entre pieza y pieza se ve cielo y rama); las cortinas del sauce,
    /// filas de husos que cuelgan, y del borde de la copa, hebras de 3
    /// husos (cae por todos lados). LOD1: las mismas piezas como
    /// antiprismas; la mitad más grande de las de las masas y un solo huso
    /// largo por cortina o hebra.
    /// </summary>
    public MeshArraysOfMeshArrays _crownFacets(bool coarse)
    {
        var pieces = (_facetPieces ??= _crownPieces());
        var b = new MeshBuilder();
        var c = S.CrownCenter;
        var r = S.CrownRadii;
        Vector3 crownNormal(Vector3 p)
        {
            var q = Vector3.Create((p.X - c.X) / (r.X * r.X), (p.Y - c.Y) / (r.Y * r.Y), (p.Z - c.Z) / (r.Z * r.Z));
            return (q.Length2 > 1e-12) ? q.Normalized() : Vector3.Create(0.0, 1.0, 0.0);
        }
        var kept = pieces;
        if (coarse)
        {
            var masses = D.Build(new DartList<PlantGeneratorFacet>(), l38_ =>
            {
                foreach (var p in pieces)
                {
                    if (!p.Curtain)
                    {
                        l38_.Add(p);
                    }
                }
            });
            masses.Sort((PlantGeneratorFacet a, PlantGeneratorFacet b2) => D.Compare(((Vector3)(object)b2.Fine.First).Length2, ((Vector3)(object)a.Fine.First).Length2));
            kept = D.Build(new DartList<PlantGeneratorFacet>(), l39_ =>
            {
                l39_.AddAll(masses.Take(D.Ceil((masses.Length * ((Kind == PlantKind.Birch) ? 0.65 : 0.6)))));
                foreach (var p in pieces)
                {
                    if (p.Curtain && (p.Step == 0))
                    {
                        l39_.Add(p);
                    }
                }
            });
        }
        // De lejos, una tira de cada dos (más ancha).
        for (long i = 0; i < _facetStrands.Length; i++)
        {
            if (coarse && D.IsOdd(i))
            {
                continue;
            }
            _drawStrand(b, _facetStrands[i], coarse: coarse, crownNormal: crownNormal);
        }
        foreach (var p in kept)
        {
            // De lejos, la hebra es su primer huso, más largo (el antiprisma
            // estirado se leía como caja).
            DartList<Vector3> local = coarse ? (p.Curtain ? D.Build(new DartList<Vector3>(), l40_ =>
            {
                foreach (var v in p.Fine)
                {
                    l40_.Add(Vector3.Create(v.X * 1.15, v.Y * 2.6, v.Z * 1.15));
                }
            }) : p.Coarse) : p.Fine;
            Vector3 at = (coarse && p.Curtain) ? p.At - Vector3.Create(0.0, local.Map((Vector3 v) => v.Y).Reduce(System.Math.Max) * 0.6, 0.0) : p.At;
            (Vector3, Vector3) look(Vector3 q, Vector3 own)
            {
                var n = ((own * 0.4) + (crownNormal(q) * 0.6));
                n.Normalize();
                double under = 0.86 + 0.14 * (n.Y * 0.5 + 0.5);
                return (n, p.Color * under);
            }
            if (!p.Curtain) TreeGeometryLib.AddLeafyPiece(b, at, local, p.Phase, p.Weight, TreeGeometryLib.NearestWood(_woodDrawn(), at, p.Phase), coarse, look);
            else TreeGeometryLib.AddFacetPiece(b, at, local, TreeGeometryLib.FacetBipyramidFaces, p.Phase, p.Weight, look);
        }
        return b.Build();
    }

    /// <summary>
    /// Una tira del sauce (§3.16 e2): un tubo facetado de 4 lados y 4
    /// tramos (de lejos 3 lados y 2 tramos, una de cada dos y más ancha), chato (0,55 de fondo), que cae de [_Strand.top] con algo de
    /// panza hacia afuera y se angosta hasta la punta. Sin cintura: una
    /// sola superficie continua. El peso del vaivén crece hacia abajo
    /// (0,25 → 1): la tira se dobla como cortina, no se mueve entera.
    /// </summary>
    public void _drawStrand(MeshBuilder b, Strand t, bool coarse, System.Func<Vector3, Vector3> crownNormal)
    {
        if (!coarse)
        {
            TreeGeometryLib.AddWillowStrand(b, t.Top, t.Outward, t.Len, t.Width, t.Color, t.Phase, crownNormal);
            return;
        }
        long rings = coarse ? 2L : 4L;
        long sides = coarse ? 3L : 4L;
        var up = Vector3.Create(0.0, 1.0, 0.0);
        var @out = t.Outward;
        var side = Vector3.Create(-@out.Z, 0.0, @out.X);
        DartList<DartList<long>> ids = new DartList<DartList<long>>();
        DartList<Vector3> centers = new DartList<Vector3>();
        for (long k = 0; k <= rings; k++)
        {
            double f = (double)k / rings;
            var at = t.Top - (up * (t.Len * f)) + (@out * (t.Len * 0.1 * System.Math.Sin(System.Math.PI * f * 0.7)));
            centers.Add(at);
            double w = t.Width * (1L - 0.85 * D.Pow(f, 1.3)) * (coarse ? (double)(1.5) : (double)(1L));
            DartList<long> ring = new DartList<long>();
            for (long j = 0; j < sides; j++)
            {
                double a = t.Twist + ((2L * System.Math.PI * (j + 0.5 * (D.Mod(k, 2)))) / sides);
                var radial = (side * System.Math.Cos(a)) + (@out * (System.Math.Sin(a) * 0.55));
                var q = at + (radial * w);
                var n = ((radial.Normalized() * 0.5) + (crownNormal(q) * 0.5));
                n.Normalize();
                double shade = 0.92 - 0.12 * f;
                ring.Add(b.Vertex(q, n, t.Color * shade, SurfaceMark.FacetLeaves, u: t.Phase, v: 0.25 + 0.75 * f));
            }
            ids.Add(ring);
        }
        void tri(long a, long c, long d, Vector3 mid)
        {
            var pa = b.PositionOf(a);
            var pc = b.PositionOf(c);
            var pd = b.PositionOf(d);
            bool outward = (pc - pa).Cross(pd - pa).Dot(((pa + pc + pd) / 3.0) - mid) > 0L;
            if (outward)
            {
                b.Triangle(a, c, d);
            }
            else
            {
                b.Triangle(a, d, c);
            }
        }
        for (long k = 0; k < rings; k++)
        {
            var mid = (centers[k] + centers[k + 1]) * 0.5;
            for (long j = 0; j < sides; j++)
            {
                long a0 = ids[k][j];
                long a1 = ids[k][D.Mod((j + 1), sides)];
                long b0 = ids[k + 1][j];
                long b1 = ids[k + 1][D.Mod((j + 1), sides)];
                tri(a0, a1, b0, mid);
                tri(a1, b1, b0, mid);
            }
        }
        // Tapa de arriba (dentro de la copa, pero que no quede abierta).
        for (long j = 1; j + 1 < sides; j++)
        {
            tri(ids[0][0], ids[0][j], ids[0][j + 1], centers[0] + up);
        }
    }

    /// <summary>
    /// Una fronda del atlas ([variant]) desde [origin] hacia [axis], de
    /// largo [len] (la fronda mide 1 en el atlas), cayendo [drop] en la
    /// punta (parábola) y con [width] de su ancho. El plano se pliega en
    /// «V» por el tallo (cada mitad baja 0,35 rad) y se recorta al contorno
    /// de la casilla ([FrondFrame.halves]).
    /// </summary>
    public void _frondCard(MeshBuilder b, ClumpAtlas atlas, long variant, Vector3 origin, Vector3 axis, double len, double drop, double width, double tone, Vector3 side = null, bool coarse = false, bool lightBack = false)
    {
        var upY = Vector3.Create(0.0, 1.0, 0.0);
        var a = axis.Normalized();
        // El +z de la fronda (§3.11): x × y.
        var sd = (side ?? a.Cross(upY));
        sd.Normalize();
        var u = sd.Cross(a);
        u.Normalize();
        // la cara de arriba
        const double fold = 0.35;
        double cf = System.Math.Cos(fold);
        double sf = System.Math.Sin(fold);
        (DartList<Vector2> CoarseOutline, double Cx, double Cz, DartList<DartList<(double X, double Z)>> Halves, double Span) frame = atlas.FrondFrames[variant];
        Vector3 at(double x, double z)
        {
            return origin + (a * (len * x)) - (upY * (drop * x * x)) + (sd * (z * len * width * cf)) - (u * (System.Math.Abs(z) * len * width * sf));
        }
        // Hacia dónde mira la fronda (para la luz del cono): afuera del tronco.
        var cone = ((Vector3.Create(a.X, 0.0, a.Z).Length2 > 1e-6) ? Vector3.Create(a.X, 0.0, a.Z).Normalized() : Vector3.Create(sd.X, 0.0, sd.Z).Normalized()) + (upY * 0.55);
        cone.Normalize();
        // La cara de abajo deja pasar algo de luz (§3.11, tanda del
        // 2026-12-16: era un techo oscuro): más clara y con la normal menos
        // hacia el suelo.
        var under = Vector3.Create(0.44, 0.58, 0.52);
        if (coarse && _pineHexLod1)
        {
            // Nivel simple: un hexágono por cara, con las orillas caídas. La luz
            // del pliegue la imita la normal: cada orilla se inclina a su lado.
            var outline = frame.CoarseOutline;
            var along = (a * len) - (upY * (drop * 1.0));
            var pn = along.Cross(sd);
            pn.Normalize();
            if (pn.Dot(u) < 0L)
            {
                pn = -pn;
            }
            double zMax = 1e-6;
            foreach (var q in outline)
            {
                zMax = System.Math.Max(zMax, System.Math.Abs(q.Y));
            }
            DartList<long> top = new DartList<long>();
            DartList<long> bottom = new DartList<long>();
            foreach (var q in outline)
            {
                // Las orillas bajan como la «V» (el hexágono no tiene vértice en
                // el tallo: queda una teja combada); de canto plana dejaba huecos.
                var p = at(q.X, q.Y);
                var uv = atlas.FrondUv(variant, q.X, q.Y);
                double ao = (0.55 + 0.35 * D.Clamp((double)q.X, 0.0, 1.0)) * tone;
                var side2 = sd * ((0.35 * q.Y) / zMax);
                var nTop = ((cone * 0.5) + (pn * 0.3) + (upY * 0.2) + side2);
                nTop.Normalize();
                var ct = LeafAtlasLib.PackCardUv(uv, pn);
                top.Add(b.Vertex(p, nTop, Vector3.All(ao), SurfaceMark.FrondCard, u: ct.X, v: ct.Y));
                Vector3 nBot = lightBack ? nTop : (((-pn) * 0.6) + (upY * 0.1));
                nBot.Normalize();
                var cb = LeafAtlasLib.PackCardUv(uv, -pn);
                bottom.Add(b.Vertex(p, nBot, lightBack ? Vector3.All(ao) : under * (0.75 + 0.25 * ao), SurfaceMark.FrondCard, u: cb.X, v: cb.Y));
            }
            for (long k = 1; k + 1 < outline.Length; k++)
            {
                foreach (var it41_ in DartList<(DartList<long>, bool)>.Of(new (DartList<long>, bool)[] { (top, false), (bottom, true) }))
                {
                    var v = it41_.Item1;
                    bool flip = it41_.Item2;
                    var pa = b.PositionOf(v[0]);
                    var pb = b.PositionOf(v[k]);
                    var pc = b.PositionOf(v[k + 1]);
                    bool ccw = (pb - pa).Cross(pc - pa).Dot(pn) > 0L;
                    if (ccw != flip)
                    {
                        b.Triangle(v[0], v[k], v[k + 1]);
                    }
                    else
                    {
                        b.Triangle(v[0], v[k + 1], v[k]);
                    }
                }
            }
            return;
        }
        for (long hi = 0; hi < 2; hi++)
        {
            double sign = (hi == 0) ? 1.0 : -1.0;
            // La normal del plano de esta mitad, en el medio de la fronda.
            var along = (a * len) - (upY * (drop * 1.0));
            var across = (sd * (sign * cf)) - (u * sf);
            var pn = along.Cross(across);
            pn.Normalize();
            if (pn.Dot(u) < 0L)
            {
                pn = -pn;
            }
            var outline = frame.Halves[hi];
            DartList<long> top = new DartList<long>();
            DartList<long> bottom = new DartList<long>();
            foreach ((double X, double Z) st in outline)
            {
                foreach (double zz in DartList<double>.Of(new double[] { 0.0, sign * st.Z }))
                {
                    var p = at(st.X, zz);
                    var uv = atlas.FrondUv(variant, st.X, zz);
                    // Hondo junto al tronco (lo tapa el piso de encima), claro afuera.
                    double ao = (0.55 + 0.35 * D.Clamp((double)st.X, 0.0, 1.0)) * tone;
                    var nTop = ((cone * 0.5) + (pn * 0.3) + (upY * 0.2));
                    nTop.Normalize();
                    var ct = LeafAtlasLib.PackCardUv(uv, pn);
                    top.Add(b.Vertex(p, nTop, Vector3.All(ao), SurfaceMark.FrondCard, u: ct.X, v: ct.Y));
                    // El pico (parado) tiene las dos caras al sol.
                    Vector3 nBot = lightBack ? nTop : (((-pn) * 0.6) + (upY * 0.1));
                    nBot.Normalize();
                    var cb = LeafAtlasLib.PackCardUv(uv, -pn);
                    bottom.Add(b.Vertex(p, nBot, lightBack ? Vector3.All(ao) : under * (0.75 + 0.25 * ao), SurfaceMark.FrondCard, u: cb.X, v: cb.Y));
                }
            }
            // Tiras entre puntos vecinos del contorno; en la punta y en la base
            // el borde toca el tallo y el tramo es un solo triángulo.
            void tri(DartList<long> v, long i, long j, long k, bool flip)
            {
                var pa = b.PositionOf(v[i]);
                var pb = b.PositionOf(v[j]);
                var pc = b.PositionOf(v[k]);
                var n = (pb - pa).Cross(pc - pa);
                if (n.Length2 < 1e-12)
                {
                    return;
                }
                if ((n.Dot(pn) > 0L) != flip)
                {
                    b.Triangle(v[i], v[j], v[k]);
                }
                else
                {
                    b.Triangle(v[i], v[k], v[j]);
                }
            }
            for (long k = 0; k + 1 < outline.Length; k++)
            {
                long i0 = 2 * k;
                long i1 = 2 * k + 1;
                long j0 = 2 * k + 2;
                long j1 = 2 * k + 3;
                foreach (var it42_ in DartList<(DartList<long>, bool)>.Of(new (DartList<long>, bool)[] { (top, false), (bottom, true) }))
                {
                    var v = it42_.Item1;
                    bool flip = it42_.Item2;
                    tri(v, i0, j0, j1, flip);
                    tri(v, i0, j1, i1, flip);
                }
            }
        }
    }

    /// <summary>Helecho: una fronda (o dos tarjetas) por hoja del abanico.</summary>
    public MeshArraysOfMeshArrays _fernCards(bool coarse)
    {
        var b = new MeshBuilder();
        foreach (var it43_ in _fronds)
        {
            double a = it43_.Item1;
            double lift = it43_.Item2;
            var @out = Vector3.Create(System.Math.Cos(a), 0.0, System.Math.Sin(a));
            double len = S.CrownRadii.X * 0.95;
            long parts = coarse ? 1L : 2L;
            for (long k = 0; k < parts; k++)
            {
                double t0 = (double)k / parts;
                double t1 = (double)(k + 1) / parts;
                Vector3 at(double t)
                {
                    return (@out * (len * t)) + Vector3.Create(0.0, System.Math.Sin(System.Math.PI * t * 0.85) * S.Height * lift + 0.03, 0.0);
                }
                var p0 = at(t0);
                var p1 = at(t1);
                var along = p1 - p0;
                var face = Vector3.Create(0.0, 1.0, 0.0) + (@out * 0.2);
                _card(b, (p0 + p1) * 0.5, face, along.Length * 0.55, S.Blob * (coarse ? 0.9 : 0.8), LeafShape.Frond, along: along);
            }
        }
        return b.Build();
    }

    public Vector3 _randomDir()
    {
        while (true)
        {
            var v = Vector3.Create(Rng.NextDouble() * 2L - 1L, Rng.NextDouble() * 2L - 1L, Rng.NextDouble() * 2L - 1L);
            double l = v.Length2;
            if (l > 1e-4 && l <= 1L)
            {
                v.Normalize();
                return v;
            }
        }
    }

    /// <summary>
    /// Oscuro abajo y adentro, claro arriba y afuera, con manchas (§16.1):
    /// claro arriba de cada masa (o piso) y oscuro abajo; lo hondo dentro
    /// de la copa, además, más oscuro y frío (la sombra azul verdosa).
    /// </summary>
    public Vector3 _leafColor(Vector3 p, Blob mass = null, double? local = default)
    {
        var c = S.CrownCenter;
        var r = S.CrownRadii;
        double h = D.Clamp((double)((p.Y - (c.Y - r.Y)) / (2L * r.Y)), 0.0, 1.0);
        var q = Vector3.Create((p.X - c.X) / r.X, (p.Y - c.Y) / r.Y, (p.Z - c.Z) / r.Z);
        double @out = D.Clamp((double)q.Length, 0.0, 1.0);
        double spot = _noise(p.X * 1.7, p.Y * 1.7, p.Z * 1.7);
        double own = local ?? (((mass is not null) && (!mass.Core) && (!mass.Curtain)) ? D.Clamp((double)((p.Y - (mass.C.Y - mass.R.Y)) / (2L * mass.R.Y)), 0.0, 1.0) : h);
        double t = D.Clamp((double)(0.05 + 0.25 * h + 0.3 * own + 0.25 * @out + 0.2 * (spot - 0.5)), 0.0, 1.0);
        var col = S.Dark + ((S.Light - S.Dark) * t);
        if (_blobs.IsEmpty)
        {
            return col;
        }
        double deep = D.Clamp((double)((-_field(p.X, p.Y, p.Z)) / System.Math.Max(S.Blob * 0.8, 0.05)), 0.0, 1.0);
        return Vector3.Create(col.X * (1L - 0.28 * deep), col.Y * (1L - 0.16 * deep), col.Z * (1L - 0.05 * deep));
    }

    /// <summary>Bayas: octaedros chicos sobre la superficie de la mata.</summary>
    public MeshArraysOfMeshArrays _berries()
    {
        var b = new MeshBuilder();
        bool red = Rng.NextBool();
        Vector3 color = red ? Vector3.Create(0.55, 0.04, 0.07) : Vector3.Create(0.28, 0.07, 0.42);
        long n = 8 + Rng.NextInt(7L);
        for (long k = 0; k < n; k++)
        {
            var dir = Vector3.Create(Rng.NextDouble() - 0.5, Rng.NextDouble() * 0.8, Rng.NextDouble() - 0.5);
            dir.Normalize();
            var p = S.CrownCenter.Clone();
            for (long step = 0; step < 60 && _field(p.X, p.Y, p.Z) < 0L; step++)
            {
                p = p + (dir * 0.02);
            }
            // Chiquitas (de lejos, puntitos; no cuadrados).
            const double r = 0.028;
            long first = b.VertexCount;
            var axes = DartList<Vector3>.Of(new Vector3[]
            {
                Vector3.Create(1.0, 0.0, 0.0),
                Vector3.Create(-1.0, 0.0, 0.0),
                Vector3.Create(0.0, 1.0, 0.0),
                Vector3.Create(0.0, -1.0, 0.0),
                Vector3.Create(0.0, 0.0, 1.0),
                Vector3.Create(0.0, 0.0, -1.0),
            });
            foreach (var a in axes)
            {
                b.Vertex(p + (a * r), a, color * (0.8 + 0.4 * Rng.NextDouble()), SurfaceMark.Plain);
            }
            var faces = DartList<DartList<long>>.Unmodifiable(new DartList<long>[]
            {
                DartList<long>.Unmodifiable(new long[] { 0L, 2L, 4L }),
                DartList<long>.Unmodifiable(new long[] { 4L, 2L, 1L }),
                DartList<long>.Unmodifiable(new long[] { 1L, 2L, 5L }),
                DartList<long>.Unmodifiable(new long[] { 5L, 2L, 0L }),
                DartList<long>.Unmodifiable(new long[] { 4L, 3L, 0L }),
                DartList<long>.Unmodifiable(new long[] { 1L, 3L, 4L }),
                DartList<long>.Unmodifiable(new long[] { 5L, 3L, 1L }),
                DartList<long>.Unmodifiable(new long[] { 0L, 3L, 5L }),
            });
            foreach (var f in faces)
            {
                // Orden para que miren hacia afuera.
                var pa = b.PositionOf(first + f[0]);
                var pb = b.PositionOf(first + f[1]);
                var pc = b.PositionOf(first + f[2]);
                var nrm = (pb - pa).Cross(pc - pa);
                if (nrm.Dot(((pa + pb + pc) / 3.0) - p) >= 0L)
                {
                    b.Triangle(first + f[0], first + f[1], first + f[2]);
                }
                else
                {
                    b.Triangle(first + f[0], first + f[2], first + f[1]);
                }
            }
        }
        return b.Build();
    }

    // --- Medidas ----------------------------------------------------------
    public static (Vector3, double) _bounds(MeshArraysOfMeshArrays m)
    {
        var lo = Vector3.All(DartDouble.Infinity);
        var hi = Vector3.All(-DartDouble.Infinity);
        for (long i = 0; i < m.VertexCount; i++)
        {
            var p = m.Position(i);
            Vector3.Min(lo, p, lo);
            Vector3.Max(hi, p, hi);
        }
        var c = (lo + hi) * 0.5;
        double r = 0.0;
        for (long i = 0; i < m.VertexCount; i++)
        {
            r = System.Math.Max(r, m.Position(i).DistanceTo(c));
        }
        return (c, r);
    }

    // Ruido de valor 3D (0..1), determinista por [noiseSeed].
    public double _noise(double x, double y, double z)
    {
        long ix = D.Floor(x);
        long iy = D.Floor(y);
        long iz = D.Floor(z);
        double fx = x - ix;
        double fy = y - iy;
        double fz = z - iz;
        double ux = fx * fx * (3L - 2L * fx);
        double uy = fy * fy * (3L - 2L * fy);
        double uz = fz * fz * (3L - 2L * fz);
        double h(long a, long b, long c)
        {
            long n = (((a * 73856093) ^ (b * 19349663)) ^ (c * 83492791)) ^ NoiseSeed;
            n = (n ^ (D.Shr(n, 13))) * 1274126177;
            n = n ^ (D.Shr(n, 16));
            return (double)(n & 0xffff) / 0xffff;
        }
        double lerp(double a, double b, double t)
        {
            return a + (b - a) * t;
        }
        return lerp(lerp(lerp(h(ix, iy, iz), h(ix + 1, iy, iz), ux), lerp(h(ix, iy + 1, iz), h(ix + 1, iy + 1, iz), ux), uy), lerp(lerp(h(ix, iy, iz + 1), h(ix + 1, iy, iz + 1), ux), lerp(h(ix, iy + 1, iz + 1), h(ix + 1, iy + 1, iz + 1), ux), uy), uz);
    }
}
public static partial class PlantGeneratorLib
{
    public static readonly DartList<long> _firstPrototype = ((System.Func<DartList<long>>)(() =>
    {
        DartList<long> @out = new DartList<long>();
        long n = 0;
        foreach (var k in PlantKind.Values)
        {
            @out.Add(n);
            n += PlantGeneratorLib.PlantVariantsOf(k);
        }
        @out.Add(n);
        return @out;
    }))();
    /// <summary>
    /// El fuste del pino: hasta ahí llega su tronco (más arriba, solo la
    /// punta de ramas). Medido en sus mallas: 0,81–0,84 del alto.
    /// </summary>
    public const double PineStemShare = 0.8;
    /// <summary>El atlas de matas del roble: uno por proceso (es determinista).</summary>
    public static readonly ClumpAtlas OakClumpAtlas = LeafAtlasLib.BuildClumpAtlas(LeafKind.Oak);
    /// <summary>
    /// Mata redonda en el lenguaje del roble (§3.15): matas del LOD0 y su
    /// ancho (× alto).
    /// </summary>
    public const long WwBushClumps = 36;
    public const double WwBushClumpWidth = 0.42;
    /// <summary>Cuánto más grande que la mata de la ficha (§3.15).</summary>
    public const double WwBushScale = 1.35;
    /// <summary>
    /// La cúpula WW en el juego (§3.15). Apagada (el dueño, 2026-12-17: la
    /// ve de otro estilo que el pino; prefiere la mata de antes): la mata
    /// redonda y la de bayas vuelven a la de `_Grower`, con sus bayas.
    /// </summary>
    public const bool WwDomeBush = false;
    /// <summary>
    /// Los árboles de `_Grower` que van facetados en el juego (§3.16); el
    /// roble va por [_facetOak].
    /// </summary>
    public static readonly DartSet<PlantKind> FacetKinds = DartSet<PlantKind>.Of(new PlantKind[] { PlantKind.Pine, PlantKind.Birch, PlantKind.TallForest, PlantKind.Willow });
    [System.ThreadStatic] static DartMap<long, double> _oakTrunksOwn; [System.ThreadStatic] static bool _oakTrunksHas;
    public static DartMap<long, double> _oakTrunks
    {
        get { if (!_oakTrunksHas) { _oakTrunksOwn = new DartMap<long, double>(); _oakTrunksHas = true; } return _oakTrunksOwn; }
        set { _oakTrunksOwn = value; _oakTrunksHas = true; }
    }
    /// <summary>
    /// Interruptor del arbusto de rosetas (§3.14): en pausa desde el
    /// 2026-12-16 mientras el dueño elige entre este look y el de Wind Waker
    /// (§3.15). Apagado, la mata redonda es la de antes.
    /// </summary>
    public const bool RosetteBushInGame = false;

    /// <summary>
    /// Variantes por especie (`scenery_v2.md` §13): cada variante es un
    /// dibujo más por cuadro y por pase, así que solo los árboles que forman
    /// el dosel (árbol alto y pino) tienen dos; el resto, una. La variedad la
    /// dan el giro, el estirado y el tono de cada instancia.
    /// </summary>
    public static long PlantVariantsOf(PlantKind kind)
    {
        return ((kind == PlantKind.TallForest) || (kind == PlantKind.Pine)) ? 2L : 1L;
    }

    /// <summary>
    /// Índice de prototipo de la variante [variant] de [kind] (primero todos
    /// los árboles, luego las matas).
    /// </summary>
    public static long PlantPrototype(PlantKind kind, long variant)
    {
        return PlantGeneratorLib._firstPrototype[kind.Index] + variant;
    }

    /// <summary>Cuántos prototipos hay en total y cuántos son árboles.</summary>
    public static long PlantPrototypeCount
    {
        get => D.L(PlantGeneratorLib._firstPrototype.Last);
    }

    public static long TreePrototypeCount
    {
        get => PlantGeneratorLib._firstPrototype[PlantKind.RoundBush.Index];
    }

    /// <summary>
    /// Hasta dónde llega el **fuste** del prototipo [proto] de la semilla
    /// [seed], como fracción de su alto (`recursos.md` §5.11.2): lo que mide
    /// el tronco caído. En los de hoja, el tronco pelado hasta donde empieza
    /// la copa. El pino tiene ramas desde abajo: su fuste es el tronco que
    /// llega hasta cerca de la punta ([pineStemShare]).
    /// </summary>
    public static double PlantStemShare(long seed, long proto)
    {
        var kind = PlantGeneratorLib.PlantKindOf(proto);
        if (kind == PlantKind.Pine)
        {
            return PlantGeneratorLib.PineStemShare;
        }
        long variant = proto - PlantGeneratorLib._firstPrototype[kind.Index];
        if (kind == PlantKind.Oak)
        {
            (Vector3 CrownCenter, Vector3 CrownRadii, double Height, double TrunkRadius) m = PlantGeneratorLib.MeasurePlant(kind, seed, variant);
            return D.Clamp((double)((m.CrownCenter.Y - m.CrownRadii.Y) / m.Height), 0.1, 1.0);
        }
        var rng = new DartRandom(seed * 31337 + kind.Index * 7907 + variant * 613);
        var s = PlantGeneratorLib._specFor(kind, rng, variant);
        if (s.Height <= 0L)
        {
            return 1.0;
        }
        double crownLow = s.CrownCenter.Y - s.CrownRadii.Y;
        return D.Clamp((double)(crownLow / s.Height), 0.1, 1.0);
    }

    /// <summary>La especie del prototipo [proto].</summary>
    public static PlantKind PlantKindOf(long proto)
    {
        foreach (var k in PlantKind.Values.Reversed)
        {
            if (proto >= PlantGeneratorLib._firstPrototype[k.Index])
            {
                return k;
            }
        }
        return ((PlantKind)(object)PlantKind.Values.First);
    }

    /// <summary>
    /// Todas las variantes de todas las especies, en orden de
    /// [plantPrototype].
    /// </summary>
    public static DartList<PlantVariant> BuildPlantVariants(long seed)
    {
        return D.Build(new DartList<PlantVariant>(), l44_ =>
        {
            foreach (var k in PlantKind.Values)
            {
                for (long v = 0; v < PlantGeneratorLib.PlantVariantsOf(k); v++)
                {
                    l44_.Add(PlantGeneratorLib.BuildPlant(k, seed, v));
                }
            }
        });
    }

    /// <summary>Una variante de [kind] (determinista por [seed] y [variant]).</summary>
    public static PlantVariant BuildPlant(PlantKind kind, long seed, long variant)
    {
        // Los cinco árboles facetados (§3.16 de vegetacion_matematica.md,
        // aprobados por el dueño el 2026-12-18): una sola familia con las matas.
        if (kind == PlantKind.Oak)
        {
            return PlantGeneratorLib._facetOak(seed, variant);
        }
        if (PlantGeneratorLib.FacetKinds.Contains(kind))
        {
            return PlantGeneratorLib.BuildFacetPlant(kind, seed, variant);
        }
        var rng = new DartRandom(seed * 31337 + kind.Index * 7907 + variant * 613);
        var spec = PlantGeneratorLib._specFor(kind, rng, variant);
        if ((kind == PlantKind.RoundBush) && PlantGeneratorLib.RosetteBushInGame)
        {
            return PlantGeneratorLib._rosetteBush(spec, seed, variant);
        }
        if (PlantGeneratorLib.IsDomeBush(kind))
        {
            return PlantGeneratorLib._rosetteBush(spec, seed, variant, oakStyle: true, kind: kind);
        }
        return new Grower(kind, spec, rng, (seed ^ (D.Shl(kind.Index, 8))) ^ variant).Grow();
    }

    /// <summary>
    /// Medidas de una variante sin armar su malla (para la colisión y el
    /// reparto, que se arman parche por parche): las mismas que da
    /// [buildPlant], salvo que el alto es el de la especie y no el medido.
    /// </summary>
    public static (Vector3 CrownCenter, Vector3 CrownRadii, double Height, double TrunkRadius) MeasurePlant(PlantKind kind, long seed, long variant)
    {
        if (kind == PlantKind.Oak)
        {
            var s2 = SkeletonParams.OakCards;
            return D.Let<(double, double, Vector3, Vector3), (Vector3 CrownCenter, Vector3 CrownRadii, double Height, double TrunkRadius)>((s2.Height, PlantGeneratorLib._oakTrunk(seed, variant), s2.CrownCenter.Clone(), s2.CrownRadii.Clone()), static r_ => (CrownCenter: r_.Item3, CrownRadii: r_.Item4, Height: r_.Item1, TrunkRadius: r_.Item2));
        }
        var rng = new DartRandom(seed * 31337 + kind.Index * 7907 + variant * 613);
        var s = PlantGeneratorLib._specFor(kind, rng, variant);
        return (CrownCenter: s.CrownCenter, CrownRadii: s.CrownRadii, Height: s.Height, TrunkRadius: s.TrunkRadius);
    }

    /// <summary>
    /// Si [kind] se dibuja como la cúpula WW (su huella, su hundido y su
    /// fruta son los de la cúpula).
    /// </summary>
    public static bool IsDomeBush(PlantKind kind)
    {
        return PlantGeneratorLib.WwDomeBush && ((kind == PlantKind.RoundBush) || (kind == PlantKind.BerryBush));
    }

    /// <summary>
    /// El atlas de las tarjetas y matas de la escenografía: el del roble, que
    /// también lleva las frondas del pino de §3.11.
    /// </summary>
    public static ClumpAtlas SceneryAtlas
    {
        get => PlantGeneratorLib.OakClumpAtlas;
    }

    /// <summary>
    /// El roble facetado del juego (§3.16, etapa 2): el esqueleto del roble
    /// de planos (`oakCards`, la misma semilla), así la madera, el tronco que
    /// corta la tala y las medidas de [measurePlant] no cambian.
    /// </summary>
    public static PlantVariant _facetOak(long seed, long variant)
    {
        var t = TreeGeometryLib.BuildFacetTree(PlantGeneratorLib._oakSeed(seed, variant));
        (Vector3 CrownCenter, Vector3 CrownRadii, double Height, double TrunkRadius) m = PlantGeneratorLib.MeasurePlant(PlantKind.Oak, seed, variant);
        var (center, radius) = Grower._bounds(t.Lod0.Mesh);
        return new PlantVariant(kind: PlantKind.Oak, lod0: t.Lod0.Mesh, lod1: t.Lod1.Mesh, height: m.Height, trunkRadius: m.TrunkRadius, crownCenter: m.CrownCenter, crownRadii: m.CrownRadii, boundsCenter: center, boundsRadius: radius, berries: false, masses: TreeGeometryLib.CrownMasses(t.Skeleton).Length);
    }

    /// <summary>
    /// El pino facetado (§3.16 de vegetacion_matematica.md): el mismo tronco,
    /// los mismos pisos y las mismas frondas que el pino de §3.11, cada fronda
    /// en placas facetadas.
    /// </summary>
    public static PlantVariant BuildFacetPine(long seed, long variant)
    {
        return PlantGeneratorLib.BuildFacetPlant(PlantKind.Pine, seed, variant);
    }

    /// <summary>
    /// Un árbol de `_Grower` (pino, abedul, tallForest, sauce) con la copa
    /// facetada (§3.16): el mismo esqueleto y las mismas masas que el de
    /// tarjetas, que la tala corta igual.
    /// </summary>
    public static PlantVariant BuildFacetPlant(PlantKind kind, long seed, long variant)
    {
        var rng = new DartRandom(seed * 31337 + kind.Index * 7907 + variant * 613);
        return new Grower(kind, PlantGeneratorLib._specFor(kind, rng, variant), rng, (seed ^ (D.Shl(kind.Index, 8))) ^ variant, facets: true).Grow();
    }

    public static long _oakSeed(long seed, long variant)
    {
        return seed * 31 + variant * 7 + 3;
    }

    /// <summary>
    /// Radio del tronco del roble a ras del suelo (el del esqueleto, sin
    /// armar malla).
    /// </summary>
    public static double _oakTrunk(long seed, long variant)
    {
        return PlantGeneratorLib._oakTrunks.PutIfAbsent(PlantGeneratorLib._oakSeed(seed, variant), () => TreeGeometryLib.TrunkRadiusAt(BranchSkeletonLib.GrowSkeleton(SkeletonParams.OakCards, PlantGeneratorLib._oakSeed(seed, variant)), TreeGeometryLib.GroundRingHeight));
    }

    /// <summary>
    /// El arbusto redondo de rosetas (`vegetacion_matematica.md` §3.14): las
    /// medidas de su especie y la malla de `buildRosetteBush`. La caja suma
    /// media mata (las matas se abren en el shader).
    /// [oakStyle]: la mata en el lenguaje del roble simplificado (§3.15): las
    /// matas del atlas del roble, pocas y grandes, con sus colores, sobre el
    /// mismo núcleo oscuro. Va en la capa de las matas (atlas de la escena).
    /// [kind]: la de bayas lleva además su fruta sobre la cúpula
    /// (`buildDomeBerries`, `recursos.md` §5.7.1).
    /// </summary>
    public static PlantVariant _rosetteBush(Spec s, long seed, long variant, bool oakStyle = false, PlantKind kind = null)
    {
        kind ??= PlantKind.RoundBush;
        (MeshArraysOfMeshArrays Lod0, MeshArraysOfMeshArrays Lod1) b = oakStyle ? BushGeometryLib.BuildRosetteBush(seed * 613 + variant, height: s.Height * PlantGeneratorLib.WwBushScale, count: PlantGeneratorLib.WwBushClumps, count1: 11L, width: PlantGeneratorLib.WwBushClumpWidth * s.Height * PlantGeneratorLib.WwBushScale, width1: 0.7 * s.Height * PlantGeneratorLib.WwBushScale, atlas: PlantGeneratorLib.OakClumpAtlas, low: Vector3.Create(0.74, 0.88, 0.7) * 1.1, high: Vector3.Create(1.45, 1.42, 0.86), core: Vector3.Create(0.32, 0.5, 0.27), grounded: true) : BushGeometryLib.BuildRosetteBush(seed * 613 + variant, height: s.Height);
        var (center, radius) = Grower._bounds(b.Lod0);
        bool berries = kind == PlantKind.BerryBush;
        return new PlantVariant(kind: kind, lod0: b.Lod0, lod1: b.Lod1, height: s.Height, trunkRadius: s.TrunkRadius, crownCenter: s.CrownCenter, crownRadii: s.CrownRadii, boundsCenter: center, boundsRadius: radius + 0.3 * s.Height, berries: berries, berryMesh: berries ? (MeshArraysOfMeshArrays)(BushGeometryLib.BuildDomeBerries(seed * 613 + variant, height: oakStyle ? s.Height * PlantGeneratorLib.WwBushScale : s.Height)) : (MeshArraysOfMeshArrays)(null));
    }

    public static Spec _specFor(PlantKind kind, DartRandom rng, long variant)
    {
        double between(double a, double b)
        {
            return a + (b - a) * rng.NextDouble();
        }
        Vector3 hue(Vector3 c)
        {
            return c * between(0.9, 1.1);
        }
        switch (kind)
        {
            case var c45_ when c45_ == PlantKind.TallForest:
                double h = between(9.0, 14.0);
                double r = between(2.5, 3.5);
                return new Spec(height: h, trunkRadius: between(0.16, 0.21), trunkTop: 0.4 * h, crownCenter: Vector3.Create(0.0, 0.67 * h, 0.0), crownRadii: Vector3.Create(r, 0.33 * h, r * between(0.85, 1.0)), attractors: 260L, step: 0.45, influence: 3.0, kill: 0.7, blob: 1.05, blobFlat: 0.8, minBranch: 0.05, dark: hue(Vector3.Create(0.012, 0.13, 0.05)), light: hue(Vector3.Create(0.07, 0.5, 0.12)), bark: Vector3.Create(0.34, 0.13, 0.07), lean: 0.04, twist: 0.12, card: 0.8);
            case var c46_ when c46_ == PlantKind.Oak:
                // §17: copa redonda sobre un tronco delgado y algo curvo.
                double h2 = between(5.5, 8.0);
                double r2 = between(2.6, 3.6);
                return new Spec(height: h2, trunkRadius: between(0.19, 0.25), trunkTop: 0.34 * h2, crownCenter: Vector3.Create(0.0, 0.6 * h2, 0.0), crownRadii: Vector3.Create(r2, 0.37 * h2, r2 * between(0.85, 1.0)), attractors: 230L, step: 0.4, influence: 2.8, kill: 0.6, blob: 1.15, blobFlat: 0.75, minBranch: 0.05, dark: hue(Vector3.Create(0.015, 0.15, 0.05)), light: hue(Vector3.Create(0.09, 0.55, 0.12)), bark: Vector3.Create(0.36, 0.15, 0.08), lean: 0.12, twist: 0.24, card: 0.85);
            case var c47_ when c47_ == PlantKind.Pine:
                // §16.2: la variante 0 alta y derecha; la 1 más baja y torcida.
                bool crooked = D.IsOdd(variant);
                double h3 = crooked ? between(6.0, 9.0) : between(8.0, 12.0);
                // §24.2: altos y angostos, como la referencia (antes 2,1–2,9).
                // §25 (la foto del dueño): cono de base ancha, ~0,45 del alto.
                double r3 = h3 * between(0.2, 0.24);
                return new Spec(height: h3, trunkRadius: between(0.15, 0.2), trunkTop: 0.9 * h3, crownCenter: Vector3.Create(0.0, 0.52 * h3, 0.0), crownRadii: Vector3.Create(r3, 0.42 * h3, r3), attractors: 0L, step: 0.5, influence: 0.0, kill: 0.0, blob: 0.0, blobFlat: 0.3, minBranch: 0.05, dark: hue(Vector3.Create(0.08, 0.19, 0.1)), light: hue(Vector3.Create(0.34, 0.55, 0.3)), bark: Vector3.Create(0.4, 0.26, 0.16), lean: crooked ? 0.03 : 0.01, twist: crooked ? 0.05 : 0.02);
            case var c48_ when c48_ == PlantKind.Birch:
                double h4 = between(6.0, 9.0);
                double r4 = between(1.25, 1.75);
                return new Spec(height: h4, trunkRadius: between(0.1, 0.13), trunkTop: 0.42 * h4, crownCenter: Vector3.Create(0.0, 0.68 * h4, 0.0), crownRadii: Vector3.Create(r4, 0.3 * h4, r4), attractors: 130L, step: 0.35, influence: 1.8, kill: 0.45, blob: 0.6, blobFlat: 0.85, minBranch: 0.03, dark: hue(Vector3.Create(0.03, 0.18, 0.06)), light: hue(Vector3.Create(0.14, 0.58, 0.13)), bark: Vector3.Create(0.75, 0.73, 0.68), lean: 0.05, twist: 0.06, card: 0.5);
            case var c49_ when c49_ == PlantKind.Willow:
                double h5 = between(5.0, 7.0);
                double r5 = between(3.0, 4.0);
                return new Spec(height: h5, trunkRadius: between(0.25, 0.32), trunkTop: 0.45 * h5, crownCenter: Vector3.Create(0.0, 0.74 * h5, 0.0), crownRadii: Vector3.Create(r5, 0.24 * h5, r5), attractors: 180L, step: 0.4, influence: 2.6, kill: 0.6, blob: 0.8, blobFlat: 0.7, minBranch: 0.05, dark: hue(Vector3.Create(0.03, 0.17, 0.07)), light: hue(Vector3.Create(0.12, 0.5, 0.15)), bark: Vector3.Create(0.32, 0.16, 0.09), lean: 0.18, twist: 0.15, card: 0.6);
            case var c50_ when c50_ == PlantKind.RoundBush:
            case var c51_ when c51_ == PlantKind.BerryBush:
                double h6 = between(0.6, 1.0);
                return new Spec(height: h6, trunkRadius: 0.0, trunkTop: 0.0, crownCenter: Vector3.Create(0.0, 0.42 * h6, 0.0), crownRadii: Vector3.Create(0.62 * h6, 0.52 * h6, 0.62 * h6), attractors: 0L, step: 0.0, influence: 0.0, kill: 0.0, blob: 0.36 * h6, blobFlat: 0.8, minBranch: 0.0, dark: hue(Vector3.Create(0.03, 0.16, 0.06)), light: hue(Vector3.Create(0.36, 0.74, 0.2)), bark: Vector3.Create(0.2, 0.15, 0.1));
            case var c52_ when c52_ == PlantKind.Fern:
                double h7 = between(0.35, 0.55);
                return new Spec(height: h7, trunkRadius: 0.0, trunkTop: 0.0, crownCenter: Vector3.Create(0.0, 0.5 * h7, 0.0), crownRadii: Vector3.Create(1.4 * h7, 0.6 * h7, 1.4 * h7), attractors: 0L, step: 0.0, influence: 0.0, kill: 0.0, blob: 0.42 * h7, blobFlat: 0.45, minBranch: 0.0, dark: hue(Vector3.Create(0.03, 0.18, 0.05)), light: hue(Vector3.Create(0.1, 0.5, 0.1)), bark: Vector3.Create(0.2, 0.15, 0.1));
            case var c53_ when c53_ == PlantKind.DryBush:
                double h8 = between(0.5, 0.8);
                return new Spec(height: h8, trunkRadius: 0.02, trunkTop: 0.08, crownCenter: Vector3.Create(0.0, 0.5 * h8, 0.0), crownRadii: Vector3.Create(0.55 * h8, 0.45 * h8, 0.55 * h8), attractors: 70L, step: 0.07, influence: 0.4, kill: 0.09, blob: 0.0, blobFlat: 1.0, minBranch: 0.003, dark: new Vector3(default(Vector3.CtorZero)), light: new Vector3(default(Vector3.CtorZero)), bark: hue(Vector3.Create(0.42, 0.33, 0.18)), maxBranches: 36L);
            case var c54_ when c54_ == PlantKind.Log:
                // Acostado a lo largo de x: [crownRadii].x es medio largo.
                double len = between(2.2, 3.2);
                double rad = between(0.18, 0.26);
                return new Spec(height: rad * 2L, trunkRadius: rad, trunkTop: 0.0, crownCenter: Vector3.Create(0.0, rad, 0.0), crownRadii: Vector3.Create(len / 2L, rad, rad), attractors: 0L, step: 0.0, influence: 0.0, kill: 0.0, blob: rad, blobFlat: 1.0, minBranch: 0.0, dark: hue(Vector3.Create(0.03, 0.14, 0.04)), light: hue(Vector3.Create(0.09, 0.42, 0.1)), bark: hue(Vector3.Create(0.33, 0.15, 0.08)), card: rad * 1.1);
            default: throw new DartStateError("switch");
        }
    }

    /// <summary>Una tangente cualquiera a [n].</summary>
    public static Vector3 TangentTo(Vector3 n)
    {
        var o55_ = n.Cross((System.Math.Abs(n.Y) < 0.9) ? Vector3.Create(0.0, 1.0, 0.0) : Vector3.Create(1.0, 0.0, 0.0));
        o55_.Normalize();
        return o55_;
    }
}
