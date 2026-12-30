// Traducido de features/energy/presentation/energy_view.dart.
#nullable disable
namespace Worldloom.Features.Energy.Presentation;


/// <summary>
/// Lo que se mueve de la energía (`energia_y_maquinas.md` §8): aspas,
/// rueda, barrena, hilos y sus cuentas de luz; y los peñascos de las vetas.
/// </summary>
public partial class EnergyView
{
    public const long MaxSegments = 1500;
    public const long PerLink = 12;
    /// <summary>Dorado con energía y pálido sin ella (hex sRGB).</summary>
    public const long _gold = 16761421;
    /// <summary>Dorado con energía y pálido sin ella (hex sRGB).</summary>
    public const long _pale = 10129272;
    /// <summary>Dorado con energía y pálido sin ella (hex sRGB).</summary>
    public const long _bead = 16773312;
    // ── Vetas ──────────────────────────────────────────────────────────
    public static readonly DartMap<long, Geometry> _rocks = new DartMap<long, Geometry>();
    public static readonly DartMap<(long, VeinKind), Geometry> _ores = new DartMap<(long, VeinKind), Geometry>();
    public static readonly DartMap<VeinKind, Material> _oreMats = new DartMap<VeinKind, Material>();
    public static readonly PhysicallyBasedMaterial _rockMat = D.Also(new PhysicallyBasedMaterial(), o1_ =>
    {
        o1_.VertexColorWeight = 1.0;
        o1_.MetallicFactor = 0.0;
        o1_.RoughnessFactor = 0.95;
    });
    public readonly global::Worldloom.Motor.Scene Scene;
    public readonly DartMap<EnergyPart, EnergyViewPool> _parts = new DartMap<EnergyPart, EnergyViewPool>();
    public PartBatch _threads;
    public PartBatch _beads;
    public readonly ParticleSystem Particles = new ParticleSystem();
    /// <summary>Tramos de hilo dibujados en este cuadro, y su tope.</summary>
    public long Segments = 0;
    public readonly DartList<Vector3> _pts = D.Build(new DartList<Vector3>(), l2_ =>
    {
        for (long i = 0; i <= PerLink; i++)
        {
            l2_.Add(new Vector3(default(Vector3.CtorZero)));
        }
    });

    public EnergyView(global::Worldloom.Motor.Scene scene)
    {
        this.Scene = scene;
        var lit = new PhysicallyBasedMaterial();
        lit.VertexColorWeight = 1.0;
        lit.MetallicFactor = 0.0;
        lit.RoughnessFactor = 0.9;
        foreach (var p in EnergyPart.Values)
        {
            _parts[p] = new EnergyViewPool(_geoOf(PieceMeshesLib.EnergyPartOf(p)), lit, shadow: true);
            Scene.Add(_parts[p].Node);
        }
        var (tube, bead) = GlowParts();
        _threads = tube;
        _beads = bead;
        var o3_ = Scene;
        o3_.Add(_threads.Node);
        o3_.Add(_beads.Node);
        o3_.Add(Particles.Root);
        Particles.Root.Layers = RenderLayers.Clouds;
        foreach (var c in Particles.Root.Children)
        {
            c.Layers = RenderLayers.Clouds;
        }
    }

    public static MeshGeometry _geoOf(MeshArraysOfMeshArrays m)
    {
        return MeshGeometry.FromArrays(positions: m.Positions, normals: m.Normals, colors: ((System.Func<float[]>)(() =>
        {
            float[] c = m.Colors.Sublist(0L);
            for (long i = 3; i < c.Length; i += 4L)
            {
                c[i] = (float)(1.0);
            }
            return c;
        }))(), indices: D.Wide(m.Indices), retainCpuData: false);
    }

    /// <summary>Tubos y cuentas de luz, sin agregar a la escena.</summary>
    public static (PartBatch, PartBatch) GlowParts()
    {
        var glow = new UnlitMaterial();
        glow.VertexColorWeight = 1.0;
        return (new PartBatch(Soft(PartMesh.Tube()), glow, shadow: false), new PartBatch(Soft(PartMesh.Ellipsoid(sides: 6L, rings: 4L)), glow, shadow: false));
    }

    public static MeshGeometry Soft(MeshArrays m)
    {
        return MeshGeometry.FromArrays(positions: m.Positions, normals: m.Normals, colors: m.Colors, indices: D.Wide(m.Indices), bounds: m.Bounds, retainCpuData: false);
    }

    public void Begin()
    {
        foreach (var p in _parts.Values)
        {
            p.Used = 0L;
        }
        Segments = 0L;
        _threads.Begin();
        _beads.Begin();
    }

    /// <summary>
    /// Una parte en [at] con sus ejes (derecha [r], arriba [u], frente [f]) y
    /// girada [spin] en su frente, agrandada [k].
    /// </summary>
    public void Part(EnergyPart p, Vector3 at, Vector3 r, Vector3 u, Vector3 f, double spin, double k)
    {
        if (k <= 0.001)
        {
            return;
        }
        double c = System.Math.Cos(spin);
        double s = System.Math.Sin(spin);
        var x = ((r * c) + (u * s));
        x.Scale(k);
        var y = ((u * c) - (r * s));
        y.Scale(k);
        var z = f * k;
        _parts[p].Put(Matrix4.Create(x.X, x.Y, x.Z, 0.0, y.X, y.Y, y.Z, 0.0, z.X, z.Y, z.Z, 0.0, at.X, at.Y, at.Z, 1.0));
    }

    /// <summary>
    /// Un hilo que cuelga de [a] a [b] y lleva [flow] (0–1) de energía; las
    /// cuentas corren de [a] a [b] según [phase] (u recorridas).
    /// </summary>
    public void Thread(Vector3 a, Vector3 b, Vector3 up, Vector3 eye, double flow, double phase, double sway = 0.0, bool tight = false)
    {
        if (Segments + PerLink > MaxSegments)
        {
            return;
        }
        Segments += PerLink;
        var d = b - a;
        double len = d.Length;
        if (len < 0.02)
        {
            return;
        }
        double sag = EnergyRules.SagOf(len, tight: tight);
        var side = d.Cross(up);
        if (side.Length2 > 1e-9)
        {
            side.Normalize();
        }
        Vector3 at(double t, Vector3 into = null)
        {
            double q = 4L * t * (1L - t);
            var o4_ = (into ?? new Vector3(default(Vector3.CtorZero)));
            o4_.SetFrom(a);
            o4_.AddScaled(d, t);
            o4_.AddScaled(up, (-sag) * q);
            o4_.AddScaled(side, sway * q);
            return o4_;
        }
        for (long i = 0; i <= PerLink; i++)
        {
            at((double)i / PerLink, _pts[i]);
        }
        long rgb = _mix(_pale, _gold, (flow <= 0L) ? 0.0 : 0.55 + 0.45 * flow);
        for (long i = 0; i < PerLink; i++)
        {
            var p = _pts[i];
            var q = _pts[i + 1];
            var over = (q - p);
            over.Scale(0.02);
            double w = System.Math.Max(0.0055, 0.0017 * p.DistanceTo(eye));
            _threads.Stretch(p - over, q + over, w, rgb);
        }
        if (flow <= 0.01)
        {
            return;
        }
        const double gap = 1.7;
        for (double s = D.Mod(phase, gap); s < len; s += gap)
        {
            double t = s / len;
            // Nacen y mueren suave en las puntas.
            double edge = D.Clamp((double)(System.Math.Min(s, len - s) / 0.4), 0.0, 1.0);
            var p = at(t);
            double far = p.DistanceTo(eye);
            if (far > 90L)
            {
                continue;
            }
            double r = System.Math.Max(0.016, 0.0024 * far) * (0.55 + 0.45 * flow) * edge;
            double h = 0.8 / len;
            var ahead = (at(System.Math.Min(1.0, t + h)) - p);
            ahead.Normalize();
            _beads.Stretch(p - (ahead * (r * 1.6)), p + (ahead * (r * 1.6)), r, _bead);
        }
    }

    /// <summary>
    /// El cristal de una máquina forzada (§5.1): late según [k] (0–1) y tres
    /// chispas le dan vueltas.
    /// </summary>
    public void Gem(Vector3 at, Vector3 side, Vector3 up, double clock, double k, double show)
    {
        double beat = 1L + (0.06 + 0.14 * k) * System.Math.Sin(clock * (3L + 4L * k));
        var p = at + (up * (0.02 * System.Math.Sin(clock * 1.7)));
        double r = 0.066 * show;
        double h = 0.15 * show;
        if (r < 0.002)
        {
            return;
        }
        var o5_ = _beads;
        o5_.Stretch(p - (up * h), p + (up * h), r, _mix(0x2f8fb0L, 0x46d4f2L, k));
        o5_.Stretch(p - (up * (h * 0.6)), p + (up * (h * 0.6)), r * 1.08 * beat, _mix(0x58a8c0L, 0xc8f8ffL, k));
        var f = side.Cross(up);
        for (long i = 0; i < 3; i++)
        {
            double a = clock * (1.2 + 3L * k) + ((i * 2 * System.Math.PI) / 3L);
            var q = p + (side * (0.15 * show * System.Math.Cos(a))) + (f * (0.15 * show * System.Math.Sin(a))) + (up * (0.05 * show * System.Math.Sin(a * 2L + i)));
            double s = 0.013 * show * (0.4 + 0.6 * k);
            _beads.Stretch(q - (up * s), q + (up * s), s, 0xc8f8ffL);
        }
    }

    /// <summary>
    /// El fuego de la caldera: cuatro lenguas que suben y se apagan, cada una
    /// a su paso.
    /// </summary>
    public void Fire(Vector3 at, Vector3 side, Vector3 up, double clock, double k, double scale)
    {
        for (long i = 0; i < 4; i++)
        {
            double t = D.Mod((clock * (1.5 + 0.23 * i) + i * 0.37), 1.0);
            double r = 0.075 * scale * k * (1L - t * 0.75) * System.Math.Min((double)1L, t * 8L);
            if (r < 0.002)
            {
                continue;
            }
            var p = at + (side * (scale * (0.075 * (i - 1.5) + 0.012 * System.Math.Sin(clock * 5L + i * 2)))) + (up * (scale * 0.14 * t));
            _beads.Stretch(p - (up * r), p + (up * (r * 1.7)), r, _mix(0xffa53aL, 0xe8400fL, t));
        }
    }

    public static long _mix(long a, long b, double t)
    {
        long ch(long s)
        {
            long x = (D.Shr(a, s)) & 255;
            long y = (D.Shr(b, s)) & 255;
            return D.Shl(D.Round((x + (y - x) * t)), s);
        }
        return (ch(16L) | ch(8L)) | ch(0L);
    }

    public void End(double dt, Vector3 camera)
    {
        foreach (var p in _parts.Values)
        {
            p.Finish();
        }
        _threads.End();
        _beads.End();
        Particles.Update(dt, camera);
    }

    /// <summary>El nodo de la veta [v], sin agregar a la escena.</summary>
    public static Node Vein(LivingVein v)
    {
        var up = v.Position.Normalized();
        var root = new Node(name: "veta");
        root.Position = v.Position;
        root.Rotation = Quaternion.FromTwoVectors(Vector3.Create(0.0, 1.0, 0.0), up) * Quaternion.AxisAngle(Vector3.Create(0.0, 1.0, 0.0), v.Yaw);
        var rock = (_rocks[v.Shape] ??= Soft(VeinMesh.Rock(v.Shape)));
        var ore = (_ores[(v.Shape, v.Kind)] ??= Soft(VeinMesh.Ore(v.Shape, v.Kind)));
        var mat = (_oreMats[v.Kind] ??= ((System.Func<PhysicallyBasedMaterial>)(() =>
        {
            var c = VeinMesh.ColorOf(v.Kind);
            double g = ((double)(v.Kind switch
            {
                var c6_ when c6_ == VeinKind.Cobre => 0.16,
                var c7_ when c7_ == VeinKind.Hierro => 0.12,
                var c8_ when c8_ == VeinKind.Carbon => 0.0,
                var c9_ when c9_ == VeinKind.Piedra => 0.05,
            }));
            var o10_ = new PhysicallyBasedMaterial();
            o10_.VertexColorWeight = 1.0;
            o10_.MetallicFactor = (v.Kind == VeinKind.Carbon) ? 0.0 : 0.35;
            o10_.RoughnessFactor = (v.Kind == VeinKind.Carbon) ? 0.25 : 0.4;
            o10_.EmissiveFactor = Vector4.Create(c.X * g, c.Y * g, c.Z * g, 1.0);
            return o10_;
        }))());
        root.Add(new Node(mesh: new Mesh(rock, _rockMat)));
        root.Add(new Node(mesh: new Mesh(ore, mat)));
        return root;
    }

    public void Dispose()
    {
        foreach (var p in _parts.Values)
        {
            Scene.Remove(p.Node);
        }
        var o11_ = Scene;
        o11_.Remove(_threads.Node);
        o11_.Remove(_beads.Node);
        o11_.Remove(Particles.Root);
    }
}

/// <summary>Una tanda de una misma malla: crece y las que sobran se achican a cero.</summary>
public partial class EnergyViewPool
{
    public static readonly Vector4 _white = Vector4.Create(1.0, 1.0, 1.0, 1.0);
    public readonly InstancedMesh Mesh;
    public global::Worldloom.Motor.Node Node;
    public long Used = 0;
    public long _count = 0;

    public EnergyViewPool(MeshGeometry geo, Material mat, bool shadow)
    {
        this.Mesh = new InstancedMesh(geometry: geo, material: mat);
        var o12_ = new global::Worldloom.Motor.Node(name: "energia");
        o12_.AddComponent(new InstancedMeshComponent(Mesh));
        o12_.ShadowCastingMode = shadow ? ShadowCastingMode.On : ShadowCastingMode.Off;
        o12_.Visible = false;
        Node = o12_;
    }

    public void Put(Matrix4 m)
    {
        if (Used >= _count)
        {
            Mesh.AddInstance(m, color: _white);
            _count++;
        }
        else
        {
            Mesh.SetInstanceTransform(Used, m);
        }
        Used++;
    }

    public void Finish()
    {
        while (_count > Used)
        {
            Mesh.RemoveInstanceAt((--_count));
        }
        Node.Visible = _count > 0;
    }
}
