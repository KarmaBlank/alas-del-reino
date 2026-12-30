// Traducido de features/interaction/presentation/target_outline.dart.
#nullable disable
namespace Worldloom.Features.Interaction.Presentation;


/// <summary>
/// El brillo de borde del objetivo único (`recursos.md` §5.1): un aro de
/// luz cálida, suave por dentro y por fuera, siempre de cara a la cámara,
/// que rodea la silueta de lo que la E va a usar.
///
/// Dos nodos como máximo (el que entra y el que sale con fundido): 2
/// draws de un material sin luz, sin sombra y sin reflejo. Sin objetivo
/// no se dibuja nada.
/// </summary>
public partial class TargetOutline
{
    /// <summary>Segundos para encender y para apagar (§5.1).</summary>
    public const double FadeIn = 0.2;
    /// <summary>Segundos para encender y para apagar (§5.1).</summary>
    public const double FadeOut = 0.15;
    /// <summary>Cuánto más grande que el objeto va la cresta del aro.</summary>
    public const double _grow = 1.08;
    /// <summary>Alfa máximo: sutil, nunca opaco.</summary>
    public const double _maxAlpha = 0.42;
    /// <summary>Sin aro (las tomas para las redes, `trailer.md` §6.2.1).</summary>
    public static bool Hidden = false;
    public readonly global::Worldloom.Motor.Scene Scene;
    public TargetOutlineSlot _a;
    public TargetOutlineSlot _b;
    public double _clock = 0.0;

    public TargetOutline(global::Worldloom.Motor.Scene scene)
    {
        this.Scene = scene;
        var geo = _ringGeometry();
        _a = new TargetOutlineSlot(geo);
        _b = new TargetOutlineSlot(geo);
        foreach (var s in DartList<TargetOutlineSlot>.Of(new TargetOutlineSlot[] { _a, _b }))
        {
            Scene.Add(s.Node);
        }
    }

    /// <summary>El que se enciende ([_a]) y el que se apaga ([_b]).</summary>
    public TargetOutlineSlot _on
    {
        get => _a;
    }

    /// <summary>
    /// Sigue al objetivo [key] en [point] de tamaño [radius] (null: sin
    /// objetivo). Se llama cada cuadro.
    /// </summary>
    public void Update(double dt, object key, Vector3 point, double radius, Vector3 camera)
    {
        _clock += dt;
        if (Hidden)
        {
            key = null;
        }
        if (!D.Eq(key, _on.Key))
        {
            if ((key is not null) && (D.Eq(key, _b.Key)))
            {
                // Volvió al de recién: se cruza el fundido sin saltos.
                _swap();
            }
            else
            {
                // El de ahora pasa a apagarse; el nuevo nace en 0.
                _swap();
                var o1_ = _a;
                o1_.Key = key;
                o1_.Alpha = 0.0;
                o1_.Placed = false;
            }
        }
        if ((key is not null) && (point is not null) && double.IsFinite(point.X))
        {
            _a.Target(point, radius);
            _a.Alpha = System.Math.Min(1.0, _a.Alpha + (dt / FadeIn));
        }
        else
        {
            _a.Alpha = System.Math.Max(0.0, _a.Alpha - (dt / FadeOut));
        }
        _b.Alpha = System.Math.Max(0.0, _b.Alpha - (dt / FadeOut));
        if (_b.Alpha <= 0L)
        {
            _b.Key = null;
        }
        _a.Draw(dt, camera, _clock);
        _b.Draw(dt, camera, _clock);
    }

    public void _swap()
    {
        var t = _a;
        _a = _b;
        _b = t;
    }

    public void Dispose()
    {
        foreach (var s in DartList<TargetOutlineSlot>.Of(new TargetOutlineSlot[] { _a, _b }))
        {
            Scene.Remove(s.Node);
        }
    }

    /// <summary>
    /// Un anillo plano en XY (normal +Z) de radio 1, fino: la cresta en 1 y
    /// bordes que se desvanecen hacia 0,9 y 1,12.
    /// </summary>
    public static MeshGeometry _ringGeometry()
    {
        const long segments = 40;
        var radii = DartList<double>.Unmodifiable(new double[] { 0.9, 1.0, 1.12 });
        var alphas = DartList<double>.Unmodifiable(new double[] { 0.0, 1.0, 0.0 });
        DartList<double> pos = new DartList<double>();
        DartList<double> nor = new DartList<double>();
        DartList<double> col = new DartList<double>();
        for (long r = 0; r < radii.Length; r++)
        {
            for (long k = 0; k < segments; k++)
            {
                double t = (k * 2 * System.Math.PI) / segments;
                pos.AddAll(DartList<double>.Of(new double[] { System.Math.Cos(t) * radii[r], System.Math.Sin(t) * radii[r], 0.0 }));
                nor.AddAll(DartList<double>.Of(new double[] { 0.0, 0.0, 1.0 }));
                col.AddAll(DartList<double>.Of(new double[] { 1.0, 1.0, 1.0, alphas[r] }));
            }
        }
        DartList<long> idx = new DartList<long>();
        for (long r = 0; r < radii.Length - 1; r++)
        {
            long o = r * segments;
            long p = o + segments;
            for (long k = 0; k < segments; k++)
            {
                long n = D.Mod((k + 1), segments);
                // Las dos caras: el aro siempre mira a la cámara, pero así no
                // depende del sentido del giro.
                idx.AddAll(DartList<long>.Of(new long[] { o + k, o + n, p + k, o + n, p + n, p + k }));
                idx.AddAll(DartList<long>.Of(new long[] { o + k, p + k, o + n, o + n, p + k, p + n }));
            }
        }
        return MeshGeometry.FromArrays(positions: DartTyped.Float32ListFromList(pos), normals: DartTyped.Float32ListFromList(nor), colors: DartTyped.Float32ListFromList(col), indices: idx, bounds: new Aabb3(default(Aabb3.CtorMinMax), Vector3.Create(-1.4, -1.4, -0.1), Vector3.Create(1.4, 1.4, 0.1)), retainCpuData: false);
    }
}

public partial class TargetOutlineSlot
{
    public static readonly Vector3 _zAxis = Vector3.Create(0.0, 0.0, 1.0);
    public readonly UnlitMaterial Material;
    public global::Worldloom.Motor.Node Node;
    public object Key;
    public double Alpha = 0.0;
    public bool Placed = false;
    public readonly Vector3 _pos = new Vector3(default(Vector3.CtorZero));
    public readonly Vector3 _want = new Vector3(default(Vector3.CtorZero));
    // De trabajo: sin reservar memoria en cada cuadro.
    public readonly Vector3 _toCam = new Vector3(default(Vector3.CtorZero));
    // De trabajo: sin reservar memoria en cada cuadro.
    public readonly Vector3 _at = new Vector3(default(Vector3.CtorZero));
    // De trabajo: sin reservar memoria en cada cuadro.
    public readonly Vector3 _scale = new Vector3(default(Vector3.CtorZero));
    public readonly Quaternion _rot = Quaternion.Identity();
    public readonly Matrix4 _m = Matrix4.Identity();
    public double _radius = 0.1;
    public double _wantRadius = 0.1;

    public TargetOutlineSlot(MeshGeometry geo)
    {
        this.Material = D.Also(new UnlitMaterial(), o2_ =>
        {
            o2_.AlphaMode = AlphaMode.Blend;
            o2_.BaseColorFactor = Vector4.Create(1.0, 0.88, 0.6, 0.0);
        });
        var o3_ = new global::Worldloom.Motor.Node(name: "objetivo-borde", mesh: new Mesh(geo, Material));
        o3_.ShadowCastingMode = ShadowCastingMode.Off;
        // Fuera del reflejo del agua (como lo demás de la fase 3).
        o3_.Layers = RenderLayers.Clouds;
        o3_.Visible = false;
        Node = o3_;
    }

    public void Target(Vector3 point, double radius)
    {
        _want.SetFrom(point);
        _wantRadius = System.Math.Max(0.03, radius);
        if (!Placed)
        {
            Placed = true;
            _pos.SetFrom(_want);
            _radius = _wantRadius;
        }
    }

    public void Draw(double dt, Vector3 camera, double clock)
    {
        if (Alpha <= 0.001)
        {
            if (Node.Visible)
            {
                Node.Visible = false;
            }
            return;
        }
        // Sigue al objetivo con suavidad (los puntos llegan a 20 Hz).
        double k = 1L - System.Math.Exp((-18L) * dt);
        _pos.X += (_want.X - _pos.X) * k;
        _pos.Y += (_want.Y - _pos.Y) * k;
        _pos.Z += (_want.Z - _pos.Z) * k;
        _radius += (_wantRadius - _radius) * k;
        var toCam = _toCam;
        toCam.SetFrom(camera);
        toCam.Sub(_pos);
        double dist = toCam.Length;
        if (dist < 1e-5)
        {
            return;
        }
        toCam.Scale(1L / dist);
        // El aro va detrás del objeto (lejos de la cámara): el propio objeto
        // lo tapa donde se cruzan y solo se ve el borde alrededor de la
        // silueta, sin cubrir el cuerpo. Se agranda para verse del mismo
        // tamaño desde la cámara.
        double back = System.Math.Min(_radius * 0.9, dist * 0.5);
        var o4_ = _at;
        o4_.SetFrom(_pos);
        o4_.AddScaled(toCam, -back);
        double persp = (dist + back) / dist;
        // Respira apenas, para que se lea como luz y no como calcomanía.
        double s = _radius * TargetOutline._grow * persp * (1L + 0.03 * System.Math.Sin(clock * 3L));
        double smooth = Alpha * Alpha * (3L - 2L * Alpha);
        Material.BaseColorFactor.SetValues(1.0, 0.9, 0.65, TargetOutline._maxAlpha * smooth);
        _setFromTwo(_rot, toCam);
        _scale.SetValues(s, s, s);
        _m.SetFromTranslationRotationScale(_at, _rot, _scale);
        var o5_ = Node;
        o5_.Visible = true;
        o5_.LocalTransform = _m;
    }

    /// <summary>Gira +Z hasta [to] (unitario) sin reservar memoria.</summary>
    public static void _setFromTwo(Quaternion q, Vector3 to)
    {
        // q = (Z × to, 1 + Z·to), normalizado; con to ≈ −Z, media vuelta en X.
        double w = 1L + to.Dot(_zAxis);
        if (w < 1e-6)
        {
            q.SetValues(1.0, 0.0, 0.0, 0.0);
            return;
        }
        q.SetValues(-to.Y, to.X, 0.0, w);
        q.Normalize();
    }
}
