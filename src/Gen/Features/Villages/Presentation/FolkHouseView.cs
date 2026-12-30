// Traducido de features/villages/presentation/folk_house_view.dart.
#nullable disable
namespace Worldloom.Features.Villages.Presentation;
using Pieces = global::Worldloom.Features.Building.Domain.Pieces;


/// <summary>
/// Las casas de aldea de piezas (`aldeas_y_liga.md` §16.7): las mismas
/// mallas de construcción en una capa instanciada con dos niveles (la
/// pieza entera y su malla simple) que se funden entre 60 y 80 u. Recibe
/// qué mostrar; no decide nada.
/// </summary>
public partial class FolkHouseView
{
    /// <summary>Dónde se funde la pieza entera con su malla simple (u).</summary>
    public const double NearFadeStart = 60.0;
    /// <summary>Dónde se funde la pieza entera con su malla simple (u).</summary>
    public const double NearFadeEnd = 80.0;
    public readonly global::Worldloom.Motor.Scene Scene;
    public readonly PreprocessedMaterial Material;
    public readonly InstanceLayer Layer;
    /// <summary>Reloj del material (nacimientos de las instancias).</summary>
    public double Clock = 0.0;
    // ── Casas unidas (`construccion_v3.md` §10) ────────────────────────
    public readonly DartMap<object, FusedHouse> _fused = new DartMap<object, FusedHouse>();
    /// <summary>Las que se están subiendo, de a un trozo por cuadro ([pumpFused]).</summary>
    public readonly DartMap<object, FusedHouse> _incoming = new DartMap<object, FusedHouse>();
    // ── Aldeas lejanas en pocas mallas (`rendimiento.md` §10.8) ────────
    public readonly DartMap<object, FarTown> _townsFar = new DartMap<object, FarTown>();

    public struct CtorPrivate { }
    public FolkHouseView(CtorPrivate _, global::Worldloom.Motor.Scene scene, PreprocessedMaterial material, InstanceLayer layer)
    {
        this.Scene = scene;
        this.Material = material;
        this.Layer = layer;
        Scene.Add(Layer.Root);
    }

    /// <summary>
    /// [shareLook] engancha el material a la luz y la cámara del mundo
    /// (`WorldGame.shareSceneryLook`): sin la cámara el shader lo descarta.
    /// </summary>
    public static async Task<FolkHouseView> Create(global::Worldloom.Motor.Scene scene, System.Action<PreprocessedMaterial> shareLook)
    {
        var material = await MaterialRegistryLib.LoadFmatMaterial("assets/materials/scenery.fmat");
        var o1_ = material.Parameters;
        o1_.SetFloat("facet", 0.85);
        o1_.SetVec2("lod_band", Vector2.Create(NearFadeStart, NearFadeEnd));
        shareLook(material);
        var meshes = D.Build(new DartList<(MeshData Lod0, MeshData Lod1)?>(), l2_ =>
        {
            foreach (var p in Pieces.All)
            {
                l2_.Add((Lod0: _data(PieceMeshes.Build(p.Id)), Lod1: _data(PieceMeshes.Lod(p.Id))));
            }
            l2_.Add(null);
            l2_.Add(null);
            foreach (var id in PieceRecords.LeafIds)
            {
                l2_.Add(_pair(_data(PieceMeshes.DoorLeaf(id))));
            }
            l2_.Add(_pair(_mount(ResourceMeshes.Bed())));
        });
        var layer = new InstanceLayer(material, meshes, name: "casas-aldea", shadowLods: DartSet<long>.Of(new long[] { 0L }), lodBand: (NearFadeStart, NearFadeEnd));
        return new FolkHouseView(default(FolkHouseView.CtorPrivate), scene, material, layer);
    }

    public static (MeshData Lod0, MeshData Lod1) _pair(MeshData d)
    {
        return (Lod0: d, Lod1: d);
    }

    public static MeshData _data(MeshArraysOfMeshArrays m)
    {
        return MeshData.Build(positions: m.Positions, normals: m.Normals, colors: m.Colors, texCoords: m.Uvs, indices: D.Wide(m.Indices));
    }

    public static MeshData _mount(MeshArrays m)
    {
        float[] pos = m.Positions;
        return MeshData.Build(positions: pos, normals: m.Normals, colors: m.Colors, texCoords: new float[(D.DivInt(pos.Length, 3)) * 2], indices: D.Wide(m.Indices));
    }

    public void Update(double dt)
    {
        Clock += dt;
        Material.Parameters.SetFloat("clock", Clock);
    }

    /// <summary>
    /// Pone (o cambia) los [count] registros de [key]: con la pieza entera
    /// ([near]) o solo la simple.
    /// </summary>
    public void Put(object key, float[] records, long count, double born, bool near)
    {
        Layer.Put(key, records, new long[count], born: born, tier: near ? PatchTier.Detail : PatchTier.Mid);
    }

    public void SetNear(object key, bool near)
    {
        Layer.SetTier(key, near ? PatchTier.Detail : PatchTier.Mid, null);
        _setFusedNear(key, near);
    }

    public bool Contains(object key)
    {
        return Layer.Contains(key);
    }

    public void Remove(object key)
    {
        Layer.Remove(key);
        DropFused(key);
    }

    public long LiveMeshes
    {
        get => Layer.LiveMeshes + _fused.Values.Fold(0L, (long n, FusedHouse f) => n + f.On.Length);
    }

    public void Dispose()
    {
        foreach (var k in _fused.Keys.ToList())
        {
            DropFused(k);
        }
        Scene.Remove(Layer.Root);
    }

    public bool HasFused(object key)
    {
        return _fused.ContainsKey(key);
    }

    /// <summary>
    /// Encola la malla unida [m] de la casa [key] (marco [frame]): el nivel
    /// 0 (con sombra) de cerca y el 1 siempre, con el fundido de la capa.
    /// [ready] se llama cuando ya se dibuja.
    /// </summary>
    public void PutFused(object key, Matrix4 frame, PackedObra m, double born, double fadeStart, double fadeEnd, bool near, System.Action ready)
    {
        _incoming[key] = new FusedHouse(frame.Clone(), m, born, fadeStart, fadeEnd, near, ready);
    }

    /// <summary>Sube un trozo (lo llama la aldea cada cuadro).</summary>
    public void PumpFused()
    {
        foreach (var t in _townsFar.Values)
        {
            if (t.Ready)
            {
                continue;
            }
            t.Nodes.Add(_node(t.Mesh, t.Mesh.Meshes.Far[t.Nodes.Length], 1.25));
            return;
        }
        if (_incoming.IsEmpty)
        {
            return;
        }
        var key = _incoming.Keys.First;
        var f = _incoming[key];
        if (f.BuildOne(this))
        {
            return;
        }
        _incoming.Remove(key);
        var old = _fused.Remove(key);
        if (!D.Identical(old, f))
        {
            _detach(old);
        }
        _fused[key] = f;
        _attach(f, f.Near);
        if (f.PendingSwitch)
        {
            f.PendingSwitch = false;
        }
        else
        {
            f.Ready();
        }
    }

    public bool HasTown(object key)
    {
        return (_townsFar[key] is { } t3_ ? ((bool?)t3_.Ready) : default(bool?)) ?? false;
    }

    /// <summary>
    /// Deja lista la malla [m] de la aldea entera (marco [frame]); se sube de
    /// a un trozo por cuadro y no se ve hasta [showTown].
    /// </summary>
    public void PutTown(object key, Matrix4 frame, PackedObra m, double fadeStart, double fadeEnd)
    {
        _townsFar[key] = new FarTown(new FusedHouse(frame, m, -1e3, fadeStart, fadeEnd, false, () =>
        {
        }));
    }

    /// <summary>
    /// Cambia entre la malla de la aldea y las de lejos de [houses], en el
    /// mismo cuadro. Las dos pintan lo mismo: no hay fundido que hacer.
    /// </summary>
    public void ShowTown(object key, bool on, IEnumerable<object> houses)
    {
        var t = _townsFar[key];
        if ((t is null) || (t.On == on))
        {
            return;
        }
        t.On = on;
        foreach (var n in t.Nodes)
        {
            if (on)
            {
                Layer.Root.Add(n);
            }
            else
            {
                Layer.Root.Remove(n);
            }
        }
        foreach (var h in houses)
        {
            foreach (var n in (_fused[h] is { } t4_ ? t4_.Lod1 : default(DartList<Node>)) ?? new DartList<Node>())
            {
                n.Visible = !on;
            }
        }
    }

    public void DropTown(object key)
    {
        var t = _townsFar.Remove(key);
        if ((t is null) || (!t.On))
        {
            return;
        }
        t.Nodes.ForEach(Layer.Root.Remove);
    }

    public Node _node(FusedHouse h, PackedChunk c, double lod)
    {
        var mesh = new InstancedMesh(geometry: FusedGeometryLib.FusedGeometry(c), material: Material);
        mesh.Range = InstanceLayerLib.LodRange(Material, D.Round(lod), (NearFadeStart, NearFadeEnd));
        float[] r = PieceRecords.Record(h.Frame, 0L, moss: c.Stone ? 0.35 : 0.0);
        float[] attrs = new float[SceneryRecordsLib.RecordAttributesLength];
        for (long i = 0; i < SceneryRecordsLib.RecordAttributesLength; i++)
        {
            attrs[i] = (float)((double)r[SceneryRecordsLib.RecordAttributesOffset + i]);
        }
        attrs[0] = (float)(h.Born);
        attrs[1] = (float)(h.FadeStart);
        attrs[2] = (float)(h.FadeEnd);
        attrs[3] = (float)(lod);
        mesh.AddInstance(h.Frame);
        mesh.SetInstanceAttributes(0L, attrs);
        var o5_ = new Node(name: $"casa-unida-lod{D.S(lod)}");
        o5_.AddComponent(new InstancedMeshComponent(mesh));
        o5_.ShadowCastingMode = (lod == 0) ? ShadowCastingMode.On : ShadowCastingMode.Off;
        o5_.Layers = RenderLayers.Clouds;
        return o5_;
    }

    public void _setFusedNear(object key, bool near)
    {
        if (_incoming[key] is { } t6_) t6_.Near = near;
        var f = _fused[key];
        if ((f is null) || (f.Near == near))
        {
            return;
        }
        f.Near = near;
        if (f.Complete)
        {
            _attach(f, near);
        }
        else
        {
            _incoming[key] ??= D.Also(f, o7_ => { o7_.PendingSwitch = true; });
        }
    }

    public void _attach(FusedHouse f, bool near)
    {
        var want = D.Build(new DartList<Node>(), l8_ =>
        {
            l8_.AddAll(f.Lod1);
            if (near)
            {
                l8_.AddAll(f.Lod0);
            }
        });
        foreach (var n in f.On)
        {
            if (!want.Contains(n))
            {
                Layer.Root.Remove(n);
            }
        }
        foreach (var n in want)
        {
            if (!f.On.Contains(n))
            {
                Layer.Root.Add(n);
            }
        }
        f.On = want;
    }

    public void _detach(FusedHouse f)
    {
        if (f is null)
        {
            return;
        }
        foreach (var n in f.On)
        {
            Layer.Root.Remove(n);
        }
        f.On = new DartList<Node>();
    }

    public void DropFused(object key)
    {
        _incoming.Remove(key);
        _detach(_fused.Remove(key));
    }
}

public partial class FarTown
{
    public readonly FusedHouse Mesh;
    public readonly DartList<Node> Nodes = new DartList<Node>();
    public bool On = false;

    public FarTown(FusedHouse mesh)
    {
        this.Mesh = mesh;
    }

    public bool Ready
    {
        get => Nodes.Length == Mesh.Meshes.Far.Length;
    }
}

public partial class FusedHouse
{
    public readonly Matrix4 Frame;
    public readonly PackedObra Meshes;
    public readonly double Born;
    public readonly double FadeStart;
    public readonly double FadeEnd;
    public bool Near;
    public readonly System.Action Ready;
    public bool PendingSwitch = false;
    public readonly DartList<Node> Lod0 = new DartList<Node>();
    public readonly DartList<Node> Lod1 = new DartList<Node>();
    public DartList<Node> On = new DartList<Node>();

    public FusedHouse(Matrix4 frame, PackedObra meshes, double born, double fadeStart, double fadeEnd, bool near, System.Action ready)
    {
        this.Frame = frame;
        this.Meshes = meshes;
        this.Born = born;
        this.FadeStart = fadeStart;
        this.FadeEnd = fadeEnd;
        this.Near = near;
        this.Ready = ready;
    }

    /// <summary>Lo que hace falta para su distancia ya está subido.</summary>
    public bool Complete
    {
        get => (Lod1.Length == Meshes.Far.Length) && ((!Near) || (Lod0.Length == Meshes.Near.Length));
    }

    /// <summary>
    /// Sube el próximo trozo que falta (primero el nivel 1, que se ve
    /// siempre); false si ya estaba lo de su distancia.
    /// </summary>
    public bool BuildOne(FolkHouseView v)
    {
        if (Lod1.Length < Meshes.Far.Length)
        {
            Lod1.Add(v._node(this, Meshes.Far[Lod1.Length], 1.0));
            return true;
        }
        if (Near && Lod0.Length < Meshes.Near.Length)
        {
            Lod0.Add(v._node(this, Meshes.Near[Lod0.Length], 0.0));
            return true;
        }
        return false;
    }
}
