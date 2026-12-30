// Traducido de features/farm/presentation/farm_crafting.dart.
#nullable disable
namespace Worldloom.Features.Farm.Presentation;


/// <summary>
/// Lo que se ve de las ayudantes que fabrican (`granja.md` §9.7): adónde
/// caminan (la pieza que dice [CraftCrew], como punto del mundo), el
/// bulto y el cartelito. Los paseos los mueven `StableWalkers` y
/// `FarmHandsView`.
/// </summary>
public partial class FarmCrafting
{
    public readonly global::Worldloom.Motor.Scene Scene;
    public readonly System.Func<BuildState> Build;
    /// <summary>Los viajes (sin motor gráfico).</summary>
    public readonly CraftCrew Crew = new CraftCrew();
    public readonly Node _root = new Node(name: "granja-fabricar");
    public InstancedMesh _bundles;
    public double _t = 0.0;
    // ── El bulto ────────────────────────────────────────────────────
    public readonly DartList<Matrix4> _mats = new DartList<Matrix4>();
    public readonly DartList<string> _order = new DartList<string>();

    public FarmCrafting(global::Worldloom.Motor.Scene scene, System.Func<BuildState> build)
    {
        this.Scene = scene;
        this.Build = build;
        _bundles = new InstancedMesh(geometry: MeshGeometry.FromMeshData(_cube()), material: D.Also(new PhysicallyBasedMaterial(), o1_ =>
        {
            o1_.BaseColorFactor = Vector4.Create(1.0, 1.0, 1.0, 1.0);
            o1_.VertexColorWeight = 1.0;
            o1_.RoughnessFactor = 0.9;
        }), cullInstances: true);
        _root.Add(D.Also(new Node(name: "bultos"), o2_ =>
        {
            o2_.AddComponent(new InstancedMeshComponent(_bundles));
            o2_.ShadowCastingMode = ShadowCastingMode.Off;
            o2_.Layers = RenderLayers.Clouds;
        }));
        Scene.Add(_root);
    }

    /// <summary>Adónde va [who] (ver [CraftCrew.target]), como punto del mundo.</summary>
    public Vector3 Point(string who, string name, long seed, long @base, DartSet<FarmJob> jobs, bool mine)
    {
        Crew.Chests = (long b) => D.Build(new DartList<long>(), l3_ =>
        {
            foreach (var it4_ in Build().ChestsOf(b))
            {
                long id = it4_.Item1;
                l3_.Add(id);
            }
        });
        return _pieceAt(Crew.Target(who, name, seed, @base, jobs, mine: mine));
    }

    /// <summary>Cada cuadro: el reloj de los viajes y los bultos de [shown].</summary>
    public void Update(double dt, IEnumerable<(Vector3 At, string Who)> shown)
    {
        _t += dt;
        Crew.Tick(dt);
        _draw(shown);
    }

    /// <summary>Los cartelitos (≤ 10 u de [camera], tope 6): «Lila · Lingote».</summary>
    public DartList<(Vector3 At, double Far, string Name)> Tags(IEnumerable<(Vector3 At, string Who)> shown, Vector3 camera)
    {
        DartList<(double D, (Vector3 At, double Far, string Name) Tag)> @out = new DartList<(double D, (Vector3 At, double Far, string Name) Tag)>();
        foreach ((Vector3 At, string Who) s in shown)
        {
            var t = Crew.TripOf(s.Who);
            if (t is null)
            {
                continue;
            }
            double d = s.At.DistanceTo(camera);
            if (d > CraftTrips.LabelReach)
            {
                continue;
            }
            @out.Add((D: d, Tag: (At: s.At + (s.At.Normalized() * 0.32), Far: CraftTrips.LabelReach, Name: t.Label)));
        }
        @out.Sort(((double D, (Vector3 At, double Far, string Name) Tag) a, (double D, (Vector3 At, double Far, string Name) Tag) b) => D.Compare(a.D, b.D));
        return D.Build(new DartList<(Vector3 At, double Far, string Name)>(), l5_ =>
        {
            foreach ((double D, (Vector3 At, double Far, string Name) Tag) o in @out.Take(CraftTrips.MaxLabels))
            {
                l5_.Add(o.Tag);
            }
        });
    }

    public void Dispose()
    {
        if (_root.Parent is { } t6_) t6_.Remove(_root);
    }

    public Vector3 _pieceAt(long? id)
    {
        var b = Build();
        PieceRecord p = (id is null) ? (PieceRecord)(null) : (PieceRecord)(b.Pieces[id.Value]);
        BuildBase @base = (p is null) ? (BuildBase)(null) : (BuildBase)(b.Bases[p.Base]);
        if ((p is null) || (@base is null))
        {
            return null;
        }
        // Delante de la pieza, del lado del centro de la base.
        var at = @base.Frame.ToWorld(p.X, p.Z, p.H);
        var toCenter = @base.Center - at;
        toCenter.AddScaled(at.Normalized(), -toCenter.Dot(at.Normalized()));
        if (toCenter.Length2 > 1e-8)
        {
            at.AddScaled(toCenter.Normalized(), 0.35);
        }
        return at;
    }

    public static Vector3 _color(CraftStation k)
    {
        return ((Vector3)(k switch
        {
            var c7_ when c7_ == CraftStation.Kiln => Vector3.Create(0.36, 0.30, 0.26),
            var c8_ when c8_ == CraftStation.Anvil => Vector3.Create(0.42, 0.45, 0.50),
            var c9_ when c9_ == CraftStation.Loom => Vector3.Create(0.80, 0.76, 0.66),
            var c10_ when c10_ == CraftStation.Bench => Vector3.Create(0.45, 0.28, 0.14),
            var c11_ when c11_ == CraftStation.Woodpile => Vector3.Create(0.52, 0.34, 0.18),
        }));
    }

    public void _draw(IEnumerable<(Vector3 At, string Who)> shown)
    {
        var want = D.Build(new DartList<(Vector3 At, CraftStation K, string Who)>(), l12_ =>
        {
            foreach ((Vector3 At, string Who) s in shown)
            {
                if (Crew.TripOf(s.Who) is var s13_ && s13_ is { } t14_ && t14_ is var t && t.Carrying)
                {
                    l12_.Add((At: s.At, K: t.Kind, Who: s.Who));
                }
            }
        });
        var ids = D.Build(new DartList<string>(), l15_ =>
        {
            foreach ((Vector3 At, CraftStation K, string Who) w in want)
            {
                l15_.Add($"{w.Who}:{w.K.Index}");
            }
        });
        if (!_same(ids))
        {
            var o16_ = _order;
            o16_.Clear();
            o16_.AddAll(ids);
            _bundles.ClearInstances();
            foreach ((Vector3 At, CraftStation K, string Who) w in want)
            {
                var c = _color(w.K);
                _bundles.AddInstance(new Matrix4(default(Matrix4.CtorZero)), color: Vector4.Create(c.X, c.Y, c.Z, 1.0));
            }
            while (_mats.Length < want.Length)
            {
                _mats.Add(new Matrix4(default(Matrix4.CtorZero)));
            }
        }
        if (want.IsEmpty)
        {
            return;
        }
        for (long i = 0; i < want.Length; i++)
        {
            var up = want[i].At.Normalized();
            // Sobre el lomo o en los brazos: un poco arriba del centro.
            var at = want[i].At + (up * 0.16);
            Vector3 @ref = (System.Math.Abs(up.Y) < 0.9) ? Vector3.Create(0.0, 1.0, 0.0) : Vector3.Create(1.0, 0.0, 0.0);
            var e = up.Cross(@ref);
            e.Normalize();
            var n = up.Cross(e);
            n.Normalize();
            double s = 0.05 + 0.006 * System.Math.Sin(_t * 3L + i);
            float[] st = _mats[i].Storage;
            st[0] = (float)(e.X * s);
            st[1] = (float)(e.Y * s);
            st[2] = (float)(e.Z * s);
            st[3] = (float)(0.0);
            st[4] = (float)(up.X * s * 0.8);
            st[5] = (float)(up.Y * s * 0.8);
            st[6] = (float)(up.Z * s * 0.8);
            st[7] = (float)(0.0);
            st[8] = (float)(n.X * s);
            st[9] = (float)(n.Y * s);
            st[10] = (float)(n.Z * s);
            st[11] = (float)(0.0);
            st[12] = (float)(at.X);
            st[13] = (float)(at.Y);
            st[14] = (float)(at.Z);
            st[15] = (float)(1.0);
        }
        _bundles.UpdateInstanceTransforms((DartList<Matrix4> @out) =>
        {
            for (long i = 0; i < @out.Length && i < _mats.Length; i++)
            {
                @out[i].SetFrom(_mats[i]);
            }
        }, recomputeWinding: false);
    }

    public bool _same(DartList<string> ids)
    {
        if (ids.Length != _order.Length)
        {
            return false;
        }
        for (long i = 0; i < ids.Length; i++)
        {
            if (ids[i] != _order[i])
            {
                return false;
            }
        }
        return true;
    }

    /// <summary>Un cubito de lado 1 centrado, con normales por cara.</summary>
    public static MeshData _cube()
    {
        DartList<double> pos = new DartList<double>();
        DartList<double> nor = new DartList<double>();
        DartList<double> col = new DartList<double>();
        DartList<double> uv = new DartList<double>();
        DartList<long> idx = new DartList<long>();
        var faces = DartList<DartList<long>>.Unmodifiable(new DartList<long>[]
        {
            DartList<long>.Unmodifiable(new long[] { 1L, 0L, 0L }),
            DartList<long>.Unmodifiable(new long[] { -1L, 0L, 0L }),
            DartList<long>.Unmodifiable(new long[] { 0L, 1L, 0L }),
            DartList<long>.Unmodifiable(new long[] { 0L, -1L, 0L }),
            DartList<long>.Unmodifiable(new long[] { 0L, 0L, 1L }),
            DartList<long>.Unmodifiable(new long[] { 0L, 0L, -1L }),
        });
        foreach (var f in faces)
        {
            var n = Vector3.Create((double)f[0], (double)f[1], (double)f[2]);
            Vector3 a = (System.Math.Abs(n.X) > 0.5) ? Vector3.Create(0.0, 1.0, 0.0) : Vector3.Create(1.0, 0.0, 0.0);
            var b = n.Cross(a);
            long @base = D.DivInt(pos.Length, 3);
            foreach (var it17_ in DartList<(long, long)>.Unmodifiable(new (long, long)[] { (-1L, -1L), (1L, -1L), (1L, 1L), (-1L, 1L) }))
            {
                long sa = it17_.Item1;
                long sb = it17_.Item2;
                var p = (n * 0.5) + (a * (0.5 * sa)) + (b * (0.5 * sb));
                pos.AddAll(DartList<double>.Of(new double[] { p.X, p.Y, p.Z }));
                nor.AddAll(DartList<double>.Of(new double[] { n.X, n.Y, n.Z }));
                col.AddAll(DartList<double>.Of(new double[] { 1.0, 1.0, 1.0, 1.0 }));
                uv.AddAll(DartList<double>.Of(new double[] { 0.0, 0.0 }));
            }
            // Orden según la normal (que mire hacia afuera).
            bool c = a.Cross(b).Dot(n) > 0L;
            idx.AddAll(c ? DartList<long>.Of(new long[] { @base, @base + 1, @base + 2, @base, @base + 2, @base + 3 }) : DartList<long>.Of(new long[] { @base, @base + 2, @base + 1, @base, @base + 3, @base + 2 }));
        }
        return MeshData.Build(positions: DartTyped.Float32ListFromList(pos), normals: DartTyped.Float32ListFromList(nor), colors: DartTyped.Float32ListFromList(col), texCoords: DartTyped.Float32ListFromList(uv), indices: D.Wide(DartTyped.Uint16ListFromList(idx)));
    }
}
