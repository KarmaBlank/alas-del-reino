// Traducido de features/belts/presentation/belts_view.dart.
#nullable disable
namespace Worldloom.Features.Belts.Presentation;


/// <summary>
/// Dónde está un tramo y su marco: [f] hacia donde lleva, [r] a la derecha,
/// [n] hacia arriba de la banda. [legs]: (a cuánto del comienzo, cuánto baja).
/// </summary>
public partial class BeltRun
{
    public readonly Vector3 P;
    public readonly Vector3 Q;
    public readonly Vector3 Up;
    public readonly Vector3 F;
    public Vector3 R;
    public Vector3 N;
    public readonly double Length;
    public DartList<(double, double)> Legs = new DartList<(double, double)>();

    public BeltRun(Vector3 p, Vector3 q, Vector3 up)
    {
        this.P = p;
        this.Q = q;
        this.Up = up;
        this.Length = p.DistanceTo(q);
        this.F = D.Also((q - p), o1_ => { o1_.Normalize(); });
        var o2_ = Up.Cross(F);
        o2_.Normalize();
        R = o2_;
        N = F.Cross(R);
    }

    public Vector3 At(double s, double over = 0.0)
    {
        return Vector3.Create(P.X + F.X * s + N.X * over, P.Y + F.Y * s + N.Y * over, P.Z + F.Z * s + N.Z * over);
    }
}

/// <summary>
/// Las cintas y su carga (`cintas.md` §7), por tandas: una de cajas para
/// bandas, barandas, patas y listones, y una por cosa que viaja.
/// </summary>
public partial class BeltsView
{
    public static readonly Material _lit = D.Also(new PhysicallyBasedMaterial(), o3_ =>
    {
        o3_.VertexColorWeight = 1.0;
        o3_.MetallicFactor = 0.0;
        o3_.RoughnessFactor = 0.9;
    });
    public const double SlatRange = 22.0;
    public const double CargoRange = 70.0;
    public const long MaxThings = 500;
    public const double SlatGap = 0.5;
    public const double ItemScale = 2.3;
    public static readonly Vector4 _cloth = _rgb(0x8c3a34L);
    public static readonly Vector4 _gold = _rgb(0xc4934aL);
    public static readonly Vector4 _wood = _rgb(0x8a6440L);
    public static readonly Vector4 _dark = _rgb(0x6b4c30L);
    public static readonly Matrix4 _m = Matrix4.Identity();
    public static readonly Vector4 _white = Vector4.Create(1.0, 1.0, 1.0, 1.0);
    public readonly global::Worldloom.Motor.Scene Scene;
    /// <summary>Lo que se mueve (listones y la punta en la mano) y lo quieto.</summary>
    public Pool _boxes;
    /// <summary>Lo que se mueve (listones y la punta en la mano) y lo quieto.</summary>
    public Pool _fixed;
    public readonly DartMap<string, Pool> _cargo = new DartMap<string, Pool>();
    public readonly DartMap<string, double> _lift = new DartMap<string, double>();
    public long _things = 0;
    public string _lastItem;
    public Vector3 _lastF;
    public Pool _pool;
    public double _lifted = 0.0;
    public Vector3 _x = new Vector3(default(Vector3.CtorZero));
    public Vector3 _z = new Vector3(default(Vector3.CtorZero));

    public BeltsView(global::Worldloom.Motor.Scene scene)
    {
        this.Scene = scene;
        _boxes = new Pool(_unitBox(), _lit);
        _fixed = new Pool(_unitBox(), _lit);
        var o4_ = Scene;
        o4_.Add(_boxes.Node);
        o4_.Add(_fixed.Node);
    }

    public static Vector4 _rgb(long c)
    {
        return Vector4.Create(_lin((D.Shr(c, 16)) & 255), _lin((D.Shr(c, 8)) & 255), _lin(c & 255), 1.0);
    }

    /// <summary>De sRGB a luz lineal: la malla se pinta en lineal.</summary>
    public static double _lin(long v)
    {
        return D.Pow((double)v / 255, 2.2);
    }

    /// <summary>Un cubo de lado 1 al centro, blanco: el color lo pone cada pieza.</summary>
    public static MeshGeometry _unitBox()
    {
        DartList<double> pos = new DartList<double>();
        DartList<double> nor = new DartList<double>();
        DartList<long> idx = new DartList<long>();
        for (long axis = 0; axis < 3; axis++)
        {
            foreach (double s in DartList<double>.Unmodifiable(new double[] { -1.0, 1.0 }))
            {
                var n = new Vector3(default(Vector3.CtorZero));
                n[axis] = s;
                var u = new Vector3(default(Vector3.CtorZero));
                u[D.Mod((axis + 1), 3)] = 1.0;
                var v = n.Cross(u);
                long o = D.DivInt(pos.Length, 3);
                foreach (var it5_ in DartList<(long, long)>.Unmodifiable(new (long, long)[] { (-1L, -1L), (1L, -1L), (1L, 1L), (-1L, 1L) }))
                {
                    long a = it5_.Item1;
                    long b = it5_.Item2;
                    var p = (n + (u * (double)a) + (v * (double)b)) * 0.5;
                    pos.AddAll(DartList<double>.Of(new double[] { p.X, p.Y, p.Z }));
                    nor.AddAll(DartList<double>.Of(new double[] { n.X, n.Y, n.Z }));
                }
                idx.AddAll(DartList<long>.Of(new long[] { o, o + 1, o + 2, o, o + 2, o + 3 }));
            }
        }
        return MeshGeometry.FromArrays(positions: DartTyped.Float32ListFromList(pos), normals: DartTyped.Float32ListFromList(nor), colors: D.Also(new float[(D.DivInt(pos.Length, 3)) * 4], o6_ => { o6_.FillRange(0L, (D.DivInt(pos.Length, 3)) * 4, 1.0); }), indices: D.Wide(DartTyped.Uint16ListFromList(idx)), retainCpuData: false);
    }

    /// <summary>Con [fresh] se rearma también lo quieto ([frame]).</summary>
    public void Begin(bool fresh)
    {
        _things = 0L;
        if (fresh)
        {
            _fixed.Used = 0L;
        }
        _boxes.Used = 0L;
        foreach (var p in _cargo.Values)
        {
            p.Used = 0L;
        }
    }

    public void _put(Pool pool, Vector3 at, Vector3 x, Vector3 y, Vector3 z, double sx, double sy, double sz, Vector4 color)
    {
        _m.SetValues(x.X * sx, x.Y * sx, x.Z * sx, 0.0, y.X * sy, y.Y * sy, y.Z * sy, 0.0, z.X * sz, z.Y * sz, z.Z * sz, 0.0, at.X, at.Y, at.Z, 1.0);
        pool.Put(_m, color);
    }

    public static double _smooth(double x)
    {
        double t = D.Clamp((double)x, 0.0, 1.0);
        return t * t * (3L - 2L * t);
    }

    /// <summary>La banda de [run], sus barandas y patas.</summary>
    public void Frame(BeltRun run, Vector3 eye, bool held = false)
    {
        double far = _distance(run, eye);
        if (far > PieceRecords.FadeOutEnd)
        {
            return;
        }
        Pool pool = held ? _boxes : _fixed;
        double k = _smooth((PieceRecords.FadeOutEnd - far) / (PieceRecords.FadeOutEnd - PieceRecords.FadeOutStart));
        var mid = run.At(run.Length / 2L);
        double len = run.Length;
        void bar(double side, double over, double w, double h, Vector4 c, double more = 0.0)
        {
            _put(pool, mid + (run.R * (side * k)) + (run.N * over), run.R, run.N, run.F, w * k, h * k, len + more, c);
        }
        bar(0.0, 0.0, 0.25, 0.012, _cloth);
        foreach (double s in DartList<double>.Unmodifiable(new double[] { -1.0, 1.0 }))
        {
            if (far < 90L)
            {
                bar(0.105 * s, 0.0065, 0.018, 0.004, _gold);
            }
            bar(0.138 * s, 0.002, 0.026, 0.036, _wood, 0.03);
        }
        foreach (var it7_ in run.Legs)
        {
            double s = it7_.Item1;
            double drop = it7_.Item2;
            var at = run.At(s);
            foreach (double side in DartList<double>.Unmodifiable(new double[] { -1.0, 1.0 }))
            {
                _put(pool, at + (run.R * (0.13 * side * k)) - (run.Up * (drop / 2L)), run.R, run.Up, run.R.Cross(run.Up), 0.028 * k, drop, 0.028 * k, _dark);
            }
        }
    }

    /// <summary>Los listones de [run], corridos [phase] u.</summary>
    public void Slats(BeltRun run, Vector3 eye, double phase)
    {
        double show = _smooth((SlatRange - _distance(run, eye)) / 6L);
        if (show <= 0L)
        {
            return;
        }
        for (double s = D.Mod(phase, SlatGap); s < run.Length; s += SlatGap)
        {
            // Nacen y mueren en las puntas, donde la banda da la vuelta.
            double edge = _smooth(System.Math.Min(s, run.Length - s) / 0.1);
            _put(_boxes, run.At(s, 0.009), run.R, run.N, run.F, 0.19, 0.007 * show * edge, 0.03 * show * edge, _dark);
        }
    }

    public static double _distance(BeltRun run, Vector3 eye)
    {
        double s = D.Clamp((double)(eye - run.P).Dot(run.F), 0.0, run.Length);
        return run.At(s).DistanceTo(eye);
    }

    /// <summary>Una cosa que viaja a [s] u del comienzo.</summary>
    public void Ride(BeltRun run, string item, double s, Vector3 eye)
    {
        var at = run.At(s, 0.012);
        // Sale del cofre creciendo.
        Thing(item, at, run.N, run.F, _smooth(0.25 + (s / 0.25)), eye);
    }

    public void Thing(string item, Vector3 at, Vector3 up, Vector3 f, double k, Vector3 eye)
    {
        if (_things >= MaxThings)
        {
            return;
        }
        double show = k * _smooth((CargoRange - at.DistanceTo(eye)) / 12L);
        if (show <= 0.01)
        {
            return;
        }
        _things++;
        // Lo mismo en el mismo tramo va igual girado: se calcula una vez.
        if ((item != _lastItem) || (!D.Identical(f, _lastF)))
        {
            _lastItem = item;
            _lastF = f;
            _pool = (_cargo[item] ??= ((System.Func<Pool>)(() =>
            {
                var p = new Pool(EnergyView.Soft(ResourceMeshes.Item(item)), _lit);
                Scene.Add(p.Node);
                return p;
            }))());
            _lifted = _lift.PutIfAbsent(item, () => System.Math.Max(0.0, -ResourceMeshes.Item(item).Bounds.Min.Y));
            double a = (D.Mod(D.Hash(item), 7)) * 0.18 - 0.5;
            _z = (f * System.Math.Cos(a)) + (up.Cross(f) * System.Math.Sin(a));
            _x = up.Cross(_z);
        }
        double s = ItemScale * show;
        at.AddScaled(up, _lifted * s);
        _put(_pool, at, _x, up, _z, s, s, s, _white);
    }

    public void End()
    {
        _boxes.Finish();
        _fixed.Finish();
        foreach (var p in _cargo.Values)
        {
            p.Finish();
        }
    }

    public void Dispose()
    {
        var o8_ = Scene;
        o8_.Remove(_boxes.Node);
        o8_.Remove(_fixed.Node);
        foreach (var p in _cargo.Values)
        {
            Scene.Remove(p.Node);
        }
    }

    /// <summary>Lo que se dibuja, para las pruebas.</summary>
    public long Things
    {
        get => _things;
    }

    public long Boxes
    {
        get => _boxes.Used + _fixed.Used;
    }
}

/// <summary>Una tanda de la misma malla. Lo que no cambió no se vuelve a subir.</summary>
public partial class Pool
{
    public readonly InstancedMesh Mesh;
    public global::Worldloom.Motor.Node Node;
    public long Used = 0;
    public long _count = 0;
    public readonly DartList<Vector4> _colors = new DartList<Vector4>();
    public float[] _last = new float[16L * 64L];

    public Pool(MeshGeometry geo, Material mat)
    {
        this.Mesh = new InstancedMesh(geometry: geo, material: mat);
        var o9_ = new global::Worldloom.Motor.Node(name: "cintas");
        o9_.AddComponent(new InstancedMeshComponent(Mesh));
        o9_.ShadowCastingMode = ShadowCastingMode.On;
        o9_.Visible = false;
        Node = o9_;
    }

    public void Put(Matrix4 m, Vector4 color)
    {
        long i = Used++;
        long o = i * 16;
        float[] src = m.Storage;
        if (i >= _count)
        {
            if (_last.Length < o + 16)
            {
                var o10_ = new float[_last.Length * 2];
                o10_.SetRange(0L, _last.Length, _last);
                _last = o10_;
            }
            _last.SetRange(o, o + 16, src);
            Mesh.AddInstance(m, color: color);
            _colors.Add(color);
            _count++;
            return;
        }
        for (long j = 0; j < 16; j++)
        {
            if ((double)_last[o + j] == (double)src[j])
            {
                continue;
            }
            _last.SetRange(o, o + 16, src);
            Mesh.SetInstanceTransform(i, m);
            break;
        }
        if (!D.Identical(_colors[i], color))
        {
            _colors[i] = color;
            Mesh.SetInstanceColor(i, color);
        }
    }

    public void Finish()
    {
        while (_count > Used)
        {
            _colors.RemoveLast();
            Mesh.RemoveInstanceAt((--_count));
        }
        Node.Visible = _count > 0;
    }
}
