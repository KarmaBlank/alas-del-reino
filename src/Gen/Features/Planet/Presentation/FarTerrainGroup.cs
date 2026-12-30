// Traducido de features/planet/presentation/far_terrain_group.dart.
#nullable disable
namespace Worldloom.Features.Planet.Presentation;


/// <summary>
/// El terreno lejano en un solo dibujo (`rendimiento.md` §9.10).
///
/// Los parches lejanos (más de la mitad de los que se ven) comparten
/// resolución y son livianos: sus vértices se copian seguidos en un buffer
/// y se dibujan de una vez. Los sueltos quedan en la escena sin pintarse,
/// solo para la sombra. Es la misma malla con el mismo material: cambiar
/// de unos a otro no se nota.
/// </summary>
public partial class FarTerrainGroup
{
    /// <summary>Lo que pasa de aquí se dibuja suelto (al ras se ven ~30 en total).</summary>
    public const long MaxPatches = 40;
    /// <summary>Parches copiados por cuadro (~140 kB cada uno).</summary>
    public const long _perFrame = 6;
    public static (IndexType Type, BufferView View)? _indices;
    public static long _indicesPerPatch = 0;
    public readonly global::Worldloom.Motor.Node _root;
    public readonly Material _material;
    public readonly VertexBufferDescriptor _layout;
    /// <summary>Celdas por lado de los parches que junta.</summary>
    public readonly long Res;
    public DartMap<PatchKey, (Aabb3 Box, global::Worldloom.Motor.Node Node, float[] Packed)> _members = new DartMap<PatchKey, (Aabb3 Box, global::Worldloom.Motor.Node Node, float[] Packed)>();
    public global::Worldloom.Motor.Node _node;
    public bool _shown = false;
    public DartMap<PatchKey, (Aabb3 Box, global::Worldloom.Motor.Node Node, float[] Packed)> _next = new DartMap<PatchKey, (Aabb3 Box, global::Worldloom.Motor.Node Node, float[] Packed)>();
    public PackedAssembly _assembly;
    public long _copied = 0;

    public FarTerrainGroup(global::Worldloom.Motor.Node _root, Material _material, VertexBufferDescriptor _layout, long res)
    {
        this._root = _root;
        this._material = _material;
        this._layout = _layout;
        this.Res = res;
    }

    /// <summary>El nodo del grupo (null: no hay).</summary>
    public global::Worldloom.Motor.Node Node
    {
        get => _node;
    }

    /// <summary>Si el grupo se está dibujando en lugar de sus parches.</summary>
    public bool Shown
    {
        get => _shown;
    }

    public bool Contains(PatchKey k)
    {
        return _members.ContainsKey(k);
    }

    public long _patchVerts
    {
        get => (Res + 1) * (Res + 1) + 4 * Res;
    }

    /// <summary>Empieza a juntar [far] (se copia en varios cuadros, con [step]).</summary>
    public void Gather(DartMap<PatchKey, (Aabb3 Box, global::Worldloom.Motor.Node Node, float[] Packed)> far)
    {
        if (_assembly is { } t1_) t1_.Cancel();
        _assembly = null;
        _next = DartMap<PatchKey, (Aabb3 Box, global::Worldloom.Motor.Node Node, float[] Packed)>.FromEntries(far.Entries.Take(MaxPatches));
        if (_next.Length < 2)
        {
            _next = new DartMap<PatchKey, (Aabb3 Box, global::Worldloom.Motor.Node Node, float[] Packed)>();
            return;
        }
        _copied = 0L;
        _assembly = new PackedAssembly(_next.Length * _patchVerts * TerrainVertexPack.BytesPerVertex, site: "terrenoLejos");
    }

    /// <summary>Un cuadro de copia. Al terminar, el grupo queda listo (sin mostrarse).</summary>
    public void Step()
    {
        var a = _assembly;
        if (a is null)
        {
            return;
        }
        long end = System.Math.Min(_copied + _perFrame, _next.Length);
        foreach ((Aabb3 Box, global::Worldloom.Motor.Node Node, float[] Packed) p in _next.Values.Skip(_copied).Take(end - _copied))
        {
            a.Add(p.Packed);
        }
        _copied = end;
        if (end < _next.Length)
        {
            return;
        }
        var box = new Aabb3(default(Aabb3.CtorCopy), (((Aabb3 Box, global::Worldloom.Motor.Node Node, float[] Packed))(object)_next.Values.First).Box);
        foreach ((Aabb3 Box, global::Worldloom.Motor.Node Node, float[] Packed) p in _next.Values)
        {
            box.Hull(p.Box);
        }
        (IndexType Type, BufferView View) all = (_indices ??= PooledGeometry.SharedIndexBuffer(RepeatedIndices(TerrainPatchBuilderLib.TerrainPatchIndices(Res), _patchVerts, MaxPatches), _patchVerts * MaxPatches));
        _indicesPerPatch = TerrainPatchBuilderLib.TerrainPatchIndices(Res).Length;
        long width = (all.Type == IndexType.Int32) ? 4L : 2L;
        var geometry = a.Finish(stride: TerrainVertexPack.BytesPerVertex, layout: _layout, indices: new BufferView(all.View.Buffer, offsetInBytes: 0L, lengthInBytes: _next.Length * _indicesPerPatch * width), indexType: all.Type, bounds: box);
        _assembly = null;
        _members = _next;
        _next = new DartMap<PatchKey, (Aabb3 Box, global::Worldloom.Motor.Node Node, float[] Packed)>();
        var n = _node = D.Also(new global::Worldloom.Motor.Node(name: "far-group", mesh: new Mesh(geometry, _material)), o2_ =>
        {
            o2_.ShadowCastingMode = ShadowCastingMode.Off;
            o2_.Visible = false;
        });
        _root.Add(n);
    }

    /// <summary>Dibuja el grupo (true) o sus parches sueltos (false).</summary>
    public void Show(bool on)
    {
        var n = _node;
        if ((n is null) || (on == _shown))
        {
            return;
        }
        _shown = on;
        n.Visible = on;
        foreach ((Aabb3 Box, global::Worldloom.Motor.Node Node, float[] Packed) p in _members.Values)
        {
            // Solo el color: la sombra de cada suelto sigue igual, así que las
            // sombras guardadas no se rehacen.
            ((MeshPrimitive)(object)p.Node.Mesh.Primitives.First).Visible = !on;
        }
    }

    /// <summary>Deshace el grupo: vuelven los sueltos y el buffer va al pool.</summary>
    public void Clear()
    {
        if (_assembly is { } t3_) t3_.Cancel();
        _assembly = null;
        _next = new DartMap<PatchKey, (Aabb3 Box, global::Worldloom.Motor.Node Node, float[] Packed)>();
        Show(false);
        var n = _node;
        if (n is not null)
        {
            _root.Remove(n);
            PooledGeometry.ReleaseOf(n);
        }
        _node = null;
        _members = new DartMap<PatchKey, (Aabb3 Box, global::Worldloom.Motor.Node Node, float[] Packed)>();
    }

    /// <summary>
    /// Los índices [one] de una malla de [verts] vértices, repetidos para
    /// [count] mallas iguales puestas una tras otra.
    /// </summary>
    public static uint[] RepeatedIndices(uint[] one, long verts, long count)
    {
        uint[] @out = new uint[one.Length * count];
        long o = 0;
        for (long p = 0; p < count; p++)
        {
            long @base = p * verts;
            for (long i = 0; i < one.Length; i++)
            {
                @out[o++] = (uint)(@base + (long)one[i]);
            }
        }
        return @out;
    }
}
