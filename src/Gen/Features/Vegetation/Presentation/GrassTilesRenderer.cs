// Traducido de features/vegetation/presentation/grass_tiles_renderer.dart.
#nullable disable
namespace Worldloom.Features.Vegetation.Presentation;


/// <summary>
/// Hierba v2 (`grass_v2.md`): una malla de tesela para todo el planeta,
/// dibujada en cuatro anillos alrededor del viajero (completa de cerca,
/// completa, media y rala), cada uno una sola malla de instancias ([GrassRingComponent]).
///
/// Al moverse solo cambia qué teselas hay en cada anillo (operaciones de
/// O(1)); nada se arma ni se sube en el hilo principal. Las teselas nuevas
/// entran por el borde lejano, donde sus briznas aún miden 0, y además
/// crecen 0,6 s desde que aparecen: no hay forma de que algo salga de golpe.
/// </summary>
public partial class GrassTilesRenderer
{
    /// <summary>Media diagonal de una tesela, de sobra.</summary>
    public const double _tileReach = 1.5;
    /// <summary>Lo que se mira por cuadro al rehacer lo escondido (µs).</summary>
    public static long HiddenBudgetUs = 1200;
    public static readonly Vector3 _center = new Vector3(default(Vector3.CtorZero));
    public static readonly Matrix4 _collapsed = new Matrix4(default(Matrix4.CtorZero));
    /// <summary>
    /// Cuánto se curva la hoja de cerca y cuánto comparte rumbo cada mata
    /// (`grass_v2.md`, «Hojas curvas y matas»). `ALAS_PASTO_FORMA=curva,mata`
    /// para comparar.
    /// </summary>
    public static readonly double ShapeBow = _env("ALAS_PASTO_FORMA", 0L, 1.0);
    /// <summary>
    /// Cuánto se curva la hoja de cerca y cuánto comparte rumbo cada mata
    /// (`grass_v2.md`, «Hojas curvas y matas»). `ALAS_PASTO_FORMA=curva,mata`
    /// para comparar.
    /// </summary>
    public static readonly double ShapeClump = _env("ALAS_PASTO_FORMA", 1L, 1.0);
    /// <summary>
    /// El ancho mínimo de una hoja en píxeles, y cuánto se funde con el prado
    /// y se acorta lo más angosto (`grass_v2.md`, «Puntas de menos de un
    /// píxel»). `ALAS_PASTO_PX=ancho,fundido,corte` para comparar.
    /// </summary>
    public static readonly double ThinWidth = _env("ALAS_PASTO_PX", 0L, 0.7);
    /// <summary>
    /// El ancho mínimo de una hoja en píxeles, y cuánto se funde con el prado
    /// y se acorta lo más angosto (`grass_v2.md`, «Puntas de menos de un
    /// píxel»). `ALAS_PASTO_PX=ancho,fundido,corte` para comparar.
    /// </summary>
    public static readonly double ThinBlend = _env("ALAS_PASTO_PX", 1L, 0.8);
    /// <summary>
    /// El ancho mínimo de una hoja en píxeles, y cuánto se funde con el prado
    /// y se acorta lo más angosto (`grass_v2.md`, «Puntas de menos de un
    /// píxel»). `ALAS_PASTO_PX=ancho,fundido,corte` para comparar.
    /// </summary>
    public static readonly double ThinShort = _env("ALAS_PASTO_PX", 2L, 0.25);
    /// <summary>
    /// Lo que se aplica por cuadro de lo que llega del hilo de la hierba
    /// (µs). Volando rápido (picada, subida) llegan miles de cambios de una
    /// vez y aplicarlos juntos, fuera del cuadro, eran pausas de 40–60 ms
    /// (`rendimiento.md` §4.5); repartidos, la hierba cercana va primero.
    /// </summary>
    public static long ApplyBudgetUs = 1500;
    public readonly PlanetConfig Config;
    public readonly PreprocessedMaterial _material;
    public readonly GrassTileManager _manager;
    public readonly DartList<GrassTilesRendererRing> _rings;
    public readonly Node Root = new Node(name: "grass-v2");
    /// <summary>En qué anillo está cada tesela que se dibuja, y sus datos.</summary>
    public readonly DartMap<long, long> _placed = new DartMap<long, long>();
    public readonly DartMap<long, float[]> _data = new DartMap<long, float[]>();
    /// <summary>
    /// Teselas que no se dibujan: las que caen en un trozo de voxels
    /// (`picar.md` §5; sobre los cubitos no crece el prado). Recibe el
    /// centro de la tesela.
    /// </summary>
    public System.Func<Vector3, bool> HiddenAt;
    /// <summary>
    /// Otros escondites que se suman a [hiddenAt] sin encadenarse (las
    /// casas de las aldeas, `aldeas_y_liga.md` §16.2). Quien agrega uno
    /// llama a [refreshHidden] cuando cambia lo que esconde.
    /// </summary>
    public readonly DartList<System.Func<Vector3, bool>> Hiders = new DartList<System.Func<Vector3, bool>>();
    /// <summary>
    /// Hoyos de picar que se recortan brizna a brizna (`picar.md` §1):
    /// centro y radio sin hierba (hasta 16) y una esfera que los contiene.
    /// </summary>
    public DartList<Vector4> Bare = new DartList<Vector4>();
    public Vector4 BareBound = new Vector4(default(Vector4.CtorZero));
    public DartList<long> _hidQueue;
    public long _hidAt = 0;
    public Vector3 _lastCheck;
    public double _lastScale = 1.0;
    double _lastStretch = 1.0;
    public double _sinceCheck = 1.0;
    /// <summary>Reloj del crecimiento (solo avanza; la hora del mundo puede saltar).</summary>
    public double _grow = 0.0;
    public bool _on = true;
    // TEMPORAL: para el registro del vuelo de prueba.
    public double _worstApply = 0.0;
    public double _snow = -1.0;
    public double _snowLine = -1.0;
    /// <summary>Lo que llegó y falta aplicar, en orden.</summary>
    public readonly DartList<GrassTilesRendererBatch> _pending = new DartList<GrassTilesRendererBatch>();

    public struct CtorPrivate { }
    public GrassTilesRenderer(CtorPrivate _, PlanetConfig config, PreprocessedMaterial _material, GrassTileManager _manager, DartList<GrassTilesRendererRing> _rings)
    {
        this.Config = config;
        this._material = _material;
        this._manager = _manager;
        this._rings = _rings;
    }

    public static async Task<GrassTilesRenderer> Create(PlanetConfig config)
    {
        var material = await MaterialRegistryLib.LoadFmatMaterial("assets/materials/grass_tiles.fmat");
        var o1_ = material.Parameters;
        o1_.SetVec3("wind", CloudField.Wind);
        o1_.SetFloat("ground_radius", config.Radius);
        o1_.SetFloat("far_end", GrassTileManagerLib.GrassTileRings.Far - 1.5);
        o1_.SetVec4("shape", Vector4.Create(ShapeBow, ShapeClump, 0.0, 0.0));
        // Prueba del pasto WW (§3.15 de vegetacion_matematica.md).
        o1_.SetFloat("pasto_ww", (DartPlatform.Environment["ALAS_PASTO_WW"] == "1") ? 1.0 : 0.0);
        double quadSize = ((config.Radius * (System.Math.PI / 2L)) / (D.Shl(1L, config.MaxLevel))) / config.PatchResolution;
        var manager = await GrassTileManager.Start(config);
        var amount = Amount;
        var rings = new DartList<GrassTilesRendererRing>();
        foreach (var mesh in _meshes(quadSize, amount)) rings.Add(new GrassTilesRendererRing(_geometry(mesh), material));
        var r = new GrassTilesRenderer(default(GrassTilesRenderer.CtorPrivate), config, material, manager, rings) { _quadSize = quadSize, _amount = amount };
        foreach (var ring in r._rings)
        {
            r.Root.Add(D.Also(new Node(name: "grass-ring"), o4_ =>
            {
                o4_.Layers = RenderLayers.Grass;
                o4_.AddComponent(ring.Component);
                o4_.ShadowCastingMode = ShadowCastingMode.Off;
            }));
        }
        return r;
    }

    // ── Densidad (`grass_v2.md`, «Densidad») ─────────────────────────────
    double _quadSize, _amount = 1;
    System.Threading.Tasks.Task<GrassTileMesh[]> _denser;
    double _denserAmount;

    /// <summary>La que eligió el jugador (1 = la de siempre).</summary>
    static double Amount => (Forced ?? global::Worldloom.Features.Graphics.Domain.GraphicsOptions.Current.GrassDensity) / 100.0 * DrawDistance.Lush;
    /// <summary>`WL_HIERBA=50,100,200`: va cambiando la densidad cada 5 s (fotos).</summary>
    static readonly string[] _forced = System.Environment.GetEnvironmentVariable("WL_HIERBA")?.Split(',');
    static readonly System.Diagnostics.Stopwatch _since = System.Diagnostics.Stopwatch.StartNew();
    static int? Forced => _forced is null ? null : int.Parse(_forced[(int)System.Math.Min(System.Math.Max(_since.Elapsed.TotalSeconds - 15, 0) / 5, _forced.Length - 1)]);

    /// <summary>Las mallas de los cuatro anillos: completa de cerca, completa, media y rala.</summary>
    static GrassTileMesh[] _meshes(double quadSize, double amount) =>
    [
        GrassTileMeshLib.BuildGrassTileMesh(quadSize: quadSize, maxRank: 1.0, rows: 7L, amount: amount),
        GrassTileMeshLib.BuildGrassTileMesh(quadSize: quadSize, maxRank: 1.0, rows: 3L, amount: amount),
        GrassTileMeshLib.BuildGrassTileMesh(quadSize: quadSize, maxRank: 0.45, rows: 1L, amount: amount),
        GrassTileMeshLib.BuildGrassTileMesh(quadSize: quadSize, maxRank: 0.2, rows: 1L, amount: amount),
    ];

    /// <summary>
    /// Si cambió la densidad elegida, arma las mallas en otro hilo y las
    /// cambia: las teselas puestas no se tocan.
    /// </summary>
    void _checkAmount()
    {
        if (_denser is null)
        {
            if (Amount == _amount) return;
            var (q, a) = (_quadSize, _denserAmount = Amount);
            _denser = System.Threading.Tasks.Task.Run(() => _meshes(q, a));
            return;
        }
        if (!_denser.IsCompleted) return;
        var made = _denser.Result;
        (_denser, _amount) = (null, _denserAmount);
        for (var i = 0; i < made.Length; i++)
        {
            var (node, ring) = (Root.Children[i], _rings[i]);
            node.RemoveComponent(ring.Component);
            ring.Component = new GrassRingComponent(ring.Store, _geometry(made[i]), _material);
            node.Layers = RenderLayers.Grass;
            node.AddComponent(ring.Component);
        }
    }

    public static MeshGeometry _geometry(GrassTileMesh m)
    {
        return MeshGeometry.FromArrays(positions: m.Positions, normals: m.Normals, texCoords: m.Uvs, texCoords1: m.Uvs1, tangents: m.Tangents, colors: m.Colors, indices: D.Wide(m.Indices), bounds: GrassRingComponent.TileBox, retainCpuData: false);
    }

    /// <summary>
    /// Dónde hay pisos (`grass_v2.md`, «Bajo los pisos»): el mapa de huecos en el
    /// plano de [frame]; sin él, no se corta nada.
    /// </summary>
    public void SetFloors(Texture2D map, global::Worldloom.Features.Building.Domain.BaseFrame frame)
    {
        var p = _material.Parameters;
        if (map is null)
        {
            p.SetVec4("floor_at", new Vector4(default(Vector4.CtorZero)));
            return;
        }
        p.SetTexture("floor_map", map.GpuTexture, sampler: map.SampledSampler);
        p.SetVec4("floor_at", Vector4.Create(frame.Center.X, frame.Center.Y, frame.Center.Z, global::Worldloom.Features.Building.Domain.FloorMask.Cell));
        p.SetVec3("floor_east", frame.East);
        p.SetVec3("floor_north", frame.North);
    }

    /// <summary>
    /// Vuelve a mirar [hiddenAt] en todas las teselas (al cambiar los
    /// trozos de voxels). Son miles y cada una mira lo picado: de una vez
    /// eran cuadros de 20–80 ms (rendimiento, 2026-12-14). Se reparte en
    /// cuadros, a lo sumo [hiddenBudgetUs] por cuadro, de la más cercana a
    /// la más lejana; si cambia otra vez a medias, vuelve a empezar.
    ///
    /// Con [near] (esferas: centro xyz y radio w) mira solo las teselas
    /// que caen en alguna y las suma a lo que falta: volando llegaban cuevas
    /// o cambiaban los hoyos del shader casi cada cuadro y volver a mirarlas
    /// todas era ~10 % del hilo (rendimiento, 2026-12-14).
    /// </summary>
    public void RefreshHidden(DartList<Vector4> near = null)
    {
        if ((near is not null) && near.IsEmpty)
        {
            return;
        }
        // Por anillo (el 0 es el más cercano): ordenar miles por distancia
        // costaba 20 ms.
        var byRing = DartList<DartList<long>>.Generate(_rings.Length, (long _1) => new DartList<long>());
        foreach (var e in _placed.Entries)
        {
            if (near is not null)
            {
                float[] d = _data[D.L(e.Key)];
                if ((d is null) || (!_inAny(d, near)))
                {
                    continue;
                }
            }
            byRing[D.L(e.Value)].Add(D.L(e.Key));
        }
        var ids = D.Build(new DartList<long>(), l5_ =>
        {
            foreach (var r in byRing)
            {
                l5_.AddAll(r);
            }
        });
        var q = _hidQueue;
        if ((near is not null) && (q is not null))
        {
            q.AddAll(ids);
        }
        else if ((near is null) || ids.IsNotEmpty)
        {
            _hidQueue = ids;
            _hidAt = 0L;
        }
    }

    public static bool _inAny(float[] d, DartList<Vector4> near)
    {
        double x = (double)d[12] + (double)d[0] + (double)d[8];
        double y = (double)d[13] + (double)d[1] + (double)d[9];
        double z = (double)d[14] + (double)d[2] + (double)d[10];
        foreach (var s in near)
        {
            double dx = x - s.X;
            double dy = y - s.Y;
            double dz = z - s.Z;
            double r = s.W + _tileReach;
            if (dx * dx + dy * dy + dz * dz < r * r)
            {
                return true;
            }
        }
        return false;
    }

    /// <summary>Si quedan teselas por volver a mirar.</summary>
    public bool RefreshingHidden
    {
        get => _hidQueue is not null;
    }

    public void _stepHidden()
    {
        var q = _hidQueue;
        if (q is null)
        {
            return;
        }
        var sw = new DartStopwatch();
        sw.Start();
        while (_hidAt < q.Length)
        {
            long id = q[_hidAt++];
            long? at = _placed.Get(id);
            float[] d = _data[id];
            if ((at is not null) && (d is not null))
            {
                _rings[at.Value].Store.SetTransform(id, D.Wide(_transformOf(d).Storage));
            }
            if (((_hidAt & 7) == 0) && sw.ElapsedMicroseconds > HiddenBudgetUs)
            {
                return;
            }
        }
        _hidQueue = null;
    }

    /// <summary>La transformación de la tesela, o una vacía si está escondida.</summary>
    public Matrix4 _transformOf(float[] d)
    {
        System.Func<Vector3, bool> hide = HiddenAt;
        if ((hide is not null) || Hiders.IsNotEmpty)
        {
            // Centro: origen + mitad de cada lado (columnas 0 y 2 = medio lado).
            _center.SetValues((double)d[12] + (double)d[0] + (double)d[8], (double)d[13] + (double)d[1] + (double)d[9], (double)d[14] + (double)d[2] + (double)d[10]);
            bool hidden = (hide is not null) && hide(_center);
            for (long i = 0; (!hidden) && i < Hiders.Length; i++)
            {
                hidden = Hiders[i](_center);
            }
            if (hidden)
            {
                var o6_ = _collapsed;
                o6_.SetFrom(GrassTileDataLib.BuriedGrassTransform(d));
                return o6_;
            }
        }
        return new Matrix4(default(Matrix4.CtorFromFloat32List), DartTyped.Float32ListSublistView(d, 0L, 16L));
    }

    public string DebugStats
    {
        get
        {
            var s = ($"v2={_rings.Map((GrassTilesRendererRing r) => r.Store.Length).Join("/")} " + $"aplicar={D.ToStringAsFixed(_worstApply, 2L)}");
            _worstApply = 0.0;
            return s;
        }
    }

    /// <summary>
    /// Arma la hierba alrededor de [player] antes de mostrar el mundo (ya
    /// crecida).
    /// </summary>
    public async Task Load(Vector3 player)
    {
        _pending.Add(new GrassTilesRendererBatch(await _manager.Check(player, on: true), born: _grow - 10L));
        _applyPending(budgetUs: null);
    }

    public void ApplyCel()
    {
        CelStyle.ApplyTo(_material);
    }

    public void Dispose()
    {
        _manager.Dispose();
    }

    /// <summary>Pide lo que se verá desde [view], para que esté al dibujar.</summary>
    public void LookAhead(Frustum view)
    {
        foreach (var r in _rings)
        {
            r.Component.LookAhead(view);
        }
    }

    public void SetClouds(CloudField @field)
    {
        CloudShadowParamsLib.SetCloudShadowParams(_material, @field);
    }

    /// <summary>El material del prado (el clima le pone el viento, `clima.md` §11.3).</summary>
    public PreprocessedMaterial Material
    {
        get => _material;
    }

    /// <summary>
    /// La nieve fresca la tapa (`clima.md` §10.8): [cover] 0..1 sobre la cota
    /// [line] (u sobre el mar).
    /// </summary>
    public void SetSnow(double cover, double line)
    {
        if (System.Math.Abs((cover - _snow)) < 0.003 && System.Math.Abs((line - _snowLine)) < 0.5)
        {
            return;
        }
        _snow = cover;
        _snowLine = line;
        _material.Parameters.SetVec4("snow", Vector4.Create(cover, line, 0.0, 0.0));
    }

    public static double _env(string name, long i, double normal)
    {
        var v = (DartPlatform.Environment[name] is { } t7_ ? DartString.Split(t7_, ",") : default(DartList<string>));
        return ((v is null) || v.Length <= i) ? normal : DartDouble.TryParse(v[i]) ?? normal;
    }

    /// <summary>
    /// [pixel]: lo que mide un píxel a 1 u de la cámara (0: con MSAA no hace
    /// falta).
    /// </summary>
    /// <summary>Cuánto se está hablando con alguien (0 a 1): despeja la toma (`ui.md` §12.6).</summary>
    public double Talk;

    public void Update(Vector3 camera, Vector3 player, double time, double wing, double above, Vector3 fillColor, Vector3 sunDirection, Vector3 bounceColor, DartList<Vector4> trail, double dt, double buried = 0.0, Vector3 sunColor = null, double night = 0.0, double pixel = 0.0)
    {
        _grow += dt;
        _checkAmount();
        _stepHidden();
        _applyPending(budgetUs: ApplyBudgetUs);
        // Volando alto se desvanece (shader) y solo después, con margen, se
        // quitan las teselas; al bajar se ponen antes de verse.
        double stretch = global::Worldloom.Features.Graphics.Domain.GraphicsOptions.Current.GrassFar;
        if (above > 42L * stretch)
        {
            _on = false;
        }
        if (above < 38L * stretch)
        {
            _on = true;
        }
        // Bajo tierra se encoge igual ([buried], `grass_v2.md`, «Bajo
        // tierra»): desde una cueva se veía el prado de arriba por la roca.
        // La distancia de dibujado (`rendimiento.md` §9.8, etapa C) estira
        // los fundidos del shader y los anillos por igual: con Media (1) no
        // cambia nada.
        double scale = DrawDistance.Scale * global::Worldloom.Features.Graphics.Domain.GraphicsOptions.Current.GrassReach;
        double reach = (1L - _smooth(22.0 * stretch, 36.0 * stretch, above)) * (1L - buried) * scale;
        double touch = (wing > 0L) ? 1.9 : 0.5;
        foreach (var t in trail)
        {
            if (t.W <= 0L)
            {
                continue;
            }
            double d = Vector3.Create(t.X, t.Y, t.Z).DistanceTo(player) + 0.5;
            if (d > touch)
            {
                touch = d;
            }
        }
        var p = _material.Parameters;
        p.SetFloat("time", time);
        p.SetFloat("grow_clock", _grow);
        p.SetVec3("camera", camera);
        p.SetVec4("thin", Vector4.Create(pixel, ThinWidth, ThinBlend, ThinShort));
        p.SetVec3("player", player);
        p.SetFloat("wing", wing);
        p.SetFloat("reach", reach);
        p.SetFloat("far_end", GrassTileManagerLib.GrassTileRings.Far * stretch - 1.5);
        p.SetVec3("fill_color", fillColor);
        p.SetVec3("sun_dir", sunDirection);
        p.SetVec3("sun_color", sunColor ?? Vector3.Create(1.0, 0.9, 0.72));
        p.SetVec3("bounce_color", bounceColor);
        p.SetFloat("night", night);
        p.SetFloat("talk", Talk);
        p.SetVec4("interact", Vector4.Create(player.X, player.Y, player.Z, touch));
        for (long i = 0; i < trail.Length && i < 8; i++)
        {
            p.SetVec4($"trail{i}", trail[i]);
        }
        long holes = System.Math.Min(Bare.Length, 16L);
        p.SetVec4("bare_bound", (holes == 0) ? new Vector4(default(Vector4.CtorZero)) : BareBound);
        p.SetFloat("bare_count", (double)holes);
        for (long i = 0; i < holes; i++)
        {
            p.SetVec4($"bare{i}", Bare[i]);
        }
        // La cuenta la lleva el hilo de la hierba; aquí solo se le avisa dónde
        // está el viajero (una revisión a la vez).
        _sinceCheck += dt;
        if (_manager.Busy || _pending.IsNotEmpty)
        {
            return;
        }
        bool moved = (_lastCheck is null) || _lastCheck.DistanceTo(player) > 0.3 || (scale != _lastScale) || (stretch != _lastStretch);
        if ((!moved) && _sinceCheck < 0.5)
        {
            return;
        }
        if (_sinceCheck < 0.05)
        {
            return;
        }
        _sinceCheck = 0.0;
        _lastCheck = player.Clone();
        _lastScale = scale;
        _lastStretch = stretch;
        _manager.Check(player, on: _on, scale: scale, stretch: stretch).Then((GrassTileChanges c) => { _pending.Add(new GrassTilesRendererBatch(c)); });
    }

    /// <summary>
    /// Aplica lo pendiente, a lo sumo [budgetUs] (null: todo). Primero las
    /// teselas nuevas, del anillo más cercano al más lejano; después se
    /// quitan las que se fueron (así no quedan huecos a medias).
    /// </summary>
    public void _applyPending(long? budgetUs)
    {
        if (_pending.IsEmpty)
        {
            return;
        }
        var sw = new DartStopwatch();
        sw.Start();
        long ops = 0;
        bool spent()
        {
            return (budgetUs is not null) && (((++ops) & 7) == 0) && sw.ElapsedMicroseconds > budgetUs.Value;
        }
        while (_pending.IsNotEmpty)
        {
            var b = ((GrassTilesRendererBatch)(object)_pending.First);
            var c = b.Changes;
            double born = b.Born ?? _grow;
            while (b.Add < b.Order.Length)
            {
                long k = b.Order[b.Add++];
                long id = c.Added[k];
                // Cambia de anillo: se saca del viejo antes de ponerlo.
                if (_placed.ContainsKey(id))
                {
                    _remove(id);
                    b.Moved.Add(id);
                }
                float[] data = default;
                long off = b.Offsets[k];
                if (off >= 0)
                {
                    data = DartTyped.Float32ListSublistView(c.Data, off, off + GrassTileDataLib.GrassTileFloats);
                    // Crece desde que aparece (0,6 s, en el shader).
                    data[27] = (float)(born);
                    _data[id] = data;
                }
                else
                {
                    data = _data[id];
                }
                _rings[(long)c.Rings[k]].Store.Add(id, data, D.Wide(_transformOf(data).Storage));
                _placed[id] = (long)c.Rings[k];
                if (spent())
                {
                    _noteApply(sw);
                    return;
                }
            }
            while (b.Remove < c.Removed.Length)
            {
                long id = c.Removed[b.Remove++];
                if (!b.Moved.Contains(id))
                {
                    _remove(id);
                }
                if (spent())
                {
                    _noteApply(sw);
                    return;
                }
            }
            foreach (long id in c.Removed)
            {
                if (!_placed.ContainsKey(id))
                {
                    _data.Remove(id);
                }
            }
            _pending.RemoveAt(0L);
        }
        _noteApply(sw);
    }

    public void _noteApply(DartStopwatch sw)
    {
        double ms = (double)sw.ElapsedMicroseconds / 1000;
        if (ms > _worstApply)
        {
            _worstApply = ms;
        }
    }

    /// <summary>Teselas por aplicar (para las pruebas).</summary>
    public long PendingChanges
    {
        get => _pending.Length;
    }

    public void _remove(long id)
    {
        long? at = _placed.RemoveOrNull(id);
        if (at is not null)
        {
            _rings[at.Value].Store.Remove(id);
        }
    }

    public static double _smooth(double e0, double e1, double x)
    {
        double t = D.Clamp((double)((x - e0) / (e1 - e0)), 0.0, 1.0);
        return t * t * (3L - 2L * t);
    }
}

/// <summary>Un anillo: qué teselas tiene ([GrassRingStore]) y su malla.</summary>
public partial class GrassTilesRendererRing
{
    public readonly MeshGeometry Geometry;
    public readonly global::Worldloom.Motor.Material Material;
    public readonly GrassRingStore Store;
    private GrassRingComponent ComponentLate;
    private bool ComponentLateSet;
    public GrassRingComponent Component
    {
        get
        {
            if (!ComponentLateSet) { ComponentLate = new GrassRingComponent(Store, Geometry, Material); ComponentLateSet = true; }
            return ComponentLate;
        }
        set { ComponentLate = value; ComponentLateSet = true; }
    }

    public GrassTilesRendererRing(MeshGeometry geometry, global::Worldloom.Motor.Material material)
    {
        this.Geometry = geometry;
        this.Material = material;
        this.Store = GrassRingComponent.StoreFor(geometry);
    }
}

/// <summary>Lo que llegó del hilo de la hierba y cuánto va aplicado.</summary>
public partial class GrassTilesRendererBatch
{
    public readonly GrassTileChanges Changes;
    /// <summary>Cuándo nacen (null: cuando se aplican).</summary>
    public readonly double? Born;
    public DartList<long> Offsets;
    public DartList<long> Order;
    public long Add = 0;
    public long Remove = 0;
    /// <summary>Las que cambiaron de anillo (se quitaron al ponerlas).</summary>
    public readonly DartSet<long> Moved = new DartSet<long>();

    public GrassTilesRendererBatch(GrassTileChanges changes, double? born = default)
    {
        this.Changes = changes;
        this.Born = born;
        // Dónde empiezan los datos de cada tesela nueva (−1: ya los tenía).
        long next = 0;
        Offsets = D.Build(new DartList<long>(), l8_ =>
        {
            for (long k = 0; k < Changes.Added.Length; k++)
            {
                l8_.Add(((long)Changes.Fresh[k] == 1) ? (next++) * GrassTileDataLib.GrassTileFloats : -1L);
            }
        });
        var o9_ = DartList<long>.Generate(Changes.Added.Length, (long k) => k);
        o9_.Sort((long a, long b) => (long)Changes.Rings[a] - (long)Changes.Rings[b]);
        Order = o9_;
    }
}
