// Traducido de features/creatures/presentation/egg_nest_view.dart.
#nullable disable
namespace Worldloom.Features.Creatures.Presentation;


/// <summary>
/// Los nidos salvajes y los huevos que se incuban (`criaturas.md` §16.5):
/// dos tandas instanciadas (ramitas y huevo), 2 draws en total sin
/// importar cuántos haya. Entran y salen con fundido de escala (nada
/// aparece de golpe).
/// </summary>
public partial class EggNestView
{
    public const long MaxNests = 24;
    public const double FadeTime = 0.5;
    public static readonly Matrix4 _zero = new Matrix4(default(Matrix4.CtorZero));
    public readonly Node Root = new Node(name: "nidos-de-huevos");
    public InstancedMesh _nests;
    public InstancedMesh _eggs;
    public readonly DartList<Node> _nodes = new DartList<Node>();
    public readonly PhysicallyBasedMaterial _mat = D.Also(new PhysicallyBasedMaterial(), o1_ =>
    {
        o1_.BaseColorFactor = Vector4.Create(1.0, 1.0, 1.0, 1.0);
        o1_.VertexColorWeight = 1.0;
        o1_.RoughnessFactor = 0.9;
    });
    /// <summary>Por id: la ranura, cuánto se ve (0–1) y lo último que se pidió.</summary>
    public readonly DartMap<long, Slot> _slots = new DartMap<long, Slot>();
    // Sin basura por cuadro.
    public readonly DartSet<long> _seen = new DartSet<long>();
    public readonly DartList<long> _gone = new DartList<long>();
    public readonly Matrix4 _m = Matrix4.Identity();
    public readonly Vector4 _c = new Vector4(default(Vector4.CtorZero));
    public readonly Vector3 _p = new Vector3(default(Vector3.CtorZero));

    public EggNestView()
    {
        _nests = new InstancedMesh(geometry: _nestGeo(), material: _mat);
        _eggs = new InstancedMesh(geometry: _eggGeo(), material: _mat);
        for (long i = 0; i < MaxNests; i++)
        {
            _nests.AddInstance(_zero, color: Vector4.Create(1.0, 1.0, 1.0, 1.0));
            _eggs.AddInstance(_zero, color: Vector4.Create(1.0, 1.0, 1.0, 1.0));
        }
        foreach (var it2_ in DartList<(InstancedMesh, string)>.Of(new (InstancedMesh, string)[] { (_nests, "nidos"), (_eggs, "huevos") }))
        {
            var mesh = it2_.Item1;
            var name = it2_.Item2;
            var node = new Node(name: name);
            node.AddComponent(new InstancedMeshComponent(mesh));
            node.ShadowCastingMode = ShadowCastingMode.Off;
            node.Layers = RenderLayers.Clouds;
            node.Visible = false;
            _nodes.Add(node);
            Root.Add(node);
        }
    }

    public long DrawCost
    {
        get => _nodes.Where((Node n) => n.Visible).Length;
    }

    /// <summary>
    /// Pone los nidos de [want]; los que faltan se encogen y se van.
    /// Algo se está fundiendo (hay que seguir llamando a [update]).
    /// </summary>
    public bool Busy
    {
        get => _slots.IsNotEmpty;
    }

    public void Update(double dt, IEnumerable<(long? EggColor, double EggHeight, long Id, Vector3 Position, Vector3 Up)> want)
    {
        var seen = _seen;
        seen.Clear();
        foreach ((long? EggColor, double EggHeight, long Id, Vector3 Position, Vector3 Up) w in want)
        {
            seen.Add(w.Id);
            var s = _slots[w.Id];
            if (s is null)
            {
                long? free = _freeIndex();
                if (free is null)
                {
                    continue;
                }
                s = _slots[w.Id] = new Slot(free.Value);
            }
            if (s.Settled && (!_same(s.Draw, w)))
            {
                s.Settled = false;
            }
            s.Draw = w;
        }
        var m = _m;
        var c = _c;
        bool any = false;
        bool anyEgg = false;
        var gone = _gone;
        gone.Clear();
        foreach (var e in _slots.Entries)
        {
            var s = ((Slot)(object)e.Value);
            double target = seen.Contains(D.L(e.Key)) ? 1.0 : 0.0;
            // Quieto y entero: no se toca (lo común con nidos cerca).
            if (s.Settled && (target == 1))
            {
                any = true;
                anyEgg = anyEgg || s.Egg > 0L;
                continue;
            }
            s.Show = D.Clamp((double)(s.Show + (((target > s.Show) ? dt : -dt) / FadeTime)), 0.0, 1.0);
            double eggTarget = (target > 0L && (s.Draw.EggColor is not null)) ? 1.0 : 0.0;
            s.Egg = D.Clamp((double)(s.Egg + (((eggTarget > s.Egg) ? dt : -dt) / FadeTime)), 0.0, 1.0);
            if (s.Show <= 0L)
            {
                _nests.SetInstanceTransform(s.Index, _zero);
                _eggs.SetInstanceTransform(s.Index, _zero);
                gone.Add(D.L(e.Key));
                continue;
            }
            any = true;
            (long? EggColor, double EggHeight, long Id, Vector3 Position, Vector3 Up) d = s.Draw;
            double h = d.EggHeight;
            _frame(m, d.Position, d.Up, h * 1.5 * _ease(s.Show));
            _nests.SetInstanceTransform(s.Index, m);
            if (s.Egg > 0L)
            {
                var o3_ = _p;
                o3_.SetFrom(d.Up);
                o3_.Scale(h * 0.25);
                o3_.Add(d.Position);
                _frame(m, _p, d.Up, h * _ease(s.Egg));
                _eggs.SetInstanceTransform(s.Index, m);
                long col = d.EggColor ?? 0xffffff;
                c.SetValues(0.25 + ((0.75 * ((D.Shr(col, 16)) & 255)) / 255L), 0.25 + ((0.75 * ((D.Shr(col, 8)) & 255)) / 255L), 0.25 + ((0.75 * (col & 255)) / 255L), 1.0);
                _eggs.SetInstanceColor(s.Index, c);
            }
            else
            {
                _eggs.SetInstanceTransform(s.Index, _zero);
            }
            anyEgg = anyEgg || s.Egg > 0L;
            s.Settled = s.Show >= 1L && (s.Egg >= 1L || (s.Egg <= 0L && (eggTarget == 0)));
        }
        gone.ForEach(((a0) => _slots.Remove(a0)));
        _nodes[0].Visible = any;
        _nodes[1].Visible = anyEgg;
    }

    public static bool _same((long? EggColor, double EggHeight, long Id, Vector3 Position, Vector3 Up) a, (long? EggColor, double EggHeight, long Id, Vector3 Position, Vector3 Up) b)
    {
        return (a.EggColor == b.EggColor) && (a.EggHeight == b.EggHeight) && (a.Position.X == b.Position.X) && (a.Position.Y == b.Position.Y) && (a.Position.Z == b.Position.Z);
    }

    public long? _freeIndex()
    {
        var used = D.Build(new DartSet<long>(), l4_ =>
        {
            foreach (var s in _slots.Values)
            {
                l4_.Add(s.Index);
            }
        });
        for (long i = 0; i < MaxNests; i++)
        {
            if (!used.Contains(i))
            {
                return i;
            }
        }
        return null;
    }

    public static double _ease(double t)
    {
        return t * t * (3L - 2L * t);
    }

    /// <summary>+Y hacia [up], escala [k], en [at].</summary>
    public static void _frame(Matrix4 m, Vector3 at, Vector3 up, double k)
    {
        var q = Quaternion.FromTwoVectors(Vector3.Create(0.0, 1.0, 0.0), up);
        var o5_ = m;
        o5_.SetFromTranslationRotation(at, q);
        o5_.ScaleByDouble(k, k, k, 1.0);
    }

    /// <summary>Un cuenco de ramitas facetado de radio ~1 y alto 0,35.</summary>
    public static MeshGeometry _nestGeo()
    {
        var m = new MeshArrays();
        const long n = 10;
        var r = new DartRandom(7L);
        Vector3 twig()
        {
            double g = 0.85 + r.NextDouble() * 0.3;
            return Vector3.Create(0.48 * g, 0.36 * g, 0.22 * g);
        }
        Vector3 at(long k, double radius, double y)
        {
            double a = (k * 2 * System.Math.PI) / n;
            return Vector3.Create(System.Math.Cos(a) * radius, y, System.Math.Sin(a) * radius);
        }
        for (long k = 0; k < n; k++)
        {
            long j = k + 1;
            var o0 = at(k, 1.0, 0.05);
            var o1 = at(j, 1.0, 0.05);
            var t0 = at(k, 0.85, 0.35);
            var t1 = at(j, 0.85, 0.35);
            var i0 = at(k, 0.5, 0.12);
            var i1 = at(j, 0.5, 0.12);
            var b0 = at(k, 0.0, 0.02);
            // Afuera, borde y adentro.
            m.Tri(o0, t1, o1, twig(), twig(), twig());
            m.Tri(o0, t0, t1, twig(), twig(), twig());
            m.Tri(t0, i1, t1, twig(), twig(), twig());
            m.Tri(t0, i0, i1, twig(), twig(), twig());
            m.Tri(i0, b0, i1, twig(), twig(), twig());
        }
        return _geo(m);
    }

    /// <summary>Un huevo facetado de alto 1 (más ancho abajo), blanco con pintas.</summary>
    public static MeshGeometry _eggGeo()
    {
        var m = new MeshArrays();
        const long rings = 6;
        const long seg = 9;
        var r = new DartRandom(11L);
        Vector3 p(long i, long k)
        {
            double t = (double)i / rings;
            double y = t;
            double w = System.Math.Sin(t * System.Math.PI) * ((t < 0.5) ? 0.42 : 0.36);
            double a = (k * 2 * System.Math.PI) / seg;
            return Vector3.Create(System.Math.Cos(a) * w, y, System.Math.Sin(a) * w);
        }
        Vector3 col()
        {
            return (r.NextDouble() < 0.2) ? Vector3.Create(0.55, 0.5, 0.45) : Vector3.Create(1.0, 1.0, 1.0);
        }
        for (long i = 0; i < rings; i++)
        {
            for (long k = 0; k < seg; k++)
            {
                var a = p(i, k);
                var b = p(i, k + 1);
                var c = p(i + 1, k);
                var d = p(i + 1, k + 1);
                var x = col();
                m.Tri(a, d, b, x, x, x);
                var y = col();
                m.Tri(a, c, d, y, y, y);
            }
        }
        return _geo(m);
    }

    public static MeshGeometry _geo(MeshArrays m)
    {
        return MeshGeometry.FromArrays(positions: m.Positions, normals: m.Normals, colors: m.Colors, indices: D.Wide(m.Indices), bounds: m.Bounds, retainCpuData: false);
    }

    public void Dispose()
    {
        if (Root.Parent is { } t6_) t6_.Remove(Root);
    }
}

public partial class Slot
{
    public readonly long Index;
    public double Show = 0.0;
    public double Egg = 0.0;
    public bool Settled = false;
    public (long? EggColor, double EggHeight, long Id, Vector3 Position, Vector3 Up) Draw;

    public Slot(long index)
    {
        this.Index = index;
    }
}
