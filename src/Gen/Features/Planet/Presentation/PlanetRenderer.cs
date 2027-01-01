// Traducido de features/planet/presentation/planet_renderer.dart.
#nullable disable
namespace Worldloom.Features.Planet.Presentation;


/// <summary>
/// El terreno del planeta como un árbol de parches con nivel de detalle:
/// finos alrededor de la cámara, toscos lejos.
///
/// Cuando la cámara se mueve, pide a un isolate los parches que faltan y
/// cambia cada zona cuando sus parches están todos ([readyCover]): nunca
/// aparecen huecos.
///
/// Se dibuja con `assets/materials/terrain.fmat` (facetado), que necesita
/// saber dónde está la cámara: [update] se lo pasa cada cuadro.
/// </summary>
public partial class TerrainRenderer
{
    /// <summary>
    /// Apagado, cada parche lejano se dibuja suelto (para medir: el turno
    /// `terreno-junto` de `ALAS_RAMAS`, o `ALAS_TERRENO_JUNTO=0`).
    /// </summary>
    public static bool GroupFar = DartPlatform.Environment["ALAS_TERRENO_JUNTO"] != "0";
    /// <summary>
    /// Cada parche dibujado junta 4^[mergeLevels] del árbol original
    /// (`rendimiento.md` §7 y §4.5): cada nivel menos con el doble de
    /// resolución da la misma malla con un cuarto de draw calls. Cada
    /// parche se dibuja hasta 5 veces por cuadro (sombras, profundidad,
    /// escena, reflejo) y en Windows (GLES) cada dibujo cuesta CPU del hilo
    /// principal. Con 3 (antes 2) se ven ~12 parches en vez de ~75.
    /// </summary>
    public const long MergeLevels = 2;
    /// <summary>
    /// Para medir (la foto de las cuevas, `cuevas_v2.md` §12): parches
    /// rehechos por cambiar los hundidos ([setSinks]) y lo que costó
    /// ponerlos (ms, fuera del tick). Los vacía quien los lee.
    /// </summary>
    public static long RebuiltPatches = 0;
    public static double RebuildApplyMs = 0.0;
    public static long SinkChanges = 0;
    /// <summary>
    /// Parches guardados que no se ven (para volver sin reconstruir). Antes
    /// era un tope de 500 en total, pero solo lo visible ya son ~800: cada
    /// revisión tiraba los ~400 de reserva de golpe (tirón de ~50 ms) y al
    /// dar la vuelta había que rehacerlos todos. Con 3 niveles fundidos un
    /// parche pesa ~8 MB en la GPU: la reserva de 175 llegaba a 1,4 GB y,
    /// con las copias de GLES, la memoria privada a 10 GB en 30 min de vuelo
    /// (`rendimiento.md` §7.2). 32 son ~256 MB; lo tirado se rehace en el
    /// isolate si se vuelve.
    /// </summary>
    public const long _maxSpare = 96;
    /// <summary>
    /// Cuántos se sueltan como mucho por revisión (5 por segundo): de a
    /// poco, sin tirones.
    /// </summary>
    public static readonly long _evictStep = D.Shr(40L, (2 * (MergeLevels - 2)));
    public static readonly long _batch = (MergeLevels >= 2) ? 6L : D.Shr(24L, (2 * MergeLevels));
    /// <summary>
    /// El stream del vértice compacto ([TerrainVertexPack]): posición, y
    /// lo empacado en las entradas `normal` y `texture_coords` del shader.
    /// </summary>
    public static readonly VertexBufferDescriptor _packedLayout = new VertexBufferDescriptor(strideInBytes: TerrainVertexPack.BytesPerVertex, attributes: DartList<VertexAttributeDescriptor>.Unmodifiable(new VertexAttributeDescriptor[]
    {
        new VertexAttributeDescriptor(name: "position", format: VertexFormat.Float32x3),
        new VertexAttributeDescriptor(name: "normal", format: VertexFormat.Float32x3, offsetInBytes: 12L),
        new VertexAttributeDescriptor(name: "texture_coords", format: VertexFormat.Float32x2, offsetInBytes: 24L),
    }));
    /// <summary>
    /// Los índices de la rejilla sin hundidos, uno por resolución, para
    /// todos los parches (`rendimiento.md` §7.4: en uno entero son 1,6 MB).
    /// </summary>
    public static readonly DartMap<long, (IndexType Type, BufferView View)> _gridIndices = new DartMap<long, (IndexType Type, BufferView View)>();
    /// <summary>Lo que dura el fundido cruzado (s).</summary>
    public const double FadeTime = 0.5;
    /// <summary>Para medir: fundidos empezados (los vacía quien los lee).</summary>
    public static long Fades = 0;
    // ── El terreno lejano en un dibujo (`rendimiento.md` §9.10) ─────────
    public FarTerrainGroup _group;
    /// <summary>Lo que hace falta para juntar cada parche lejano de la caché.</summary>
    public readonly DartMap<PatchKey, (Aabb3 Box, Node Node, float[] Packed)> _far = new DartMap<PatchKey, (Aabb3 Box, Node Node, float[] Packed)>();
    /// <summary>Lo lejano que se ve cambió: hay que juntarlo otra vez.</summary>
    public bool _groupStale = true;
    /// <summary>Hondo en una cueva se descarta parche por parche ([cullOutside]).</summary>
    public bool _inCave = false;
    public readonly PlanetConfig Config;
    public readonly TerrainLod _lod;
    public readonly Node Root = new Node(name: "planet-terrain");
    public readonly PreprocessedMaterial _material;
    /// <summary>
    /// Parches ya construidos (visibles o guardados por si vuelven a hacer
    /// falta pronto).
    /// </summary>
    public readonly DartMap<PatchKey, Node> _cache = new DartMap<PatchKey, Node>();
    public DartSet<PatchKey> _shown = new DartSet<PatchKey>();
    /// <summary>Trozos de voxels: bajo ellos el terreno se hunde.</summary>
    public DartSet<long> _sinks = new DartSet<long>();
    /// <summary>Parches que hay que rehacer con los trozos nuevos.</summary>
    public readonly DartSet<PatchKey> _dirty = new DartSet<PatchKey>();
    /// <summary>Los parches que un isolate está armando.</summary>
    public IEnumerable<PatchKey> _jobKeys = new DartList<PatchKey>();
    public bool _building = false;
    /// <summary>Más de 1 para ver más detalle a lo lejos (la vista de órbita).</summary>
    public double Detail = 1.0;
    public double _sinceCheck = 0.0;
    public double _wet = -1.0;
    public double _rain = -1.0;
    /// <summary>
    /// Tras un salto lejos, el suelo que se pisa es un parche tosco: su malla
    /// puede quedar bajo el agua y parece que no hubiera suelo.
    /// </summary>
    public bool _coarse = false;
    /// <summary>`terrain.fmat` con `fade_cover` = k/8 (entra) y 1 + k/8 (sale).</summary>
    public readonly DartList<PreprocessedMaterial> _inMats = new DartList<PreprocessedMaterial>();
    /// <summary>`terrain.fmat` con `fade_cover` = k/8 (entra) y 1 + k/8 (sale).</summary>
    public readonly DartList<PreprocessedMaterial> _outMats = new DartList<PreprocessedMaterial>();
    public readonly DartList<Node> _fadeIn = new DartList<Node>();
    public readonly DartList<Node> _fadeOut = new DartList<Node>();
    public double _fadeT = 1.0;
    public long _fadeStepShown = -1;

    public struct CtorPrivate { }
    public TerrainRenderer(CtorPrivate _, PlanetConfig config, PreprocessedMaterial _material)
    {
        this.Config = config;
        this._material = _material;
        _material.PlainShade = true;
        this._lod = new TerrainLod(radius: config.Radius, maxLevel: config.MaxLevel - MergeLevels, splitFactor: 2.2 / (D.Shl(1L, MergeLevels)), maxElevation: config.MaxElevation, merge: MergeLevels) { Massifs = config.Massifs };
        long full = D.Shl(Config.PatchResolution, MergeLevels);
        _group = new FarTerrainGroup(Root, _material, _packedLayout, _lod.Resolution(0L, full));
    }

    /// <summary>Pone en la caché el parche [k] recién armado.</summary>
    public void _admit(PatchKey k, (float[] Box, uint[] Indices, MeshData Mesh, float[] Packed, long Res, (float[] At, uint[] Tri) Shade) built)
    {
        if (_group.Contains(k))
        {
            _group.Clear();
        }
        if (_far.RemoveOrNull(k) is not null)
        {
            _groupStale = true;
        }
        var node = _cache[k] = _patchNode(built);
        float[] packed = built.Packed;
        // Los tres niveles finos cambian seguido al caminar y son los que
        // proyectan sombra: van sueltos.
        if ((packed is null) || (built.Indices is not null) || (built.Res != _group.Res) || _lod.MaxLevel - k.Level < 3)
        {
            return;
        }
        float[] b = built.Box;
        _far[k] = (Box: new Aabb3(default(Aabb3.CtorMinMax), Vector3.Create((double)b[0], (double)b[1], (double)b[2]), Vector3.Create((double)b[3], (double)b[4], (double)b[5])), Node: node, Packed: packed);
        _groupStale = true;
    }

    public void _updateGroup()
    {
        if (_groupStale && _fadeIn.IsEmpty && _fadeOut.IsEmpty)
        {
            _groupStale = false;
            var o1_ = _group;
            o1_.Clear();
            o1_.Gather(D.Build(new DartMap<PatchKey, (Aabb3 Box, Node Node, float[] Packed)>(), l2_ =>
            {
                foreach (var k in _shown)
                {
                    if (_far.Get(k) is { } t3_) l2_[k] = t3_;
                }
            }));
        }
        var o4_ = _group;
        o4_.Step();
        o4_.Show(GroupFar && (!_inCave));
    }

    public static async Task<TerrainRenderer> Create(PlanetConfig config)
    {
        var material = await MaterialRegistryLib.LoadFmatMaterial("assets/materials/terrain.fmat");
        // Facetado pero suave (acuarela): se ven los triángulos sin aristas
        // duras.
        material.Parameters.SetFloat("facet", 0.75);
        var r = new TerrainRenderer(default(TerrainRenderer.CtorPrivate), config, material);
        // Los de cobertura del fundido (§7.3): k/8 entra, 1 + k/8 sale.
        for (long k = 1; k < 8; k++)
        {
            r._inMats.Add(D.Also(await MaterialRegistryLib.LoadFmatMaterial("assets/materials/terrain.fmat"), o5_ => { o5_.Parameters.SetFloat("fade_cover", (double)k / 8); }));
            r._outMats.Add(D.Also(await MaterialRegistryLib.LoadFmatMaterial("assets/materials/terrain.fmat"), o6_ => { o6_.Parameters.SetFloat("fade_cover", 1L + ((double)k / 8)); }));
        }
        MemLog.Size("parches", () => r._cache.Length);
        MemLog.Size("parchesSucios", () => r._dirty.Length);
        return r;
    }

    /// <summary>Los parches que se ven ahora (la hierba se pone en los más finos).</summary>
    public DartSet<PatchKey> ShownKeys
    {
        get => _shown;
    }

    public DartSet<long> Sinks
    {
        get => _sinks;
    }

    /// <summary>
    /// Pone los trozos de voxels (los que dibuja `DigController`). Los
    /// parches que tocan un trozo nuevo o quitado se rehacen de a poco, en
    /// un isolate; hasta entonces se ve el de antes (nunca un hueco: los
    /// cubitos tapan el terreno sin hundir).
    /// </summary>
    public void SetSinks(DartSet<long> chunks)
    {
        var changed = chunks.Difference(_sinks).Union(_sinks.Difference(chunks));
        _sinks = DartSet<long>.Of(chunks);
        if (changed.IsEmpty)
        {
            return;
        }
        SinkChanges++;
        // Los que no se ven no se rehacen: se sueltan y se arman de nuevo si
        // vuelven a verse (rehacer los ocultos subía mallas a la GPU que nadie
        // dibujaba; un DeviceBuffer no se suelta hasta que el GC finaliza su
        // objeto, 2026-12-17).
        DartList<PatchKey> drop = new DartList<PatchKey>();
        foreach (var k in _cache.Keys)
        {
            if (!_touches(k, changed))
            {
                continue;
            }
            if (_shown.Contains(k))
            {
                _dirty.Add(k);
            }
            else
            {
                drop.Add(k);
            }
        }
        foreach (var k in drop)
        {
            _discard(k);
            _dirty.Remove(k);
        }
    }

    /// <summary>
    /// Si el terreno que se ve ya va con los trozos de ahora en [chunk]: ni
    /// un parche que lo toca espera a rehacerse. Hasta entonces, el suelo de
    /// un trozo soltado sigue abierto y su malla no puede irse
    /// (`cuevas_v2.md` §13.12).
    /// </summary>
    public bool SinkApplied(long chunk)
    {
        return SinkDone(chunk, dirty: _dirty.Where(((a0) => _shown.Contains(a0))), job: _building ? (IEnumerable<PatchKey>)(_jobKeys) : (IEnumerable<PatchKey>)(new DartList<PatchKey>()));
    }

    /// <summary>
    /// La cuenta de [sinkApplied]: [dirty] esperan a rehacerse y [job] se
    /// están armando.
    /// </summary>
    public static bool SinkDone(long chunk, IEnumerable<PatchKey> dirty, IEnumerable<PatchKey> job)
    {
        var one = DartSet<long>.Of(new long[] { chunk });
        bool touches(PatchKey k)
        {
            return PatchTouches(k, one);
        }
        if (dirty.Any(touches))
        {
            return false;
        }
        // También el que se arma con los trozos de ahora: hasta que entra se ve
        // el de antes.
        return !job.Any(touches);
    }

    /// <summary>
    /// Lo que se armó en un isolate con los trozos [used] y entra ahora: si
    /// los trozos cambiaron mientras tanto, [setSinks] no lo vio (no estaba
    /// en la caché) y quedaría con el suelo sin hundir hasta el próximo
    /// cambio, tapando un trozo de barranco o de boca (`rendimiento.md`
    /// §4.8).
    /// </summary>
    public void _checkSinks(IEnumerable<PatchKey> keys, DartSet<long> used)
    {
        if (D.Identical(used, _sinks))
        {
            return;
        }
        var changed = used.Difference(_sinks).Union(_sinks.Difference(used));
        if (changed.IsEmpty)
        {
            return;
        }
        foreach (var k in keys)
        {
            if (_touches(k, changed))
            {
                _dirty.Add(k);
            }
        }
    }

    public static bool _touches(PatchKey k, DartSet<long> chunks)
    {
        return PatchTouches(k, chunks);
    }

    /// <summary>
    /// Si el parche [k] toca alguno de estos trozos. Si cubre menos trozos de
    /// los que hay en [chunks], busca los suyos en el conjunto: recorrerlos
    /// todos por cada parche guardado eran cientos de miles de vueltas al
    /// cambiar los hundidos volando (`rendimiento.md` §4.9).
    /// </summary>
    public static bool PatchTouches(PatchKey k, DartSet<long> chunks)
    {
        if (chunks.IsEmpty)
        {
            return false;
        }
        const double w = 0.000244140625;
        const long last = 8191;
        // Un trozo de más a cada lado, por el redondeo: el rectángulo decide.
        long cell(double x)
        {
            return D.Clamp(D.Floor(((x + 1L) / w)), 0L, last);
        }
        long i0 = cell(k.U0 - w);
        long i1 = cell(k.U0 + k.Size + w);
        long j0 = cell(k.V0 - w);
        long j1 = cell(k.V0 + k.Size + w);
        if ((i1 - i0 + 1) * (j1 - j0 + 1) < chunks.Length)
        {
            for (long i = i0; i <= i1; i++)
            {
                double u = (-1L) + i * w;
                if (u + w <= k.U0 || u >= k.U0 + k.Size)
                {
                    continue;
                }
                for (long j = j0; j <= j1; j++)
                {
                    double v = (-1L) + j * w;
                    if (v + w <= k.V0 || v >= k.V0 + k.Size)
                    {
                        continue;
                    }
                    if (chunks.Contains(VoxelGrid.ChunkKey(k.Face, i, j)))
                    {
                        return true;
                    }
                }
            }
            return false;
        }
        foreach (long c in chunks)
        {
            if (VoxelGrid.FaceOfChunk(c) != k.Face)
            {
                continue;
            }
            double u = (-1L) + VoxelGrid.CiOf(c) * w;
            double v = (-1L) + VoxelGrid.CjOf(c) * w;
            if (u + w > k.U0 && u < k.U0 + k.Size && v + w > k.V0 && v < k.V0 + k.Size)
            {
                return true;
            }
        }
        return false;
    }

    /// <summary>Rehace hasta 2 parches sucios (los que se ven primero).</summary>
    public async Task _rebuildDirty()
    {
        // Solo los que se ven; los ocultos se sueltan (ver [setSinks]).
        foreach (var k in _dirty.Where((PatchKey k2) => !_shown.Contains(k2)).ToList())
        {
            _dirty.Remove(k);
            _discard(k);
        }
        var keys = _dirty.Take(2L).ToList();
        _dirty.RemoveAll(keys);
        if (keys.IsEmpty)
        {
            return;
        }
        _building = true;
        var used = _sinks;
        _jobKeys = keys;
        try
        {
            var built = await WorkerPool.Shared.Run<(PlanetConfig Config, DartList<PatchKey> Keys, DartSet<long> Sinks), DartList<(float[] Box, uint[] Indices, MeshData Mesh, float[] Packed, long Res, (float[] At, uint[] Tri) Shade)>>((a0) => PlanetRendererLib._buildPatches(a0), (Config: Config, Keys: keys, Sinks: used));
            var sw = new DartStopwatch();
            sw.Start();
            for (long i = 0; i < keys.Length; i++)
            {
                var old = _cache[keys[i]];
                // Desalojado o ya oculto mientras se armaba: no vuelve a la caché.
                if ((old is null) || (!_shown.Contains(keys[i])))
                {
                    continue;
                }
                _admit(keys[i], built[i]);
                Root.Remove(old);
                PooledGeometry.ReleaseOf(old);
                Root.Add(_cache[keys[i]]);
            }
            _checkSinks(keys, used);
            RebuiltPatches += keys.Length;
            RebuildApplyMs += (double)sw.ElapsedMicroseconds / 1000;
        }
        finally
        {
            _building = false;
        }
    }

    // TEMPORAL: registro del vuelo de prueba.
    public string DebugStats
    {
        get => $"terr={_cache.Length}/{_shown.Length}";
    }

    /// <summary>Prepara el terreno visto desde [camera] y espera a tenerlo completo.</summary>
    public async Task Load(Vector3 camera)
    {
        // En la pantalla de carga no hay cuadros que cuidar: todo lo que se ve
        // se arma de una vez, repartido entre varios núcleos (antes, de a 2
        // parches en uno solo: ~5 s; `rendimiento.md` §7.0).
        var missing = _lod.Leaves(camera, detail: Detail).Where((PatchKey k) => !_cache.ContainsKey(k)).ToList();
        long workers = System.Math.Max(1L, System.Math.Min(4L, DartPlatform.NumberOfProcessors - 1));
        var chunks = D.Build(new DartList<DartList<PatchKey>>(), l7_ =>
        {
            for (long w = 0; w < workers; w++)
            {
                l7_.Add(D.Build(new DartList<PatchKey>(), l8_ =>
                {
                    for (long i = w; i < missing.Length; i += workers)
                    {
                        l8_.Add(missing[i]);
                    }
                }));
            }
        }).Where((DartList<PatchKey> c) => c.IsNotEmpty).ToList();
        var used = _sinks;
        var built = await DartFuture.Wait(D.Build(new DartList<Task<DartList<(float[] Box, uint[] Indices, MeshData Mesh, float[] Packed, long Res, (float[] At, uint[] Tri) Shade)>>>(), l9_ =>
        {
            foreach (var keys in chunks)
            {
                l9_.Add(IsolatesLib.Compute<(PlanetConfig Config, DartList<PatchKey> Keys, DartSet<long> Sinks), DartList<(float[] Box, uint[] Indices, MeshData Mesh, float[] Packed, long Res, (float[] At, uint[] Tri) Shade)>>((a0) => PlanetRendererLib._buildPatches(a0), (Config: Config, Keys: keys, Sinks: used)));
            }
        }));
        for (long c = 0; c < chunks.Length; c++)
        {
            for (long i = 0; i < chunks[c].Length; i++)
            {
                _admit(chunks[c][i], built[c][i]);
            }
            _checkSinks(chunks[c], used);
        }
        while (!(await _refresh(camera)))
        {
        }
    }

    /// <summary>
    /// El parche, en un buffer del pool (`rendimiento.md` §7.2): rehacer
    /// el terreno al llegar cuevas reusa buffers en vez de pedir nuevos.
    /// </summary>
    public Node _patchNode((float[] Box, uint[] Indices, MeshData Mesh, float[] Packed, long Res, (float[] At, uint[] Tri) Shade) built)
    {
        float[] packed = built.Packed;
        if (packed is not null)
        {
            float[] b = built.Box;
            var box = new Aabb3(default(Aabb3.CtorMinMax), Vector3.Create((double)b[0], (double)b[1], (double)b[2]), Vector3.Create((double)b[3], (double)b[4], (double)b[5]));
            (IndexType Type, BufferView View)? shared = (built.Indices is null) ? ((IndexType Type, BufferView View)?)(_sharedIndices(built.Res)) : ((IndexType Type, BufferView View)?)(null);
            var patch = PooledGeometry.BuildPacked(vertices: packed, stride: TerrainVertexPack.BytesPerVertex, layout: _packedLayout, indices: built.Indices, sharedIndices: (shared is { } t10_ ? t10_.View : default(BufferView)), sharedType: (shared is { } t11_ ? t11_.Type : default(IndexType)) ?? IndexType.Int32, bounds: box, site: "parche");
            if (built.Shade.At != null)
            {
                patch.Shade = PooledGeometry.Build(positions: built.Shade.At, indices: D.Wide(built.Shade.Tri), site: "parche");
            }
            return _patchNodeOf(patch);
        }
        var data = built.Mesh;
        var idx = data.Indices;
        Geometry geo = default;
        if (PooledGeometry.Enabled && (idx is not null))
        {
            geo = PooledGeometry.Build(positions: data.Positions, normals: data.Normals, colors: data.Colors, uvs: data.TexCoords, indices: idx, site: "parche");
        }
        else
        {
            MemLog.Upload("parche", data.VertexCount, (idx is { } t12_ ? ((long?)t12_.Length) : default(long?)) ?? 0);
            geo = MeshGeometry.FromMeshData(data);
        }
        return _patchNodeOf(geo);
    }

    public static (IndexType Type, BufferView View) _sharedIndices(long res)
    {
        return _gridIndices.PutIfAbsent(res, () => PooledGeometry.SharedIndexBuffer(TerrainPatchBuilderLib.TerrainPatchIndices(res), (res + 1) * (res + 1) + 4 * res));
    }

    /// <summary>Saca de la caché el parche [k] para siempre (su buffer, al pool).</summary>
    public void _discard(PatchKey k)
    {
        var n = _cache.Remove(k);
        if (n is null)
        {
            return;
        }
        if (_group.Contains(k))
        {
            _group.Clear();
            _groupStale = true;
        }
        _far.RemoveOrNull(k);
        // Si se estaba yendo, el fundido termina ya: sin él quedaría un
        // hueco en lo que el que entra todavía no cubre.
        if (_fadeOut.Contains(n))
        {
            _finishFade();
        }
        if (n.Parent is not null)
        {
            Root.Remove(n);
        }
        PooledGeometry.ReleaseOf(n);
    }

    public Node _patchNodeOf(Geometry geo)
    {
        var o13_ = new Node(name: "patch", mesh: new Mesh(geo, _material));
        // El terreno no se mueve: su sombra se guarda entre cuadros y
        // solo se rehace cuando el sol da un paso o cambia la zona.
        o13_.ShadowStatic = true;
        return o13_;
    }

    /// <summary>Las sombras de las nubes caen sobre el terreno.</summary>
    public void SetClouds(CloudField @field)
    {
        CloudShadowParamsLib.SetCloudShadowParams(_material, @field);
    }

    /// <summary>
    /// El material del terreno (`terrain.fmat`): la nieve y sus huellas
    /// (`clima.md` §10.8) se copian aquí.
    /// </summary>
    public PreprocessedMaterial Material
    {
        get => _material;
    }

    /// <summary>
    /// El clima en el suelo (`clima.md` §10.6): [wetness] oscurece y hace
    /// brillar el suelo y llena los charcos; [rain] (0..1) les pone ondas.
    /// </summary>
    public void SetWeather(double wetness, double rain)
    {
        if (System.Math.Abs((wetness - _wet)) < 0.003 && System.Math.Abs((rain - _rain)) < 0.01)
        {
            return;
        }
        _wet = wetness;
        _rain = rain;
        _material.Parameters.SetVec4("weather_wet", Vector4.Create(wetness, rain, 0.0, 0.0));
    }

    /// <summary>Ajustes del cel shading (panel de ajustes).</summary>
    public void ApplyCel()
    {
        CelStyle.ApplyTo(_material);
    }

    /// <summary>
    /// Llamar cada cuadro: revisa unas 5 veces por segundo si hace falta
    /// más (o menos) detalle.
    /// </summary>
    public void Update(Vector3 camera, double dt, Vector3 sunDirection = null, Vector3 fillColor = null, Vector3 rimColor = null, Vector3 bounceColor = null, double? time = default)
    {
        TerrainLookLib.SetTerrainLook(_material, camera: camera, sunDirection: sunDirection, fillColor: fillColor, rimColor: rimColor, bounceColor: bounceColor, time: time);
        _stepFade(dt);
        _updateGroup();
        _sinceCheck += dt;
        if (_building)
        {
            return;
        }
        // Rehacer lo picado no puede dejar sin turno al suelo que falta.
        if (_dirty.IsNotEmpty && (!_coarse) && _sinceCheck < 0.6)
        {
            _rebuildDirty();
            return;
        }
        if (_sinceCheck < 0.2 && (!_coarse))
        {
            return;
        }
        _sinceCheck = 0.0;
        _refresh(camera);
    }

    /// <summary>
    /// Lo que se ve ya es el detalle que toca desde [camera], sin fundidos en
    /// curso (para grabar: tras un salto lejos tarda en llegar entero).
    /// </summary>
    public bool SettledAt(Vector3 camera)
    {
        return _fadeIn.IsEmpty && _fadeOut.IsEmpty && CollectionsLib.SetEquals<PatchKey>(_lod.Leaves(camera, detail: Detail), _shown);
    }

    /// <summary>Devuelve true si lo que se ve ya corresponde a [camera].</summary>
    public async Task<bool> _refresh(Vector3 camera)
    {
        var wanted = _lod.Leaves(camera, detail: Detail);
        var missing = wanted.Where((PatchKey k) => !_cache.ContainsKey(k)).ToList();
        if (missing.IsEmpty)
        {
            _coarse = false;
            _show(wanted);
            return true;
        }
        var @base = _coarseUnder(wanted, camera);
        _coarse = @base is not null;
        if (missing.Length > _batch && _shown.IsNotEmpty && (_coarse || (_fadeIn.IsEmpty && _fadeOut.IsEmpty)))
        {
            _show(TerrainLodLib.ReadyCover(wanted, _shown, ((a0) => _cache.ContainsKey(a0))), keep: wanted);
        }
        // Los más cercanos primero; si el suelo que se pisa es el tosco de
        // lejos, antes los que hacen falta para cambiarlo.
        var far = D.Build(new DartMap<PatchKey, double>(), l14_ =>
        {
            foreach (var k in missing)
            {
                l14_[k] = (k.CenterDirection * Config.Radius).DistanceTo(camera) + (((@base is null) || _under(k, @base)) ? (double)(0L) : (double)(1e9));
            }
        });
        missing.Sort((PatchKey a, PatchKey b) => D.Compare(far.Get(a).Value, far.Get(b).Value));
        _building = true;
        try
        {
            var used = _sinks;
            var keys = missing.Take(_coarse ? _batch * 8 : _batch).ToList();
            _jobKeys = keys;
            DartList<DartList<PatchKey>> jobs = _coarse ? D.Build(new DartList<DartList<PatchKey>>(), l15_ =>
            {
                foreach (var k in keys)
                {
                    l15_.Add(DartList<PatchKey>.Of(new PatchKey[] { k }));
                }
            }) : DartList<DartList<PatchKey>>.Of(new DartList<PatchKey>[] { keys });
            // Cada uno entra apenas está: en cuadros distintos, sin tirón.
            await DartFuture.Wait(D.Build(new DartList<Task>(), l16_ =>
            {
                foreach (var part in jobs)
                {
                    l16_.Add(WorkerPool.Shared.Run<(PlanetConfig Config, DartList<PatchKey> Keys, DartSet<long> Sinks), DartList<(float[] Box, uint[] Indices, MeshData Mesh, float[] Packed, long Res, (float[] At, uint[] Tri) Shade)>>((a0) => PlanetRendererLib._buildPatches(a0), (Config: Config, Keys: part, Sinks: used), first: _coarse).Then((DartList<(float[] Box, uint[] Indices, MeshData Mesh, float[] Packed, long Res, (float[] At, uint[] Tri) Shade)> built) =>
                    {
                        for (long i = 0; i < part.Length; i++)
                        {
                            _admit(part[i], built[i]);
                        }
                    }));
                }
            }));
            _checkSinks(keys, used);
        }
        finally
        {
            _building = false;
        }
        return false;
    }

    public static bool _under(PatchKey k, PatchKey @base)
    {
        var p = k;
        while ((p is not null) && p.Level > @base.Level)
        {
            p = p.Parent;
        }
        return D.Eq(p, @base);
    }

    /// <summary>
    /// El parche que se ve bajo [camera], si es 2 niveles o más tosco que el
    /// que toca en [wanted].
    /// </summary>
    public PatchKey _coarseUnder(DartSet<PatchKey> wanted, Vector3 camera)
    {
        var dir = camera.Normalized();
        PatchKey here = default;
        double best = -2.0;
        foreach (var k in wanted)
        {
            if (k.Level < _lod.MaxLevel - 1)
            {
                continue;
            }
            double c = k.CenterDirection.Dot(dir);
            if (c > best)
            {
                best = c;
                here = k;
            }
        }
        if (here is null)
        {
            return null;
        }
        for (PatchKey p = here.Parent; p is not null; p = p.Parent)
        {
            if (_shown.Contains(p))
            {
                return (here.Level - p.Level >= 2) ? (PatchKey)(p) : (PatchKey)(null);
            }
        }
        return null;
    }

    /// <summary>
    /// Hondo en la cueva (`cuevas_v2.md` §13.9): con la cáscara oscura de
    /// radio [radius] alrededor de [center], los parches enteros fuera de
    /// ella no se ven y no se mandan a dibujar. Con null, todos.
    /// </summary>
    public void CullOutside(Vector3 center, double radius)
    {
        _inCave = center is not null;
        _group.Show(GroupFar && (!_inCave));
        foreach (var n in Root.Children)
        {
            if (D.Identical(n, _group.Node))
            {
                continue;
            }
            bool show = true;
            Aabb3 b = (center is null) ? (Aabb3)(null) : (Aabb3)(n.CombinedWorldBounds);
            if (b is not null)
            {
                var q = Vector3.Copy(center);
                q.Clamp(b.Min, b.Max);
                show = q.DistanceToSquared(center) <= radius * radius;
            }
            if (n.Visible != show)
            {
                n.Visible = show;
            }
        }
    }

    /// <summary>[keep]: los que se van a mostrar después (no se sueltan).</summary>
    public void _show(DartSet<PatchKey> wanted, DartSet<PatchKey> keep = null)
    {
        _evict((keep is null) ? wanted : wanted.Union(keep));
        if (CollectionsLib.SetEquals<PatchKey>(wanted, _shown))
        {
            return;
        }
        _finishFade();
        // Si cambia algo de lo lejano, se funde suelto y después se vuelve a
        // juntar. Al caminar casi siempre cambia solo lo de cerca.
        if (_shown.Difference(wanted).Any(((a0) => _far.ContainsKey(a0))) || wanted.Difference(_shown).Any(((a0) => _far.ContainsKey(a0))))
        {
            _group.Clear();
            _groupStale = true;
        }
        var @out = D.Build(new DartList<Node>(), l17_ =>
        {
            foreach (var k in _shown.Difference(wanted))
            {
                l17_.Add(_cache[k]);
            }
        });
        foreach (var k in wanted.Difference(_shown))
        {
            var n = _cache[k];
            Root.Add(n);
            _fadeIn.Add(n);
        }
        // Nada aparece de golpe (§7.3): los que entran y los que salen se
        // funden en [fadeTime], repartiéndose los píxeles. En la carga (nada
        // visto aún) no hace falta.
        if (_shown.IsEmpty)
        {
            _fadeIn.Clear();
            foreach (var n in @out)
            {
                Root.Remove(n);
            }
        }
        else
        {
            _fadeOut.AddAll(@out);
            _fadeT = 0.0;
            _fadeStepShown = -1L;
            _stepFade(0.0);
        }
        _shown = wanted;
    }

    public void _stepFade(double dt)
    {
        if (_fadeIn.IsEmpty && _fadeOut.IsEmpty)
        {
            return;
        }
        if ((_fadeT == 0) && (dt == 0))
        {
            Fades++;
        }
        _fadeT += dt / FadeTime;
        if (_fadeT >= 1L || _inMats.IsEmpty)
        {
            _finishFade();
            return;
        }
        foreach (var m in D.Build(new DartList<PreprocessedMaterial>(), l18_ =>
        {
            l18_.AddAll(_inMats);
            l18_.AddAll(_outMats);
        }))
        {
            double cover = m.Parameters.GetFloat("fade_cover");
            var o19_ = m.Parameters;
            o19_.CopyStateFrom(_material.Parameters);
            o19_.SetFloat("fade_cover", cover);
        }
        // 8 escalones en el fundido: la malla cambia solo al pasar de uno.
        long step = D.Clamp(D.Floor((_fadeT * 8L)), 0L, 6L);
        if (step == _fadeStepShown)
        {
            return;
        }
        _fadeStepShown = step;
        foreach (var n in _fadeIn)
        {
            _setMaterial(n, _inMats[step]);
        }
        foreach (var n in _fadeOut)
        {
            _setMaterial(n, _outMats[step]);
        }
    }

    /// <summary>
    /// Termina el fundido en curso: los que entraron, enteros; los que
    /// salían, fuera de la escena (y con su material de siempre, por si
    /// vuelven de la reserva).
    /// </summary>
    public void _finishFade()
    {
        foreach (var n in _fadeIn)
        {
            if (n.Parent is not null)
            {
                _setMaterial(n, _material);
            }
        }
        foreach (var n in _fadeOut)
        {
            if (n.Parent is not null)
            {
                Root.Remove(n);
            }
            _setMaterial(n, _material);
        }
        _fadeIn.Clear();
        _fadeOut.Clear();
        _fadeT = 1.0;
    }

    public static void _setMaterial(Node n, global::Worldloom.Motor.Material m)
    {
        var mesh = n.Mesh;
        if (mesh is null)
        {
            return;
        }
        var p = ((MeshPrimitive)(object)mesh.Primitives.First);
        if (!D.Identical(p.Material, m))
        {
            p.Material = m;
        }
    }

    /// <summary>
    /// Olvida parches que no se ven si hay demasiados guardados.
    /// Nunca los que se ven ni los que se van a mostrar ([wanted]).
    /// </summary>
    public void _evict(DartSet<PatchKey> wanted)
    {
        long spareCount = _cache.Length - _shown.Union(wanted).Length;
        if (spareCount <= _maxSpare)
        {
            return;
        }
        var spare = _cache.Keys.Where((PatchKey k) => (!_shown.Contains(k)) && (!wanted.Contains(k)) && (!_fadeOut.Contains(_cache[k]))).ToList();
        spare.Sort((PatchKey a, PatchKey b) => D.Compare(a.Level, b.Level));
        // Se tiran primero los más finos (son los más numerosos y baratos).
        long drop = System.Math.Min(spareCount - _maxSpare, _evictStep);
        foreach (var k in spare.Reversed.Take(drop))
        {
            _discard(k);
        }
    }
}
public static partial class PlanetRendererLib
{
    /// <summary>
    /// El vértice compacto (§7.4); `ALAS_TERRENO_COMPACTO=0` usa el de 72 B
    /// (para comparar la memoria y la foto).
    /// </summary>
    public static readonly bool _compact = (DartPlatform.Environment["ALAS_TERRENO_COMPACTO"] != "0") && PooledGeometry.Enabled;
    /// <summary>
    /// La foto de la etapa 1 de `cuevas_v3.md` (§8): estratos y fracturas
    /// pintados en el suelo.
    /// </summary>
    public static readonly bool _shade = DartPlatform.Environment["WL_SOMBRA_FINA"] != "1";
    public static readonly bool _geologyPhoto = DartPlatform.Environment["ALAS_GEOLOGIA"] == "1";
    /// <summary>
    /// Los anillos de resolución (`rendimiento.md` §7.3): con
    /// `ALAS_TERRENO_ANILLOS=0`, todos los parches enteros (para la foto lado
    /// a lado y la medida de antes).
    /// </summary>
    public static readonly bool _rings = DartPlatform.Environment["ALAS_TERRENO_ANILLOS"] != "0";

    // Corre en un isolate: genera los parches y los empaqueta para la GPU.
    public static DartList<(float[] Box, uint[] Indices, MeshData Mesh, float[] Packed, long Res, (float[] At, uint[] Tri) Shade)> _buildPatches((PlanetConfig Config, DartList<PatchKey> Keys, DartSet<long> Sinks) job)
    {
        var sampler = new TerrainSampler(job.Config);
        var lod = new TerrainLod(radius: job.Config.Radius, maxLevel: job.Config.MaxLevel - TerrainRenderer.MergeLevels);
        long full = D.Shl(job.Config.PatchResolution, TerrainRenderer.MergeLevels);
        return D.Build(new DartList<(float[] Box, uint[] Indices, MeshData Mesh, float[] Packed, long Res, (float[] At, uint[] Tri) Shade)>(), l20_ =>
        {
            foreach (var k in job.Keys)
            {
                l20_.Add(PlanetRendererLib._built(TerrainPatchBuilderLib.BuildTerrainPatch(sampler, k, lod.Resolution(k.Level, full, rings: PlanetRendererLib._rings), sinkChunks: job.Sinks, mouths: true, geology: PlanetRendererLib._geologyPhoto, canopy: PlanetRendererLib._canopy), lod.Resolution(k.Level, full, rings: PlanetRendererLib._rings)));
            }
        });
    }

    /// <summary>
    /// La alfombra de copas lejana (`scenery_v2.md` §19), con la regla del
    /// reparto de la escenografía.
    /// </summary>
    public static (double Cover, double Pine) _canopy(Vector3 p, TerrainSample s, double height)
    {
        return SceneryPlacementLib.CanopyCover(p, s.Biome, height);
    }

    public static (float[] Box, uint[] Indices, MeshData Mesh, float[] Packed, long Res, (float[] At, uint[] Tri) Shade) _built(MeshArraysOfTerrainPatchBuilder m, long res)
    {
        var box = PooledGeometry.BoundsOf(m.Positions);
        float[] b = DartTyped.Float32ListFromList(DartList<double>.Of(new double[] { box.Min.X, box.Min.Y, box.Min.Z, box.Max.X, box.Max.Y, box.Max.Z }));
        if (!PlanetRendererLib._compact)
        {
            return (Box: b, Indices: (uint[])(null), Mesh: PlanetRendererLib._pack(m), Packed: (float[])(null), Res: res, Shade: default);
        }
        return (Box: b, Indices: m.SharedIndices ? (uint[])(null) : (uint[])(m.Indices), Mesh: (MeshData)(null), Packed: TerrainVertexPack.Pack(m.Positions, m.Normals, m.Colors, m.Uvs), Res: res,
            Shade: _shade && res >= 128 ? Worldloom.Features.Planet.Data.TerrainShade.Of(m.Positions, m.Indices, (int)res, m.SharedIndices) : default);
    }

    public static MeshData _pack(MeshArraysOfTerrainPatchBuilder m)
    {
        return MeshData.Build(positions: m.Positions, normals: m.Normals, colors: m.Colors, texCoords: m.Uvs, indices: D.Wide(m.Indices));
    }
}
