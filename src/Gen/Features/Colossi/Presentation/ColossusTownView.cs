// Traducido de features/colossi/presentation/colossus_town_view.dart.
#nullable disable
namespace Worldloom.Features.Colossi.Presentation;


/// <summary>
/// El pueblo del lomo dibujado (`colosales.md` §10.2): un nodo con la
/// pose del colosal y, adentro, la plaza (el campamento, sus faroles y la
/// gente instanciada). Pocos dibujos; solo el campamento da sombra.
/// </summary>
public partial class ColossusTownView
{
    /// <summary>Se ve a ≤ esto del viajero (u) y la gente a ≤ [peopleReach].</summary>
    public const double ShowReach = 400.0;
    /// <summary>Se ve a ≤ esto del viajero (u) y la gente a ≤ [peopleReach].</summary>
    public const double PeopleReach = 120.0;
    /// <summary>Hasta dónde llega la E para hablar (u), como en las aldeas.</summary>
    public const double TalkReach = 1.2;
    public const double _fadeTime = 0.6;
    public static readonly Matrix4 _zero = new Matrix4(default(Matrix4.CtorZero));
    public readonly ColossusTown Town;
    public readonly Node Root = new Node(name: "pueblo-lomo");
    public readonly Node _plaza = new Node(name: "pueblo-plaza");
    public InstancedMesh _bodies;
    public InstancedMesh _heads;
    public readonly DartList<Matrix4> _mats = new DartList<Matrix4>();
    /// <summary>Dónde está cada aldeano en el marco del cuerpo (pies).</summary>
    public readonly DartList<Vector3> _at = new DartList<Vector3>();
    public readonly DartList<double> _phase = new DartList<double>();
    public readonly TownPose _pose = new TownPose();
    public double _fade = 0.0;
    public double _peopleFade = 0.0;
    public double _clock = 0.0;
    public ColossusPose _last;
    public readonly PhysicallyBasedMaterial _solid = D.Also(new PhysicallyBasedMaterial(), o1_ =>
    {
        o1_.BaseColorFactor = Vector4.Create(1.0, 1.0, 1.0, 1.0);
        o1_.VertexColorWeight = 1.0;
        o1_.EmissiveFactor = Vector4.Create(0.03, 0.028, 0.025, 1.0);
        o1_.RoughnessFactor = 0.9;
    });
    public readonly PhysicallyBasedMaterial _windows = D.Also(new PhysicallyBasedMaterial(), o2_ =>
    {
        o2_.BaseColorFactor = Vector4.Create(1.0, 1.0, 1.0, 1.0);
        o2_.VertexColorWeight = 1.0;
        o2_.RoughnessFactor = 0.6;
    });

    public ColossusTownView(ColossusTown town, (DartList<MeshArraysOfMeshArrays> Lamps, DartList<MeshArraysOfMeshArrays> Solid) meshes)
    {
        this.Town = town;
        _plaza.Position = Vector3.Create(0.0, Town.Deck, 0.0);
        foreach (var it4_ in D.Build(new DartList<(MeshArraysOfMeshArrays, PhysicallyBasedMaterial)>(), l3_ =>
        {
            foreach (var m2 in meshes.Solid)
            {
                l3_.Add((m2, _solid));
            }
            foreach (var m2 in meshes.Lamps)
            {
                l3_.Add((m2, _windows));
            }
        }))
        {
            var m = it4_.Item1;
            var mat = it4_.Item2;
            if (m.Indices.IsEmpty)
            {
                continue;
            }
            _plaza.Add(D.Also(new Node(name: "pueblo-malla", mesh: new Mesh(_geoOf(m), mat)), o5_ =>
            {
                o5_.ShadowCastingMode = D.Identical(mat, _solid) ? ShadowCastingMode.On : ShadowCastingMode.Off;
                o5_.Layers = RenderLayers.Clouds;
            }));
        }
        var (body, head) = PersonMesh.Build();
        _bodies = _people(body);
        _heads = _people(head);
        var people = Town.Village.People;
        for (long i = 0; i < people.Length; i++)
        {
            var c = _linear(people[i].Tint);
            _bodies.AddInstance(_zero, color: Vector4.Create(c.X, c.Y, c.Z, 1.0));
            _heads.AddInstance(_zero);
            _mats.Add(new Matrix4(default(Matrix4.CtorZero)));
            _at.Add(new Vector3(default(Vector3.CtorZero)));
            _phase.Add(i * 1.7);
        }
        foreach (var it6_ in DartList<(InstancedMesh, string)>.Of(new (InstancedMesh, string)[]
        {
            (_bodies, "pueblo-gente"),
            (_heads, "pueblo-cabezas"),
        }))
        {
            var mesh = it6_.Item1;
            var name = it6_.Item2;
            _plaza.Add(D.Also(new Node(name: name), o7_ =>
            {
                o7_.AddComponent(new InstancedMeshComponent(mesh));
                o7_.ShadowCastingMode = ShadowCastingMode.Off;
                o7_.Layers = RenderLayers.Clouds;
            }));
        }
        _plaza.Scale = Vector3.All(0.001);
        _plaza.Visible = false;
        Root.Add(_plaza);
    }

    /// <summary>Dibujos ahora (para el presupuesto).</summary>
    public long DrawCost
    {
        get => _plaza.Visible ? _plaza.Children.Length : 0L;
    }

    public static MeshGeometry _geo(VillageMesh m)
    {
        return MeshGeometry.FromMeshData(MeshData.Build(positions: m.Positions, normals: m.Normals, colors: m.Colors, texCoords: m.Uvs, indices: D.Wide(m.Indices)));
    }

    public static MeshGeometry _geoOf(MeshArraysOfMeshArrays m)
    {
        return MeshGeometry.FromMeshData(MeshData.Build(positions: m.Positions, normals: m.Normals, colors: m.Colors, texCoords: m.Uvs, indices: D.Wide(m.Indices)));
    }

    public static InstancedMesh _people(VillageMesh m)
    {
        return new InstancedMesh(geometry: _geo(m), material: D.Also(new PhysicallyBasedMaterial(), o8_ =>
        {
            o8_.BaseColorFactor = Vector4.Create(1.0, 1.0, 1.0, 1.0);
            o8_.VertexColorWeight = 1.0;
            o8_.EmissiveFactor = Vector4.Create(0.04, 0.035, 0.03, 1.0);
            o8_.RoughnessFactor = 0.85;
        }), cullInstances: false);
    }

    public static Vector3 _linear(long hex)
    {
        double lin(long c)
        {
            return D.Pow((double)c / 255, 2.2);
        }
        return Vector3.Create(lin((D.Shr(hex, 16)) & 255), lin((D.Shr(hex, 8)) & 255), lin(hex & 255));
    }

    /// <summary>Ventanas: 0 de día, 1 de noche, con fundido (como las aldeas).</summary>
    public static Vector4 WindowGlow(double hour)
    {
        double dusk = D.Clamp((double)((hour - 17.5) / 1.5), 0.0, 1.0);
        double dawn = D.Clamp((double)((6.5 - hour) / 1.5), 0.0, 1.0);
        double n = System.Math.Max(dusk, (hour < 12L) ? dawn : 0.0);
        return Vector4.Create(1.4 * n, 0.72 * 1.4 * n, 0.38 * 1.4 * n, 1.0);
    }

    /// <summary>
    /// Cada cuadro: sigue la pose del colosal, funde según la distancia del
    /// viajero [me] y mueve a la gente.
    /// </summary>
    public void Update(double dt, ColossusPose pose, Vector3 me, double hour)
    {
        _last = pose;
        _clock += dt;
        var m = Matrix4.Identity();
        m.SetColumn(0L, Vector4.Create(pose.Right.X, pose.Right.Y, pose.Right.Z, 0.0));
        m.SetColumn(1L, Vector4.Create(pose.Up.X, pose.Up.Y, pose.Up.Z, 0.0));
        m.SetColumn(2L, Vector4.Create(pose.Forward.X, pose.Forward.Y, pose.Forward.Z, 0.0));
        m.SetColumn(3L, Vector4.Create(pose.Origin.X, pose.Origin.Y, pose.Origin.Z, 1.0));
        Root.LocalTransform = m;
        var local = pose.ToLocal(me);
        local.Y -= Town.Deck;
        double d = local.Length;
        double step = dt / _fadeTime;
        _fade = D.Clamp((double)(_fade + ((d < ShowReach) ? step : -step)), 0.0, 1.0);
        _peopleFade = D.Clamp((double)(_peopleFade + ((d < PeopleReach) ? step : -step)), 0.0, 1.0);
        double k = _fade * _fade * (3L - 2L * _fade);
        var o9_ = _plaza;
        o9_.Visible = k > 0.001;
        o9_.Scale = Vector3.All(System.Math.Max(k, 0.001));
        if (!_plaza.Visible)
        {
            return;
        }
        _windows.EmissiveFactor = WindowGlow(hour);
        _stepPeople(dt, local);
    }

    public void _stepPeople(double dt, Vector3 me)
    {
        double kp = _peopleFade * _peopleFade * (3L - 2L * _peopleFade);
        for (long i = 0; i < _mats.Length; i++)
        {
            Town.Pose(i, _clock, _pose);
            var at = _at[i];
            at.SetValues(_pose.X, _pose.Y, _pose.Z);
            var mat = _mats[i];
            if (kp <= 0L)
            {
                mat.SetZero();
                continue;
            }
            double h = _pose.Heading;
            // Quieto y cerca: te mira.
            double dx = me.X - at.X;
            double dz = me.Z - at.Z;
            if ((!_pose.Moving) && dx * dx + dz * dz < 9L)
            {
                h = System.Math.Atan2(dz, dx);
            }
            _phase[i] += dt * (_pose.Moving ? (double)(9L) : (double)(0.8));
            if (!_pose.Moving)
            {
                h += System.Math.Sin(_phase[i]) * 0.12;
            }
            double bob = _pose.Moving ? System.Math.Abs(System.Math.Sin(_phase[i])) * 0.008 : 0.0;
            // Frente (cos h, 0, sin h); derecha = arriba × frente.
            double fx = System.Math.Cos(h);
            double fz = System.Math.Sin(h);
            float[] st = mat.Storage;
            st[0] = (float)(fz * kp);
            st[1] = (float)(0.0);
            st[2] = (float)((-fx) * kp);
            st[3] = (float)(0.0);
            st[4] = (float)(0.0);
            st[5] = (float)(kp);
            st[6] = (float)(0.0);
            st[7] = (float)(0.0);
            st[8] = (float)(fx * kp);
            st[9] = (float)(0.0);
            st[10] = (float)(fz * kp);
            st[11] = (float)(0.0);
            st[12] = (float)(at.X);
            st[13] = (float)(at.Y + bob);
            st[14] = (float)(at.Z);
            st[15] = (float)(1.0);
        }
        void copy(DartList<Matrix4> @out)
        {
            for (long i = 0; i < @out.Length && i < _mats.Length; i++)
            {
                @out[i].SetFrom(_mats[i]);
            }
        }
        _bodies.UpdateInstanceTransforms(copy, recomputeWinding: false);
        _heads.UpdateInstanceTransforms(copy, recomputeWinding: false);
    }

    /// <summary>La gente a la que la E puede hablarle (`recursos.md` §5.1).</summary>
    public IEnumerable<InteractOffer> Offers(Vector3 me, System.Action<Village, Villager> talk)
    {
        var pose = _last;
        if ((pose is null) || _peopleFade < 0.9)
        {
            yield break;
        }
        var people = Town.Village.People;
        for (long i = 0; i < people.Length; i++)
        {
            var at = _at[i];
            var world = pose.ToWorld(Vector3.Create(at.X, Town.Deck + at.Y, at.Z));
            if (world.DistanceTo(me) > InteractPicker.MaxRange + 1L)
            {
                continue;
            }
            var p = people[i];
            yield return new InteractOffer(key: ("aldeano", p.Id), point: world + (pose.Up * 0.11), radius: 0.08, reach: TalkReach, label: $"E  Hablar con {p.Name}", name: p.Name, act: () =>
            {
                talk(Town.Village, p);
                return true;
            });
        }
    }

    /// <summary>
    /// Lo sólido del campamento en el mundo (§10.4), para sumar a las formas
    /// del colosal.
    /// </summary>
    public void Obstacles(ColossusPose pose, DartList<double> @out)
    {
        float[] s = ColossusTownMesh.Solids;
        var o = pose.Origin;
        var x = pose.Right;
        var y = pose.Up;
        var z = pose.Forward;
        for (long i = 0; i < s.Length; i += Obstacle.Stride)
        {
            double a = (double)s[i];
            double b = (double)s[i + 1] + Town.Deck;
            double c = (double)s[i + 2];
            double d = (double)s[i + 3];
            double e = (double)s[i + 4];
            double f = (double)s[i + 5];
            var o10_ = @out;
            o10_.Add(o.X + x.X * a + y.X * b + z.X * c);
            o10_.Add(o.Y + x.Y * a + y.Y * b + z.Y * c);
            o10_.Add(o.Z + x.Z * a + y.Z * b + z.Z * c);
            o10_.Add(x.X * d + y.X * e + z.X * f);
            o10_.Add(x.Y * d + y.Y * e + z.Y * f);
            o10_.Add(x.Z * d + y.Z * e + z.Z * f);
            o10_.Add((double)s[i + 6]);
            o10_.Add((double)s[i + 7]);
            o10_.Add((double)s[i + 8]);
        }
    }

    /// <summary>Si [p] (mundo) está sobre el campamento, y si cae en un techo.</summary>
    public bool Holds(ColossusPose pose, Vector3 p)
    {
        var l = pose.ToLocal(p);
        return ColossusTown.Over(l.X, l.Z, l.Y - Town.Deck, margin: 0.3);
    }

    public bool InRoof(ColossusPose pose, Vector3 p)
    {
        var l = pose.ToLocal(p);
        return ColossusTown.InRoof(l.X, l.Z, l.Y - Town.Deck);
    }

    /// <summary>
    /// El alto (radio del mundo) de lo que se pisa en la dirección [d], para
    /// unos pies a [feet] del piso de la plaza; null si no hay nada.
    /// </summary>
    public double? FloorRadius(ColossusPose pose, Vector3 d, double r, double feet)
    {
        var l = pose.ToLocal(d * r);
        double? top = ColossusTown.Walkway.FloorAt(l.X, l.Z, feet);
        return (top is null) ? (double?)(null) : (double?)(pose.ToWorld(Vector3.Create(l.X, Town.Deck + top.Value, l.Z)).Length);
    }

    public void Dispose()
    {
        if (Root.Parent is { } t11_) t11_.Remove(Root);
    }
}
