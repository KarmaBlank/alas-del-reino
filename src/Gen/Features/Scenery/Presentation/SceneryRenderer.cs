// Traducido de features/scenery/presentation/scenery_renderer.dart.
#nullable disable
namespace Worldloom.Features.Scenery.Presentation;


/// <summary>
/// Escenografía v2 alrededor de la cámara (`scenery_v2.md`): árboles,
/// matas y piedras instanciados por parches de ~77 u (dos niveles más
/// gruesos que los finos del terreno), repartidos en un isolate por
/// `placeScenery`.
///
/// - Cerca (&lt; [_nearIn]): también el sotobosque y las formas sólidas.
/// - Cada parche carga sus niveles según su distancia ([PatchTier]).
/// - Los árboles lejanos son impostores hasta ~900 u.
///
/// Todo usa la luz del terreno (cel shading, acuarela, sombras de nubes).
/// </summary>
public partial class SceneryRenderer
{
    /// <summary>
    /// Qué queda en pie (la tala de la fase 3). Se vuelve a preguntar cuando
    /// cambia su `revision`.
    /// </summary>
    public static SceneryPresence Presence;
    /// <summary>
    /// Cuánto se ve la fruta de cada mata de bayas (`recursos.md` §5.7.1):
    /// 0 sacudida, 1 puesta. Con su propia [SceneryPresence.revision]: al
    /// cambiar solo se rehace la capa de las bayas de lo cercano.
    /// </summary>
    public static SceneryPresence BerryPresence;
    /// <summary>
    /// La escenografía del mundo que se ve (para la tala, `recursos.md`
    /// §5.11).
    /// </summary>
    public static SceneryRenderer Current;
    /// <summary>
    /// Los registros de los árboles plantados (`recursos.md` §5.16): así la
    /// tala los corta con su propia malla, igual que a los del mundo. Lo
    /// pone el campamento.
    /// </summary>
    public static System.Func<long, float[]> PlantedRecords;
    /// <summary>`--normales-copa`: las hojas de plano pintan su normal (§26.5).</summary>
    public static bool DebugNormals = false;
    /// <summary>
    /// Fundido de las hojas sueltas del roble (se suman encima de las
    /// matas), en u desde la cámara (`vegetacion_matematica.md` §3.13 y
    /// §4): Media 6–12, Alta 10–18. Lo fija la calidad
    /// ([WorldGame.setQualityMode]).
    /// </summary>
    public static Vector2 LeafBand = Vector2.Create(10.0, 18.0);
    /// <summary>`--sin-hojas-sueltas`: solo matas (la foto del «antes»).</summary>
    public static bool NoSingleLeaves = false;
    /// <summary>
    /// El sol a través de las copas facetadas (`vegetacion_matematica.md`
    /// §3.17, aprobado por el dueño el 2026-12-26). `--foto-copa` lo apaga
    /// para la foto del «antes» y `--sin-sol-hojas` para medir su costo.
    /// </summary>
    public static double LeafGlow = 1.0;
    /// <summary>El arbusto que se sacude: su pie y a cuánto alcanza (0: ninguno), y cuánto se corre por u de alto (`recursos.md` §5.7.2).</summary>
    public static Vector4 JoltAt = Vector4.Create(0.0, 0.0, 0.0, 0.0);
    public static Vector4 JoltDir = Vector4.Create(0.0, 0.0, 0.0, 0.0);
    /// <summary>`--facing-copa`: en vez de la normal, cuánto mira de frente (gris).</summary>
    public static bool DebugFacing = false;
    /// <summary>El suelo picado (matas y piedras chicas sobre un hoyo no se dibujan).</summary>
    public static SceneryGroundCut GroundCut;
    /// <summary>
    /// Instancias por cuadro que se ponen en las capas (al menos una capa
    /// de un parche por cuadro, aunque se pase).
    /// </summary>
    public const long _putBudget = 450;
    /// <summary>Instancias por cuadro que se rehacen (al menos un parche).</summary>
    public const long _redoBudget = 600;
    /// <summary>Objetos por cuadro que se revisan (al menos un parche).</summary>
    public const long _scanBudget = 2000;
    // Nada aparece ni se va a la vista (`scenery_v2.md` §12): cada umbral
    // deja todos los objetos del parche fuera del alcance de lo que carga.
    // Un objeto está a lo sumo a [_patchSlack] del centro del parche (medio
    // parche de ~77 u + lo que sube o baja el terreno dentro de él).
    public const double _patchSlack = 95.0;
    /// <summary>
    /// Parches que traen lo cercano (sotobosque y formas sólidas): las
    /// matas se ven hasta 110 u. Las formas se sueltan pasado [_solidOut].
    /// </summary>
    public const double _nearIn = 220.0;
    public const double _solidOut = 250.0;
    /// <summary>
    /// Los parches entran más allá del fin de los impostores (900 u) y se
    /// olvidan algo más lejos.
    /// </summary>
    public const double _farIn = 1040.0;
    public const double _farOut = 1080.0;
    /// <summary>
    /// Distancias de [PatchTier] (centro del parche), con histéresis: el
    /// detalle se ve hasta [treeLodEnd]; el nivel simple, hasta [treeOutEnd].
    /// </summary>
    public const double _detailIn = 145.0;
    /// <summary>
    /// Distancias de [PatchTier] (centro del parche), con histéresis: el
    /// detalle se ve hasta [treeLodEnd]; el nivel simple, hasta [treeOutEnd].
    /// </summary>
    public const double _detailOut = 175.0;
    public const double _midIn = 212.0;
    public const double _midOut = 242.0;
    /// <summary>Hasta dónde se vuelve a preguntar por lo talado.</summary>
    public const double _presenceReach = 300.0;
    public const long _maxCache = 900;
    public const long _batch = 6;
    /// <summary>Al cargar se arma todo el anillo de una vez, en tandas grandes.</summary>
    public const long _loadBatch = 32;
    // Parches de ~100 u: el del viajero y sus vecinos.
    public const double _cutReach = 110.0;
    public long _berryRevision = -1;
    /// <summary>Los árboles que se talan, con su propia malla cortada.</summary>
    public TreeCutView Cuts;
    public long _cutsRevision = 0;
    /// <summary>Las piedras que se pican, con su propia forma lascada.</summary>
    public RockBreakView Breaks;
    public long _cutRevision = -1;
    public readonly PlanetConfig Config;
    public readonly SceneryObstacles Obstacles;
    public readonly InstanceLayer _rocks;
    public readonly InstanceLayer _trees;
    public readonly InstanceLayer _bushes;
    public readonly InstanceLayer _rosettes;
    public readonly InstanceLayer _berries;
    public readonly ImpostorLayer _impostors;
    public readonly DartList<(Vector3 CrownCenter, Vector3 CrownRadii, double Height, double TrunkRadius)> _measures;
    /// <summary>
    /// Reloj que solo avanza (s): nacimiento de lo que aparece (fundido de
    /// entrada, `scenery_v2.md` §4).
    /// </summary>
    public double _clock = 0.0;
    public readonly long _level;
    public readonly TerrainSampler _sampler;
    /// <summary>
    /// Centro de cada parche sobre el terreno (con su altura: en una ladera
    /// el centro sin altura engaña por cientos de u).
    /// </summary>
    public readonly DartMap<PatchKey, Vector3> _centers = new DartMap<PatchKey, Vector3>();
    /// <summary>
    /// Cuándo aparecieron las matas de cada parche (llegan con la versión
    /// cercana, a veces después que el parche).
    /// </summary>
    public readonly DartMap<PatchKey, double> _bushBorn = new DartMap<PatchKey, double>();
    public readonly Node Root = new Node(name: "scenery");
    /// <summary>Lo repartido de cada parche (y si trae lo cercano).</summary>
    public readonly DartMap<PatchKey, (SceneryPatch Data, bool Near)> _built = new DartMap<PatchKey, (SceneryPatch Data, bool Near)>();
    /// <summary>Cuándo apareció cada parche que se muestra.</summary>
    public readonly DartMap<PatchKey, double> _born = new DartMap<PatchKey, double>();
    /// <summary>Cuánto carga cada parche que se muestra.</summary>
    public readonly DartMap<PatchKey, PatchTier> _tiers = new DartMap<PatchKey, PatchTier>();
    /// <summary>Parches con sus formas sólidas cargadas.</summary>
    public readonly DartSet<PatchKey> _solid = new DartSet<PatchKey>();
    /// <summary>
    /// Lo que falta poner de cada parche, por capa (0 piedras, 1 árboles,
    /// 2 matas, 3 impostores, 4 formas sólidas): se pone de a poco, con un
    /// tope de instancias por cuadro ([_putBudget]), para que un parche que
    /// llega no se pague entero en un cuadro.
    /// </summary>
    public readonly DartListQueue<(PatchKey, long)> _pending = new DartListQueue<(PatchKey, long)>();
    /// <summary>
    /// Parches por rehacer (otro nivel de detalle, o cambió lo que queda en
    /// pie): de a poco, con [_redoBudget] instancias por cuadro, el más
    /// cercano primero. Antes se rehacían todos en un cuadro: 40–46 ms al
    /// cambiar la presencia o al pasar muchos de nivel (`rendimiento.md`
    /// §4.4).
    /// </summary>
    public readonly DartMap<PatchKey, bool> _redo = new DartMap<PatchKey, bool>();
    /// <summary>
    /// Lo que muestra cada parche (`scenery_v2.md` §8.1): la escala de cada
    /// objeto (lo talado, lo que dibujan [cuts] y [breaks]) y, cerca, qué
    /// piedras y matas esconde lo picado. Cuando cambia la presencia o lo
    /// picado, se revisa de a poco ([_scan]) y solo se rehacen los parches
    /// cuya firma cambió. Antes se rehacía todo a 300 u con cada cambio del
    /// mundo (cada hachazo, cada golpe del pico): el dueño perdía teclas.
    /// </summary>
    public readonly DartMap<PatchKey, float[]> _sigShown = new DartMap<PatchKey, float[]>();
    /// <summary>
    /// Qué ids del parche dejaron de chocar la última vez que se pusieron sus
    /// formas. No alcanza con [_sigShown]: una piedra picada ya no la dibuja la
    /// escenografía, así que al partirse nada cambiaba a la vista y su choque
    /// volvía, invisible, cuando los pedazos se esfumaban (`recursos.md` §5.12).
    /// </summary>
    readonly DartMap<PatchKey, List<long>> _sigSolid = new();
    public readonly DartMap<PatchKey, byte[]> _sigCut = new DartMap<PatchKey, byte[]>();
    /// <summary>Parches por revisar; true: también lo picado.</summary>
    public readonly DartMap<PatchKey, bool> _scan = new DartMap<PatchKey, bool>();
    public System.Func<float[], long, bool> _cutRock;
    public System.Func<float[], long, bool> _cutBush;
    public long _presenceRevision = -1;
    public bool _building = false;
    public double _sinceCheck = 0.0;
    public bool _reflectNear = false;

    public struct CtorPrivate { }
    public SceneryRenderer(CtorPrivate _, PlanetConfig config, SceneryObstacles obstacles, InstanceLayer _rocks, InstanceLayer _trees, InstanceLayer _bushes, InstanceLayer _rosettes, InstanceLayer _berries, ImpostorLayer _impostors, DartList<(Vector3 CrownCenter, Vector3 CrownRadii, double Height, double TrunkRadius)> _measures, PreprocessedMaterial cutMaterial, DartList<MeshArraysOfMeshArrays> treeMeshes)
    {
        this.Config = config;
        this.Obstacles = obstacles;
        this._rocks = _rocks;
        this._trees = _trees;
        this._bushes = _bushes;
        this._rosettes = _rosettes;
        this._berries = _berries;
        this._impostors = _impostors;
        this._measures = _measures;
        this._level = SceneryObjectsLib.SceneryPatchLevel(config);
        this._sampler = new TerrainSampler(config);
        // La tala en la misma malla (`recursos.md` §5.11).
        Cuts = new TreeCutView(cutMaterial, (long proto) => (proto >= 0 && proto < treeMeshes.Length) ? (MeshArraysOfMeshArrays)(treeMeshes[proto]) : (MeshArraysOfMeshArrays)(null), PlantRecord);
        // El pico en la misma piedra (`recursos.md` §5.12).
        var o1_ = new RockBreakView(cutMaterial, Config.Seed, (a0) => RockRecord(a0));
        // El choque de la piedra picada sigue a lo que queda.
        o1_.SolidCuts = Obstacles.RockCuts;
        Breaks = o1_;
        Current = this;
        var o2_ = Root;
        o2_.Add(_rocks.Root);
        o2_.Add(_trees.Root);
        o2_.Add(_bushes.Root);
        o2_.Add(_rosettes.Root);
        o2_.Add(_berries.Root);
        o2_.Add(_impostors.Root);
        o2_.Add(Cuts.Root);
        o2_.Add(Breaks.Root);
        // Piedras chicas (≤ 0,5 u de alto) sobre lo picado no se dibujan
        // (`picar.md` §1).
        bool cut(float[] r, long off)
        {
            var g = GroundCut;
            if ((g is null) || (double)r[off + 29] > 0.5)
            {
                return false;
            }
            return g.Hides((double)r[off + 12], (double)r[off + 13], (double)r[off + 14]);
        }
        // Las matas, de cualquier alto, si se picó bajo su centro o el borde
        // de su huella (la cúpula, de ~0,8 u, quedaba flotando sobre el hoyo;
        // el dueño, 2026-12-17). La huella: 0,6 del alto de la ficha.
        bool cutBush(float[] r, long off)
        {
            var g = GroundCut;
            if (g is null)
            {
                return false;
            }
            double x = (double)r[off + 12];
            double y = (double)r[off + 13];
            double z = (double)r[off + 14];
            if (g.Hides(x, y, z))
            {
                return true;
            }
            double rad = 0.6 * (double)r[off + 29];
            var ax = Vector3.Create((double)r[off], (double)r[off + 1], (double)r[off + 2]);
            ax.Normalize();
            var az = Vector3.Create((double)r[off + 8], (double)r[off + 9], (double)r[off + 10]);
            az.Normalize();
            foreach (var it3_ in DartList<(double, double)>.Unmodifiable(new (double, double)[]
            {
                (1.0, 0.0),
                (-1.0, 0.0),
                (0.0, 1.0),
                (0.0, -1.0),
            }))
            {
                double a = it3_.Item1;
                double b = it3_.Item2;
                if (g.Hides(x + (ax.X * a + az.X * b) * rad, y + (ax.Y * a + az.Y * b) * rad, z + (ax.Z * a + az.Z * b) * rad))
                {
                    return true;
                }
            }
            return false;
        }
        _cutRock = cut;
        _cutBush = cutBush;
        _rocks.CutAt = cut;
        _bushes.CutAt = cutBush;
        _rosettes.CutAt = cutBush;
        _berries.CutAt = cutBush;
    }

    /// <summary>Medidas de las variantes de este mundo (alto, tronco, copa).</summary>
    public DartList<(Vector3 CrownCenter, Vector3 CrownRadii, double Height, double TrunkRadius)> Measures
    {
        get => _measures;
    }

    /// <summary>Lo que se dibuja: lo que queda en pie, menos lo que dibuja [cuts].</summary>
    public SceneryPresence _shown
    {
        get
        {
            var p = Presence;
            if (Cuts.Ids.IsEmpty && Breaks.Ids.IsEmpty)
            {
                return p;
            }
            return new CutPresence(p, Cuts, Breaks);
        }
    }

    /// <summary>El registro del árbol [id] (cargado cerca), o null.</summary>
    public float[] PlantRecord(long id)
    {
        float[] planted = (PlantedRecords is { } t4_ ? t4_(id) : default(float[]));
        if (planted is not null)
        {
            return planted;
        }
        foreach ((SceneryPatch Data, bool Near) b in _built.Values)
        {
            if (!b.Near)
            {
                continue;
            }
            long[] ids = b.Data.PlantIds;
            for (long i = 0; i < ids.Length; i++)
            {
                if (ids[i] != id)
                {
                    continue;
                }
                return DartTyped.Float32ListSublistView(b.Data.Plants, i * SceneryRecordsLib.RecordStride, (i + 1) * SceneryRecordsLib.RecordStride);
            }
        }
        return null;
    }

    /// <summary>
    /// El registro de la piedra [id] (cargada cerca), o null. Solo de los
    /// parches cercanos, como [plantRecord]: el de un parche lejano trae su
    /// fundido de lejos y de cerca no se dibujaría. [far]: también de los
    /// lejanos (para leer su color o su pasto, no para dibujarla).
    /// </summary>
    public float[] RockRecord(long id, bool far = false)
    {
        foreach ((SceneryPatch Data, bool Near) b in _built.Values)
        {
            if ((!b.Near) && (!far))
            {
                continue;
            }
            long[] ids = b.Data.RockIds;
            for (long i = 0; i < ids.Length; i++)
            {
                if (ids[i] != id)
                {
                    continue;
                }
                return DartTyped.Float32ListSublistView(b.Data.Rocks, i * SceneryRecordsLib.RecordStride, (i + 1) * SceneryRecordsLib.RecordStride);
            }
        }
        return null;
    }

    /// <summary>La banda de [leafBand] para la calidad: Alta más lejos.</summary>
    public static Vector2 LeafBandFor(bool high)
    {
        return NoSingleLeaves ? Vector2.Create(-2.0, -1.0) : (high ? Vector2.Create(14.0, 34.0) : Vector2.Create(8.0, 20.0));
    }

    /// <summary>
    /// [obstacles]: donde se anotan las formas sólidas de lo cercano, para
    /// que el viajero choque con ellas.
    /// </summary>
    public static async Task<SceneryRenderer> Create(PlanetConfig config, SceneryObstacles obstacles)
    {
        (ImpostorAtlas Atlas, DartList<(MeshData Lod0, MeshData Lod1)?> Berries, (byte[] Rgba, long Size) Clumps, DartList<(Vector3 CrownCenter, Vector3 CrownRadii, double Height, double TrunkRadius)> Measures, DartList<(MeshData Lod0, MeshData Lod1)> Plants, DartList<(MeshData Lod0, MeshData Lod1)> Rocks, (byte[] Rgba, long Size) Rosettes, DartList<MeshArraysOfMeshArrays> TreeMeshes) assets = await IsolatesLib.Compute<long, (ImpostorAtlas Atlas, DartList<(MeshData Lod0, MeshData Lod1)?> Berries, (byte[] Rgba, long Size) Clumps, DartList<(Vector3 CrownCenter, Vector3 CrownRadii, double Height, double TrunkRadius)> Measures, DartList<(MeshData Lod0, MeshData Lod1)> Plants, DartList<(MeshData Lod0, MeshData Lod1)> Rocks, (byte[] Rgba, long Size) Rosettes, DartList<MeshArraysOfMeshArrays> TreeMeshes)>((a0) => SceneryRendererLib._buildAssets(a0), config.Seed);
        // El atlas de matas del roble (§26.5), con mipmaps: lineal, que el
        // borde del SDF quede limpio y no titile de lejos.
        var clumps = Texture2D.FromPixels(assets.Clumps.Rgba, assets.Clumps.Size, assets.Clumps.Size, content: TextureContent.Data, sampling: new TextureSampling(maxMipmapLevels: 5L, addressMode: SamplerAddressMode.ClampToEdge));
        var rosettes = Texture2D.FromPixels(assets.Rosettes.Rgba, assets.Rosettes.Size, assets.Rosettes.Size, content: TextureContent.Data, sampling: new TextureSampling(maxMipmapLevels: 5L, addressMode: SamplerAddressMode.ClampToEdge));
        async Task<PreprocessedMaterial> material(double lodStart, double lodEnd, Texture2D atlas = null)
        {
            var tex = atlas ?? clumps;
            var m = await MaterialRegistryLib.LoadFmatMaterial("assets/materials/scenery.fmat");
            // Redondeado pero tallado.
            var o5_ = m.Parameters;
            o5_.SetFloat("facet", 0.3);
            o5_.SetVec2("lod_band", Vector2.Create(lodStart, lodEnd));
            o5_.SetTexture("clump_atlas", tex.GpuTexture, sampler: tex.SampledSampler);
            o5_.SetFloat("debug_normals", DebugFacing ? 2.0 : (DebugNormals ? 1.0 : 0.0));
            // Bandas toon duras en todas las hojas de plano (§3.15): el pino
            // WW y el roble simplificado.
            o5_.SetFloat("toon_bands", 1.0);
            return m;
        }
        // El sólido exacto de cada variante de piedra (§20.6).
        var o6_ = obstacles;
        o6_.RockHulls = RockVariantsLib.BuildRockHulls(config.Seed);
        o6_.RockFaces = RockVariantsLib.BuildRockHullFaces(config.Seed);
        // Presupuesto de dibujos (`scenery_v2.md` §13): cada malla viva es un
        // dibujo por pase. Piedras y matas, un solo nivel (banda de detalle
        // vacía), sin sombra y fuera del reflejo; los árboles dan sombra con
        // sus dos niveles y solo el simple entra en el reflejo.
        var rocks = new InstanceLayer(await material(-2.0, -1.0), assets.Rocks.Cast<(MeshData Lod0, MeshData Lod1)?>(), name: "rocks", singleLod: true);
        var trees = new InstanceLayer(await material(SceneryPlacementLib.TreeLodStart, SceneryPlacementLib.TreeLodEnd), assets.Plants.Sublist(0L, PlantGeneratorLib.TreePrototypeCount).Cast<(MeshData Lod0, MeshData Lod1)?>(), name: "trees", shadowProxy: true, reflectLods: DartSet<long>.Of(new long[] { 1L }), boundsPad: 2.0, lodBand: (SceneryPlacementLib.TreeLodStart, SceneryPlacementLib.TreeLodEnd));
        // El arbusto redondo de rosetas (§3.14 de vegetacion_matematica.md)
        // va en su capa: dos niveles y el atlas de rosetas. Las demás matas,
        // en la de un nivel.
        var bushPlants = assets.Plants.Sublist(PlantGeneratorLib.TreePrototypeCount);
        // PlantKind.roundBush es la primera de las matas; -1: interruptor apagado.
        long rosette = PlantGeneratorLib.RosetteBushInGame ? 0L : -1L;
        var bushes = new InstanceLayer(await material(-2.0, -1.0), D.Build(new DartList<(MeshData Lod0, MeshData Lod1)?>(), l7_ =>
        {
            for (long i = 0; i < bushPlants.Length; i++)
            {
                l7_.Add((i == rosette) ? ((MeshData Lod0, MeshData Lod1)?)(null) : ((MeshData Lod0, MeshData Lod1)?)(bushPlants[i]));
            }
        }), name: "bushes", singleLod: true, firstPrototype: PlantGeneratorLib.TreePrototypeCount);
        var rosetteBushes = new InstanceLayer(await material(SceneryPlacementLib.BushLodStart, SceneryPlacementLib.BushLodEnd, atlas: rosettes), D.Build(new DartList<(MeshData Lod0, MeshData Lod1)?>(), l8_ =>
        {
            for (long i = 0; i < bushPlants.Length; i++)
            {
                l8_.Add((i == rosette) ? ((MeshData Lod0, MeshData Lod1)?)(bushPlants[i]) : ((MeshData Lod0, MeshData Lod1)?)(null));
            }
        }), name: "rosettes", firstPrototype: PlantGeneratorLib.TreePrototypeCount, boundsPad: 0.5, lodBand: (SceneryPlacementLib.BushLodStart, SceneryPlacementLib.BushLodEnd));
        // La fruta de las matas de bayas, aparte (`recursos.md` §5.7.1): con el
        // material de las matas (el mismo viento) y un prototipo por mata; las
        // que no dan fruta no tienen malla aquí.
        var berries = new InstanceLayer(bushes.Material, assets.Berries, name: "berries", singleLod: true, firstPrototype: PlantGeneratorLib.TreePrototypeCount);
        var impostors = await ImpostorLayer.Create(assets.Atlas);
        return new SceneryRenderer(default(SceneryRenderer.CtorPrivate), config, obstacles, rocks, trees, bushes, rosetteBushes, berries, impostors, assets.Measures, await material(-2.0, -1.0), assets.TreeMeshes);
    }

    /// <summary>Las capas, para el desglose de la prueba de rendimiento (§9.8).</summary>
    public IEnumerable<InstanceLayer> DebugLayers
    {
        get => _layers;
    }

    public IEnumerable<InstanceLayer> _layers
    {
        get => DartList<InstanceLayer>.Of(new InstanceLayer[] { _rocks, _trees, _bushes, _rosettes, _berries });
    }

    public IEnumerable<PreprocessedMaterial> _materials
    {
        get => D.Build(new DartList<PreprocessedMaterial>(), l9_ =>
        {
            foreach (var l in DartList<InstanceLayer>.Of(new InstanceLayer[] { _rocks, _trees, _bushes, _rosettes }))
            {
                l9_.Add(l.Material);
            }
            l9_.Add(_impostors.Material);
            l9_.Add(Cuts.Material);
        });
    }

    /// <summary>
    /// Las piedras repartidas a menos de [reach] de [from] (base en el suelo
    /// y ancho), de la más cercana a la más lejana; para `--foto-rocas`.
    /// </summary>
    public DartList<(Vector3 Ground, double Width)> RocksNear(Vector3 from, double reach)
    {
        DartList<(double D, Vector3 Ground, double Width)> @out = new DartList<(double D, Vector3 Ground, double Width)>();
        foreach ((SceneryPatch Data, bool Near) b in _built.Values)
        {
            float[] r = b.Data.Rocks;
            for (long i = 0; i + SceneryRecordsLib.RecordStride <= r.Length; i += SceneryRecordsLib.RecordStride)
            {
                var g = Vector3.Create((double)r[i + 12], (double)r[i + 13], (double)r[i + 14]);
                double d = g.DistanceTo(from);
                if (d > reach)
                {
                    continue;
                }
                double w = Vector3.Create((double)r[i], (double)r[i + 1], (double)r[i + 2]).Length;
                @out.Add((D: d, Ground: g, Width: w));
            }
        }
        @out.Sort(((double D, Vector3 Ground, double Width) a, (double D, Vector3 Ground, double Width) b) => D.Compare(a.D, b.D));
        return D.Build(new DartList<(Vector3 Ground, double Width)>(), l10_ =>
        {
            foreach ((double D, Vector3 Ground, double Width) o in @out)
            {
                l10_.Add((Ground: o.Ground, Width: o.Width));
            }
        });
    }

    public string DebugStats
    {
        get => ($"scen={_built.Length}/{_born.Length} arb={_trees.Count} " + $"imp={_impostors.Count} mat={_bushes.Count} rocas={_rocks.Count} " + $"mallas={_trees.LiveMeshes + _bushes.LiveMeshes + _rocks.LiveMeshes + 1}");
    }

    /// <summary>Ajustes del cel shading (panel de ajustes).</summary>
    public void ApplyCel()
    {
        foreach (var m in _materials)
        {
            CelStyle.ApplyTo(m);
        }
    }

    /// <summary>
    /// Los árboles cercanos también en el reflejo del agua (`water.md`
    /// §14.5); en Calidad Baja, solo el nivel simple, como antes.
    /// </summary>
    public bool ReflectNearTrees
    {
        set
        {
            if (@value == _reflectNear)
            {
                return;
            }
            _reflectNear = @value;
            _trees.ReflectNear = @value;
        }
    }

    public void SetClouds(CloudField @field)
    {
        foreach (var m in _materials)
        {
            CloudShadowParamsLib.SetCloudShadowParams(m, @field);
        }
    }

    /// <summary>
    /// Los materiales de piedras, árboles y arbustos (el clima les pone el
    /// viento, `clima.md` §11.3).
    /// </summary>
    public IEnumerable<PreprocessedMaterial> Materials
    {
        get => _materials;
    }

    /// <summary>Arma lo cercano antes de mostrar el mundo.</summary>
    public async Task Load(Vector3 camera)
    {
        for (long i = 0; i < 80; i++)
        {
            var wanted = _wanted(camera);
            bool ready = wanted.Entries.Every((DartMapEntry<PatchKey, double> e) => (D.R(e.Value) > _nearIn) ? _built.ContainsKey(((PatchKey)(object)e.Key)) : (_built.Get(((PatchKey)(object)e.Key)) is { } t11_ ? t11_.Near : default(bool?)) ?? false);
            if (ready)
            {
                break;
            }
            await _refresh(wanted, camera, batch: _loadBatch);
        }
        // Al cargar todo de una vez (todavía no se ve el mundo).
        _pump(D.Shl(1L, 30), camera);
        _impostors.Flush(all: true);
    }

    public void Update(Vector3 camera, double dt, Vector3 sunDirection = null, Vector3 fillColor = null, Vector3 rimColor = null, Vector3 bounceColor = null, double? time = default, Vector3 sunColor = null)
    {
        _clock += dt;
        foreach (var m in _materials)
        {
            TerrainLookLib.SetTerrainLook(m, camera: camera, sunDirection: sunDirection, fillColor: fillColor, rimColor: rimColor, bounceColor: bounceColor, time: time);
            m.Parameters.SetFloat("clock", _clock);
            // Solo `scenery.fmat` tiene la banda (§3.9): pedirla a otro material
            // tira una excepción por cuadro y el juego quedaba a 2 FPS.
            if (m.Parameters.HasParameter("leaf_band"))
            {
                m.Parameters.SetVec2("leaf_band", LeafBand);
            }
            if (m.Parameters.HasParameter("leaf_glow"))
            {
                m.Parameters.SetFloat("leaf_glow", LeafGlow);
            }
            if (m.Parameters.HasParameter("jolt_at"))
            {
                m.Parameters.SetVec4("jolt_at", JoltAt);
                m.Parameters.SetVec4("jolt_dir", JoltDir);
            }
            // La distancia de dibujado (`rendimiento.md` §9.8, etapa C).
            if (m.Parameters.HasParameter("out_scale"))
            {
                m.Parameters.SetFloat("out_scale", DrawDistance.Scale);
            }
            // Los impostores lejanos solo se acercan (más allá no hay parches).
            if (m.Parameters.HasParameter("far_band"))
            {
                double k = System.Math.Min(DrawDistance.Scale, 1.0);
                m.Parameters.SetVec2("far_band", Vector2.Create(820L * k, 900L * k));
            }
        }
        SubLaps.Mark("escenario:luz");
        var p = Presence;
        var cut = GroundCut;
        bool cutChanged = (cut is not null) && (cut.Revision != _cutRevision);
        if (cutChanged)
        {
            _cutRevision = cut.Revision;
        }
        if (((p is not null) && (p.Revision != _presenceRevision)) || ((Cuts.Revision + Breaks.Revision * 7) != _cutsRevision))
        {
            _presenceRevision = (p is { } t12_ ? ((long?)t12_.Revision) : default(long?)) ?? (-1);
            _cutsRevision = Cuts.Revision + Breaks.Revision * 7;
            _applyPresence(camera);
        }
        else if (cutChanged)
        {
            _applyCut(camera);
        }
        SubLaps.Mark("escenario:cortes");
        // La fruta sacudida o que vuelve (`recursos.md` §5.7.1).
        var berry = BerryPresence;
        _berries.AlsoScale = berry;
        if ((berry is not null) && (berry.Revision != _berryRevision))
        {
            _berryRevision = berry.Revision;
            foreach (var k in _born.Keys)
            {
                if (_distance(k, camera) <= _cutReach)
                {
                    _berries.Refresh(k, _shown);
                }
            }
        }
        SubLaps.Mark("escenario:bayas");
        _drainScan(_scanBudget, camera);
        SubLaps.Mark("escenario:revisar");
        _drainRedo(_redoBudget, camera);
        SubLaps.Mark("escenario:rehacer");
        _pump(_putBudget, camera);
        SubLaps.Mark("escenario:poner");
        // De a una malla de impostores por cuadro (`scenery_v2.md` §23).
        _impostors.Flush();
        SubLaps.Mark("escenario:impostores");
        _sinceCheck += dt;
        if (_building || _sinceCheck < 0.3)
        {
            return;
        }
        _sinceCheck = 0.0;
        _refresh(_wanted(camera), camera);
        SubLaps.Mark("escenario:pedir");
    }

    public double _distance(PatchKey k, Vector3 camera)
    {
        return _center(k).DistanceTo(camera);
    }

    public Vector3 _center(PatchKey k)
    {
        return _centers.PutIfAbsent(k, () =>
        {
            var d = k.CenterDirection;
            d.Normalize();
            var s = _sampler.Sample(d.X, d.Y, d.Z);
            return d * (Config.Radius + s.Elevation * Config.MaxElevation);
        });
    }

    /// <summary>
    /// Parches que tocan y su distancia: los que se muestran, hasta
    /// [_farOut]; los nuevos, hasta [_farIn]. Se buscan bajando por el árbol
    /// de parches de cada cara (sin el LOD del terreno: con él, al subir o
    /// bajar la cámara los parches cambiaban de nivel y los árboles se iban
    /// y volvían de golpe).
    /// </summary>
    public DartMap<PatchKey, double> _wanted(Vector3 camera)
    {
        var @out = new DartMap<PatchKey, double>();
        void visit(PatchKey k)
        {
            if (k.Level == _level)
            {
                double d = _distance(k, camera);
                if (d < (_born.ContainsKey(k) ? _farOut : _farIn))
                {
                    @out[k] = d;
                }
                return;
            }
            var c = k.CenterDirection;
            c.Normalize();
            double reach = k.Size * Config.Radius + Config.MaxElevation;
            if (c.Scaled(Config.Radius).DistanceTo(camera) - reach > _farOut)
            {
                return;
            }
            k.Children.ForEach(visit);
        }
        for (long f = 0; f < 6; f++)
        {
            visit(new PatchKey(f, 0L, 0L, 0L));
        }
        if (_centers.Length > _maxCache * 2)
        {
            _centers.RemoveWhere((PatchKey k, Vector3 _1) => !@out.ContainsKey(k));
        }
        return @out;
    }

    public async Task _refresh(DartMap<PatchKey, double> wanted, Vector3 camera, long batch = 6)
    {
        // Lo que falta: primero lo cercano sin su versión cercana.
        var missing = D.Build(new DartList<(double D, PatchKey Key, bool Near)>(), l13_ =>
        {
            foreach (var e in wanted.Entries)
            {
                if ((D.R(e.Value) < _nearIn) ? !((_built.Get(((PatchKey)(object)e.Key)) is { } t14_ ? t14_.Near : default(bool?)) ?? false) : !_built.ContainsKey(((PatchKey)(object)e.Key)))
                {
                    l13_.Add((D: D.R(e.Value), Key: ((PatchKey)(object)e.Key), Near: D.R(e.Value) < _nearIn));
                }
            }
        });
        missing.Sort(((double D, PatchKey Key, bool Near) a, (double D, PatchKey Key, bool Near) b) => D.Compare((a.D + (a.Near ? 0L : 200L)), b.D + (b.Near ? 0L : 200L)));
        if (missing.IsNotEmpty)
        {
            _building = true;
            try
            {
                var pieces = missing.Take(batch).ToList();
                // En el hilo fijo del reparto: el índice de cuevas queda caliente
                // entre tandas (`scenery_v2.md` §2.2).
                var worker = await SceneryPlaceWorker.Of(Config);
                var built = await worker.Place((Keepouts: D.Build(new DartList<SceneryKeepout>(), l15_ =>
                {
                    l15_.AddAll(PracticeSite.KeepoutsFor(Config));
                    l15_.AddAll(HomeShrine.KeepoutsFor(Config));
                    l15_.AddAll(SceneryClearings.All);
                }), Measures: _measures, Pieces: D.Build(new DartList<(PatchKey Key, bool Near)>(), l16_ =>
                {
                    foreach ((double D, PatchKey Key, bool Near) p in pieces)
                    {
                        l16_.Add((Key: p.Key, Near: p.Near));
                    }
                })));
                for (long i = 0; i < pieces.Length; i++)
                {
                    var key = pieces[i].Key;
                    _built[key] = (Data: built[i], Near: pieces[i].Near);
                    // Si ya se mostraba (versión lejana), se reemplaza sin volver a
                    // nacer: no hay fundido de entrada otra vez.
                    if (_born.ContainsKey(key))
                    {
                        _put(key, camera);
                    }
                }
            }
            finally
            {
                _building = false;
                if (missing.Length > batch)
                {
                    _sinceCheck = 1.0;
                }
            }
        }
        _show(wanted, camera);
    }

    public void _show(DartMap<PatchKey, double> wanted, Vector3 camera)
    {
        foreach (var k in _born.Keys.Where((PatchKey k2) => !wanted.ContainsKey(k2)).ToList())
        {
            _born.RemoveOrNull(k);
            _bushBorn.RemoveOrNull(k);
            _sigShown.Remove(k);
            _sigSolid.Remove(k);
            _sigCut.Remove(k);
            _scan.RemoveOrNull(k);
            _tiers.Remove(k);
            foreach (var l in _layers)
            {
                l.Remove(k);
            }
            _impostors.Remove(k);
            if (_solid.Remove(k))
            {
                Obstacles.Remove(k);
            }
        }
        foreach (var it17_ in wanted.Entries)
        {
            var k = it17_.Key;
            double d = it17_.Value;
            if (!_built.ContainsKey(k))
            {
                continue;
            }
            if (!_born.ContainsKey(k))
            {
                _born[k] = _clock;
                _put(k, camera);
                continue;
            }
            var was = _tiers[k];
            var tier = _tiers[k] = _tier(was, d);
            if (tier != was)
            {
                _redo.PutIfAbsent(k, () => false);
            }
            if (d > _solidOut && _solid.Remove(k))
            {
                Obstacles.Remove(k);
            }
            // Al volver, lo sólido vuelve: sin esto las piedras y los árboles
            // de un parche ya puesto se atravesaban (`scenery.md` §6).
            else if (SolidAgain(d, _solid.Contains(k), _built.Get(k).Value.Near))
            {
                _putSolids(k, _built.Get(k).Value.Data);
                _solid.Add(k);
            }
        }
        _trim();
    }

    /// <summary>
    /// Pone (o vuelve a poner) el parche [k] en todas las capas: lo anota
    /// en la cola y [_pump] lo pone de a poco.
    /// </summary>
    public void _put(PatchKey k, Vector3 camera)
    {
        _tiers[k] = _tier(_tiers[k], _distance(k, camera));
        // Las matas nacen con el parche, o al llegar si llegan después.
        double born = _born.Get(k).Value;
        if (_built.Get(k).Value.Data.UnderstoryCount > 0)
        {
            _bushBorn.PutIfAbsent(k, () => (born == _clock) ? born : _clock);
        }
        _pending.RemoveWhere(((PatchKey, long) e) => D.Eq(e.Item1, k));
        for (long stage = 0; stage < 5; stage++)
        {
            _pending.Add((k, stage));
        }
    }

    /// <summary>Pone capas pendientes hasta gastar [budget] instancias.</summary>
    public void _pump(long budget, Vector3 camera)
    {
        long spent = 0;
        while (_pending.IsNotEmpty && spent < budget)
        {
            var (k, stage) = _pending.RemoveFirst();
            (SceneryPatch Data, bool Near)? b = _built.Get(k);
            double? born = _born.Get(k);
            // Ya no se muestra (o se olvidó): nada que poner.
            if ((b is null) || (born is null))
            {
                continue;
            }
            var tier = _tiers[k] ?? PatchTier.Far;
            var p = _shown;
            var data = b.Value.Data;
            switch (stage)
            {
                case 0:
                    // La firma de lo que se pone (para no rehacerlo sin cambios).
                    _sigShown[k] = _scales(data);
                    if ((GroundCut is not null) && _distance(k, camera) <= _cutReach + 40L)
                    {
                        _sigCut[k] = _cutFlags(data);
                    }
                    else
                    {
                        _sigCut.Remove(k);
                    }
                    _rocks.Put(k, data.Rocks, data.RockIds, born: born.Value, tier: tier, presence: p);
                    spent += data.RockCount;
                    break;
                case 1:
                    _trees.Put(k, data.Plants, data.PlantIds, born: born.Value, tier: tier, presence: p);
                    spent += data.PlantCount * ((tier == PatchTier.Detail) ? 3L : 2L);
                    break;
                case 2:
                    _bushes.Put(k, data.Understory, data.UnderstoryIds, born: _bushBorn.Get(k) ?? born.Value, tier: tier, presence: p);
                    _rosettes.Put(k, data.Understory, data.UnderstoryIds, born: _bushBorn.Get(k) ?? born.Value, tier: tier, presence: p);
                    _berries.Put(k, data.Understory, data.UnderstoryIds, born: _bushBorn.Get(k) ?? born.Value, tier: tier, presence: p);
                    spent += data.UnderstoryCount;
                    break;
                case 3:
                    _impostors.Put(k, data.Plants, data.PlantIds, born: born.Value, presence: p);
                    spent += data.PlantCount;
                    break;
                default:
                    if (b.Value.Near && _distance(k, camera) <= _solidOut)
                    {
                        _putSolids(k, data);
                        _solid.Add(k);
                    }
                    break;
            }
        }
    }

    /// <summary>Si a un parche que ya se ve le falta poner sus formas sólidas.</summary>
    public static bool SolidAgain(double d, bool solid, bool near) => near && !solid && d < _nearIn;

    public static PatchTier _tier(PatchTier current, double d)
    {
        if (d < _detailIn)
        {
            return PatchTier.Detail;
        }
        if ((current == PatchTier.Detail) && d < _detailOut)
        {
            return PatchTier.Detail;
        }
        if (d < _midIn)
        {
            return PatchTier.Mid;
        }
        if ((current != PatchTier.Far) && d < _midOut)
        {
            return PatchTier.Mid;
        }
        return PatchTier.Far;
    }

    List<long> _goneSolids(SceneryPatch data)
    {
        List<long> gone = [];
        if (Presence is { } p) foreach (long id in data.ObstacleIds) if (p.ScaleOf(id) <= 0) gone.Add(id);
        return gone;
    }

    /// <summary>
    /// Las formas sólidas de lo que sigue en pie, con su id (el de cada
    /// piedra lleva los cortes del pico, `SceneryObstacles.rockCuts`).
    /// </summary>
    public void _putSolids(PatchKey k, SceneryPatch data)
    {
        var p = Presence;
        _sigSolid[k] = _goneSolids(data);
        if (p is null)
        {
            Obstacles.Put(k, data.Obstacles, data.ObstacleIds);
            return;
        }
        DartList<double> @out = new DartList<double>();
        DartList<long> ids = new DartList<long>();
        const long st = 9;
        for (long i = 0; i < data.ObstacleIds.Length; i++)
        {
            if (p.ScaleOf(data.ObstacleIds[i]) <= 0L)
            {
                continue;
            }
            @out.AddAll(D.Wide(data.Obstacles.Sublist(i * st, (i + 1) * st)));
            ids.Add(data.ObstacleIds[i]);
        }
        Obstacles.Put(k, DartTyped.Float32ListFromList(@out), DartTyped.Int64ListFromList(ids));
    }

    /// <summary>
    /// Lo picado cambia cerca del viajero: solo se rehacen las matas y
    /// piedras de los parches cercanos (cada golpe del pico).
    /// </summary>
    public void _applyCut(Vector3 camera)
    {
        foreach (var k in _born.Keys)
        {
            if (_distance(k, camera) > _cutReach)
            {
                continue;
            }
            _scan[k] = true;
        }
    }

    public void _applyPresence(Vector3 camera)
    {
        foreach (var k in _born.Keys)
        {
            if (_distance(k, camera) > _presenceReach)
            {
                continue;
            }
            _scan[k] = _scan.Get(k) ?? false;
        }
    }

    /// <summary>La escala de cada objeto del parche, como la piden las capas.</summary>
    public float[] _scales(SceneryPatch d)
    {
        var p = _shown;
        float[] @out = new float[d.PlantIds.Length + d.RockIds.Length + d.UnderstoryIds.Length];
        if (p is null)
        {
            @out.FillRange(0L, @out.Length, 1.0);
            return @out;
        }
        long i = 0;
        foreach (var ids in DartList<long[]>.Of(new long[][] { d.PlantIds, d.RockIds, d.UnderstoryIds }))
        {
            foreach (long id in ids)
            {
                @out[i++] = (float)(p.ScaleOf(id));
            }
        }
        return @out;
    }

    /// <summary>Qué piedras y matas del parche esconde lo picado (1: escondida).</summary>
    public byte[] _cutFlags(SceneryPatch d)
    {
        byte[] @out = new byte[d.RockCount + d.UnderstoryCount];
        if (GroundCut is null)
        {
            return @out;
        }
        for (long i = 0; i < d.RockCount; i++)
        {
            if (_cutRock(d.Rocks, i * SceneryRecordsLib.RecordStride))
            {
                @out[i] = (byte)(1L);
            }
        }
        for (long i = 0; i < d.UnderstoryCount; i++)
        {
            if (_cutBush(d.Understory, i * SceneryRecordsLib.RecordStride))
            {
                @out[d.RockCount + i] = (byte)(1L);
            }
        }
        return @out;
    }

    public static bool _sameBytes(byte[] a, byte[] b)
    {
        if ((a is null) || (a.Length != b.Length))
        {
            return false;
        }
        for (long i = 0; i < a.Length; i++)
        {
            if ((long)a[i] != (long)b[i])
            {
                return false;
            }
        }
        return true;
    }

    public static bool _same(float[] a, float[] b)
    {
        if ((a is null) || (a.Length != b.Length))
        {
            return false;
        }
        for (long i = 0; i < a.Length; i++)
        {
            if ((double)a[i] != (double)b[i])
            {
                return false;
            }
        }
        return true;
    }

    /// <summary>
    /// Revisa parches de [_scan] hasta [budget] objetos, el más cercano
    /// primero: lo que cambió de escala se rehace ([_redo]); lo que solo
    /// cambió por lo picado, solo en sus capas de piedras y matas.
    /// </summary>
    public void _drainScan(long budget, Vector3 camera)
    {
        if (_scan.IsEmpty)
        {
            return;
        }
        var order = _scan.Keys.ToList();
        order.Sort((PatchKey a, PatchKey b) => D.Compare(_distance(a, camera), _distance(b, camera)));
        long spent = 0;
        foreach (var k in order)
        {
            if (spent >= budget)
            {
                break;
            }
            bool withCut = _scan.RemoveOrNull(k).Value;
            (SceneryPatch Data, bool Near)? b = _built.Get(k);
            if ((b is null) || (!_born.ContainsKey(k)))
            {
                continue;
            }
            var data = b.Value.Data;
            float[] s = _scales(data);
            spent += s.Length;
            if (!_same(_sigShown[k], s))
            {
                _sigShown[k] = s;
                _redo[k] = true;
            }
            else if (_solid.Contains(k) && !System.Linq.Enumerable.SequenceEqual(_goneSolids(data), _sigSolid[k] ?? []))
            {
                _putSolids(k, data);
            }
            if (!withCut)
            {
                continue;
            }
            byte[] c = _cutFlags(data);
            spent += data.RockCount + 5 * data.UnderstoryCount;
            if (_sameBytes(_sigCut[k], c))
            {
                continue;
            }
            _sigCut[k] = c;
            if (_redo.Get(k) == true)
            {
                continue;
            }
            _rocks.Refresh(k, _shown);
            _bushes.Refresh(k, _shown);
            _rosettes.Refresh(k, _shown);
            _berries.Refresh(k, _shown);
        }
    }

    /// <summary>
    /// Rehace parches de [_redo] hasta gastar [budget] instancias, el más
    /// cercano primero.
    /// </summary>
    public void _drainRedo(long budget, Vector3 camera)
    {
        if (_redo.IsEmpty)
        {
            return;
        }
        var order = _redo.Keys.ToList();
        order.Sort((PatchKey a, PatchKey b) => D.Compare(_distance(a, camera), _distance(b, camera)));
        long spent = 0;
        foreach (var k in order)
        {
            if (spent >= budget)
            {
                break;
            }
            bool presence = _redo.RemoveOrNull(k).Value;
            (SceneryPatch Data, bool Near)? b = _built.Get(k);
            // Ya no se muestra o todavía no se puso: nada que rehacer.
            if ((b is null) || (!_born.ContainsKey(k)))
            {
                continue;
            }
            var shown = _shown;
            var tier = _tiers[k] ?? PatchTier.Far;
            foreach (var l in _layers)
            {
                l.SetTier(k, tier, shown);
                if (presence)
                {
                    l.Refresh(k, shown);
                }
            }
            var data = b.Value.Data;
            if (presence)
            {
                _impostors.Refresh(k, shown);
                if (_solid.Contains(k))
                {
                    _putSolids(k, data);
                }
            }
            spent += data.RockCount + data.PlantCount * (presence ? 3L : 2L) + data.UnderstoryCount * 2;
        }
    }

    /// <summary>Olvida lo repartido que no se muestra, si hay demasiado.</summary>
    public void _trim()
    {
        long extra = _built.Length - _maxCache;
        if (extra <= 0)
        {
            return;
        }
        var spare = _built.Keys.Where((PatchKey k) => !_born.ContainsKey(k)).Take(extra);
        foreach (var k in spare.ToList())
        {
            _built.RemoveOrNull(k);
        }
    }
}

/// <summary>Lo que queda en pie, sin lo que dibuja la tala (§5.11).</summary>
public partial class CutPresence : SceneryPresence
{
    public readonly SceneryPresence _base;
    public readonly TreeCutView _cuts;
    public readonly RockBreakView _breaks;

    public CutPresence(SceneryPresence _base, TreeCutView _cuts, RockBreakView _breaks)
    {
        this._base = _base;
        this._cuts = _cuts;
        this._breaks = _breaks;
    }

    public long Revision
    {
        get => ((_base is { } t18_ ? ((long?)t18_.Revision) : default(long?)) ?? 0) * 7919 + _cuts.Revision + _breaks.Revision * 7;
    }

    public double ScaleOf(long id)
    {
        return (_cuts.Hides(id) || _breaks.Hides(id)) ? 0.0 : ((_base is { } t19_ ? t19_.ScaleOf(id) : default(double?)) ?? 1.0);
    }
}
public static partial class SceneryRendererLib
{

    public static MeshData _meshData(MeshArraysOfMeshArrays m)
    {
        return MeshData.Build(positions: m.Positions, normals: m.Normals, colors: m.Colors, texCoords: m.Uvs, indices: D.Wide(m.Indices));
    }

    /// <summary>Las mallas de todas las variantes y el atlas de los impostores.</summary>
    public static (ImpostorAtlas Atlas, DartList<(MeshData Lod0, MeshData Lod1)?> Berries, (byte[] Rgba, long Size) Clumps, DartList<(Vector3 CrownCenter, Vector3 CrownRadii, double Height, double TrunkRadius)> Measures, DartList<(MeshData Lod0, MeshData Lod1)> Plants, DartList<(MeshData Lod0, MeshData Lod1)> Rocks, (byte[] Rgba, long Size) Rosettes, DartList<MeshArraysOfMeshArrays> TreeMeshes) _buildAssets(long seed)
    {
        var plants = PlantGeneratorLib.BuildPlantVariants(seed);
        return D.Let<(DartList<MeshArraysOfMeshArrays>, DartList<(MeshData Lod0, MeshData Lod1)>, DartList<(MeshData Lod0, MeshData Lod1)>, DartList<(MeshData Lod0, MeshData Lod1)?>, ImpostorAtlas, (byte[] Rgba, long Size), (byte[] Rgba, long Size), DartList<(Vector3 CrownCenter, Vector3 CrownRadii, double Height, double TrunkRadius)>), (ImpostorAtlas Atlas, DartList<(MeshData Lod0, MeshData Lod1)?> Berries, (byte[] Rgba, long Size) Clumps, DartList<(Vector3 CrownCenter, Vector3 CrownRadii, double Height, double TrunkRadius)> Measures, DartList<(MeshData Lod0, MeshData Lod1)> Plants, DartList<(MeshData Lod0, MeshData Lod1)> Rocks, (byte[] Rgba, long Size) Rosettes, DartList<MeshArraysOfMeshArrays> TreeMeshes)>((D.Build(new DartList<MeshArraysOfMeshArrays>(), l20_ =>
        {
            foreach (var p in plants)
            {
                l20_.Add(p.Kind.IsTree ? (MeshArraysOfMeshArrays)(p.Lod0) : (MeshArraysOfMeshArrays)(null));
            }
        }), D.Build(new DartList<(MeshData Lod0, MeshData Lod1)>(), l21_ =>
        {
            foreach (var v in RockVariantsLib.BuildRockVariants(seed))
            {
                l21_.Add((Lod0: SceneryRendererLib._meshData(v.Lod0), Lod1: SceneryRendererLib._meshData(v.Lod1)));
            }
        }), D.Build(new DartList<(MeshData Lod0, MeshData Lod1)>(), l22_ =>
        {
            foreach (var p in plants)
            {
                l22_.Add((Lod0: SceneryRendererLib._meshData(p.Lod0), Lod1: SceneryRendererLib._meshData(p.Lod1)));
            }
        }), D.Build(new DartList<(MeshData Lod0, MeshData Lod1)?>(), l23_ =>
        {
            foreach (var p in plants.Skip(PlantGeneratorLib.TreePrototypeCount))
            {
                l23_.Add((((MeshData Lod0, MeshData Lod1)?)(p.BerryMesh switch
                {
                    null => null,
                    var m => (Lod0: SceneryRendererLib._meshData(m), Lod1: SceneryRendererLib._meshData(m)),
                })));
            }
        }), ImpostorCacheLib.BakeImpostorsCached(D.Build(new DartList<PlantVariant>(), l25_ =>
        {
            foreach (var p in plants)
            {
                if (p.Kind.IsTree)
                {
                    l25_.Add(p);
                }
            }
        })), (Rgba: PlantGeneratorLib.SceneryAtlas.Rgba, Size: PlantGeneratorLib.SceneryAtlas.Size), (Rgba: BushGeometryLib.RosetteClumpAtlas.Rgba, Size: BushGeometryLib.RosetteClumpAtlas.Size), D.Build(new DartList<(Vector3 CrownCenter, Vector3 CrownRadii, double Height, double TrunkRadius)>(), l26_ =>
        {
            foreach (var p in plants)
            {
                l26_.Add((CrownCenter: p.CrownCenter, CrownRadii: p.CrownRadii, Height: p.Height, TrunkRadius: p.TrunkRadius));
            }
        })), static r_ => (Atlas: r_.Item5, Berries: r_.Item4, Clumps: r_.Item6, Measures: r_.Item8, Plants: r_.Item3, Rocks: r_.Item2, Rosettes: r_.Item7, TreeMeshes: r_.Item1));
    }
}
