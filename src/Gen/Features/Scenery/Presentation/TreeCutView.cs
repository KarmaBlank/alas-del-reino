// Traducido de features/scenery/presentation/tree_cut_view.dart.
#nullable disable
namespace Worldloom.Features.Scenery.Presentation;


/// <summary>
/// Los árboles que se están talando, dibujados con **su propia malla**
/// cortada (`recursos.md` §5.11): mientras uno tiene muesca o cae, la
/// escenografía no lo dibuja ([hidden]) y aquí va una copia con el mismo
/// registro (misma especie, giro, escala, tono y vaivén), así el cambio no
/// se nota. Cada pieza es una capa con una sola instancia:
///
/// - de pie: el árbol repartido una vez ([TreeCutter.split], en un
///   isolate) en piezas quietas (madera de abajo, madera de arriba y
///   hojas) y la **franja** del corte, lo único que se rehace con cada
///   golpe (`recursos.md` §5.11.2). Hasta que llega el reparto, la
///   escenografía lo sigue dibujando;
/// - talado: el **tocón** (queda) y lo de arriba, **madera** y **hojas**,
///   que se mueven con la física del tronco ([poseTop]); las hojas se
///   achican al tocar el suelo ([shrinkLeaves]).
/// </summary>
public partial class TreeCutView
{
    public PreprocessedMaterial Material;
    public System.Func<MeshArraysOfMeshArrays, float[], Node, string, CutPiece> _pieceOf;
    public readonly Node Root = new Node(name: "tree-cuts");
    /// <summary>La malla de detalle del prototipo (null si no es árbol).</summary>
    public readonly System.Func<long, MeshArraysOfMeshArrays> _meshOf;
    /// <summary>El registro del árbol [id] si está cargado cerca.</summary>
    public readonly System.Func<long, float[]> _recordOf;
    public readonly DartMap<long, Cut> _cuts = new DartMap<long, Cut>();
    /// <summary>
    /// Árboles cuyo tronco no se pudo morder a esa altura ([TreeTrunk.bite]
    /// da null: ahí no hay tronco): se sueltan y no
    /// se vuelven a repartir con cada golpe a la misma altura.
    /// </summary>
    public readonly DartMap<long, double> _noBite = new DartMap<long, double>();
    /// <summary>Sube cuando cambia [hidden] (la escenografía vuelve a filtrar).</summary>
    public long Revision = 0;

    public TreeCutView(PreprocessedMaterial material, System.Func<long, MeshArraysOfMeshArrays> _meshOf, System.Func<long, float[]> _recordOf)
    {
        this._meshOf = _meshOf;
        this._recordOf = _recordOf;
        this.Material = material;
        _pieceOf = (MeshArraysOfMeshArrays m, float[] record, Node root, string name) => new SceneryPiece(material, m, record, root, name);
    }

    /// <summary>Con piezas de prueba (sin GPU ni material).</summary>
    public struct CtorWithPieces { }
    public TreeCutView(CtorWithPieces _, System.Func<MeshArraysOfMeshArrays, float[], Node, string, CutPiece> pieceOf, System.Func<long, MeshArraysOfMeshArrays> _meshOf, System.Func<long, float[]> _recordOf)
    {
        this._meshOf = _meshOf;
        this._recordOf = _recordOf;
        _pieceOf = pieceOf;
    }

    /// <summary>
    /// La malla de detalle del prototipo [proto] (null si no es árbol): la
    /// usan también los árboles plantados (`recursos.md` §5.16).
    /// </summary>
    public MeshArraysOfMeshArrays MeshOf(long proto)
    {
        return _meshOf(proto);
    }

    /// <summary>Los árboles que dibuja esto y no la escenografía (ya repartidos).</summary>
    public bool Hides(long id)
    {
        return (_cuts[id] is { } t1_ ? t1_.Split : default(TreeSplit)) is not null;
    }

    public bool HasTop(long id)
    {
        var c = _cuts[id];
        return (c is not null) && c.Felled && ((c.AboveWood is not null) || (c.WoodCut is not null));
    }

    public bool HasStump(long id)
    {
        var c = _cuts[id];
        return (c is not null) && c.Felled && ((c.Below is not null) || (c.StumpCut is not null));
    }

    /// <summary>
    /// Talla en el árbol [id] las mordidas [bites] (`golpes_reales.md` §2),
    /// todas las que lleva, en un tronco de [radiusWorld]. La última es la
    /// del último golpe. False si no hay copia (lejos, no cargado): entonces
    /// no se ven. El primer golpe reparte el árbol en un isolate: la grieta
    /// se ve uno o dos cuadros después.
    /// </summary>
    public bool Notch(long id, DartList<(double Depth, double Height, Vector3 Side)> bites, double radiusWorld)
    {
        if (bites.IsEmpty)
        {
            return false;
        }
        double heightWorld = (((double Depth, double Height, Vector3 Side))(object)bites.Last).Height;
        var c = _cuts[id];
        if ((c is not null) && c.Felled)
        {
            return true;
        }
        if (c is null)
        {
            double? failed = _noBite.Get(id);
            if ((failed is not null) && System.Math.Abs((failed.Value - heightWorld)) < 0.02)
            {
                return false;
            }
            float[] r = _recordOf(id);
            if (r is null)
            {
                return false;
            }
            var src = _meshOf(SceneryRecordsLib.PrototypeOf(r, 0L));
            if (src is null)
            {
                return false;
            }
            c = Cut.Of(r);
            _cuts[id] = c;
            (Matrix3 Basis, Matrix3 Linear, double Radius, MeshArraysOfMeshArrays Variant, double Y) job = (Basis: c.Basis, Linear: c.Linear, Radius: radiusWorld, Variant: src, Y: heightWorld);
            var cut = c;
            WorkerPool.Shared.Run<(Matrix3 Basis, Matrix3 Linear, double Radius, MeshArraysOfMeshArrays Variant, double Y), (Vector3 LeafCenter, double LeafRadius, MeshArraysOfMeshArrays Mesh, TreeSplit Split, TreeTrunk Trunk)>((a0) => TreeCutViewLib._splitTree(a0), job).Then(((Vector3 LeafCenter, double LeafRadius, MeshArraysOfMeshArrays Mesh, TreeSplit Split, TreeTrunk Trunk) s) =>
            {
                if ((_cuts[id] != cut) || (cut.Split is not null))
                {
                    return;
                }
                _adopt(cut, s);
                (DartList<(double Depth, double Height, Vector3 Side)> Bites, double Radius)? w = cut.Want;
                if ((w is not null) && (cut.Notches is null))
                {
                    _giveUp(id, (((double Depth, double Height, Vector3 Side))(object)w.Value.Bites.Last).Height);
                }
            });
        }
        c.Want = (Bites: bites, Radius: radiusWorld);
        if (c.Split is null)
        {
            return true;
        }
        if (_applyNotch(c))
        {
            return true;
        }
        if (c.Notches is null)
        {
            _giveUp(id, heightWorld);
        }
        return false;
    }

    /// <summary>
    /// No hay muesca posible en la copia (el fuste no se deja morder): se
    /// suelta, y el árbol vuelve a la escenografía con la cuña genérica. Si
    /// la copia quedara, seguiría tapando al de la escenografía sin muesca ni
    /// caída: al talarlo caía el tronco genérico y la copia quedaba en pie,
    /// entera y sin poder talarse (bug del dueño, 2026-12-18).
    /// </summary>
    public void _giveUp(long id, double height)
    {
        Forget(id);
        _noBite[id] = height;
    }

    /// <summary>
    /// Llega el reparto: piezas quietas una vez, la muesca pedida y la
    /// escenografía deja de dibujar el árbol.
    /// </summary>
    public void _adopt(Cut c, (Vector3 LeafCenter, double LeafRadius, MeshArraysOfMeshArrays Mesh, TreeSplit Split, TreeTrunk Trunk) s)
    {
        var o2_ = c;
        o2_.Mesh = s.Mesh;
        o2_.Split = s.Split;
        o2_.Trunk = s.Trunk;
        o2_.LeafCenter = s.LeafCenter;
        o2_.LeafRadius = s.LeafRadius;
        o2_.Below = _piece(s.Split.Below, c.Record, "tala-abajo");
        o2_.AboveWood = _piece(s.Split.AboveWood, c.Record, "tala-arriba");
        o2_.Leaves = _piece(s.Split.Leaves, c.Record, "tala-hojas");
        if (c.Want is not null)
        {
            _applyNotch(c);
        }
        Revision++;
    }

    public CutPiece _piece(MeshArraysOfMeshArrays m, float[] record, string name)
    {
        return m.Indices.IsEmpty ? (CutPiece)(null) : (CutPiece)(_pieceOf(m, record, Root, name));
    }

    public bool _applyNotch(Cut c)
    {
        (DartList<(double Depth, double Height, Vector3 Side)> Bites, double Radius) w = c.Want.Value;
        // Fuera de la franja (raro: cubre todo lo que alcanza el hacha): se
        // reparte de nuevo.
        double y0 = DartDouble.Infinity;
        double y1 = -DartDouble.Infinity;
        foreach ((double Depth, double Height, Vector3 Side) b in w.Bites)
        {
            y0 = System.Math.Min(y0, b.Height);
            y1 = System.Math.Max(y1, b.Height);
        }
        var s = c.Split;
        if ((!s.Covers(y0)) || (!s.Covers(y1)))
        {
            foreach (var p in DartList<CutPiece>.Of(new CutPiece[] { c.Below, c.AboveWood, c.Leaves }))
            {
                if (p is { } t3_) t3_.Dispose(Root);
            }
            _adopt(c, TreeCutViewLib._splitUpright(c.Mesh, System.Math.Min(y0, s.Y), System.Math.Max(y1, s.Top), w.Radius));
            return c.Band is not null;
        }
        // Solo se rehace con un golpe nuevo.
        if ((c.Band is not null) && CollectionsLib.ListEquals<(double Depth, double Height, Vector3 Side)>(c.Carved, w.Bites))
        {
            return true;
        }
        DartList<TreeNotch> notches = new DartList<TreeNotch>();
        foreach ((double Depth, double Height, Vector3 Side) b in w.Bites)
        {
            var local = Vector3.Create(b.Side.Dot(c.X), 0.0, b.Side.Dot(c.Z));
            if (local.Length2 < 1e-8)
            {
                continue;
            }
            var n = c.Trunk.Bite(b.Height, w.Radius, local.Normalized(), b.Depth);
            if (n is not null)
            {
                notches.Add(n);
            }
        }
        if (notches.IsEmpty)
        {
            return false;
        }
        var o4_ = c;
        o4_.Carved = w.Bites;
        o4_.Notches = notches;
        if (c.Band is { } t5_) t5_.Dispose(Root);
        c.Band = _piece(c.Trunk.Carve(notches), c.Record, "tala-franja");
        return true;
    }

    /// <summary>
    /// El último golpe: el árbol se parte por [cutPoint] en tocón y lo de
    /// arriba, con las mordidas [bites] (la del último golpe incluida). Sin
    /// ninguna, se le hace una honda del lado [sideWorld]. False si no hay
    /// copia. Solo se corta la franja; las piezas quietas pasan a moverse sin
    /// rehacerse.
    /// </summary>
    public bool Fell(long id, Vector3 sideWorld, Vector3 cutPoint, double radiusWorld, DartList<(double Depth, double Height, Vector3 Side)> bites = null, double stem = 0.0)
    {
        bites ??= new DartList<(double Depth, double Height, Vector3 Side)>();
        var c0 = _cuts[id];
        if ((c0 is not null) && c0.Felled)
        {
            return true;
        }
        float[] r = (c0 is { } t6_ ? t6_.Record : default(float[])) ?? _recordOf(id);
        if (r is null)
        {
            return false;
        }
        var origin = Vector3.Create((double)r[12], (double)r[13], (double)r[14]);
        var up = Vector3.Create((double)r[4], (double)r[5], (double)r[6]).Normalized();
        double height = (cutPoint - origin).Dot(up);
        DartList<(double Depth, double Height, Vector3 Side)> last = bites.IsNotEmpty ? bites : (c0 is { } t8_ && t8_.Want is { } t7_ ? t7_.Bites : default(DartList<(double Depth, double Height, Vector3 Side)>)) ?? DartList<(double Depth, double Height, Vector3 Side)>.Of(new (double Depth, double Height, Vector3 Side)[]
        {
            (Depth: 1.0, Height: height, Side: sideWorld),
        });
        if (!Notch(id, last, radiusWorld: radiusWorld))
        {
            return false;
        }
        var c = _cuts[id];
        // Talado de un golpe, antes de que llegue el reparto: se hace aquí.
        if (c.Split is null)
        {
            var src = _meshOf(SceneryRecordsLib.PrototypeOf(c.Record, 0L));
            if (src is null)
            {
                Forget(id);
                return false;
            }
            _adopt(c, TreeCutViewLib._splitUpright(TreeCutter.UprightTree(src, c.Linear, c.Basis), System.Math.Min(height, TreeCutViewLib._axeLow), System.Math.Max(height, TreeCutViewLib._axeHigh), radiusWorld));
        }
        if (c.Notches is null)
        {
            _giveUp(id, height);
            return false;
        }
        (MeshArraysOfMeshArrays Leaves, MeshArraysOfMeshArrays Stump, MeshArraysOfMeshArrays Wood) parts = c.Trunk.Fell(c.Notches, height);
        if (c.Band is { } t9_) t9_.Dispose(Root);
        c.Band = null;
        c.Felled = true;
        // El tocón y lo de arriba no se mueven con el viento (§24.1).
        c.StumpCut = _piece(parts.Stump, c.Still, "tocon");
        c.WoodCut = _piece(parts.Wood, c.Still, "copa-madera");
        foreach (var p in DartList<CutPiece>.Of(new CutPiece[] { c.Below, c.AboveWood, c.Leaves }))
        {
            if (p is { } t10_) t10_.SetValue(27L, 0.0);
        }
        // Mientras cae (más de medio segundo), otro hilo separa el tronco de
        // sus ramas; [Strip] lo pone cuando la copa toca el suelo.
        var whole = c.Mesh;
        double low = System.Math.Max(height, TreeCutViewLib._axeHigh);
        if ((whole is not null) && height + stem > low + 0.05)
        {
            c.Stem = Task.Run(() => TreeStem.Of(whole, low, height + stem, radiusWorld));
        }
        return true;
    }

    /// <summary>
    /// Inclina [angle] rad hacia [dir] el árbol en pie golpeado [id], desde
    /// su base (`recursos.md` §5.18.3; 0: derecho). Solo mueve las piezas.
    /// </summary>
    public void Lean(long id, Vector3 dir, double angle)
    {
        var c = _cuts[id];
        if ((c is null) || c.Felled || (c.Split is null))
        {
            return;
        }
        var m = c.Frame;
        if (angle != 0)
        {
            var @base = c.Frame.GetTranslation();
            var axis = c.Frame.GetColumn(1L).Xyz.Cross(dir);
            if (axis.Length2 < 1e-8)
            {
                return;
            }
            var o11_ = Matrix4.Compose(@base, Quaternion.AxisAngle(axis.Normalized(), angle), Vector3.All(1.0));
            o11_.Multiply(Matrix4.Translation(-@base));
            o11_.Multiply(c.Frame);
            m = o11_;
        }
        foreach (var p in DartList<CutPiece>.Of(new CutPiece[] { c.Band, c.Below, c.AboveWood, c.Leaves }))
        {
            if (p is { } t12_) t12_.Place(m);
        }
    }

    /// <summary>
    /// Lo de arriba del árbol [id]: la base de su corte va de donde estaba
    /// ([from], en el mundo, con su arriba [fromUp]) a [to] con el eje [axis].
    ///
    /// [fade] &lt; 1 lo achica hacia [fadeCenter] (el fundido de salida del
    /// tronco que nadie tocó, `rendimiento.md` §9.6).
    /// </summary>
    public void PoseTop(long id, Vector3 from, Vector3 fromUp, Vector3 to, Vector3 axis, double fade = 1.0, Vector3 fadeCenter = null)
    {
        var c = _cuts[id];
        if ((c is null) || (!HasTop(id)))
        {
            return;
        }
        var q = Quaternion.FromTwoVectors(fromUp.Normalized(), axis.Normalized());
        var rot = Matrix4.Compose(new Vector3(default(Vector3.CtorZero)), q, Vector3.All(1.0));
        var delta = Matrix4.Translation(to);
        delta.Multiply(rot);
        delta.Multiply(Matrix4.Translation(-from));
        if (fade < 1L && (fadeCenter is not null))
        {
            double k = System.Math.Max(fade, 0.001);
            var o13_ = Matrix4.Translation(fadeCenter);
            o13_.ScaleByDouble(k, k, k, 1.0);
            o13_.Multiply(Matrix4.Translation(-fadeCenter));
            o13_.Multiply(delta);
            delta = o13_;
        }
        c.TopPose = delta;
        _placeTop(c);
    }

    /// <summary>
    /// Lo de arriba del árbol [id] se queda en su tronco: sin hojas ni ramas
    /// (`recursos.md` §5.11.7). False si no se pudo separar.
    /// </summary>
    public bool Strip(long id)
    {
        var c = _cuts[id];
        if ((c is null) || (c.Stem is null) || (!HasTop(id)))
        {
            return false;
        }
        MeshArraysOfMeshArrays stem;
        try
        {
            stem = c.Stem.Result;
        }
        catch (System.Exception)
        {
            return false;
        }
        if (stem.Indices.Length < 30)
        {
            return false;
        }
        if (c.Leaves is { } leaves) leaves.Dispose(Root);
        if (c.AboveWood is { } wood) wood.Dispose(Root);
        c.Leaves = null;
        c.AboveWood = _piece(stem, c.Still, "tronco");
        c.Stem = null;
        _placeTop(c);
        return true;
    }

    /// <summary>
    /// Achica las hojas de lo de arriba a [k] (1 enteras, 0 nada) hacia el
    /// centro de la copa; en 0 se quitan.
    /// </summary>
    public void ShrinkLeaves(long id, double k)
    {
        var c = _cuts[id];
        var leaves = (c is { } t14_ ? t14_.Leaves : default(CutPiece));
        if ((c is null) || (leaves is null))
        {
            return;
        }
        if (k <= 0.001)
        {
            leaves.Dispose(Root);
            c.Leaves = null;
            return;
        }
        c.LeafScale = k;
        _placeTop(c);
    }

    /// <summary>
    /// Dónde está ahora la copa de lo de arriba del árbol [id] (centro en
    /// el mundo y radio), o null si ya no tiene hojas.
    /// </summary>
    public (Vector3 Center, double Radius)? Crown(long id)
    {
        var c = _cuts[id];
        if ((c is null) || (c.Leaves is null))
        {
            return null;
        }
        var pose = (c.TopPose ?? Matrix4.Identity()).Multiplied(c.Frame);
        return (Center: pose.Transformed3(c.LeafCenter), Radius: c.LeafRadius);
    }

    /// <summary>Hacia dónde mira la última mordida del árbol [id] (en el mundo), o null.</summary>
    public Vector3 NotchSide(long id)
    {
        var c = _cuts[id];
        var n = (c is { } t16_ && t16_.Notches is { } t15_ ? ((TreeNotch)(object)t15_.Last) : default(TreeNotch));
        if ((c is null) || (n is null))
        {
            return null;
        }
        var o17_ = ((c.X * n.Side.X) + (c.Z * n.Side.Z));
        o17_.Normalize();
        return o17_;
    }

    /// <summary>Quita lo de arriba (se partió en troncos o se fue lejos).</summary>
    public void DropTop(long id)
    {
        var c = _cuts[id];
        if (c is null)
        {
            return;
        }
        foreach (var p in DartList<CutPiece>.Of(new CutPiece[] { c.AboveWood, c.WoodCut, c.Leaves }))
        {
            if (p is { } t18_) t18_.Dispose(Root);
        }
        c.AboveWood = null;
        c.WoodCut = null;
        c.Leaves = null;
        if ((c.Below is null) && (c.StumpCut is null))
        {
            Forget(id);
        }
    }

    /// <summary>Quita el tocón (se rompió, rebrotó o se fue lejos).</summary>
    public void DropStump(long id)
    {
        var c = _cuts[id];
        if (c is null)
        {
            return;
        }
        if (c.Below is { } t19_) t19_.Dispose(Root);
        if (c.StumpCut is { } t20_) t20_.Dispose(Root);
        c.Below = null;
        c.StumpCut = null;
        if ((c.AboveWood is null) && (c.WoodCut is null))
        {
            Forget(id);
        }
    }

    /// <summary>
    /// Deja de dibujar el árbol [id]: vuelve a la escenografía (si sigue en
    /// pie) o a lo que dibuje la fase 3.
    /// </summary>
    public void Forget(long id)
    {
        var c = _cuts.Remove(id);
        if (c is null)
        {
            return;
        }
        foreach (var p in DartList<CutPiece>.Of(new CutPiece[] { c.Band, c.Below, c.AboveWood, c.Leaves, c.StumpCut, c.WoodCut }))
        {
            if (p is { } t21_) t21_.Dispose(Root);
        }
        if (c.Split is not null)
        {
            Revision++;
        }
    }

    public IEnumerable<long> Ids
    {
        get => _cuts.Keys;
    }

    public void _placeTop(Cut c)
    {
        var pose = c.TopPose ?? Matrix4.Identity();
        var at = pose.Multiplied(c.Frame);
        if (c.AboveWood is { } t22_) t22_.Place(at);
        if (c.WoodCut is { } t23_) t23_.Place(at);
        var leaves = c.Leaves;
        if (leaves is not null)
        {
            var lc = c.LeafCenter;
            double k = c.LeafScale;
            var shrink = Matrix4.Translation(lc);
            shrink.ScaleByDouble(k, k, k, 1.0);
            shrink.TranslateByVector3(-lc);
            leaves.Place(D.Also(at, o24_ => { o24_.Multiply(shrink); }));
        }
    }
}

/// <summary>Un árbol cortado: su registro, su marco derecho y sus piezas.</summary>
public partial class Cut
{
    public readonly float[] Record;
    public readonly float[] Still;
    public readonly Matrix4 Frame;
    public readonly Vector3 X;
    public readonly Vector3 Z;
    public readonly Matrix3 Linear;
    public readonly Matrix3 Basis;
    /// <summary>Llegan del isolate.</summary>
    public MeshArraysOfMeshArrays Mesh;
    public TreeSplit Split;
    public TreeTrunk Trunk;
    /// <summary>Lo último pedido (se aplica al llegar el reparto).</summary>
    public (DartList<(double Depth, double Height, Vector3 Side)> Bites, double Radius)? Want;
    /// <summary>Las mordidas talladas en [band].</summary>
    public DartList<(double Depth, double Height, Vector3 Side)> Carved;
    public DartList<TreeNotch> Notches;
    public bool Felled = false;
    /// <summary>
    /// De pie: [band] (la franja con las grietas) y las piezas quietas; talado:
    /// tocón = [below] + [stumpCut], arriba = [aboveWood] + [woodCut] y
    /// [leaves].
    /// </summary>
    public CutPiece Band;
    /// <summary>
    /// De pie: [band] (la franja con las grietas) y las piezas quietas; talado:
    /// tocón = [below] + [stumpCut], arriba = [aboveWood] + [woodCut] y
    /// [leaves].
    /// </summary>
    public CutPiece Below;
    /// <summary>
    /// De pie: [band] (la franja con las grietas) y las piezas quietas; talado:
    /// tocón = [below] + [stumpCut], arriba = [aboveWood] + [woodCut] y
    /// [leaves].
    /// </summary>
    public CutPiece AboveWood;
    /// <summary>
    /// De pie: [band] (la franja con las grietas) y las piezas quietas; talado:
    /// tocón = [below] + [stumpCut], arriba = [aboveWood] + [woodCut] y
    /// [leaves].
    /// </summary>
    public CutPiece Leaves;
    /// <summary>
    /// De pie: [band] (la franja con las grietas) y las piezas quietas; talado:
    /// tocón = [below] + [stumpCut], arriba = [aboveWood] + [woodCut] y
    /// [leaves].
    /// </summary>
    public CutPiece StumpCut;
    /// <summary>
    /// De pie: [band] (la franja con las grietas) y las piezas quietas; talado:
    /// tocón = [below] + [stumpCut], arriba = [aboveWood] + [woodCut] y
    /// [leaves].
    /// </summary>
    public CutPiece WoodCut;
    /// <summary>El tronco sin ramas ni hojas, que otro hilo arma mientras cae.</summary>
    public Task<MeshArraysOfMeshArrays> Stem;
    public Vector3 LeafCenter = new Vector3(default(Vector3.CtorZero));
    public double LeafRadius = 0.0;
    public double LeafScale = 1.0;
    public Matrix4 TopPose;

    public struct CtorPrivate { }
    public Cut(CtorPrivate _, float[] record, float[] still, Matrix4 frame, Vector3 x, Vector3 z, Matrix3 linear, Matrix3 basis)
    {
        this.Record = record;
        this.Still = still;
        this.Frame = frame;
        this.X = x;
        this.Z = z;
        this.Linear = linear;
        this.Basis = basis;
    }

    public static Cut Of(float[] source)
    {
        var m = Matrix4.FromList(D.Wide(source.Sublist(0L, 16L)));
        var origin = m.GetTranslation();
        var lin = m.GetRotation();
        var up = lin.GetColumn(1L).Normalized();
        var x = lin.GetColumn(0L);
        var o25_ = (x - (up * x.Dot(up)));
        o25_.Normalize();
        x = o25_;
        var z = x.Cross(up);
        z.Normalize();
        var basis = Matrix3.Columns(x, up, z);
        var frame = Matrix4.Identity();
        frame.SetRotation(basis);
        frame.SetTranslation(origin);
        // El registro con la matriz del marco (la malla ya trae la escala) y
        // el prototipo 0 de su capa; nace "desde siempre" (sin fundido).
        float[] record = DartTyped.Float32ListFromList(source.Sublist(0L, SceneryRecordsLib.RecordStride));
        for (long i = 0; i < 16; i++)
        {
            record[i] = (float)((double)frame.Storage[i]);
        }
        record[28] = (float)(0.0);
        float[] still = DartTyped.Float32ListFromList(record);
        // Sin vaivén (w del musgo/viento, `scenery.fmat`).
        still[27] = (float)(0.0);
        return new Cut(default(Cut.CtorPrivate), record, still, frame, x, z, lin, basis);
    }
}
public static partial class TreeCutViewLib
{
    /// <summary>
    /// Entre qué alturas (u sobre el pie) corta el hacha (`ChopTuning.cutMin` y
    /// `cutMax`): la franja las cubre todas de una vez, para que abrir otra
    /// grieta no reparta el árbol de nuevo.
    /// </summary>
    public const double _axeLow = 0.05;
    /// <summary>
    /// Entre qué alturas (u sobre el pie) corta el hacha (`ChopTuning.cutMin` y
    /// `cutMax`): la franja las cubre todas de una vez, para que abrir otra
    /// grieta no reparta el árbol de nuevo.
    /// </summary>
    public const double _axeHigh = 0.5;

    public static (Vector3 LeafCenter, double LeafRadius, MeshArraysOfMeshArrays Mesh, TreeSplit Split, TreeTrunk Trunk) _splitTree((Matrix3 Basis, Matrix3 Linear, double Radius, MeshArraysOfMeshArrays Variant, double Y) job)
    {
        return TreeCutViewLib._splitUpright(TreeCutter.UprightTree(job.Variant, job.Linear, job.Basis), System.Math.Min(job.Y, TreeCutViewLib._axeLow), System.Math.Max(job.Y, TreeCutViewLib._axeHigh), job.Radius);
    }

    public static (Vector3 LeafCenter, double LeafRadius, MeshArraysOfMeshArrays Mesh, TreeSplit Split, TreeTrunk Trunk) _splitUpright(MeshArraysOfMeshArrays mesh, double y, double top, double radius)
    {
        var split = TreeCutter.Split(mesh, y, radius, top: top);
        var l = split.Leaves;
        var center = new Vector3(default(Vector3.CtorZero));
        for (long i = 0; i < l.VertexCount; i++)
        {
            center.Add(l.Position(i));
        }
        if (l.VertexCount > 0)
        {
            center.Scale((double)1 / l.VertexCount);
        }
        double s = 0.0;
        for (long i = 0; i < l.VertexCount; i++)
        {
            s += l.Position(i).DistanceTo(center);
        }
        return (LeafCenter: center, LeafRadius: (l.VertexCount == 0) ? 0.0 : s / l.VertexCount, Mesh: mesh, Split: split, Trunk: new TreeTrunk(split.Band));
    }
}
