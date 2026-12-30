// Traducido de features/cooking/presentation/cooking_view.dart.
#nullable disable
namespace Worldloom.Features.Cooking.Presentation;


/// <summary>
/// La brocheta: horquillas, palo y la pieza en [Skewer.sides] gajos
/// (cada uno con su material: su color es su punto).
/// </summary>
public partial class SkewerView
{
    /// <summary>Altura del palo sobre la fogata y medio largo del palo (u).</summary>
    public const double Height = 0.07;
    /// <summary>Altura del palo sobre la fogata y medio largo del palo (u).</summary>
    public const double Span = 0.05;
    public readonly bool Fish;
    /// <summary>Color crudo de un cultivo (papa, calabaza, masa); null: carne o pez.</summary>
    public readonly long? RawColor;
    public readonly Node Root = new Node(name: "brocheta");
    public readonly Node Spit = new Node(name: "giro");
    public readonly DartList<PhysicallyBasedMaterial> _sideMats = new DartList<PhysicallyBasedMaterial>();
    private PhysicallyBasedMaterial _tailMatLate;
    private bool _tailMatLateSet;
    public PhysicallyBasedMaterial _tailMat
    {
        get
        {
            if (!_tailMatLateSet) { _tailMatLate = CookingViewLib._mat(0.6, 0.6, 0.62); _tailMatLateSet = true; }
            return _tailMatLate;
        }
        set { _tailMatLate = value; _tailMatLateSet = true; }
    }

    public SkewerView(bool fish, long? rawColor = default)
    {
        this.Fish = fish;
        this.RawColor = rawColor;
        var wood = CookingViewLib._mat(0.52, 0.36, 0.22);
        var frame = new MeshArrays();
        // Dos horquillas a los lados del fuego y el palo que cruza.
        foreach (double s in DartList<double>.Of(new double[] { -1.0, 1.0 }))
        {
            double x = s * Span;
            CookingViewLib._stick(frame, Vector3.Create(x, 0.0, 0.0), Vector3.Create(x, Height + 0.006, 0.0), 0.0028);
            CookingViewLib._stick(frame, Vector3.Create(x, Height - 0.004, 0.0), Vector3.Create(x + s * 0.004, Height + 0.012, 0.006), 0.0018);
            CookingViewLib._stick(frame, Vector3.Create(x, Height - 0.004, 0.0), Vector3.Create(x + s * 0.004, Height + 0.012, -0.006), 0.0018);
        }
        Root.Add(D.Also(new Node(name: "horquillas", mesh: new Mesh(CookingViewLib._geo(frame), wood)), o1_ => { o1_.ShadowCastingMode = ShadowCastingMode.Off; }));
        Spit.Position = Vector3.Create(0.0, Height, 0.0);
        Root.Add(Spit);
        var rod = new MeshArrays();
        CookingViewLib._stick(rod, Vector3.Create((-Span) - 0.01, 0.0, 0.0), Vector3.Create(Span + 0.012, 0.0, 0.0), 0.0016);
        // La manija para girarlo.
        CookingViewLib._stick(rod, Vector3.Create(Span + 0.012, 0.0, 0.0), Vector3.Create(Span + 0.012, -0.012, 0.0), 0.0014);
        Spit.Add(D.Also(new Node(name: "palo", mesh: new Mesh(CookingViewLib._geo(rod), wood)), o2_ => { o2_.ShadowCastingMode = ShadowCastingMode.Off; }));
        for (long i = 0; i < Skewer.Sides; i++)
        {
            var mat = CookingViewLib._mat(0.8, 0.5, 0.5, rough: 0.7);
            _sideMats.Add(mat);
            Spit.Add(D.Also(new Node(name: $"gajo{i}", mesh: new Mesh(CookingViewLib._geo(_wedge(i)), mat)), o3_ => { o3_.ShadowCastingMode = ShadowCastingMode.Off; }));
        }
        if (Fish)
        {
            // La cola del pez (toma el color de la cara de abajo).
            var tail = new MeshArrays();
            var t0 = Vector3.Create(((-Length) / 2L) - 0.001, 0.0, 0.0);
            tail.Tri2(t0, Vector3.Create(((-Length) / 2L) - 0.012, 0.008, 0.0), Vector3.Create(((-Length) / 2L) - 0.012, -0.008, 0.0), CookingViewLib._white, CookingViewLib._white, CookingViewLib._white);
            Spit.Add(D.Also(new Node(name: "cola", mesh: new Mesh(CookingViewLib._geo(tail), _tailMat)), o4_ => { o4_.ShadowCastingMode = ShadowCastingMode.Off; }));
        }
    }

    /// <summary>Largo y radio de la pieza.</summary>
    public double Length
    {
        get => Fish ? 0.05 : 0.04;
    }

    public double Radius
    {
        get => Fish ? 0.011 : 0.012;
    }

    /// <summary>El gajo [i]: su centro mira a −Y girado i·(2π/caras) en X.</summary>
    public MeshArrays _wedge(long i)
    {
        var m = new MeshArrays();
        const long slices = 6;
        const long sub = 2;
        double step = (2L * System.Math.PI) / Skewer.Sides;
        double a0 = i * step - (step / 2L);
        double r(double x)
        {
            double t = D.Clamp((double)((2L * x) / Length), -1.0, 1.0);
            double k = System.Math.Sqrt(System.Math.Max((double)0L, 1L - t * t));
            // El pez se afina hacia la cola (−X); la carne, trozos parejos.
            if (Fish)
            {
                k *= 0.75 + ((0.25 * (t + 1L)) / 2L);
            }
            return Radius * (0.25 + 0.75 * k);
        }
        Vector3 at(double x, double a)
        {
            return Vector3.Create(x, (-r(x)) * System.Math.Cos(a), (-r(x)) * System.Math.Sin(a));
        }
        for (long s = 0; s < slices; s++)
        {
            double x0 = ((-Length) / 2L) + ((Length * s) / slices);
            double x1 = ((-Length) / 2L) + ((Length * (s + 1)) / slices);
            for (long j = 0; j < sub; j++)
            {
                double b0 = a0 + ((step * j) / sub);
                double b1 = a0 + ((step * (j + 1)) / sub);
                m.Tri2(at(x0, b0), at(x1, b0), at(x1, b1), CookingViewLib._white, CookingViewLib._white, CookingViewLib._white);
                m.Tri2(at(x0, b0), at(x1, b1), at(x0, b1), CookingViewLib._white, CookingViewLib._white, CookingViewLib._white);
            }
        }
        return m;
    }

    /// <summary>Pone el giro y el color de cada gajo según [s].</summary>
    public void Update(Skewer s)
    {
        Spit.Rotation = Quaternion.AxisAngle(Vector3.Create(1.0, 0.0, 0.0), s.Angle);
        for (long i = 0; i < Skewer.Sides; i++)
        {
            var (r, g, b) = Skewer.ColorOf(s.Cook[i], fish: Fish, rawColor: RawColor);
            _sideMats[i].BaseColorFactor = Vector4.Create(r, g, b, 1.0);
        }
        if (Fish)
        {
            var (r, g, b) = Skewer.ColorOf(s.Least, fish: true);
            _tailMat.BaseColorFactor = Vector4.Create(r * 0.9, g * 0.9, b * 0.9, 1.0);
        }
    }

    /// <summary>Dónde gotea (en el marco de la fogata): bajo la pieza.</summary>
    public Vector3 DripPoint(double along)
    {
        return Vector3.Create(along * Length * 0.4, Height - Radius, 0.0);
    }
}

/// <summary>
/// La olla: trípode, olla de hierro, caldo, trozos que flotan y la
/// cuchara que da vueltas.
/// </summary>
public partial class PotView
{
    public const double PotBottom = 0.035;
    public const double PotHeight = 0.03;
    public const double PotRadius = 0.03;
    public readonly Node Root = new Node(name: "olla-fogata");
    public Node _soup;
    public readonly Node _spoon = new Node(name: "cuchara");
    public readonly DartList<Node> _bits = new DartList<Node>();
    public readonly DartList<PhysicallyBasedMaterial> _bitMats = new DartList<PhysicallyBasedMaterial>();
    public readonly PhysicallyBasedMaterial _iron = CookingViewLib._mat(0.4, 0.38, 0.36, rough: 0.9);
    public readonly PhysicallyBasedMaterial _soupMat = CookingViewLib._mat(0.5, 0.6, 0.66, rough: 0.25);
    public double _spoonShown = 0.0;

    public PotView()
    {
        var wood = CookingViewLib._mat(0.5, 0.34, 0.2);
        var tri = new MeshArrays();
        var apex = Vector3.Create(0.0, 0.13, 0.0);
        for (long k = 0; k < 3; k++)
        {
            double a = ((k * 2 * System.Math.PI) / 3L) + 0.3;
            CookingViewLib._stick(tri, Vector3.Create(System.Math.Cos(a) * 0.075, 0.0, System.Math.Sin(a) * 0.075), apex, 0.0026);
        }
        // El colgador.
        CookingViewLib._stick(tri, apex, Vector3.Create(0.0, PotBottom + PotHeight + 0.012, 0.0), 0.0012, n: 4L, color: Vector3.Create(0.25, 0.25, 0.27));
        Root.Add(D.Also(new Node(name: "tripode", mesh: new Mesh(CookingViewLib._geo(tri), wood)), o5_ => { o5_.ShadowCastingMode = ShadowCastingMode.Off; }));
        Root.Add(D.Also(new Node(name: "olla", mesh: new Mesh(CookingViewLib._geo(_pot()), _iron)), o6_ => { o6_.ShadowCastingMode = ShadowCastingMode.Off; }));
        var soup = new MeshArrays();
        const long n = 12;
        var c = Vector3.Create(0.0, 0.0, 0.0);
        for (long k = 0; k < n; k++)
        {
            double a0 = (k * 2 * System.Math.PI) / n;
            double a1 = ((k + 1) * 2 * System.Math.PI) / n;
            soup.Tri(c, Vector3.Create(System.Math.Cos(a1), 0.0, System.Math.Sin(a1)) * (PotRadius * 0.92), Vector3.Create(System.Math.Cos(a0), 0.0, System.Math.Sin(a0)) * (PotRadius * 0.92), CookingViewLib._white, CookingViewLib._white, CookingViewLib._white);
        }
        var o7_ = new Node(name: "caldo", mesh: new Mesh(CookingViewLib._geo(soup), _soupMat));
        o7_.ShadowCastingMode = ShadowCastingMode.Off;
        o7_.Visible = false;
        _soup = o7_;
        Root.Add(_soup);
        var bit = new MeshArrays();
        const double h = 0.0035;
        var corners = DartList<Vector3>.Of(new Vector3[]
        {
            Vector3.Create(h, 0.0, 0.0),
            Vector3.Create(-h, 0.0, 0.0),
            Vector3.Create(0.0, h, 0.0),
            Vector3.Create(0.0, -h, 0.0),
            Vector3.Create(0.0, 0.0, h),
            Vector3.Create(0.0, 0.0, -h),
        });
        foreach (var it8_ in DartList<(long, long, long)>.Of(new (long, long, long)[]
        {
            (0L, 2L, 4L),
            (2L, 1L, 4L),
            (1L, 3L, 4L),
            (3L, 0L, 4L),
            (2L, 0L, 5L),
            (1L, 2L, 5L),
            (3L, 1L, 5L),
            (0L, 3L, 5L),
        }))
        {
            long a = it8_.Item1;
            long b = it8_.Item2;
            long d = it8_.Item3;
            bit.Tri(corners[a], corners[b], corners[d], CookingViewLib._white, CookingViewLib._white, CookingViewLib._white);
        }
        var bitGeo = CookingViewLib._geo(bit);
        for (long i = 0; i < StewPot.MaxItems; i++)
        {
            var m = CookingViewLib._mat(1.0, 1.0, 1.0, rough: 0.6);
            _bitMats.Add(m);
            var node = new Node(name: $"trozo{i}", mesh: new Mesh(bitGeo, m));
            node.ShadowCastingMode = ShadowCastingMode.Off;
            node.Visible = false;
            _bits.Add(node);
            Root.Add(node);
        }
        var spoon = new MeshArrays();
        CookingViewLib._stick(spoon, Vector3.Create(0.0, 0.0, 0.0), Vector3.Create(0.006, 0.05, 0.0), 0.0014);
        CookingViewLib._stick(spoon, Vector3.Create(-0.003, -0.002, 0.0), Vector3.Create(0.003, 0.002, 0.0), 0.0032, n: 6L);
        _spoon.Add(D.Also(new Node(name: "cuchara-palo", mesh: new Mesh(CookingViewLib._geo(spoon), wood)), o9_ => { o9_.ShadowCastingMode = ShadowCastingMode.Off; }));
        Root.Add(_spoon);
    }

    /// <summary>La superficie del caldo (en el marco de la fogata).</summary>
    public static Vector3 Surface
    {
        get => Vector3.Create(0.0, PotBottom + PotHeight * 0.8, 0.0);
    }

    public static MeshArrays _pot()
    {
        var m = new MeshArrays();
        const long n = 12;
        for (long k = 0; k < n; k++)
        {
            double a0 = (k * 2 * System.Math.PI) / n;
            double a1 = ((k + 1) * 2 * System.Math.PI) / n;
            // Panza: más ancha al medio.
            Vector3 ring(double a, double y, double r)
            {
                return Vector3.Create(System.Math.Cos(a) * r, y, System.Math.Sin(a) * r);
            }
            const double y0 = 0.035;
            const double y1 = 0.05;
            const double y2 = 0.065;
            const double r0 = 0.0225;
            const double r1 = 0.0324;
            const double r2 = 0.03;
            m.Tri2(ring(a0, y0, r0), ring(a1, y0, r0), ring(a1, y1, r1), CookingViewLib._white, CookingViewLib._white, CookingViewLib._white);
            m.Tri2(ring(a0, y0, r0), ring(a1, y1, r1), ring(a0, y1, r1), CookingViewLib._white, CookingViewLib._white, CookingViewLib._white);
            m.Tri2(ring(a0, y1, r1), ring(a1, y1, r1), ring(a1, y2, r2), CookingViewLib._white, CookingViewLib._white, CookingViewLib._white);
            m.Tri2(ring(a0, y1, r1), ring(a1, y2, r2), ring(a0, y2, r2), CookingViewLib._white, CookingViewLib._white, CookingViewLib._white);
            // Fondo.
            m.Tri2(Vector3.Create(0.0, y0, 0.0), ring(a1, y0, r0), ring(a0, y0, r0), CookingViewLib._white, CookingViewLib._white, CookingViewLib._white);
        }
        return m;
    }

    /// <summary>Color de cada ingrediente flotando (RGB).</summary>
    public static Vector3 ColorOf(string item)
    {
        return ((Vector3)(item switch
        {
            "hoja" => Vector3.Create(0.3, 0.55, 0.2),
            "carne" => Vector3.Create(0.62, 0.28, 0.24),
            "baya" => Vector3.Create(0.45, 0.16, 0.42),
            "hueso" => Vector3.Create(0.92, 0.9, 0.82),
            "huevo" => Vector3.Create(0.96, 0.86, 0.5),
            _ => Vector3.Create(0.7, 0.72, 0.76),
        }));
    }

    public void Update(StewPot p, double time)
    {
        bool has = !p.IsEmpty;
        var o11_ = _soup;
        o11_.Visible = true;
        o11_.Position = Surface;
        var (r, g, b) = p.Color;
        _soupMat.BaseColorFactor = Vector4.Create(r, g, b, 1.0);
        // Los trozos dan vueltas con la cuchara y se mueven con el hervor.
        _spoonShown += (p.Spoon - _spoonShown) * 0.25;
        for (long i = 0; i < _bits.Length; i++)
        {
            var n = _bits[i];
            if (i >= p.Added.Length)
            {
                n.Visible = false;
                continue;
            }
            double a = _spoonShown * 0.7 + i * 2.4;
            double rr = PotRadius * (0.25 + 0.5 * (D.Mod((i * 0.37), 1L)));
            double bob = System.Math.Sin(time * 3L + i) * 0.0015 * p.Steam;
            var c = ColorOf(p.Added[i]);
            double k = 1L - 0.35 * D.Clamp((double)(p.Cook / StewPot.ReadyAt), 0.0, 1.0);
            _bitMats[i].BaseColorFactor = Vector4.Create(c.X * k, c.Y * k, c.Z * k, 1.0);
            n.Visible = true;
            n.Position = Surface + Vector3.Create(System.Math.Cos(a) * rr, bob, System.Math.Sin(a) * rr);
            n.Rotation = Quaternion.AxisAngle(Vector3.Create(0.0, 1.0, 0.0), a + i);
        }
        var o12_ = _spoon;
        o12_.Visible = has;
        o12_.Position = Surface + Vector3.Create(System.Math.Cos(_spoonShown) * PotRadius * 0.45, -0.004, System.Math.Sin(_spoonShown) * PotRadius * 0.45);
        o12_.Rotation = Quaternion.AxisAngle(Vector3.Create(0.0, 1.0, 0.0), -_spoonShown);
    }
}
public static partial class CookingViewLib
{
    public static readonly Vector3 _white = Vector3.Create(1.0, 1.0, 1.0);

    public static MeshGeometry _geo(MeshArrays m)
    {
        return MeshGeometry.FromArrays(positions: m.Positions, normals: m.Normals, colors: m.Colors, indices: D.Wide(m.Indices), bounds: m.Bounds, retainCpuData: false);
    }

    public static PhysicallyBasedMaterial _mat(double r, double g, double b, double rough = 0.85, double metal = 0.0)
    {
        var o13_ = new PhysicallyBasedMaterial();
        o13_.BaseColorFactor = Vector4.Create(r, g, b, 1.0);
        o13_.RoughnessFactor = rough;
        o13_.MetallicFactor = metal;
        return o13_;
    }

    /// <summary>Un palo de [a] a [b] de radio [r] (prisma de [n] caras).</summary>
    public static void _stick(MeshArrays m, Vector3 a, Vector3 b, double r, long n = 5, Vector3 color = null)
    {
        var c = color ?? CookingViewLib._white;
        var axis = (b - a);
        axis.Normalize();
        Vector3 @ref = (System.Math.Abs(axis.Y) < 0.9) ? Vector3.Create(0.0, 1.0, 0.0) : Vector3.Create(1.0, 0.0, 0.0);
        var u = axis.Cross(@ref);
        u.Normalize();
        var v = axis.Cross(u);
        v.Normalize();
        for (long k = 0; k < n; k++)
        {
            double a0 = (k * 2 * System.Math.PI) / n;
            double a1 = ((k + 1) * 2 * System.Math.PI) / n;
            var o0 = (u * (System.Math.Cos(a0) * r)) + (v * (System.Math.Sin(a0) * r));
            var o1 = (u * (System.Math.Cos(a1) * r)) + (v * (System.Math.Sin(a1) * r));
            m.Tri2(a + o0, b + o0, b + o1, c, c, c);
            m.Tri2(a + o0, b + o1, a + o1, c, c, c);
        }
    }
}
