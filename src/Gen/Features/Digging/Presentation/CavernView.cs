// Traducido de features/digging/presentation/cavern_view.dart.
#nullable disable
namespace Worldloom.Features.Digging.Presentation;


/// <summary>
/// La poza, la cascada y la luz de las cavernas (`picar.md` §15.3). Las
/// salas salen de las cuevas cercanas ([DigOps.natural]); se arman a
/// menos de [buildRange] u y se sueltan pasando [dropRange]. Si el
/// jugador pica la sala, el agua se encoge en [fadeTime] s y no vuelve.
/// </summary>
public partial class CavernView
{
    /// <summary>Un cilindro abierto de radio 1 y alto 1 (de −0,5 a 0,5 en Y).</summary>
    public static readonly CylinderGeometry _beamGeometry = new CylinderGeometry(bottomRadius: 1.0, topRadius: 1.0, height: 1.0, radialSegments: 14L, bottomCap: false, topCap: false);
    /// <summary>
    /// Opacidad del rayo a pleno día y su luz en el piso.
    /// (Con 0,2 y el ancho del pozo se leía como una columna de niebla.)
    /// </summary>
    public const double BeamAlpha = 0.07;
    /// <summary>
    /// Opacidad del rayo a pleno día y su luz en el piso.
    /// (Con 0,2 y el ancho del pozo se leía como una columna de niebla.)
    /// </summary>
    public const double BeamLight = 3.2;
    /// <summary>
    /// Opacidad del rayo a pleno día y su luz en el piso.
    /// (Con 0,2 y el ancho del pozo se leía como una columna de niebla.)
    /// </summary>
    public const double BeamLightRange = 6.0;
    public const double BuildRange = 60.0;
    public const double DropRange = 75.0;
    public const double FadeTime = 0.6;
    /// <summary>Distancia hasta la que una sala con flores pide su luz.</summary>
    public const double LightRange = 25.0;
    /// <summary>
    /// Los pozos de las redes cercanas (`picar.md` §16): por cada uno, un
    /// rayo de sol del pasto al piso de la caverna y una luz cálida donde
    /// pega. Los pone quien arma las cuevas.
    /// </summary>
    public DartList<(Vector3 Foot, double Radius, Vector3 Top)> Shafts = new DartList<(Vector3 Foot, double Radius, Vector3 Top)>();
    /// <summary>
    /// Los nodos para precompilar en la pantalla de carga (`warmUpExtras`
    /// del juego, `picar.md` §15.3): la poza y la cascada solo salen bajo
    /// tierra y su shader se compilaba al entrar a la primera caverna (un
    /// cuadro de ~55 ms).
    /// </summary>
    public readonly DartList<Node> WarmNodes = new DartList<Node>();
    public DartList<Node> _warmInto;
    public readonly Node Root = new Node(name: "cavernas");
    /// <summary>El agua de todas las cuevas (`water.md` §20).</summary>
    public readonly CaveWater Water = new CaveWater();
    public PreprocessedMaterial _fall;
    public PreprocessedMaterial _beam;
    public readonly DartMap<Vector3, Beam> _beams = new DartMap<Vector3, Beam>();
    public double _day = 1.0;
    public readonly DartMap<DigOp, Hall> _halls = new DartMap<DigOp, Hall>();
    /// <summary>Salas que el jugador ya picó (su agua no vuelve hasta recargar).</summary>
    public readonly DartSet<DigOp> _dry = new DartSet<DigOp>();
    public long _opsVersion = -1;
    public double _clock = 0.0;
    public double _scanAt = -10.0;

    public CavernView()
    {
        Water.Load().Then((object _1) => { _warm("caverna-poza-calentar", Water.Material); });
        MaterialRegistryLib.LoadFmatMaterial("assets/materials/waterfall.fmat").Then((PreprocessedMaterial m) =>
        {
            // En la cueva no hay sol: luz azul tenue de arriba.
            var o1_ = m.Parameters;
            o1_.SetFloat("daylight", 0.7);
            o1_.SetVec3("sun_color", Vector3.Create(0.62, 0.78, 0.95));
            o1_.SetVec3("shade_color", Vector3.Create(0.36, 0.42, 0.62));
            _fall = m;
            _warm("caverna-cascada-calentar", m);
        });
        // El rayo de sol de los pozos (`picar.md` §16): la columna de luz de
        // los santuarios, cálida y tenue, con motas que suben.
        MaterialRegistryLib.LoadFmatMaterial("assets/materials/beam.fmat").Then((PreprocessedMaterial m) =>
        {
            m.Parameters.SetVec4("tint", Vector4.Create(1.0, 0.86, 0.58, 0.0));
            _beam = m;
            var node = new Node(name: "pozo-rayo-calentar", mesh: new Mesh(_beamGeometry, m));
            node.Scale = Vector3.All(1e-4);
            WarmNodes.Add(node);
            if (_warmInto is { } t2_) t2_.Add(node);
        });
    }

    /// <summary>
    /// Que los nodos de precompilar vayan (ya y al cargar cada material) a
    /// [extras].
    /// </summary>
    public void WarmInto(DartList<Node> extras)
    {
        var o3_ = extras;
        o3_.AddAll(WarmNodes);
        _warmInto = o3_;
    }

    public void _warm(string name, PreprocessedMaterial m)
    {
        // Un triángulo sin área con los mismos atributos que las mallas de
        // verdad (mismo pipeline).
        var tri = new CavernMesh(new Vector3(default(Vector3.CtorZero)), new float[9L], DartTyped.Float32ListFromList(DartList<double>.Of(new double[] { 0.0, 1.0, 0.0, 0.0, 1.0, 0.0, 0.0, 1.0, 0.0 })), new float[12L], new float[6L], DartTyped.Uint32ListFromList(DartList<long>.Of(new long[] { 0L, 1L, 2L })));
        var node = Hall._node(name, tri, m);
        WarmNodes.Add(node);
        if (_warmInto is { } t4_) t4_.Add(node);
    }

    /// <summary>Las salas armadas (para la foto y las pruebas).</summary>
    public IEnumerable<CavernDecor> Halls
    {
        get => _halls.Values.Map((System.Func<Hall, CavernDecor>)((Hall h) => h.Decor));
    }

    /// <summary>
    /// [day]: cuánto sol hay (0 de noche, 1 de día): el rayo se apaga de
    /// noche.
    /// </summary>
    public void Update(double dt, DigOps ops, Vector3 camera, double day = 1.0)
    {
        _clock += dt;
        _day = day;
        _updateBeams(dt, camera);
        var pool = Water.Material;
        var fall = _fall;
        if ((pool is null) || (fall is null))
        {
            return;
        }
        var o5_ = fall.Parameters;
        o5_.SetFloat("time", D.Mod(_clock, 1000L));
        o5_.SetVec3("sun_dir", camera.Normalized());
        bool changed = ops.Version != _opsVersion;
        if (changed || _clock - _scanAt > 0.5)
        {
            _scanAt = _clock;
            _opsVersion = ops.Version;
            _scan(ops, camera, pool, fall, changed);
        }
        foreach (var h in _halls.Values.ToList())
        {
            h.Step(dt);
            if (h.Gone)
            {
                h.Detach(Root);
                _halls.Remove(h.Decor.Hall);
            }
        }
    }

    public void _scan(DigOps ops, Vector3 camera, PreprocessedMaterial pool, PreprocessedMaterial fall, bool changed)
    {
        var want = new DartSet<DigOp>();
        long built = 0;
        DartList<DigOp> done = changed ? ops.Done : new DartList<DigOp>();
        foreach (var op in ops.Natural)
        {
            if (!CavernDecor.IsHall(op))
            {
                continue;
            }
            double d = op.Center.DistanceTo(camera);
            var have = _halls[op];
            if ((have is not null) && d < DropRange)
            {
                want.Add(op);
                if (changed && (!_dry.Contains(op)) && have.Decor.TouchedBy(done))
                {
                    _dry.Add(op);
                    have.Dry();
                }
                continue;
            }
            if (d > BuildRange || built >= 1)
            {
                continue;
            }
            var decor = CavernDecor.Of(op, entrance: CavernDecor.EntranceOf(ops.Natural, op), shape: CavernDecor.ShapeOf(ops.Natural, op));
            if ((decor.Pool is null) && decor.Flowers.IsEmpty)
            {
                continue;
            }
            if (decor.TouchedBy(ops.Done))
            {
                _dry.Add(op);
            }
            built++;
            want.Add(op);
            _halls[op] = new Hall(decor, Root, pool, fall, wet: !_dry.Contains(op));
        }
        foreach (var k in _halls.Keys.ToList())
        {
            if (want.Contains(k))
            {
                continue;
            }
            _halls.Remove(k).Detach(Root);
        }
    }

    /// <summary>
    /// Los rayos de los pozos a menos de [buildRange] u; se sueltan pasando
    /// [dropRange]. Entran y salen con fundido (crecen de ancho).
    /// </summary>
    public void _updateBeams(double dt, Vector3 camera)
    {
        var m = _beam;
        if (m is null)
        {
            return;
        }
        var o6_ = m.Parameters;
        o6_.SetFloat("time", D.Mod(_clock, 1000L));
        o6_.SetVec3("camera", camera);
        o6_.SetVec4("tint", Vector4.Create(1.0, 0.86, 0.58, BeamAlpha * _day));
        foreach ((Vector3 Foot, double Radius, Vector3 Top) s in Shafts)
        {
            if (_beams.ContainsKey(s.Top))
            {
                continue;
            }
            if (s.Foot.DistanceTo(camera) > BuildRange)
            {
                continue;
            }
            var b = new Beam(s.Top, s.Foot, s.Radius * 0.5, m);
            _beams[s.Top] = b;
            Root.Add(b.Node);
        }
        var keep = D.Build(new DartSet<Vector3>(), l7_ =>
        {
            foreach ((Vector3 Foot, double Radius, Vector3 Top) s in Shafts)
            {
                l7_.Add(s.Top);
            }
        });
        foreach (var e in _beams.Entries.ToList())
        {
            var b = ((Beam)(object)e.Value);
            bool far = b.Foot.DistanceTo(camera) > DropRange || (!keep.Contains(((Vector3)(object)e.Key)));
            b.Step(dt / FadeTime, @out: far);
            if (far && b.Fade <= 0L)
            {
                Root.Remove(b.Node);
                _beams.Remove(((Vector3)(object)e.Key));
            }
        }
    }

    /// <summary>
    /// La luz de las salas cercanas (azul violeta, 2,2 × el radio de la
    /// sala y al menos 5 u, sobre la poza), entre las 4
    /// locales (`camp.lightHooks`), y la del sol de los pozos donde pega.
    /// </summary>
    public void Lights(LocalLightPicker lights, Vector3 camera)
    {
        if (_day > 0.02)
        {
            foreach (var b in _beams.Values)
            {
                if (b.Foot.DistanceTo(camera) > LightRange)
                {
                    continue;
                }
                var o8_ = lights.Ask(b);
                o8_.Position.SetFrom(b.Foot + (b.Foot.Normalized() * 0.6));
                o8_.Range = BeamLightRange;
                o8_.Color.SetValues(1.0, 0.9, 0.72);
                o8_.Intensity = BeamLight * _day * b.Fade;
            }
        }
        foreach (var h in _halls.Values)
        {
            var c = h.Decor.Hall;
            if (c.Center.DistanceTo(camera) > LightRange)
            {
                continue;
            }
            var up = c.Center.Normalized();
            // Sobre la poza, a media altura (la cascada y el agua se ven
            // encendidas); sin poza, en la parte baja.
            (Vector3 Center, double Radius)? pool = h.Decor.Pool;
            Vector3 at = (pool is not null) ? pool.Value.Center + (up * (c.Rise * 0.45)) : c.Center - (up * (c.Rise * 0.35));
            var o9_ = lights.Ask(h);
            o9_.Position.SetFrom(at);
            o9_.Range = System.Math.Max(5.0, c.Radius * 2.2);
            o9_.Color.SetValues(0.68, 0.62, 1.0);
            o9_.Intensity = 3.4;
        }
    }
}

public partial class Hall
{
    public readonly CavernDecor Decor;
    public Node _poolNode;
    public Node _fallNode;
    public double _drying = -1.0;
    public bool Gone = false;

    public Hall(CavernDecor decor, Node root, PreprocessedMaterial pool, PreprocessedMaterial fall, bool wet)
    {
        this.Decor = decor;
        if ((!wet) || (Decor.Pool is null))
        {
            return;
        }
        var p = CavernMeshes.Pool(Decor);
        _poolNode = _node("caverna-poza", p, pool);
        root.Add(_poolNode);
        if (Decor.Fall.IsNotEmpty)
        {
            _fallNode = _node("caverna-cascada", CavernMeshes.Fall(Decor), fall);
            root.Add(_fallNode);
        }
    }

    public static Node _node(string name, CavernMesh m, PreprocessedMaterial mat)
    {
        var data = MeshData.Build(positions: m.Positions, normals: m.Normals, colors: m.Colors, texCoords: m.Uvs, indices: D.Wide(m.Indices));
        var o10_ = new Node(name: name, mesh: new Mesh(MeshGeometry.FromMeshData(data), mat));
        o10_.ShadowCastingMode = ShadowCastingMode.Off;
        o10_.Layers = RenderLayers.Clouds;
        o10_.Position = m.Origin;
        return o10_;
    }

    public void Dry()
    {
        if ((_poolNode is not null) && _drying < 0L)
        {
            _drying = 0.0;
        }
    }

    public void Step(double dt)
    {
        if (_drying < 0L)
        {
            return;
        }
        _drying += dt;
        double k = D.Clamp((double)(1L - (_drying / CavernView.FadeTime)), 0.0, 1.0);
        if (_poolNode is { } t11_) t11_.Scale = Vector3.All(k);
        if (_fallNode is { } t12_) t12_.Scale = Vector3.Create(k, k, k);
        if (k == 0)
        {
            if (_poolNode is { } t13_) t13_.Visible = false;
            if (_fallNode is { } t14_) t14_.Visible = false;
            _drying = -1.0;
        }
    }

    public void Detach(Node root)
    {
        if (_poolNode is not null)
        {
            root.Remove(_poolNode);
        }
        if (_fallNode is not null)
        {
            root.Remove(_fallNode);
        }
    }
}

/// <summary>
/// El rayo de sol de un pozo (`picar.md` §16): un cilindro de [top] (el
/// pasto) a [foot] (el piso de la caverna).
/// </summary>
public partial class Beam
{
    public readonly Vector3 Top;
    public readonly Vector3 Foot;
    public readonly global::Worldloom.Motor.Node Node;
    public readonly double _radius;
    public double _len;
    /// <summary>0..1: al nacer crece de ancho y al irse se angosta.</summary>
    public double Fade = 0.0;

    public Beam(Vector3 top, Vector3 foot, double radius, PreprocessedMaterial m)
    {
        this.Top = top;
        this.Foot = foot;
        this._radius = radius;
        this.Node = D.Also(new global::Worldloom.Motor.Node(name: "pozo-rayo", mesh: new Mesh(CavernView._beamGeometry, m)), o15_ =>
        {
            o15_.ShadowCastingMode = ShadowCastingMode.Off;
            o15_.Layers = RenderLayers.Clouds;
        });
        var up = Top - Foot;
        double len = up.Length;
        up.Scale(1L / len);
        var o16_ = Node;
        o16_.Position = Foot + (up * (len * 0.5));
        o16_.Rotation = Quaternion.FromTwoVectors(Vector3.Create(0.0, 1.0, 0.0), up);
        o16_.Scale = Vector3.Create(0.0, len, 0.0);
        _len = len;
    }

    public void Step(double k, bool @out)
    {
        Fade = D.Clamp((double)(Fade + (@out ? -k : k)), 0.0, 1.0);
        double w = _radius * Fade;
        Node.Scale = Vector3.Create(w, _len, w);
    }
}
