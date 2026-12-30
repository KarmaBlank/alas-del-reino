// Traducido de features/farm/presentation/farm_hands_view.dart.
#nullable disable
namespace Worldloom.Features.Farm.Presentation;


/// <summary>Una persona contratada que camina por la base.</summary>
public partial class Hand
{
    public FarmHand HandValue;
    public readonly Vector3 At;
    public Vector3 Goal;
    /// <summary>Adónde mira mientras trabaja parada (su puesto).</summary>
    public Vector3 Face;
    public bool Working = false;
    public double Rest = 0.0;
    public double Phase = 0.0;
    public double Fade = 0.0;
    public double GoalT = 0.0;
    public double Bend = 0.0;
    public bool Leaving = false;

    public Hand(FarmHand hand, Vector3 at)
    {
        this.HandValue = hand;
        this.At = at;
    }
}

/// <summary>
/// La gente contratada de las bases cercanas (`granja.md` §9.3): se
/// dibuja como los aldeanos (`PersonMesh`, un `InstancedMesh` para el
/// cuerpo teñido con su ropa y otro para la cabeza), camina a su trabajo
/// a 0,5 u/s, se agacha 4–8 s ahí y sigue. Cada PC la mueve a su manera
/// (como los animales del corral); lo que hace llega por la granja.
/// </summary>
public partial class FarmHandsView
{
    public const double Speed = 0.5;
    public const double ShowReach = 60.0;
    public const double FadeTime = 0.6;
    public readonly global::Worldloom.Motor.Scene Scene;
    /// <summary>El punto del suelo bajo [p] (la física del mundo).</summary>
    public readonly System.Func<Vector3, Vector3> Ground;
    public readonly Node _root = new Node(name: "granja-gente");
    public InstancedMesh _bodies;
    public InstancedMesh _heads;
    public InstancedMesh _handles;
    public InstancedMesh _blades;
    /// <summary>
    /// El hacha que lleva cada una (null: ninguna) y si está leñando
    /// (`progresion_y_automatizacion.md` §4.1). Lo engancha la granja.
    /// </summary>
    public System.Func<FarmHand, (string Axe, bool Chopping)?> Tool;
    public readonly DartList<string> _axes = new DartList<string>();
    public readonly DartList<Matrix4> _axeMats = new DartList<Matrix4>();
    public readonly DartMap<long, Hand> _live = new DartMap<long, Hand>();
    public readonly DartList<long> _order = new DartList<long>();
    public readonly DartList<Matrix4> _mats = new DartList<Matrix4>();
    public readonly Vector3 _up = new Vector3(default(Vector3.CtorZero));
    public readonly Vector3 _fwd = new Vector3(default(Vector3.CtorZero));
    public readonly Vector3 _side = new Vector3(default(Vector3.CtorZero));

    public FarmHandsView(global::Worldloom.Motor.Scene scene, System.Func<Vector3, Vector3> ground)
    {
        this.Scene = scene;
        this.Ground = ground;
        var (body, head) = PersonMesh.Build();
        _bodies = _make(body);
        _heads = _make(head);
        var (handle, blade) = PersonMesh.Axe();
        _handles = _make(handle);
        _blades = _make(blade);
        foreach (var it1_ in DartList<(InstancedMesh, string)>.Of(new (InstancedMesh, string)[]
        {
            (_bodies, "peones"),
            (_heads, "peones-cabezas"),
            (_handles, "peones-mangos"),
            (_blades, "peones-hachas"),
        }))
        {
            var mesh = it1_.Item1;
            var name = it1_.Item2;
            _root.Add(D.Also(new Node(name: name), o2_ =>
            {
                o2_.AddComponent(new InstancedMeshComponent(mesh));
                o2_.ShadowCastingMode = ShadowCastingMode.Off;
                o2_.Layers = RenderLayers.Clouds;
            }));
        }
        Scene.Add(_root);
    }

    /// <summary>El color de la cabeza del hacha por id (el tier).</summary>
    public static Vector4 AxeTint(string id)
    {
        return ((Vector4)(id switch
        {
            "hacha_cobre" => Vector4.Create(0.85, 0.48, 0.28, 1.0),
            "hacha_hierro" => Vector4.Create(0.62, 0.64, 0.68, 1.0),
            "hacha_roca" => Vector4.Create(0.5, 0.48, 0.45, 1.0),
            _ => Vector4.Create(0.36, 0.36, 0.4, 1.0),
        }));
    }

    public static InstancedMesh _make(VillageMesh m)
    {
        return new InstancedMesh(geometry: MeshGeometry.FromMeshData(MeshData.Build(positions: m.Positions, normals: m.Normals, colors: m.Colors, texCoords: m.Uvs, indices: D.Wide(m.Indices))), material: D.Also(new PhysicallyBasedMaterial(), o4_ =>
        {
            o4_.BaseColorFactor = Vector4.Create(1.0, 1.0, 1.0, 1.0);
            o4_.VertexColorWeight = 1.0;
            o4_.EmissiveFactor = Vector4.Create(0.04, 0.035, 0.03, 1.0);
            o4_.RoughnessFactor = 0.85;
        }), cullInstances: true);
    }

    /// <summary>Las que se ven ahora y dónde están (para asignarles tarea con E).</summary>
    public IEnumerable<(Vector3 At, FarmHand H)> Shown
    {
        get
        {
            foreach (var w in _live.Values)
            {
                if ((!w.Leaving) && w.Fade > 0.5)
                {
                    yield return (At: w.At.Clone(), H: w.HandValue);
                }
            }
        }
    }

    public long Count
    {
        get => _live.Length;
    }

    /// <summary>
    /// [hands]: la gente de las bases cerca de [camera], con su casa
    /// ([home]: el establo o el centro de la base). [work] da adónde va a
    /// trabajar (null: pasea cerca de casa); [onWork] avisa que llegó.
    /// De noche se queda quieta junto a casa.
    /// </summary>
    public void Update(double dt, IEnumerable<FarmHand> hands, Vector3 camera, System.Func<FarmHand, Vector3> home, System.Func<FarmHand, Vector3> work, System.Action<FarmHand, Vector3> onWork, bool night)
    {
        var want = new DartSet<long>();
        foreach (var h in hands)
        {
            var at = home(h);
            if (at.DistanceTo(camera) > ShowReach)
            {
                continue;
            }
            want.Add(h.Id);
            var w = _live[h.Id];
            if (w is null)
            {
                var r = new DartRandom(h.Id);
                var up = at.Normalized();
                var start = Ground(at + (_tangent(up, r.NextDouble() * 6.3) * 1.2));
                _live[h.Id] = new Hand(h, start);
            }
            else
            {
                w.HandValue = h;
                w.Leaving = false;
            }
        }
        foreach (var e in _live.Entries)
        {
            if (!want.Contains(D.L(e.Key)))
            {
                ((Hand)(object)e.Value).Leaving = true;
            }
        }
        _live.RemoveWhere((long _1, Hand w) => w.Leaving && w.Fade <= 0L);
        foreach (var w in _live.Values)
        {
            _tick(w, dt, home(w.HandValue), work, onWork, night);
        }
        _draw();
    }

    public void _tick(Hand w, double dt, Vector3 home, System.Func<FarmHand, Vector3> work, System.Action<FarmHand, Vector3> onWork, bool night)
    {
        w.Fade = D.Clamp((double)(w.Fade + ((w.Leaving ? -dt : dt) / FadeTime)), 0.0, 1.0);
        w.Phase += dt;
        double bendTo = (w.Working && w.Rest > 0L) ? 1.0 : 0.0;
        w.Bend += (bendTo - w.Bend) * (1L - System.Math.Exp((-6L) * dt));
        if (w.Rest > 0L)
        {
            w.Rest -= dt;
            if (w.Rest <= 0L)
            {
                w.Working = false;
            }
            return;
        }
        var goal = w.Goal;
        if (goal is null)
        {
            var up = home.Normalized();
            long seed = w.HandValue.Id * 7919 + D.Floor((w.Phase * 3L));
            if (night)
            {
                goal = Ground(home + (_tangent(up, (D.Mod(w.HandValue.Id, 7)) * 0.9) * 0.9));
                w.Working = false;
            }
            else
            {
                var job = work(w.HandValue);
                w.Working = job is not null;
                goal = (job is not null) ? Ground(job) : Ground(home + (_tangent(up, (double)(D.Mod(seed, 628)) / 100) * (1L + ((double)(D.Mod((D.DivInt(seed, 7)), 100)) / 100) * 2.5)));
            }
            w.Goal = goal;
            w.GoalT = 0.0;
        }
        var to = goal - w.At;
        double d = to.Length;
        w.GoalT += dt;
        if (d < 0.15 || w.GoalT > 30L)
        {
            if (w.Working && d < 0.6)
            {
                onWork(w.HandValue, goal);
            }
            // Se para entre su puesto y el centro de la base (`FarmCrafting`):
            // el puesto queda del lado contrario a casa.
            w.Face = w.Working ? (Vector3)(goal + (goal - home)) : (Vector3)(null);
            w.Rest = night ? 3.0 : (w.Working ? 4.0 : 2.0) + (D.Mod((w.HandValue.Id + D.Floor(w.Phase)), 5));
            w.Goal = null;
            return;
        }
        double step = System.Math.Min(d, Speed * dt);
        w.At.SetFrom(Ground(w.At + (to * (step / d))));
    }

    public void _draw()
    {
        var ids = _live.Keys.ToList();
        ids.Sort();
        var axes = D.Build(new DartList<(string Axe, bool Chopping)?>(), l5_ =>
        {
            foreach (long id in ids)
            {
                l5_.Add((Tool is { } t6_ ? t6_(_live[id].HandValue) : default((string Axe, bool Chopping)?)));
            }
        });
        var axeIds = D.Build(new DartList<string>(), l7_ =>
        {
            foreach ((string Axe, bool Chopping)? a in axes)
            {
                l7_.Add((a is { } t8_ ? t8_.Axe : default(string)));
            }
        });
        bool sameAxes = axeIds.Length == _axes.Length;
        for (long i = 0; sameAxes && i < axeIds.Length; i++)
        {
            sameAxes = axeIds[i] == _axes[i];
        }
        if ((!sameAxes) || (!_sameOrder(ids)))
        {
            var o9_ = _axes;
            o9_.Clear();
            o9_.AddAll(axeIds);
            _handles.ClearInstances();
            _blades.ClearInstances();
            _axeMats.Clear();
            var zero = new Matrix4(default(Matrix4.CtorZero));
            foreach (var a in axeIds)
            {
                if (a is null)
                {
                    continue;
                }
                _handles.AddInstance(zero);
                _blades.AddInstance(zero, color: AxeTint(a));
                _axeMats.Add(new Matrix4(default(Matrix4.CtorZero)));
            }
        }
        if (!_sameOrder(ids))
        {
            var o10_ = _order;
            o10_.Clear();
            o10_.AddAll(ids);
            _bodies.ClearInstances();
            _heads.ClearInstances();
            var zero = new Matrix4(default(Matrix4.CtorZero));
            foreach (long id in ids)
            {
                var h = _live[id].HandValue;
                var c = _linear(h.Tint);
                _bodies.AddInstance(zero, color: Vector4.Create(c.X, c.Y, c.Z, 1.0));
                // La piel de su raza (`aldeas_y_liga.md` §15.4).
                long? skin = h.Skin;
                if (skin is null)
                {
                    _heads.AddInstance(zero);
                }
                else
                {
                    var (r, g, b) = RecruitLook.HeadTint(skin.Value);
                    _heads.AddInstance(zero, color: Vector4.Create(r, g, b, 1.0));
                }
            }
            while (_mats.Length < ids.Length)
            {
                _mats.Add(new Matrix4(default(Matrix4.CtorZero)));
            }
        }
        for (long i = 0; i < _order.Length; i++)
        {
            var w = _live[_order[i]];
            var m = _mats[i];
            if (w.Fade <= 0L)
            {
                m.SetZero();
                continue;
            }
            var o11_ = _up;
            o11_.SetFrom(w.At);
            o11_.Normalize();
            var g = w.Goal;
            // Trabajando parada mira su puesto; si no, hacia adonde va.
            var look = g ?? (w.Working ? (Vector3)(w.Face) : (Vector3)(null));
            _fwd.SetFrom((look is not null) ? look - w.At : _tangent(_up, w.HandValue.Id * 1.3));
            _fwd.AddScaled(_up, -_fwd.Dot(_up));
            if (_fwd.Length2 < 1e-10)
            {
                _fwd.SetFrom(_tangent(_up, 0.0));
            }
            _fwd.Normalize();
            var o12_ = _side;
            o12_.SetFrom(_up);
            o12_.CrossInto(_fwd, _side);
            // Agachada trabajando: se inclina hacia adelante (con el hacha, casi
            // derecha: el que se mueve es el hacha).
            double a = ((axes[i] is not null) ? 0.12 : 0.55) * w.Bend;
            var up = (_up * System.Math.Cos(a)) + (_fwd * System.Math.Sin(a));
            var fwd = (_fwd * System.Math.Cos(a)) - (_up * System.Math.Sin(a));
            bool moving = (g is not null) && w.Rest <= 0L;
            double bob = moving ? System.Math.Abs(System.Math.Sin(w.Phase * 9L)) * 0.008 * VillageScale.K : 0.0;
            double k = w.Fade * w.Fade * (3L - 2L * w.Fade);
            // A la escala de la gente de las aldeas (al lado del viajero de
            // ~0,49 u) y con el cuerpo de su raza, relativo a `PersonMesh`.
            double kw = k * VillageScale.K * w.HandValue.Wide;
            double kt = k * VillageScale.K * w.HandValue.Tall;
            float[] st = m.Storage;
            st[0] = (float)(_side.X * kw);
            st[1] = (float)(_side.Y * kw);
            st[2] = (float)(_side.Z * kw);
            st[3] = (float)(0.0);
            st[4] = (float)(up.X * kt);
            st[5] = (float)(up.Y * kt);
            st[6] = (float)(up.Z * kt);
            st[7] = (float)(0.0);
            st[8] = (float)(fwd.X * kw);
            st[9] = (float)(fwd.Y * kw);
            st[10] = (float)(fwd.Z * kw);
            st[11] = (float)(0.0);
            st[12] = (float)(w.At.X + _up.X * bob);
            st[13] = (float)(w.At.Y + _up.Y * bob);
            st[14] = (float)(w.At.Z + _up.Z * bob);
            st[15] = (float)(1.0);
        }
        // El hacha en la mano derecha: quieta un poco adelante o, leñando,
        // sube y baja sobre el tajo.
        long n = 0;
        for (long i = 0; i < _order.Length && n < _axeMats.Length; i++)
        {
            (string Axe, bool Chopping)? a = axes[i];
            if (a is null)
            {
                continue;
            }
            var w = _live[_order[i]];
            // Leña parada junto al tajo, no caminando hacia él.
            bool chop = a.Value.Chopping && w.Rest > 0L;
            double swing = chop ? 0.45 + 1.15 * System.Math.Sin(w.Phase * 4.2 + w.HandValue.Id) : 0.35;
            double lift = chop ? 0.02 * System.Math.Max((double)0L, -System.Math.Sin(w.Phase * 4.2 + w.HandValue.Id)) : 0.0;
            var o13_ = _axeMats[n++];
            o13_.SetFrom(_mats[i]);
            o13_.TranslateByDouble(0.044, 0.09 + lift, 0.012, 1.0);
            o13_.RotateX(swing);
        }
        void copyAxes(DartList<Matrix4> @out)
        {
            for (long i = 0; i < @out.Length && i < _axeMats.Length; i++)
            {
                @out[i].SetFrom(_axeMats[i]);
            }
        }
        if (_axeMats.IsNotEmpty)
        {
            _handles.UpdateInstanceTransforms(copyAxes, recomputeWinding: false);
            _blades.UpdateInstanceTransforms(copyAxes, recomputeWinding: false);
        }
        void copy(DartList<Matrix4> @out)
        {
            for (long i = 0; i < @out.Length && i < _mats.Length; i++)
            {
                @out[i].SetFrom(_mats[i]);
            }
        }
        if (_order.IsNotEmpty)
        {
            _bodies.UpdateInstanceTransforms(copy, recomputeWinding: false);
            _heads.UpdateInstanceTransforms(copy, recomputeWinding: false);
        }
    }

    public bool _sameOrder(DartList<long> ids)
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

    public static Vector3 _linear(long hex)
    {
        double lin(long c)
        {
            return D.Pow((double)c / 255, 2.2);
        }
        return Vector3.Create(lin((D.Shr(hex, 16)) & 255), lin((D.Shr(hex, 8)) & 255), lin(hex & 255));
    }

    public static Vector3 _tangent(Vector3 up, double angle)
    {
        Vector3 @ref = (System.Math.Abs(up.Y) < 0.9) ? Vector3.Create(0.0, 1.0, 0.0) : Vector3.Create(1.0, 0.0, 0.0);
        var t1 = up.Cross(@ref);
        t1.Normalize();
        var t2 = up.Cross(t1);
        t2.Normalize();
        return (t1 * System.Math.Cos(angle)) + (t2 * System.Math.Sin(angle));
    }

    public void Dispose()
    {
        if (_root.Parent is { } t14_) t14_.Remove(_root);
    }
}
