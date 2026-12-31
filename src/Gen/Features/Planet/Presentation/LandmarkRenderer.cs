// Traducido de features/planet/presentation/landmark_renderer.dart.
#nullable disable
namespace Worldloom.Features.Planet.Presentation;


/// <summary>
/// Arcos, cascadas y lagos de montaña (`worldgen.md` §13.2–§13.3).
///
/// Una sola versión de cada malla (son de pocos triángulos). Se cargan a
/// ≤ [_reach] u y se sueltan pasado [_forget]: a esa distancia ya están
/// bajo el horizonte, así que aparecen y se van sin verse (la regla de
/// «nada aparece de golpe»).
///
/// Todas se dibujan fusionadas por material: 4 draws por pase (arcos
/// cercanos con sombra, arcos lejanos sin sombra, cascadas y lagos), no
/// uno por pieza (`presupuesto_fps`: ≤ 15 draws, sombra ≤ 10).
///
/// Los lagos cuelgan de un nodo espejo con un reflector plano en el plano
/// del lago más cercano (`water.md` §14): una pasada más de la escena a
/// ½ resolución, solo cerca de un lago y fuera de Calidad Baja.
/// </summary>
public partial class LandmarkRenderer
{
    /// <summary>Resolución de la captura del espejo de los lagos.</summary>
    public const double MirrorScale = 0.5;
    /// <summary>El espejo se prende con un lago a menos de esto (u, desde su orilla).</summary>
    public const double MirrorReach = 1500.0;
    public const double _reach = 4500.0;
    public const double _forget = 5200.0;
    public const double _solidReach = 600.0;
    public const long _batch = 8;
    public static readonly DartSet<LandmarkKind> _kinds = DartSet<LandmarkKind>.Of(new LandmarkKind[] { LandmarkKind.Arch, LandmarkKind.Waterfall, LandmarkKind.MountainLake });
    /// <summary>Arcos más cerca que esto proyectan sombra; el resto no.</summary>
    public const double _shadowReach = 1500.0;
    public readonly PlanetConfig Config;
    public readonly WorldAtlas Atlas;
    public readonly PreprocessedMaterial _rock;
    public readonly PreprocessedMaterial _fall;
    public readonly PreprocessedMaterial _lake;
    public readonly System.Action<object, float[]> OnSolids;
    public readonly Node Root = new Node(name: "landmarks");
    /// <summary>
    /// El espejo de los lagos (`water.md` §14). Sin el mar (se reflejaría
    /// encima) ni las nubes (van pegadas a la cámara real: el agua las
    /// calcula).
    /// </summary>
    public readonly PlanarReflectorComponent _reflector = D.Also(new PlanarReflectorComponent(resolutionScale: MirrorScale, layerMask: (RenderLayersLib.KRenderLayerAll & (~RenderLayers.Ocean)) & (~RenderLayers.Clouds) & (~RenderLayers.Caves), slot: 1), o1_ => { o1_.Enabled = false; });
    private Node _mirrorLate;
    private bool _mirrorLateSet;
    public Node _mirror
    {
        get
        {
            if (!_mirrorLateSet) { _mirrorLate = D.Also(new Node(name: "lagos-espejo"), o2_ => { o2_.AddComponent(_reflector); }); _mirrorLateSet = true; }
            return _mirrorLate;
        }
        set { _mirrorLate = value; _mirrorLateSet = true; }
    }
    /// <summary>
    /// Falso en Calidad Baja: los lagos reflejan solo cielo y nubes, como
    /// antes.
    /// </summary>
    public bool MirrorAllowed = true;
    /// <summary>El lago del espejo (id) y su marco (origen a su nivel, +Y arriba).</summary>
    public long? _mirrorLake;
    public Matrix4 _mirrorFrame = Matrix4.Identity();
    /// <summary>Mallas armadas por id (vacío si el punto no tiene malla).</summary>
    public readonly DartMap<long, DartList<LandmarkMesh>> _meshes = new DartMap<long, DartList<LandmarkMesh>>();
    public readonly DartMap<long, float[]> _solids = new DartMap<long, float[]>();
    public readonly DartSet<long> _solidShown = new DartSet<long>();
    public readonly DartSet<long> _shadowed = new DartSet<long>();
    /// <summary>Mallas fusionadas por tipo de malla (`LandmarkMesh.arch`…).</summary>
    public readonly DartMap<long, DartList<Node>> _batches = new DartMap<long, DartList<Node>>();
    public bool _building = false;
    /// <summary>Tipos de malla cuyas fusionadas hay que rehacer.</summary>
    public readonly DartSet<long> _dirty = new DartSet<long>();
    public double _sinceCheck = 10.0;

    public struct CtorPrivate { }
    public LandmarkRenderer(CtorPrivate _, PlanetConfig config, WorldAtlas atlas, PreprocessedMaterial _rock, PreprocessedMaterial _fall, PreprocessedMaterial _lake, System.Action<object, float[]> onSolids)
    {
        this.Config = config;
        this.Atlas = atlas;
        this._rock = _rock;
        this._fall = _fall;
        this._lake = _lake;
        this.OnSolids = onSolids;
        Root.Add(_mirror);
    }

    /// <summary>
    /// [onSolids]: recibe las cápsulas de un arco cercano (o null para
    /// quitarlas), para que el viajero choque con él.
    /// </summary>
    public static async Task<LandmarkRenderer> Create(PlanetConfig config, System.Action<object, float[]> onSolids)
    {
        var atlas = config.Atlas;
        if (atlas is null)
        {
            return null;
        }
        var rock = await MaterialRegistryLib.LoadFmatMaterial("assets/materials/terrain.fmat");
        rock.Parameters.SetFloat("facet", 1.0);
        var fall = await MaterialRegistryLib.LoadFmatMaterial("assets/materials/waterfall.fmat");
        var lake = await MaterialRegistryLib.LoadFmatMaterial("assets/materials/lake.fmat");
        return new LandmarkRenderer(default(LandmarkRenderer.CtorPrivate), config, atlas, rock, fall, lake, onSolids);
    }

    /// <summary>Los anillos de lo que toca el agua (`water.md` §11) en los lagos.</summary>
    public void SetRipples(RippleUniforms r)
    {
        r.ApplyTo(_lake);
    }

    /// <summary>Para la medición y las pruebas.</summary>
    public bool Mirroring
    {
        get => _reflector.Enabled;
    }

    public long Loaded
    {
        get => _meshes.Length;
    }

    /// <summary>Draws por pase de escena (para tests y el presupuesto).</summary>
    public long DrawCount
    {
        get => _batches.Values.Fold(0L, (long a, DartList<Node> l) => a + l.Length);
    }

    public void ApplyCel()
    {
        CelStyle.ApplyTo(_rock);
    }

    public void SetClouds(CloudField @field)
    {
        CloudShadowParamsLib.SetCloudShadowParams(_rock, @field);
        // Las sombras de nubes y del titán en los lagos (`water.md` §18).
        TitanGroundShadow.Register(_lake);
        var o3_ = _lake.Parameters;
        o3_.SetVec4("cloud_shell", Vector4.Create(@field.InnerRadius, @field.OuterRadius, @field.SeaRadius, @field.Coverage));
        o3_.SetFloat("cloud_scale", @field.CoverageScale);
        o3_.SetVec3("cloud_wind", CloudField.Wind);
        o3_.SetVec3("cloud_seed", @field.SeedOffset);
    }

    /// <summary>Arma lo que está a la vista antes de mostrar el mundo.</summary>
    public async Task Load(Vector3 camera)
    {
        for (long i = 0; i < 40; i++)
        {
            var missing = _missing(camera);
            if (missing.IsEmpty)
            {
                break;
            }
            await _build(missing.Take(_batch * 2).ToList());
        }
        _updateSolids(camera);
        _updateShadows(camera);
        _pickMirror(camera);
        _rebuild();
    }

    public void Update(Vector3 camera, double dt, double time, Vector3 sunDirection = null, double daylight = 1.0, Vector3 skyZenith = null, Vector3 skyHorizon = null, Vector3 fillColor = null, Vector3 rimColor = null, Vector3 bounceColor = null, Vector3 sunColor = null, Vector3 cloudLit = null, Vector3 cloudShade = null, double wind = 0.0)
    {
        TerrainLookLib.SetTerrainLook(_rock, camera: camera, sunDirection: sunDirection, fillColor: fillColor, rimColor: rimColor, bounceColor: bounceColor, time: time);
        var f = _fall.Parameters;
        f.SetFloat("time", time);
        f.SetFloat("daylight", daylight);
        var l = _lake.Parameters;
        l.SetFloat("time", time);
        l.SetFloat("daylight", daylight);
        l.SetVec3("camera_pos", camera);
        if (sunDirection is not null)
        {
            f.SetVec3("sun_dir", sunDirection);
            l.SetVec3("sun_dir", sunDirection);
        }
        if (sunColor is not null)
        {
            f.SetVec3("sun_color", sunColor);
        }
        if (skyZenith is not null)
        {
            l.SetVec3("sky_zenith", skyZenith);
        }
        if (skyHorizon is not null)
        {
            l.SetVec3("sky_horizon", skyHorizon);
        }
        if (cloudLit is not null)
        {
            l.SetVec3("cloud_lit", cloudLit);
        }
        if (cloudShade is not null)
        {
            l.SetVec3("cloud_shade", cloudShade);
        }
        l.SetFloat("lake_wind", wind);
        _updateMirror(camera);
        _sinceCheck += dt;
        if (_building || _sinceCheck < 0.5)
        {
            return;
        }
        _sinceCheck = 0.0;
        _updateSolids(camera);
        _forgetFar(camera);
        _updateShadows(camera);
        _pickMirror(camera);
        _rebuild();
        var missing = _missing(camera);
        if (missing.IsNotEmpty)
        {
            _build(missing.Take(_batch).ToList());
        }
    }

    /// <summary>
    /// El lago del espejo: el cargado más cercano (por su orilla) dentro de
    /// [mirrorReach]. Mover el espejo de plano no se nota: el otro lago
    /// queda lejos.
    /// </summary>
    public void _pickMirror(Vector3 camera)
    {
        var dir = camera.Normalized();
        long? best = default;
        double bestGap = MirrorReach;
        foreach (var e in _meshes.Entries)
        {
            if (!((DartList<LandmarkMesh>)(object)e.Value).Any((LandmarkMesh m) => m.Kind == LandmarkMesh.Lake))
            {
                continue;
            }
            var l2 = Atlas.Landmark(D.L(e.Key));
            double gap = Atlas.Distance(dir, l2.Direction) - l2.Radius;
            if (gap < bestGap)
            {
                bestGap = gap;
                best = D.L(e.Key);
            }
        }
        if (best == _mirrorLake)
        {
            return;
        }
        _mirrorLake = best;
        if (best is null)
        {
            return;
        }
        var l = Atlas.Landmark(best.Value);
        var up = l.Direction.Normalized();
        _mirrorFrame = _frameAt(up, up * (Config.Radius + l.A));
        _mirror.LocalTransform = _mirrorFrame;
        var inv = Matrix4.Inverted(_mirrorFrame);
        foreach (var n in _batches[LandmarkMesh.Lake] ?? new DartList<Node>())
        {
            n.LocalTransform = inv;
        }
        var o4_ = _lake.Parameters;
        o4_.SetVec3("mirror_center", up * (Config.Radius + l.A));
        o4_.SetVec3("mirror_up", up);
    }

    /// <summary>
    /// Prende el espejo solo cuando sirve: hay lago cerca, la cámara está
    /// sobre su agua (no buceando) y la calidad lo permite.
    /// </summary>
    public void _updateMirror(Vector3 camera)
    {
        long? id = _mirrorLake;
        bool on = false;
        if (MirrorAllowed && (id is not null))
        {
            var l = Atlas.Landmark(id.Value);
            double above = camera.Length - (Config.Radius + l.A);
            double gap = Atlas.Distance(camera.Normalized(), l.Direction) - l.Radius;
            on = above > 0.05 && gap < MirrorReach;
            // Dónde está su agua: solo se refleja ese recuadro (`rendimiento.md` §11).
            var up = l.Direction.Normalized();
            var f = _mirrorFrame.Storage;
            double r = l.Radius * 1.1;
            _reflector.Water = [up.X * (Config.Radius + l.A), up.Y * (Config.Radius + l.A), up.Z * (Config.Radius + l.A), f[0] * r, f[1] * r, f[2] * r, up.X, up.Y, up.Z, f[8] * r, f[9] * r, f[10] * r];
            _reflector.WaterCount = 1;
        }
        if (on != _reflector.Enabled)
        {
            _reflector.Enabled = on;
            _lake.Parameters.SetFloat("mirror_on", on ? 1.0 : 0.0);
        }
    }

    /// <summary>Marco con +Y = [up] y origen en [origin].</summary>
    public static Matrix4 _frameAt(Vector3 up, Vector3 origin)
    {
        Vector3 helper = (System.Math.Abs(up.Y) < 0.9) ? Vector3.Create(0.0, 1.0, 0.0) : Vector3.Create(1.0, 0.0, 0.0);
        var x = helper.Cross(up);
        x.Normalize();
        var z = x.Cross(up);
        z.Normalize();
        return Matrix4.Create(x.X, x.Y, x.Z, 0.0, up.X, up.Y, up.Z, 0.0, z.X, z.Y, z.Z, 0.0, origin.X, origin.Y, origin.Z, 1.0);
    }

    public DartList<Landmark> _missing(Vector3 camera)
    {
        return D.Build(new DartList<Landmark>(), l5_ =>
        {
            foreach (var l in Atlas.LandmarksNear(camera, _reach, kinds: _kinds))
            {
                if (!_meshes.ContainsKey(l.Id))
                {
                    l5_.Add(l);
                }
            }
        });
    }

    public void _updateShadows(Vector3 camera)
    {
        var dir = camera.Normalized();
        foreach (var e in _meshes.Entries)
        {
            if (((DartList<LandmarkMesh>)(object)e.Value).IsEmpty || (((LandmarkMesh)(object)((DartList<LandmarkMesh>)(object)e.Value).First).Kind != LandmarkMesh.Arch))
            {
                continue;
            }
            bool near = Atlas.Distance(dir, Atlas.Landmark(D.L(e.Key)).Direction) < _shadowReach;
            if (near ? _shadowed.Add(D.L(e.Key)) : _shadowed.Remove(D.L(e.Key)))
            {
                _dirty.Add(LandmarkMesh.Arch);
            }
        }
    }

    /// <summary>
    /// Rehace las mallas fusionadas de los tipos que cambiaron (lo cargado o
    /// lo que da sombra).
    /// </summary>
    public void _rebuild()
    {
        if (_dirty.IsEmpty)
        {
            return;
        }
        foreach (long kind in _dirty)
        {
            foreach (var n in _batches.Remove(kind) ?? new DartList<Node>())
            {
                ((kind == LandmarkMesh.Lake) ? _mirror : Root).Remove(n);
            }
            DartList<LandmarkMesh> near = new DartList<LandmarkMesh>();
            DartList<LandmarkMesh> far = new DartList<LandmarkMesh>();
            foreach (var e in _meshes.Entries)
            {
                foreach (var m in ((DartList<LandmarkMesh>)(object)e.Value))
                {
                    if (m.Kind != kind)
                    {
                        continue;
                    }
                    (((kind == LandmarkMesh.Arch) && _shadowed.Contains(D.L(e.Key))) ? near : far).Add(m);
                }
            }
            PreprocessedMaterial material = ((PreprocessedMaterial)(kind switch
            {
                var c6_ when c6_ == LandmarkMesh.Arch => _rock,
                var c7_ when c7_ == LandmarkMesh.Waterfall => _fall,
                _ => _lake,
            }));
            var nodes = D.Build(new DartList<Node>(), l9_ =>
            {
                if (near.IsNotEmpty)
                {
                    l9_.Add(_node(kind, near, material, shadow: true));
                }
                if (far.IsNotEmpty)
                {
                    l9_.Add(_node(kind, far, material, shadow: false));
                }
            });
            Node parent = (kind == LandmarkMesh.Lake) ? _mirror : Root;
            foreach (var n in nodes)
            {
                // Bajo el espejo: la malla sigue en coordenadas del mundo.
                if (parent == _mirror)
                {
                    n.LocalTransform = Matrix4.Inverted(_mirrorFrame);
                }
                parent.Add(n);
            }
            _batches[kind] = nodes;
        }
        _dirty.Clear();
    }

    public Node _node(long kind, DartList<LandmarkMesh> parts, PreprocessedMaterial mat, bool shadow)
    {
        var m = LandmarkMesh.Merge(kind, parts);
        var data = MeshData.Build(positions: m.Positions, normals: m.Normals, colors: m.Colors, texCoords: m.Uvs, indices: D.Wide(m.Indices));
        var o10_ = new Node(name: $"landmarks-{kind}{(shadow ? "-sombra" : "")}", mesh: new Mesh(MeshGeometry.FromMeshData(data), mat));
        o10_.ShadowCastingMode = shadow ? ShadowCastingMode.On : ShadowCastingMode.Off;
        return o10_;
    }

    public void _forgetFar(Vector3 camera)
    {
        var dir = camera.Normalized();
        DartList<long> gone = new DartList<long>();
        foreach (long id in _meshes.Keys)
        {
            var l = Atlas.Landmark(id);
            if (Atlas.Distance(dir, l.Direction) > _forget)
            {
                gone.Add(id);
            }
        }
        foreach (long id in gone)
        {
            foreach (var m in _meshes.Remove(id) ?? new DartList<LandmarkMesh>())
            {
                _dirty.Add(m.Kind);
            }
            _shadowed.Remove(id);
            _solids.Remove(id);
            if (_solidShown.Remove(id))
            {
                OnSolids(("landmark", id), null);
            }
        }
    }

    public void _updateSolids(Vector3 camera)
    {
        var dir = camera.Normalized();
        foreach (var e in _solids.Entries)
        {
            bool near = Atlas.Distance(dir, Atlas.Landmark(D.L(e.Key)).Direction) < _solidReach;
            if (near && _solidShown.Add(D.L(e.Key)))
            {
                OnSolids(("landmark", D.L(e.Key)), ((float[])(object)e.Value));
            }
            else if ((!near) && _solidShown.Remove(D.L(e.Key)))
            {
                OnSolids(("landmark", D.L(e.Key)), null);
            }
        }
    }

    public async Task _build(DartList<Landmark> list)
    {
        _building = true;
        try
        {
            var ids = D.Build(new DartList<long>(), l11_ =>
            {
                foreach (var l in list)
                {
                    l11_.Add(l.Id);
                }
            });
            var built = await WorkerPool.Heavy.Run<(PlanetConfig Config, DartList<long> Ids), DartList<DartList<LandmarkMesh>>>((a0) => LandmarkRendererLib._buildMeshes(a0), (Config: Config, Ids: ids));
            for (long i = 0; i < ids.Length; i++)
            {
                var meshes = built[i];
                _meshes[ids[i]] = meshes;
                foreach (var m in meshes)
                {
                    _dirty.Add(m.Kind);
                    if (m.Obstacles.IsNotEmpty)
                    {
                        _solids[ids[i]] = m.Obstacles;
                    }
                }
            }
        }
        finally
        {
            _building = false;
        }
    }
}
public static partial class LandmarkRendererLib
{

    // Corre en un isolate.
    public static DartList<DartList<LandmarkMesh>> _buildMeshes((PlanetConfig Config, DartList<long> Ids) job)
    {
        var sampler = new TerrainSampler(job.Config);
        var builder = new LandmarkMeshBuilder(sampler);
        var atlas = job.Config.Atlas;
        return D.Build(new DartList<DartList<LandmarkMesh>>(), l12_ =>
        {
            foreach (long id in job.Ids)
            {
                l12_.Add(builder.Build(atlas.Landmark(id)));
            }
        });
    }
}
