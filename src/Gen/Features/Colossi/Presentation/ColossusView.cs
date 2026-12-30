// Traducido de features/colossi/presentation/colossus_view.dart.
#nullable disable
namespace Worldloom.Features.Colossi.Presentation;


/// <summary>
/// La tortuga colosal dibujada (`colosales.md` §7.2): dos mallas con
/// *skinning* sobre las mismas 12 articulaciones (cerca, con sombra;
/// lejos, liviana y sin sombra) que se funden por distancia, y una tanda
/// instanciada de polvo. ≤ 4 llamadas de dibujo; casi siempre 1.
/// </summary>
public partial class ColossusView
{
    /// <summary>
    /// Cuánto oscurece la sombra del de cielo en el centro (1 = como bajo
    /// una nube; `colosales.md` §12.3).
    /// </summary>
    public const double ShadowStrength = 1.0;
    /// <summary>
    /// `--sombra-titan-vieja`: como antes (el cuerpo proyecta la sombra del
    /// motor y no hay sombra en los materiales), para comparar en fotos.
    /// </summary>
    public static bool OldSkyShadow = false;
    /// <summary>
    /// Retardo del centro y el rumbo de la sombra (s): sigue al titán sin
    /// su vaivén ni su aleteo.
    /// </summary>
    public const double _shadowLag = 2.0;
    /// <summary>Dónde empieza a fundirse de lejos (u de la cámara).</summary>
    public const double ShadowFadeIn = 2200.0;
    /// <summary>
    /// Distancias del fundido (§7.2): cerca ↔ lejos, y lejos ↔ nada (antes
    /// del plano lejano de la cámara, 4000 u).
    /// </summary>
    public const double NearIn = 1000.0;
    /// <summary>
    /// Distancias del fundido (§7.2): cerca ↔ lejos, y lejos ↔ nada (antes
    /// del plano lejano de la cámara, 4000 u).
    /// </summary>
    public const double NearOut = 1200.0;
    public const double FarIn = 3500.0;
    public const double FarOut = 3800.0;
    /// <summary>El polvo solo si la pisada está a menos de esto.</summary>
    public const double DustReach = 1500.0;
    public const long _maxPuffs = 64;
    public static readonly Matrix4 _zero = new Matrix4(default(Matrix4.CtorZero));
    public Vector3 _shadowUp;
    public Vector3 _shadowFwd;
    /// <summary>
    /// La sombra que puso [groundShadow] (centro, radio, fuerza): para las
    /// notas de las fotos.
    /// </summary>
    public (Vector3, double, double)? ShadowNow;
    public readonly ColossusMeshData Data;
    public readonly Node Root = new Node(name: "colosal");
    public readonly DartList<Node> _joints = new DartList<Node>();
    public Node _near;
    public Node _far;
    public Node _dustNode;
    public InstancedMesh _dust;
    public readonly DartList<Puff> _puffs = new DartList<Puff>();
    public long _nextPuff = 0;
    public readonly DartRandom _rng = new DartRandom(18L);
    public readonly PhysicallyBasedMaterial _nearMat = _skinMaterial();
    public readonly PhysicallyBasedMaterial _farMat = _skinMaterial();
    public readonly UnlitMaterial _dustMat = D.Also(new UnlitMaterial(), o1_ =>
    {
        o1_.AlphaMode = AlphaMode.Blend;
        o1_.BaseColorFactor = Vector4.Create(1.0, 1.0, 1.0, 1.0);
    });
    public readonly Matrix4 _m = Matrix4.Identity();
    public readonly Vector4 _c = new Vector4(default(Vector4.CtorZero));

    public ColossusView(ColossusMeshData data, bool skyShadow = false, Vector3 skyFill = null)
    {
        this.Data = data;
        // Relleno de cielo (`fauna_por_planeta.md` §7.1): los voladores del
        // planeta no se ven negros a contraluz.
        if (skyFill is not null)
        {
            foreach (var m in DartList<PhysicallyBasedMaterial>.Of(new PhysicallyBasedMaterial[] { _nearMat, _farMat }))
            {
                m.EmissiveFactor = Vector4.Create(skyFill.X, skyFill.Y, skyFill.Z, 1.0);
            }
        }
        // Casilla 0: el relleno de siempre; casilla 1: su luz (§12.6.7).
        foreach (var m in new[] { _nearMat, _farMat })
        {
            var base0 = m.EmissiveFactor;
            byte[] texels = new byte[32];
            for (var k = 0; k < 3; k++)
            {
                texels[k] = (byte)D.Round(TravelerModel._linearToSrgb(base0[k]) * 255);
                texels[4 + k] = (byte)D.Round(TravelerModel._linearToSrgb(Data.Glow[k] * Data.Glow[k] * 0.4) * 255);
            }
            for (var i = 0; i < 8; i++) texels[i * 4 + 3] = 255;
            m.EmissiveFactor = Vector4.Create(1.0, 1.0, 1.0, 1.0);
            m.EmissiveTexture = Texture2D.FromPixels(texels, 8L, 1L, content: TextureContent.Data, sampling: new TextureSampling(mipmaps: false, minFilter: MinMagFilter.Nearest, magFilter: MinMagFilter.Nearest, addressMode: SamplerAddressMode.ClampToEdge));
        }
        var skin = new Skin();
        for (long j = 0; j < (D.DivInt(Data.Rest.Length, 12)); j++)
        {
            var node = new Node(name: $"colosal-j{j}");
            var rest = new Matrix4(default(Matrix4.CtorZero));
            _matrix(Data.Rest, j, rest);
            node.LocalTransform = rest.Clone();
            skin.Joints.Add(node);
            skin.InverseBindMatrices.Add(Matrix4.Inverted(rest));
            _joints.Add(node);
            Root.Add(node);
        }
        // Los del cielo no proyectan la sombra del motor: a 450 u del suelo
        // salía recortada y temblando; la suya es la mancha suave (§12.3).
        _near = _mesh(Data.Near, Data.NearIdx, _nearMat, skin, shadow: (!skyShadow) || OldSkyShadow);
        _far = _mesh(Data.Far, Data.FarIdx, _farMat, skin, shadow: false);
        _dust = new InstancedMesh(geometry: _puff(), material: _dustMat);
        for (long i = 0; i < _maxPuffs; i++)
        {
            _dust.AddInstance(_zero, color: new Vector4(default(Vector4.CtorZero)));
            _puffs.Add(new Puff());
        }
        var o2_ = new Node(name: "colosal-polvo");
        o2_.AddComponent(new InstancedMeshComponent(_dust));
        o2_.ShadowCastingMode = ShadowCastingMode.Off;
        o2_.Layers = RenderLayers.Clouds;
        o2_.Visible = false;
        _dustNode = o2_;
        Root.Add(_dustNode);
    }

    /// <summary>
    /// La sombra del de cielo en el suelo (§12.3), que dibujan el terreno,
    /// el pasto, las piedras y los árboles con la de las nubes
    /// ([TitanGroundShadow]): donde el sol [sun] proyecta el centro del
    /// cuerpo [body] (`TitanSunShadow.groundPoint`), de [radius] u, alargada
    /// por el rumbo [forward]. Sigue a su lugar y a [forward] con un retardo
    /// suave y se funde de lejos con la distancia de [camera] al suelo bajo
    /// ella ([surface]: radio en una dirección) y con el sol bajo.
    /// Devuelve cuánto oscurece donde está [camera] (0 a 1).
    /// </summary>
    public double GroundShadow(double dt, Vector3 body, Vector3 sun, Vector3 forward, double radius, Vector3 camera, System.Func<Vector3, double> surface)
    {
        var target = TitanSunShadow.GroundPoint(body, sun, surface);
        double sunUp = TitanSunShadow.SunFade(sun.Normalized().Dot(body.Normalized()));
        var up = _shadowUp;
        var fw = _shadowFwd;
        // La primera vez o tras un salto (más de ~60 u): de una.
        if ((up is null) || (fw is null) || up.Dot(target) < 0.99999)
        {
            up = target.Clone();
            fw = forward.Clone();
        }
        else
        {
            double k = 1L - System.Math.Exp((-dt) / _shadowLag);
            var o3_ = (up + ((target - up) * k));
            o3_.Normalize();
            up = o3_;
            fw = fw + ((forward - fw) * k);
        }
        _shadowUp = up;
        _shadowFwd = fw;
        double d = camera.DistanceTo(up * surface(up));
        double t = D.Clamp((double)((d - ShadowFadeIn) / (FarOut - ShadowFadeIn)), 0.0, 1.0);
        double a = 1L - t * t * (3L - 2L * t);
        var f = (fw - (up * fw.Dot(up)));
        f.Normalize();
        double strength = OldSkyShadow ? 0.0 : ShadowStrength * a * sunUp;
        TitanGroundShadow.Set(up, radius, f, strength);
        ShadowNow = (up.Clone(), radius, strength);
        return TitanSunShadow.Amount(camera, up, radius, f, strength);
    }

    /// <summary>Cuántas llamadas de dibujo cuesta ahora (sin contar la sombra).</summary>
    public long DrawCost
    {
        get => (_near.Visible ? 1L : 0L) + (_far.Visible ? 1L : 0L) + (_dustNode.Visible ? 1L : 0L);
    }

    public static PhysicallyBasedMaterial _skinMaterial()
    {
        var o4_ = new PhysicallyBasedMaterial();
        o4_.BaseColorFactor = Vector4.Create(1.0, 1.0, 1.0, 1.0);
        o4_.VertexColorWeight = 1.0;
        o4_.EmissiveFactor = Vector4.Create(0.03, 0.028, 0.025, 1.0);
        o4_.RoughnessFactor = 0.9;
        return o4_;
    }

    public Node _mesh(float[] verts, System.Array idx, PhysicallyBasedMaterial material, Skin skin, bool shadow)
    {
        var geometry = new SkinnedGeometry();
        geometry.UploadVertexData(verts, D.DivInt(verts.Length, 26), idx, indexType: (idx is ushort[]) ? IndexType.Int16 : IndexType.Int32);
        var node = new Node(mesh: new Mesh(geometry, material));
        node.Skin = skin;
        node.ShadowCastingMode = shadow ? ShadowCastingMode.On : ShadowCastingMode.Off;
        // Fuera del reflejo del agua, como las criaturas.
        node.Layers = RenderLayers.Clouds;
        node.Visible = false;
        Root.Add(node);
        return node;
    }

    /// <summary>Una bola facetada de radio 1 (cada bocanada de polvo).</summary>
    public static MeshGeometry _puff()
    {
        var m = new MeshArrays();
        var w = Vector3.Create(1.0, 1.0, 1.0);
        const long n = 6;
        var top = Vector3.Create(0.0, 1.0, 0.0);
        var bot = Vector3.Create(0.0, -0.6, 0.0);
        var ring = D.Build(new DartList<Vector3>(), l5_ =>
        {
            for (long k = 0; k < n; k++)
            {
                l5_.Add(Vector3.Create(System.Math.Cos((k * 2 * System.Math.PI) / n), 0.15, System.Math.Sin((k * 2 * System.Math.PI) / n)));
            }
        });
        for (long k = 0; k < n; k++)
        {
            var a = ring[k];
            var b = ring[D.Mod((k + 1), n)];
            m.Tri(top, b, a, w, w, w);
            m.Tri(bot, a, b, w, w, w);
        }
        return MeshGeometry.FromArrays(positions: m.Positions, normals: m.Normals, colors: m.Colors, indices: D.Wide(m.Indices), bounds: m.Bounds, retainCpuData: false);
    }

    /// <summary>
    /// Pone el cuerpo en [frames] y funde por la distancia de [camera] a
    /// [center].
    /// </summary>
    public void Update(double dt, double[] frames, Vector3 center, Vector3 camera)
    {
        double d = camera.DistanceTo(center);
        // Cruce sin transparencia: primero aparece el lejano sobre el cercano
        // (que sigue opaco) y después se va el cercano (con el lejano ya
        // opaco). Antes los dos quedaban a medias y el cuerpo se veía como un
        // fantasma (prueba 2026-12-08: la Manta desde el suelo).
        double t = D.Clamp((double)((d - NearIn) / (NearOut - NearIn)), 0.0, 1.0);
        double @out = 1L - D.Clamp((double)((d - FarIn) / (FarOut - FarIn)), 0.0, 1.0);
        double near = (t < 0.5) ? 1.0 : 2L - 2L * t;
        double far = ((t < 0.5) ? 2L * t : 1.0) * @out;
        _fade(_near, _nearMat, near);
        _fade(_far, _farMat, far);
        if (near > 0L || far > 0L)
        {
            for (long j = 0; j < _joints.Length; j++)
            {
                var node = _joints[j];
                var m = node.LocalTransform;
                _matrix(frames, j, m);
                node.LocalTransform = m;
            }
        }
        _stepDust(dt);
    }

    public static void _fade(Node node, PhysicallyBasedMaterial m, double a)
    {
        node.Visible = a > 0.002;
        if (!node.Visible)
        {
            return;
        }
        AlphaMode mode = (a >= 0.998) ? AlphaMode.Opaque : AlphaMode.Blend;
        if (m.AlphaMode != mode)
        {
            m.AlphaMode = mode;
        }
        var c = m.BaseColorFactor;
        double alpha = (a >= 0.998) ? 1.0 : a;
        if (System.Math.Abs((c.W - alpha)) > 1e-3)
        {
            m.BaseColorFactor = Vector4.Create(1.0, 1.0, 1.0, alpha);
        }
    }

    /// <summary>
    /// Una nube de polvo en la pisada [at] (§7.2): bolas que crecen, suben
    /// y se desvanecen en ~4 s.
    /// </summary>
    public void Footfall(Vector3 at)
    {
        var up = at.Normalized();
        var t = up.Cross(Vector3.Create(0.0, 1.0, 0.0));
        if (t.Length2 < 1e-6)
        {
            t = up.Cross(Vector3.Create(1.0, 0.0, 0.0));
        }
        t.Normalize();
        var b = up.Cross(t);
        b.Normalize();
        for (long k = 0; k < 14; k++)
        {
            var p = _puffs[_nextPuff];
            _nextPuff = D.Mod((_nextPuff + 1), _maxPuffs);
            double a = _rng.NextDouble() * 2L * System.Math.PI;
            var @out = (t * System.Math.Cos(a)) + (b * System.Math.Sin(a));
            p.Alive = true;
            p.Age = 0.0;
            p.Life = 3L + _rng.NextDouble() * 2L;
            p.Size = 8L + _rng.NextDouble() * 8L;
            var o6_ = p.Pos;
            o6_.SetFrom(at);
            o6_.AddScaled(@out, 22L + _rng.NextDouble() * 14L);
            o6_.AddScaled(up, 3.0);
            var o7_ = p.Vel;
            o7_.SetFrom(@out * (6L + _rng.NextDouble() * 8L));
            o7_.AddScaled(up, 2L + _rng.NextDouble() * 3L);
            double g = 0.62 + _rng.NextDouble() * 0.1;
            // Suave: con 0,55 y bolas de hasta 50 u, de cerca hacía una pared
            // gris semitransparente junto al cuerpo (pedido 2026-12-08).
            p.Color.SetValues(g + 0.08, g, g - 0.12, 0.32);
        }
    }

    public void _stepDust(double dt)
    {
        bool any = false;
        for (long i = 0; i < _puffs.Length; i++)
        {
            var p = _puffs[i];
            if (!p.Alive)
            {
                continue;
            }
            p.Age += dt;
            if (p.Age >= p.Life)
            {
                p.Alive = false;
                _dust.SetInstanceTransform(i, _zero);
                continue;
            }
            any = true;
            // Frena (arrastre del aire) y sube despacio.
            p.Vel.Scale(System.Math.Exp((-1.2) * dt));
            p.Pos.AddScaled(p.Vel, dt);
            double t = p.Age / p.Life;
            double fade = System.Math.Min(1.0, System.Math.Min(t * 5L, (1L - t) * 1.6));
            double s = p.Size * (1L + 1.4 * t);
            var o8_ = _m;
            o8_.SetIdentity();
            o8_.SetTranslation(p.Pos);
            o8_.ScaleByDouble(s, s * 0.8, s, 1.0);
            _dust.SetInstanceTransform(i, _m);
            _c.SetValues(p.Color.X, p.Color.Y, p.Color.Z, p.Color.W * fade);
            _dust.SetInstanceColor(i, _c);
        }
        _dustNode.Visible = any;
    }

    public static void _matrix(double[] f, long j, Matrix4 m)
    {
        long o = j * 12;
        float[] s = m.Storage;
        s[0] = (float)(f[o + 3]);
        s[1] = (float)(f[o + 4]);
        s[2] = (float)(f[o + 5]);
        s[3] = (float)(0.0);
        s[4] = (float)(f[o + 6]);
        s[5] = (float)(f[o + 7]);
        s[6] = (float)(f[o + 8]);
        s[7] = (float)(0.0);
        s[8] = (float)(f[o + 9]);
        s[9] = (float)(f[o + 10]);
        s[10] = (float)(f[o + 11]);
        s[11] = (float)(0.0);
        s[12] = (float)(f[o]);
        s[13] = (float)(f[o + 1]);
        s[14] = (float)(f[o + 2]);
        s[15] = (float)(1.0);
    }

    public void Dispose()
    {
        if (Root.Parent is { } t9_) t9_.Remove(Root);
    }
}

public partial class Puff
{
    public readonly Vector3 Pos = new Vector3(default(Vector3.CtorZero));
    public readonly Vector3 Vel = new Vector3(default(Vector3.CtorZero));
    public readonly Vector4 Color = new Vector4(default(Vector4.CtorZero));
    public double Age = 0.0;
    public double Life = 0.0;
    public double Size = 0.0;
    public bool Alive = false;
}
