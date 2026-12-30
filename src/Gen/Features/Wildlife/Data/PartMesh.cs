// Traducido de features/wildlife/data/part_mesh.dart.
#nullable disable
namespace Worldloom.Features.Wildlife.Data;


/// <summary>
/// La única malla de la fauna y los peces (`pesca_y_cocina.md` §2.1): un
/// elipsoide facetado de radio 1, blanco (el color va por instancia).
/// Cada pieza de cada animal es una instancia escalada de esta malla.
/// </summary>
public static partial class PartMesh
{

    /// <summary>
    /// Un tubo abierto de radio 1 entre y = −1 y 1, sin luz propia: los
    /// hilos (`santuarios_y_mazmorras.md` §3) se unen sin puntas.
    /// </summary>
    public static MeshArrays Tube(long sides = 6)
    {
        var m = new MeshArrays();
        var white = Vector3.All(1.0);
        Vector3 at(long i, double y)
        {
            double a = (2L * System.Math.PI * i) / sides;
            return Vector3.Create(System.Math.Cos(a), y, System.Math.Sin(a));
        }
        for (long i = 0; i < sides; i++)
        {
            m.Tri(at(i, -1.0), at(i, 1.0), at(i + 1, 1.0), white, white, white);
            m.Tri(at(i, -1.0), at(i + 1, 1.0), at(i + 1, -1.0), white, white, white);
        }
        return m;
    }

    /// <summary>8 lados × 5 anillos: ~64 triángulos, caras planas (facetado).</summary>
    public static MeshArrays Ellipsoid(long sides = 8, long rings = 5)
    {
        var m = new MeshArrays();
        var white = Vector3.Create(1.0, 1.0, 1.0);
        // Un poco más oscuro abajo: sombra pintada en el vientre.
        var under = Vector3.Create(0.82, 0.82, 0.85);
        Vector3 at(long ring, long side)
        {
            double phi = (System.Math.PI * ring) / rings;
            double th = (2L * System.Math.PI * side) / sides;
            return Vector3.Create(System.Math.Sin(phi) * System.Math.Cos(th), System.Math.Cos(phi), System.Math.Sin(phi) * System.Math.Sin(th));
        }
        for (long r = 0; r < rings; r++)
        {
            Vector3 col = (r >= rings - 2) ? under : white;
            for (long s = 0; s < sides; s++)
            {
                var a = at(r, s);
                var b = at(r, s + 1);
                var c = at(r + 1, s);
                var d = at(r + 1, s + 1);
                if (r != 0)
                {
                    m.Tri(a, b, c, col, col, col);
                }
                if (r != (rings - 1))
                {
                    m.Tri(b, d, c, col, col, col);
                }
            }
        }
        return m;
    }
}
