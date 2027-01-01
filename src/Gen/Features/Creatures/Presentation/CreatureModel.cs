// Traducido de features/creatures/presentation/creature_model.dart.
#nullable disable
namespace Worldloom.Features.Creatures.Presentation;


/// <summary>
/// Lo que sale del isolate: vértices intercalados, índices y marcos de
/// reposo (`criaturas.md` §10.2: armar una malla no frena el cuadro).
/// </summary>
public partial class CreatureMeshData
{
    public readonly float[] Main;
    public readonly float[] Glow;
    public readonly System.Array MainIdx;
    public readonly System.Array GlowIdx;
    public readonly double[] Rest;
    public readonly long JointCount;

    public CreatureMeshData(float[] main, System.Array mainIdx, float[] glow, System.Array glowIdx, double[] rest, long jointCount)
    {
        this.Main = main;
        this.MainIdx = mainIdx;
        this.Glow = glow;
        this.GlowIdx = glowIdx;
        this.Rest = rest;
        this.JointCount = jointCount;
    }

    public static CreatureMeshData Build(long species, long seed, bool reduced, double growth = 1.0, double rareOdds = 0.00390625)
    {
        var g = CreatureGenome.Create(CreatureFamilyLib.SpeciesByNumber(species), seed, growth: growth, rareOdds: rareOdds);
        return Of(g, reduced);
    }

    /// <summary>
    /// La malla de un genoma ya armado (la fauna, `fauna_por_planeta.md`
    /// §6: especies fuera del Códice).
    /// </summary>
    public static CreatureMeshData Of(CreatureGenome g, bool reduced)
    {
        var m = new CreatureMesh(g, reduced: reduced);
        return new CreatureMeshData(m.Main.Interleaved(), m.Main.Indices(), m.Glow.Interleaved(), m.Glow.Indices(), DartTyped.Float64ListFromList(m.RestFrames), m.Body.Joints.Length);
    }

    /// <summary>Arma la malla en un isolate.</summary>
    public static Task<CreatureMeshData> BuildAsync(long species, long seed, bool reduced, double growth = 1.0, double rareOdds = 0.00390625)
    {
        return WorkerPool.Heavy.Run((object _1) => Build(species, seed, reduced, growth, rareOdds), null);
    }

    /// <summary>[of] en un isolate.</summary>
    public static Task<CreatureMeshData> OfAsync(CreatureGenome g, bool reduced)
    {
        return WorkerPool.Heavy.Run((object _1) => Of(g, reduced), null);
    }
}

/// <summary>
/// Una criatura dibujada (`criaturas.md` §4.6): una malla con skinning
/// (1 llamada de dibujo, 2 si brilla) y un nodo por articulación. Cada
/// cuadro se le pasan los marcos que calcula su cuerpo procedural.
/// </summary>
public partial class CreatureModel
{
    /// <summary>
    /// Modo de prueba (`--silueta`): todo en negro plano, para juzgar el
    /// contorno (`fauna_por_planeta.md` §6).
    /// </summary>
    public static bool Silhouette = false;
    public readonly CreatureCrowd Crowd;
    public readonly Vector3 GlowColor;
    /// <summary>
    /// Los marcos de sus huesos en el mundo y el inverso del reposo, 16
    /// números por hueso.
    /// </summary>
    private float[] _worldLate;
    private bool _worldLateSet;
    public float[] _world
    {
        get
        {
            if (!_worldLateSet) { _worldLate = new float[Data.JointCount * 16]; _worldLateSet = true; }
            return _worldLate;
        }
        set { _worldLate = value; _worldLateSet = true; }
    }
    private float[] _inverseLate;
    private bool _inverseLateSet;
    public float[] _inverse
    {
        get
        {
            if (!_inverseLateSet) { _inverseLate = new float[Data.JointCount * 16]; _inverseLateSet = true; }
            return _inverseLate;
        }
        set { _inverseLate = value; _inverseLateSet = true; }
    }
    // ── Lo que lee la manada ───────────────────────────────────────────
    public bool InCrowd = false;
    public CrowdSlot Slot;
    public bool _moved = true;
    public bool _posed = false;
    public Node _ownBody;
    public readonly CreatureMeshData Data;
    public readonly Node Root = new Node(name: "criatura");
    public readonly PhysicallyBasedMaterial _body = BodyMaterial();
    public double _flashShown = 0.0;
    public double _wet = 0.0;
    public readonly DartList<Node> _joints = new DartList<Node>();
    public readonly DartList<Node> _meshes = new DartList<Node>();
    public bool _shadow = false;

    /// <summary>
    /// Con [crowd], el cuerpo se dibuja junto con las demás
    /// (`rendimiento.md` §10.17); sin ella, por su cuenta.
    /// </summary>
    public CreatureModel(CreatureMeshData data, Vector3 glowColor, CreatureCrowd crowd = null)
    {
        this.Data = data;
        this.GlowColor = glowColor;
        this.Crowd = crowd;
        for (long j = 0; j < Data.JointCount; j++)
        {
            var rest = _matrix(Data.Rest, j, 1.0, null);
            _world.SetRange(j * 16, j * 16 + 16, rest.Storage);
            _inverse.SetRange(j * 16, j * 16 + 16, Matrix4.Inverted(rest).Storage);
        }
        if (_alone || Data.Glow.IsNotEmpty)
        {
            _buildRig();
        }
    }

    /// <summary>Lo del cuerpo opaco, igual en todas.</summary>
    public static PhysicallyBasedMaterial BodyMaterial()
    {
        var o1_ = new PhysicallyBasedMaterial();
        o1_.BaseColorFactor = Vector4.Create(1.0, 1.0, 1.0, 1.0);
        o1_.VertexColorWeight = 1.0;
        o1_.EmissiveFactor = Vector4.Create(0.03, 0.028, 0.025, 1.0);
        o1_.RoughnessFactor = 0.85;
        o1_.LeafSway = 0.03;
        return o1_;
    }

    /// <summary>Si su cuerpo va en la malla común en este cuadro.</summary>
    public bool JoinsCrowd
    {
        get => (!_alone) && _posed;
    }

    /// <summary>Si se movió desde la última vez que se preguntó.</summary>
    public bool TakeMoved()
    {
        bool m = _moved;
        _moved = false;
        return m;
    }

    /// <summary>Sus matrices de hueso (mundo × inverso del reposo) en [out].</summary>
    public void WriteJoints(float[] @out, long at)
    {
        float[] a = _world;
        float[] b = _inverse;
        for (long o = 0; o < a.Length; o += 16L)
        {
            double a0 = (double)a[o];
            double a1 = (double)a[o + 1];
            double a2 = (double)a[o + 2];
            double a3 = (double)a[o + 3];
            double a4 = (double)a[o + 4];
            double a5 = (double)a[o + 5];
            double a6 = (double)a[o + 6];
            double a7 = (double)a[o + 7];
            double a8 = (double)a[o + 8];
            double a9 = (double)a[o + 9];
            double a10 = (double)a[o + 10];
            double a11 = (double)a[o + 11];
            double a12 = (double)a[o + 12];
            double a13 = (double)a[o + 13];
            double a14 = (double)a[o + 14];
            double a15 = (double)a[o + 15];
            for (long c = o; c < o + 16; c += 4L)
            {
                double x = (double)b[c];
                double y = (double)b[c + 1];
                double z = (double)b[c + 2];
                double w = (double)b[c + 3];
                @out[at + c] = (float)(a0 * x + a4 * y + a8 * z + a12 * w);
                @out[at + c + 1] = (float)(a1 * x + a5 * y + a9 * z + a13 * w);
                @out[at + c + 2] = (float)(a2 * x + a6 * y + a10 * z + a14 * w);
                @out[at + c + 3] = (float)(a3 * x + a7 * y + a11 * z + a15 * w);
            }
        }
    }

    /// <summary>
    /// Con un tinte del momento (o sin manada) se dibuja sola: el material de
    /// la manada es de todas.
    /// </summary>
    public bool _alone
    {
        get => (Crowd is null) || Silhouette || (_flashShown != 0) || (_wet != 0);
    }

    /// <summary>Sus nodos y mallas propias; solo si hacen falta.</summary>
    public void _buildRig()
    {
        if (_joints.IsNotEmpty)
        {
            return;
        }
        var skin = new Skin();
        for (long j = 0; j < Data.JointCount; j++)
        {
            var node = new Node(name: $"criatura-j{j}");
            node.LocalTransform = new Matrix4(default(Matrix4.CtorFromFloat32List), _world.Sublist(j * 16, j * 16 + 16));
            skin.Joints.Add(node);
            skin.InverseBindMatrices.Add(new Matrix4(default(Matrix4.CtorFromFloat32List), _inverse.Sublist(j * 16, j * 16 + 16)));
            _joints.Add(node);
            Root.Add(node);
        }
        var body = _body;
        var glow = new PhysicallyBasedMaterial();
        glow.BaseColorFactor = Vector4.Create(1.0, 1.0, 1.0, 1.0);
        glow.VertexColorWeight = 1.0;
        glow.EmissiveFactor = Vector4.Create(GlowColor.X * 0.9, GlowColor.Y * 0.9, GlowColor.Z * 0.9, 1.0);
        glow.RoughnessFactor = 0.5;
        if (Silhouette)
        {
            foreach (var m in DartList<PhysicallyBasedMaterial>.Of(new PhysicallyBasedMaterial[] { body, glow }))
            {
                m.BaseColorFactor = Vector4.Create(0.0, 0.0, 0.0, 1.0);
                m.VertexColorWeight = 0.0;
                m.EmissiveFactor = Vector4.Create(0.0, 0.0, 0.0, 1.0);
                m.RoughnessFactor = 1.0;
            }
        }
        foreach (var it2_ in DartList<(float[], System.Array, PhysicallyBasedMaterial, bool)>.Of(new (float[], System.Array, PhysicallyBasedMaterial, bool)[]
        {
            (Data.Main, Data.MainIdx, body, true),
            (Data.Glow, Data.GlowIdx, glow, false),
        }))
        {
            var verts = it2_.Item1;
            var idx = it2_.Item2;
            var material = it2_.Item3;
            bool isBody = it2_.Item4;
            long count = D.DivInt(verts.Length, 26);
            if (count == 0)
            {
                continue;
            }
            var geometry = new SkinnedGeometry();
            geometry.UploadVertexData(verts, count, idx, indexType: (idx is ushort[]) ? IndexType.Int16 : IndexType.Int32);
            var node = new Node(mesh: new Mesh(geometry, material));
            node.Skin = skin;
            // Presupuesto (§10): sin sombra salvo las cercanas ([castShadow])
            // y fuera del reflejo del agua (esa capa no entra en el espejo).
            node.ShadowCastingMode = _shadow ? ShadowCastingMode.On : ShadowCastingMode.Off;
            node.Layers = RenderLayers.Clouds;
            if (isBody)
            {
                node.Visible = _alone;
                _ownBody = node;
            }
            _meshes.Add(node);
            Root.Add(node);
        }
    }

    /// <summary>Pasa el cuerpo de la manada a lo propio o al revés, en el mismo cuadro.</summary>
    public void _chooseBody()
    {
        bool alone = _alone;
        if (alone)
        {
            _buildRig();
        }
        if (_ownBody is var s3_ && s3_ is { } t4_ && t4_ is var n && (n.Visible != alone))
        {
            n.Visible = alone;
        }
    }

    /// <summary>
    /// El destello de un golpe (`combate.md` §4.6.1): [k] 0–1 suma un
    /// brillo del color ([r], [g], [b]) a toda la malla. 0 lo apaga.
    /// </summary>
    public void Flash(double k, double r, double g, double b)
    {
        if (Silhouette || (k == _flashShown) && (k == 0))
        {
            return;
        }
        _flashShown = k;
        _setEmissive(r * k, g * k, b * k);
        _chooseBody();
    }

    /// <summary>
    /// Relleno ambiental en el agua (`fauna_por_planeta.md` §6.2): el agua
    /// devuelve luz fría desde abajo, así el lado en sombra de una manta no
    /// queda negro. [w] 0–1 (fuera del agua, 0). Un uniforme, sin costo.
    /// </summary>
    /// <param name="light">Cuánta luz hay (0 noche, 1 día): sin ella el agua no devuelve nada. Fijo, de noche la dejaba gris y encendida.</param>
    public void WetFill(double w, double light = 1.0)
    {
        if (Silhouette)
        {
            return;
        }
        double q = D.RoundToDouble((w * light * 20L)) / 20L;
        if (q == _wet)
        {
            return;
        }
        _wet = q;
        // Con un destello encendido, lo pone el destello al apagarse.
        if (_flashShown == 0)
        {
            _setEmissive(0.0, 0.0, 0.0);
        }
        _chooseBody();
    }

    public void _setEmissive(double r, double g, double b)
    {
        _body.EmissiveFactor = Vector4.Create(0.03 + 0.07 * _wet + r, 0.028 + 0.1 * _wet + g, 0.025 + 0.12 * _wet + b, 1.0);
    }

    /// <summary>Llamadas de dibujo por pase (1, o 2 si tiene partes que brillan).</summary>
    public long DrawCost
    {
        get => (Data.Main.IsEmpty ? 0L : 1L) + (Data.Glow.IsEmpty ? 0L : 1L);
    }

    public bool CastShadow
    {
        get => _shadow;
        set
        {
            if (@value == _shadow)
            {
                return;
            }
            _shadow = @value;
            foreach (var m in _meshes)
            {
                m.ShadowCastingMode = @value ? ShadowCastingMode.On : ShadowCastingMode.Off;
            }
        }
    }

    /// <summary>
    /// Pone cada articulación en su marco. [fade] (0–1) achica todo hacia
    /// [center]: así aparece y se va sin saltos (como los avatares del coop).
    /// </summary>
    public void Pose(double[] frames, double fade, Vector3 center)
    {
        for (long j = 0; j < Data.JointCount; j++)
        {
            _frame(frames, j, fade, center, _world, j * 16);
        }
        _moved = _posed = true;
        if (Crowd is { } t5_) t5_.Add(this);
        // Sin cierres ni matrices nuevas por cuadro: se escribe en la matriz
        // del nodo y se reasigna (eso la marca sucia).
        for (long j = 0; j < _joints.Length; j++)
        {
            var node = _joints[j];
            var m = node.LocalTransform;
            m.Storage.SetRange(0L, 16L, _world, j * 16);
            node.LocalTransform = m;
        }
    }

    public static Matrix4 _matrix(double[] f, long j, double scale, Vector3 center)
    {
        var m = new Matrix4(default(Matrix4.CtorZero));
        _frame(f, j, scale, center, m.Storage, 0L);
        return m;
    }

    public static void _frame(double[] f, long j, double scale, Vector3 center, float[] s, long at)
    {
        long o = j * 12;
        double px = f[o];
        double py = f[o + 1];
        double pz = f[o + 2];
        if ((center is not null) && (scale != 1))
        {
            px = center.X + (px - center.X) * scale;
            py = center.Y + (py - center.Y) * scale;
            pz = center.Z + (pz - center.Z) * scale;
        }
        s[at] = (float)(f[o + 3] * scale);
        s[at + 1] = (float)(f[o + 4] * scale);
        s[at + 2] = (float)(f[o + 5] * scale);
        s[at + 3] = (float)(0.0);
        s[at + 4] = (float)(f[o + 6] * scale);
        s[at + 5] = (float)(f[o + 7] * scale);
        s[at + 6] = (float)(f[o + 8] * scale);
        s[at + 7] = (float)(0.0);
        s[at + 8] = (float)(f[o + 9] * scale);
        s[at + 9] = (float)(f[o + 10] * scale);
        s[at + 10] = (float)(f[o + 11] * scale);
        s[at + 11] = (float)(0.0);
        s[at + 12] = (float)(px);
        s[at + 13] = (float)(py);
        s[at + 14] = (float)(pz);
        s[at + 15] = (float)(1.0);
    }

    public void Dispose()
    {
        if (Root.Parent is { } t6_) t6_.Remove(Root);
    }
}
