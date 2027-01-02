// Traducido de features/scenery/data/scenery_placement.dart.
#nullable disable
namespace Worldloom.Features.Scenery.Data;


/// <summary>Lo que hay en un parche.</summary>
public partial class SceneryPatch
{
    /// <summary>Árboles del dosel ([recordStride] números cada uno).</summary>
    public readonly float[] Plants;
    public readonly long[] PlantIds;
    public readonly float[] Rocks;
    public readonly long[] RockIds;
    /// <summary>Arbustos y helechos (solo si se pidió [near]).</summary>
    public readonly float[] Understory;
    public readonly long[] UnderstoryIds;
    /// <summary>
    /// Formas sólidas (`Obstacle`), solo de cerca, y de qué objeto es cada
    /// una (para quitar las de lo talado).
    /// </summary>
    public readonly float[] Obstacles;
    public readonly long[] ObstacleIds;

    public SceneryPatch(float[] plants, long[] plantIds, float[] rocks, long[] rockIds, float[] understory, long[] understoryIds, float[] obstacles, long[] obstacleIds)
    {
        this.Plants = plants;
        this.PlantIds = plantIds;
        this.Rocks = rocks;
        this.RockIds = rockIds;
        this.Understory = understory;
        this.UnderstoryIds = understoryIds;
        this.Obstacles = obstacles;
        this.ObstacleIds = obstacleIds;
    }

    public long PlantCount
    {
        get => D.DivInt(Plants.Length, SceneryRecordsLib.RecordStride);
    }

    public long RockCount
    {
        get => D.DivInt(Rocks.Length, SceneryRecordsLib.RecordStride);
    }

    public long UnderstoryCount
    {
        get => D.DivInt(Understory.Length, SceneryRecordsLib.RecordStride);
    }
}
public static partial class SceneryPlacementLib
{
    /// <summary>Hasta dónde de la boca de una cueva van sus rocas (u).</summary>
    public const double RimReach = 7.0;

    /// <summary>El ancho de la roca de la corona en esa celda, o 0 si ahí queda un hueco para pasar.</summary>
    public static double RimRock(double size, double roll) => roll < 0.7 ? 2.0 + 2.4 * size : 0.0;

    /// <summary>
    /// Reparto de la escenografía v2 de un parche (`scenery_v2.md` §2), en
    /// arreglos planos para armarse en un isolate.
    ///
    /// - **Dosel** (rejilla de [canopyGrid]², una celda cada ~4,8 u): árboles
    ///   y, donde no hay árbol, piedras (con su propia tirada).
    /// - **Sotobosque** (rejilla de [understoryGrid]², ~2,4 u; solo de cerca):
    ///   matas, matas de bayas, helechos y matas secas.
    ///
    /// Cada celda tira siempre los mismos números, se use o no: lo que cambia
    /// en una capa no mueve la otra, y la misma semilla da el mismo bosque en
    /// todas las máquinas.
    /// </summary>
    public const long CanopyGrid = 16;
    public const long UnderstoryGrid = 32;
    /// <summary>
    /// Margen de cada celda del dosel donde no cae nada (fracción del lado):
    /// el árbol (o la piedra) de una celda queda en su parte de adentro. Las
    /// celdas teselan sin huecos entre parches y entre caras, así que dos
    /// árboles quedan siempre a ≥ 2 · margen · celda (≥ 1,67 u medido en las
    /// esquinas de las caras, donde la celda es más chica): nunca encimados
    /// ni en el mismo lugar, sin mirar los parches vecinos (`scenery_v2.md`
    /// §2.3; dueño, 2026-12-18). Antes caían en cualquier punto de la celda y
    /// ~1 de cada 2000 árboles tocaba el tronco de otro.
    /// </summary>
    public const double CanopyMargin = 0.22;
    /// <summary>
    /// Pendiente máxima (tangente) para piedras y sotobosque: más empinado,
    /// la malla del terreno se aparta del punto y quedarían flotando.
    /// </summary>
    public const double MaxPropSlope = 0.6;
    /// <summary>
    /// Distancias del fundido de salida (u desde la cámara): árboles hacia
    /// el impostor; arbustos, hasta desaparecer (`scenery_v2.md` §4).
    /// §26.4 (2026-12-15): el árbol simple hasta ~90 u (antes 110–125); de
    /// ahí el impostor. Medido en el bosque: la GPU de la rama del roble
    /// nuevo quedaba +10 % sobre main por los píxeles de los planos.
    /// 2026-12-16: probado a 62–72 u, el cambio LOD1 → impostor se notaba
    /// en la foto lado a lado (§4 de vegetacion_matematica.md): se queda.
    /// </summary>
    public const double TreeOutStart = 80.0;
    /// <summary>
    /// Distancias del fundido de salida (u desde la cámara): árboles hacia
    /// el impostor; arbustos, hasta desaparecer (`scenery_v2.md` §4).
    /// §26.4 (2026-12-15): el árbol simple hasta ~90 u (antes 110–125); de
    /// ahí el impostor. Medido en el bosque: la GPU de la rama del roble
    /// nuevo quedaba +10 % sobre main por los píxeles de los planos.
    /// 2026-12-16: probado a 62–72 u, el cambio LOD1 → impostor se notaba
    /// en la foto lado a lado (§4 de vegetacion_matematica.md): se queda.
    /// </summary>
    public const double TreeOutEnd = 92.0;
    public const double BushOutStart = 95.0;
    public const double BushOutEnd = 110.0;
    /// <summary>
    /// Fundido del detalle de los árboles al nivel simple (u desde la
    /// cámara; `scenery_v2.md` §26.6: 34–62, antes 24–30).
    /// </summary>
    public const double TreeLodStart = 34.0;
    /// <summary>
    /// Fundido del detalle de los árboles al nivel simple (u desde la
    /// cámara; `scenery_v2.md` §26.6: 34–62, antes 24–30).
    /// </summary>
    public const double TreeLodEnd = 62.0;
    /// <summary>
    /// Fundido del arbusto de rosetas a su nivel simple (u desde la cámara;
    /// `vegetacion_matematica.md` §3.14).
    /// </summary>
    public const double BushLodStart = 16.0;
    /// <summary>
    /// Fundido del arbusto de rosetas a su nivel simple (u desde la cámara;
    /// `vegetacion_matematica.md` §3.14).
    /// </summary>
    public const double BushLodEnd = 30.0;
    /// <summary>
    /// Hasta dónde sobre su pie empiezan las frondas del helecho (en altos):
    /// sus tarjetas salen a 0,26 del alto y lo dejaban flotando ~0,13 u. Se
    /// hunde eso, con la bajada del suelo medida en 6 puntos de su huella
    /// (sus frondas son anchas; 2026-12-17; test: no menos que la malla).
    /// </summary>
    public const double FernFloat = 0.27;
    /// <summary>Probabilidad de árbol por celda del dosel (antes de la densidad).</summary>
    public static readonly DartMap<Biome, double> _treeChance = new DartMap<Biome, double>
    {
        { Biome.Forest, 0.93 },
        { Biome.ColdForest, 0.9 },
        { Biome.Swamp, 0.2 },
        { Biome.Hills, 0.09 },
        { Biome.Meadow, 0.06 },
        { Biome.Tundra, 0.04 },
        { Biome.DryGrass, 0.035 },
    };
    /// <summary>Piedras por celda de ~3,2 u (como antes; el dosel lo escala).</summary>
    public static readonly DartMap<Biome, double> _rocks = new DartMap<Biome, double>
    {
        { Biome.Hills, 0.09 },
        { Biome.Rock, 0.07 },
        { Biome.Cliffs, 0.05 },
        { Biome.Plateau, 0.05 },
        { Biome.Tundra, 0.045 },
        { Biome.DryGrass, 0.035 },
        { Biome.Meadow, 0.025 },
        { Biome.Forest, 0.02 },
        { Biome.ColdForest, 0.03 },
        { Biome.Snow, 0.012 },
    };
    /// <summary>De trabajo, uno por isolate (`rendimiento.md` §10.21).</summary>
    [System.ThreadStatic] static Vector3 _noisePointOwn; [System.ThreadStatic] static bool _noisePointHas;
    public static Vector3 _noisePoint
    {
        get { if (!_noisePointHas) { _noisePointOwn = new Vector3(default(Vector3.CtorZero)); _noisePointHas = true; } return _noisePointOwn; }
        set { _noisePointOwn = value; _noisePointHas = true; }
    }
    public const double _maxBushChance = 0.34;

    /// <summary>La tirada [roll] (0..1) llevada a la parte de adentro de la celda.</summary>
    public static double CanopyJitter(double roll)
    {
        return SceneryPlacementLib.CanopyMargin + (1L - 2L * SceneryPlacementLib.CanopyMargin) * roll;
    }

    public static DartList<(Vector3 CrownCenter, Vector3 CrownRadii, double Height, double TrunkRadius)> MeasureAllPlants(long seed)
    {
        return D.Build(new DartList<(Vector3 CrownCenter, Vector3 CrownRadii, double Height, double TrunkRadius)>(), l1_ =>
        {
            foreach (var k in PlantKind.Values)
            {
                for (long v = 0; v < PlantGeneratorLib.PlantVariantsOf(k); v++)
                {
                    l1_.Add(PlantGeneratorLib.MeasurePlant(k, seed, v));
                }
            }
        });
    }

    /// <summary>
    /// Un árbol plantado (`recursos.md` §5.16): su registro, igual que uno
    /// del mundo (especie [kind], variante, tamaño, tono y estirado salen de
    /// [seed]), y sus formas sólidas (tronco y copa). [grow]: fracción del
    /// árbol entero (el arbolito es más chico; sin formas sólidas).
    /// </summary>
    public static (float[] Record, float[] Solids) PlantedTreeRecord(DartList<(Vector3 CrownCenter, Vector3 CrownRadii, double Height, double TrunkRadius)> measures, PlantKind kind, Vector3 @base, Vector3 up, double yaw, long seed, double grow = 1.0)
    {
        var rng = new DartRandom(seed);
        long variant = rng.NextInt(PlantGeneratorLib.PlantVariantsOf(kind));
        double scale = (0.8 + 0.4 * rng.NextDouble()) * grow;
        DartList<double> @out = new DartList<double>();
        DartList<double> solid = new DartList<double>();
        SceneryPlacementLib._addPlant(@out, solid, measures, kind, variant, @base, up, yaw, scale, rng.NextInt(D.Shl(1L, 30)), near: grow >= 1L, sway: 1.0, outStart: SceneryPlacementLib.TreeOutStart, outEnd: SceneryPlacementLib.TreeOutEnd, groundRadius: (Vector3 _1) => @base.Length);
        return (Record: DartTyped.Float32ListFromList(@out), Solids: DartTyped.Float32ListFromList(solid));
    }

    /// <summary>
    /// Reparte el parche [key]. [near]: también el sotobosque y las formas
    /// sólidas.
    /// </summary>
    public static SceneryPatch PlaceScenery(TerrainSampler sampler, PatchKey key, bool near, DartList<(Vector3 CrownCenter, Vector3 CrownRadii, double Height, double TrunkRadius)> measures = null, DartList<SceneryKeepout> keepouts = null, SurfaceOpenings openings = null)
    {
        keepouts ??= new DartList<SceneryKeepout>();
        var config = sampler.Config;
        // Nada sobre las bocas de las cuevas (el dueño vio árboles y matas
        // flotando sobre ellas, 2026-12-17).
        var open = openings ?? CaveSurfaceOpeningsLib.CaveOpeningsOf(config);
        var m = measures ?? SceneryPlacementLib.MeasureAllPlants(config.Seed);
        DartList<double> plants = new DartList<double>();
        DartList<double> rocks = new DartList<double>();
        DartList<double> under = new DartList<double>();
        DartList<long> plantIds = new DartList<long>();
        DartList<long> rockIds = new DartList<long>();
        DartList<long> underIds = new DartList<long>();
        DartList<double> solid = new DartList<double>();
        DartList<long> solidIds = new DartList<long>();
        double top = config.MaxElevation;
        // --- Dosel y piedras --------------------------------------------------
        var rng = new DartRandom(SceneryPlacementLib._seedFor(config.Seed, key, SceneryLayer.Canopy));
        const long n = 16;
        double cell = key.Size / n;
        double cellU = cell * config.Radius;
        // ~4,8 u
        var ground = DartList<Vector3>.Filled(n * n, null);
        double[] elev = new double[n * n];
        var samples = DartList<TerrainSample>.Filled(n * n, null);
        var rolls = DartList<DartList<double>>.Generate(n * n, (long _1) => new DartList<double>());
        long[] seeds = new long[n * n];
        for (long j = 0; j < n; j++)
        {
            for (long i = 0; i < n; i++)
            {
                // Siempre los mismos números por celda, se ponga algo o no.
                var r = D.Build(new DartList<double>(), l2_ =>
                {
                    for (long k = 0; k < 7; k++)
                    {
                        l2_.Add(rng.NextDouble());
                    }
                });
                long seed = rng.NextInt(D.Shl(1L, 30));
                long c = j * n + i;
                rolls[c] = r;
                seeds[c] = seed;
                var dir = key.Direction(key.U0 + (i + SceneryPlacementLib.CanopyJitter(r[0])) * cell, key.V0 + (j + SceneryPlacementLib.CanopyJitter(r[1])) * cell);
                dir.Normalize();
                var s = sampler.Sample(dir.X, dir.Y, dir.Z);
                samples[c] = s;
                elev[c] = s.Elevation * top;
                ground[c] = dir * (config.Radius + s.Elevation * top);
            }
        }
        double groundRadius(Vector3 dir)
        {
            return config.Radius + sampler.Sample(dir.X, dir.Y, dir.Z).Elevation * top;
        }
        // Si la huella de [radius] alrededor de [p] toca una abertura: el
        // centro y 12 puntos del borde (el borde de una grieta angosta; con 6,
        // una piedra corrida por el margen del dosel quedaba sobre una grieta
        // entre dos puntos, 2026-12-18).
        bool overHole(Vector3 p, Vector3 up, double radius)
        {
            if (!open.AnyNear(p.X, p.Y, p.Z, radius))
            {
                return false;
            }
            var (x, _, z) = SceneryRecordsLib.FrameAround(up, 0.0);
            for (long k = 0; k < 13; k++)
            {
                double a = (k * System.Math.PI) / 6L;
                Vector3 q = (k == 12) ? p : p + (((x * System.Math.Cos(a)) + (z * System.Math.Sin(a))) * radius);
                var d = q.Normalized();
                if (open.OpenAt(d.X, d.Y, d.Z, groundRadius(d)))
                {
                    return true;
                }
            }
            return false;
        }
        // Ni sobre el hueco ni delante de la boca.
        bool overOpening(Vector3 p, Vector3 up, double radius) => open.Blocks(p, radius) || overHole(p, up, radius);
        double slopeAt(long i, long j)
        {
            long i2 = (i < n - 1) ? i + 1 : i - 1;
            long j2 = (j < n - 1) ? j + 1 : j - 1;
            double dx = (elev[j * n + i2] - elev[j * n + i]) / cellU;
            double dz = (elev[j2 * n + i] - elev[j * n + i]) / cellU;
            return System.Math.Sqrt(dx * dx + dz * dz);
        }
        for (long j = 0; j < n; j++)
        {
            for (long i = 0; i < n; i++)
            {
                long c = j * n + i;
                var s = samples[c];
                // Nada bajo el agua ni pegado a la orilla (1 u).
                if (elev[c] <= 1.0)
                {
                    continue;
                }
                var r = rolls[c];
                var p = ground[c];
                var up = p.Normalized();
                // Una corona de rocas grandes alrededor de cada boca (`worldgen.md` §22.7): en
                // suelo llano la boca es un hoyo que el pasto tapa a veinte pasos.
                double rim = (config.Terrain >= 3) ? SceneryPlacementLib.RimRock(r[3], r[5]) : 0.0;
                bool crown = rim > 0.0 && overHole(p, up, SceneryPlacementLib.RimReach) && !overOpening(p, up, 0.9 * rim + 0.2);
                // Los lugares despejados (el claro de práctica): nada.
                if (!crown && keepouts.IsNotEmpty && SceneryKeepout.Any(keepouts, p))
                {
                    continue;
                }
                double yaw = r[4] * 2L * System.Math.PI;
                double density = SceneryPlacementLib._forestDensity(p, s.Biome);
                double treeChance = (SceneryPlacementLib._treeChance.Get(s.Biome) ?? 0.0) * density;
                if (!crown && r[2] < treeChance && slopeAt(i, j) <= 0.55)
                {
                    var kind = SceneryPlacementLib._pickTree(s.Biome, r[5], density, elev[c]);
                    long variant = D.Mod(D.Floor((r[6] * PlantGeneratorLib.PlantVariantsOf(kind))), PlantGeneratorLib.PlantVariantsOf(kind));
                    double scale = 0.8 + 0.4 * r[3];
                    if ((kind == PlantKind.Pine) && (s.Biome == Biome.Tundra))
                    {
                        scale *= 0.45;
                    }
                    (Vector3 CrownCenter, Vector3 CrownRadii, double Height, double TrunkRadius) pm = m[PlantGeneratorLib.PlantPrototype(kind, variant)];
                    if (overOpening(p, up, System.Math.Max(1.0, SceneryPlacementLib.PlantFootprint(kind, pm, scale))))
                    {
                        continue;
                    }
                    long id = SceneryRecordsLib.SceneryObjectId(key, SceneryLayer.Canopy, c);
                    SceneryPlacementLib._addPlant(plants, solid, m, kind, variant, p, up, yaw, scale, seeds[c], near: near, sway: 1.0, outStart: SceneryPlacementLib.TreeOutStart, outEnd: SceneryPlacementLib.TreeOutEnd, groundRadius: groundRadius);
                    plantIds.Add(id);
                    while (solidIds.Length * Obstacle.Stride < solid.Length)
                    {
                        solidIds.Add(id);
                    }
                    continue;
                }
                // Piedras: su propia tirada (la de antes era por celdas de ~3,2 u).
                double rockRoll = (r[2] - treeChance) / System.Math.Max(1e-9, 1L - treeChance);
                double rockChance = (SceneryPlacementLib._rocks.Get(s.Biome) ?? 0.0) * 2.25;
                // En una pared la malla no pasa por la altura exacta del punto: lo
                // puesto ahí flotaría (`scenery_v2.md` §2).
                if ((crown || r[2] >= treeChance && rockRoll < rockChance) && slopeAt(i, j) <= SceneryPlacementLib.MaxPropSlope)
                {
                    // La mayoría medianas; de vez en cuando una roca enorme.
                    double size = r[3];
                    bool big = size > 0.88;
                    double width = crown ? rim : big ? 1.8 + (size - 0.88) * 14L : 0.35 + size * 1.2;
                    if (overOpening(p, up, 0.9 * width))
                    {
                        continue;
                    }
                    (Vector3 Base, Vector3 Up, long Variant) rock = RockInstancesLib.AddRock(rocks, ground: p, up: up, yaw: yaw, width: width, biome: s.Biome, footDrop: SceneryPlacementLib.FootprintDrop(p, up, 0.9 * width, groundRadius), seed: seeds[c], worldSeed: config.Seed, grass: Vector3.Create(s.Color.R, s.Color.G, s.Color.B));
                    long id = SceneryRecordsLib.SceneryObjectId(key, SceneryLayer.Rocks, c);
                    rockIds.Add(id);
                    if (near)
                    {
                        // Su poliedro exacto (§20.6): el elipsoide de antes quedaba más
                        // chico que la malla en la base y se entraba en las losas.
                        Obstacle.Rock(rock.Base, rock.Up, width, rock.Variant, yaw).WriteTo(solid);
                        solidIds.Add(id);
                    }
                }
            }
        }
        // --- Sotobosque (solo de cerca) ------------------------------------------
        if (near)
        {
            var urng = new DartRandom(SceneryPlacementLib._seedFor(config.Seed, key, SceneryLayer.Understory));
            const long un = 32;
            double ucell = key.Size / un;
            for (long j = 0; j < un; j++)
            {
                for (long i = 0; i < un; i++)
                {
                    var r = D.Build(new DartList<double>(), l3_ =>
                    {
                        for (long k = 0; k < 6; k++)
                        {
                            l3_.Add(urng.NextDouble());
                        }
                    });
                    long seed = urng.NextInt(D.Shl(1L, 30));
                    // Solo se mira el terreno si la tirada puede poner algo.
                    if (r[2] > SceneryPlacementLib._maxBushChance)
                    {
                        continue;
                    }
                    var dir = key.Direction(key.U0 + (i + r[0]) * ucell, key.V0 + (j + r[1]) * ucell);
                    dir.Normalize();
                    // La pendiente de su celda del dosel: sin matas en las paredes.
                    long ci = System.Math.Min(D.Floor((((i + r[0]) * ucell) / cell)), n - 1);
                    long cj = System.Math.Min(D.Floor((((j + r[1]) * ucell) / cell)), n - 1);
                    if (slopeAt(ci, cj) > SceneryPlacementLib.MaxPropSlope)
                    {
                        continue;
                    }
                    var s = sampler.Sample(dir.X, dir.Y, dir.Z);
                    if (s.Elevation * top <= 0.6)
                    {
                        continue;
                    }
                    var p = dir * (config.Radius + s.Elevation * top);
                    if (keepouts.IsNotEmpty && SceneryKeepout.Any(keepouts, p))
                    {
                        continue;
                    }
                    double density = SceneryPlacementLib._forestDensity(p, s.Biome);
                    var kind = SceneryPlacementLib._pickBush(s.Biome, r[2], density);
                    if (kind is null)
                    {
                        continue;
                    }
                    bool log = kind == PlantKind.Log;
                    // Un tronco largo en una ladera quedaría con una punta en el aire.
                    if (log && slopeAt(ci, cj) > 0.3)
                    {
                        continue;
                    }
                    long variant = D.Mod(D.Floor((r[5] * PlantGeneratorLib.PlantVariantsOf(kind))), PlantGeneratorLib.PlantVariantsOf(kind));
                    double scale = 0.8 + 0.45 * r[3];
                    if (overOpening(p, p.Normalized(), SceneryPlacementLib.PlantFootprint(kind, m[PlantGeneratorLib.PlantPrototype(kind, variant)], scale)))
                    {
                        continue;
                    }
                    long id = SceneryRecordsLib.SceneryObjectId(key, SceneryLayer.Understory, j * un + i);
                    SceneryPlacementLib._addPlant(under, solid, m, kind, variant, p, p.Normalized(), r[4] * 2L * System.Math.PI, scale, seed, near: log, sway: (kind == PlantKind.Fern) ? 0.6 : log ? 0.02 : 0.35, outStart: SceneryPlacementLib.BushOutStart, outEnd: SceneryPlacementLib.BushOutEnd, groundRadius: groundRadius);
                    underIds.Add(id);
                    while (solidIds.Length * Obstacle.Stride < solid.Length)
                    {
                        solidIds.Add(id);
                    }
                }
            }
        }
        return new SceneryPatch(plants: DartTyped.Float32ListFromList(plants), plantIds: DartTyped.Int64ListFromList(plantIds), rocks: DartTyped.Float32ListFromList(rocks), rockIds: DartTyped.Int64ListFromList(rockIds), understory: DartTyped.Float32ListFromList(under), understoryIds: DartTyped.Int64ListFromList(underIds), obstacles: DartTyped.Float32ListFromList(solid), obstacleIds: DartTyped.Int64ListFromList(solidIds));
    }

    /// <summary>
    /// Radio de la huella de una planta (u): lo que toca el suelo. La
    /// cúpula (§3.15 de vegetacion_matematica.md), casi todo su ancho; los
    /// árboles, el pie del tronco; el resto del sotobosque, media copa.
    /// </summary>
    public static double PlantFootprint(PlantKind kind, (Vector3 CrownCenter, Vector3 CrownRadii, double Height, double TrunkRadius) m, double scale)
    {
        if (PlantGeneratorLib.IsDomeBush(kind))
        {
            return 0.45 * m.Height * PlantGeneratorLib.WwBushScale * scale;
        }
        if (kind.IsTree)
        {
            return 1.6 * m.TrunkRadius * scale;
        }
        if (kind == PlantKind.Log)
        {
            return m.TrunkRadius * scale;
        }
        return 0.6 * System.Math.Max(m.CrownRadii.X, m.CrownRadii.Z) * scale;
    }

    /// <summary>
    /// Cuánto se hunde la base de una planta bajo el suelo del punto [p]
    /// (u, por [u]): lo que baja el suelo en su huella ([footprintDrop]) más un margen:
    /// 0,17 del alto de la cúpula o 0,05·escala.
    /// </summary>
    public static double PlantSink(PlantKind kind, (Vector3 CrownCenter, Vector3 CrownRadii, double Height, double TrunkRadius) m, double scale, double sy, Vector3 p, Vector3 u, System.Func<Vector3, double> groundRadius)
    {
        bool dome = PlantGeneratorLib.IsDomeBush(kind);
        double drop = SceneryPlacementLib.FootprintDrop(p, u, SceneryPlacementLib.PlantFootprint(kind, m, scale), groundRadius, exact: dome || (kind == PlantKind.Fern));
        // La cúpula: 0,15 de su alto más la punta del núcleo (~0,01·H) y lo
        // que el relieve fino baja entre las 6 muestras (hasta ~0,05 u; con 12
        // muestras costaba 4,5 ms más por parche).
        return drop + (dome ? 0.17 * m.Height * PlantGeneratorLib.WwBushScale * sy + 0.06 : 0.05 * scale) + ((kind == PlantKind.Fern) ? (double)(SceneryPlacementLib.FernFloat * m.Height * sy) : (double)(0L));
    }

    /// <summary>
    /// Cuánto baja el suelo bajo [p] en el borde de una huella de [radius].
    /// Por defecto, la pendiente del plano de 2 muestras (a [radius] por cada
    /// eje) por el radio: con 6 muestras en el borde para todo, el reparto
    /// tardaba el doble (5,4 → 10,6 ms por parche). [exact]: lo más bajo de
    /// 6 muestras en el borde (la cúpula, que se ve entera: con el plano le
    /// faltaban hasta 0,04 u). Lo que baja entre medio lo cubre el margen de
    /// quien la usa.
    /// </summary>
    public static double FootprintDrop(Vector3 p, Vector3 u, double radius, System.Func<Vector3, double> groundRadius, bool exact = false)
    {
        var (x, _, z) = SceneryRecordsLib.FrameAround(u, 0.0);
        double here = p.Length;
        if (!exact)
        {
            double dx = groundRadius((p + (x * radius)).Normalized()) - here;
            double dz = groundRadius((p + (z * radius)).Normalized()) - here;
            return System.Math.Sqrt(dx * dx + dz * dz);
        }
        double drop = 0.0;
        for (long k = 0; k < 6; k++)
        {
            double a = (k * System.Math.PI) / 3L;
            var q = p + (((x * System.Math.Cos(a)) + (z * System.Math.Sin(a))) * radius);
            drop = System.Math.Max(drop, here - groundRadius(q.Normalized()));
        }
        return drop;
    }

    /// <summary>Registro de una planta (y su forma sólida si [near]).</summary>
    public static void _addPlant(DartList<double> @out, DartList<double> solid, DartList<(Vector3 CrownCenter, Vector3 CrownRadii, double Height, double TrunkRadius)> measures, PlantKind kind, long variant, Vector3 p, Vector3 up, double yaw, double scale, long seed, bool near, double sway, double outStart, double outEnd, System.Func<Vector3, double> groundRadius)
    {
        long proto = PlantGeneratorLib.PlantPrototype(kind, variant);
        (Vector3 CrownCenter, Vector3 CrownRadii, double Height, double TrunkRadius) m = measures[proto];
        var (x, u, z) = SceneryRecordsLib.FrameAround(up, yaw);
        var rng = new DartRandom(seed);
        // Cada planta, de un verde algo distinto.
        var tint = Vector3.Create(0.92 + 0.16 * rng.NextDouble(), 0.92 + 0.16 * rng.NextDouble(), 0.92 + 0.12 * rng.NextDouble());
        // Estirada a lo alto o achatada: con una o dos variantes por especie,
        // así no hay dos iguales (`scenery_v2.md` §13).
        double stretch = 0.85 + 0.3 * rng.NextDouble();
        double sy = scale * stretch;
        // Se hunde lo que baja el suelo en su huella más un margen: en una
        // ladera el pie no queda en el aire (`scenery_v2.md` §2). La cúpula,
        // 0,15 de su alto (flotaba con el borde de abajo despegado).
        var @base = p - (u * SceneryPlacementLib.PlantSink(kind, m, scale, sy, p, u, groundRadius));
        SceneryRecordsLib.AddMatrix(@out, x, u, z, scale, @base, upScale: sy);
        var o4_ = @out;
        o4_.AddAll(DartList<double>.Of(new double[] { 0.0, outStart, outEnd, 0.0 }));
        o4_.AddAll(DartList<double>.Of(new double[] { tint.X, tint.Y, tint.Z, 0.0 }));
        // x: el alto de la planta en su modelo (el peso del viento por altura,
        // §24.1: el pie quieto); w: cuánto se mece.
        o4_.AddAll(DartList<double>.Of(new double[] { m.Height, 0.0, 0.0, sway }));
        o4_.AddAll(DartList<double>.Of(new double[]
        {
            (double)proto,
            m.Height * sy,
            m.TrunkRadius * scale,
            (kind == PlantKind.BerryBush) ? 1.0 : 0.0,
        }));
        if (near && (kind == PlantKind.Log))
        {
            // Cápsula acostada a lo largo del tronco (§16.3).
            double rad = m.TrunkRadius * scale;
            double half = m.CrownRadii.X * scale;
            new Obstacle(@base + (u * (rad * 0.8 * stretch)), x, rad, halfLength: System.Math.Max(0.0, half - rad)).WriteTo(solid);
            return;
        }
        if ((!near) || (!kind.IsTree))
        {
            return;
        }
        // Tronco (algo más angosto que lo visible) y la copa.
        double crownLow = (m.CrownCenter.Y - m.CrownRadii.Y) * sy;
        new Obstacle(@base + (u * (crownLow * 0.5)), u, m.TrunkRadius * scale * 0.9, halfLength: System.Math.Max(0.0, crownLow * 0.5 - m.TrunkRadius * scale)).WriteTo(solid);
        double cr = System.Math.Max(m.CrownRadii.X, m.CrownRadii.Z) * 0.8 * scale;
        new Obstacle(@base + (u * (m.CrownCenter.Y * sy)), u, cr, squash: (m.CrownRadii.Y * 0.8 * sy) / cr).WriteTo(solid);
    }

    /// <summary>
    /// Alfombra de copas (`scenery_v2.md` §19): qué tanto tapan las copas
    /// el suelo en [p] (posición en el mundo, sobre el terreno) y qué parte
    /// son pinos, con la misma regla del reparto (bioma, densidad del bosque,
    /// sin árboles bajo el agua ni pegados a la orilla) pero sin tiradas: el
    /// promedio de lo que pondría el dosel. [height]: altura sobre el mar (u).
    /// </summary>
    public static (double Cover, double Pine) CanopyCover(Vector3 p, Biome biome, double height)
    {
        if (height <= 1.0)
        {
            return (Cover: 0.0, Pine: 0.0);
        }
        double chance = (SceneryPlacementLib._treeChance.Get(biome) ?? 0.0) * SceneryPlacementLib._forestDensity(p, biome);
        if (chance <= 0L)
        {
            return (Cover: 0.0, Pine: 0.0);
        }
        // Una copa de ~3 u de radio tapa más que su celda de 4,8 u: con el
        // bosque cerrado (0,93) el suelo no se ve. La tundra, pinos enanos.
        double reach = (biome == Biome.Tundra) ? 0.3 : 1.25;
        double pine = ((double)(biome switch
        {
            var c5_ when c5_ == Biome.ColdForest => 0.75,
            var c6_ when c6_ == Biome.Hills => 0.5,
            var c7_ when c7_ == Biome.Tundra => 1.0,
            _ => 0.0,
        }));
        return (Cover: System.Math.Min(1.0, chance * reach), Pine: pine);
    }

    /// <summary>
    /// Bosque cerrado, abierto y claros (`scenery_v2.md` §2): un ruido de
    /// ~300 u. En los prados, arboledas (manchas de árboles).
    /// </summary>
    public static double _forestDensity(Vector3 p, Biome biome)
    {
        var q = SceneryPlacementLib._noisePoint;
        q.SetFrom(p);
        q.Scale(1.0 / 300L);
        double wide = SceneryPlacementLib._valueNoise(q);
        q.SetFrom(p);
        q.Scale(1.0 / 90L);
        q.SetValues(q.X + 7L, q.Y + 7L, q.Z + 7L);
        double n = wide * 0.7 + SceneryPlacementLib._valueNoise(q) * 0.3;
        switch (biome)
        {
            case var c9_ when c9_ == Biome.Forest:
            case var c10_ when c10_ == Biome.ColdForest:
                // < 0,3 claro, 0,3–0,5 abierto, > 0,5 cerrado (§16.3).
                if (n < 0.3)
                {
                    return SceneryPlacementLib._smooth(0.24, 0.3, n) * 0.53;
                }
                if (n < 0.5)
                {
                    return 0.53 + SceneryPlacementLib._smooth(0.42, 0.5, n) * 0.47;
                }
                return 1.0;
            case var c11_ when c11_ == Biome.Meadow:
            case var c12_ when c12_ == Biome.DryGrass:
            case var c13_ when c13_ == Biome.Hills:
                double g = SceneryPlacementLib._smooth(0.45, 0.75, n);
                return 2.4 * g * g;
            default:
                return 1.0;
        }
    }

    public static PlantKind _pickTree(Biome biome, double roll, double density, double height)
    {
        // Junto al agua, sauces.
        if (height < 4L && ((biome == Biome.Swamp) || (biome == Biome.Meadow) || (biome == Biome.Forest)) && roll < 0.5)
        {
            return PlantKind.Willow;
        }
        switch (biome)
        {
            case var c14_ when c14_ == Biome.Forest:
                if (density >= 0.99)
                {
                    return (roll < 0.75) ? PlantKind.TallForest : (roll < 0.9) ? PlantKind.Oak : PlantKind.Birch;
                }
                return (roll < 0.45) ? PlantKind.Oak : (roll < 0.8) ? PlantKind.TallForest : PlantKind.Birch;
            case var c15_ when c15_ == Biome.ColdForest:
                return (roll < 0.75) ? PlantKind.Pine : PlantKind.Birch;
            case var c16_ when c16_ == Biome.Swamp:
                return (roll < 0.6) ? PlantKind.Willow : (roll < 0.85) ? PlantKind.TallForest : PlantKind.Birch;
            case var c17_ when c17_ == Biome.Hills:
                return (roll < 0.5) ? PlantKind.Pine : PlantKind.Oak;
            case var c18_ when c18_ == Biome.Meadow:
                return (roll < 0.6) ? PlantKind.Oak : PlantKind.Birch;
            case var c19_ when c19_ == Biome.Tundra:
                return PlantKind.Pine;
            default:
                return PlantKind.Oak;
        }
    }

    public static PlantKind _pickBush(Biome biome, double roll, double density)
    {
        // Tiradas acumuladas por bioma: helecho, mata, bayas, seca y tronco
        // caído (§16.3). En el bosque abierto y el borde de los claros llega
        // más luz: más matas.
        double open = 1L - D.Clamp((double)density, 0.0, 1.0);
        var (fern, round, berry, dry, log) = (((double, double, double, double, double))(biome switch
        {
            var c20_ when c20_ == Biome.Forest => (0.04 + 0.14 * density, 0.05 + 0.06 * open, 0.03, 0.0, 0.012),
            var c21_ when c21_ == Biome.ColdForest => (0.03 + 0.08 * density, 0.03 + 0.04 * open, 0.0, 0.0, 0.015),
            var c22_ when c22_ == Biome.Swamp => (0.12, 0.04, 0.0, 0.0, 0.01),
            var c23_ when c23_ == Biome.Meadow => (0.0, 0.025, 0.02, 0.0, 0.0),
            var c24_ when c24_ == Biome.Hills => (0.0, 0.03, 0.01, 0.0, 0.0),
            var c25_ when c25_ == Biome.DryGrass => (0.0, 0.0, 0.0, 0.04, 0.0),
            var c26_ when c26_ == Biome.Plateau => (0.0, 0.0, 0.0, 0.03, 0.0),
            var c27_ when c27_ == Biome.Tundra => (0.0, 0.0, 0.0, 0.02, 0.0),
            _ => (0.0, 0.0, 0.0, 0.0, 0.0),
        }));
        double acc = fern;
        if (roll < acc)
        {
            return PlantKind.Fern;
        }
        acc += round;
        if (roll < acc)
        {
            return PlantKind.RoundBush;
        }
        acc += berry;
        if (roll < acc)
        {
            return PlantKind.BerryBush;
        }
        acc += dry;
        if (roll < acc)
        {
            return PlantKind.DryBush;
        }
        acc += log;
        if (roll < acc)
        {
            return PlantKind.Log;
        }
        return null;
    }

    /// <summary>
    /// Semilla de una capa de un parche: aritmética fija (igual en todas las
    /// máquinas y ejecuciones; `Object.hash` no lo promete).
    /// </summary>
    public static long _seedFor(long seed, PatchKey k, long layer)
    {
        return ((((((seed * 73856093) ^ (k.Face * 19349663)) ^ (k.Level * 83492791)) ^ (k.X * 2654435761L)) ^ (k.Y * 40503)) ^ (layer * 1000003)) & 0x3fffffff;
    }

    public static double _smooth(double e0, double e1, double x)
    {
        double t = D.Clamp((double)((x - e0) / (e1 - e0)), 0.0, 1.0);
        return t * t * (3L - 2L * t);
    }

    /// <summary>
    /// Ruido de valor 3D (0..1), fijo (no depende de la semilla: la forma de
    /// los bosques ya la da el bioma, que sí depende).
    /// </summary>
    public static double _valueNoise(Vector3 p)
    {
        long ix = D.Floor(p.X);
        long iy = D.Floor(p.Y);
        long iz = D.Floor(p.Z);
        double fx = p.X - ix;
        double fy = p.Y - iy;
        double fz = p.Z - iz;
        double ux = fx * fx * (3L - 2L * fx);
        double uy = fy * fy * (3L - 2L * fy);
        double uz = fz * fz * (3L - 2L * fz);
        double h(long a, long b, long c)
        {
            long n = ((a * 73856093) ^ (b * 19349663)) ^ (c * 83492791);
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
