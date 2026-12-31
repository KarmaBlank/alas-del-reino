// Traducido de features/digging/data/dig_meshes.dart.
#nullable disable
namespace Worldloom.Features.Digging.Data;


/// <summary>Mallas del picado (`picar.md` §6), como arreglos (sin motor).</summary>
public static partial class DigMeshes
{

    /// <summary>
    /// Pico de piedra en la mano: el mango a lo largo de −Y (como las
    /// herramientas de `ResourceMeshes`) y la cabeza cruzada en ±X, con una
    /// punta a cada lado. Mide lo mismo que el hacha.
    /// </summary>
    /// <param name="id">De qué pico: la cabeza va del color de su metal (`picar.md` §6).</param>
    public static MeshArrays Pick(string id = null)
    {
        var m = new MeshArrays();
        var wood = Vector3.Create(0.45, 0.3, 0.17);
        var woodDark = Vector3.Create(0.3, 0.2, 0.11);
        var metal = global::Worldloom.Features.Stations.Domain.ToolTiers.MetalOf(id);
        var stone = metal?.Face ?? Vector3.Create(0.52, 0.52, 0.5);
        var stoneDark = metal?.Dark ?? Vector3.Create(0.36, 0.36, 0.35);
        _box(m, Vector3.Create(-0.004, -0.08, -0.004), Vector3.Create(0.004, 0.01, 0.004), wood, woodDark);
        // Cabeza: un bloque al medio y dos puntas que se afinan.
        _box(m, Vector3.Create(-0.012, -0.09, -0.006), Vector3.Create(0.012, -0.076, 0.006), stone, stoneDark);
        foreach (double s in DartList<double>.Of(new double[] { -1.0, 1.0 }))
        {
            var root = Vector3.Create(0.012 * s, -0.083, 0.0);
            var tip = Vector3.Create(0.042 * s, -0.09, 0.0);
            var a = root + Vector3.Create(0.0, 0.007, 0.006);
            var b = root + Vector3.Create(0.0, 0.007, -0.006);
            var c = root + Vector3.Create(0.0, -0.007, -0.006);
            var d = root + Vector3.Create(0.0, -0.007, 0.006);
            DartList<(Vector3, Vector3)> faces = (s > 0L) ? DartList<(Vector3, Vector3)>.Of(new (Vector3, Vector3)[] { (a, b), (b, c), (c, d), (d, a) }) : DartList<(Vector3, Vector3)>.Of(new (Vector3, Vector3)[] { (b, a), (c, b), (d, c), (a, d) });
            foreach (var it1_ in faces)
            {
                var p = it1_.Item1;
                var q = it1_.Item2;
                m.Tri(p, q, tip, stone, stone, stoneDark);
            }
        }
        return m;
    }

    /// <summary>
    /// Esfera blanca de radio 1, facetada (el fantasma de sumar,
    /// `picar.md` §1): un octaedro partido dos veces.
    /// </summary>
    public static MeshArrays Sphere()
    {
        var m = new MeshArrays();
        var white = Vector3.All(1.0);
        void tri(Vector3 a, Vector3 b, Vector3 c, long depth)
        {
            if (depth == 0)
            {
                m.Tri(a, b, c, white, white, white);
                return;
            }
            var ab = (a + b);
            ab.Normalize();
            var bc = (b + c);
            bc.Normalize();
            var ca = (c + a);
            ca.Normalize();
            tri(a, ab, ca, depth - 1);
            tri(ab, b, bc, depth - 1);
            tri(ca, bc, c, depth - 1);
            tri(ab, bc, ca, depth - 1);
        }
        var px = Vector3.Create(1.0, 0.0, 0.0);
        var nx = Vector3.Create(-1.0, 0.0, 0.0);
        var py = Vector3.Create(0.0, 1.0, 0.0);
        var ny = Vector3.Create(0.0, -1.0, 0.0);
        var pz = Vector3.Create(0.0, 0.0, 1.0);
        var nz = Vector3.Create(0.0, 0.0, -1.0);
        foreach (var it2_ in DartList<(Vector3, Vector3, Vector3)>.Of(new (Vector3, Vector3, Vector3)[]
        {
            (px, py, pz),
            (py, nx, pz),
            (nx, ny, pz),
            (ny, px, pz),
            (py, px, nz),
            (nx, py, nz),
            (ny, nx, nz),
            (px, ny, nz),
        }))
        {
            var a = it2_.Item1;
            var b = it2_.Item2;
            var c = it2_.Item3;
            tri(a, b, c, 2L);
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
        // arriba
        quad(p(0L, 0L, 0L), p(1L, 0L, 0L), p(1L, 0L, 1L), p(0L, 0L, 1L), d);
        // abajo
        quad(p(0L, 0L, 1L), p(1L, 0L, 1L), p(1L, 1L, 1L), p(0L, 1L, 1L), c * 0.9);
        // +z
        quad(p(0L, 0L, 0L), p(0L, 1L, 0L), p(1L, 1L, 0L), p(1L, 0L, 0L), c * 0.9);
        // −z
        quad(p(1L, 0L, 0L), p(1L, 1L, 0L), p(1L, 1L, 1L), p(1L, 0L, 1L), c * 0.85);
        // +x
        quad(p(0L, 0L, 0L), p(0L, 0L, 1L), p(0L, 1L, 1L), p(0L, 1L, 0L), c * 0.85);
        // −x
    }
}
