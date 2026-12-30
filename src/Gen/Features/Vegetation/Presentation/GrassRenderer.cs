// Traducido de features/vegetation/presentation/grass_renderer.dart.
#nullable disable
namespace Worldloom.Features.Vegetation.Presentation;


/// <summary>
/// La hierba alrededor del viajero (`grass.md`), por parches finos del
/// terreno (~24 u), en dos versiones:
/// - **cerca** (&lt; [_nearReach]): todas las matas;
/// - **lejos** (&lt; [_farReach]): solo las de rango bajo, las mismas que la
///   cercana deja ver de lejos, así el cambio no se nota.
///
/// Carga suave ("Carga suave" en `grass.md`): hilos fijos arman de a un
/// parche, siempre el más cercano que falta (también donde vas a estar en
/// ~1 s); se sube a la GPU como mucho uno por cuadro, y cada parche nuevo
/// crece desde el suelo en vez de aparecer de golpe.
/// </summary>
public partial class GrassRenderer
{
    /// <summary>Hasta dónde (del centro del parche a la cámara) va cada versión.</summary>
    public const double _nearReach = 46.0;
    public const double _farReach = 96.0;
    /// <summary>La versión lejana guarda las matas con rango menor a esto.</summary>
    public const double _farRank = 0.2;
    public const long _maxNear = 72;
    public const long _maxFar = 190;
    /// <summary>Pedidos a la vez por hilo (uno armándose y otro esperando).</summary>
    public const long _perWorker = 2;
    /// <summary>Parches que pueden estar creciendo a la vez.</summary>
    public const long _growSlots = 12;
    public const double _boundsPad = 0.3;
    /// <summary>Cuánto tarda un parche en crecer (s).</summary>
    public const double _growTime = 0.7;
    public const double _farOnBelow = 15.0;
    public const double _farOff = 18.0;
    public const double _nearOnBelow = 36.0;
    public const double _nearOff = 40.0;
    public readonly PlanetConfig Config;
    public readonly PreprocessedMaterial _material;
    public readonly GrassWorkers _workers;
    public readonly DartList<PreprocessedMaterial> _growing;
    public readonly DartList<PreprocessedMaterial> _freeGrowing;
    public readonly TerrainLod _lod;
    public readonly TerrainSampler _sampler;
    public readonly Node Root = new Node(name: "grass");
    /// <summary>Trozos hechos (null: el parche no tiene hierba).</summary>
    public readonly DartMap<GrassRendererPiece, Node> _cache = new DartMap<GrassRendererPiece, Node>();
    public DartSet<GrassRendererPiece> _shown = new DartSet<GrassRendererPiece>();
    public DartSet<GrassRendererPiece> _wanted = new DartSet<GrassRendererPiece>();
    public readonly DartSet<GrassRendererPiece> _inFlight = new DartSet<GrassRendererPiece>();
    /// <summary>Recién hechos, todavía sin mostrar (estos crecen al aparecer).</summary>
    public readonly DartSet<GrassRendererPiece> _fresh = new DartSet<GrassRendererPiece>();
    /// <summary>Llegaron de los hilos y esperan su turno para subir a la GPU.</summary>
    public readonly DartList<Arrival> _arrived = new DartList<Arrival>();
    /// <summary>Parches creciendo: su material y desde cuándo.</summary>
    public readonly DartMap<GrassRendererPiece, (PreprocessedMaterial Material, double Start)> _grow = new DartMap<GrassRendererPiece, (PreprocessedMaterial Material, double Start)>();
    public double _sinceCheck = 0.0;
    public double _clock = 0.0;
    public Vector3 _camera = new Vector3(default(Vector3.CtorZero));
    /// <summary>
    /// Centro de cada parche a la altura del suelo. Se guarda: calcular la
    /// altura pasa por todos los ruidos del mundo y, hecho cientos de veces
    /// cada 0,1 s en el hilo principal, daba tirones al volar.
    /// </summary>
    public readonly DartMap<PatchKey, Vector3> _centers = new DartMap<PatchKey, Vector3>();
    // Con margen (histéresis) para no alternar en el borde.
    public bool _farOn = true;
    // Con margen (histéresis) para no alternar en el borde.
    public bool _nearOn = true;

    public struct CtorPrivate { }
    public GrassRenderer(CtorPrivate _, PlanetConfig config, PreprocessedMaterial _material, GrassWorkers _workers, DartList<PreprocessedMaterial> _growing)
    {
        this.Config = config;
        this._material = _material;
        this._workers = _workers;
        this._growing = _growing;
        this._lod = new TerrainLod(radius: config.Radius, maxLevel: config.MaxLevel, splitFactor: 8.0);
        this._sampler = new TerrainSampler(config);
        this._freeGrowing = D.Build(new DartList<PreprocessedMaterial>(), l1_ =>
        {
            l1_.AddAll(_growing);
        });
    }

    public static async Task<GrassRenderer> Create(PlanetConfig config)
    {
        async Task<PreprocessedMaterial> material()
        {
            var m = await MaterialRegistryLib.LoadFmatMaterial("assets/materials/grass.fmat");
            var o2_ = m.Parameters;
            o2_.SetVec3("wind", CloudField.Wind);
            o2_.SetFloat("ground_radius", config.Radius);
            o2_.SetFloat("fade_near", 12.0);
            // Bien antes del borde de cada versión: un parche (~24 u) tiene
            // matas hasta ~15 u más cerca que su centro, y esas tienen que
            // estar ya desvanecidas cuando el parche cambia de versión o se
            // quita.
            o2_.SetFloat("fade_mid", 34.0);
            o2_.SetFloat("fade_far", 80.0);
            o2_.SetFloat("far_rank", _farRank);
            return m;
        }
        var workers = await GrassWorkers.Start(config);
        return new GrassRenderer(default(GrassRenderer.CtorPrivate), config, await material(), workers, (await D.BuildAsync(new DartList<PreprocessedMaterial>(), async l3_ =>
        {
            for (long i = 0; i < _growSlots; i++)
            {
                l3_.Add(await material());
            }
        })));
    }

    /// <summary>
    /// Suelta sus dos hilos (cada carga de planeta arma otro pasto; antes
    /// quedaban vivos con la semilla vieja, `mundos.md` §8.5).
    /// </summary>
    public void Dispose()
    {
        _workers.Dispose();
    }

    /// <summary>
    /// Arma la hierba cercana antes de mostrar el mundo (si no, al aparecer
    /// se veía el suelo pelado unos segundos y bajaban los FPS).
    /// </summary>
    public async Task Load(Vector3 camera)
    {
        double above = _above(camera);
        _farOn = above < _farOff;
        _nearOn = above < _nearOff;
        _camera = camera;
        _wanted = _around(camera, camera);
        // Solo las cercanas: las lejanas llegan en los primeros segundos.
        var near = _wanted.Where((GrassRendererPiece p) => !p.Far).ToList();
        var built = await DartFuture.Wait(D.Build(new DartList<Task<DartList<GrassMesh>>>(), l4_ =>
        {
            foreach (var p in near)
            {
                l4_.Add(_workers.Build(p.Key, far: false));
            }
        }));
        for (long i = 0; i < near.Length; i++)
        {
            _cache[near[i]] = built[i].IsEmpty ? (Node)(null) : (Node)((D.Also(new Node(name: "grass-patch"), o5_ =>
            {
                o5_.AddAll(D.Build(new DartList<Node>(), l6_ =>
                {
                    foreach (var m in built[i])
                    {
                        l6_.Add(_part(m));
                    }
                }));
            })));
        }
        _show(grow: false);
    }

    /// <summary>Ajustes del cel shading (panel de ajustes).</summary>
    public void ApplyCel()
    {
        CelStyle.ApplyTo(_material);
        foreach (var m in _growing)
        {
            CelStyle.ApplyTo(m);
        }
    }

    /// <summary>Las sombras de las nubes también caen sobre la hierba.</summary>
    public void SetClouds(CloudField @field)
    {
        CloudShadowParamsLib.SetCloudShadowParams(_material, @field);
        foreach (var m in _growing)
        {
            CloudShadowParamsLib.SetCloudShadowParams(m, @field);
        }
    }

    /// <summary>
    /// [velocity]: hacia dónde y qué tan rápido va el viajero (para tener
    /// lista la hierba donde va a llegar). [wing]: 0..1, el aire de las alas.
    /// </summary>
    public void Update(Vector3 camera, Vector3 player, Vector3 velocity, double time, double wing, Vector3 fillColor, Vector3 sunDirection, Vector3 bounceColor, DartList<Vector4> trail, double dt, Vector3 sunColor = null)
    {
        _clock += dt;
        _camera = camera;
        double above = _above(camera);
        // Altura de la cámara sobre el suelo: primero se desvanece (shader) y
        // solo después, con margen, se quitan los parches. Al bajar, se ponen
        // antes de que se empiecen a ver. Sin margen, volando cerca de la
        // altura límite la hierba lejana se prendía y apagaba sin parar.
        if (above > _farOff)
        {
            _farOn = false;
        }
        if (above < _farOnBelow)
        {
            _farOn = true;
        }
        if (above > _nearOff)
        {
            _nearOn = false;
        }
        if (above < _nearOnBelow)
        {
            _nearOn = true;
        }
        // Dónde alguien toca la hierba: el viajero (empujón 0,4 u, aire de las
        // alas 1,8 u) y su rastro. Fuera de ahí el shader no calcula nada de
        // eso. Con más jugadores se ampliará a una zona por cada uno.
        double reach = (wing > 0L) ? 1.9 : 0.5;
        foreach (var t in trail)
        {
            if (t.W <= 0L)
            {
                continue;
            }
            double d = Vector3.Create(t.X, t.Y, t.Z).DistanceTo(player) + 0.5;
            if (d > reach)
            {
                reach = d;
            }
        }
        var zone = Vector4.Create(player.X, player.Y, player.Z, reach);
        void apply(PreprocessedMaterial m)
        {
            var o7_ = m.Parameters;
            o7_.SetFloat("time", time);
            o7_.SetVec3("camera", camera);
            o7_.SetVec3("player", player);
            o7_.SetFloat("wing", wing);
            o7_.SetVec3("fill_color", fillColor);
            o7_.SetVec3("sun_dir", sunDirection);
            o7_.SetVec3("sun_color", sunColor ?? Vector3.Create(1.0, 0.9, 0.72));
            o7_.SetVec3("bounce_color", bounceColor);
            o7_.SetFloat("far_fade", 1L - _smooth(10.0, 15.0, above));
            o7_.SetFloat("near_fade", 1L - _smooth(28.0, 36.0, above));
            for (long i = 0; i < trail.Length && i < 8; i++)
            {
                m.Parameters.SetVec4($"trail{i}", trail[i]);
            }
            m.Parameters.SetVec4("interact", zone);
        }
        apply(_material);
        foreach ((PreprocessedMaterial Material, double Start) g in _grow.Values)
        {
            apply(g.Material);
        }
        _growStep();
        // Uno por cuadro a la GPU (subir varios juntos daba tirones).
        if (_arrived.IsNotEmpty)
        {
            var a = ((Arrival)(object)_arrived.First);
            // Un pedazo por cuadro; el parche se muestra cuando están todos.
            if (a.Parts.IsNotEmpty)
            {
                a.Done.Add(_part(a.Parts.RemoveAt(0L)));
            }
            if (a.Parts.IsEmpty)
            {
                _arrived.RemoveAt(0L);
                _cache[a.Piece] = a.Done.IsEmpty ? (Node)(null) : (Node)((D.Also(new Node(name: "grass-patch"), o8_ => { o8_.AddAll(a.Done); })));
                _fresh.Add(a.Piece);
                _show(grow: true);
            }
        }
        _sinceCheck += dt;
        if (_sinceCheck < 0.1)
        {
            _dispatch();
            return;
        }
        _sinceCheck = 0.0;
        var wanted = D.Build(new DartSet<GrassRendererPiece>(), l9_ =>
        {
            l9_.AddAll(_around(camera, camera));
            if (_nearOn)
            {
                l9_.AddAll(D.Build(new DartList<GrassRendererPiece>(), l10_ =>
                {
                    l10_.AddAll(_around(player + (velocity * 0.6), camera, predicted: true));
                    l10_.AddAll(_around(player + (velocity * 1.2), camera, predicted: true));
                }));
            }
        });
        // Si un parche quedó pedido cerca y lejos a la vez, va el cercano (los
        // dos juntos se ven dobles y titilan al alternar).
        wanted.RemoveWhere((GrassRendererPiece p) => p.Far && wanted.Contains(new GrassRendererPiece(p.Key, far: false)));
        _wanted = wanted;
        _dispatch();
        _show(grow: true);
    }

    // TEMPORAL: para el registro del vuelo de prueba.
    public string DebugStats
    {
        get => ($"cache={_cache.Length} shown={_shown.Length} wanted={_wanted.Length} " + $"arr={_arrived.Length} fly={_inFlight.Length} grow={_grow.Length} " + $"centers={_centers.Length}");
    }

    /// <summary>Mantiene los hilos ocupados con lo más cercano que falta.</summary>
    public void _dispatch()
    {
        long room = _workers.Workers * _perWorker - _inFlight.Length;
        if (room <= 0)
        {
            return;
        }
        var missing = _wanted.Where((GrassRendererPiece p) => (!_cache.ContainsKey(p)) && (!_inFlight.Contains(p)) && (!_arrived.Any((Arrival a) => D.Eq(a.Piece, p)))).ToList();
        if (missing.IsEmpty)
        {
            return;
        }
        // Primero las cercanas (y las completas antes que las lejanas).
        var order = D.Build(new DartMap<GrassRendererPiece, double>(), l11_ =>
        {
            foreach (var p in missing)
            {
                l11_[p] = _distance(p.Key, _camera) + (p.Far ? 40L : 0L);
            }
        });
        missing.Sort((GrassRendererPiece a, GrassRendererPiece b) => D.Compare(order.Get(a).Value, order.Get(b).Value));
        foreach (var p in missing.Take(room))
        {
            _inFlight.Add(p);
            _workers.Build(p.Key, far: p.Far).Then((DartList<GrassMesh> parts) =>
            {
                _inFlight.Remove(p);
                _arrived.Add(new Arrival(p, parts));
                // Lo más cercano sube primero (sin cortar uno a medio subir).
                var first = ((Arrival)(object)_arrived.First);
                _arrived.Sort((Arrival a, Arrival b) => D.Identical(a, first) ? -1L : D.Identical(b, first) ? 1L : D.Compare(_distance(a.Piece.Key, _camera), _distance(b.Piece.Key, _camera)));
                _dispatch();
            });
        }
    }

    public Node _part(GrassMesh m)
    {
        var o12_ = new Node(name: "grass-part", mesh: new Mesh(MeshGeometry.FromArrays(positions: m.Positions, normals: m.Normals, texCoords: m.Uvs, colors: m.Colors, indices: D.Wide(m.Indices), bounds: (m.Bounds is null) ? (Aabb3)(null) : (Aabb3)(new Aabb3(default(Aabb3.CtorMinMax), Vector3.Create((double)m.Bounds[0], (double)m.Bounds[1], (double)m.Bounds[2]) - Vector3.All(_boundsPad), Vector3.Create((double)m.Bounds[3], (double)m.Bounds[4], (double)m.Bounds[5]) + Vector3.All(_boundsPad))), retainCpuData: false), _material));
        o12_.ShadowCastingMode = ShadowCastingMode.Off;
        return o12_;
    }

    public static void _paint(Node patch, Material m)
    {
        if (patch is null)
        {
            return;
        }
        foreach (var c in patch.Children)
        {
            if (c.Mesh is { } t13_) ((MeshPrimitive)(object)t13_.Primitives.First).Material = m;
        }
    }

    /// <summary>Avanza el crecimiento; los que terminaron vuelven al material común.</summary>
    public void _growStep()
    {
        DartList<GrassRendererPiece> done = new DartList<GrassRendererPiece>();
        _grow.ForEach((GrassRendererPiece p, (PreprocessedMaterial Material, double Start) g) =>
        {
            double t = D.Clamp((double)((_clock - g.Start) / _growTime), 0.0, 1.0);
            // De −0,25 a 1,25 en rango: primero salen las matas de rango bajo.
            g.Material.Parameters.SetFloat("appear", (-0.25) + 1.5 * t);
            if (t >= 1L)
            {
                done.Add(p);
            }
        });
        foreach (var p in done)
        {
            _release(p);
        }
    }

    public void _release(GrassRendererPiece p)
    {
        (PreprocessedMaterial Material, double Start)? g = _grow.RemoveOrNull(p);
        if (g is null)
        {
            return;
        }
        _paint(_cache[p], _material);
        _freeGrowing.Add(g.Value.Material);
    }

    /// <summary>
    /// Los trozos que hacen falta alrededor del suelo bajo [point], vistos
    /// desde [camera]. Si [point] está muy alto, ninguno.
    /// </summary>
    public DartSet<GrassRendererPiece> _around(Vector3 point, Vector3 camera, bool predicted = false)
    {
        double height = point.Length - Config.Radius;
        if (height - Config.MaxElevation > _farReach)
        {
            return new DartSet<GrassRendererPiece>();
        }
        var ground = point.Normalized() * Config.Radius;
        // Qué tan alto sobre el suelo está la cámara: desde arriba la hierba
        // lejana es solo un granulado que cuesta mucho (bajaba a 48 FPS en
        // picada); se deja la cercana y, más arriba, nada.
        bool allowFar = _farOn;
        if ((!predicted) && (!_nearOn))
        {
            return new DartSet<GrassRendererPiece>();
        }
        var @out = new DartSet<GrassRendererPiece>();
        foreach (var k in _lod.Leaves(ground))
        {
            if (k.Level != Config.MaxLevel)
            {
                continue;
            }
            if (predicted)
            {
                // Alrededor de donde vas a llegar, la versión completa.
                double d2 = (k.CenterDirection * Config.Radius).DistanceTo(ground);
                if (d2 < 24L)
                {
                    @out.Add(new GrassRendererPiece(k, far: false));
                }
                continue;
            }
            double d = _distance(k, camera);
            if (d < _nearReach)
            {
                @out.Add(new GrassRendererPiece(k, far: false));
            }
            else if (d < _farReach && allowFar)
            {
                @out.Add(new GrassRendererPiece(k, far: true));
            }
        }
        return @out;
    }

    /// <summary>Del centro del parche (a la altura del suelo) a la cámara.</summary>
    public double _distance(PatchKey k, Vector3 camera)
    {
        return _centers.PutIfAbsent(k, () =>
        {
            if (_centers.Length > 4000)
            {
                _centers.Clear();
            }
            var dir = k.CenterDirection;
            return dir * (Config.Radius + _sampler.Elevation(dir.X, dir.Y, dir.Z) * Config.MaxElevation);
        }).DistanceTo(camera);
    }

    public double _above(Vector3 camera)
    {
        var dir = camera.Normalized();
        return camera.Length - (Config.Radius + _sampler.Elevation(dir.X, dir.Y, dir.Z) * Config.MaxElevation);
    }

    public static double _smooth(double e0, double e1, double x)
    {
        double t = D.Clamp((double)((x - e0) / (e1 - e0)), 0.0, 1.0);
        return t * t * (3L - 2L * t);
    }

    public void _show(bool grow)
    {
        // Mientras la versión que toca no está hecha, se deja la otra: nunca un
        // hueco.
        var shown = new DartSet<GrassRendererPiece>();
        foreach (var p in _wanted)
        {
            var other = new GrassRendererPiece(p.Key, far: !p.Far);
            if (_cache.ContainsKey(p))
            {
                shown.Add(p);
            }
            else if (_cache.ContainsKey(other))
            {
                shown.Add(other);
            }
        }
        foreach (var p in _shown.Difference(shown))
        {
            _release(p);
            var n = _cache[p];
            if (n is not null)
            {
                Root.Remove(n);
            }
        }
        foreach (var p in shown.Difference(_shown))
        {
            var n = _cache[p];
            if (n is null)
            {
                continue;
            }
            Root.Add(n);
            // Crece desde el suelo. Si antes estaba la versión lejana, solo
            // crecen las matas que esa no tenía.
            // Solo la primera vez: si ya se vio y vuelve a entrar al alcance, no
            // vuelve a crecer (se veía pasto "cargando" todo el tiempo al volar).
            if (grow && _fresh.Remove(p) && _freeGrowing.IsNotEmpty)
            {
                var m = _freeGrowing.RemoveLast();
                bool fromFar = (!p.Far) && _shown.Contains(new GrassRendererPiece(p.Key, far: true));
                _paint(n, m);
                _grow[p] = (Material: m, Start: _clock - (fromFar ? (double)((_farRank * _growTime) / 1.5) : (double)(0L)));
                m.Parameters.SetFloat("appear", -0.25);
            }
        }
        _shown = shown;
        _trim(far: false, max: _maxNear);
        _trim(far: true, max: _maxFar);
    }

    public void _trim(bool far, long max)
    {
        var mine = _cache.Keys.Where((GrassRendererPiece p) => p.Far == far).ToList();
        if (mine.Length <= max)
        {
            return;
        }
        var spare = mine.Where((GrassRendererPiece p) => !_shown.Contains(p)).ToList();
        foreach (var p in spare.Take(mine.Length - max))
        {
            _cache.Remove(p);
            _fresh.Remove(p);
        }
    }
}

/// <summary>Un parche que llegó de los hilos y se va subiendo a la GPU.</summary>
public partial class Arrival
{
    public readonly GrassRendererPiece Piece;
    public readonly DartList<GrassMesh> Parts;
    public readonly DartList<Node> Done = new DartList<Node>();

    public Arrival(GrassRendererPiece piece, DartList<GrassMesh> parts)
    {
        this.Piece = piece;
        this.Parts = parts;
    }
}

/// <summary>Un parche en su versión cercana o lejana.</summary>
public partial class GrassRendererPiece
{
    public readonly PatchKey Key;
    public readonly bool Far;

    public GrassRendererPiece(PatchKey key, bool far)
    {
        this.Key = key;
        this.Far = far;
    }

    public override bool Equals(object other)
    {
        return (other is GrassRendererPiece) && (D.Eq(((GrassRendererPiece)other).Key, Key)) && (((GrassRendererPiece)other).Far == Far);
    }

    public override int GetHashCode()
    {
        return D.Hc(DartObject.Hash(Key, Far));
    }

    public static bool operator ==(GrassRendererPiece a, GrassRendererPiece b) => D.Eq(a, b);
    public static bool operator !=(GrassRendererPiece a, GrassRendererPiece b) => !D.Eq(a, b);
}
