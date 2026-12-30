// Traducido de features/liquid/presentation/wet_patches.dart.
#nullable disable
namespace Worldloom.Features.Liquid.Presentation;


public partial class Patch
{
    public readonly WetPatch Rule;
    public readonly Vector3 At;
    public readonly global::Worldloom.Motor.Node Node;
    public double BuiltRadius = -1.0;

    public Patch(WetPatch rule, Vector3 at, global::Worldloom.Motor.Node node)
    {
        this.Rule = rule;
        this.At = at;
        this.Node = node;
    }
}

/// <summary>
/// Las manchas de tierra mojada donde cayó el agua del balde
/// (`water.md` §12.12): una mancha oscura pegada al suelo que crece
/// mientras el charco se abre y se aclara de a poco cuando el agua ya se
/// fue. Pocas (≤ [WetPatch.maxPatches]), sin sombras, una llamada cada
/// una.
/// </summary>
public partial class WetPatches
{
    public static readonly Vector3 _tint = Vector3.Create(0.1, 0.12, 0.13);
    public readonly Node Root;
    public readonly DartList<Patch> _live = new DartList<Patch>();

    public WetPatches(Node root)
    {
        this.Root = root;
    }

    /// <summary>Cuántas se ven (pruebas y fotos).</summary>
    public long Count
    {
        get => _live.Length;
    }

    /// <summary>Moja el suelo en [at] (sobre el suelo) a [now] s.</summary>
    public void Add(Vector3 at, double now)
    {
        if (_live.Length >= WetPatch.MaxPatches)
        {
            Root.Remove(_live.RemoveAt(0L).Node);
        }
        var node = new Node(name: "tierra-mojada");
        node.Layers = RenderLayers.Clouds;
        node.ShadowCastingMode = ShadowCastingMode.Off;
        Root.Add(node);
        _live.Add(new Patch(new WetPatch(now), at.Clone(), node));
    }

    /// <summary>
    /// Avanza a [now]: [wet] dice si todavía hay agua encima de un punto;
    /// [surface] da el radio del suelo en una dirección unitaria.
    /// </summary>
    public void Step(double now, System.Func<Vector3, bool> wet, System.Func<Vector3, double> surface)
    {
        foreach (var p in _live.ToList())
        {
            var r = p.Rule;
            if (wet(p.At))
            {
                r.WetAt = now;
            }
            if (r.Done(now))
            {
                Root.Remove(p.Node);
                _live.Remove(p);
                continue;
            }
            double rad = r.Radius(now);
            if (System.Math.Abs((rad - p.BuiltRadius)) > 0.04)
            {
                p.BuiltRadius = rad;
                _build(p, rad, surface);
            }
            var m = (p.Node.Mesh is { } t1_ ? ((MeshPrimitive)(object)t1_.Primitives.First).Material : default(Material));
            if (m is UnlitMaterial)
            {
                ((UnlitMaterial)m).BaseColorFactor = Vector4.Create(_tint.X, _tint.Y, _tint.Z, r.Alpha(now));
            }
        }
    }

    public void _build(Patch p, double rad, System.Func<Vector3, double> surface)
    {
        var up = p.At.Normalized();
        (DartList<double> Col, DartList<long> Idx, DartList<double> Pos) d = GroundDecalMesh.Build(center: p.At, up: up, major: new Vector3(default(Vector3.CtorZero)), rMajor: rad, rMinor: rad * 0.85, surface: surface, rings: 4L, segments: 14L, lift: 0.015);
        long n = D.DivInt(d.Pos.Length, 3);
        var old = (p.Node.Mesh is { } t2_ ? ((MeshPrimitive)(object)t2_.Primitives.First).Material : default(Material));
        UnlitMaterial mat = (old is UnlitMaterial) ? ((UnlitMaterial)old) : (D.Also(new UnlitMaterial(), o3_ =>
        {
            o3_.AlphaMode = AlphaMode.Blend;
            o3_.BaseColorFactor = Vector4.Create(_tint.X, _tint.Y, _tint.Z, 0.0);
        }));
        var o4_ = p.Node;
        o4_.Mesh = new Mesh(MeshGeometry.FromArrays(positions: DartTyped.Float32ListFromList(d.Pos), normals: DartTyped.Float32ListFromList(D.Build(new DartList<double>(), l5_ =>
        {
            for (long i = 0; i < n; i++)
            {
                l5_.AddAll(DartList<double>.Of(new double[] { up.X, up.Y, up.Z }));
            }
        })), colors: DartTyped.Float32ListFromList(d.Col), indices: d.Idx, bounds: new Aabb3(default(Aabb3.CtorMinMax), Vector3.All((-rad) - 0.5), Vector3.All(rad + 0.5)), retainCpuData: false), mat);
        o4_.Position = p.At.Clone();
    }

    public void Dispose()
    {
        foreach (var p in _live)
        {
            Root.Remove(p.Node);
        }
        _live.Clear();
    }
}
