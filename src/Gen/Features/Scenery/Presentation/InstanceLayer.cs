// Traducido de features/scenery/presentation/instance_layer.dart.
#nullable disable
namespace Worldloom.Features.Scenery.Presentation;


/// <summary>
/// Cuánto de un parche se carga, según su distancia (`scenery_v2.md` §4):
///
/// - [detail]: nivel 0 y nivel 1 de todo;
/// - [mid]: solo el nivel 1;
/// - [far]: solo el nivel 1 de lo que se ve de muy lejos (las rocas
///   enormes: fin del fundido &gt; [farOutEnd]).
/// </summary>
public sealed partial class PatchTier : DartEnum
{
    public static readonly PatchTier Detail = new("detail", 0);
    public static readonly PatchTier Mid = new("mid", 1);
    public static readonly PatchTier Far = new("far", 2);

    public static readonly DartList<PatchTier> Values = DartList<PatchTier>.Unmodifiable(new PatchTier[] { Detail, Mid, Far });

    private PatchTier(string enumName, long enumIndex) : base(enumName, enumIndex) { }
}

/// <summary>
/// Una capa de objetos instanciados de `scenery.fmat` (piedras, árboles o
/// matas): un [InstancedMesh] por prototipo y nivel, con los objetos de
/// todos los parches cargados. Cada instancia decide en el shader cuánto
/// se ve (fundido por distancia y de entrada); aquí solo se agregan y se
/// quitan objetos cuando un parche aparece, cambia de [PatchTier] o se
/// olvida, o cuando cambia lo talado ([SceneryPresence]).
///
/// Cada malla es un dibujo por pase (escena, profundidad, sombras,
/// reflejo; `scenery_v2.md` §13), así que:
/// - una malla sin instancias sale de la escena;
/// - con un solo nivel ([singleLod]) todo va a una malla que solo se
///   desvanece a lo lejos (matas y piedras);
/// - [shadowLods] y [reflectLods] dicen qué niveles dan sombra y entran en
///   el reflejo del agua;
/// - con [shadowProxy], la sombra la da un sustituto: la malla simple
///   (pocas tarjetas grandes) que solo se dibuja en el mapa de sombras,
///   entera de cerca (§14). Así la copa de cerca, con sus cientos de
///   tarjetas, no se paga en las cuatro cascadas.
/// </summary>
public partial class InstanceLayer
{
    public readonly PreprocessedMaterial Material;
    public readonly Node Root;
    public readonly bool SingleLod;
    public readonly bool ShadowProxy;
    /// <summary>
    /// Si el objeto del registro en [off] no se dibuja por el suelo picado
    /// (`picar.md` §1). Null: esta capa no lo mira (los árboles).
    /// </summary>
    public System.Func<float[], long, bool> CutAt;
    /// <summary>
    /// Cuánto más se achica el objeto [id], además de lo talado (la fruta
    /// sacudida, `recursos.md` §5.7.1). Null: nada más.
    /// </summary>
    public SceneryPresence AlsoScale;
    /// <summary>Prototipo (de los registros) de la primera malla de [meshes].</summary>
    public readonly long FirstPrototype;
    public readonly long _prototypes;
    /// <summary>
    /// [_prototypes] del nivel 0, los del 1 y los sustitutos de sombra
    /// (null: sin malla).
    /// </summary>
    public readonly DartList<Slots> _slots = new DartList<Slots>();
    public readonly DartMap<object, InstanceLayerEntry> _entries = new DartMap<object, InstanceLayerEntry>();

    public InstanceLayer(PreprocessedMaterial material, DartList<(MeshData Lod0, MeshData Lod1)?> meshes, string name, bool singleLod = false, DartSet<long> shadowLods = null, DartSet<long> reflectLods = null, long firstPrototype = 0, bool shadowProxy = false, bool cullInstances = true, double boundsPad = 0.0, (double, double)? lodBand = default)
    {
        shadowLods ??= new DartSet<long>();
        reflectLods ??= new DartSet<long>();
        this.Material = material;
        this.SingleLod = singleLod;
        this.FirstPrototype = firstPrototype;
        this.ShadowProxy = shadowProxy;
        this._prototypes = meshes.Length;
        this.Root = new Node(name: name);
        for (long lod = 0; lod < 3; lod++)
        {
            foreach ((MeshData Lod0, MeshData Lod1)? m in meshes)
            {
                // Con un solo nivel, las mallas del nivel 0 hacen de nivel 1 (el
                // que se va a lo lejos) y el nivel 0 queda sin mallas. El nivel 2
                // es el sustituto de sombra.
                // Un prototipo sin malla (null) no se dibuja en esta capa (las
                // matas sin fruta en la de las bayas).
                MeshData geometry = (m is null) ? (MeshData)(null) : (MeshData)(((MeshData)(lod switch
                {
                    0 => SingleLod ? (MeshData)(null) : (MeshData)(m.Value.Lod0),
                    1 => SingleLod ? m.Value.Lod0 : m.Value.Lod1,
                    _ => ShadowProxy ? (MeshData)(m.Value.Lod1) : (MeshData)(null),
                })));
                if (geometry is null)
                {
                    _slots.Add(null);
                    continue;
                }
                var geo = MeshGeometry.FromMeshData(geometry);
                // Las matas que miran a la cámara (`vegetacion_matematica.md`
                // §3.10) tienen la posición en su centro: la caja del motor queda
                // corta por media mata y el recorte las comería en el borde.
                var box = geo.LocalBounds;
                if (boundsPad > 0L && (box is not null))
                {
                    var pad = Vector3.All(boundsPad);
                    var lo = box.Min - pad;
                    var hi = box.Max + pad;
                    var c = (lo + hi) * 0.5;
                    geo.SetLocalBounds(new Aabb3(default(Aabb3.CtorMinMax), lo, hi), new Sphere(default(Sphere.CtorCenterRadius), c, (hi - c).Length));
                }
                var mesh = new InstancedMesh(geometry: geo, material: Material, cullInstances: cullInstances);
                if (lodBand is not null)
                {
                    mesh.Range = InstanceLayerLib.LodRange(Material, lod, lodBand.Value);
                }
                var node = new Node(name: $"{name}-lod{lod}");
                node.AddComponent(new InstancedMeshComponent(mesh));
                node.ShadowCastingMode = (lod == 2) ? ShadowCastingMode.ShadowsOnly : shadowLods.Contains(lod) ? ShadowCastingMode.On : ShadowCastingMode.Off;
                // Fuera del reflejo del agua (la capa que el espejo no mira, como
                // las criaturas).
                if ((lod == 2) || (!reflectLods.Contains(lod)))
                {
                    node.Layers = RenderLayers.Clouds;
                }
                _slots.Add(new Slots(mesh, node, Root, lod));
            }
        }
    }

    /// <summary>
    /// Mete también el nivel 0 (el detallado, cerca) en el reflejo del agua
    /// o lo saca (`water.md` §14.5): fuera de Calidad Baja los árboles de la
    /// orilla se reflejan. Solo cambia la capa de los nodos.
    /// </summary>
    public bool ReflectNear
    {
        set
        {
            foreach (var s in _slots)
            {
                if ((s is null) || (s.Lod != 0))
                {
                    continue;
                }
                s.Node.Layers = @value ? RenderLayersLib.KRenderLayerDefault : RenderLayers.Clouds;
            }
        }
    }

    /// <summary>Objetos del nivel 1 cargados.</summary>
    public long Count
    {
        get => _slots.Skip(_prototypes).Take(_prototypes).Fold(0L, (long n, Slots s) => n + ((s is { } t2_ ? ((long?)t2_.Mesh.InstanceCount) : default(long?)) ?? 0));
    }

    /// <summary>
    /// Instancias por nivel (0 detalle, 1 simple, 2 sombra) y mallas vivas,
    /// para el desglose de la prueba de rendimiento (`rendimiento.md` §9.8).
    /// </summary>
    public string DebugInstances
    {
        get
        {
            var n = DartList<long>.Of(new long[] { 0L, 0L, 0L });
            long meshes = 0;
            foreach (var s in _slots)
            {
                if ((s is null) || (!s.Attached))
                {
                    continue;
                }
                n[s.Lod] += s.Mesh.InstanceCount;
                meshes++;
            }
            return $"{Root.Name}={n.Join("/")}m{meshes}";
        }
    }

    /// <summary>Mallas en la escena ahora (cada una, un dibujo por pase).</summary>
    public long LiveMeshes
    {
        get => _slots.Where((Slots s) => (s is { } t3_ ? ((bool?)t3_.Attached) : default(bool?)) ?? false).Length;
    }

    public IEnumerable<object> Keys
    {
        get => _entries.Keys;
    }

    public bool Contains(object key)
    {
        return _entries.ContainsKey(key);
    }

    /// <summary>
    /// Agrega los objetos [records] (con sus [ids]) del parche [key],
    /// nacidos en [born] (reloj `clock`).
    /// </summary>
    public void Put(object key, float[] records, long[] ids, double born, PatchTier tier, SceneryPresence presence = null)
    {
        Remove(key);
        if (ids.IsEmpty)
        {
            return;
        }
        var e = new InstanceLayerEntry(records, ids, born, tier);
        _entries[key] = e;
        _add(key, e, presence);
    }

    public void SetTier(object key, PatchTier tier, SceneryPresence presence)
    {
        var e = _entries[key];
        if ((e is null) || (e.Tier == tier))
        {
            return;
        }
        // Con un solo nivel, detalle y medio cargan lo mismo.
        bool same = SingleLod && (e.Tier != PatchTier.Far) && (tier != PatchTier.Far);
        e.Tier = tier;
        if (same)
        {
            return;
        }
        _clear(key, e);
        _add(key, e, presence);
    }

    /// <summary>Vuelve a preguntar qué queda en pie en [key].</summary>
    public void Refresh(object key, SceneryPresence presence)
    {
        var e = _entries[key];
        if (e is null)
        {
            return;
        }
        _clear(key, e);
        _add(key, e, presence);
    }

    /// <summary>Cuántas instancias pondría [records] (para repartir el trabajo).</summary>
    public static long CostOf(float[] records)
    {
        return D.DivInt(records.Length, SceneryRecordsLib.RecordStride);
    }

    public void Remove(object key)
    {
        var e = _entries.Remove(key);
        if (e is not null)
        {
            _clear(key, e);
        }
    }

    public void _add(object key, InstanceLayerEntry e, SceneryPresence presence)
    {
        float[] r = e.Records;
        for (long i = 0; i < e.Ids.Length; i++)
        {
            long off = i * SceneryRecordsLib.RecordStride;
            long proto = SceneryRecordsLib.PrototypeOf(r, off) - FirstPrototype;
            if (proto < 0 || proto >= _prototypes)
            {
                continue;
            }
            if ((e.Tier == PatchTier.Far) && (double)r[off + 18] <= InstanceLayerLib.FarOutEnd)
            {
                continue;
            }
            double k = (presence is { } t4_ ? t4_.ScaleOf(e.Ids[i]) : default(double?)) ?? 1.0;
            if (k > 0L)
            {
                k *= (AlsoScale is { } t5_ ? t5_.ScaleOf(e.Ids[i]) : default(double?)) ?? 1.0;
            }
            if (k <= 0L)
            {
                continue;
            }
            if ((CutAt is { } t6_ ? t6_(r, off) : default(bool?)) ?? false)
            {
                continue;
            }
            if (e.Tier == PatchTier.Detail)
            {
                var s0 = _slots[proto];
                if (s0 is not null)
                {
                    s0.Add(key, r, off, e.Born, k);
                    e.Used.Add(proto);
                }
            }
            var s1 = _slots[_prototypes + proto];
            if (s1 is null)
            {
                continue;
            }
            s1.Add(key, r, off, e.Born, k);
            e.Used.Add(_prototypes + proto);
            var shadow = _slots[2 * _prototypes + proto];
            if ((shadow is not null) && (e.Tier != PatchTier.Far))
            {
                shadow.Add(key, r, off, e.Born, k);
                e.Used.Add(2 * _prototypes + proto);
            }
        }
    }

    public void _clear(object key, InstanceLayerEntry e)
    {
        foreach (long s in e.Used)
        {
            _slots[s].RemoveKey(key);
        }
        e.Used.Clear();
    }
}

public partial class InstanceLayerEntry
{
    public readonly float[] Records;
    public readonly long[] Ids;
    public readonly double Born;
    public PatchTier Tier;
    /// <summary>Qué mallas tienen objetos de este parche.</summary>
    public readonly DartSet<long> Used = new DartSet<long>();

    public InstanceLayerEntry(float[] records, long[] ids, double born, PatchTier tier)
    {
        this.Records = records;
        this.Ids = ids;
        this.Born = born;
        this.Tier = tier;
    }
}

public partial class Slots
{
    public readonly InstancedMesh Mesh;
    public readonly global::Worldloom.Motor.Node Node;
    public readonly global::Worldloom.Motor.Node Parent;
    public readonly long Lod;
    public bool Attached = false;
    public readonly DartList<object> _keys = new DartList<object>();
    /// <summary>
    /// Dónde está cada instancia de cada parche (para quitarlas sin
    /// recorrer la malla entera).
    /// </summary>
    public readonly DartMap<object, DartList<long>> _where = new DartMap<object, DartList<long>>();
    public readonly DartList<float[]> _records = new DartList<float[]>();
    public readonly DartList<long> _offsets = new DartList<long>();
    public readonly DartList<double> _borns = new DartList<double>();
    public readonly DartList<double> _scales = new DartList<double>();
    public readonly float[] _attrs = new float[SceneryRecordsLib.RecordAttributesLength];

    public Slots(InstancedMesh mesh, global::Worldloom.Motor.Node node, global::Worldloom.Motor.Node parent, long lod)
    {
        this.Mesh = mesh;
        this.Node = node;
        this.Parent = parent;
        this.Lod = lod;
    }

    public void Add(object key, float[] r, long off, double born, double scale)
    {
        Mesh.AddInstance(InstanceLayerLib.SceneryMatrix(r, off, scale, InstanceLayerLib.SceneryScratch));
        _keys.Add(key);
        _records.Add(r);
        _offsets.Add(off);
        _borns.Add(born);
        _scales.Add(scale);
        (_where[key] ??= new DartList<long>()).Add(_keys.Length - 1);
        _setAttributes(Mesh.InstanceCount - 1);
        if (!Attached)
        {
            Parent.Add(Node);
            Attached = true;
        }
    }

    /// <summary>Quita las instancias de [key] pasando las últimas a sus lugares.</summary>
    public void RemoveKey(object key)
    {
        var mine = _where.Remove(key);
        if (mine is null)
        {
            return;
        }
        // De la última a la primera: la que pasa a un lugar libre nunca es
        // de [key] (las de más atrás ya se quitaron).
        mine.Sort();
        foreach (long slot in mine.Reversed)
        {
            long last = _keys.Length - 1;
            if (slot != last)
            {
                var moved = _where[_keys[last]];
                moved[moved.IndexOf(last)] = slot;
                _keys[slot] = _keys[last];
                _records[slot] = _records[last];
                _offsets[slot] = _offsets[last];
                _borns[slot] = _borns[last];
                _scales[slot] = _scales[last];
                Mesh.SetInstanceTransform(slot, InstanceLayerLib.SceneryMatrix(_records[slot], _offsets[slot], _scales[slot], InstanceLayerLib.SceneryScratch));
                _setAttributes(slot);
            }
            Mesh.RemoveInstanceAt(last);
            _keys.RemoveLast();
            _records.RemoveLast();
            _offsets.RemoveLast();
            _borns.RemoveLast();
            _scales.RemoveLast();
        }
        if (Attached && _keys.IsEmpty)
        {
            Parent.Remove(Node);
            Attached = false;
        }
    }

    public void _setAttributes(long slot)
    {
        float[] r = _records[slot];
        long off = _offsets[slot] + SceneryRecordsLib.RecordAttributesOffset;
        for (long i = 0; i < SceneryRecordsLib.RecordAttributesLength; i++)
        {
            _attrs[i] = (float)((double)r[off + i]);
        }
        _attrs[0] = (float)(_borns[slot]);
        _attrs[3] = (float)((double)Lod);
        Mesh.SetInstanceAttributes(slot, _attrs);
    }
}
public static partial class InstanceLayerLib
{
    /// <summary>
    /// Registros con el fin del fundido más allá de esto siguen en [PatchTier.far]
    /// (que empieza a 280 u del centro del parche: lo de menos alcance ya no se
    /// ve ahí).
    /// </summary>
    public const double FarOutEnd = 180.0;
    /// <summary>Matriz de paso para [sceneryMatrix] (un solo hilo).</summary>
    public static readonly Matrix4 SceneryScratch = new Matrix4(default(Matrix4.CtorZero));

    /// <summary>
    /// Las instancias de una malla y de qué parche es cada una.
    /// Entre qué distancias pinta algo el nivel [lod] con la banda [band]
    /// (`lod_band` de `scenery.fmat`): el detallado, hasta que termina; el
    /// simple, desde que empieza. Fuera de ahí el shader da cobertura 0 y no
    /// se manda a dibujar (`rendimiento.md` §10.8). Medio metro de margen.
    /// </summary>
    public static InstanceRange LodRange(PreprocessedMaterial material, long lod, (double, double) band)
    {
        return ((InstanceRange)(lod switch
        {
            0 => new InstanceRange(TerrainLookLib.EyeOf(material), max: band.Item2 + 0.5),
            1 => new InstanceRange(TerrainLookLib.EyeOf(material), min: band.Item1 - 0.5),
            _ => null,
        }));
    }

    /// <summary>
    /// La matriz del registro en [off], achicada [scale] alrededor de su pie
    /// (lo que rebrota). Con [into] la escribe ahí sin reservar nada (el
    /// motor copia la matriz al recibirla).
    /// </summary>
    public static Matrix4 SceneryMatrix(float[] r, long off, double scale, Matrix4 into = null)
    {
        var m = into ?? new Matrix4(default(Matrix4.CtorZero));
        float[] st = m.Storage;
        for (long i = 0; i < 16; i++)
        {
            st[i] = (float)((i < 12) ? (double)r[off + i] * scale : (double)r[off + i]);
        }
        return m;
    }
}
