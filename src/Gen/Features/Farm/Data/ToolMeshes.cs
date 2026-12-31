// Traducido de features/farm/data/tool_meshes.dart.
#nullable disable
namespace Worldloom.Features.Farm.Data;


/// <summary>
/// Las herramientas de la granja en la mano (`granja.md` §4.1), como el
/// pico (`DigMeshes.pick`): el mango a lo largo de −Y desde el puño
/// (y = 0) y el tamaño del hacha.
/// </summary>
public static partial class FarmToolMeshes
{
    public static readonly Vector3 _wood = Vector3.Create(0.48, 0.32, 0.18);
    public static readonly Vector3 _woodDark = Vector3.Create(0.32, 0.21, 0.12);
    public static readonly Vector3 _blade = Vector3.Create(0.55, 0.55, 0.52);
    public static readonly Vector3 _bladeDark = Vector3.Create(0.38, 0.38, 0.36);
    public static readonly Vector3 _tin = Vector3.Create(0.5, 0.62, 0.66);
    public static readonly Vector3 _tinDark = Vector3.Create(0.34, 0.44, 0.48);

    /// <summary>Azada: mango largo y una hoja ancha y fina en ángulo recto hacia +Z.</summary>
    public static MeshArrays Hoe(string id = null)
    {
        var m = new MeshArrays();
        var metal = global::Worldloom.Features.Stations.Domain.ToolTiers.MetalOf(id);
        Vector3 blade = metal?.Face ?? _blade, bladeDark = metal?.Dark ?? _bladeDark;
        _box(m, Vector3.Create(-0.004, -0.1, -0.004), Vector3.Create(0.004, 0.012, 0.004), _wood, _woodDark);
        // Cuello y hoja (ancha en x, fina en y).
        _box(m, Vector3.Create(-0.005, -0.104, -0.004), Vector3.Create(0.005, -0.096, 0.012), bladeDark, bladeDark);
        _box(m, Vector3.Create(-0.02, -0.108, 0.012), Vector3.Create(0.02, -0.103, 0.04), blade, bladeDark);
        return m;
    }

    /// <summary>
    /// Regadera: un tarro (prisma de 8 caras) con el asa arriba (por donde
    /// se toma) y el pico largo hacia +Z.
    /// </summary>
    public static MeshArrays WateringCan(string id = null)
    {
        var m = new MeshArrays();
        var metal = global::Worldloom.Features.Stations.Domain.ToolTiers.MetalOf(id);
        Vector3 tin = metal?.Face ?? _tin, tinDark = metal?.Dark ?? _tinDark;
        const double r = 0.022;
        const double y0 = -0.07;
        const double y1 = -0.03;
        const long n = 8;
        for (long k = 0; k < n; k++)
        {
            double a0 = (k * 2 * System.Math.PI) / n;
            double a1 = ((k + 1) * 2 * System.Math.PI) / n;
            var p0 = Vector3.Create(System.Math.Cos(a0) * r, 0.0, System.Math.Sin(a0) * r);
            var p1 = Vector3.Create(System.Math.Cos(a1) * r, 0.0, System.Math.Sin(a1) * r);
            var b0 = p0 + Vector3.Create(0.0, y0, 0.0);
            var b1 = p1 + Vector3.Create(0.0, y0, 0.0);
            var t0 = p0 + Vector3.Create(0.0, y1, 0.0);
            var t1 = p1 + Vector3.Create(0.0, y1, 0.0);
            m.Tri2(b0, t1, b1, tin, tin, tinDark);
            m.Tri2(b0, t0, t1, tin, tin, tin);
            m.Tri2(Vector3.Create(0.0, y1, 0.0), t1, t0, tin, tin, tin);
            // tapa
            m.Tri2(Vector3.Create(0.0, y0, 0.0), b0, b1, tinDark, tinDark, tinDark);
        }
        // Asa: de la tapa al puño.
        _box(m, Vector3.Create(-0.003, y1, -0.003), Vector3.Create(0.003, 0.004, 0.003), tinDark, tinDark);
        // Pico: un listón que sale de abajo hacia adelante y arriba.
        var a = Vector3.Create(0.0, y0 + 0.01, r * 0.8);
        var b = Vector3.Create(0.0, y1 + 0.006, 0.062);
        const double w = 0.004;
        var s = Vector3.Create(w, 0.0, 0.0);
        var u = Vector3.Create(0.0, w, 0.0);
        foreach (var it1_ in DartList<(Vector3, Vector3)>.Of(new (Vector3, Vector3)[] { (s, u), (u, -s), (-s, -u), (-u, s) }))
        {
            var p = it1_.Item1;
            var q = it1_.Item2;
            m.Tri2(a + p, b + p, b + q, tin, tin, tinDark);
            m.Tri2(a + p, b + q, a + q, tin, tinDark, tinDark);
        }
        return m;
    }

    public static void _box(MeshArrays m, Vector3 lo, Vector3 hi, Vector3 c, Vector3 d)
    {
        Vector3 p(long x, long y, long z)
        {
            return Vector3.Create((x == 0) ? lo.X : hi.X, (y == 0) ? lo.Y : hi.Y, (z == 0) ? lo.Z : hi.Z);
        }
        void quad(Vector3 a, Vector3 b, Vector3 cc, Vector3 dd, Vector3 col)
        {
            m.Tri(a, b, cc, col, col, col);
            m.Tri(a, cc, dd, col, col, col);
        }
        quad(p(0L, 1L, 0L), p(0L, 1L, 1L), p(1L, 1L, 1L), p(1L, 1L, 0L), c);
        quad(p(0L, 0L, 0L), p(1L, 0L, 0L), p(1L, 0L, 1L), p(0L, 0L, 1L), d);
        quad(p(0L, 0L, 1L), p(1L, 0L, 1L), p(1L, 1L, 1L), p(0L, 1L, 1L), c * 0.9);
        quad(p(0L, 0L, 0L), p(0L, 1L, 0L), p(1L, 1L, 0L), p(1L, 0L, 0L), c * 0.9);
        quad(p(1L, 0L, 0L), p(1L, 1L, 0L), p(1L, 1L, 1L), p(1L, 0L, 1L), c * 0.85);
        quad(p(0L, 0L, 0L), p(0L, 0L, 1L), p(0L, 1L, 1L), p(0L, 1L, 0L), c * 0.85);
    }
}
