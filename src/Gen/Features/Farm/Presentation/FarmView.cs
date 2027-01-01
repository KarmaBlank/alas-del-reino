// Traducido de features/farm/presentation/farm_view.dart.
#nullable disable
namespace Worldloom.Features.Farm.Presentation;


/// <summary>
/// Lo que se dibuja de la granja (`granja.md` §11): tierra arada,
/// cultivos y jaulas en una `InstancedMesh` por prototipo (el material de
/// la escenografía, con su fundido), y el recuadro de la azada. Recibe qué
/// mostrar; no decide nada.
/// </summary>
public partial class FarmView
{
    /// <summary>Prototipos (índice en las capas).</summary>
    public const long Soil = 0;
    /// <summary>Prototipos (índice en las capas).</summary>
    public const long Leaves = 1;
    /// <summary>Prototipos (índice en las capas).</summary>
    public const long Fruit = 2;
    /// <summary>Prototipos (índice en las capas).</summary>
    public const long Cage = 3;
    /// <summary>Prototipos (índice en las capas).</summary>
    public const long Stake = 4;
    /// <summary>Prototipos (índice en las capas).</summary>
    public const long Border = 5;
    public static readonly UnlitMaterial _previewMat = D.Also(new UnlitMaterial(), o1_ =>
    {
        o1_.AlphaMode = AlphaMode.Blend;
        o1_.VertexColorWeight = 1.0;
    });
    public readonly global::Worldloom.Motor.Scene Scene;
    public readonly PreprocessedMaterial Material;
    public readonly InstanceLayer Near;
    public readonly InstanceLayer Far;
    public readonly Node Root = new Node(name: "granja");
    /// <summary>Reloj del material (nacimientos de las instancias).</summary>
    public double Clock = 0.0;
    // ── Recuadro de la azada, la semilla o la regadera (§4.2) ──────────
    public Node _preview;
    public long _previewSig = 0;

    public struct CtorPrivate { }
    public FarmView(CtorPrivate _, global::Worldloom.Motor.Scene scene, PreprocessedMaterial material, InstanceLayer near, InstanceLayer far)
    {
        this.Scene = scene;
        this.Material = material;
        this.Near = near;
        this.Far = far;
        var o2_ = Root;
        o2_.Add(Near.Root);
        o2_.Add(Far.Root);
        Scene.Add(Root);
    }

    /// <summary>
    /// [shareLook] engancha el material a la luz y la **cámara** del mundo
    /// (`WorldGame.shareSceneryLook`). Es obligatorio: `scenery.fmat`
    /// funde cada instancia por su distancia a `camera`; sin ella la cámara
    /// queda en el centro del planeta, todo está a 12 500 u (más allá del
    /// fundido de 60–80 u) y el shader lo descarta: no se ve nada.
    /// </summary>
    public static async Task<FarmView> Create(global::Worldloom.Motor.Scene scene, System.Action<PreprocessedMaterial> shareLook)
    {
        var material = await MaterialRegistryLib.LoadFmatMaterial("assets/materials/scenery.fmat");
        var o3_ = material.Parameters;
        o3_.SetFloat("facet", 0.85);
        o3_.SetVec2("lod_band", Vector2.Create(-2.0, -1.0));
        shareLook(material);
        var meshes = DartList<(MeshData Lod0, MeshData Lod1)>.Of(new (MeshData Lod0, MeshData Lod1)[]
        {
            _pair(FarmMeshes.Soil()),
            _pair(PieceMeshes.PlantLeaves()),
            _pair(PieceMeshes.PlantFruit()),
            _pair(FarmMeshes.Cage()),
            _pair(FarmMeshes.Stake()),
            _pair(FarmMeshes.Border()),
        });
        // Cerca con sombra; lejos sin sombra. Nada entra al reflejo (§11).
        var near = new InstanceLayer(material, meshes.Cast<(MeshData Lod0, MeshData Lod1)?>(), name: "granja-cerca", singleLod: true, shadowLods: DartSet<long>.Of(new long[] { 1L }));
        var far = new InstanceLayer(material, meshes.Cast<(MeshData Lod0, MeshData Lod1)?>(), name: "granja-lejos", singleLod: true);
        return new FarmView(default(FarmView.CtorPrivate), scene, material, near, far) { _meshes = meshes };
    }

    /// <summary>Lo mismo que [Near], pero en el marco de un nodo que se mueve (el lomo de un titán).</summary>
    public (InstanceLayer Layer, Node Node) Carried(string name)
    {
        var layer = new InstanceLayer(Material, _meshes.Cast<(MeshData Lod0, MeshData Lod1)?>(), name: name, singleLod: true, shadowLods: DartSet<long>.Of(new long[] { 1L }), cullInstances: false);
        return (layer, layer.Root);
    }

    DartList<(MeshData Lod0, MeshData Lod1)> _meshes;

    public static (MeshData Lod0, MeshData Lod1) _pair(MeshArraysOfMeshArrays m)
    {
        var d = _data(m);
        return (Lod0: d, Lod1: d);
    }

    public static MeshData _data(MeshArraysOfMeshArrays m)
    {
        return MeshData.Build(positions: m.Positions, normals: m.Normals, colors: m.Colors, texCoords: m.Uvs, indices: D.Wide(m.Indices));
    }

    public void Update(double dt)
    {
        Clock += dt;
        Material.Parameters.SetFloat("clock", Clock);
    }

    /// <summary>Pone (o cambia) [count] registros bajo la clave [key].</summary>
    public void Put(object key, float[] records, long count, bool shadow, double born)
    {
        (shadow ? Far : Near).Remove(key);
        if (count == 0)
        {
            (shadow ? Near : Far).Remove(key);
            return;
        }
        (shadow ? Near : Far).Put(key, records, new long[count], born: born, tier: PatchTier.Detail);
    }

    public void Remove(object key)
    {
        Near.Remove(key);
        Far.Remove(key);
    }

    public IEnumerable<object> Keys
    {
        get => D.Build(new DartSet<object>(), l4_ =>
        {
            l4_.AddAll(Near.Keys);
            l4_.AddAll(Far.Keys);
        });
    }

    public long LiveMeshes
    {
        get => Near.LiveMeshes + Far.LiveMeshes;
    }

    /// <summary>
    /// Muestra placas sobre las celdas: cada una con su centro, sus ejes
    /// (x, arriba, z) y si se puede (verde) o no (naranja). [sig] cambia
    /// cuando cambia lo que se muestra (si no, no se rearma).
    /// </summary>
    public void ShowCells(DartList<(Vector3 At, bool Ok, Vector3 Up, Vector3 X, Vector3 Z)> cells, long sig)
    {
        if (cells.IsEmpty)
        {
            if (_preview is not null)
            {
                Root.Remove(_preview);
            }
            _preview = null;
            _previewSig = 0L;
            return;
        }
        if ((_preview is not null) && (sig == _previewSig))
        {
            return;
        }
        _previewSig = sig;
        if (_preview is not null)
        {
            Root.Remove(_preview);
        }
        var origin = (((Vector3 At, bool Ok, Vector3 Up, Vector3 X, Vector3 Z))(object)cells.First).At.Clone();
        var b = new MeshBuilder();
        // La placa cubre la celda (0,7 u desde la obra ×1,75), con un margen.
        const double h = 0.31999999999999995;
        const double lift = 0.07;
        foreach ((Vector3 At, bool Ok, Vector3 Up, Vector3 X, Vector3 Z) c in cells)
        {
            // El «no» en rojo intenso y más opaco: el naranja translúcido no se
            // leía sobre la arena ni la nieve (prueba del 2026-12-08).
            Vector3 color = c.Ok ? Vector3.Create(0.45, 1.0, 0.5) : Vector3.Create(0.95, 0.12, 0.08);
            double alpha = c.Ok ? 0.4 : 0.6;
            var o = c.At - origin + (c.Up * lift);
            var ids = D.Build(new DartList<long>(), l5_ =>
            {
                foreach (var it6_ in DartList<(double, double)>.Unmodifiable(new (double, double)[]
                {
                    (-1.0, -1.0),
                    (-1.0, 1.0),
                    (1.0, 1.0),
                    (1.0, -1.0),
                }))
                {
                    double sx = it6_.Item1;
                    double sz = it6_.Item2;
                    l5_.Add(b.Vertex(o + (c.X * (sx * h)) + (c.Z * (sz * h)), c.Up, color, alpha));
                }
            });
            b.Triangle(ids[0], ids[1], ids[2]);
            b.Triangle(ids[0], ids[2], ids[3]);
            // Borde oscuro de la placa: se ve sobre cualquier suelo.
            const double e = 0.035;
            Vector3 edge = c.Ok ? Vector3.Create(0.05, 0.3, 0.08) : Vector3.Create(0.3, 0.02, 0.01);
            var corners = D.Build(new DartList<(Vector3, Vector3)>(), l7_ =>
            {
                foreach (var it8_ in DartList<(double, double)>.Unmodifiable(new (double, double)[]
                {
                    (-1.0, -1.0),
                    (-1.0, 1.0),
                    (1.0, 1.0),
                    (1.0, -1.0),
                }))
                {
                    double sx = it8_.Item1;
                    double sz = it8_.Item2;
                    l7_.Add((o + (c.X * (sx * h)) + (c.Z * (sz * h)), o + (c.X * (sx * (h - e))) + (c.Z * (sz * (h - e)))));
                }
            });
            for (long k = 0; k < 4; k++)
            {
                var (p0, q0) = corners[k];
                var (p1, q1) = corners[D.Mod((k + 1), 4)];
                var up = c.Up * 0.002;
                var v = DartList<long>.Of(new long[]
                {
                    b.Vertex(p0 + up, c.Up, edge, 0.85),
                    b.Vertex(p1 + up, c.Up, edge, 0.85),
                    b.Vertex(q1 + up, c.Up, edge, 0.85),
                    b.Vertex(q0 + up, c.Up, edge, 0.85),
                });
                // Las dos caras (la cinta no sabe de qué lado se mira).
                b.Triangle(v[0], v[1], v[2]);
                b.Triangle(v[0], v[2], v[3]);
                b.Triangle(v[0], v[2], v[1]);
                b.Triangle(v[0], v[3], v[2]);
            }
        }
        var geo = MeshGeometry.FromMeshData(_data(b.Build()));
        var o9_ = new Node(name: "granja-recuadro", mesh: new Mesh(geo, _previewMat));
        o9_.ShadowCastingMode = ShadowCastingMode.Off;
        o9_.Layers = RenderLayers.Clouds;
        o9_.LocalTransform = Matrix4.Translation(origin);
        _preview = o9_;
        Root.Add(_preview);
    }

    public void Dispose()
    {
        if (Root.Parent is { } t10_) t10_.Remove(Root);
    }
}
