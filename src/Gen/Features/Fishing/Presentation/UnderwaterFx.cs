// Traducido de features/fishing/presentation/underwater_fx.dart.
#nullable disable
namespace Worldloom.Features.Fishing.Presentation;


/// <summary>
/// Lo que se ve alrededor de la cámara bajo el agua (`water.md` §6.2):
/// columnas de luz desde la superficie, motas en suspensión y burbujas
/// del viajero. Tres mallas instanciadas sin luz, con alfa; se esconden
/// del todo fuera del agua (cero costo arriba).
/// </summary>
public partial class UnderwaterFx
{
    /// <summary>Columnas de luz, motas y burbujas como mucho.</summary>
    public const long ShaftCount = 14;
    /// <summary>Columnas de luz, motas y burbujas como mucho.</summary>
    public const long MoteCount = 70;
    /// <summary>Columnas de luz, motas y burbujas como mucho.</summary>
    public const long BubbleCount = 48;
    /// <summary>Hasta dónde llegan las columnas desde la cámara (en planta, u).</summary>
    public const double ShaftRange = 11.0;
    /// <summary>Lado del cubo de motas alrededor de la cámara (u).</summary>
    public const double MoteBox = 5.0;
    public static readonly Matrix4 _zero = new Matrix4(default(Matrix4.CtorZero));
    public readonly Node Root = new Node(name: "bajo-el-agua");
    public InstancedMesh _shafts;
    public InstancedMesh _motes;
    public InstancedMesh _bubbles;
    public readonly DartList<Shaft> _shaft = new DartList<Shaft>();
    public readonly DartList<Vector3> _mote = new DartList<Vector3>();
    public readonly DartList<Bubble> _bubble = new DartList<Bubble>();
    public readonly DartRandom _rng = new DartRandom(11L);
    public double _clock = 0.0;
    public double _dt = 0.0;
    public double _emit = 0.0;
    public double _exhale = 0.0;
    public bool _seeded = false;
    public bool _wasDiving = false;
    public long _next = 0;
    public readonly Matrix4 _m = Matrix4.Identity();
    public readonly Vector4 _c = new Vector4(default(Vector4.CtorZero));
    private UnlitMaterial _shaftMatLate;
    private bool _shaftMatLateSet;
    public UnlitMaterial _shaftMat
    {
        get
        {
            if (!_shaftMatLateSet) { _shaftMatLate = D.Also(new UnlitMaterial(), o1_ =>
            {
                o1_.AlphaMode = AlphaMode.Blend;
                o1_.BaseColorFactor = Vector4.Create(0.82, 1.0, 0.95, 1.0);
            }); _shaftMatLateSet = true; }
            return _shaftMatLate;
        }
        set { _shaftMatLate = value; _shaftMatLateSet = true; }
    }
    private UnlitMaterial _dotMatLate;
    private bool _dotMatLateSet;
    public UnlitMaterial _dotMat
    {
        get
        {
            if (!_dotMatLateSet) { _dotMatLate = D.Also(new UnlitMaterial(), o2_ =>
            {
                o2_.AlphaMode = AlphaMode.Blend;
                o2_.BaseColorFactor = Vector4.Create(1.0, 1.0, 1.0, 1.0);
            }); _dotMatLateSet = true; }
            return _dotMatLate;
        }
        set { _dotMatLate = value; _dotMatLateSet = true; }
    }
    private UnlitMaterial _bubbleMatLate;
    private bool _bubbleMatLateSet;
    public UnlitMaterial _bubbleMat
    {
        get
        {
            if (!_bubbleMatLateSet) { _bubbleMatLate = D.Also(new UnlitMaterial(), o3_ =>
            {
                o3_.AlphaMode = AlphaMode.Blend;
                o3_.BaseColorFactor = Vector4.Create(1.0, 1.0, 1.0, 1.0);
            }); _bubbleMatLateSet = true; }
            return _bubbleMatLate;
        }
        set { _bubbleMatLate = value; _bubbleMatLateSet = true; }
    }

    public UnderwaterFx(Scene scene)
    {
        _shafts = new InstancedMesh(geometry: _shaftGeo(), material: _shaftMat);
        _motes = new InstancedMesh(geometry: _geo(ResourceMeshes.Flame()), material: _dotMat);
        _bubbles = new InstancedMesh(geometry: _geo(DigMeshes.Sphere()), material: _bubbleMat);
        for (long i = 0; i < ShaftCount; i++)
        {
            _shafts.AddInstance(_zero, color: new Vector4(default(Vector4.CtorZero)));
            _shaft.Add(new Shaft());
        }
        for (long i = 0; i < MoteCount; i++)
        {
            _motes.AddInstance(_zero, color: new Vector4(default(Vector4.CtorZero)));
            _mote.Add(new Vector3(default(Vector3.CtorZero)));
        }
        for (long i = 0; i < BubbleCount; i++)
        {
            _bubbles.AddInstance(_zero, color: new Vector4(default(Vector4.CtorZero)));
            _bubble.Add(new Bubble());
        }
        foreach (var it4_ in DartList<(InstancedMesh, string)>.Of(new (InstancedMesh, string)[]
        {
            (_shafts, "agua-rayos"),
            (_motes, "agua-motas"),
            (_bubbles, "agua-burbujas"),
        }))
        {
            var mesh = it4_.Item1;
            var name = it4_.Item2;
            Root.Add(D.Also(new Node(name: name), o5_ =>
            {
                o5_.AddComponent(new InstancedMeshComponent(mesh));
                o5_.ShadowCastingMode = ShadowCastingMode.Off;
                o5_.Layers = CampViewLib.NoReflection;
            }));
        }
        Root.Visible = false;
        scene.Add(Root);
    }

    /// <summary>Burbujas vivas (para las pruebas de fotos).</summary>
    public long BubblesAlive
    {
        get => _bubble.Where((Bubble b) => b.Alive).Length;
    }

    /// <summary>
    /// Avanza [dt]. [camera] la posición de la cámara; [under] cuánto está
    /// bajo el agua (0..1); [surface] el radio de la superficie sobre ella;
    /// [sun] dirección hacia el sol y [daylight] 0..1. [diver]: la cabeza
    /// del viajero si bucea a pie (null si no), con su rapidez [diverSpeed].
    /// [surfaceAt] da el radio del agua en una dirección.
    /// </summary>
    public void Update(double dt, Vector3 camera, double under, double surface, Vector3 sun, double daylight, System.Func<Vector3, double> surfaceAt, Vector3 diver = null, double diverSpeed = 0.0)
    {
        _clock += dt;
        _dt = dt;
        _updateBubbles(dt, diver, diverSpeed, surfaceAt);
        bool anyBubble = _bubble.Any((Bubble b) => b.Alive);
        if (under <= 0.001 && (!anyBubble))
        {
            if (Root.Visible)
            {
                Root.Visible = false;
            }
            _seeded = false;
            return;
        }
        Root.Visible = true;
        var up = camera.Normalized();
        var t1 = _tangent(up);
        var t2 = up.Cross(t1);
        t2.Normalize();
        if (!_seeded)
        {
            _seeded = true;
            foreach (var s in _shaft)
            {
                _placeShaft(s, camera, up, t1, t2, anywhere: true);
            }
            foreach (var m in _mote)
            {
                m.SetFrom(camera + (t1 * ((_rng.NextDouble() - 0.5) * MoteBox)) + (t2 * ((_rng.NextDouble() - 0.5) * MoteBox)) + (up * ((_rng.NextDouble() - 0.5) * MoteBox)));
            }
        }
        _updateShafts(camera, up, t1, t2, under, surface, sun, daylight);
        _updateMotes(dt, camera, up, under, daylight);
    }

    // ── Columnas de luz ───────────────────────────────────────────────
    public void _placeShaft(Shaft s, Vector3 camera, Vector3 up, Vector3 t1, Vector3 t2, bool anywhere = false)
    {
        double a = _rng.NextDouble() * 2L * System.Math.PI;
        double r = anywhere ? 1.5 + _rng.NextDouble() * (ShaftRange - 1.5) : ShaftRange * (0.75 + 0.25 * _rng.NextDouble());
        s.Base.SetFrom(camera + (t1 * (r * System.Math.Cos(a))) + (t2 * (r * System.Math.Sin(a))));
        s.Width = 0.5 + _rng.NextDouble() * 1.1;
        s.Length = 6L + _rng.NextDouble() * 7L;
        s.Seed = _rng.NextDouble() * 100L;
        s.Age = 0.0;
    }

    public void _updateShafts(Vector3 camera, Vector3 up, Vector3 t1, Vector3 t2, double under, double surface, Vector3 sun, double daylight)
    {
        // El sol bajo el agua: los rayos bajan inclinados hacia donde va la
        // luz, menos que afuera (la luz se dobla al entrar al agua).
        double sunUp = sun.Dot(up);
        var sunFlat = sun - (up * sunUp);
        double light = (daylight * D.Clamp((double)((sunUp + 0.05) / 0.4), 0.0, 1.0)) * under;
        var down = ((-up) - (sunFlat * 0.45));
        down.Normalize();
        for (long i = 0; i < _shaft.Length; i++)
        {
            var s = _shaft[i];
            s.Age += _dt;
            var flat = s.Base - camera;
            flat = flat - (up * flat.Dot(up));
            double d = flat.Length;
            if (d > ShaftRange * 1.15)
            {
                _placeShaft(s, camera, up, t1, t2);
                flat = s.Base - camera;
                flat = flat - (up * flat.Dot(up));
            }
            // Se mecen con las olas: corrimiento lento y respiración.
            var sway = (t1 * (0.35 * System.Math.Sin(_clock * 0.37 + s.Seed))) + (t2 * (0.35 * System.Math.Cos(_clock * 0.29 + s.Seed * 1.7)));
            var dir = (camera + flat + sway).Normalized();
            var top = dir * (surface - 0.05);
            // De frente a la cámara, girando sobre su eje.
            var toCam = camera - top;
            var right = down.Cross(toCam);
            if (right.Length2 < 1e-8)
            {
                right = t1.Clone();
            }
            right.Normalize();
            var normal = right.Cross(down);
            normal.Normalize();
            double pulse = 0.55 + 0.45 * System.Math.Sin(_clock * 0.6 + s.Seed * 3.1);
            // Ni pegadas a la cámara (planos grandes en la cara) ni de golpe al
            // aparecer lejos.
            double near = D.Clamp((double)((d - 0.8) / 1.5), 0.0, 1.0);
            double far = 1L - D.Clamp((double)((d - ShaftRange * 0.8) / (ShaftRange * 0.35)), 0.0, 1.0);
            double grow = D.Clamp((double)(s.Age / 1.5), 0.0, 1.0);
            double alpha = 0.13 * light * pulse * near * far * grow;
            double w = s.Width;
            double l = s.Length;
            _m.SetValues(right.X * w, right.Y * w, right.Z * w, 0.0, (-down.X) * l, (-down.Y) * l, (-down.Z) * l, 0.0, normal.X, normal.Y, normal.Z, 0.0, top.X, top.Y, top.Z, 1.0);
            _shafts.SetInstanceTransform(i, (alpha > 0.002) ? _m : _zero);
            _shafts.SetInstanceColor(i, D.Also(_c, o6_ => { o6_.SetValues(1.0, 1.0, 1.0, alpha); }));
        }
    }

    // ── Motas en suspensión ───────────────────────────────────────────
    public void _updateMotes(double dt, Vector3 camera, Vector3 up, double under, double daylight)
    {
        const double half = 2.5;
        double glow = (0.25 + 0.75 * daylight) * under;
        for (long i = 0; i < _mote.Length; i++)
        {
            var p = _mote[i];
            // Deriva lenta y propia, apenas hacia abajo.
            double k = i * 1.37;
            p.AddScaled(Vector3.Create(System.Math.Sin(_clock * 0.3 + k), System.Math.Cos(_clock * 0.23 + k), System.Math.Sin(_clock * 0.27 + k * 2L)) * 0.025, dt);
            p.AddScaled(up, (-0.01) * dt);
            // La caja sigue a la cámara: lo que sale por un lado entra por el
            // otro.
            var rel = p - camera;
            for (long a = 0; a < 3; a++)
            {
                if (rel[a] > half)
                {
                    rel[a] -= MoteBox;
                }
                else if (rel[a] < (-half))
                {
                    rel[a] += MoteBox;
                }
            }
            p.SetFrom(camera + rel);
            double dist = rel.Length;
            double size = 0.006 + ((0.006 * (D.Mod((i * 7), 5))) / 4L);
            double fade = (1L - D.Clamp((double)(dist / half), 0.0, 1.0)) * D.Clamp((double)((dist - 0.25) / 0.3), 0.0, 1.0);
            var o7_ = _m;
            o7_.SetIdentity();
            o7_.SetTranslation(p);
            o7_.ScaleByDouble(size, size, size, 1.0);
            _motes.SetInstanceTransform(i, (fade > 0.01) ? _m : _zero);
            _motes.SetInstanceColor(i, D.Also(_c, o8_ => { o8_.SetValues(0.85, 0.97, 0.92, 0.55 * glow * fade); }));
        }
    }

    // ── Burbujas ──────────────────────────────────────────────────────
    public void _spawn(Vector3 at, double spread)
    {
        var b = _bubble[_next];
        _next = D.Mod((_next + 1), _bubble.Length);
        b.Alive = true;
        b.Age = 0.0;
        b.Size = 0.008 + _rng.NextDouble() * 0.018;
        b.Seed = _rng.NextDouble() * 10L;
        b.Rise = 0.45 + _rng.NextDouble() * 0.35;
        b.Pos.SetValues(at.X + (_rng.NextDouble() - 0.5) * spread, at.Y + (_rng.NextDouble() - 0.5) * spread, at.Z + (_rng.NextDouble() - 0.5) * spread);
    }

    public void _updateBubbles(double dt, Vector3 diver, double speed, System.Func<Vector3, double> surfaceAt)
    {
        if (diver is not null)
        {
            // Al sumergirse, un puñado; nadando, una estela según la rapidez;
            // quieto, una exhalación cada ~3 s.
            if (!_wasDiving)
            {
                for (long k = 0; k < 14; k++)
                {
                    _spawn(diver, 0.3);
                }
            }
            _emit += dt * (speed * 3.5);
            while (_emit >= 1L)
            {
                _emit -= 1L;
                _spawn(diver, 0.12);
            }
            _exhale -= dt;
            if (_exhale <= 0L)
            {
                _exhale = 2.6 + _rng.NextDouble() * 1.2;
                for (long k = 0; k < 5; k++)
                {
                    _spawn(diver, 0.06);
                }
            }
        }
        _wasDiving = diver is not null;
        for (long i = 0; i < _bubble.Length; i++)
        {
            var b = _bubble[i];
            if (!b.Alive)
            {
                _bubbles.SetInstanceTransform(i, _zero);
                continue;
            }
            b.Age += dt;
            var up = b.Pos.Normalized();
            // Suben bamboleándose; las chicas, más despacio.
            var side = _tangent(up);
            double wob = System.Math.Sin(b.Age * 7L + b.Seed) * 0.12;
            b.Pos.AddScaled(up, b.Rise * (0.6 + 20L * b.Size) * dt);
            b.Pos.AddScaled(side, wob * dt);
            if (b.Pos.Length >= surfaceAt(up) - 0.02 || b.Age > 12L)
            {
                b.Alive = false;
                _bubbles.SetInstanceTransform(i, _zero);
                continue;
            }
            double s = b.Size * (1L + 0.08 * System.Math.Sin(b.Age * 11L + b.Seed));
            var o9_ = _m;
            o9_.SetIdentity();
            o9_.SetTranslation(b.Pos);
            o9_.ScaleByDouble(s, s * 1.1, s, 1.0);
            _bubbles.SetInstanceTransform(i, _m);
            double a = D.Clamp((double)(b.Age / 0.15), 0.0, 1.0);
            _bubbles.SetInstanceColor(i, D.Also(_c, o10_ => { o10_.SetValues(0.86, 0.98, 1.0, 0.5 * a); }));
        }
    }

    /// <summary>
    /// Una cinta vertical de ancho 1 (x de −0,5 a 0,5) y alto 1 (y de −1
    /// arriba... a 0): y = 0 es la superficie y −1 la punta de abajo. El
    /// alfa se apaga hacia los bordes, arriba (no corta en la superficie) y
    /// abajo (se pierde en lo hondo).
    /// </summary>
    public static MeshGeometry _shaftGeo()
    {
        var cols = DartList<double>.Unmodifiable(new double[] { -0.5, -0.2, 0.0, 0.2, 0.5 });
        var colA = DartList<double>.Unmodifiable(new double[] { 0.0, 0.7, 1.0, 0.7, 0.0 });
        var rows = DartList<double>.Unmodifiable(new double[] { 0.0, -0.06, -0.25, -0.55, -0.8, -1.0 });
        var rowA = DartList<double>.Unmodifiable(new double[] { 0.0, 0.8, 1.0, 0.65, 0.25, 0.0 });
        DartList<double> pos = new DartList<double>();
        DartList<double> nor = new DartList<double>();
        DartList<double> col = new DartList<double>();
        DartList<long> idx = new DartList<long>();
        for (long r = 0; r < rows.Length; r++)
        {
            for (long c = 0; c < cols.Length; c++)
            {
                pos.AddAll(DartList<double>.Of(new double[] { cols[c], rows[r], 0.0 }));
                nor.AddAll(DartList<double>.Of(new double[] { 0.0, 0.0, 1.0 }));
                col.AddAll(DartList<double>.Of(new double[] { 1.0, 1.0, 1.0, colA[c] * rowA[r] }));
            }
        }
        long w = cols.Length;
        for (long r = 0; r < rows.Length - 1; r++)
        {
            for (long c = 0; c < w - 1; c++)
            {
                long a = r * w + c;
                long b = a + 1;
                long d = a + w;
                long e = d + 1;
                idx.AddAll(DartList<long>.Of(new long[] { a, d, b, b, d, e }));
            }
        }
        return MeshGeometry.FromArrays(positions: DartTyped.Float32ListFromList(pos), normals: DartTyped.Float32ListFromList(nor), colors: DartTyped.Float32ListFromList(col), indices: idx, bounds: new Aabb3(default(Aabb3.CtorMinMax), Vector3.Create(-0.5, -1.0, -0.1), Vector3.Create(0.5, 0.0, 0.1)), retainCpuData: false);
    }

    public static MeshGeometry _geo(MeshArrays m)
    {
        return MeshGeometry.FromArrays(positions: m.Positions, normals: m.Normals, colors: m.Colors, indices: D.Wide(m.Indices), bounds: m.Bounds, retainCpuData: false);
    }

    public static Vector3 _tangent(Vector3 up)
    {
        var o11_ = up.Cross((System.Math.Abs(up.Y) < 0.9) ? Vector3.Create(0.0, 1.0, 0.0) : Vector3.Create(1.0, 0.0, 0.0));
        o11_.Normalize();
        return o11_;
    }
}

public partial class Shaft
{
    public readonly Vector3 Base = new Vector3(default(Vector3.CtorZero));
    public double Width = 1.0;
    public double Length = 8.0;
    public double Seed = 0.0;
    public double Age = 0.0;
}

public partial class Bubble
{
    public readonly Vector3 Pos = new Vector3(default(Vector3.CtorZero));
    public bool Alive = false;
    public double Age = 0.0;
    public double Size = 0.01;
    public double Seed = 0.0;
    public double Rise = 0.5;
}
