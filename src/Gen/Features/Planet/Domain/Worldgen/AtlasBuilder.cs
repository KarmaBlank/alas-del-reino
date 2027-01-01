// Traducido de features/planet/domain/worldgen/atlas_builder.dart.
#nullable disable
namespace Worldloom.Features.Planet.Domain.Worldgen;


/// <summary>
/// Un grupo de puntos de interés que van juntos (un lago con su cascada y
/// su poza, un volcán con su lago cráter). El primero es el principal; en
/// los demás, [Landmark.parent] es el índice dentro del grupo.
/// </summary>
public partial class LandmarkGroup
{
    public readonly DartList<Landmark> Items;

    public LandmarkGroup(DartList<Landmark> items)
    {
        this.Items = items;
    }

    public Landmark Main
    {
        get => ((Landmark)(object)Items.First);
    }
}

/// <summary>Lo que propone una celda (`worldgen.md` §12.1).</summary>
public partial class CellProposal
{
    public readonly long Cell;
    /// <summary>
    /// Candidatos en orden de preferencia (el último suele ser el monolito
    /// de reserva, para la garantía de vista).
    /// </summary>
    public readonly DartList<LandmarkGroup> Groups;
    /// <summary>
    /// Si la celda tira un punto de interés (si no, sus candidatos solo se
    /// usan para la garantía de vista).
    /// </summary>
    public readonly bool Chosen;
    public readonly DartList<Site> Sites;

    public CellProposal(long cell, DartList<LandmarkGroup> groups, bool chosen, DartList<Site> sites)
    {
        this.Cell = cell;
        this.Groups = groups;
        this.Chosen = chosen;
        this.Sites = sites;
    }
}

/// <summary>
/// Arma el [WorldAtlas] de una semilla. Pensado en dos pasos para
/// repartirse en isolates: [proposeFace] (lo caro, una cara del cubo por
/// isolate) y [assemble] (lo que necesita ver todo el planeta, barato).
/// </summary>
public static partial class AtlasBuilder
{
    /// <summary>Distancia mínima entre dos principales, y entre dos del mismo tipo.</summary>
    public const double MinSpacing = 600.0;
    public const double MinSpacingSameKind = 900.0;
    /// <summary>Hasta dónde se mira para la garantía de vista, y a qué altura.</summary>
    public const double ViewRange = 1500.0;
    public const double ViewEye = 60.0;

    /// <summary>Todo en el hilo actual (tests y herramientas).</summary>
    public static WorldAtlas Build(PlanetConfig config)
    {
        return Assemble(config, D.Build(new DartList<CellProposal>(), l1_ =>
        {
            for (long f = 0; f < 6; f++)
            {
                l1_.AddAll(ProposeFace(config, f));
            }
        }));
    }

    /// <summary>Cuántas hoyas lleva un mundo del terreno 2.</summary>
    const int Sinkholes = 9;

    // ---------------------------------------------------------------------
    // Paso 1: candidatos por celda.
    public static DartList<CellProposal> ProposeFace(PlanetConfig config, long face)
    {
        var sampler = new TerrainSampler(config.WithAtlas(null));
        const long n = 28;
        return D.Build(new DartList<CellProposal>(), l2_ =>
        {
            for (long c = face * n * n; c < (face + 1) * n * n; c++)
            {
                l2_.Add(new AtlasBuilderCell(sampler, c).Propose());
            }
        });
    }

    // ---------------------------------------------------------------------
    // Paso 2: elegir, respetar distancias, garantizar la vista y los sitios.
    public static WorldAtlas Assemble(PlanetConfig config, DartList<CellProposal> cells)
    {
        var sampler = new TerrainSampler(config.WithAtlas(null));
        double radius = config.Radius;
        long seed = config.Seed;
        cells.Sort((CellProposal a, CellProposal b) => D.Compare(a.Cell, b.Cell));
        DartList<Landmark> landmarks = new DartList<Landmark>();
        var grid = new SpatialHash(radius);
        DartList<long> mains = new DartList<long>();
        bool fits(Landmark l, bool sameKindRule)
        {
            if (_onMassif(config, l.X, l.Y, l.Z, l.Radius)) return false;
            foreach (var list in grid.Around(l.X, l.Y, l.Z, MinSpacingSameKind))
            {
                foreach (long i in list)
                {
                    var o = landmarks[i];
                    double d = _dist(l, o.X, o.Y, o.Z, radius);
                    if (d < MinSpacing)
                    {
                        return false;
                    }
                    if (sameKindRule && (o.Kind == l.Kind) && d < MinSpacingSameKind)
                    {
                        return false;
                    }
                }
            }
            return true;
        }
        void accept(LandmarkGroup g)
        {
            long @base = landmarks.Length;
            foreach (var l in g.Items)
            {
                landmarks.Add((l.Parent >= 0) ? _reparent(l, @base + l.Parent) : l);
            }
            mains.Add(@base);
            grid.Add(@base, g.Main.X, g.Main.Y, g.Main.Z);
        }
        // Las hoyas primero (`worldgen.md` §22.4): una cerca del inicio y las demás repartidas.
        if (config.Terrain >= 2)
        {
            var hoyas = new DartRandom(seed * 977 + 5);
            // La primera: el mejor sitio cerca del inicio, parejo, no muy alto y a mano.
            var start = TerrainSampler.StartDirection; Vector3 best = null; double least = double.MaxValue;
            for (int tries = 0; tries < 9000; tries++)
            {
                var side = _randomDir(hoyas); side = (side - start * side.Dot(start)).Normalized();
                double away = 1000 + 7000 * hoyas.NextDouble(), t = away / radius;
                var d = (start * System.Math.Cos(t) + side * System.Math.Sin(t)).Normalized();
                if (_onMassif(config, d.X, d.Y, d.Z, 90) || Sinkhole.Cost(sampler, d, 40, 25) is not { } cost) continue;
                cost += away / 250;
                if (cost < least) (least, best) = (cost, d);
            }
            if (best is not null && Sinkhole.Make(sampler, best, hoyas) is { } first && fits(first.Main, sameKindRule: false)) accept(first);
            // Las demás, repartidas.
            for (int tries = 0, made = 1; tries < 40000 && made < Sinkholes; tries++)
            {
                var d = _randomDir(hoyas);
                if (d.Dot(start) > System.Math.Cos(2500 / radius) || Sinkhole.Cost(sampler, d, 24 + tries / 1500.0, System.Math.Max(24, 32 - tries / 3000.0)) is null) continue;
                var g = Sinkhole.Make(sampler, d, hoyas);
                if (!fits(g.Main, sameKindRule: false)) continue;
                accept(g); made++;
            }
        }
        foreach (var p in cells)
        {
            if (!p.Chosen)
            {
                continue;
            }
            foreach (var g in p.Groups)
            {
                if (fits(g.Main, sameKindRule: true))
                {
                    accept(g);
                    break;
                }
            }
        }
        // Garantía de vista: puntos de tierra al azar a 60 u del suelo.
        var byCell = D.Build(new DartMap<long, CellProposal>(), l3_ =>
        {
            foreach (var p in cells)
            {
                l3_[p.Cell] = p;
            }
        });
        var rng = new DartRandom(seed * 131 + 7);
        for (long tries = 0, @checked = 0; @checked < 2000 && tries < 20000; tries++)
        {
            var d = _randomDir(rng);
            double h = sampler.GroundHeight(d.X, d.Y, d.Z);
            if (h <= 0L)
            {
                continue;
            }
            @checked++;
            if (Sees(d, h, landmarks, grid, radius))
            {
                continue;
            }
            var p = byCell[WorldAtlas.CellOf(d.X, d.Y, d.Z)];
            if (p is null)
            {
                continue;
            }
            foreach (var g in p.Groups)
            {
                if (fits(g.Main, sameKindRule: false))
                {
                    accept(g);
                    break;
                }
            }
        }
        var continents = sampler.Plates;
        var sites = _sites(config, cells, landmarks, mains, continents);
        return new WorldAtlas(seed: seed, radius: radius, landmarks: landmarks, sites: sites, continents: continents);
    }

    /// <summary>
    /// Si desde [d] (suelo a [h] u), a 60 u de altura, se ve algún punto de
    /// interés: a ≤ 1500 u y sobre el horizonte.
    /// </summary>
    public static bool Sees(Vector3 d, double h, DartList<Landmark> landmarks, SpatialHash grid, double radius)
    {
        double eye = System.Math.Max(h, (double)0L) + ViewEye;
        double eyeReach = System.Math.Sqrt(2L * radius * eye);
        foreach (var list in grid.Around(d.X, d.Y, d.Z, ViewRange))
        {
            foreach (long i in list)
            {
                var l = landmarks[i];
                double dist = _dist(l, d.X, d.Y, d.Z, radius);
                if (dist > ViewRange)
                {
                    continue;
                }
                double reach = eyeReach + System.Math.Sqrt(2L * radius * System.Math.Max(l.TopHeight, (double)1L));
                if (dist <= reach)
                {
                    return true;
                }
            }
        }
        return false;
    }

    /// <summary>Si pisa la falda de una montaña grande o sus columnas (`worldgen.md` §22.2).</summary>
    static bool _onMassif(PlanetConfig config, double x, double y, double z, double radius)
    {
        if (config.Massifs is null) return false;
        foreach (var m in config.Massifs)
        {
            double away = System.Math.Acos(System.Math.Min(1, x * m.X + y * m.Y + z * m.Z)) * config.Radius;
            if (away < Massif.Reach + radius) return true;
            if (away > Massif.Edge + 400 + radius) continue;
            var (cu, cv) = m.Columns; var c = m.Direction(cu, cv);
            if (System.Math.Acos(System.Math.Min(1, x * c.X + y * c.Y + z * c.Z)) * config.Radius < Massif.ColumnsReach + radius) return true;
        }
        return false;
    }

    public static Landmark _reparent(Landmark l, long parent)
    {
        return new Landmark(kind: l.Kind, x: l.X, y: l.Y, z: l.Z, radius: l.Radius, topHeight: l.TopHeight, continentId: l.ContinentId, a: l.A, b: l.B, c: l.C, d: l.D_, path: l.Path, parent: parent, anchors: l.Anchors);
    }

    public static DartList<Site> _sites(PlanetConfig config, DartList<CellProposal> cells, DartList<Landmark> landmarks, DartList<long> mains, Continents continents)
    {
        double radius = config.Radius;
        DartRandom rngOf(long id)
        {
            return new DartRandom(config.Seed * 7349 + id * 31 + 3);
        }
        DartList<Site> sites = new DartList<Site>();
        // De los puntos de interés: nidos, santuarios y ruinas.
        foreach (long i in mains)
        {
            var l = landmarks[i];
            var rng2 = rngOf(i);
            var @char = continents.Plates[l.ContinentId].Character;
            Anchor anchor(AnchorKind k)
            {
                foreach (var a in l.Anchors)
                {
                    if (a.Kind == k)
                    {
                        return a;
                    }
                }
                return null;
            }
            void add(SiteKind k, Anchor a, double r)
            {
                if (a is null)
                {
                    return;
                }
                sites.Add(new Site(kind: k, x: a.X, y: a.Y, z: a.Z, radius: r, flatness: 0.0, height: a.Height, landmarkId: i));
            }
            switch (l.Kind)
            {
                case var c4_ when c4_ == LandmarkKind.Spire:
                    if ((@char == ContinentCharacter.Highlands) || (@char == ContinentCharacter.Fjords) || rng2.NextDouble() < 0.5)
                    {
                        add(SiteKind.Nest, anchor(AnchorKind.Top), 8.0);
                    }
                    if (rng2.NextDouble() < 0.3)
                    {
                        add(SiteKind.Ruin, anchor(AnchorKind.Foot), 80.0);
                    }
                    break;
                case var c5_ when c5_ == LandmarkKind.FlagshipIsland:
                    add(SiteKind.Sanctuary, anchor(AnchorKind.Top), 20.0);
                    if (rng2.NextDouble() < 0.35)
                    {
                        add(SiteKind.Ruin, anchor(AnchorKind.Top), 60.0);
                    }
                    break;
                case var c6_ when c6_ == LandmarkKind.Arch:
                    if (rng2.NextDouble() < 0.5)
                    {
                        add(SiteKind.Sanctuary, anchor(AnchorKind.Top), 6.0);
                    }
                    break;
                case var c7_ when c7_ == LandmarkKind.Canyon:
                    if (rng2.NextDouble() < 0.35)
                    {
                        add(SiteKind.Ruin, anchor(AnchorKind.Top), 70.0);
                    }
                    break;
                case var c8_ when c8_ == LandmarkKind.Volcano:
                    add(SiteKind.Sanctuary, anchor(AnchorKind.Top), 12.0);
                    break;
                case var c9_ when c9_ == LandmarkKind.MountainLake:
                    if (rng2.NextDouble() < 0.2)
                    {
                        add(SiteKind.Sanctuary, anchor(AnchorKind.Shore), 10.0);
                    }
                    break;
                case var c10_ when c10_ == LandmarkKind.SeaStack:
                    if (rng2.NextDouble() < 0.3)
                    {
                        add(SiteKind.Nest, anchor(AnchorKind.Top), 6.0);
                    }
                    break;
                case var c11_ when c11_ == LandmarkKind.Waterfall:
                    break;
                default: throw new DartStateError("switch");
            }
        }
        // De las celdas: asentamientos, pistas, arenas, árboles gigantes. Lejos
        // de los puntos de interés que cambian el terreno.
        var all = new SpatialHash(radius);
        for (long i = 0; i < landmarks.Length; i++)
        {
            all.Add(i, landmarks[i].X, landmarks[i].Y, landmarks[i].Z);
        }
        bool clear(Site s)
        {
            if (_onMassif(config, s.X, s.Y, s.Z, s.Radius)) return false;
            foreach (var list in all.Around(s.X, s.Y, s.Z, 900.0))
            {
                foreach (var l in list.Map((System.Func<long, Landmark>)((long i) => landmarks[i])))
                {
                    if ((!l.ShapesTerrain) && (l.Kind != LandmarkKind.Arch))
                    {
                        continue;
                    }
                    if (_dist(l, s.X, s.Y, s.Z, radius) < l.Radius * 1.4 + s.Radius)
                    {
                        return false;
                    }
                }
            }
            return true;
        }
        DartList<Site> settlements = new DartList<Site>();
        foreach (var p in cells)
        {
            foreach (var s in p.Sites)
            {
                if (!clear(s))
                {
                    continue;
                }
                if (s.Kind == SiteKind.Settlement)
                {
                    bool close = false;
                    foreach (var o in settlements)
                    {
                        if (_dist2(o, s, radius) < 400L)
                        {
                            close = true;
                            break;
                        }
                    }
                    if (close)
                    {
                        continue;
                    }
                    settlements.Add(s);
                }
                sites.Add(s);
            }
        }
        // Ciudades: 5–8 sitios grandes, lejos entre sí, uno en el inicio.
        var rng = rngOf(-1L);
        long want = 5 + rng.NextInt(4L);
        var ranked = D.Build(new DartList<Site>(), l12_ =>
        {
            l12_.AddAll(settlements);
        });
        ranked.Sort((Site a, Site b) => D.Compare((b.Flatness + (b.Radius / 400L)), a.Flatness + (a.Radius / 400L)));
        DartList<Site> cities = new DartList<Site>();
        foreach (var s in ranked)
        {
            if (continents.ContinentAt(s.X, s.Y, s.Z).Id == continents.StartId)
            {
                cities.Add(s);
                break;
            }
        }
        foreach (var s in ranked)
        {
            if (cities.Length >= want)
            {
                break;
            }
            if (cities.Contains(s))
            {
                continue;
            }
            if (cities.Every((Site c) => _dist2(c, s, radius) > 3000L))
            {
                cities.Add(s);
            }
        }
        foreach (var c in cities)
        {
            c.Radius = 200.0;
        }
        // Ruinas: al menos dos por continente con tierra.
        foreach (var cont in continents.Plates)
        {
            if (cont.Character == ContinentCharacter.OpenSea)
            {
                continue;
            }
            long count = sites.Where((Site s) => (s.Kind == SiteKind.Ruin) && (continents.ContinentAt(s.X, s.Y, s.Z).Id == cont.Id)).Length;
            if (count >= 2)
            {
                continue;
            }
            foreach (long i in mains)
            {
                if (count >= 2)
                {
                    break;
                }
                var l = landmarks[i];
                if ((l.ContinentId != cont.Id) || l.Anchors.IsEmpty)
                {
                    continue;
                }
                if (sites.Any((Site s) => (s.Kind == SiteKind.Ruin) && (s.LandmarkId == i)))
                {
                    continue;
                }
                var a = ((Anchor)(object)l.Anchors.Last);
                sites.Add(new Site(kind: SiteKind.Ruin, x: a.X, y: a.Y, z: a.Z, radius: 60.0, flatness: 0.0, height: a.Height, landmarkId: i));
                count++;
            }
            foreach (var s in settlements)
            {
                if (count >= 2)
                {
                    break;
                }
                if (continents.ContinentAt(s.X, s.Y, s.Z).Id != cont.Id)
                {
                    continue;
                }
                if (cities.Contains(s))
                {
                    continue;
                }
                sites.Add(new Site(kind: SiteKind.Ruin, x: s.X, y: s.Y, z: s.Z, radius: s.Radius, flatness: s.Flatness, height: s.Height));
                count++;
            }
        }
        return sites;
    }

    public static double _dist(Landmark l, double x, double y, double z, double r)
    {
        double dx = l.X - x;
        double dy = l.Y - y;
        double dz = l.Z - z;
        return System.Math.Sqrt(dx * dx + dy * dy + dz * dz) * r;
    }

    public static double _dist2(Site a, Site b, double r)
    {
        double dx = a.X - b.X;
        double dy = a.Y - b.Y;
        double dz = a.Z - b.Z;
        return System.Math.Sqrt(dx * dx + dy * dy + dz * dz) * r;
    }

    public static Vector3 _randomDir(DartRandom rng)
    {
        while (true)
        {
            var v = Vector3.Create(rng.NextDouble() * 2L - 1L, rng.NextDouble() * 2L - 1L, rng.NextDouble() * 2L - 1L);
            double l = v.Length2;
            if (l > 0.01 && l <= 1L)
            {
                v.Normalize();
                return v;
            }
        }
    }

    public static (Vector3, Vector3) _basis(Vector3 n)
    {
        Vector3 helper = (System.Math.Abs(n.Y) < 0.9) ? Vector3.Create(0.0, 1.0, 0.0) : Vector3.Create(1.0, 0.0, 0.0);
        var e1 = n.Cross(helper);
        e1.Normalize();
        var e2 = n.Cross(e1);
        e2.Normalize();
        return (e1, e2);
    }
}

/// <summary>Las pruebas de una celda (5 × 5 muestras de la forma grande).</summary>
public partial class AtlasBuilderCell
{
    public static readonly DartMap<ContinentCharacter, DartMap<LandmarkKind, double>> _weights = new DartMap<ContinentCharacter, DartMap<LandmarkKind, double>>
    {
        { ContinentCharacter.Meadows, new DartMap<LandmarkKind, double>
        {
            { LandmarkKind.MountainLake, 1.5 },
            { LandmarkKind.Arch, 1.5 },
            { LandmarkKind.FlagshipIsland, 1.5 },
            { LandmarkKind.SeaStack, 1.0 },
            { LandmarkKind.Spire, 0.8 },
            { LandmarkKind.Canyon, 0.5 },
        } },
        { ContinentCharacter.Highlands, new DartMap<LandmarkKind, double>
        {
            { LandmarkKind.Spire, 4.0 },
            { LandmarkKind.MountainLake, 3.0 },
            { LandmarkKind.Canyon, 1.0 },
            { LandmarkKind.Arch, 0.5 },
        } },
        { ContinentCharacter.Archipelago, new DartMap<LandmarkKind, double>
        {
            { LandmarkKind.FlagshipIsland, 4.0 },
            { LandmarkKind.SeaStack, 3.0 },
            { LandmarkKind.Arch, 3.0 },
            { LandmarkKind.MountainLake, 0.5 },
        } },
        { ContinentCharacter.Volcanic, new DartMap<LandmarkKind, double>
        {
            { LandmarkKind.Volcano, 3.0 },
            { LandmarkKind.Arch, 2.0 },
            { LandmarkKind.Canyon, 1.5 },
            { LandmarkKind.Spire, 1.0 },
            { LandmarkKind.MountainLake, 1.0 },
        } },
        { ContinentCharacter.Mesas, new DartMap<LandmarkKind, double>
        {
            { LandmarkKind.Canyon, 4.0 },
            { LandmarkKind.Arch, 3.0 },
            { LandmarkKind.Spire, 2.0 },
        } },
        { ContinentCharacter.Fjords, new DartMap<LandmarkKind, double>
        {
            { LandmarkKind.MountainLake, 3.0 },
            { LandmarkKind.SeaStack, 2.0 },
            { LandmarkKind.Spire, 2.0 },
            { LandmarkKind.FlagshipIsland, 1.0 },
        } },
        { ContinentCharacter.OpenSea, new DartMap<LandmarkKind, double> { { LandmarkKind.FlagshipIsland, 1.0 }, { LandmarkKind.SeaStack, 1.0 } } },
    };
    public readonly TerrainSampler S;
    public readonly long Cell;
    public readonly DartRandom Rng;
    public readonly double Radius;
    public readonly DartList<Vector3> Dirs = new DartList<Vector3>();
    public readonly DartList<double> Hs = new DartList<double>();
    public global::Worldloom.Features.Planet.Domain.Worldgen.Continent Continent;
    public double Spacing;
    public long Land;

    public AtlasBuilderCell(TerrainSampler s, long cell)
    {
        this.S = s;
        this.Cell = cell;
        this.Rng = new DartRandom(((s.Config.Seed * 73856093) ^ (cell * 19349663)) & 0x7fffffff);
        this.Radius = s.Config.Radius;
        for (long a = 0; a < 5; a++)
        {
            for (long b = 0; b < 5; b++)
            {
                var d = WorldAtlas.CellPoint(Cell, (a + 0.5) / 5L, (b + 0.5) / 5L);
                Dirs.Add(d);
                Hs.Add(S.GroundHeight(d.X, d.Y, d.Z));
            }
        }
        var center = WorldAtlas.CellPoint(Cell, 0.5, 0.5);
        Continent = S.Plates.ContinentAt(center.X, center.Y, center.Z);
        Spacing = (Dirs[0] - Dirs[1]).Length * Radius;
        Land = Hs.Where((double h) => h > 0L).Length;
    }

    public ContinentCharacter Char
    {
        get => Continent.Character;
    }

    public double H(Vector3 d)
    {
        return S.GroundHeight(d.X, d.Y, d.Z);
    }

    public double Range(double a, double b)
    {
        return a + (b - a) * Rng.NextDouble();
    }

    /// <summary>Mueve [d] [dist] u hacia la tangente [t].</summary>
    public Vector3 Move(Vector3 d, Vector3 t, double dist)
    {
        var o13_ = (d + (t * (dist / Radius)));
        o13_.Normalize();
        return o13_;
    }

    public Vector3 Tangent(Vector3 d, double angle)
    {
        var (e1, e2) = AtlasBuilder._basis(d);
        return (e1 * System.Math.Cos(angle)) + (e2 * System.Math.Sin(angle));
    }

    /// <summary>La mayor diferencia con los vecinos de la rejilla (pendiente).</summary>
    public double Roughness(long i)
    {
        long a = D.DivInt(i, 5);
        long b = D.Mod(i, 5);
        double m = 0.0;
        foreach (var it14_ in DartList<(long, long)>.Unmodifiable(new (long, long)[] { (1L, 0L), (-1L, 0L), (0L, 1L), (0L, -1L) }))
        {
            long da = it14_.Item1;
            long db = it14_.Item2;
            long na = a + da;
            long nb = b + db;
            if (na < 0 || na > 4 || nb < 0 || nb > 4)
            {
                continue;
            }
            m = System.Math.Max(m, System.Math.Abs((Hs[na * 5 + nb] - Hs[i])));
        }
        return m / Spacing;
    }

    public CellProposal Propose()
    {
        double chance = (Char == ContinentCharacter.OpenSea) ? 0.3 : 0.9;
        bool chosen = Rng.NextDouble() < chance;
        // Orden de los tipos: al azar, pesado por el carácter.
        var pool = DartMap<LandmarkKind, double>.Of(_weights[Char]);
        DartList<LandmarkKind> order = new DartList<LandmarkKind>();
        while (pool.IsNotEmpty)
        {
            double total = pool.Values.Fold(0.0, (double a, double b) => a + b);
            double pick = Rng.NextDouble() * total;
            foreach (var e in pool.Entries)
            {
                pick -= D.R(e.Value);
                if (pick <= 0L)
                {
                    order.Add(((LandmarkKind)(object)e.Key));
                    break;
                }
            }
            if (pick > 0L)
            {
                order.Add(((LandmarkKind)(object)pool.Keys.Last));
            }
            pool.RemoveOrNull(((LandmarkKind)(object)order.Last));
        }
        DartList<LandmarkGroup> groups = new DartList<LandmarkGroup>();
        foreach (var k in order)
        {
            if (groups.Length >= 3)
            {
                break;
            }
            var g = _try(k);
            if (g is not null)
            {
                groups.Add(g);
            }
        }
        var rock = Monolith();
        if (rock is not null)
        {
            groups.Add(rock);
        }
        return new CellProposal(Cell, groups, chosen && groups.IsNotEmpty, Sites());
    }

    public LandmarkGroup _try(LandmarkKind k)
    {
        return ((LandmarkGroup)(k switch
        {
            var c15_ when c15_ == LandmarkKind.Spire => Spire(),
            var c16_ when c16_ == LandmarkKind.Arch => Arch(),
            var c17_ when c17_ == LandmarkKind.FlagshipIsland => Island(),
            var c18_ when c18_ == LandmarkKind.SeaStack => SeaStack(),
            var c19_ when c19_ == LandmarkKind.Canyon => Canyon(),
            var c20_ when c20_ == LandmarkKind.MountainLake => Lake(),
            var c21_ when c21_ == LandmarkKind.Volcano => Volcano(),
            var c22_ when c22_ == LandmarkKind.Waterfall => null,
        }));
    }

    public Landmark Make(LandmarkKind kind, Vector3 d, double radius, double top, double a = 0.0, double b = 0.0, double c = 0.0, double dd = 0.0, double[] path = null, long parent = -1, DartList<global::Worldloom.Features.Planet.Domain.Anchor> anchors = null)
    {
        anchors ??= new DartList<global::Worldloom.Features.Planet.Domain.Anchor>();
        return new Landmark(kind: kind, x: d.X, y: d.Y, z: d.Z, radius: radius, topHeight: top, continentId: S.Plates.ContinentAt(d.X, d.Y, d.Z).Id, a: a, b: b, c: c, d: dd, path: path, parent: parent, anchors: anchors);
    }

    public static global::Worldloom.Features.Planet.Domain.Anchor Anchor(AnchorKind k, Vector3 d, double h)
    {
        return new global::Worldloom.Features.Planet.Domain.Anchor(k, d.X, d.Y, d.Z, h);
    }

    /// <summary>Sube hasta la cima local (pasos de 30 u).</summary>
    public (Vector3, double) Climb(Vector3 d, double h)
    {
        for (long i = 0; i < 8; i++)
        {
            var best = d;
            double bestH = h;
            for (long k = 0; k < 6; k++)
            {
                var p = Move(d, Tangent(d, (k * System.Math.PI) / 3L), 30.0);
                double ph = this.H(p);
                if (ph > bestH)
                {
                    best = p;
                    bestH = ph;
                }
            }
            if (D.Identical(best, d))
            {
                break;
            }
            d = best;
            h = bestH;
        }
        return (d, h);
    }

    public long Highest()
    {
        long m = 0;
        for (long i = 1; i < 25; i++)
        {
            if (Hs[i] > Hs[m])
            {
                m = i;
            }
        }
        return m;
    }

    public LandmarkGroup Spire()
    {
        long m = Highest();
        bool mesas = Char == ContinentCharacter.Mesas;
        if (Hs[m] < (mesas ? 15L : 60L))
        {
            return null;
        }
        var (d, @base) = Climb(Dirs[m], Hs[m]);
        double amp = System.Math.Min(mesas ? Range(25.0, 45.0) : Range(40.0, 80.0), 195L - @base);
        if (amp < 25L)
        {
            return null;
        }
        double r = mesas ? Range(50.0, 90.0) : Range(120.0, 220.0);
        var footDir = Move(d, Tangent(d, Range(0.0, 6.28)), r * 0.8);
        return new LandmarkGroup(DartList<Landmark>.Of(new Landmark[]
        {
            Make(LandmarkKind.Spire, d, radius: r, top: @base + amp, a: amp, b: @base, anchors: DartList<global::Worldloom.Features.Planet.Domain.Anchor>.Of(new global::Worldloom.Features.Planet.Domain.Anchor[]
            {
                Anchor(AnchorKind.Top, d, @base + amp),
                Anchor(AnchorKind.Foot, footDir, H(footDir)),
            })),
        }));
    }

    /// <summary>Monolito de reserva: una aguja chica en cualquier tierra.</summary>
    public LandmarkGroup Monolith()
    {
        if (Land < 3)
        {
            return null;
        }
        long m = Highest();
        if (Hs[m] < 2L)
        {
            return null;
        }
        var d = Dirs[m];
        double @base = Hs[m];
        double amp = System.Math.Min(Range(28.0, 45.0), 195L - @base);
        if (amp < 20L)
        {
            return null;
        }
        double r = Range(55.0, 95.0);
        var footDir = Move(d, Tangent(d, Range(0.0, 6.28)), r * 0.8);
        return new LandmarkGroup(DartList<Landmark>.Of(new Landmark[]
        {
            Make(LandmarkKind.Spire, d, radius: r, top: @base + amp, a: amp, b: @base, anchors: DartList<global::Worldloom.Features.Planet.Domain.Anchor>.Of(new global::Worldloom.Features.Planet.Domain.Anchor[]
            {
                Anchor(AnchorKind.Top, d, @base + amp),
                Anchor(AnchorKind.Foot, footDir, H(footDir)),
            })),
        }));
    }

    public LandmarkGroup Island()
    {
        long best = -1;
        for (long i = 0; i < 25; i++)
        {
            if (Hs[i] > (-20L) && Hs[i] < (-6L) && (best < 0 || System.Math.Abs((Hs[i] + 10L)) < System.Math.Abs((Hs[best] + 10L))))
            {
                best = i;
            }
        }
        if (best < 0)
        {
            return null;
        }
        var d = Dirs[best];
        for (long k = 0; k < 8; k++)
        {
            foreach (double dist in DartList<double>.Unmodifiable(new double[] { 150.0, 300.0 }))
            {
                if (H(Move(d, Tangent(d, (k * System.Math.PI) / 4L), dist)) > (-1L))
                {
                    return null;
                }
            }
        }
        double top = Range(30.0, 70.0);
        double r = Range(75.0, 190.0);
        return new LandmarkGroup(DartList<Landmark>.Of(new Landmark[]
        {
            Make(LandmarkKind.FlagshipIsland, d, radius: r, top: top + 3L, a: top, b: Range(0.0, 6.28), anchors: DartList<global::Worldloom.Features.Planet.Domain.Anchor>.Of(new global::Worldloom.Features.Planet.Domain.Anchor[]
            {
                Anchor(AnchorKind.Top, d, top + 3L),
            })),
        }));
    }

    public LandmarkGroup SeaStack()
    {
        if (Land < 2)
        {
            return null;
        }
        for (long i = 0; i < 25; i++)
        {
            if (Hs[i] < (-12L) || Hs[i] > (-4L))
            {
                continue;
            }
            bool nearLand = false;
            for (long j = 0; j < 25; j++)
            {
                if (Hs[j] > 0L && (Dirs[j] - Dirs[i]).Length * Radius < 220L)
                {
                    nearLand = true;
                    break;
                }
            }
            if (!nearLand)
            {
                continue;
            }
            // Siempre sale del agua: nada de columnas en medio del pasto
            // (`worldgen.md` §13.5). El contorno llega a ~1,25 radios.
            const double reach = 75.0;
            bool wet = true;
            for (long k = 0; k < 8 && wet; k++)
            {
                if (H(Move(Dirs[i], Tangent(Dirs[i], (k * System.Math.PI) / 4L), reach)) > (-1L))
                {
                    wet = false;
                }
            }
            if (!wet)
            {
                continue;
            }
            // Ancho y con talud: nunca más alto que su radio.
            double drawn = Range(30.0, 80.0);
            double r = Range(30.0, 50.0);
            double top = System.Math.Min(drawn, r);
            return new LandmarkGroup(DartList<Landmark>.Of(new Landmark[]
            {
                Make(LandmarkKind.SeaStack, Dirs[i], radius: r, top: top, a: top, b: Range(0.0, 6.28), anchors: DartList<global::Worldloom.Features.Planet.Domain.Anchor>.Of(new global::Worldloom.Features.Planet.Domain.Anchor[]
                {
                    Anchor(AnchorKind.Top, Dirs[i], top),
                })),
            }));
        }
        return null;
    }

    public LandmarkGroup Volcano()
    {
        if (Land < 15)
        {
            return null;
        }
        double @base = Hs[12];
        if (@base < 3L || @base > 50L)
        {
            return null;
        }
        var d = Dirs[12];
        double height = System.Math.Min(Range(60.0, 105.0), 190L - @base);
        double rb = Range(280.0, 450.0);
        double rc = rb * Range(0.14, 0.2);
        double depth = System.Math.Min(Range(14.0, 24.0), height * 0.4);
        double rimTop = @base + height * D.Pow(1L - (rc / rb), 1.3);
        double level = rimTop - depth * 0.55;
        var shoreDir = Move(d, Tangent(d, 0.0), rc * 0.7);
        return new LandmarkGroup(DartList<Landmark>.Of(new Landmark[]
        {
            Make(LandmarkKind.Volcano, d, radius: rb, top: rimTop, a: height, b: @base, c: rc, dd: depth, anchors: DartList<global::Worldloom.Features.Planet.Domain.Anchor>.Of(new global::Worldloom.Features.Planet.Domain.Anchor[]
            {
                Anchor(AnchorKind.Top, Move(d, Tangent(d, 1.0), rc), rimTop),
            })),
            Make(LandmarkKind.MountainLake, d, radius: rc * 0.67, top: level, a: level, b: 2.0, c: 0.0, parent: 0L, anchors: DartList<global::Worldloom.Features.Planet.Domain.Anchor>.Of(new global::Worldloom.Features.Planet.Domain.Anchor[]
            {
                Anchor(AnchorKind.Shore, shoreDir, level),
            })),
        }));
    }

    public LandmarkGroup Lake()
    {
        long best = -1;
        double bestRough = DartDouble.Infinity;
        for (long i = 0; i < 25; i++)
        {
            if (Hs[i] < 30L || Hs[i] > 150L)
            {
                continue;
            }
            double r2 = Roughness(i);
            if (r2 < bestRough)
            {
                bestRough = r2;
                best = i;
            }
        }
        if (best < 0 || bestRough > 0.35)
        {
            return null;
        }
        var d = Dirs[best];
        double r = Range(40.0, 110.0);
        double level = Hs[best] - 2L;
        double depth = Range(3.0, 7.0);
        double rim = Range(2.0, 4.0);
        var shore = Move(d, Tangent(d, Range(0.0, 6.28)), r * 1.15);
        double fallChance = ((double)(Char switch
        {
            var c23_ when c23_ == ContinentCharacter.Fjords => 0.8,
            var c24_ when c24_ == ContinentCharacter.Highlands => 0.6,
            _ => 0.45,
        }));
        // Salida: la dirección más baja alrededor.
        Vector3 @out = default;
        if (Rng.NextDouble() < fallChance)
        {
            double low = DartDouble.Infinity;
            for (long k = 0; k < 12; k++)
            {
                var t = Tangent(d, (k * System.Math.PI) / 6L);
                double hh = H(Move(d, t, r * 1.6));
                if (hh < low)
                {
                    low = hh;
                    @out = t;
                }
            }
            if (low > level - 12L)
            {
                @out = null;
            }
        }
        var items = DartList<Landmark>.Of(new Landmark[]
        {
            Make(LandmarkKind.MountainLake, d, radius: r, top: level, a: level, b: depth, c: rim, dd: (@out is null) ? 0.0 : 1.0, path: (@out is null) ? (double[])(null) : (double[])(DartTyped.Float64ListFromList(DartList<double>.Of(new double[] { @out.X, @out.Y, @out.Z, 0.0 }))), anchors: DartList<global::Worldloom.Features.Planet.Domain.Anchor>.Of(new global::Worldloom.Features.Planet.Domain.Anchor[]
            {
                Anchor(AnchorKind.Shore, shore, level),
            })),
        });
        if (@out is not null)
        {
            var fall = _waterfall(d, @out, r, level);
            if (fall is not null)
            {
                items.AddAll(fall);
            }
            else
            {
                // Sin cascada: el lago se queda sin salida.
                var l = ((Landmark)(object)items.First);
                items[0] = Make(LandmarkKind.MountainLake, d, radius: r, top: level, a: level, b: depth, c: rim, anchors: l.Anchors);
            }
        }
        return new LandmarkGroup(items);
    }

    /// <summary>Baja por la pendiente desde el borde del lago (pasos de 4 u).</summary>
    public DartList<Landmark> _waterfall(Vector3 center, Vector3 @out, double r, double level)
    {
        var p = Move(center, @out, r * 1.05);
        var dir = @out;
        var pts = DartList<double>.Of(new double[] { p.X, p.Y, p.Z, level });
        double hNow = level;
        double length = 0.0;
        double since = 0.0;
        double lastKept = 0.0;
        double flatRun = 0.0;
        while (length < 320L)
        {
            var (e1, e2) = AtlasBuilder._basis(p);
            double gx = H(Move(p, e1, 3.0)) - H(Move(p, e1, -3.0));
            double gy = H(Move(p, e2, 3.0)) - H(Move(p, e2, -3.0));
            var g = (e1 * gx) + (e2 * gy);
            if (g.Length2 > 1e-6)
            {
                var down = -g.Normalized();
                var o26_ = ((dir * 0.4) + (down * 0.6));
                o26_.Normalize();
                dir = o26_;
            }
            var next = Move(p, dir, 4.0);
            double hn = H(next);
            length += 4L;
            since += 4L;
            double drop2 = level - hn;
            if (((hNow - hn) / 4L) < 0.2)
            {
                flatRun += 4L;
            }
            else
            {
                flatRun = 0.0;
            }
            p = next;
            hNow = System.Math.Min(hNow, hn);
            if (since >= 8L || hn < 0.6)
            {
                pts.AddAll(DartList<double>.Of(new double[] { p.X, p.Y, p.Z, hNow }));
                since = 0.0;
                lastKept = length;
            }
            if (hn < 0.6 || drop2 >= 90L)
            {
                break;
            }
            if (drop2 >= 20L && flatRun >= 12L)
            {
                break;
            }
        }
        if (lastKept < length)
        {
            pts.AddAll(DartList<double>.Of(new double[] { p.X, p.Y, p.Z, hNow }));
        }
        double drop = level - hNow;
        if (drop < 18L)
        {
            return null;
        }
        long n = D.DivInt(pts.Length, 4);
        var mid = new Vector3(default(Vector3.CtorZero));
        for (long i = 0; i < n; i++)
        {
            mid.Add(Vector3.Create(pts[i * 4], pts[i * 4 + 1], pts[i * 4 + 2]));
        }
        mid.Normalize();
        double reach = 0.0;
        for (long i = 0; i < n; i++)
        {
            reach = System.Math.Max(reach, (Vector3.Create(pts[i * 4], pts[i * 4 + 1], pts[i * 4 + 2]) - mid).Length * Radius);
        }
        double width = D.Clamp((double)(r * 0.12), 4.0, 14.0);
        var foot = Vector3.Create(pts[(n - 1) * 4], pts[(n - 1) * 4 + 1], pts[(n - 1) * 4 + 2]);
        var lip = Vector3.Create(pts[0], pts[1], pts[2]);
        var items = DartList<Landmark>.Of(new Landmark[]
        {
            Make(LandmarkKind.Waterfall, mid, radius: reach + width, top: level, a: width, path: DartTyped.Float64ListFromList(pts), parent: 0L, anchors: DartList<global::Worldloom.Features.Planet.Domain.Anchor>.Of(new global::Worldloom.Features.Planet.Domain.Anchor[]
            {
                Anchor(AnchorKind.Top, lip, level),
                Anchor(AnchorKind.WaterfallFoot, foot, hNow),
            })),
        });
        if (hNow > 1L)
        {
            // La poza al pie.
            items.Add(Make(LandmarkKind.MountainLake, foot, radius: Range(9.0, 15.0), top: hNow, a: hNow, b: 2.5, c: 1.5, parent: 1L, anchors: DartList<global::Worldloom.Features.Planet.Domain.Anchor>.Of(new global::Worldloom.Features.Planet.Domain.Anchor[]
            {
                Anchor(AnchorKind.Shore, foot, hNow),
            })));
        }
        return items;
    }

    public LandmarkGroup Canyon()
    {
        var starts = D.Build(new DartList<long>(), l27_ =>
        {
            for (long i = 0; i < 25; i++)
            {
                if (Hs[i] > 15L)
                {
                    l27_.Add(i);
                }
            }
        });
        if (starts.IsEmpty)
        {
            return null;
        }
        var p = Dirs[starts[Rng.NextInt(starts.Length)]];
        double angle = Range(0.0, 6.28);
        long segments = 5 + Rng.NextInt(4L);
        var pts = DartList<double>.Of(new double[] { p.X, p.Y, p.Z, H(p) });
        double minH = pts[3];
        double maxH = pts[3];
        for (long k = 0; k < segments; k++)
        {
            angle += Range(-0.6, 0.6);
            // Avanza recto en el plano tangente del punto actual.
            var next = Move(p, Tangent(p, angle), Range(150.0, 300.0));
            double hn = H(next);
            if (hn < 10L)
            {
                break;
            }
            // Mantener el rumbo: el ángulo es relativo a la base local, que
            // cambia poco en 300 u.
            p = next;
            pts.AddAll(DartList<double>.Of(new double[] { p.X, p.Y, p.Z, hn }));
            minH = System.Math.Min(minH, hn);
            maxH = System.Math.Max(maxH, hn);
        }
        long n = D.DivInt(pts.Length, 4);
        if (n < 4)
        {
            return null;
        }
        double width = Range(30.0, 90.0);
        double depth = System.Math.Min(Range(25.0, 45.0), minH - 1.5);
        if (depth < 12L)
        {
            return null;
        }
        var mid = new Vector3(default(Vector3.CtorZero));
        for (long i = 0; i < n; i++)
        {
            mid.Add(Vector3.Create(pts[i * 4], pts[i * 4 + 1], pts[i * 4 + 2]));
        }
        mid.Normalize();
        double reach = 0.0;
        for (long i = 0; i < n; i++)
        {
            reach = System.Math.Max(reach, (Vector3.Create(pts[i * 4], pts[i * 4 + 1], pts[i * 4 + 2]) - mid).Length * Radius);
        }
        var start = Vector3.Create(pts[0], pts[1], pts[2]);
        long m = D.DivInt(n, 2);
        var middle = Vector3.Create(pts[m * 4], pts[m * 4 + 1], pts[m * 4 + 2]);
        return new LandmarkGroup(DartList<Landmark>.Of(new Landmark[]
        {
            Make(LandmarkKind.Canyon, mid, radius: reach + (width / 2L) + depth * 0.8 + 10L, top: maxH, a: width, b: depth, path: DartTyped.Float64ListFromList(pts), anchors: DartList<global::Worldloom.Features.Planet.Domain.Anchor>.Of(new global::Worldloom.Features.Planet.Domain.Anchor[]
            {
                Anchor(AnchorKind.Foot, middle, System.Math.Max(pts[m * 4 + 3] - depth, 1.5)),
                Anchor(AnchorKind.Top, start, pts[3]),
            })),
        }));
    }

    public LandmarkGroup Arch()
    {
        bool inland = (Char == ContinentCharacter.Mesas) || ((Char == ContinentCharacter.Volcanic) && Rng.NextBool());
        Vector3 mid = default;
        Vector3 axis = default;
        if (inland)
        {
            var opts = D.Build(new DartList<long>(), l28_ =>
            {
                for (long i = 0; i < 25; i++)
                {
                    if (Hs[i] > 3L)
                    {
                        l28_.Add(i);
                    }
                }
            });
            if (opts.IsEmpty)
            {
                return null;
            }
            mid = Dirs[opts[Rng.NextInt(opts.Length)]];
            axis = Tangent(mid, Range(0.0, 6.28));
        }
        else
        {
            // Un par vecino de tierra y mar: el arco cruza la costa.
            for (long i = 0; i < 25 && (mid is null); i++)
            {
                if (Hs[i] < 0.5 || Hs[i] > 25L)
                {
                    continue;
                }
                long a = D.DivInt(i, 5);
                long b = D.Mod(i, 5);
                foreach (var it29_ in DartList<(long, long)>.Unmodifiable(new (long, long)[] { (1L, 0L), (-1L, 0L), (0L, 1L), (0L, -1L) }))
                {
                    long da = it29_.Item1;
                    long db = it29_.Item2;
                    long na = a + da;
                    long nb = b + db;
                    if (na < 0 || na > 4 || nb < 0 || nb > 4)
                    {
                        continue;
                    }
                    long j = na * 5 + nb;
                    if (Hs[j] >= 0L)
                    {
                        continue;
                    }
                    var t = Dirs[j] - Dirs[i];
                    // La costa queda entre los dos: interpolar donde h = 0.
                    double f = Hs[i] / (Hs[i] - Hs[j]);
                    var o30_ = (Dirs[i] + (t * f));
                    o30_.Normalize();
                    mid = o30_;
                    var o31_ = (t - (mid * t.Dot(mid)));
                    o31_.Normalize();
                    axis = o31_;
                    break;
                }
            }
            if (mid is null)
            {
                return null;
            }
        }
        double span = Range(30.0, 90.0);
        var legA = Move(mid, axis, (-span) / 2L);
        var legB = Move(mid, axis, span / 2L);
        double ha = H(legA);
        double hb = H(legB);
        double ground = System.Math.Max(System.Math.Max(ha, hb), 0.0);
        double eye = Range(25.0, 70.0);
        double thick = D.Clamp((double)(span * Range(0.14, 0.22)), 6.0, 16.0);
        return new LandmarkGroup(DartList<Landmark>.Of(new Landmark[]
        {
            Make(LandmarkKind.Arch, mid, radius: (span / 2L) + thick, top: ground + eye + thick, a: eye, b: thick, path: DartTyped.Float64ListFromList(DartList<double>.Of(new double[] { legA.X, legA.Y, legA.Z, ha, legB.X, legB.Y, legB.Z, hb })), anchors: DartList<global::Worldloom.Features.Planet.Domain.Anchor>.Of(new global::Worldloom.Features.Planet.Domain.Anchor[]
            {
                Anchor(AnchorKind.ArchEye, mid, ground + eye * 0.5),
                Anchor(AnchorKind.Top, mid, ground + eye + thick),
            })),
        }));
    }

    /// <summary>Sitios reservados de la celda (§14).</summary>
    public DartList<Site> Sites()
    {
        DartList<Site> @out = new DartList<Site>();
        long best = -1;
        double bestFlat = -1.0;
        for (long i = 0; i < 25; i++)
        {
            if (Hs[i] < 1L || Hs[i] > 40L)
            {
                continue;
            }
            double flat = D.Clamp((double)(1L - (Roughness(i) / 0.15)), 0.0, 1.0);
            if (flat > bestFlat)
            {
                bestFlat = flat;
                best = i;
            }
        }
        if (best < 0)
        {
            return @out;
        }
        var d = Dirs[best];
        bool coast = Hs.Any((double v) => v < 0L);
        if (bestFlat > 0.4 && Rng.NextDouble() < (coast ? 0.6 : 0.4))
        {
            @out.Add(new Site(kind: SiteKind.Settlement, x: d.X, y: d.Y, z: d.Z, radius: (Rng.NextDouble() < 0.3) ? 120.0 : 60.0, flatness: bestFlat, height: Hs[best]));
        }
        if (bestFlat > 0.7 && Rng.NextDouble() < 0.12)
        {
            var t = Move(d, Tangent(d, Range(0.0, 6.28)), 180.0);
            @out.Add(new Site(kind: SiteKind.Track, x: t.X, y: t.Y, z: t.Z, radius: 150.0, flatness: bestFlat, height: H(t)));
        }
        if (bestFlat > 0.5 && Rng.NextDouble() < 0.05)
        {
            var t = Move(d, Tangent(d, Range(0.0, 6.28)), 120.0);
            @out.Add(new Site(kind: SiteKind.Arena, x: t.X, y: t.Y, z: t.Z, radius: 40.0, flatness: bestFlat, height: H(t)));
        }
        if (Rng.NextDouble() < 0.2)
        {
            long i = Rng.NextInt(25L);
            if (Hs[i] > 2L && Hs[i] < 30L)
            {
                double m = S.Sample(Dirs[i].X, Dirs[i].Y, Dirs[i].Z).Moisture;
                if (m > 0.6)
                {
                    @out.Add(new Site(kind: SiteKind.GiantTree, x: Dirs[i].X, y: Dirs[i].Y, z: Dirs[i].Z, radius: 25.0, flatness: 0.0, height: Hs[i]));
                }
            }
        }
        return @out;
    }
}
