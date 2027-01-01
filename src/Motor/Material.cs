namespace Worldloom.Motor;

/// <summary>De qué está hecho algo y cómo se ve.</summary>
public abstract class Material
{
    public string Name = "";
    bool _doubleSided;
    public bool DoubleSided { get => _doubleSided; set { _doubleSided = value; Touch(); } }

    /// <summary>Sube cuando cambia algo que el dibujante tiene que pasar.</summary>
    public int Version;
    /// <summary>Lo que el dibujante guarda de este material.</summary>
    public System.IDisposable Drawn;
    /// <summary>Los que cambiaron desde el último cuadro.</summary>
    public static readonly System.Collections.Concurrent.ConcurrentQueue<Material> Dirty = new();
    bool _queued;

    public void Touch()
    {
        Version++;
        if (Drawn == null || _queued) return;
        _queued = true;
        Dirty.Enqueue(this);
    }
    public void Taken() => _queued = false;

    /// <summary>La sombra es la forma y nada más: puede hacerla otra malla más liviana.</summary>
    public bool PlainShade;

    /// <summary>Cuántos números propios lleva cada copia.</summary>
    public virtual int InstanceFloats => 0;
    public InstanceAttributeSchema InstanceAttributes => InstanceFloats == 0 ? null : new(InstanceFloats);
    public virtual bool DrawsNothing => false;
    public virtual bool Transparent => false;
}

public class InstanceAttributeSchema(long floatCount) { public readonly long FloatCount = floatCount; }

public sealed class AlphaMode(string n, long i) : DartEnum(n, i)
{
    public static readonly AlphaMode Opaque = new("opaque", 0), Mask = new("mask", 1), Blend = new("blend", 2);
}

/// <summary>Color parejo, sin luz.</summary>
public class UnlitMaterial(Texture2D colorTexture = null) : Material
{
    Vector4 _color = Vector4.Create(1, 1, 1, 1);
    AlphaMode _alpha = AlphaMode.Opaque;
    double _vertexColor = 1;
    public Texture2D BaseColorTexture = colorTexture;
    /// <summary>Va pegado a los ojos: se ubica desde la cámara (<see cref="Node.EyeAt"/>).</summary>
    public bool AtEye;
    // Se suele cambiar cada cuadro: solo avisa si cambió de verdad.
    public Vector4 BaseColorFactor { get => _color; set { if (!D.Eq(_color, value) || ReferenceEquals(_color, value)) { _color = value; Touch(); } } }
    public AlphaMode AlphaMode { get => _alpha; set { _alpha = value; Touch(); } }
    public double VertexColorWeight { get => _vertexColor; set { _vertexColor = value; Touch(); } }
    public override bool Transparent => _alpha == AlphaMode.Blend;
}

/// <summary>Material con luz de siempre: color, aspereza, brillo propio.</summary>
public class PhysicallyBasedMaterial(
    Texture2D baseColorTexture = null, object metallicRoughnessTexture = null, object normalTexture = null,
    Texture2D emissiveTexture = null, object occlusionTexture = null, object environment = null) : Material
{
    Vector4 _color = Vector4.Create(1, 1, 1, 1), _emissive = Vector4.Create(0, 0, 0, 0);
    AlphaMode _alpha = AlphaMode.Opaque;
    double _vertexColor = 1, _metallic = 1, _roughness = 1;
    Texture2D _emissiveTexture = emissiveTexture;
    public Texture2D BaseColorTexture = baseColorTexture;
    public Vector4 BaseColorFactor { get => _color; set { if (!D.Eq(_color, value) || ReferenceEquals(_color, value)) { _color = value; Touch(); } } }
    public Vector4 EmissiveFactor { get => _emissive; set { if (!D.Eq(_emissive, value) || ReferenceEquals(_emissive, value)) { _emissive = value; Touch(); } } }
    public Texture2D EmissiveTexture { get => _emissiveTexture; set { _emissiveTexture = value; Touch(); } }
    public AlphaMode AlphaMode { get => _alpha; set { _alpha = value; Touch(); } }
    public double VertexColorWeight { get => _vertexColor; set { _vertexColor = value; Touch(); } }
    public double MetallicFactor { get => _metallic; set { _metallic = value; Touch(); } }
    public double RoughnessFactor { get => _roughness; set { _roughness = value; Touch(); } }
    /// <summary>Cuánto se mueven las hojas que trae la malla (uv1.x), en u. 0: no trae.</summary>
    public double LeafSway { get => _leafSway; set { _leafSway = value; Touch(); } }
    double _leafSway;
    public override bool Transparent => _alpha == AlphaMode.Blend;
}

/// <summary>
/// Un material propio del juego: su shader (`assets/materials/*.gdshader`)
/// y sus parámetros.
/// </summary>
public class PreprocessedMaterial : Material
{
    public PreprocessedMaterial(string shader)
    {
        Shader = shader;
        Info = FmatTable.All[shader];
        Parameters = new MaterialParameters(this);
    }

    /// <summary>El nombre del shader, sin carpeta ni extensión.</summary>
    public readonly string Shader;
    public readonly FmatInfo Info;
    public readonly MaterialParameters Parameters;
    /// <summary>El reflejo plano que le toca, si hay (`PlanarReflector`).</summary>
    public object Reflection;
    public override int InstanceFloats => Info.InstanceFloats;
    public override bool Transparent => Info.Transparent;
}

/// <summary>
/// Los parámetros de un material. Guarda copias de los valores y anota
/// cuáles cambiaron: poner lo mismo cada cuadro no cuesta nada.
/// </summary>
public class MaterialParameters(PreprocessedMaterial owner)
{
    /// <summary>Un valor: hasta 4 números, o una textura.</summary>
    public sealed class Value
    {
        public string Name;
        public int Size;
        public float X, Y, Z, W;
        public Texture Texture;
        public bool Changed = true;
    }

    readonly Dictionary<string, Value> _values = [];
    public IEnumerable<Value> Values => _values.Values;

    public bool HasParameter(string name) => owner.Info.Defaults.ContainsKey(name);

    public double GetFloat(string name) =>
        _values.TryGetValue(name, out var v) ? v.X : owner.Info.Defaults[name] is { Length: > 0 } d ? d[0] : 0;

    public (float X, float Y, float Z) Get3(string name) =>
        _values.TryGetValue(name, out var v) ? (v.X, v.Y, v.Z) : owner.Info.Defaults[name] is { Length: > 2 } d ? (d[0], d[1], d[2]) : default;

    void Put(string name, int size, float x, float y, float z, float w)
    {
        if (!_values.TryGetValue(name, out var v))
        {
            if (!HasParameter(name)) throw new DartArgumentError($"{owner.Shader} no tiene «{name}»");
            _values[name] = v = new Value { Name = name, Size = size };
        }
        else if (v.X == x && v.Y == y && v.Z == z && v.W == w) return;
        (v.X, v.Y, v.Z, v.W, v.Changed) = (x, y, z, w, true);
        owner.Touch();
    }

    public void SetFloat(string name, double value) => Put(name, 1, (float)value, 0, 0, 0);
    public void SetVec2(string name, Vector2 v) => Put(name, 2, v.Storage[0], v.Storage[1], 0, 0);
    public void SetVec3(string name, Vector3 v) => Put(name, 3, v.Storage[0], v.Storage[1], v.Storage[2], 0);
    public void SetVec4(string name, Vector4 v) => Put(name, 4, v.Storage[0], v.Storage[1], v.Storage[2], v.Storage[3]);

    public void SetTexture(string name, Texture texture, SamplerOptions sampler = null)
    {
        if (!_values.TryGetValue(name, out var v)) _values[name] = v = new Value { Name = name };
        if (ReferenceEquals(v.Texture, texture)) return;
        (v.Texture, v.Changed) = (texture, true);
        owner.Touch();
    }

    public void CopyStateFrom(MaterialParameters other)
    {
        foreach (var o in other.Values)
        {
            if (o.Texture != null) SetTexture(o.Name, o.Texture);
            else Put(o.Name, o.Size, o.X, o.Y, o.Z, o.W);
        }
    }
}

/// <summary>Lo que el conversor sabe de cada shader (`FmatTable.cs`).</summary>
public sealed class FmatInfo
{
    /// <summary>Cada parámetro con su valor de fábrica.</summary>
    public Dictionary<string, float[]> Defaults;
    public int InstanceFloats;
    /// <summary>
    /// Cuál de los tres vec4 propios de cada copia va entero (los otros dos
    /// van a media precisión).
    /// </summary>
    public int FullRow;
    public bool Transparent, Reflects;
    /// <summary>Se dibuja después del agua: si no, ella lo tapa.</summary>
    public bool Front;
    /// <summary>Va detrás de todo lo transparente (los cúmulos del horizonte).</summary>
    public int Back;
}

public static class MaterialRegistryLib
{
    /// <summary>`assets/materials/terrain.fmat` → el material `terrain`.</summary>
    public static Task<PreprocessedMaterial> LoadFmatMaterial(string sourcePath, string package = null, string bundleName = null) =>
        Task.FromResult(new PreprocessedMaterial(System.IO.Path.GetFileNameWithoutExtension(sourcePath)));
}
