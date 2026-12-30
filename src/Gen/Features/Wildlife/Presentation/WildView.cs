// Traducido de features/wildlife/presentation/wild_view.dart.
#nullable disable
namespace Worldloom.Features.Wildlife.Presentation;


/// <summary>
/// Una tanda de piezas que se rellena cada cuadro (`pesca_y_cocina.md`
/// §10): 1 draw sin importar cuántas piezas. Sin piezas, se esconde.
/// Sin `Matrix4` nuevas por cuadro: una matriz de trabajo que el motor
/// copia.
/// </summary>
public partial class PartBatch
{
    public readonly InstancedMesh Mesh;
    public global::Worldloom.Motor.Node Node;
    public long _count = 0;
    public long _used = 0;
    public readonly DartList<long> _colorKey = new DartList<long>();
    /// <summary>
    /// La última matriz de cada pieza (16 por pieza): si no cambió no se
    /// toca, y si no cambia ninguna el motor no re-empaca la tanda ni
    /// recalcula su caja (rendimiento, 2026-12-14: ~9 % del hilo volando).
    /// </summary>
    public float[] _last = new float[0L];
    public readonly Matrix4 _m = Matrix4.Identity();
    public readonly Vector4 _c = new Vector4(default(Vector4.CtorZero));

    public PartBatch(MeshGeometry geo, Material mat, bool shadow)
    {
        this.Mesh = new InstancedMesh(geometry: geo, material: mat);
        var o1_ = new global::Worldloom.Motor.Node(name: "fase8");
        o1_.AddComponent(new InstancedMeshComponent(Mesh));
        o1_.ShadowCastingMode = shadow ? ShadowCastingMode.On : ShadowCastingMode.Off;
        o1_.Layers = WildViewLib._noReflection;
        o1_.Visible = false;
        Node = o1_;
    }

    /// <summary>Empieza un cuadro.</summary>
    public void Begin()
    {
        _used = 0L;
    }

    /// <summary>
    /// Agrega una pieza con la matriz armada en [matrix] y color [rgb]
    /// (hex) × [shade].
    /// </summary>
    public void _put(Matrix4 matrix, long rgb, double shade)
    {
        long i = _used++;
        long key = rgb ^ (D.Shl(D.Round((shade * 255L)), 24));
        float[] src = matrix.Storage;
        if (i >= _count)
        {
            _rgb(rgb, shade);
            Mesh.AddInstance(matrix, color: _c);
            _count++;
            _colorKey.Add(key);
            if (_last.Length < _count * 16)
            {
                float[] grown = new float[System.Math.Max(64L, _count * 32)];
                grown.SetRange(0L, _last.Length, _last);
                _last = grown;
            }
            _last.SetRange(i * 16, i * 16 + 16, src);
            return;
        }
        long o = i * 16;
        bool same = true;
        for (long j = 0; j < 16; j++)
        {
            if ((double)_last[o + j] != (double)src[j])
            {
                same = false;
                break;
            }
        }
        if (!same)
        {
            _last.SetRange(o, o + 16, src);
            Mesh.SetInstanceTransform(i, matrix);
        }
        if (_colorKey[i] != key)
        {
            _colorKey[i] = key;
            _rgb(rgb, shade);
            Mesh.SetInstanceColor(i, _c);
        }
    }

    public void _rgb(long rgb, double shade)
    {
        _c.SetValues(((double)((D.Shr(rgb, 16)) & 255) / 255) * shade, ((double)((D.Shr(rgb, 8)) & 255) / 255) * shade, ((double)(rgb & 255) / 255) * shade, 1.0);
    }

    /// <summary>Termina el cuadro: quita las que sobran (desde el final).</summary>
    public void End()
    {
        while (_count > _used)
        {
            _count--;
            _colorKey.RemoveLast();
            Mesh.RemoveInstanceAt(_count);
        }
        Node.Visible = _count > 0;
    }

    /// <summary>
    /// Una pieza [p] de un cuerpo con base (derecha [r], arriba [u],
    /// adelante [f]) en [at], escalada por [k] (fundido).
    /// </summary>
    public void Part(PartPose p, Vector3 at, Vector3 r, Vector3 u, Vector3 f, double k, long rgb, double shade)
    {
        // O = Y(yaw)·X(pitch)·Z(roll), columnas en el marco del animal.
        // Muchas piezas no giran en algún eje: sin seno ni coseno ahí.
        double yaw = p.Yaw;
        double pitch = p.Pitch;
        double roll = p.Roll;
        double cy = (yaw == 0) ? 1.0 : System.Math.Cos(yaw);
        double sy = (yaw == 0) ? 0.0 : System.Math.Sin(yaw);
        double cx = (pitch == 0) ? 1.0 : System.Math.Cos(pitch);
        double sx = (pitch == 0) ? 0.0 : System.Math.Sin(pitch);
        double cz = (roll == 0) ? 1.0 : System.Math.Cos(roll);
        double sz = (roll == 0) ? 0.0 : System.Math.Sin(roll);
        // X·Z
        double a00 = cz;
        double a01 = -sz;
        double a02 = 0.0;
        double a10 = cx * sz;
        double a11 = cx * cz;
        double a12 = -sx;
        double a20 = sx * sz;
        double a21 = sx * cz;
        double a22 = cx;
        // Y·(X·Z)
        double o00 = cy * a00 + sy * a20;
        double o01 = cy * a01 + sy * a21;
        double o02 = cy * a02 + sy * a22;
        double o10 = a10;
        double o11 = a11;
        double o12 = a12;
        double o20 = (-sy) * a00 + cy * a20;
        double o21 = (-sy) * a01 + cy * a21;
        double o22 = (-sy) * a02 + cy * a22;
        float[] s = _m.Storage;
        double scaleX = p.Sx * k;
        double scaleY = p.Sy * k;
        double scaleZ = p.Sz * k;
        // Columna j del mundo = base · O[:, j] · escala j.
        void col(long o, double x, double y, double z, double sc)
        {
            s[o] = (float)((r.X * x + u.X * y + f.X * z) * sc);
            s[o + 1] = (float)((r.Y * x + u.Y * y + f.Y * z) * sc);
            s[o + 2] = (float)((r.Z * x + u.Z * y + f.Z * z) * sc);
            s[o + 3] = (float)(0.0);
        }
        col(0L, o00, o10, o20, scaleX);
        col(4L, o01, o11, o21, scaleY);
        col(8L, o02, o12, o22, scaleZ);
        double px = p.X * k;
        double py = p.Y * k;
        double pz = p.Z * k;
        s[12] = (float)(at.X + r.X * px + u.X * py + f.X * pz);
        s[13] = (float)(at.Y + r.Y * px + u.Y * py + f.Y * pz);
        s[14] = (float)(at.Z + r.Z * px + u.Z * py + f.Z * pz);
        s[15] = (float)(1.0);
        _put(_m, rgb, shade);
    }

    /// <summary>
    /// Un paño de cuatro puntas ([a] [b] arriba, [c] [d] abajo) de grosor
    /// [thick]: el tubo aplastado, un poco más grande para que no se vean
    /// juntas (la vela de una balsa).
    /// </summary>
    public void Panel(Vector3 a, Vector3 b, Vector3 c, Vector3 d, double thick, long rgb)
    {
        var x = (b - a + d - c) * 0.27;
        var y = (c - a + d - b) * 0.27;
        var n = x.Cross(y);
        if (n.Length2 < 1e-14)
        {
            return;
        }
        n.Scale(thick / n.Length);
        var o = (a + b + c + d) * 0.25;
        _m.SetValues(x.X, x.Y, x.Z, 0.0, y.X, y.Y, y.Z, 0.0, n.X, n.Y, n.Z, 0.0, o.X, o.Y, o.Z, 1.0);
        _put(_m, rgb, 1.0);
    }

    /// <summary>Una pieza estirada de [a] a [b] (la línea de pesca) con radio [rad].</summary>
    public void Stretch(Vector3 a, Vector3 b, double rad, long rgb)
    {
        float[] s = _m.Storage;
        double dx = (b.X - a.X) / 2L;
        double dy = (b.Y - a.Y) / 2L;
        double dz = (b.Z - a.Z) / 2L;
        double len = System.Math.Sqrt(dx * dx + dy * dy + dz * dz);
        if (len < 1e-7)
        {
            return;
        }
        // Dos ejes perpendiculares a la línea.
        double px = -dz;
        double py = 0.0;
        double pz = dx;
        double pl = System.Math.Sqrt(px * px + pz * pz);
        if (pl < 1e-9)
        {
            px = 1.0;
            pz = 0.0;
            pl = 1.0;
        }
        px /= pl;
        pz /= pl;
        double ux = dy * pz - dz * py;
        double uy = dz * px - dx * pz;
        double uz = dx * py - dy * px;
        double ul = System.Math.Sqrt(ux * ux + uy * uy + uz * uz);
        s[0] = (float)(px * rad);
        s[1] = (float)(py * rad);
        s[2] = (float)(pz * rad);
        s[3] = (float)(0.0);
        s[4] = (float)(dx);
        s[5] = (float)(dy);
        s[6] = (float)(dz);
        s[7] = (float)(0.0);
        s[8] = (float)((ux / ul) * rad);
        s[9] = (float)((uy / ul) * rad);
        s[10] = (float)((uz / ul) * rad);
        s[11] = (float)(0.0);
        s[12] = (float)(a.X + dx);
        s[13] = (float)(a.Y + dy);
        s[14] = (float)(a.Z + dz);
        s[15] = (float)(1.0);
        _put(_m, rgb, 1.0);
    }

    /// <summary>Una esfera de radio [rad] en [at] (la boya).</summary>
    public void Ball(Vector3 at, double rad, long rgb)
    {
        _m.SetIdentity();
        float[] s = _m.Storage;
        s[0] = (float)(rad);
        s[5] = (float)(rad);
        s[10] = (float)(rad);
        s[12] = (float)(at.X);
        s[13] = (float)(at.Y);
        s[14] = (float)(at.Z);
        _put(_m, rgb, 1.0);
    }
}

/// <summary>
/// La vista de la fase 8: animales de tierra y aves (1 draw, con sombra),
/// peces, mariposas, boya y línea (1 draw, sin sombra), luciérnagas
/// (1 draw sin luz) y la caña en la mano (§10 y §13.6).
/// </summary>
public partial class WildView
{
    public static readonly PhysicallyBasedMaterial _reelMat = D.Also(new PhysicallyBasedMaterial(), o2_ =>
    {
        o2_.BaseColorFactor = Vector4.Create(0.42, 0.44, 0.48, 1.0);
        o2_.MetallicFactor = 0.6;
        o2_.RoughnessFactor = 0.45;
    });
    public static readonly PhysicallyBasedMaterial _rodMat = D.Also(new PhysicallyBasedMaterial(), o3_ =>
    {
        o3_.BaseColorFactor = Vector4.Create(0.55, 0.38, 0.2, 1.0);
        o3_.RoughnessFactor = 0.8;
    });
    public readonly Node Root = new Node(name: "fase8-raiz");
    /// <summary>
    /// [land] se rehace cada cuadro (los cercanos, trampas, aves chicas);
    /// [landFar], los animales lejanos, solo cada 3 cuadros
    /// (`WildController`).
    /// </summary>
    public PartBatch Land;
    /// <summary>
    /// [land] se rehace cada cuadro (los cercanos, trampas, aves chicas);
    /// [landFar], los animales lejanos, solo cada 3 cuadros
    /// (`WildController`).
    /// </summary>
    public PartBatch LandFar;
    /// <summary>
    /// [land] se rehace cada cuadro (los cercanos, trampas, aves chicas);
    /// [landFar], los animales lejanos, solo cada 3 cuadros
    /// (`WildController`).
    /// </summary>
    public PartBatch Water;
    /// <summary>
    /// [land] se rehace cada cuadro (los cercanos, trampas, aves chicas);
    /// [landFar], los animales lejanos, solo cada 3 cuadros
    /// (`WildController`).
    /// </summary>
    public PartBatch Glow;
    public Node RodInHand;
    public Node RodTip;
    public Node RodView;
    public Node Reel;

    public WildView(Scene scene)
    {
        var geo = WildViewLib._geo(PartMesh.Ellipsoid());
        var mat = new PhysicallyBasedMaterial();
        mat.BaseColorFactor = Vector4.Create(1.0, 1.0, 1.0, 1.0);
        mat.VertexColorWeight = 1.0;
        mat.RoughnessFactor = 0.9;
        Land = new PartBatch(geo, mat, shadow: true);
        LandFar = new PartBatch(geo, mat, shadow: true);
        Water = new PartBatch(geo, mat, shadow: false);
        // Luciérnagas (§13.2): sin luz, brillan solas con el bloom.
        var glowMat = new UnlitMaterial();
        glowMat.VertexColorWeight = 1.0;
        Glow = new PartBatch(geo, glowMat, shadow: false);
        var o4_ = Root;
        o4_.Add(Land.Node);
        o4_.Add(LandFar.Node);
        o4_.Add(Water.Node);
        o4_.Add(Glow.Node);
        // La caña: la misma malla, estirada (una vara fina de ~0,13 u).
        var o5_ = new Node(name: "cana", mesh: new Mesh(geo, _rodMat));
        o5_.ShadowCastingMode = ShadowCastingMode.Off;
        o5_.Layers = WildViewLib._noReflection;
        o5_.Visible = false;
        o5_.Position = Vector3.Create(0.0, -0.1, 0.02);
        // El doble de largo que antes (§4.2.5): se lee en 3.ª persona.
        o5_.Scale = Vector3.Create(0.0035, 0.11, 0.0035);
        RodInHand = o5_;
        var o6_ = new Node(name: "punta");
        o6_.Position = Vector3.Create(0.0, -1.0, 0.0);
        RodTip = o6_;
        RodInHand.Add(RodTip);
        var o7_ = new Node(name: "cana-vista", mesh: new Mesh(geo, _rodMat));
        o7_.ShadowCastingMode = ShadowCastingMode.Off;
        o7_.Layers = WildViewLib._noReflection;
        o7_.Visible = false;
        o7_.Scale = Vector3.Create(0.003, 0.065, 0.003);
        RodView = o7_;
        Root.Add(RodView);
        // El carrete de la caña de la mano (§4.2.3): un disco bajo el palo,
        // cerca del puño, con la manivela que gira al recoger. En unidades de
        // la malla `held` de la caña (la cuelga `WildController`).
        var o8_ = new Node(name: "carrete");
        o8_.Position = Vector3.Create(0.0, -0.035, -0.011);
        Reel = o8_;
        Node piece(Vector3 at, Vector3 size, Material m)
        {
            var o9_ = new Node(mesh: new Mesh(geo, m));
            o9_.ShadowCastingMode = ShadowCastingMode.Off;
            o9_.Layers = RenderLayers.Clouds;
            o9_.Position = at;
            o9_.Scale = size;
            return o9_;
        }
        var o10_ = Reel;
        o10_.Add(piece(new Vector3(default(Vector3.CtorZero)), Vector3.Create(0.0025, 0.008, 0.008), _reelMat));
        o10_.Add(piece(Vector3.Create(0.0042, 0.0065, 0.0), Vector3.All(0.0018), _rodMat));
        o10_.Add(piece(Vector3.Create(0.003, 0.0032, 0.0), Vector3.Create(0.0012, 0.0036, 0.0012), _reelMat));
        scene.Add(Root);
    }

    public void Dispose()
    {
        if (Root.Parent is { } t11_) t11_.Remove(Root);
    }
}
public static partial class WildViewLib
{
    /// <summary>
    /// Todo lo de la fase 8 queda fuera del reflejo del agua (presupuesto):
    /// la capa que el reflejo ya excluye.
    /// </summary>
    public const long _noReflection = 4;

    public static MeshGeometry _geo(MeshArrays m)
    {
        return MeshGeometry.FromArrays(positions: m.Positions, normals: m.Normals, colors: m.Colors, indices: D.Wide(m.Indices), bounds: m.Bounds, retainCpuData: false);
    }
}
