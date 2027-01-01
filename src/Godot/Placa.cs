#nullable disable
namespace Worldloom.Dibujo;

using Godot;
using RS = Godot.RenderingServer;
using Material = Worldloom.Motor.Material;
using Texture = Worldloom.Motor.Texture;
using Vec3 = Worldloom.Engine.VectorMath.Vector3;
using Vec4 = Worldloom.Engine.VectorMath.Vector4;

// Lo que vive en la placa de video: cada cosa del juego guarda el suyo en
// `Drawn` y se suelta cuando el juego deja de usarla.

/// <summary>Algo en la placa. Se libera al soltarlo o cuando nadie lo usa.</summary>
public abstract class EnPlaca : System.IDisposable
{
    static readonly System.Collections.Concurrent.ConcurrentQueue<Rid> _gone = new();
    public Rid Rid { get; protected set; }

    ~EnPlaca() => Free();
    public virtual void Dispose() { Free(); System.GC.SuppressFinalize(this); }
    void Free()
    {
        if (!Rid.IsValid) return;
        _gone.Enqueue(Rid);
        Rid = default;
    }

    /// <summary>Libera lo soltado (una vez por cuadro, en el hilo del juego).</summary>
    public static void Sweep()
    {
        while (_gone.TryDequeue(out var r)) RS.FreeRid(r);
    }
}

/// <summary>Una malla subida.</summary>
public sealed class Malla : EnPlaca
{
    int _version = -1;
    long _bytes;
    public int Triangles { get; private set; }

    public static Malla Of(Geometry g)
    {
        var m = g.Drawn as Malla;
        if (m == null) g.Drawn = m = new Malla();
        if (m._version != g.Version) m.Upload(g);
        return m;
    }

    static Vector3[] Vec3(float[] a) => System.Runtime.InteropServices.MemoryMarshal.Cast<float, Vector3>(a).ToArray();
    static Vector2[] Vec2(float[] a) => System.Runtime.InteropServices.MemoryMarshal.Cast<float, Vector2>(a).ToArray();

    void Upload(Geometry g)
    {
        _version = g.Version;
        if (!Rid.IsValid) Rid = RS.MeshCreate(); else RS.MeshClear(Rid);
        var n = g.VertexCount;
        if (n == 0 || g.Positions == null || g.Indices is { Length: 0 }) return;
        using var a = new Godot.Collections.Array();
        a.Resize((int)RS.ArrayType.Max);
        a[(int)RS.ArrayType.Vertex] = Vec3(g.Positions);
        if (g.Normals != null) a[(int)RS.ArrayType.Normal] = Vec3(g.Normals);
        if (g.TexCoords != null) a[(int)RS.ArrayType.TexUV] = Vec2(g.TexCoords);
        if (g.TexCoords1 != null) a[(int)RS.ArrayType.TexUV2] = Vec2(g.TexCoords1);
        var flags = (long)RS.ArrayFormat.FlagUse8BoneWeights * 0;
        if (g.Extra != null)
        {
            a[(int)RS.ArrayType.Custom0] = g.Extra;
            var f = g.ExtraSize switch
            {
                1 => RS.ArrayCustomFormat.RFloat, 2 => RS.ArrayCustomFormat.RgFloat,
                3 => RS.ArrayCustomFormat.RgbFloat, _ => RS.ArrayCustomFormat.RgbaFloat,
            };
            flags |= (long)f << (int)RS.ArrayFormat.FormatCustom0Shift;
        }
        // El vértice compacto del terreno trae su color en Extra.
        if (g.Colors != null || g.Extra == null || g.Normals != null)
        {
            var c = g.Colors;
            if (c == null) System.Array.Fill(c = new float[n * 4], 1f);
            a[(int)RS.ArrayType.Custom1] = c;
            flags |= (long)RS.ArrayCustomFormat.RgbaFloat << (int)RS.ArrayFormat.FormatCustom1Shift;
        }
        if (g.Tangents != null)
        {
            // Godot guarda la normal como dirección; estos son números sueltos.
            a[(int)RS.ArrayType.Custom2] = g.Normals;
            a[(int)RS.ArrayType.Custom3] = g.Tangents;
            flags |= (long)RS.ArrayCustomFormat.RgbFloat << (int)RS.ArrayFormat.FormatCustom2Shift
                | (long)RS.ArrayCustomFormat.RgbaFloat << (int)RS.ArrayFormat.FormatCustom3Shift;
        }
        if (g.Bones != null)
        {
            a[(int)RS.ArrayType.Bones] = g.Bones;
            a[(int)RS.ArrayType.Weights] = g.Weights;
        }
        if (g.Indices != null) a[(int)RS.ArrayType.Index] = g.SourceWindingFlipped != FlipAll ? Flip(g.Indices) : g.Indices;
        else if (g.SourceWindingFlipped != FlipAll)
        {
            var all = new int[n];
            for (var i = 0; i < n; i++) all[i] = i;
            a[(int)RS.ArrayType.Index] = Flip(all);
        }
        RS.MeshAddSurfaceFromArrays(Rid, RS.PrimitiveType.Triangles, a, null, null, (RS.ArrayFormat)flags);
        if (g.LocalBounds is { } b) RS.MeshSetCustomAabb(Rid, Mates.Box(b));
        Triangles = (g.Indices?.Length ?? n) / 3;
        if (g is Core.Gpu.PooledGeometry whole) whole.DropData();
        var bytes = n * 60L;
        if (_bytes == 0) System.GC.AddMemoryPressure(bytes);
        _bytes = bytes;
    }

    /// <summary>Si Godot toma por frente los triángulos al revés que el juego.</summary>
    public static bool FlipAll = true;

    static int[] Flip(int[] i)
    {
        var r = new int[i.Length];
        for (var k = 0; k + 2 < i.Length; k += 3) (r[k], r[k + 1], r[k + 2]) = (i[k], i[k + 2], i[k + 1]);
        return r;
    }

    public override void Dispose()
    {
        base.Dispose();
        _version = -1;
        if (_bytes > 0) System.GC.RemoveMemoryPressure(_bytes);
        _bytes = 0;
    }
}

/// <summary>Una imagen subida.</summary>
public sealed class Imagen : EnPlaca
{
    int _version = -1;
    long _w, _h;

    public static Rid Of(Texture t)
    {
        if (t.Drawn is not Imagen i) t.Drawn = i = new Imagen();
        if (i._version != t.Version && t.Data != null) i.Upload(t);
        return i.Rid;
    }

    void Upload(Texture t)
    {
        _version = t.Version;
        var f = t.Format == PixelFormat.R8UNormInt ? Godot.Image.Format.R8
            : t.Format == PixelFormat.R16g16b16a16Float ? Godot.Image.Format.Rgbah
            : t.Format == PixelFormat.R32g32b32a32Float ? Godot.Image.Format.Rgbaf : Godot.Image.Format.Rgba8;
        var img = Sueltas.Sent(Godot.Image.CreateFromData((int)t.Width, (int)t.Height, false, f, t.Data));
        if (t.Mipmaps) img.GenerateMipmaps();
        if (Rid.IsValid && _w == t.Width && _h == t.Height) RS.Texture2DUpdate(Rid, img, 0);
        else
        {
            var made = RS.Texture2DCreate(img);
            if (Rid.IsValid) RS.TextureReplace(Rid, made); else Rid = made;
        }
        (_w, _h) = (t.Width, t.Height);
    }
}

/// <summary>Un material subido.</summary>
public sealed class Acabado : EnPlaca
{
    static readonly Dictionary<string, Rid> _shaders = [];
    static readonly List<Godot.Shader> _keep = [];
    string _shader;
    int _version = -1;

    public static Acabado Of(Material m)
    {
        if (m.Drawn is not Acabado a) m.Drawn = a = new Acabado { Rid = RS.MaterialCreate() };
        if (a._version != m.Version) a.Update(m);
        return a;
    }

    /// <summary>Pasa lo que cambió desde el último cuadro.</summary>
    public static void TakeDirty()
    {
        while (Material.Dirty.TryDequeue(out var m))
        {
            m.Taken();
            if (m.Drawn is Acabado a && a.Rid.IsValid) a.Update(m);
        }
    }

    /// <summary>
    /// El shader [name] con sus variantes: por los dos lados, y cómo se
    /// mezcla con lo de atrás.
    /// </summary>
    static Rid ShaderOf(string name, bool twoSided, AlphaMode alpha)
    {
        var key = $"{name}|{twoSided}|{alpha?.Index}";
        if (_shaders.TryGetValue(key, out var r)) return r;
        if (Sonda.On) Sonda.Say($"variante {Time.GetTicksMsec() / 1000.0:0.0}s {key}");
        var path = $"res://assets/materials/{name}.gdshader";
        var s = GD.Load<Godot.Shader>(path);
        var code = s.Code;
        var own = code;
        if (twoSided || System.Environment.GetEnvironmentVariable("WL_DOBLE") != null) own = own.Replace("render_mode cull_back", "render_mode cull_disabled");
        if (alpha == AlphaMode.Blend)
            own = own.Replace("ambient_light_disabled,", "ambient_light_disabled, blend_premul_alpha, depth_draw_never, shadows_disabled,")
                .Replace("// SALIDA", "ALPHA = color.a;");
        else if (alpha == AlphaMode.Mask) own = own.Replace("// SALIDA", "if (color.a < 0.5) discard; color.a = 1.0;");
        else if (alpha != null) own = own.Replace("// SALIDA", "color.a = 1.0;");
        if (own != code) s = new Godot.Shader { Code = own.Replace("#include \"", "#include \"res://assets/materials/") };
        _keep.Add(s);
        return _shaders[key] = s.GetRid();
    }

    void Use(string name, bool twoSided, AlphaMode alpha)
    {
        var key = $"{name}|{twoSided}|{alpha?.Index}";
        if (key == _shader) return;
        _shader = key;
        RS.MaterialSetShader(Rid, ShaderOf(name, twoSided, alpha));
    }

    void Put(string name, Variant v) => RS.MaterialSetParam(Rid, name, v);
    static Vector4 V(Vec4 v) => new(v.Storage[0], v.Storage[1], v.Storage[2], v.Storage[3]);

    void Update(Material m)
    {
        _version = m.Version;
        switch (m)
        {
            case PreprocessedMaterial p:
                Use(p.Shader, m.DoubleSided, null);
                if (p.Info.Front) RS.MaterialSetRenderPriority(Rid, 1);
                if (p.Info.Back != 0) RS.MaterialSetRenderPriority(Rid, p.Info.Back);
                foreach (var v in p.Parameters.Values)
                {
                    if (!v.Changed) continue;
                    v.Changed = false;
                    if (v.Texture != null) { Put("u_" + v.Name, Imagen.Of(v.Texture)); _textures.Add((v.Texture, "u_" + v.Name)); continue; }
                    Put("u_" + v.Name, v.Size switch
                    {
                        1 => v.X, 2 => new Vector2(v.X, v.Y), 3 => new Vector3(v.X, v.Y, v.Z), _ => new Vector4(v.X, v.Y, v.Z, v.W),
                    });
                }
                break;
            case UnlitMaterial u:
                Use(u.AtEye ? "liso_ojo" : "liso", m.DoubleSided, u.AlphaMode);
                Put("u_color", V(u.BaseColorFactor));
                Put("u_vertex_color", (float)u.VertexColorWeight);
                if (u.BaseColorTexture != null) Put("u_texture", Imagen.Of(u.BaseColorTexture.GpuTexture));
                break;
            case PhysicallyBasedMaterial b:
                Use("comun", m.DoubleSided, b.AlphaMode);
                Put("u_color", V(b.BaseColorFactor));
                Put("u_emissive", V(b.EmissiveFactor));
                Put("u_vertex_color", (float)b.VertexColorWeight);
                Put("u_metallic", (float)b.MetallicFactor);
                Put("u_roughness", (float)b.RoughnessFactor);
                Put("u_leaf_sway", (float)b.LeafSway);
                if (b.BaseColorTexture != null) Put("u_texture", Imagen.Of(b.BaseColorTexture.GpuTexture));
                if (b.EmissiveTexture != null) Put("u_emissive_texture", Imagen.Of(b.EmissiveTexture.GpuTexture));
                break;
        }
    }

    // Las imágenes que se reescriben (mapas de hierba, estelas…).
    readonly HashSet<(Texture Texture, string Name)> _textures = [];
    public void RefreshTextures() { foreach (var (t, _) in _textures) Imagen.Of(t); }
}

/// <summary>De las medidas del juego a las de Godot.</summary>
public static class Mates
{
    public static Transform3D At(Matrix4 m)
    {
        var s = m.Storage;
        return new(new Basis(new Vector3(s[0], s[1], s[2]), new Vector3(s[4], s[5], s[6]), new Vector3(s[8], s[9], s[10])),
            new Vector3(s[12], s[13], s[14]));
    }
    public static Vector3 V(Vec3 v) => new(v.Storage[0], v.Storage[1], v.Storage[2]);
    public static Aabb Box(Aabb3 b) { var lo = V(b.Min); return new(lo, V(b.Max) - lo); }
    /// <summary>De color lineal a lo que Godot espera (él lo vuelve a pasar a lineal).</summary>
    public static Godot.Color Light(Vector3 c) => new Godot.Color(c.X, c.Y, c.Z).LinearToSrgb();
}
