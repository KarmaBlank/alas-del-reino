namespace Worldloom.Motor;

/// <summary>
/// Muchas copias de una malla en un solo dibujo: cada una con su lugar, su
/// color y los datos propios que pida el material.
/// </summary>
public class InstancedMesh(
    Geometry geometry, Material material, bool cullInstances = false, bool sortTransparentInstances = true)
{
    public readonly Geometry Geometry = geometry;
    public readonly Material Material = material;
    /// <summary>Si cada copia se descarta por su cuenta cuando no se ve.</summary>
    public readonly bool CullInstances = cullInstances;
    public readonly bool SortTransparentInstances = sortTransparentInstances;

    /// <summary>Entre qué distancias a la cámara se dibuja cada copia.</summary>
    public InstanceRange Range;

    readonly DartList<Matrix4> _at = new();
    public DartList<Matrix4> Instances => _at;
    public long InstanceCount => _at.Length;
    /// <summary>Sube con cada cambio.</summary>
    public long Revision { get; private set; }

    /// <summary>
    /// Color de cada copia (4 por copia) y sus datos propios
    /// ([Material.InstanceFloats] por copia). `null` si no hay.
    /// </summary>
    public float[] Colors { get; private set; }
    public float[] Attributes { get; private set; }

    static void Grow(ref float[] a, int floats, long need, float fill)
    {
        if (a != null && a.Length >= need * floats) return;
        var old = a?.Length ?? 0;
        System.Array.Resize(ref a, (int)System.Math.Max(need * floats, System.Math.Max(old * 2, 8 * floats)));
        if (fill != 0) System.Array.Fill(a, fill, old, a.Length - old);
    }

    public long AddInstance(Matrix4 transform, Vector4 color = null)
    {
        _at.Add(transform.Clone());
        var i = _at.Length - 1;
        if (Material.InstanceFloats > 0)
        {
            var a = Attributes;
            Grow(ref a, Material.InstanceFloats, i + 1, 0);
            System.Array.Clear(a, (int)i * Material.InstanceFloats, Material.InstanceFloats);
            Attributes = a;
        }
        if (Colors != null || color != null) PutColor(i, color);
        Revision++;
        return i;
    }

    void PutColor(long i, Vector4 c)
    {
        var a = Colors;
        Grow(ref a, 4, i + 1, 1);
        Colors = a;
        var o = (int)i * 4;
        if (c == null) System.Array.Fill(a, 1f, o, 4);
        else System.Array.Copy(c.Storage, 0, a, o, 4);
    }

    public void SetInstanceTransform(long i, Matrix4 transform)
    {
        float[] a = _at[i].Storage, b = transform.Storage;
        if (System.MemoryExtensions.SequenceEqual<float>(a, b)) return;
        System.Array.Copy(b, a, 16);
        Revision++;
    }

    public void UpdateInstanceTransforms(System.Action<DartList<Matrix4>> update, bool recomputeWinding = true)
    {
        update(_at);
        Revision++;
    }

    public void SetInstanceColor(long i, Vector4 color)
    {
        PutColor(i, color);
        Revision++;
    }

    public void SetInstanceAttributes(long i, float[] packed)
    {
        var a = Attributes;
        Grow(ref a, packed.Length, _at.Length, 0);
        Attributes = a;
        System.Array.Copy(packed, 0, a, i * packed.Length, packed.Length);
        Revision++;
    }

    /// <summary>
    /// Que los colores y datos propios alcancen para todas las copias: el
    /// material puede terminar de cargar cuando ya hay copias puestas.
    /// </summary>
    public void Fit()
    {
        if (Colors is { } c) { Grow(ref c, 4, _at.Length, 1); Colors = c; }
        if (Material.InstanceFloats is var f and > 0) { var a = Attributes; Grow(ref a, f, _at.Length, 0); Attributes = a; }
    }

    public void RemoveInstanceAt(long i)
    {
        Fit();
        var tail = _at.Length - i - 1;
        _at.RemoveAt(i);
        if (Colors is { } c) System.Array.Copy(c, (i + 1) * 4, c, i * 4, tail * 4);
        if (Attributes is { } a)
        {
            var f = Material.InstanceFloats;
            System.Array.Copy(a, (i + 1) * f, a, i * f, tail * f);
        }
        Revision++;
    }

    public void ClearInstances()
    {
        _at.Clear();
        Colors = Attributes = null;
        Revision++;
    }

    long _boundsAt = -1;
    Aabb3 _bounds;
    /// <summary>La caja de todas las copias (sin el lugar del nodo).</summary>
    public virtual Aabb3 AggregateBounds
    {
        get
        {
            if (_boundsAt == Revision) return _bounds;
            _boundsAt = Revision;
            _bounds = null;
            var b = Geometry.LocalBounds;
            if (b == null) return null;
            foreach (var m in _at)
            {
                var w = new Aabb3(default(Aabb3.CtorCopy), b);
                w.Transform(m);
                if (_bounds == null) _bounds = w; else _bounds.Hull(w);
            }
            return _bounds;
        }
    }
}

/// <summary>Una copia solo se dibuja entre [Min] y [Max] metros del ojo.</summary>
public class InstanceRange(Vector3 eye, double min = 0, double max = double.PositiveInfinity)
{
    public readonly Vector3 Eye = eye;
    public readonly double Min = min, Max = max;
    public static bool Enabled = true;
}

public class InstancedMeshComponent(InstancedMesh instancedMesh) : Component
{
    public readonly InstancedMesh InstancedMesh = instancedMesh;
    /// <summary>Lo que el dibujante guarda de estas copias.</summary>
    public System.IDisposable Drawn;
    public static DartMap<string, long> Uploads;
    public override void OnMount() => Node.Scene.Render.Instanced.Add(this);
    public override void OnUnmount()
    {
        Node.Scene.Render.Instanced.Remove(this);
        Drawn?.Dispose();
        Drawn = null;
    }

    /// <summary>
    /// Escribe las copias que se ven ([GrassRingComponent] tiene su propia
    /// manera). Devuelve cuántas; -1 si no las lleva él.
    /// </summary>
    public virtual int WriteVisible(double[] planes, ref float[] buffer, out bool same) { same = false; return -1; }
}
