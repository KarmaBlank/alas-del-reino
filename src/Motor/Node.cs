namespace Worldloom.Motor;

/// <summary>
/// Una pieza de la escena: un lugar (relativo a su padre), quizás una malla,
/// y sus hijos. No sabe de Godot: anota qué cambió y el dibujante
/// (`src/Godot/Dibujante.cs`) lo recoge una vez por cuadro.
/// </summary>
public class Node
{
    public Node(string name = "", Matrix4 localTransform = null, Mesh mesh = null)
    {
        Name = name;
        _local = localTransform ?? Matrix4.Identity();
        Children = new DartList<Node>();
        Mesh = mesh;
    }

    public string Name;
    public readonly DartList<Node> Children;
    public Node Parent { get; private set; }

    /// <summary>La escena donde está, o `null` si anda suelto.</summary>
    public Scene Scene { get; private set; }
    public RenderScene InternalRenderScene => Scene?.Render;

    // ── Lo que mira el dibujante ───────────────────────────────────────

    /// <summary>Cambió algo propio (malla, si se ve, sombras…).</summary>
    public bool Changed = true;
    /// <summary>Cambió algo más abajo.</summary>
    public bool ChangedBelow = true;
    /// <summary>Lo que el dibujante guarda de este nodo.</summary>
    public object Drawn;

    public void MarkChanged()
    {
        Changed = true;
        for (var n = Parent; n != null && !n.ChangedBelow; n = n.Parent) n.ChangedBelow = true;
    }

    // ── Propiedades ────────────────────────────────────────────────────

    bool _visible = true;
    public bool Visible { get => _visible; set { if (_visible != value) { _visible = value; MarkChanged(); } } }

    bool _frustumCulled = true;
    public bool FrustumCulled { get => _frustumCulled; set { _frustumCulled = value; MarkChanged(); } }

    long _layers = 1;
    public long Layers { get => _layers; set { if (_layers != value) { _layers = value; MarkChanged(); } } }

    double _renderOrder;
    public double RenderOrder { get => _renderOrder; set { _renderOrder = value; MarkChanged(); } }

    public long LightChannelMask = 0xFF;
    public bool ShadowStatic;

    ShadowCastingMode _shadow = ShadowCastingMode.On;
    public ShadowCastingMode ShadowCastingMode { get => _shadow; set { if (_shadow != value) { _shadow = value; MarkChanged(); } } }

    Skin _skin;
    public Skin Skin { get => _skin; set { _skin = value; MarkChanged(); } }

    Mesh _mesh;
    public Mesh Mesh
    {
        get => _mesh;
        set
        {
            if (ReferenceEquals(_mesh, value)) return;
            _mesh?.Owners.Remove(this);
            _mesh = value;
            value?.Owners.Add(this);
            MarkChanged();
        }
    }

    // Solo de medición en el motor de antes.
    public static long DebugPrePassVisits, DebugViewOverrideCount;
    public static bool DebugFullPrePass;
    public object EffectiveDebugView => null;

    // ── Lugar ──────────────────────────────────────────────────────────

    Matrix4 _local;
    // Las partes tal como se dieron: así una rotación no pierde precisión.
    Vector3 _t, _s;
    Quaternion _r;

    public Matrix4 LocalTransform
    {
        get => _local;
        set { _local = value; _r = null; MarkTransformDirty(); }
    }

    public void MutateLocalTransform(System.Action<Matrix4> edit)
    {
        edit(_local);
        _r = null;
        MarkTransformDirty();
    }

    public Vector3 Position
    {
        get => _r != null ? _t.Clone() : _local.GetTranslation();
        set
        {
            _t?.SetFrom(value);
            _local.SetTranslation(value);
            MarkTransformDirty();
        }
    }

    public Quaternion Rotation
    {
        get { var (_, r, _) = Parts(); return r.Clone(); }
        set { var (t, r, s) = Parts(); r.SetFrom(value); Compose(t, r, s); }
    }

    public Vector3 Scale
    {
        get { var (_, _, s) = Parts(); return s.Clone(); }
        set { var (t, r, s) = Parts(); s.SetFrom(value); Compose(t, r, s); }
    }

    (Vector3, Quaternion, Vector3) Parts()
    {
        if (_r != null) return (_t, _r, _s);
        Vector3 t = Vector3.All(0), s = Vector3.All(0);
        var r = Quaternion.Identity();
        _local.Decompose(t, r, s);
        return (t, r, s);
    }

    void Compose(Vector3 t, Quaternion r, Vector3 s)
    {
        (_t, _r, _s) = (t, r, s);
        _local = Matrix4.Compose(t, r, s);
        MarkTransformDirty();
    }

    /// <summary>
    /// Dónde está la cámara para lo que cuelga de este nodo (las manos): su
    /// lugar se mide desde ahí y no desde el centro del planeta
    /// (`primera_persona.md` §12.3). Null: no va pegado a los ojos.
    /// </summary>
    public Vector3 EyeAt;

    /// <summary>El lugar medido desde los ojos, o null si no cuelga de ellos.</summary>
    public Matrix4 FromEye()
    {
        var m = Matrix4.Copy(LocalTransform);
        var n = this;
        for (; n.EyeAt == null; n = n.Parent)
        {
            if (n.Parent == null) return null;
            var up = Matrix4.Copy(n.Parent.LocalTransform);
            if (n.Parent.EyeAt is { } eye)
                for (var i = 0; i < 3; i++) up.Storage[12 + i] -= eye.Storage[i];
            up.Multiply(m);
            m = up;
        }
        return m;
    }

    readonly Matrix4 _world = Matrix4.Identity();
    bool _worldDirty = true;

    /// <summary>Sube cada vez que el lugar en el mundo cambia.</summary>
    public long WorldTransformVersion { get { _ = GlobalTransform; return _version; } }
    long _version;

    public Matrix4 GlobalTransform
    {
        get
        {
            if (!_worldDirty) return _world;
            _worldDirty = false;
            _version++;
            if (Parent == null) _world.SetFrom(_local);
            else
            {
                _world.SetFrom(Parent.GlobalTransform);
                _world.Multiply(_local);
            }
            return _world;
        }
        set
        {
            if (Parent == null) { LocalTransform = value; return; }
            var inverse = Matrix4.Identity();
            inverse.CopyInverse(Parent.GlobalTransform);
            inverse.Multiply(value);
            LocalTransform = inverse;
        }
    }

    public void MarkTransformDirty()
    {
        MarkChanged();
        DirtyWorld();
    }

    void DirtyWorld()
    {
        if (_worldDirty) return;
        _worldDirty = true;
        Changed = true;
        foreach (var c in Children)
        {
            ChangedBelow = true;
            c.DirtyWorld();
        }
    }

    /// <summary>
    /// Se para en [eye] mirando a [target] (el frente es +Z), sin tocar la
    /// escala.
    /// </summary>
    public void LookAtFrom(Vector3 eye, Vector3 target, Vector3 up = null)
    {
        var w = GlobalTransform.Storage;
        double Len(int i) => System.Math.Sqrt(w[i] * w[i] + w[i + 1] * w[i + 1] + w[i + 2] * w[i + 2]);
        double sx = Len(0), sy = Len(4), sz = Len(8);
        up ??= Vector3.Create(0, 1, 0);
        var f = (target - eye).Normalized();
        var r = up.Cross(f).Normalized();
        var u = f.Cross(r).Normalized();
        GlobalTransform = Matrix4.Create(
            r.X * sx, r.Y * sx, r.Z * sx, 0,
            u.X * sy, u.Y * sy, u.Z * sy, 0,
            f.X * sz, f.Y * sz, f.Z * sz, 0,
            eye.X, eye.Y, eye.Z, 1);
    }

    // ── Cajas ──────────────────────────────────────────────────────────

    /// <summary>La caja en el mundo de esta pieza con todo lo que cuelga.</summary>
    public Aabb3 CombinedWorldBounds
    {
        get
        {
            Aabb3 box = null;
            var whole = Gather(ref box);
            return whole ? box : null;
        }
    }

    bool Gather(ref Aabb3 box)
    {
        if (_mesh != null)
        {
            var b = _mesh.LocalBounds;
            if (b == null) return false;
            var w = new Aabb3(default(Aabb3.CtorCopy), b);
            w.Transform(GlobalTransform);
            if (box == null) box = w; else box.Hull(w);
        }
        foreach (var c in Children) if (!c.Gather(ref box)) return false;
        return true;
    }

    public bool IsVisibleTo(Camera camera, Size dimensions)
    {
        var b = CombinedWorldBounds;
        return b == null || camera.GetFrustum(dimensions).IntersectsWithAabb3(b);
    }

    // ── Árbol ──────────────────────────────────────────────────────────

    public void Add(Node child)
    {
        if (child.Parent != null) throw new DartException("El nodo ya tiene padre");
        Children.Add(child);
        child.Parent = this;
        child._worldDirty = false;
        child.DirtyWorld();
        child.MarkChanged();
        if (Scene != null) child.Enter(Scene);
    }

    public void AddAll(IEnumerable<Node> children)
    {
        foreach (var c in children) Add(c);
    }

    public void Remove(Node child)
    {
        if (child.Parent != this) throw new DartException("El nodo no cuelga de este");
        Children.Remove(child);
        child.Parent = null;
        child._worldDirty = false;
        child.DirtyWorld();
        if (Scene != null) child.Leave();
    }

    internal void Enter(Scene scene)
    {
        Scene = scene;
        Changed = ChangedBelow = true;
        foreach (var c in Components) c.OnMount();
        foreach (var c in Children) c.Enter(scene);
    }

    void Leave()
    {
        foreach (var c in Children) c.Leave();
        foreach (var c in Components) c.OnUnmount();
        if (Drawn != null) Scene.Gone.Add(this);
        Scene = null;
    }

    // ── Componentes ────────────────────────────────────────────────────

    public readonly List<Component> Components = [];

    public void AddComponent(Component c)
    {
        Components.Add(c);
        c.Node = this;
        MarkChanged();
        if (Scene != null) c.OnMount();
    }

    public void RemoveComponent(Component c)
    {
        if (!Components.Remove(c)) return;
        if (Scene != null) c.OnUnmount();
        MarkChanged();
    }

    public T GetComponent<T>() where T : class
    {
        foreach (var c in Components) if (c is T t) return t;
        return null;
    }

    public IEnumerable<T> GetComponents<T>() where T : class
    {
        foreach (var c in Components) if (c is T t) yield return t;
    }
}

/// <summary>Algo más que lleva un nodo: copias, una luz, una cámara.</summary>
public abstract class Component
{
    public Node Node;
    public bool Enabled = true;
    public virtual void OnMount() { }
    public virtual void OnUnmount() { }
}

public class CameraComponent(CameraProjection projection = null, bool activateOnMount = false) : Component
{
    public CameraProjection Projection = projection ?? new PerspectiveProjection();
    NodeCamera _camera;

    public void MakeActive()
    {
        if (Node?.Scene is { } s) s.Camera = _camera ??= new NodeCamera(this);
    }

    public override void OnMount()
    {
        if (activateOnMount || Node.Scene.Camera == null) MakeActive();
    }

    public override void OnUnmount()
    {
        if (_camera != null && ReferenceEquals(Node.Scene.Camera, _camera)) Node.Scene.Camera = null;
    }
}

public class PointLightComponent(PointLight light) : Component
{
    public PointLight Light = light;
    public override void OnMount() => Node.Scene.Render.Lights.Add(this);
    public override void OnUnmount() => Node.Scene.Render.Lights.Remove(this);
}

/// <summary>Un espejo plano (el agua): se dibuja la escena dada vuelta.</summary>
public class PlanarReflectorComponent(
    double resolutionScale = 0.5, long layerMask = -1, long reflectionGroupId = -1,
    double clipBias = 1e-3, Vector3 localNormal = null, int slot = 0) : Component
{
    /// <summary>Qué plano usa (0, el mar; 1, los lagos): los del mismo nunca van juntos.</summary>
    public readonly int Slot = slot;
    public double ResolutionScale = resolutionScale, ClipBias = clipBias;
    public long LayerMask = layerMask, ReflectionGroupId = reflectionGroupId;
    public readonly Vector3 LocalNormal = localNormal ?? Vector3.Create(0, 1, 0);
    /// <summary>
    /// Dónde está el agua que lee este espejo: cajas de 12 números (centro y
    /// tres medios lados). Solo se dibuja el recuadro de pantalla que ocupan, y
    /// nada si ninguna se ve. Null: no se sabe, la pantalla entera.
    /// </summary>
    public double[] Water;
    public int WaterCount;
    public override void OnMount() => Node.Scene.Render.Reflectors.Add(this);
    public override void OnUnmount() => Node.Scene.Render.Reflectors.Remove(this);
}
