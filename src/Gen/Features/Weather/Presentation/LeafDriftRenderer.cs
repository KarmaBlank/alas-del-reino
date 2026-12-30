// Traducido de features/weather/presentation/leaf_drift_renderer.dart.
#nullable disable
namespace Worldloom.Features.Weather.Presentation;


/// <summary>
/// El planeta como mundo de las hojas: suelo y agua del vuelo. La
/// corriente es cero hasta que Granja exponga la suya (`clima.md` §11.6).
/// </summary>
public partial class PlanetLeafWorld : LeafWorld
{
    /// <summary>La corriente del agua en un punto (u/s); null: quieta.</summary>
    public static System.Func<Vector3, Vector3> Current;
    public readonly PlanetFlightWorld World;

    public PlanetLeafWorld(PlanetFlightWorld world)
    {
        this.World = world;
    }

    public double SurfaceRadius(Vector3 dir)
    {
        return World.SurfaceRadius(dir);
    }

    public bool IsWater(Vector3 dir)
    {
        return World.IsWater(dir);
    }

    public Vector3 CurrentAt(Vector3 p)
    {
        return (Current is { } t1_ ? t1_(p) : default(Vector3)) ?? new Vector3(default(Vector3.CtorZero));
    }
}

/// <summary>
/// Dibuja las hojas y briznas de [LeafDrift] (`clima.md` §11.6): una sola
/// malla instanciada sin luz (una hojita de dos caras), con el color
/// apagado de noche. Los árboles cercanos salen del mismo reparto que la
/// escenografía, una vez por segundo.
/// </summary>
public partial class LeafDriftRenderer
{
    /// <summary>`--sin-hojas`: apagadas (para comparar).</summary>
    public static bool Enabled = true;
    /// <summary>Hasta dónde se buscan árboles (u) y cuántos como mucho.</summary>
    public const double TreeRange = 9.0;
    /// <summary>Hasta dónde se buscan árboles (u) y cuántos como mucho.</summary>
    public const long MaxTrees = 24;
    public static readonly Matrix4 _zero = new Matrix4(default(Matrix4.CtorZero));
    /// <summary>Colores de hoja (verde, amarillo, naranja) y de brizna.</summary>
    public static readonly DartList<Vector3> _tints = DartList<Vector3>.Of(new Vector3[]
    {
        Vector3.Create(0.34, 0.55, 0.2),
        Vector3.Create(0.78, 0.68, 0.22),
        Vector3.Create(0.8, 0.42, 0.16),
    });
    public static readonly Vector3 _grass = Vector3.Create(0.45, 0.66, 0.26);
    public readonly PlanetFlightWorld World;
    public readonly LeafDrift Drift;
    public readonly PlanetLeafWorld _leafWorld;
    public readonly SceneryTreeSource _trees;
    public readonly Node Root = new Node(name: "hojas");
    public InstancedMesh _mesh;
    private UnlitMaterial _matLate;
    private bool _matLateSet;
    public UnlitMaterial _mat
    {
        get
        {
            if (!_matLateSet) { _matLate = D.Also(new UnlitMaterial(), o2_ =>
            {
                o2_.AlphaMode = AlphaMode.Blend;
                o2_.BaseColorFactor = Vector4.Create(1.0, 1.0, 1.0, 1.0);
            }); _matLateSet = true; }
            return _matLate;
        }
        set { _matLate = value; _matLateSet = true; }
    }
    public readonly Matrix4 _m = Matrix4.Identity();
    public readonly Vector4 _c = new Vector4(default(Vector4.CtorZero));
    public readonly Quaternion _q = Quaternion.Identity();
    public readonly Vector3 _s = new Vector3(default(Vector3.CtorZero));
    public DartList<LeafSource> _sources = new DartList<LeafSource>();
    public double _treeClock = 1e9;

    public LeafDriftRenderer(PlanetFlightWorld world, long capacity = 128)
    {
        this.World = world;
        this.Drift = new LeafDrift(capacity: capacity);
        this._leafWorld = new PlanetLeafWorld(world);
        this._trees = new SceneryTreeSource(world.Sampler);
        _mesh = new InstancedMesh(geometry: _leafGeo(), material: _mat);
        for (long i = 0; i < capacity; i++)
        {
            _mesh.AddInstance(_zero, color: new Vector4(default(Vector4.CtorZero)));
        }
        Root.Add(D.Also(new Node(name: "hojas-instancias"), o3_ =>
        {
            o3_.AddComponent(new InstancedMeshComponent(_mesh));
            o3_.ShadowCastingMode = ShadowCastingMode.Off;
            o3_.Layers = CampViewLib.NoReflection;
        }));
    }

    /// <summary>Calidad (`render_quality.md`): menos hojas en Baja.</summary>
    public bool Low
    {
        set
        {
            var o4_ = Drift;
            o4_.MaxActive = @value ? 48L : Drift.Capacity;
            o4_.MaxResting = @value ? 24L : 56L;
            o4_.MaxAir = @value ? 16L : 28L;
            o4_.MaxBlades = @value ? 4L : 8L;
        }
    }

    /// <summary>
    /// Avanza y dibuja. [wind] el viento del clima en la cámara y [gustAt]
    /// la ráfaga en un punto; [light] 0..1 cuánto las alumbra (de noche
    /// casi nada).
    /// </summary>
    public void Update(double dt, Vector3 camera, WindSample wind, System.Func<Vector3, double> gustAt, double light, bool visible = true)
    {
        if ((!Enabled) || (!visible))
        {
            if (Root.Visible)
            {
                Root.Visible = false;
            }
            return;
        }
        Root.Visible = true;
        _treeClock += dt;
        if (_treeClock > 1L)
        {
            _treeClock = 0.0;
            _sources = _near(camera);
        }
        Drift.Update(dt, camera: camera, world: _leafWorld, sources: _sources, wind: wind, gustAt: gustAt);
        _draw(light);
    }

    public DartList<LeafSource> _near(Vector3 camera)
    {
        DartList<ResourceNode> list = new DartList<ResourceNode>();
        foreach (var n in _trees.Near(camera, TreeRange))
        {
            if ((n.Kind == NodeKind.Tree) || (n.Kind == NodeKind.Bush))
            {
                list.Add(n);
            }
        }
        if (list.Length > MaxTrees)
        {
            list.Sort((ResourceNode a, ResourceNode b) => D.Compare(a.Base.DistanceToSquared(camera), b.Base.DistanceToSquared(camera)));
            list.RemoveRange(MaxTrees, list.Length);
        }
        return D.Build(new DartList<LeafSource>(), l5_ =>
        {
            foreach (var n in list)
            {
                l5_.Add(new LeafSource(n.Base, n.Up, n.Height, bush: n.Kind == NodeKind.Bush));
            }
        });
    }

    public void _draw(double light)
    {
        double shade = 0.22 + 0.78 * light;
        for (long i = 0; i < Drift.Capacity; i++)
        {
            var l = Drift.Leaves[i];
            double a = l.Alpha;
            if (a <= 0.002)
            {
                _mesh.SetInstanceTransform(i, _zero);
                continue;
            }
            var up = l.Pos.Normalized();
            if (l.Mode == LeafMode.Air)
            {
                _q.SetAxisAngle(l.Axis, l.Spin);
            }
            else
            {
                // Acostada en el suelo o el agua, girada sobre su arriba.
                var lay = Quaternion.FromTwoVectors(Vector3.Create(0.0, 0.0, 1.0), up);
                var o6_ = _q;
                o6_.SetAxisAngle(up, l.Spin);
                o6_.SetFrom(_q * lay);
            }
            if (l.Grass)
            {
                _s.SetValues(0.0035, 0.022, 1.0);
            }
            else
            {
                _s.SetValues(0.011, 0.014, 1.0);
            }
            _m.SetFromTranslationRotationScale(l.Pos, _q, _s);
            _mesh.SetInstanceTransform(i, _m);
            Vector3 col = l.Grass ? _grass : _tints[l.Tint];
            // Más oscura en el suelo (a la sombra del pasto) y en el agua.
            double k = shade * ((l.Mode == LeafMode.Air) ? 1.0 : 0.85);
            _mesh.SetInstanceColor(i, D.Also(_c, o7_ => { o7_.SetValues(col.X * k, col.Y * k, col.Z * k, a); }));
        }
    }

    /// <summary>
    /// Una hojita en el plano XY: rombo alargado (punta arriba), las dos
    /// caras.
    /// </summary>
    public static MeshGeometry _leafGeo()
    {
        var pts = DartList<double>.Unmodifiable(new double[] { 0.0, 0.5, 0.0, -0.5, 0.0, 0.0, 0.0, -0.5, 0.0, 0.5, 0.0, 0.0 });
        var pos = D.Build(new DartList<double>(), l8_ =>
        {
            l8_.AddAll(pts);
            l8_.AddAll(pts);
        });
        var nor = D.Build(new DartList<double>(), l9_ =>
        {
            for (long i = 0; i < 4; i++)
            {
                l9_.AddAll(DartList<double>.Of(new double[] { 0.0, 0.0, 1.0 }));
            }
            for (long i = 0; i < 4; i++)
            {
                l9_.AddAll(DartList<double>.Of(new double[] { 0.0, 0.0, -1.0 }));
            }
        });
        var col = D.Build(new DartList<double>(), l10_ =>
        {
            for (long i = 0; i < 8; i++)
            {
                l10_.AddAll(DartList<double>.Of(new double[] { 1.0, 1.0, 1.0, 1.0 }));
            }
        });
        return MeshGeometry.FromArrays(positions: DartTyped.Float32ListFromList(pos), normals: DartTyped.Float32ListFromList(nor), colors: DartTyped.Float32ListFromList(col), indices: DartList<long>.Unmodifiable(new long[] { 0L, 1L, 2L, 0L, 2L, 3L, 4L, 6L, 5L, 4L, 7L, 6L }), bounds: new Aabb3(default(Aabb3.CtorMinMax), Vector3.Create(-0.5, -0.5, -0.05), Vector3.Create(0.5, 0.5, 0.05)), retainCpuData: false);
    }

    /// <summary>Para las fotos: cuántas vuelan, en el suelo y en el agua.</summary>
    public string Census
    {
        get
        {
            long air = 0;
            long ground = 0;
            long water = 0;
            foreach (var l in Drift.Leaves)
            {
                switch (l.Mode)
                {
                    case var c11_ when c11_ == LeafMode.Air:
                        air++;
                        break;
                    case var c12_ when c12_ == LeafMode.Ground:
                        ground++;
                        break;
                    case var c13_ when c13_ == LeafMode.Water:
                        water++;
                        break;
                    case var c14_ when c14_ == LeafMode.Off:
                        break;
                    default: throw new DartStateError("switch");
                }
            }
            return $"{air} en el aire, {ground} en el suelo, {water} en el agua";
        }
    }
}
