// Traducido de features/building/presentation/building_view.dart.
#nullable disable
namespace Worldloom.Features.Building.Presentation;
using Pieces = global::Worldloom.Features.Building.Domain.Pieces;


/// <summary>Cómo se ve una malla de planos (§9.2, §9.3).</summary>
public sealed partial class PlanLook : DartEnum
{
    public static readonly PlanLook Scaffold = new("scaffold", 0);
    public static readonly PlanLook Ghost = new("ghost", 1);
    public static readonly PlanLook Bad = new("bad", 2);
    public static readonly PlanLook BadBox = new("badBox", 3);
    public static readonly PlanLook CopyBox = new("copyBox", 4);
    public static readonly PlanLook Outline = new("outline", 5);

    public static readonly DartList<PlanLook> Values = DartList<PlanLook>.Unmodifiable(new PlanLook[] { Scaffold, Ghost, Bad, BadBox, CopyBox, Outline });

    private PlanLook(string enumName, long enumIndex) : base(enumName, enumIndex) { }
}

/// <summary>
/// Lo que se dibuja de la fase 9 (`construccion.md` §11): las piezas de
/// todas las bases en una `InstancedMesh` por tipo (el material pintado
/// de la escenografía), las plantas, el fantasma, el equipo del ave y el
/// polvo. Recibe qué mostrar; no decide nada.
/// </summary>
public partial class BuildingView
{
    /// <summary>Tope de variantes (tipo, máscara) guardadas.</summary>
    public const long MaxVariants = 256;
    public static readonly UnlitMaterial _good = D.Also(new UnlitMaterial(), o1_ =>
    {
        o1_.AlphaMode = AlphaMode.Blend;
        o1_.BaseColorFactor = Vector4.Create(0.45, 1.0, 0.5, 0.5);
    });
    public static readonly UnlitMaterial _bad = D.Also(new UnlitMaterial(), o2_ =>
    {
        o2_.AlphaMode = AlphaMode.Blend;
        o2_.BaseColorFactor = Vector4.Create(1.0, 0.35, 0.3, 0.5);
    });
    public static readonly UnlitMaterial _goodBox = D.Also(new UnlitMaterial(), o3_ =>
    {
        o3_.AlphaMode = AlphaMode.Blend;
        o3_.BaseColorFactor = Vector4.Create(0.55, 1.0, 0.6, 0.9);
    });
    public static readonly UnlitMaterial _badBox = D.Also(new UnlitMaterial(), o4_ =>
    {
        o4_.AlphaMode = AlphaMode.Blend;
        o4_.BaseColorFactor = Vector4.Create(1.0, 0.4, 0.35, 0.9);
    });
    // Ámbar: se puede, pero al borde del voladizo (`construccion_v3.md` §3).
    public static readonly UnlitMaterial _weak = D.Also(new UnlitMaterial(), o5_ =>
    {
        o5_.AlphaMode = AlphaMode.Blend;
        o5_.BaseColorFactor = Vector4.Create(1.0, 0.78, 0.25, 0.5);
    });
    public static readonly UnlitMaterial _weakBox = D.Also(new UnlitMaterial(), o6_ =>
    {
        o6_.AlphaMode = AlphaMode.Blend;
        o6_.BaseColorFactor = Vector4.Create(1.0, 0.8, 0.3, 0.9);
    });
    /// <summary>
    /// Los mismos colores en `ghost.fmat`, que deja su profundidad a las
    /// nubes (§7.4); null hasta que cargan (o si no cargan: los de arriba).
    /// </summary>
    public static global::Worldloom.Motor.Material _gGood;
    /// <summary>
    /// Los mismos colores en `ghost.fmat`, que deja su profundidad a las
    /// nubes (§7.4); null hasta que cargan (o si no cargan: los de arriba).
    /// </summary>
    public static global::Worldloom.Motor.Material _gBad;
    /// <summary>
    /// Los mismos colores en `ghost.fmat`, que deja su profundidad a las
    /// nubes (§7.4); null hasta que cargan (o si no cargan: los de arriba).
    /// </summary>
    public static global::Worldloom.Motor.Material _gGoodBox;
    /// <summary>
    /// Los mismos colores en `ghost.fmat`, que deja su profundidad a las
    /// nubes (§7.4); null hasta que cargan (o si no cargan: los de arriba).
    /// </summary>
    public static global::Worldloom.Motor.Material _gBadBox;
    /// <summary>
    /// Los mismos colores en `ghost.fmat`, que deja su profundidad a las
    /// nubes (§7.4); null hasta que cargan (o si no cargan: los de arriba).
    /// </summary>
    public static global::Worldloom.Motor.Material _gWeak;
    /// <summary>
    /// Los mismos colores en `ghost.fmat`, que deja su profundidad a las
    /// nubes (§7.4); null hasta que cargan (o si no cargan: los de arriba).
    /// </summary>
    public static global::Worldloom.Motor.Material _gWeakBox;
    // ── Planos y andamios (§9.2) ───────────────────────────────────────
    // Opacidad propia (§9.2): las mallas van opacas por vértice y el
    // material pone el alfa.
    public static readonly UnlitMaterial _scaffold = D.Also(new UnlitMaterial(), o7_ =>
    {
        o7_.AlphaMode = AlphaMode.Blend;
        o7_.BaseColorFactor = Vector4.Create(0.45, 0.72, 1.0, 0.4);
    });
    public static readonly UnlitMaterial _planGood = D.Also(new UnlitMaterial(), o8_ =>
    {
        o8_.AlphaMode = AlphaMode.Blend;
        o8_.BaseColorFactor = Vector4.Create(0.5, 0.8, 1.0, 0.55);
    });
    public static readonly UnlitMaterial _copyBox = D.Also(new UnlitMaterial(), o9_ =>
    {
        o9_.AlphaMode = AlphaMode.Blend;
        o9_.BaseColorFactor = Vector4.Create(1.0, 0.82, 0.35, 0.9);
    });
    // Contorno del piso y flecha de la puerta (§9.2): firme, se ve de lejos.
    public static readonly UnlitMaterial _outline = D.Also(new UnlitMaterial(), o10_ =>
    {
        o10_.AlphaMode = AlphaMode.Blend;
        o10_.BaseColorFactor = Vector4.Create(0.6, 0.9, 1.0, 0.9);
    });
    public readonly global::Worldloom.Motor.Scene Scene;
    public readonly PreprocessedMaterial Material;
    public readonly InstanceLayer Near;
    public readonly InstanceLayer Far;
    public readonly DartList<(MeshData Lod0, MeshData Lod1)> _meshes;
    public readonly DartList<(MeshData Lod0, MeshData Lod1)> _simple;
    public readonly Node Root = new Node(name: "fase9");
    /// <summary>
    /// Las obras que viajan sobre un titán (`colosales.md` §11.3): cada una
    /// con sus capas colgadas de un nodo cuya matriz es su marco. Las piezas
    /// van en el marco local y no se reescriben al caminar.
    /// </summary>
    public readonly DartMap<long, (InstanceLayer Far, InstanceLayer Near, Node Node)> _carried = new DartMap<long, (InstanceLayer Far, InstanceLayer Near, Node Node)>();
    public readonly ParticleSystem Particles = new ParticleSystem();
    /// <summary>Reloj del material (nacimientos de las instancias).</summary>
    public double Clock = 0.0;
    /// <summary>Una capa por variante, armada la primera vez que se ve.</summary>
    public readonly DartMap<(string, long), (InstanceLayer Far, DartSet<object> Keys, InstanceLayer Near)> _variants = new DartMap<(string, long), (InstanceLayer Far, DartSet<object> Keys, InstanceLayer Near)>();
    public readonly DartMap<object, (string, long)> _variantOf = new DartMap<object, (string, long)>();
    /// <summary>Cuándo se usó por última vez cada variante (para soltar las viejas).</summary>
    public readonly DartMap<(string, long), long> _variantUse = new DartMap<(string, long), long>();
    public long _variantClock = 0;
    /// <summary>
    /// Por obra, sus mallas unidas en la escena (de cerca y de lejos, en
    /// trozos): una instancia cada una, en el marco de la obra.
    /// </summary>
    public readonly DartMap<long, Fused> _fused = new DartMap<long, Fused>();
    /// <summary>
    /// Las que se están subiendo: un trozo por cuadro ([pumpFused]); la obra
    /// sigue con lo de antes hasta que esté lo que hace falta.
    /// </summary>
    public readonly DartMap<long, Fused> _incoming = new DartMap<long, Fused>();
    // ── Fantasma (§5) ──────────────────────────────────────────────────
    public Node _ghost;
    // ── Fantasma (§5) ──────────────────────────────────────────────────
    public Node _box;
    public string _ghostType;
    public long _ghostMask = 0;
    public bool? _ghostOk;
    public bool _ghostWeak = false;
    public readonly DartMap<string, MeshGeometry> _ghostGeo = new DartMap<string, MeshGeometry>();
    public readonly DartMap<string, MeshGeometry> _boxGeo = new DartMap<string, MeshGeometry>();
    public readonly DartMap<object, Node> _plans = new DartMap<object, Node>();
    // El cuerpo del fantasma de un plano (§13): su geometría se arma una vez
    // por plano y giro; moverlo es cambiar la matriz del nodo.
    public Node _planBody;
    public object _planBodyKey;
    public bool? _planBodyOk;
    public readonly DartMap<object, MeshGeometry> _planBodyGeo = new DartMap<object, MeshGeometry>();
    // ── Equipo del ave (§8) ────────────────────────────────────────────
    public DartMap<GearSlot, Node> Gear;
    /// <summary>El amuleto tiene su propio material: su piedra cambia de color.</summary>
    public readonly PhysicallyBasedMaterial _amulet = D.Also(new PhysicallyBasedMaterial(), o11_ =>
    {
        o11_.BaseColorFactor = Vector4.Create(1.0, 1.0, 1.0, 1.0);
        o11_.RoughnessFactor = 0.4;
    });

    public struct CtorPrivate { }
    public BuildingView(CtorPrivate _, global::Worldloom.Motor.Scene scene, PreprocessedMaterial material, InstanceLayer near, InstanceLayer far, DartList<(MeshData Lod0, MeshData Lod1)> _meshes, DartList<(MeshData Lod0, MeshData Lod1)> _simple)
    {
        this.Scene = scene;
        this.Material = material;
        this.Near = near;
        this.Far = far;
        this._meshes = _meshes;
        this._simple = _simple;
        var o12_ = Root;
        o12_.Add(Near.Root);
        o12_.Add(Far.Root);
        Particles.Root.Layers = RenderLayers.Clouds;
        foreach (var c in Particles.Root.Children)
        {
            c.Layers = RenderLayers.Clouds;
        }
        Root.Add(Particles.Root);
        Scene.Add(Root);
        _buildGear();
    }

    public static async Task<BuildingView> Create(global::Worldloom.Motor.Scene scene)
    {
        var material = await MaterialRegistryLib.LoadFmatMaterial("assets/materials/scenery.fmat");
        await _loadGhost();
        // Caras planas (tallado de madera y piedra) y un solo nivel.
        var o13_ = material.Parameters;
        o13_.SetFloat("facet", 0.85);
        o13_.SetVec2("lod_band", Vector2.Create(-2.0, -1.0));
        var plants = D.Build(new DartList<(MeshData Lod0, MeshData Lod1)>(), l14_ =>
        {
            l14_.Add(_pair(PieceMeshes.PlantLeaves()));
            l14_.Add(_pair(PieceMeshes.PlantFruit()));
            foreach (var id in PieceRecords.LeafIds)
            {
                l14_.Add(_pair(PieceMeshes.DoorLeaf(id)));
            }
        });
        var meshes = D.Build(new DartList<(MeshData Lod0, MeshData Lod1)>(), l15_ =>
        {
            foreach (var p in Pieces.All)
            {
                l15_.Add(_pair(PieceMeshes.Build(p.Id)));
            }
            l15_.AddAll(plants);
        });
        // Lejos, la malla simple de cada pieza (caja o cuña, §13).
        var simple = D.Build(new DartList<(MeshData Lod0, MeshData Lod1)>(), l16_ =>
        {
            foreach (var p in Pieces.All)
            {
                l16_.Add(_pair(PieceMeshes.Lod(p.Id)));
            }
            l16_.AddAll(plants);
        });
        // Cerca, con sombra; lejos, sin sombra (§13). Ninguna entra al reflejo.
        var near = new InstanceLayer(material, meshes.Cast<(MeshData Lod0, MeshData Lod1)?>(), name: "bases-cerca", singleLod: true, shadowLods: DartSet<long>.Of(new long[] { 1L }));
        var far = new InstanceLayer(material, simple.Cast<(MeshData Lod0, MeshData Lod1)?>(), name: "bases-lejos", singleLod: true);
        return new BuildingView(default(BuildingView.CtorPrivate), scene, material, near, far, meshes, simple);
    }

    public static (MeshData Lod0, MeshData Lod1) _pair(MeshArraysOfMeshArrays m)
    {
        var d = _data(m);
        return (Lod0: d, Lod1: d);
    }

    public static MeshData _data(MeshArraysOfMeshArrays m)
    {
        return MeshData.Build(positions: m.Positions, normals: m.Normals, colors: m.Colors, texCoords: m.Uvs, indices: D.Wide(m.Indices));
    }

    public void Update(double dt, Vector3 camera)
    {
        Clock += dt;
        Material.Parameters.SetFloat("clock", Clock);
        Particles.Update(dt, camera);
    }

    public long VariantCount
    {
        get => _variants.Length;
    }

    /// <summary>Si la capa de la variante ya está armada (usarla no cuesta nada).</summary>
    public bool HasVariant(string type, long mask)
    {
        return _variants.ContainsKey((type, mask));
    }

    /// <summary>
    /// Como [put], para una pared [type] con huecos [mask] (≠ 0): va a la
    /// capa de su variante.
    /// </summary>
    public void PutVariant(object key, string type, long mask, float[] record, bool shadow, double born)
    {
        (string, long) v = (type, mask);
        if (!D.Eq(_variantOf.Get(key), v))
        {
            _dropVariantKey(key);
        }
        Near.Remove(key);
        Far.Remove(key);
        (InstanceLayer Far, DartSet<object> Keys, InstanceLayer Near) layer = _variants.Get(v) ?? _newVariant(v);
        _variantOf[key] = v;
        layer.Keys.Add(key);
        _variantUse[v] = (++_variantClock);
        (shadow ? layer.Far : layer.Near).Remove(key);
        (shadow ? layer.Near : layer.Far).Put(key, record, DartTyped.Int64ListFromList(DartList<long>.Unmodifiable(new long[] { 0L })), born: born, tier: PatchTier.Detail);
    }

    public (InstanceLayer Far, DartSet<object> Keys, InstanceLayer Near) _newVariant((string, long) v)
    {
        if (_variants.Length >= MaxVariants)
        {
            // Suelta las que nadie usa, de la más vieja a la más nueva.
            var idle = D.Build(new DartList<(string, long)>(), l17_ =>
            {
                foreach (var e in _variants.Entries)
                {
                    if ((((InstanceLayer Far, DartSet<object> Keys, InstanceLayer Near))(object)e.Value).Keys.IsEmpty)
                    {
                        l17_.Add((((string, long))(object)e.Key));
                    }
                }
            });
            idle.Sort(((string, long) a, (string, long) b) => D.Compare((_variantUse.Get(a) ?? 0), _variantUse.Get(b) ?? 0));
            foreach ((string, long) k in idle.Take(_variants.Length - MaxVariants + 1))
            {
                (InstanceLayer Far, DartSet<object> Keys, InstanceLayer Near) l2 = _variants.RemoveOrNull(k).Value;
                _variantUse.RemoveOrNull(k);
                var o18_ = Root;
                o18_.Remove(l2.Near.Root);
                o18_.Remove(l2.Far.Root);
            }
        }
        (MeshData Lod0, MeshData Lod1) mesh = _pair(WallHoleMeshes.Build(v.Item1, v.Item2));
        long first = Pieces.IndexOf(v.Item1);
        var n = new InstanceLayer(Material, DartList<(MeshData Lod0, MeshData Lod1)?>.Of(new (MeshData Lod0, MeshData Lod1)?[] { mesh }), name: "hueco-cerca", singleLod: true, shadowLods: DartSet<long>.Of(new long[] { 1L }), firstPrototype: first);
        var f = new InstanceLayer(Material, DartList<(MeshData Lod0, MeshData Lod1)?>.Of(new (MeshData Lod0, MeshData Lod1)?[] { mesh }), name: "hueco-lejos", singleLod: true, firstPrototype: first);
        var o19_ = Root;
        o19_.Add(n.Root);
        o19_.Add(f.Root);
        (InstanceLayer Far, DartSet<object> Keys, InstanceLayer Near) l = (Far: f, Keys: new DartSet<object>(), Near: n);
        _variants[v] = l;
        return l;
    }

    public void _dropVariantKey(object key)
    {
        (string, long)? v = _variantOf.RemoveOrNull(key);
        if (v is null)
        {
            return;
        }
        (InstanceLayer Far, DartSet<object> Keys, InstanceLayer Near)? l = _variants.Get(v.Value);
        if (l is null)
        {
            return;
        }
        l.Value.Near.Remove(key);
        l.Value.Far.Remove(key);
        l.Value.Keys.Remove(key);
    }

    /// <summary>Pone (o cambia) una pieza o planta [key] en la capa cercana o lejana.</summary>
    public void Put(object key, float[] record, bool shadow, double born)
    {
        _dropVariantKey(key);
        (shadow ? Far : Near).Remove(key);
        (shadow ? Near : Far).Put(key, record, DartTyped.Int64ListFromList(DartList<long>.Unmodifiable(new long[] { 0L })), born: born, tier: PatchTier.Detail);
    }

    /// <summary>Pone varios registros ([count]) bajo una sola clave (la planta).</summary>
    public void PutMany(object key, float[] records, long count, bool shadow, double born)
    {
        (shadow ? Far : Near).Remove(key);
        (shadow ? Near : Far).Put(key, records, new long[count], born: born, tier: PatchTier.Detail);
    }

    public void Remove(object key)
    {
        _dropVariantKey(key);
        Near.Remove(key);
        Far.Remove(key);
        foreach ((InstanceLayer Far, InstanceLayer Near, Node Node) c in _carried.Values)
        {
            c.Near.Remove(key);
            c.Far.Remove(key);
        }
    }

    public (InstanceLayer Far, InstanceLayer Near, Node Node) _carrier(long @base)
    {
        return _carried.PutIfAbsent(@base, () => ((System.Func<(InstanceLayer Far, InstanceLayer Near, Node Node)>)(() =>
        {
            // Sin recorte por instancia: las matrices van en el marco local.
            var n = new InstanceLayer(Material, _meshes.Cast<(MeshData Lod0, MeshData Lod1)?>(), name: "lomo-cerca", singleLod: true, shadowLods: DartSet<long>.Of(new long[] { 1L }), cullInstances: false);
            var f = new InstanceLayer(Material, _simple.Cast<(MeshData Lod0, MeshData Lod1)?>(), name: "lomo-lejos", singleLod: true, cullInstances: false);
            var node = new Node(name: $"obra-lomo-{@base}");
            node.Add(n.Root);
            node.Add(f.Root);
            Root.Add(node);
            return (Far: f, Near: n, Node: node);
        }))());
    }

    /// <summary>Mueve la obra que viaja [base] a su marco [m] (local → mundo).</summary>
    public void Carry(long @base, Matrix4 m)
    {
        _carrier(@base).Node.LocalTransform = m;
    }

    /// <summary>
    /// Como [put], para una pieza de la obra que viaja [base] (registro en
    /// su marco local).
    /// </summary>
    public void PutCarried(long @base, object key, float[] record, bool shadow, double born)
    {
        (InstanceLayer Far, InstanceLayer Near, Node Node) c = _carrier(@base);
        (shadow ? c.Far : c.Near).Remove(key);
        (shadow ? c.Near : c.Far).Put(key, record, DartTyped.Int64ListFromList(DartList<long>.Unmodifiable(new long[] { 0L })), born: born, tier: PatchTier.Detail);
    }

    /// <summary>Como [putMany], en la obra que viaja [base].</summary>
    public void PutManyCarried(long @base, object key, float[] records, long count, bool shadow, double born)
    {
        (InstanceLayer Far, InstanceLayer Near, Node Node) c = _carrier(@base);
        (shadow ? c.Far : c.Near).Remove(key);
        (shadow ? c.Near : c.Far).Put(key, records, new long[count], born: born, tier: PatchTier.Detail);
    }

    /// <summary>Quita las capas de una obra que viaja que ya no está.</summary>
    public void DropCarried(long @base)
    {
        (InstanceLayer Far, InstanceLayer Near, Node Node)? c = _carried.RemoveOrNull(@base);
        if (c is { } t21_ && t21_.Node.Parent is { } t20_) t20_.Remove(c.Value.Node);
    }

    public long LiveMeshes
    {
        get => Near.LiveMeshes + Far.LiveMeshes + _variants.Values.Fold(0L, (long n, (InstanceLayer Far, DartSet<object> Keys, InstanceLayer Near) l) => n + l.Near.LiveMeshes + l.Far.LiveMeshes) + _carried.Values.Fold(0L, (long n, (InstanceLayer Far, InstanceLayer Near, Node Node) c) => n + c.Near.LiveMeshes + c.Far.LiveMeshes) + FusedMeshes;
    }

    /// <summary>Mallas unidas en la escena ahora (cada una, un dibujo por pase).</summary>
    public long FusedMeshes
    {
        get => _fused.Values.Fold(0L, (long n, Fused f) => n + f.Attached.Length);
    }

    /// <summary>
    /// Encola las mallas unidas [m] de la obra [base], con el marco [frame]
    /// (local → mundo). [ready] se llama cuando ya se dibujan (el que llama
    /// saca entonces las piezas sueltas).
    /// </summary>
    public void PutFused(long @base, Matrix4 frame, PackedObra m, bool near, System.Action ready)
    {
        _incoming[@base] = new Fused(frame.Clone(), m, near, ready);
    }

    /// <summary>
    /// Sube un trozo de malla unida (lo llama la obra cada cuadro): la
    /// placa recibe de a poco y ningún cuadro paga una obra entera.
    /// </summary>
    public void PumpFused()
    {
        if (_incoming.IsEmpty)
        {
            return;
        }
        long @base = D.L(_incoming.Keys.First);
        var f = _incoming[@base];
        if (ObraLaps.Time<bool>("subir trozo: malla", () => f.BuildOne(this)))
        {
            ObraLaps.Add("#trozos", 1.0);
            return;
        }
        // Ya está lo de su distancia: entra y sale la de antes (o, si ya
        // estaba y cambió de distancia, cambia de juego).
        _incoming.Remove(@base);
        var old = _fused.Remove(@base);
        if (!D.Identical(old, f))
        {
            _dropNodes(old);
        }
        _fused[@base] = f;
        f.Attach(Root);
        if (f.PendingSwitch)
        {
            f.PendingSwitch = false;
        }
        else
        {
            f.Ready();
        }
    }

    /// <summary>Arma un nodo de malla unida (una instancia, en el marco [frame]).</summary>
    public Node _fusedNode(PackedChunk a, Matrix4 frame, bool stone, bool shadow)
    {
        var mesh = new InstancedMesh(geometry: FusedGeometryLib.FusedGeometry(a), material: Material);
        float[] r = PieceRecords.Record(frame, 0L, moss: stone ? 0.35 : 0.0);
        float[] attrs = new float[SceneryRecordsLib.RecordAttributesLength];
        for (long i = 0; i < SceneryRecordsLib.RecordAttributesLength; i++)
        {
            attrs[i] = (float)((double)r[SceneryRecordsLib.RecordAttributesOffset + i]);
        }
        // Ya hecha (sin la entrada) y del nivel único.
        attrs[0] = (float)(-100.0);
        attrs[3] = (float)(1.0);
        mesh.AddInstance(frame);
        mesh.SetInstanceAttributes(0L, attrs);
        var o22_ = new Node(name: "obra-unida");
        o22_.AddComponent(new InstancedMeshComponent(mesh));
        o22_.ShadowCastingMode = shadow ? ShadowCastingMode.On : ShadowCastingMode.Off;
        o22_.Layers = RenderLayers.Clouds;
        return o22_;
    }

    /// <summary>
    /// Cerca o lejos (§10): cambia qué mallas unidas de [base] se dibujan.
    /// Si el otro juego aún no está subido, sigue el que hay hasta tenerlo.
    /// </summary>
    public void SetFusedNear(long @base, bool near)
    {
        if (_incoming[@base] is { } t23_) t23_.Near = near;
        var f = _fused[@base];
        if ((f is null) || (f.Near == near))
        {
            return;
        }
        f.Near = near;
        if (f.Complete(near))
        {
            f.Attach(Root);
        }
        else
        {
            // Que la cola lo termine; mientras, lo de antes.
            _incoming[@base] ??= D.Also(f, o24_ => { o24_.PendingSwitch = true; });
        }
    }

    public void DropFused(long @base)
    {
        _incoming.Remove(@base);
        _dropNodes(_fused.Remove(@base));
    }

    public void _dropNodes(Fused f)
    {
        if (f is null)
        {
            return;
        }
        foreach (var n in f.Attached)
        {
            Root.Remove(n);
        }
        f.Attached = new DartList<Node>();
    }

    public IEnumerable<long> FusedBases
    {
        get => _fused.Keys;
    }

    public static async Task _loadGhost()
    {
        if (_gGood is not null)
        {
            return;
        }
        async Task<global::Worldloom.Motor.Material> tinted(Vector4 c)
        {
            try
            {
                var m = await MaterialRegistryLib.LoadFmatMaterial("assets/materials/ghost.fmat");
                m.Parameters.SetVec4("tint", c);
                return m;
            }
            catch (System.Exception _)
            {
                return null;
            }
        }
        _gGood = await tinted(_good.BaseColorFactor);
        _gBad = await tinted(_bad.BaseColorFactor);
        _gGoodBox = await tinted(_goodBox.BaseColorFactor);
        _gBadBox = await tinted(_badBox.BaseColorFactor);
        _gWeak = await tinted(_weak.BaseColorFactor);
        _gWeakBox = await tinted(_weakBox.BaseColorFactor);
    }

    /// <summary>
    /// Muestra el fantasma de [type] con la matriz [m] (null: lo esconde).
    /// [weak]: se puede, pero al borde del voladizo (ámbar).
    /// [mask]: lo que baja un poste.
    /// </summary>
    public void ShowGhost(string type, Matrix4 m, bool ok, bool weak = false, long mask = 0)
    {
        weak = weak && ok;
        if ((type is null) || (m is null))
        {
            if (_ghost is not null)
            {
                Root.Remove(_ghost);
            }
            if (_box is not null)
            {
                Root.Remove(_box);
            }
            _ghost = _box = null;
            _ghostType = null;
            return;
        }
        if ((_ghost is null) || (_ghostType != type) || (_ghostMask != mask) || (_ghostOk != ok) || (_ghostWeak != weak))
        {
            if (_ghost is not null)
            {
                Root.Remove(_ghost);
            }
            if (_box is not null)
            {
                Root.Remove(_box);
            }
            // Alfa pareja (el alfa del vértice es la marca de superficie).
            var geo = _ghostGeo.PutIfAbsent((mask == 0) ? type : $"{type}:{mask}", () => MeshGeometry.FromMeshData(_data(PlanMeshes.Opaque((mask == 0) ? PieceMeshes.Build(type) : WallHoleMeshes.Build(type, mask)))));
            var o25_ = new Node(name: "fantasma", mesh: new Mesh(geo, weak ? (_gWeak ?? _weak) : ok ? (_gGood ?? _good) : (_gBad ?? _bad)));
            o25_.ShadowCastingMode = ShadowCastingMode.Off;
            o25_.Layers = RenderLayers.Clouds;
            _ghost = o25_;
            // La caja de selección: asoma sobre el pasto aunque sea un suelo.
            var box = _boxGeo.PutIfAbsent(type, () =>
            {
                var def = Pieces.Of(type);
                var (lo, hi) = PieceRecords.AimBox(def);
                return MeshGeometry.FromMeshData(_data(PlanMeshes.SelectionBox(lo, hi)));
            });
            var o26_ = new Node(name: "fantasma-caja", mesh: new Mesh(box, weak ? (_gWeakBox ?? _weakBox) : ok ? (_gGoodBox ?? _goodBox) : (_gBadBox ?? _badBox)));
            o26_.ShadowCastingMode = ShadowCastingMode.Off;
            o26_.Layers = RenderLayers.Clouds;
            _box = o26_;
            var o27_ = Root;
            o27_.Add(_ghost);
            o27_.Add(_box);
            _ghostType = type;
            _ghostMask = mask;
            _ghostOk = ok;
            _ghostWeak = weak;
        }
        _ghost.LocalTransform = m;
        _box.LocalTransform = m;
    }

    public static UnlitMaterial _look(PlanLook look)
    {
        return ((UnlitMaterial)(look switch
        {
            var c28_ when c28_ == PlanLook.Scaffold => _scaffold,
            var c29_ when c29_ == PlanLook.Ghost => _planGood,
            var c30_ when c30_ == PlanLook.Bad => _bad,
            var c31_ when c31_ == PlanLook.BadBox => _badBox,
            var c32_ when c32_ == PlanLook.CopyBox => _copyBox,
            var c33_ when c33_ == PlanLook.Outline => _outline,
        }));
    }

    /// <summary>
    /// Pone (o saca, con [mesh] null) la malla unida [key], ya en el mundo:
    /// un andamio, lo variable del fantasma de un plano, cajas de choque o
    /// la caja de Ctrl + C.
    /// </summary>
    public void SetPlanMesh(object key, MeshArraysOfMeshArrays mesh, PlanLook look = null)
    {
        look ??= PlanLook.Scaffold;
        var old = _plans.Remove(key);
        if (old is not null)
        {
            Root.Remove(old);
        }
        if ((mesh is null) || mesh.IsEmpty)
        {
            return;
        }
        var geo = MeshGeometry.FromMeshData(_data(PlanMeshes.Opaque(mesh)));
        var n = new Node(name: "plano", mesh: new Mesh(geo, _look(look)));
        n.ShadowCastingMode = ShadowCastingMode.Off;
        n.Layers = RenderLayers.Clouds;
        Root.Add(n);
        _plans[key] = n;
    }

    public void HidePlanBody()
    {
        if (_planBody is not null)
        {
            Root.Remove(_planBody);
        }
        _planBody = null;
    }

    /// <summary>
    /// Muestra el cuerpo [key] (armado por [build] si cambió) con la matriz
    /// [m]. La geometría queda guardada para cuando vuelva.
    /// </summary>
    public void ShowPlanBody(object key, System.Func<MeshArraysOfMeshArrays> build, Matrix4 m, bool ok)
    {
        if (!D.Eq(key, _planBodyKey))
        {
            // Los giros de un plano quedan guardados (girar no rearma).
            if ((!_planBodyGeo.ContainsKey(key)) && _planBodyGeo.Length >= 8)
            {
                _planBodyGeo.Clear();
            }
            _planBodyGeo.PutIfAbsent(key, () => MeshGeometry.FromMeshData(_data(build())));
            _planBodyKey = key;
            _planBodyOk = null;
        }
        if ((_planBody is null) || (_planBodyOk != ok))
        {
            if (_planBody is not null)
            {
                Root.Remove(_planBody);
            }
            var o34_ = new Node(name: "fantasma-plano", mesh: new Mesh(_planBodyGeo[key], ok ? _planGood : _bad));
            o34_.ShadowCastingMode = ShadowCastingMode.Off;
            o34_.Layers = RenderLayers.Clouds;
            _planBody = o34_;
            Root.Add(_planBody);
            _planBodyOk = ok;
        }
        _planBody.LocalTransform = m;
    }

    /// <summary>Las claves de andamios que se ven (para sacar los que ya no están).</summary>
    public IEnumerable<object> PlanKeys
    {
        get => _plans.Keys;
    }

    public void SetAmuletColor(Vector4 c)
    {
        _amulet.BaseColorFactor = c;
    }

    public void _buildGear()
    {
        var lit = new PhysicallyBasedMaterial();
        lit.BaseColorFactor = Vector4.Create(1.0, 1.0, 1.0, 1.0);
        lit.RoughnessFactor = 0.85;
        MeshGeometry geo(MeshArrays m)
        {
            return MeshGeometry.FromArrays(positions: m.Positions, normals: m.Normals, colors: m.Colors, indices: D.Wide(m.Indices), bounds: m.Bounds);
        }
        Node node(string name, MeshArrays m, PhysicallyBasedMaterial mat = null)
        {
            var o35_ = new Node(name: name, mesh: new Mesh(geo(m), mat ?? lit));
            o35_.Visible = false;
            o35_.Layers = RenderLayers.Clouds;
            return o35_;
        }
        Gear = new DartMap<GearSlot, Node>
        {
            { GearSlot.Saddle, node("silla", GearMeshes.Saddle()) },
            { GearSlot.Bags, node("alforjas", GearMeshes.Bags()) },
            { GearSlot.Amulet, node("amuleto", GearMeshes.Amulet(), _amulet) },
        };
        foreach (var n in Gear.Values)
        {
            Root.Add(n);
        }
    }

    public void Dispose()
    {
        Scene.Remove(Root);
    }
}

/// <summary>
/// Las mallas del equipo del ave, en el marco del lomo (x derecha, y
/// arriba, z adelante), para un ave de tamaño 1.
/// </summary>
public partial class Fused
{
    public readonly Matrix4 Frame;
    public readonly PackedObra Meshes;
    public bool Near;
    public readonly System.Action Ready;
    /// <summary>Ya en la escena con su juego armado, esperando el otro juego.</summary>
    public bool PendingSwitch = false;
    public readonly DartList<Node> _near = new DartList<Node>();
    public readonly DartList<Node> _far = new DartList<Node>();
    public DartList<Node> Attached = new DartList<Node>();

    public Fused(Matrix4 frame, PackedObra meshes, bool near, System.Action ready)
    {
        this.Frame = frame;
        this.Meshes = meshes;
        this.Near = near;
        this.Ready = ready;
    }

    public bool Complete(bool near)
    {
        return (near ? _near.Length == Meshes.Near.Length : _far.Length == Meshes.Far.Length);
    }

    /// <summary>
    /// Sube el próximo trozo del juego de su distancia; false si ya estaba
    /// completo.
    /// </summary>
    public bool BuildOne(BuildingView v)
    {
        DartList<PackedChunk> list = Near ? Meshes.Near : Meshes.Far;
        DartList<Node> built = Near ? _near : _far;
        if (built.Length >= list.Length)
        {
            return false;
        }
        var c = list[built.Length];
        built.Add(v._fusedNode(c, Frame, stone: c.Stone, shadow: Near));
        return true;
    }

    public void Attach(Node root)
    {
        foreach (var n in Attached)
        {
            root.Remove(n);
        }
        Attached = D.Build(new DartList<Node>(), l36_ =>
        {
            foreach (var n in Near ? _near : _far)
            {
                if (n is { } t37_) l36_.Add(t37_);
            }
        });
        foreach (var n in Attached)
        {
            root.Add(n);
        }
    }
}

public static partial class GearMeshes
{
    public static readonly Vector3 _leather = Vector3.Create(0.55, 0.32, 0.18);
    public static readonly Vector3 _cloth = Vector3.Create(0.78, 0.3, 0.26);
    public static readonly Vector3 _gold = Vector3.Create(0.95, 0.78, 0.35);

    public static void _box(MeshArrays m, Vector3 lo, Vector3 hi, Vector3 c)
    {
        var p = D.Build(new DartList<Vector3>(), l38_ =>
        {
            for (long i = 0; i < 8; i++)
            {
                l38_.Add(Vector3.Create(((i & 1) == 0) ? lo.X : hi.X, ((i & 2) == 0) ? lo.Y : hi.Y, ((i & 4) == 0) ? lo.Z : hi.Z));
            }
        });
        var faces = DartList<DartList<long>>.Unmodifiable(new DartList<long>[]
        {
            DartList<long>.Unmodifiable(new long[] { 0L, 4L, 6L, 2L }),
            DartList<long>.Unmodifiable(new long[] { 1L, 3L, 7L, 5L }),
            DartList<long>.Unmodifiable(new long[] { 0L, 1L, 5L, 4L }),
            DartList<long>.Unmodifiable(new long[] { 2L, 6L, 7L, 3L }),
            DartList<long>.Unmodifiable(new long[] { 0L, 2L, 3L, 1L }),
            DartList<long>.Unmodifiable(new long[] { 4L, 5L, 7L, 6L }),
        });
        foreach (var q in faces)
        {
            var o39_ = m;
            o39_.Tri(p[q[0]], p[q[1]], p[q[2]], c, c, c);
            o39_.Tri(p[q[0]], p[q[2]], p[q[3]], c, c, c);
        }
    }

    public static MeshArrays Saddle()
    {
        var m = new MeshArrays();
        _box(m, Vector3.Create(-0.12, -0.01, -0.16), Vector3.Create(0.12, 0.03, 0.16), _cloth);
        _box(m, Vector3.Create(-0.09, 0.03, -0.13), Vector3.Create(0.09, 0.06, 0.1), _leather);
        _box(m, Vector3.Create(-0.07, 0.06, -0.13), Vector3.Create(0.07, 0.1, -0.09), _leather);
        _box(m, Vector3.Create(-0.03, 0.06, 0.06), Vector3.Create(0.03, 0.11, 0.1), _gold);
        return m;
    }

    public static MeshArrays Bags()
    {
        var m = new MeshArrays();
        foreach (double s in DartList<double>.Of(new double[] { -1.0, 1.0 }))
        {
            double x0 = s * 0.13;
            double x1 = s * 0.21;
            _box(m, Vector3.Create((x0 < x1) ? x0 : x1, -0.16, -0.12), Vector3.Create((x0 < x1) ? x1 : x0, -0.01, 0.0), _leather);
            _box(m, Vector3.Create(((x0 < x1) ? x0 : x1) - 0.005, -0.04, -0.125), Vector3.Create(((x0 < x1) ? x1 : x0) + 0.005, -0.01, 0.005), _leather * 0.8);
        }
        _box(m, Vector3.Create(-0.21, -0.012, -0.08), Vector3.Create(0.21, 0.0, -0.04), _leather * 0.7);
        return m;
    }

    public static MeshArrays Amulet()
    {
        var m = new MeshArrays();
        _box(m, Vector3.Create(-0.004, -0.06, -0.004), Vector3.Create(0.004, 0.0, 0.004), _leather * 0.6);
        _box(m, Vector3.Create(-0.025, -0.1, -0.012), Vector3.Create(0.025, -0.055, 0.012), Vector3.Create(1.0, 1.0, 1.0));
        return m;
    }
}
