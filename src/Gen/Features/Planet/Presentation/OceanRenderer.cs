// Traducido de features/planet/presentation/ocean_renderer.dart.
#nullable disable
namespace Worldloom.Features.Planet.Presentation;


/// <summary>
/// El mar, dibujado con el material propio `assets/materials/water.fmat`.
///
/// Dos piezas:
/// - El reflector plano ([root]): un espejo justo bajo la cámara, al nivel
///   del mar. Da reflejos que coinciden con la superficie (los reflejos en
///   espacio de pantalla no funcionan con agua transparente).
/// - El casquete del mar: anillos densos cerca y abiertos hacia el
///   horizonte. Se recentra cuando la cámara se aleja unos metros, y en ese
///   momento se calcula (en otro hilo) cuánto oleaje lleva cada vértice:
///   mar abierto con olas, lagos quietos.
/// </summary>
public partial class OceanRenderer
{
    /// <summary>
    /// Capa propia del mar (bit 1), para poder sacarlo del reflejo.
    /// Cuánto puede alejarse la cámara del centro del casquete antes de
    /// recentrarlo (y recalcular el oleaje de sus vértices).
    /// </summary>
    public const double _recenterDistance = 6.0;
    /// <summary>`ALAS_REFLEJO=1`: refleja siempre que haya agua cerca, para comparar.</summary>
    public static readonly bool _sightOff = DartPlatform.Environment["ALAS_REFLEJO"] == "1";
    public readonly PlanetConfig _config;
    public readonly SeaWaves _waves;
    public PreprocessedMaterial _splashMaterial;
    public readonly DartList<Vector4> _rings = DartList<Vector4>.Generate(WaterRipples.Capacity, (long _1) => new Vector4(default(Vector4.CtorZero)));
    public readonly DartList<double> _ringStrength = DartList<double>.Filled(WaterRipples.Capacity, 0.0);
    public bool _hadRipples = true;
    public readonly PreprocessedMaterial _material;
    public readonly PlanarReflectorComponent _reflector;
    public readonly Node _mesh;
    public readonly MeshGeometry _geometry;
    public readonly float[] _positions;
    /// <summary>
    /// Nodo del reflector. Su origen (bajo la cámara, al nivel del mar) y su
    /// +Y son el plano del espejo. El casquete es su hijo.
    /// </summary>
    public readonly Node Root;
    public Matrix4 _capFrame;
    public Vector3 _capCenter;
    /// <summary>En cuánto se funde lo que cambia al recentrar (s), y lo último que mostró la malla.</summary>
    public const double CapFade = 0.7;
    float[] _swell, _seabed;
    DartList<double> _storage;
    double _capTime = double.NegativeInfinity, _clock;
    public bool _computing = false;
    public bool _disposed = false;
    public bool _mirrorFloor = true;
    /// <summary>
    /// Distancia (sobre la superficie) del agua más cercana al centro del
    /// casquete; infinito si no hay.
    /// </summary>
    public double _wetArc = 0.0;
    public double _altitude = 0.0;
    /// <summary>Dónde hay agua, por bloques (`rendimiento.md` §10.13).</summary>
    public WaterSight _sight;
    public double _storm = 0.0;
    public double _rain = 0.0;
    public long _stage = SeaWaves.Stage;

    public struct CtorPrivate { }
    public OceanRenderer(CtorPrivate _, PlanetConfig _config, SeaWaves _waves, PreprocessedMaterial _material, Node root, PlanarReflectorComponent _reflector, Node _mesh, MeshGeometry _geometry, float[] _positions)
    {
        this._config = _config;
        this._waves = _waves;
        this._material = _material;
        this.Root = root;
        this._reflector = _reflector;
        this._mesh = _mesh;
        this._geometry = _geometry;
        this._positions = _positions;
    }

    public static async Task<OceanRenderer> Create(PlanetConfig config, SeaWaves waves, Vector3 sunDirection)
    {
        var material = await MaterialRegistryLib.LoadFmatMaterial("assets/materials/water.fmat");
        material.Parameters.SetVec3("sun_dir", sunDirection.Normalized());
        _pushWaves(material, waves);
        var m = OceanBuilderLib.BuildOceanCap(radius: config.Radius, rings: 220L);
        var geometry = MeshGeometry.FromMeshData(MeshData.Build(positions: m.Positions, normals: m.Normals, indices: D.Wide(m.Indices)));
        // Hasta que llegue el primer cálculo, todo es mar abierto.
        geometry.SetCustomAttribute("swell", D.Also(new float[D.DivInt(m.Positions.Length, 3)], o1_ => { o1_.FillRange(0L, D.DivInt(m.Positions.Length, 3), 1.0); }), components: 1L);
        geometry.SetCustomAttribute("seabed", D.Also(new float[D.DivInt(m.Positions.Length, 3)], o2_ => { o2_.FillRange(0L, D.DivInt(m.Positions.Length, 3), 20.0); }), components: 1L);
        // Lo que se veía antes de recentrar, para fundir (`water.md` §25).
        geometry.SetCustomAttribute("was", new float[D.DivInt(m.Positions.Length, 3) * 2], components: 2L);
        var mesh = new Node(name: "ocean-mesh", mesh: new Mesh(geometry, material));
        mesh.ShadowCastingMode = ShadowCastingMode.Off;
        mesh.Layers = RenderLayers.Ocean;
        // El mar no se dibuja dentro de su propio reflejo: las crestas de las
        // olas sobresalen del plano del espejo y, vistas desde abajo, salían
        // como manchas oscuras cortadas en escalones.
        var reflector = new PlanarReflectorComponent(resolutionScale: 0.75, layerMask: (RenderLayersLib.KRenderLayerAll & (~RenderLayers.Ocean)) & (~RenderLayers.Clouds) & (~RenderLayers.Caves) & (~RenderLayers.Grass));
        var splashMaterial = await MaterialRegistryLib.LoadFmatMaterial("assets/materials/splash.fmat");
        var splash = _splashNode(splashMaterial);
        var root = new Node(name: "planet-ocean");
        root.AddComponent(reflector);
        root.Add(mesh);
        root.Add(splash);
        var o3_ = new OceanRenderer(default(OceanRenderer.CtorPrivate), config, waves, material, root, reflector, mesh, geometry, m.Positions);
        o3_._splashMaterial = splashMaterial;
        return o3_;
    }

    /// <summary>
    /// Las ondas al material: `wave_par` lleva la altura en la costa (x) y en
    /// mar abierto (w); `wave_shape`, el corrimiento y qué etapa de
    /// `water.md` §19 se dibuja.
    /// </summary>
    public static void _pushWaves(PreprocessedMaterial material, SeaWaves waves)
    {
        for (long i = 0; i < SeaWaves.Count; i++)
        {
            var w = waves.Waves[i];
            var d = w.Direction;
            var o4_ = material.Parameters;
            o4_.SetVec4($"wave_dir{i}", Vector4.Create(d.X, d.Y, d.Z, w.K));
            o4_.SetVec4($"wave_par{i}", Vector4.Create(waves.AmplitudeOf(i), w.Omega, w.Phase, waves.OpenAmplitudeOf(i)));
        }
        material.Parameters.SetVec4("wave_shape", Vector4.Create(waves.OpenSlide, waves.CoastSlide, (SeaWaves.Stage >= 2) ? 1.0 : 0.0, (SeaWaves.Stage >= 3) ? 1.0 : 0.0));
    }

    /// <summary>
    /// Gotas de los chapuzones (`splash.fmat`): 24 anillos × 20 gotas, una
    /// llamada. Siempre visible (sin chapuzón las gotas no tienen área), así
    /// se precompila en la carga.
    /// </summary>
    public static Node _splashNode(PreprocessedMaterial material)
    {
        const long perRing = 20;
        const long drops = 480;
        float[] positions = new float[drops * 4 * 3];
        float[] normals = new float[drops * 4 * 3];
        float[] colors = new float[drops * 4 * 4];
        uint[] indices = new uint[drops * 6];
        var rnd = new DartRandom(77L);
        for (long i = 0; i < drops; i++)
        {
            double seed = rnd.NextDouble();
            double seed2 = rnd.NextDouble();
            for (long k = 0; k < 4; k++)
            {
                long v = i * 4 + k;
                // Repartidas en una caja grande: solo para el recorte por vista.
                for (long c = 0; c < 3; c++)
                {
                    positions[v * 3 + c] = (float)((rnd.NextDouble() - 0.5) * 100L);
                }
                normals[v * 3 + 1] = (float)(1.0);
                colors[v * 4] = (float)((double)(D.DivInt(i, perRing)));
                colors[v * 4 + 1] = (float)(seed);
                colors[v * 4 + 2] = (float)(seed2);
                colors[v * 4 + 3] = (float)((double)k);
            }
            long b = i * 4;
            indices.SetAll(i * 6, DartList<long>.Of(new long[] { b, b + 1, b + 2, b + 1, b + 3, b + 2 }));
        }
        var data = MeshData.Build(positions: positions, normals: normals, colors: colors, indices: D.Wide(indices));
        var o5_ = new Node(name: "ocean-splash", mesh: new Mesh(MeshGeometry.FromMeshData(data), material));
        o5_.ShadowCastingMode = ShadowCastingMode.Off;
        o5_.Layers = RenderLayers.Ocean;
        return o5_;
    }

    /// <summary>
    /// El piso del Fresnel con espejo en agua quieta (`water.md` §14.5);
    /// apagado, el agua de antes (para comparar).
    /// </summary>
    public bool MirrorFloor
    {
        set
        {
            if (@value == _mirrorFloor)
            {
                return;
            }
            _mirrorFloor = @value;
            _material.Parameters.SetFloat("mirror_floor", @value ? 1.0 : 0.0);
        }
    }

    /// <summary>Las nubes que se reflejan: la misma capa que dibuja [CloudRenderer].</summary>
    public void SetClouds(CloudField @field)
    {
        // Las sombras de nubes y del titán (`water.md` §18).
        TitanGroundShadow.Register(_material);
        var o6_ = _material.Parameters;
        o6_.SetVec4("cloud_shell", Vector4.Create(@field.InnerRadius, @field.OuterRadius, @field.SeaRadius, @field.Coverage));
        o6_.SetFloat("cloud_scale", @field.CoverageScale);
        o6_.SetVec3("cloud_wind", CloudField.Wind);
        o6_.SetVec3("cloud_seed", @field.SeedOffset);
    }

    /// <summary>
    /// Mueve las olas, pone el espejo bajo la cámara y, si hace falta,
    /// recentra el mar.
    /// </summary>
    public void Update(double time, Vector3 camera, bool underwater = false, Vector3 sunDirection = null, double daylight = 1.0, Vector3 cloudLit = null, Vector3 cloudShade = null, Vector3 skyZenith = null, Vector3 skyHorizon = null, Vector3 forward = null, double halfView = 3.141592653589793)
    {
        if (skyZenith is not null)
        {
            _material.Parameters.SetVec3("sky_zenith", skyZenith);
        }
        if (skyHorizon is not null)
        {
            _material.Parameters.SetVec3("sky_horizon", skyHorizon);
        }
        var o7_ = _material.Parameters;
        o7_.SetFloat("time", time);
        _clock = time;
        double since = System.Math.Clamp((time - _capTime) / CapFade, 0, 1);
        o7_.SetFloat("cap_blend", time < _capTime ? 1 : since * since * (3 - 2 * since));
        o7_.SetVec3("camera_pos", camera);
        _updateRipples(time, daylight, skyHorizon);
        if (sunDirection is not null)
        {
            _material.Parameters.SetVec3("sun_dir", sunDirection);
        }
        _material.Parameters.SetFloat("daylight", daylight);
        if (cloudLit is not null)
        {
            _material.Parameters.SetVec3("cloud_lit", cloudLit);
        }
        if (cloudShade is not null)
        {
            _material.Parameters.SetVec3("cloud_shade", cloudShade);
        }
        // Bajo el agua no hay espejo: se ve el cielo a través de la superficie.
        // Si se dejaba, la captura (hecha desde arriba) se veía corrida y
        // saltando al cruzar la superficie.
        // Sin agua en todo el casquete (tierra adentro) no se captura el
        // reflejo: era un pase entero de la escena para nada
        // (`rendimiento.md` §7.1).
        _altitude = camera.Length - _config.Radius;
        // Tampoco si toda el agua queda fuera de la vista o tras una loma.
        _reflector.Enabled = (!underwater) && _waterInView(camera, forward, halfView);
        var up = camera.Normalized();
        var frame = _frameAt(up);
        Root.LocalTransform = frame;
        var foot = up * _config.Radius;
        var center = _capCenter;
        if ((!_computing) && ((center is null) || center.DistanceTo(foot) > _recenterDistance && System.Math.Abs(time - _capTime) >= CapFade))
        {
            _recenter(frame, foot);
        }
        var cap = _capFrame ?? frame;
        var o8_ = Matrix4.Inverted(frame);
        o8_.Multiply(cap);
        _mesh.LocalTransform = o8_;
    }

    public async Task _recenter(Matrix4 frame, Vector3 foot)
    {
        _computing = true;
        var config = _config;
        float[] positions = _positions;
        var (oldSwell, oldBed, oldFrame) = (_swell, _seabed, _storage);
        var storage = D.Build(new DartList<double>(), l9_ =>
        {
            foreach (double x in frame.Storage)
            {
                l9_.Add(x);
            }
        });
        var (swell, seabed, wetArc, sight, was) = await WorkerPool.Heavy.Run((object _1) =>
        {
            var sampler = new TerrainSampler(config);
            float[] seabed2 = OceanBuilderLib.OceanFloorDepth(sampler, positions, storage);
            float[] swell2 = OceanBuilderLib.OceanSwell(sampler, positions, storage);
            var was2 = new float[swell2.Length * 2];
            float[] a = oldFrame is null ? swell2 : OceanBuilderLib.Carried(positions, oldSwell, oldFrame, storage), b = oldFrame is null ? seabed2 : OceanBuilderLib.Carried(positions, oldBed, oldFrame, storage);
            for (int i = 0; i < a.Length; i++) (was2[i * 2], was2[i * 2 + 1]) = (a[i], b[i]);
            return (swell2, seabed2, OceanBuilderLib.NearestWaterArc(positions, seabed2, config.Radius), WaterSight.Of(positions: positions, seabed: seabed2, swell: swell2, frame: storage, radius: config.Radius), was2);
        }, null);
        _computing = false;
        if (_disposed)
        {
            return;
        }
        var o10_ = _geometry;
        o10_.SetCustomAttribute("swell", swell, components: 1L);
        o10_.SetCustomAttribute("seabed", seabed, components: 1L);
        o10_.SetCustomAttribute("was", was, components: 2L);
        (_swell, _seabed, _storage, _capTime) = (swell, seabed, storage, oldFrame is null ? double.NegativeInfinity : _clock);
        _material.Parameters.SetFloat("cap_blend", oldFrame is null ? 1 : 0);
        _capFrame = frame;
        _capCenter = foot;
        _wetArc = wetArc;
        _sight = sight;
    }

    /// <summary>Hay agua antes del horizonte (con margen por lo que asoma).</summary>
    public bool _waterInView(Vector3 eye, Vector3 forward, double half)
    {
        double r = _config.Radius;
        double horizon = r * System.Math.Acos(r / (r + System.Math.Max(0.0, _altitude) + 1L)) + _recenterDistance + 400L;
        if (_wetArc >= horizon)
        {
            return false;
        }
        var sight = _sight;
        if ((sight is null) || (forward is null) || _sightOff)
        {
            _reflector.Water = null;
            return true;
        }
        var o = Occlusion.ForEye(eye, primaryView: true);
        return sight.Sees(eye, forward, half, horizon, into: _reflector, hides: (o is { } t11_ ? t11_.Hides : default(System.Func<double, double, double, double, double, double, bool>)));
    }

    /// <summary>Para la medición y las pruebas.</summary>
    public bool Reflecting
    {
        get => _reflector.Enabled;
    }

    /// <summary>Deja de aplicar cálculos pendientes (al cambiar de planeta).</summary>
    public void Dispose()
    {
        _disposed = true;
    }

    /// <summary>Marco local con +Y = [up] y origen en el nivel del mar.</summary>
    public Matrix4 _frameAt(Vector3 up)
    {
        var origin = up * _config.Radius;
        Vector3 helper = (System.Math.Abs(up.Y) < 0.9) ? Vector3.Create(0.0, 1.0, 0.0) : Vector3.Create(1.0, 0.0, 0.0);
        var x = helper.Cross(up);
        x.Normalize();
        var z = x.Cross(up);
        z.Normalize();
        return Matrix4.Create(x.X, x.Y, x.Z, 0.0, up.X, up.Y, up.Z, 0.0, z.X, z.Y, z.Z, 0.0, origin.X, origin.Y, origin.Z, 1.0);
    }

    /// <summary>
    /// Pasa los anillos de [WaterRipples] al agua y a las gotas (solo si
    /// hay o acaban de apagarse).
    /// </summary>
    public void _updateRipples(double time, double daylight, Vector3 sky)
    {
        var ripples = _waves.Ripples;
        ripples.Advance(time);
        bool any = ripples.Active.IsNotEmpty;
        if ((!any) && (!_hadRipples))
        {
            return;
        }
        _hadRipples = any;
        ripples.Pack(time, _rings, _ringStrength);
        var splash = _splashMaterial;
        foreach (var m in D.Build(new DartList<PreprocessedMaterial>(), l12_ =>
        {
            l12_.Add(_material);
            if (splash is { } t13_) l12_.Add(t13_);
        }))
        {
            var p = m.Parameters;
            for (long i = 0; i < WaterRipples.Capacity; i++)
            {
                p.SetVec4($"ripple{i}", _rings[i]);
            }
            for (long k = 0; k < (D.DivInt(WaterRipples.Capacity, 4)); k++)
            {
                p.SetVec4($"ripple_str{k}", Vector4.Create(_ringStrength[4 * k], _ringStrength[4 * k + 1], _ringStrength[4 * k + 2], _ringStrength[4 * k + 3]));
            }
        }
        if (splash is not null)
        {
            double day = D.Clamp((double)daylight, 0.0, 1.0);
            var c = ((sky ?? Vector3.Create(0.6, 0.7, 0.8)) * 0.35) + Vector3.All(0.2 + 0.65 * day);
            splash.Parameters.SetVec4("tint", Vector4.Create(c.X, c.Y, c.Z, 0.85));
        }
    }

    /// <summary>
    /// Las ondas de lo que toca el agua (`water.md` §11): llamar
    /// `ripples.touch(posición, fuerza)`.
    /// </summary>
    public WaterRipples Ripples
    {
        get => _waves.Ripples;
    }

    /// <summary>Las olas de este mar (las mismas que usa la física).</summary>
    public SeaWaves Waves
    {
        get => _waves;
    }

    /// <summary>
    /// El clima sobre el mar (`clima.md` §10.5): [storm] crece las olas
    /// (lo mismo en [waves], para que flotar coincida) y [rain] 0..1.
    /// </summary>
    public void SetWeather(double storm, double rain = 0.0)
    {
        if (System.Math.Abs((storm - _storm)) > 0.002 || (_stage != SeaWaves.Stage))
        {
            _stage = SeaWaves.Stage;
            _storm = storm;
            _waves.Storm = storm;
            _pushWaves(_material, _waves);
        }
        _rain = rain;
        _material.Parameters.SetVec4("sea_weather", Vector4.Create(_storm, _rain, 0.0, 0.0));
    }
}
