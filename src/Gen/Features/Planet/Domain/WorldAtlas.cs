// Traducido de features/planet/domain/world_atlas.dart.
#nullable disable
namespace Worldloom.Features.Planet.Domain;


/// <summary>Puntos de interés mayores (`worldgen.md` §12): se ven de lejos.</summary>
public sealed partial class LandmarkKind : DartEnum
{
    /// <summary>Aguja de roca (o pico-nido) sobre un pico.</summary>
    public static readonly LandmarkKind Spire = new("spire", 0);
    /// <summary>Arco de roca: malla propia, se vuela por debajo.</summary>
    public static readonly LandmarkKind Arch = new("arch", 1);
    /// <summary>Cascada que cae del borde de un lago.</summary>
    public static readonly LandmarkKind Waterfall = new("waterfall", 2);
    /// <summary>Isla alta de paredes verticales en mar medio.</summary>
    public static readonly LandmarkKind FlagshipIsland = new("flagshipIsland", 3);
    /// <summary>Farallón: pilar de roca en el mar, cerca de la costa.</summary>
    public static readonly LandmarkKind SeaStack = new("seaStack", 4);
    /// <summary>Cañón con paredes en terrazas.</summary>
    public static readonly LandmarkKind Canyon = new("canyon", 5);
    /// <summary>Lago de montaña (o lago cráter, o la poza al pie de una cascada).</summary>
    public static readonly LandmarkKind MountainLake = new("mountainLake", 6);
    /// <summary>Volcán suave con cráter.</summary>
    public static readonly LandmarkKind Volcano = new("volcano", 7);
    /// <summary>Hoya con cascada (`worldgen.md` §22.4): a = radio, b = altura del fondo, c = fase del contorno, d = ángulo de la cascada.</summary>
    public static readonly LandmarkKind Sinkhole = new("sinkhole", 8);

    public static readonly DartList<LandmarkKind> Values = DartList<LandmarkKind>.Unmodifiable(new LandmarkKind[] { Spire, Arch, Waterfall, FlagshipIsland, SeaStack, Canyon, MountainLake, Volcano, Sinkhole });

    private LandmarkKind(string enumName, long enumIndex) : base(enumName, enumIndex) { }
}

/// <summary>Sitios reservados (§14): no se dibujan en esta fase.</summary>
public sealed partial class SiteKind : DartEnum
{
    public static readonly SiteKind Settlement = new("settlement", 0);
    public static readonly SiteKind Ruin = new("ruin", 1);
    public static readonly SiteKind Sanctuary = new("sanctuary", 2);
    public static readonly SiteKind Nest = new("nest", 3);
    public static readonly SiteKind Track = new("track", 4);
    public static readonly SiteKind Arena = new("arena", 5);
    public static readonly SiteKind GiantTree = new("giantTree", 6);

    public static readonly DartList<SiteKind> Values = DartList<SiteKind>.Unmodifiable(new SiteKind[] { Settlement, Ruin, Sanctuary, Nest, Track, Arena, GiantTree });

    private SiteKind(string enumName, long enumIndex) : base(enumName, enumIndex) { }
}

/// <summary>Puntos útiles de un punto de interés para poner cosas encima.</summary>
public sealed partial class AnchorKind : DartEnum
{
    public static readonly AnchorKind Top = new("top", 0);
    public static readonly AnchorKind ArchEye = new("archEye", 1);
    public static readonly AnchorKind WaterfallFoot = new("waterfallFoot", 2);
    public static readonly AnchorKind Shore = new("shore", 3);
    public static readonly AnchorKind Foot = new("foot", 4);

    public static readonly DartList<AnchorKind> Values = DartList<AnchorKind>.Unmodifiable(new AnchorKind[] { Top, ArchEye, WaterfallFoot, Shore, Foot });

    private AnchorKind(string enumName, long enumIndex) : base(enumName, enumIndex) { }
}

/// <summary>Un ancla: dirección unitaria y altura sobre el mar.</summary>
public partial class Anchor
{
    public readonly AnchorKind Kind;
    public readonly double X;
    public readonly double Y;
    public readonly double Z;
    public readonly double Height;

    public Anchor(AnchorKind kind, double x, double y, double z, double height)
    {
        this.Kind = kind;
        this.X = x;
        this.Y = y;
        this.Z = z;
        this.Height = height;
    }

    public Vector3 Direction
    {
        get => Vector3.Create(X, Y, Z);
    }
}

/// <summary>
/// Un punto de interés mayor. Los parámetros de forma [a]–[d] dependen del
/// tipo (ver [WorldAtlas.shape]).
/// </summary>
public partial class Landmark
{
    /// <summary>
    /// Estable para la misma semilla y [WorldAtlas.version] (índice en la
    /// lista del atlas).
    /// </summary>
    public long Id = -1;
    public readonly LandmarkKind Kind;
    /// <summary>Centro (dirección unitaria).</summary>
    public readonly double X;
    /// <summary>Centro (dirección unitaria).</summary>
    public readonly double Y;
    /// <summary>Centro (dirección unitaria).</summary>
    public readonly double Z;
    /// <summary>Alcance horizontal en unidades del mundo.</summary>
    public readonly double Radius;
    /// <summary>Altura de lo más alto sobre el mar.</summary>
    public readonly double TopHeight;
    public readonly long ContinentId;
    /// <summary>
    /// Parámetros de forma:
    /// - aguja: a = cuánto sube, b = altura base del pico.
    /// - isla y farallón: a = altura de la cima, b = fase del contorno.
    /// - volcán: a = alto del cono, b = altura base, c = radio del cráter,
    ///   d = hondura del cráter.
    /// - lago: a = nivel del agua, b = hondura, c = alto del borde,
    ///   d = 1 si tiene salida (el borde baja hacia [path] 0..2).
    /// - cañón: a = ancho del fondo, b = hondura.
    /// - cascada: a = ancho.
    /// - arco: a = alto del ojo sobre el pie más alto, b = grosor.
    /// </summary>
    public readonly double A;
    /// <summary>
    /// Parámetros de forma:
    /// - aguja: a = cuánto sube, b = altura base del pico.
    /// - isla y farallón: a = altura de la cima, b = fase del contorno.
    /// - volcán: a = alto del cono, b = altura base, c = radio del cráter,
    ///   d = hondura del cráter.
    /// - lago: a = nivel del agua, b = hondura, c = alto del borde,
    ///   d = 1 si tiene salida (el borde baja hacia [path] 0..2).
    /// - cañón: a = ancho del fondo, b = hondura.
    /// - cascada: a = ancho.
    /// - arco: a = alto del ojo sobre el pie más alto, b = grosor.
    /// </summary>
    public readonly double B;
    /// <summary>
    /// Parámetros de forma:
    /// - aguja: a = cuánto sube, b = altura base del pico.
    /// - isla y farallón: a = altura de la cima, b = fase del contorno.
    /// - volcán: a = alto del cono, b = altura base, c = radio del cráter,
    ///   d = hondura del cráter.
    /// - lago: a = nivel del agua, b = hondura, c = alto del borde,
    ///   d = 1 si tiene salida (el borde baja hacia [path] 0..2).
    /// - cañón: a = ancho del fondo, b = hondura.
    /// - cascada: a = ancho.
    /// - arco: a = alto del ojo sobre el pie más alto, b = grosor.
    /// </summary>
    public readonly double C;
    /// <summary>
    /// Parámetros de forma:
    /// - aguja: a = cuánto sube, b = altura base del pico.
    /// - isla y farallón: a = altura de la cima, b = fase del contorno.
    /// - volcán: a = alto del cono, b = altura base, c = radio del cráter,
    ///   d = hondura del cráter.
    /// - lago: a = nivel del agua, b = hondura, c = alto del borde,
    ///   d = 1 si tiene salida (el borde baja hacia [path] 0..2).
    /// - cañón: a = ancho del fondo, b = hondura.
    /// - cascada: a = ancho.
    /// - arco: a = alto del ojo sobre el pie más alto, b = grosor.
    /// </summary>
    public readonly double D_;
    /// <summary>
    /// Polilínea (x, y, z, h por punto): cañón, cascada, pies del arco. En
    /// un lago con salida: la dirección de la salida (x, y, z, 0).
    /// </summary>
    public readonly double[] Path;
    /// <summary>
    /// El punto de interés del que sale (lago de una cascada, poza, lago
    /// cráter), o −1.
    /// </summary>
    public readonly long Parent;
    public readonly DartList<Anchor> Anchors;

    public Landmark(LandmarkKind kind, double x, double y, double z, double radius, double topHeight, long continentId, double a = 0.0, double b = 0.0, double c = 0.0, double d = 0.0, double[] path = null, long parent = -1, DartList<Anchor> anchors = null)
    {
        anchors ??= new DartList<Anchor>();
        this.Kind = kind;
        this.X = x;
        this.Y = y;
        this.Z = z;
        this.Radius = radius;
        this.TopHeight = topHeight;
        this.ContinentId = continentId;
        this.A = a;
        this.B = b;
        this.C = c;
        this.D_ = d;
        this.Parent = parent;
        this.Anchors = anchors;
        this.Path = path ?? new double[0L];
    }

    public Vector3 Direction
    {
        get => Vector3.Create(X, Y, Z);
    }

    public long PathPoints
    {
        get => D.DivInt(Path.Length, 4);
    }

    /// <summary>Si el tipo cambia la forma del terreno.</summary>
    public bool ShapesTerrain
    {
        get => Kind != LandmarkKind.Arch;
    }
}

/// <summary>Un sitio reservado para otra feature.</summary>
public partial class Site
{
    public long Id = -1;
    public readonly SiteKind Kind;
    public readonly double X;
    public readonly double Y;
    public readonly double Z;
    public double Radius;
    /// <summary>1 = plano del todo.</summary>
    public readonly double Flatness;
    /// <summary>Altura del suelo sobre el mar (de la forma grande).</summary>
    public readonly double Height;
    /// <summary>El punto de interés al que está pegado, o −1.</summary>
    public readonly long LandmarkId;

    public Site(SiteKind kind, double x, double y, double z, double radius, double flatness, double height, long landmarkId = -1)
    {
        this.Kind = kind;
        this.X = x;
        this.Y = y;
        this.Z = z;
        this.Radius = radius;
        this.Flatness = flatness;
        this.Height = height;
        this.LandmarkId = landmarkId;
    }

    public Vector3 Direction
    {
        get => Vector3.Create(X, Y, Z);
    }
}

/// <summary>
/// La capa de puntos de interés y sitios del planeta (`worldgen.md` §12–§15).
///
/// Función pura de la semilla y de [version]: no tiene estado que guardar.
/// Lo arma `AtlasBuilder` al cargar y viaja dentro de `PlanetConfig`.
///
/// **Barato de copiar entre isolates** (`worldgen.md` §13.4): sus campos son
/// solo arreglos planos (los números de [encode], dónde empieza cada
/// registro y el índice de celdas). Los objetos [Landmark] y [Site] y las
/// rejillas de búsqueda se arman a pedido en cada isolate y se guardan
/// fuera del objeto (en un caché estático), así que `Isolate.run` copia
/// unos cientos de KB con memcpy en vez de miles de objetos.
/// </summary>
public partial class WorldAtlas
{
    /// <summary>Sube cuando cambia el algoritmo: entra en el saludo del coop.</summary>
    public const long Version = 1;
    /// <summary>Celdas por arista de cada cara del cubo (~700 u).</summary>
    public const long CellsPerFace = 28;
    public const long CellCount = 4704;
    // ---------------------------------------------------------------------
    // Objetos por isolate, fuera del atlas (no viajan al copiarlo).
    [System.ThreadStatic] public static WorldAtlas _lastAtlas;
    [System.ThreadStatic] public static WorldAtlasLive _lastLive;
    [System.ThreadStatic] static DartExpando<WorldAtlasLive> _livesOwn; [System.ThreadStatic] static bool _livesHas;
    public static DartExpando<WorldAtlasLive> _lives
    {
        get { if (!_livesHas) { _livesOwn = new DartExpando<WorldAtlasLive>("atlas"); _livesHas = true; } return _livesOwn; }
        set { _livesOwn = value; _livesHas = true; }
    }
    /// <summary>Lo mínimo que el fondo de un lago queda sobre el nivel del mar (u).</summary>
    public const double LakeFloorAboveSea = 0.3;
    /// <summary>
    /// De trabajo, uno por isolate: el terreno pregunta cientos de miles de
    /// veces por segundo y no puede dejar objetos (`rendimiento.md` §10.21).
    /// </summary>
    public static readonly double[] _axes = new double[6L];
    /// <summary>
    /// De trabajo, uno por isolate: el terreno pregunta cientos de miles de
    /// veces por segundo y no puede dejar objetos (`rendimiento.md` §10.21).
    /// </summary>
    [System.ThreadStatic] static double[] _pathOwn; [System.ThreadStatic] static bool _pathHas;
    public static double[] _path
    {
        get { if (!_pathHas) { _pathOwn = new double[3L]; _pathHas = true; } return _pathOwn; }
        set { _pathOwn = value; _pathHas = true; }
    }
    public readonly long Seed;
    public readonly double Radius;
    public readonly global::Worldloom.Features.Planet.Domain.Worldgen.Continents Continents;
    /// <summary>Todo el atlas en números (ver [encode]).</summary>
    public readonly double[] _data;
    /// <summary>Dónde empieza en [_data] cada punto de interés y luego cada sitio.</summary>
    public int[] _offsets;
    public long _landmarkCount;
    /// <summary>
    /// Puntos de interés que cambian el terreno, por celda (CSR: los de la
    /// celda c son `_cellIds[_cellStart[c] .. _cellStart[c + 1]]`).
    /// </summary>
    public int[] _cellStart;
    /// <summary>
    /// Puntos de interés que cambian el terreno, por celda (CSR: los de la
    /// celda c son `_cellIds[_cellStart[c] .. _cellStart[c + 1]]`).
    /// </summary>
    public int[] _cellIds;

    public WorldAtlas(long seed, double radius, DartList<global::Worldloom.Features.Planet.Domain.Landmark> landmarks, DartList<global::Worldloom.Features.Planet.Domain.Site> sites, global::Worldloom.Features.Planet.Domain.Worldgen.Continents continents)
    {
        this.Seed = seed;
        this.Radius = radius;
        this.Continents = continents;
        this._data = _encode(landmarks, sites);
        for (long i = 0; i < landmarks.Length; i++)
        {
            landmarks[i].Id = i;
        }
        for (long i = 0; i < sites.Length; i++)
        {
            sites[i].Id = i;
        }
        _offsets = _scan(_data);
        _landmarkCount = D.ToInt(_data[1]);
        // Este isolate ya tiene los objetos: no hace falta rearmarlos.
        var live = new WorldAtlasLive(_landmarkCount, _offsets.Length - _landmarkCount);
        live.Landmarks.SetAll(0L, landmarks);
        live.Sites.SetAll(0L, sites);
        _remember(live);
        var (start, ids) = _index(D.Build(new DartList<global::Worldloom.Features.Planet.Domain.Landmark>(), l1_ =>
        {
            foreach (var l in landmarks)
            {
                if (l.ShapesTerrain)
                {
                    l1_.Add(l);
                }
            }
        }), _reach);
        _cellStart = start;
        _cellIds = ids;
    }

    public struct CtorDecoded { }
    public WorldAtlas(CtorDecoded _, long seed, double radius, global::Worldloom.Features.Planet.Domain.Worldgen.Continents continents, double[] _data)
    {
        this.Seed = seed;
        this.Radius = radius;
        this.Continents = continents;
        this._data = _data;
        _offsets = _scan(_data);
        _landmarkCount = D.ToInt(_data[1]);
        var ls = D.Build(new DartList<global::Worldloom.Features.Planet.Domain.Landmark>(), l2_ =>
        {
            for (long i = 0; i < _landmarkCount; i++)
            {
                l2_.Add(Landmark(i));
            }
        });
        var (start, ids) = _index(D.Build(new DartList<global::Worldloom.Features.Planet.Domain.Landmark>(), l3_ =>
        {
            foreach (var l in ls)
            {
                if (l.ShapesTerrain)
                {
                    l3_.Add(l);
                }
            }
        }), _reach);
        _cellStart = start;
        _cellIds = ids;
    }

    public long LandmarkCount
    {
        get => _landmarkCount;
    }

    public long SiteCount
    {
        get => _offsets.Length - _landmarkCount;
    }

    /// <summary>Todos los puntos de interés (se arman en este isolate la primera vez).</summary>
    public DartList<global::Worldloom.Features.Planet.Domain.Landmark> Landmarks
    {
        get
        {
            var live = _live;
            for (long i = 0; i < _landmarkCount; i++)
            {
                if (live.Landmarks[i] is null)
                {
                    Landmark(i);
                }
            }
            return live.Landmarks.Cast<global::Worldloom.Features.Planet.Domain.Landmark>();
        }
    }

    /// <summary>Todos los sitios reservados.</summary>
    public DartList<global::Worldloom.Features.Planet.Domain.Site> Sites
    {
        get
        {
            var live = _live;
            for (long i = 0; i < SiteCount; i++)
            {
                if (live.Sites[i] is null)
                {
                    Site(i);
                }
            }
            return live.Sites.Cast<global::Worldloom.Features.Planet.Domain.Site>();
        }
    }

    public WorldAtlasLive _live
    {
        get
        {
            if (D.Identical(_lastAtlas, this))
            {
                return _lastLive;
            }
            var live = (_lives[this] ??= new WorldAtlasLive(_landmarkCount, _offsets.Length - _landmarkCount));
            _lastAtlas = this;
            _lastLive = live;
            return live;
        }
    }

    /// <summary>Rejillas de búsqueda (se arman de los números, sin objetos).</summary>
    public SpatialHash _allHash
    {
        get => (_live.All ??= _hash(0L, _landmarkCount));
    }

    public SpatialHash _siteHash
    {
        get => (_live.Site ??= _hash(_landmarkCount, _offsets.Length));
    }

    public SpatialHash _hash(long from, long to)
    {
        var h = new SpatialHash(Radius);
        for (long i = from; i < to; i++)
        {
            long k = (long)_offsets[i];
            h.Add(i - from, _data[k + 1], _data[k + 2], _data[k + 3]);
        }
        return h;
    }

    public void _remember(WorldAtlasLive live)
    {
        _lives[this] = live;
        _lastAtlas = this;
        _lastLive = live;
    }

    // ---------------------------------------------------------------------
    // Consultas (API de §14).
    public Continent ContinentAt(Vector3 dir)
    {
        var n = dir.Normalized();
        return Continents.ContinentAt(n.X, n.Y, n.Z);
    }

    public global::Worldloom.Features.Planet.Domain.Landmark Landmark(long id)
    {
        var live = _live;
        return (live.Landmarks[id] ??= _readLandmark(id));
    }

    public global::Worldloom.Features.Planet.Domain.Site Site(long id)
    {
        var live = _live;
        return (live.Sites[id] ??= _readSite(id));
    }

    /// <summary>
    /// Puntos de interés cuyo centro está a ≤ [range] u de [dir], del más
    /// cercano al más lejano.
    /// </summary>
    public DartList<global::Worldloom.Features.Planet.Domain.Landmark> LandmarksNear(Vector3 dir, double range, DartSet<LandmarkKind> kinds = null)
    {
        var n = dir.Normalized();
        DartList<(double, global::Worldloom.Features.Planet.Domain.Landmark)> found = new DartList<(double, global::Worldloom.Features.Planet.Domain.Landmark)>();
        _allHash.Visit(n.X, n.Y, n.Z, range, (long i) =>
        {
            var l = Landmark(i);
            if ((kinds is not null) && (!kinds.Contains(l.Kind)))
            {
                return;
            }
            double d = _dist(n.X, n.Y, n.Z, l.X, l.Y, l.Z);
            if (d <= range)
            {
                found.Add((d, l));
            }
        });
        found.Sort(((double, global::Worldloom.Features.Planet.Domain.Landmark) p, (double, global::Worldloom.Features.Planet.Domain.Landmark) q) => D.Compare(p.Item1, q.Item1));
        return D.Build(new DartList<global::Worldloom.Features.Planet.Domain.Landmark>(), l4_ =>
        {
            foreach ((double, global::Worldloom.Features.Planet.Domain.Landmark) f in found)
            {
                l4_.Add(f.Item2);
            }
        });
    }

    /// <summary>Sitios reservados a ≤ [range] u de [dir], del más cercano al más lejano.</summary>
    public DartList<global::Worldloom.Features.Planet.Domain.Site> SitesNear(Vector3 dir, double range, DartSet<SiteKind> kinds = null)
    {
        var n = dir.Normalized();
        DartList<(double, global::Worldloom.Features.Planet.Domain.Site)> found = new DartList<(double, global::Worldloom.Features.Planet.Domain.Site)>();
        _siteHash.Visit(n.X, n.Y, n.Z, range, (long i) =>
        {
            var s = Site(i);
            if ((kinds is not null) && (!kinds.Contains(s.Kind)))
            {
                return;
            }
            double d = _dist(n.X, n.Y, n.Z, s.X, s.Y, s.Z);
            if (d <= range)
            {
                found.Add((d, s));
            }
        });
        found.Sort(((double, global::Worldloom.Features.Planet.Domain.Site) p, (double, global::Worldloom.Features.Planet.Domain.Site) q) => D.Compare(p.Item1, q.Item1));
        return D.Build(new DartList<global::Worldloom.Features.Planet.Domain.Site>(), l5_ =>
        {
            foreach ((double, global::Worldloom.Features.Planet.Domain.Site) f in found)
            {
                l5_.Add(f.Item2);
            }
        });
    }

    /// <summary>El punto de interés más cercano (busca en anillos crecientes).</summary>
    public global::Worldloom.Features.Planet.Domain.Landmark NearestLandmark(Vector3 dir, DartSet<LandmarkKind> kinds = null)
    {
        for (double r = 1500.0; r < System.Math.PI * Radius * 1.01; r *= 2L)
        {
            var l = LandmarksNear(dir, r, kinds: kinds);
            if (l.IsNotEmpty)
            {
                return ((global::Worldloom.Features.Planet.Domain.Landmark)(object)l.First);
            }
        }
        return null;
    }

    /// <summary>
    /// Nivel (altura sobre el mar) del lago de montaña en esa dirección, si
    /// la dirección cae dentro de su disco de agua; si no, null.
    /// </summary>
    public double? LakeLevel(double x, double y, double z)
    {
        long c = CellOf(x, y, z);
        long end = (long)_cellStart[c + 1];
        if ((long)_cellStart[c] == end)
        {
            return null;
        }
        var ls = _live.Landmarks;
        // Donde se tocan dos (la poza al pie de una cascada y el lago de
        // arriba), el más alto: es el agua que se ve encima. Antes mandaba el
        // primero de la lista.
        double? level = default;
        for (long k = (long)_cellStart[c]; k < end; k++)
        {
            long i = (long)_cellIds[k];
            var l = ls[i] ?? Landmark(i);
            if (l.Kind != LandmarkKind.MountainLake)
            {
                continue;
            }
            if (_dist(x, y, z, l.X, l.Y, l.Z) >= l.Radius)
            {
                continue;
            }
            if ((level is null) || l.A > level.Value)
            {
                level = l.A;
            }
        }
        return level;
    }

    /// <summary>
    /// Cuánto apagar el relieve chico en (x, y, z), de 0 a 1: el fondo y el
    /// borde de un lago, la canaleta de una cascada, el fondo de un cañón.
    /// </summary>
    public double Calm(double x, double y, double z)
    {
        long c = CellOf(x, y, z);
        long end = (long)_cellStart[c + 1];
        if ((long)_cellStart[c] == end)
        {
            return 0.0;
        }
        var ls = _live.Landmarks;
        double calm = 0.0;
        for (long k = (long)_cellStart[c]; k < end; k++)
        {
            long i = (long)_cellIds[k];
            var l = ls[i] ?? Landmark(i);
            switch (l.Kind)
            {
                case var c6_ when c6_ == LandmarkKind.MountainLake:
                    double dist = _dist(x, y, z, l.X, l.Y, l.Z);
                    double edge = l.Radius * 1.05;
                    double fade = edge + LakeBlend(l) * 0.6;
                    if (dist >= fade)
                    {
                        continue;
                    }
                    // Sin relieve en el agua y su orilla; vuelve de a poco afuera.
                    calm = System.Math.Max(calm, _smooth(fade, edge, dist));
                    break;
                case var c7_ when c7_ == LandmarkKind.Volcano:
                    double dist2 = _dist(x, y, z, l.X, l.Y, l.Z);
                    if (dist2 < l.C * 1.2)
                    {
                        calm = System.Math.Max(calm, _smooth(l.C * 1.2, l.C, dist2));
                    }
                    break;
                case var c8_ when c8_ == LandmarkKind.Waterfall:
                    if (_dist(x, y, z, l.X, l.Y, l.Z) > l.Radius + 20L)
                    {
                        continue;
                    }
                    _toPath(l, x, y, z);
                    double side = _path[0];
                    double w = l.A / 2L;
                    calm = System.Math.Max(calm, _smooth(w + 20L, w + 6L, side));
                    break;
                case var c9_ when c9_ == LandmarkKind.Canyon:
                    if (_dist(x, y, z, l.X, l.Y, l.Z) > l.Radius)
                    {
                        continue;
                    }
                    _toPath(l, x, y, z);
                    double side2 = _path[0];
                    calm = System.Math.Max(calm, 0.8 * _smooth((l.A / 2L) + l.B * 0.8, l.A / 2L, side2));
                    break;
                case var c22_ when c22_ == LandmarkKind.Sinkhole:
                    calm = System.Math.Max(calm, 0.9 * _smooth(l.Radius, l.Radius * 0.75, _dist(x, y, z, l.X, l.Y, l.Z)));
                    break;
                default:
                    break;
            }
            if (calm >= 1L)
            {
                return 1.0;
            }
        }
        return calm;
    }

    /// <summary>
    /// Aplica los modificadores de forma a la altura del suelo [h] en
    /// (x, y, z) (unitaria) y devuelve la altura nueva.
    /// </summary>
    public double Shape(double x, double y, double z, double h)
    {
        long c = CellOf(x, y, z);
        long end = (long)_cellStart[c + 1];
        if ((long)_cellStart[c] == end)
        {
            return h;
        }
        var ls = _live.Landmarks;
        for (long k = (long)_cellStart[c]; k < end; k++)
        {
            long i = (long)_cellIds[k];
            var l = ls[i] ?? Landmark(i);
            double dist = _dist(x, y, z, l.X, l.Y, l.Z);
            switch (l.Kind)
            {
                case var c10_ when c10_ == LandmarkKind.Spire:
                    if (dist >= l.Radius)
                    {
                        continue;
                    }
                    double t = 1L - (dist / l.Radius);
                    h += l.A * D.Pow(t, 1.8);
                    break;
                case var c11_ when c11_ == LandmarkKind.SeaStack:
                    // Núcleo de roca (75 % del alto) y talud (25 %) que ensancha la
                    // base y la une al fondo: nunca un cilindro (§13.5).
                    double reach = _outline(l, x, y, z, dist);
                    if (dist >= reach)
                    {
                        continue;
                    }
                    double s = 0.75 * _smooth(reach * 0.75, reach * 0.25, dist) + 0.25 * _smooth(reach, reach * 0.6, dist);
                    double top = l.A + 2L * (1L - (dist / reach) * (dist / reach));
                    h = System.Math.Max(h, h + (top - h) * s);
                    break;
                case var c12_ when c12_ == LandmarkKind.FlagshipIsland:
                    double reach2 = _outline(l, x, y, z, dist);
                    if (dist >= reach2)
                    {
                        continue;
                    }
                    // La pared ocupa al menos la mitad del alto en horizontal (§13.5).
                    double wall = System.Math.Min(System.Math.Max(0.2 * reach2, 0.5 * l.A), 0.6 * reach2);
                    double s2 = _smooth(reach2, reach2 - wall, dist);
                    double top2 = l.A + 3L * (1L - (dist / reach2) * (dist / reach2));
                    h = System.Math.Max(h, h + (top2 - h) * s2);
                    break;
                case var c13_ when c13_ == LandmarkKind.Volcano:
                    if (dist >= l.Radius)
                    {
                        continue;
                    }
                    double rimTop = l.B + l.A * D.Pow(1L - (l.C / l.Radius), 1.3);
                    if (dist < l.C)
                    {
                        double q = dist / l.C;
                        h = rimTop - l.D_ * (1L - q * q);
                    }
                    else
                    {
                        double cone = l.B + l.A * D.Pow(1L - (dist / l.Radius), 1.3);
                        h = System.Math.Max(h, cone);
                    }
                    break;
                case var c14_ when c14_ == LandmarkKind.MountainLake:
                    double r = l.Radius;
                    double edge = r * 1.05;
                    double blendRun = LakeBlend(l);
                    if (dist >= edge + blendRun + 14L)
                    {
                        continue;
                    }
                    double level = l.A;
                    double lip = _lip(l, x, y, z, dist);
                    double rim = l.C;
                    if (l.D_ > 0L)
                    {
                        // La salida: el borde baja hasta el labio (la cascada sale ahí).
                        rim *= 1L - _smooth(0.9, 0.99, _towards(l, x, y, z, dist));
                    }
                    // La cuenca llega a nivel + labio justo en el radio del agua
                    // (§13.3: el agua nunca flota) y sube hasta el reborde en 1,05 r.
                    // De r al reborde la orilla sube suave (pendiente ≤ 0,3): con
                    // 0,05 r quedaba una banda empinada y oscura alrededor del agua.
                    double top3 = System.Math.Max(rim, lip);
                    double shoreEnd = System.Math.Max(edge, r + ((top3 - lip) / 0.3));
                    double inside = default;
                    if (dist <= r)
                    {
                        double q = dist / r;
                        double deep = LakeDepth(l);
                        inside = level - deep + (deep + lip) * q * q;
                    }
                    else
                    {
                        double t2 = System.Math.Min((dist - r) / (shoreEnd - r), 1.0);
                        inside = level + lip + (top3 - lip) * t2;
                    }
                    if (l.C <= 0L)
                    {
                        // Lago cráter: las paredes del volcán ya lo encierran.
                        double blend = _smooth(r * 1.3, r * 0.9, dist);
                        h = System.Math.Max(h, inside) + (inside - System.Math.Max(h, inside)) * blend;
                    }
                    else if (dist <= shoreEnd)
                    {
                        h = inside;
                    }
                    else
                    {
                        // Afuera se funde con el terreno en una franja ancha (nunca un
                        // escalón ni una terraza plana): pendiente suave de la orilla.
                        double t2 = _smooth(shoreEnd + blendRun, shoreEnd, dist);
                        h += (level + top3 - h) * t2;
                    }
                    break;
                case var c15_ when c15_ == LandmarkKind.Canyon:
                    if (dist > l.Radius)
                    {
                        continue;
                    }
                    _toPath(l, x, y, z);
                    double side2 = _path[0];
                    double along2 = _path[1];
                    double total = _path[2];
                    double half = l.A / 2L;
                    double wallRun = l.B * 0.8;
                    if (side2 >= half + wallRun)
                    {
                        continue;
                    }
                    double f = 1.0;
                    if (side2 > half)
                    {
                        double t2 = 1L - ((side2 - half) / wallRun);
                        double s3 = t2 * 4L;
                        f = (System.Math.Floor((double)s3) + _smooth(0.75, 1.0, s3 - System.Math.Floor((double)s3))) / 4L;
                    }
                    // Se cierra suave en las puntas.
                    f *= _smooth(0.0, 150.0, along2) * _smooth(0.0, 150.0, total - along2);
                    if (f <= 0L)
                    {
                        continue;
                    }
                    // Fondo a ≥ 4 u: con el relieve chico que vuelve encima (20 %)
                    // no baja del mar.
                    double carved = System.Math.Max(h - l.B * f, 4.0);
                    if (carved < h)
                    {
                        h = carved;
                    }
                    break;
                case var c16_ when c16_ == LandmarkKind.Waterfall:
                    if (dist > l.Radius)
                    {
                        continue;
                    }
                    _toPath(l, x, y, z);
                    double side = _path[0];
                    double along = _path[1];
                    double w = l.A / 2L;
                    if (side >= w + 20L)
                    {
                        continue;
                    }
                    // Una canaleta para que el agua corra por dentro.
                    double groove = _smooth(w + 2L, w * 0.4, side) * _smooth(0.0, 6.0, along);
                    h -= 1.2 * groove;
                    break;
                case var c17_ when c17_ == LandmarkKind.Arch:
                    break;
                case var c21_ when c21_ == LandmarkKind.Sinkhole:
                    if (dist < l.Radius) h = Domain.Sinkhole.Shape(h, l.B, l.A, l.C, dist, _around(l, x, y, z));
                    break;
                default: throw new DartStateError("switch");
            }
        }
        // Guarda (§13.3): ningún otro modificador (la poza de una cascada
        // corta, un cañón) deja la orilla de un lago bajo su agua.
        for (long k = (long)_cellStart[c]; k < end; k++)
        {
            long i = (long)_cellIds[k];
            var l = ls[i] ?? Landmark(i);
            if (l.Kind != LandmarkKind.MountainLake)
            {
                continue;
            }
            double dist = _dist(x, y, z, l.X, l.Y, l.Z);
            double r = l.Radius;
            double edge = r * 1.05;
            if (dist > edge + 40L)
            {
                continue;
            }
            double lip = _lip(l, x, y, z, dist);
            // Dentro de la cuenca, su propio perfil (la poza de abajo no la
            // muerde); afuera, nivel + labio bajando 4:1.
            double floor = default;
            if (dist <= r)
            {
                double q = dist / r;
                double deep = LakeDepth(l);
                floor = l.A - deep + (deep + lip) * q * q;
            }
            else
            {
                floor = l.A + lip - System.Math.Max(0.0, dist - edge) * 4L;
            }
            if (h < floor)
            {
                h = floor;
            }
        }
        return h;
    }

    /// <summary>
    /// Cuánto queda la orilla sobre el agua en el radio del lago: 0,8 u, y
    /// 0,4 u del lado de la salida de la cascada (§13.3).
    /// Hondura del lago (`worldgen.md` §13.3): [Landmark.b], pero el fondo
    /// nunca baja de [lakeFloorAboveSea] sobre el mar. Una poza baja al pie
    /// de una cascada junto a la costa llegaba a −1,3 u: bajo cero el
    /// terreno y la física la tomaban por mar, y el agua se «hundía» en el
    /// hoyo (lo que nadaba se caía y volvía a subir).
    /// </summary>
    public static double LakeDepth(global::Worldloom.Features.Planet.Domain.Landmark l)
    {
        return System.Math.Max(0.0, System.Math.Min(l.B, l.A - LakeFloorAboveSea));
    }

    /// <summary>El ángulo de (x, y, z) alrededor de la hoya [l], contado desde su cascada.</summary>
    static double _around(global::Worldloom.Features.Planet.Domain.Landmark l, double x, double y, double z)
    {
        // La misma base que `AtlasBuilder._basis`, sin crear vectores.
        double hx = 0, hy = 1;
        if (System.Math.Abs(l.Y) >= 0.9) { hx = 1; hy = 0; }
        double ax = l.Y * 0 - l.Z * hy, ay = l.Z * hx - l.X * 0, az = l.X * hy - l.Y * hx;
        double n = System.Math.Sqrt(ax * ax + ay * ay + az * az); ax /= n; ay /= n; az /= n;
        double bx = l.Y * az - l.Z * ay, by = l.Z * ax - l.X * az, bz = l.X * ay - l.Y * ax;
        double a = System.Math.Atan2(x * bx + y * by + z * bz, x * ax + y * ay + z * az) - l.D_;
        return a < 0 ? a + 2 * System.Math.PI : a;
    }

    public double _lip(global::Worldloom.Features.Planet.Domain.Landmark l, double x, double y, double z, double dist)
    {
        if (l.D_ <= 0L)
        {
            return 0.8;
        }
        return 0.8 - 0.4 * _smooth(0.9, 0.99, _towards(l, x, y, z, dist));
    }

    /// <summary>Distancia (u) entre dos direcciones unitarias (cuerda × radio).</summary>
    public double _dist(double ax, double ay, double az, double bx, double by, double bz)
    {
        double dx = ax - bx;
        double dy = ay - by;
        double dz = az - bz;
        return System.Math.Sqrt(dx * dx + dy * dy + dz * dz) * Radius;
    }

    public double Distance(Vector3 a, Vector3 b)
    {
        return _dist(a.X, a.Y, a.Z, b.X, b.Y, b.Z);
    }

    /// <summary>Radio del contorno irregular de una isla en la dirección del punto.</summary>
    public double _outline(global::Worldloom.Features.Planet.Domain.Landmark l, double x, double y, double z, double dist)
    {
        if (dist < 1e-9)
        {
            return l.Radius;
        }
        // Ángulo en el plano tangente.
        double[] e = _axes;
        _basisInto(l.X, l.Y, l.Z, e);
        double dx = x - l.X;
        double dy = y - l.Y;
        double dz = z - l.Z;
        double u = dx * e[0] + dy * e[1] + dz * e[2];
        double v = dx * e[3] + dy * e[4] + dz * e[5];
        double th = System.Math.Atan2(v, u);
        return l.Radius * (1L + 0.16 * System.Math.Sin(3L * th + l.B) + 0.09 * System.Math.Sin(5L * th + l.B * 2.3));
    }

    /// <summary>Coseno entre (punto − centro) y la salida de un lago.</summary>
    public double _towards(global::Worldloom.Features.Planet.Domain.Landmark l, double x, double y, double z, double dist)
    {
        if (dist < 1e-6 || l.Path.Length < 3)
        {
            return 0.0;
        }
        double dx = x - l.X;
        double dy = y - l.Y;
        double dz = z - l.Z;
        double len = System.Math.Sqrt(dx * dx + dy * dy + dz * dz);
        return (dx * l.Path[0] + dy * l.Path[1] + dz * l.Path[2]) / len;
    }

    /// <summary>
    /// Distancia lateral a la polilínea, posición a lo largo y largo total
    /// (todo en u). Los deja en [_path].
    /// </summary>
    public void _toPath(global::Worldloom.Features.Planet.Domain.Landmark l, double x, double y, double z)
    {
        double[] p = l.Path;
        long n = D.DivInt(p.Length, 4);
        double best = DartDouble.Infinity;
        double bestAlong = 0.0;
        double acc = 0.0;
        for (long i = 0; i < n - 1; i++)
        {
            double ax = p[i * 4];
            double ay = p[i * 4 + 1];
            double az = p[i * 4 + 2];
            double bx = p[i * 4 + 4];
            double by = p[i * 4 + 5];
            double bz = p[i * 4 + 6];
            double sx = bx - ax;
            double sy = by - ay;
            double sz = bz - az;
            double len2 = sx * sx + sy * sy + sz * sz;
            double t = (len2 < 1e-18) ? 0.0 : ((x - ax) * sx + (y - ay) * sy + (z - az) * sz) / len2;
            if (t < 0L)
            {
                t = 0.0;
            }
            if (t > 1L)
            {
                t = 1.0;
            }
            double qx = ax + sx * t - x;
            double qy = ay + sy * t - y;
            double qz = az + sz * t - z;
            double d2 = qx * qx + qy * qy + qz * qz;
            double segLen = System.Math.Sqrt(len2) * Radius;
            if (d2 < best)
            {
                best = d2;
                bestAlong = acc + t * segLen;
            }
            acc += segLen;
        }
        _path[0] = System.Math.Sqrt(best) * Radius;
        _path[1] = bestAlong;
        _path[2] = acc;
    }

    public static (DartList<double>, DartList<double>) _basis(double x, double y, double z)
    {
        double[] e = new double[6L];
        _basisInto(x, y, z, e);
        return (DartTyped.Float64ListSublistView(e, 0L, 3L), DartTyped.Float64ListSublistView(e, 3L));
    }

    public static void _basisInto(double x, double y, double z, double[] @out)
    {
        double ax = 0.0;
        double ay = 1.0;
        double az = 0.0;
        if (System.Math.Abs(y) > 0.9)
        {
            ax = 1.0;
            ay = 0.0;
        }
        double e1x = ay * z - az * y;
        double e1y = az * x - ax * z;
        double e1z = ax * y - ay * x;
        double l = System.Math.Sqrt(e1x * e1x + e1y * e1y + e1z * e1z);
        e1x /= l;
        e1y /= l;
        e1z /= l;
        @out[0] = e1x;
        @out[1] = e1y;
        @out[2] = e1z;
        @out[3] = y * e1z - z * e1y;
        @out[4] = z * e1x - x * e1z;
        @out[5] = x * e1y - y * e1x;
    }

    /// <summary>
    /// Ancho de la franja en que un lago se funde con el terreno: el doble
    /// de su radio, entre 40 u (pozas) y 300 u.
    /// </summary>
    public static double LakeBlend(global::Worldloom.Features.Planet.Domain.Landmark l)
    {
        return D.Clamp((double)(l.Radius * 2L), 40.0, 300.0);
    }

    public static double _smooth(double e0, double e1, double v)
    {
        double t = (v - e0) / (e1 - e0);
        if (t < 0L)
        {
            t = 0.0;
        }
        if (t > 1L)
        {
            t = 1.0;
        }
        return t * t * (3L - 2L * t);
    }

    /// <summary>Hasta dónde llega un punto de interés (para las celdas).</summary>
    public double _reach(global::Worldloom.Features.Planet.Domain.Landmark l)
    {
        return ((double)(l.Kind switch
        {
            var c18_ when (c18_ == LandmarkKind.FlagshipIsland || c18_ == LandmarkKind.SeaStack) => l.Radius * 1.3,
            var c19_ when c19_ == LandmarkKind.MountainLake => l.Radius * 1.05 + LakeBlend(l) + 14L,
            var c20_ when (c20_ == LandmarkKind.Canyon || c20_ == LandmarkKind.Waterfall) => l.Radius + 20L,
            _ => l.Radius,
        }));
    }

    /// <summary>La celda de una dirección (no hace falta que sea unitaria).</summary>
    public static long CellOf(double x, double y, double z)
    {
        double ax = System.Math.Abs(x);
        double ay = System.Math.Abs(y);
        double az = System.Math.Abs(z);
        long face = default;
        double u = default;
        double v = default;
        if (ax >= ay && ax >= az)
        {
            face = (x > 0L) ? 0L : 1L;
            u = y / ax;
            v = z / ax;
        }
        else if (ay >= az)
        {
            face = (y > 0L) ? 2L : 3L;
            u = x / ay;
            v = z / ay;
        }
        else
        {
            face = (z > 0L) ? 4L : 5L;
            u = x / az;
            v = y / az;
        }
        const long n = 28;
        long i = D.Floor(((u + 1L) * 0.5 * n));
        long j = D.Floor(((v + 1L) * 0.5 * n));
        if (i > n - 1)
        {
            i = n - 1;
        }
        if (j > n - 1)
        {
            j = n - 1;
        }
        return (face * n + i) * n + j;
    }

    /// <summary>Dirección unitaria del punto (fu, fv) ∈ [0,1]² de la celda.</summary>
    public static Vector3 CellPoint(long cell, double fu, double fv)
    {
        const long n = 28;
        long face = D.DivInt(cell, (n * n));
        long i = D.Mod((D.DivInt(cell, n)), n);
        long j = D.Mod(cell, n);
        double u = ((i + fu) / n) * 2L - 1L;
        double v = ((j + fv) / n) * 2L - 1L;
        Vector3 p = ((Vector3)(face switch
        {
            0 => Vector3.Create(1.0, u, v),
            1 => Vector3.Create(-1.0, u, v),
            2 => Vector3.Create(u, 1.0, v),
            3 => Vector3.Create(u, -1.0, v),
            4 => Vector3.Create(u, v, 1.0),
            _ => Vector3.Create(u, v, -1.0),
        }));
        p.Normalize();
        return p;
    }

    /// <summary>
    /// Celdas que pueden tener algo a ≤ [range] u de (x, y, z), muestreando
    /// un disco con paso menor que media celda.
    /// </summary>
    public IEnumerable<long> _cellsAround(double x, double y, double z, double range)
    {
        var @out = DartSet<long>.Of(new long[] { CellOf(x, y, z) });
        var (e1, e2) = _basis(x, y, z);
        // Paso chico: en las esquinas del cubo las celdas se angostan.
        const double step = 110.0;
        long steps = D.Ceil((range / step));
        for (long a = -steps; a <= steps; a++)
        {
            for (long b = -steps; b <= steps; b++)
            {
                double da = a * step;
                double db = b * step;
                if (da * da + db * db > (range + step) * (range + step))
                {
                    continue;
                }
                double k = 1L / Radius;
                @out.Add(CellOf(x + (e1[0] * da + e2[0] * db) * k, y + (e1[1] * da + e2[1] * db) * k, z + (e1[2] * da + e2[2] * db) * k));
            }
        }
        return @out;
    }

    /// <summary>
    /// Celdas que toca un punto de interés: el disco de su alcance, o un
    /// tubo alrededor de su polilínea.
    /// </summary>
    public DartSet<long> _cellsOf(global::Worldloom.Features.Planet.Domain.Landmark l, double reach)
    {
        if (l.Path.Length >= 8 && ((l.Kind == LandmarkKind.Canyon) || (l.Kind == LandmarkKind.Waterfall)))
        {
            var @out = new DartSet<long>();
            double[] p = l.Path;
            for (long i = 0; i < (D.DivInt(p.Length, 4)); i++)
            {
                @out.AddAll(_cellsAround(p[i * 4], p[i * 4 + 1], p[i * 4 + 2], reach - l.Radius + 150L));
            }
            // Puntos intermedios de tramos largos.
            for (long i = 0; i < (D.DivInt(p.Length, 4)) - 1; i++)
            {
                for (double t = 0.25; t < 1L; t += 0.25)
                {
                    double mx = p[i * 4] + (p[i * 4 + 4] - p[i * 4]) * t;
                    double my = p[i * 4 + 1] + (p[i * 4 + 5] - p[i * 4 + 1]) * t;
                    double mz = p[i * 4 + 2] + (p[i * 4 + 6] - p[i * 4 + 2]) * t;
                    @out.AddAll(_cellsAround(mx, my, mz, reach - l.Radius + 150L));
                }
            }
            return @out;
        }
        return _cellsAround(l.X, l.Y, l.Z, reach).ToSet();
    }

    public (int[], int[]) _index(DartList<global::Worldloom.Features.Planet.Domain.Landmark> list, System.Func<global::Worldloom.Features.Planet.Domain.Landmark, double> r)
    {
        var cells = DartList<DartList<long>>.Filled(CellCount, null);
        foreach (var l in list)
        {
            foreach (long c in _cellsOf(l, r(l)))
            {
                (cells[c] ??= new DartList<long>()).Add(l.Id);
            }
        }
        int[] start = new int[CellCount + 1];
        for (long c = 0; c < CellCount; c++)
        {
            start[c + 1] = (int)((long)start[c] + ((cells[c] is { } t23_ ? ((long?)t23_.Length) : default(long?)) ?? 0));
        }
        int[] ids = new int[(long)start[CellCount]];
        for (long c = 0; c < CellCount; c++)
        {
            var l = cells[c];
            if (l is not null)
            {
                ids.SetAll((long)start[c], l);
            }
        }
        return (start, ids);
    }

    /// <summary>
    /// Todo el atlas en números (para comparar mundos byte a byte y para
    /// guardarlo en caché). Es el mismo arreglo que viaja entre isolates: no
    /// lo modifiques.
    /// </summary>
    public double[] Encode()
    {
        return _data;
    }

    public static double[] _encode(DartList<global::Worldloom.Features.Planet.Domain.Landmark> landmarks, DartList<global::Worldloom.Features.Planet.Domain.Site> sites)
    {
        var @out = DartList<double>.Of(new double[] { (double)Version, (double)landmarks.Length });
        foreach (var l in landmarks)
        {
            @out.AddAll(D.Build(new DartList<double>(), l24_ =>
            {
                l24_.Add((double)l.Kind.Index);
                l24_.Add(l.X);
                l24_.Add(l.Y);
                l24_.Add(l.Z);
                l24_.Add(l.Radius);
                l24_.Add(l.TopHeight);
                l24_.Add((double)l.ContinentId);
                l24_.Add(l.A);
                l24_.Add(l.B);
                l24_.Add(l.C);
                l24_.Add(l.D_);
                l24_.Add((double)l.Parent);
                l24_.Add((double)l.Path.Length);
                l24_.AddAll(l.Path);
                l24_.Add((double)l.Anchors.Length);
                foreach (var a in l.Anchors)
                {
                    l24_.AddAll(DartList<double>.Of(new double[] { (double)a.Kind.Index, a.X, a.Y, a.Z, a.Height }));
                }
            }));
        }
        @out.Add((double)sites.Length);
        foreach (var s in sites)
        {
            @out.AddAll(DartList<double>.Of(new double[]
            {
                (double)s.Kind.Index,
                s.X,
                s.Y,
                s.Z,
                s.Radius,
                s.Flatness,
                s.Height,
                (double)s.LandmarkId,
            }));
        }
        return DartTyped.Float64ListFromList(@out);
    }

    /// <summary>Dónde empieza cada registro (puntos de interés y luego sitios).</summary>
    public static int[] _scan(double[] data)
    {
        long nl = D.ToInt(data[1]);
        DartList<long> @out = new DartList<long>();
        long k = 2;
        for (long n = 0; n < nl; n++)
        {
            @out.Add(k);
            k += 12L;
            k += D.ToInt(data[k]) + 1;
            // polilínea
            k += D.ToInt(data[k]) * 5 + 1;
            // anclas
        }
        long ns = D.ToInt(data[k++]);
        for (long n = 0; n < ns; n++)
        {
            @out.Add(k);
            k += 8L;
        }
        return DartTyped.Int32ListFromList(@out);
    }

    public global::Worldloom.Features.Planet.Domain.Landmark _readLandmark(long id)
    {
        double[] data = _data;
        long k = (long)_offsets[id];
        double next()
        {
            return data[k++];
        }
        var kind = LandmarkKind.Values[D.ToInt(next())];
        double x = next();
        double y = next();
        double z = next();
        double r = next();
        double top = next();
        long cont = D.ToInt(next());
        double a = next();
        double b = next();
        double c = next();
        double d = next();
        long parent = D.ToInt(next());
        long pl = D.ToInt(next());
        double[] path = DartTyped.Float64ListFromList(data.Sublist(k, k + pl));
        k += pl;
        var anchors = D.Build(new DartList<Anchor>(), l25_ =>
        {
            for (long m = D.ToInt(next()); m > 0; m--)
            {
                l25_.Add(new Anchor(AnchorKind.Values[D.ToInt(next())], next(), next(), next(), next()));
            }
        });
        var o26_ = new global::Worldloom.Features.Planet.Domain.Landmark(kind: kind, x: x, y: y, z: z, radius: r, topHeight: top, continentId: cont, a: a, b: b, c: c, d: d, path: path, parent: parent, anchors: anchors);
        o26_.Id = id;
        return o26_;
    }

    public global::Worldloom.Features.Planet.Domain.Site _readSite(long id)
    {
        double[] data = _data;
        long k = (long)_offsets[_landmarkCount + id];
        double next()
        {
            return data[k++];
        }
        var o27_ = new global::Worldloom.Features.Planet.Domain.Site(kind: SiteKind.Values[D.ToInt(next())], x: next(), y: next(), z: next(), radius: next(), flatness: next(), height: next(), landmarkId: D.ToInt(next()));
        o27_.Id = id;
        return o27_;
    }

    /// <summary>Lo inverso de [encode] (null si la versión no coincide).</summary>
    public static WorldAtlas Decode(double[] data, long seed, double radius, global::Worldloom.Features.Planet.Domain.Worldgen.Continents continents)
    {
        if (data.Length < 2 || (D.ToInt(data[0]) != Version))
        {
            return null;
        }
        return new WorldAtlas(default(WorldAtlas.CtorDecoded), seed, radius, continents, data);
    }
}

/// <summary>Los objetos de un atlas armados en un isolate (no viajan con él).</summary>
public partial class WorldAtlasLive
{
    public readonly DartList<Landmark> Landmarks;
    public readonly DartList<global::Worldloom.Features.Planet.Domain.Site> Sites;
    public SpatialHash All;
    public SpatialHash Site;

    public WorldAtlasLive(long landmarks, long sites)
    {
        this.Landmarks = DartList<Landmark>.Filled(landmarks, null);
        this.Sites = DartList<global::Worldloom.Features.Planet.Domain.Site>.Filled(sites, null);
    }
}

/// <summary>
/// Rejilla 3D de cubos de [size] u para buscar por cercanía (sin los
/// bordes raros de las caras del cubo-esfera).
/// </summary>
public partial class SpatialHash
{
    public readonly double Radius;
    public readonly double Size;
    public readonly DartMap<long, DartList<long>> _cells = new DartMap<long, DartList<long>>();

    public SpatialHash(double radius, double size = 2500.0)
    {
        this.Radius = radius;
        this.Size = size;
    }

    public long _key(long i, long j, long k)
    {
        return ((i + 1024) * 2048 + (j + 1024)) * 2048 + (k + 1024);
    }

    public void Add(long id, double x, double y, double z)
    {
        long k = _key(D.Floor(((x * Radius) / Size)), D.Floor(((y * Radius) / Size)), D.Floor(((z * Radius) / Size)));
        (_cells[k] ??= new DartList<long>()).Add(id);
    }

    /// <summary>
    /// Llama a [f] con cada id de los cubos que pueden tener algo a
    /// ≤ [range] u (sin repetir: cada id está en un solo cubo).
    /// </summary>
    public void Visit(double x, double y, double z, double range, System.Action<long> f)
    {
        double px = x * Radius;
        double py = y * Radius;
        double pz = z * Radius;
        long i0 = D.Floor(((px - range) / Size));
        long i1 = D.Floor(((px + range) / Size));
        long j0 = D.Floor(((py - range) / Size));
        long j1 = D.Floor(((py + range) / Size));
        long k0 = D.Floor(((pz - range) / Size));
        long k1 = D.Floor(((pz + range) / Size));
        for (long i = i0; i <= i1; i++)
        {
            for (long j = j0; j <= j1; j++)
            {
                for (long k = k0; k <= k1; k++)
                {
                    var list = _cells[_key(i, j, k)];
                    if (list is null)
                    {
                        continue;
                    }
                    foreach (long id in list)
                    {
                        f(id);
                    }
                }
            }
        }
    }

    /// <summary>Las listas de los cubos que pueden tener algo a ≤ [range] u.</summary>
    public IEnumerable<DartList<long>> Around(double x, double y, double z, double range)
    {
        double px = x * Radius;
        double py = y * Radius;
        double pz = z * Radius;
        long i0 = D.Floor(((px - range) / Size));
        long i1 = D.Floor(((px + range) / Size));
        long j0 = D.Floor(((py - range) / Size));
        long j1 = D.Floor(((py + range) / Size));
        long k0 = D.Floor(((pz - range) / Size));
        long k1 = D.Floor(((pz + range) / Size));
        for (long i = i0; i <= i1; i++)
        {
            for (long j = j0; j <= j1; j++)
            {
                for (long k = k0; k <= k1; k++)
                {
                    var list = _cells[_key(i, j, k)];
                    if (list is not null)
                    {
                        yield return list;
                    }
                }
            }
        }
    }
}
