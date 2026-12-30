// Traducido de features/vegetation/data/lily_pad_mesh.dart.
#nullable disable
namespace Worldloom.Features.Vegetation.Data;


/// <summary>
/// Mallas de los nenúfares (`water.md` §13.3), facetadas, de radio 1 en
/// el plano XZ (se escalan por hoja), +Y hacia arriba.
/// </summary>
public static partial class LilyPadMesh
{

    /// <summary>
    /// La hoja: disco de 12 caras con su muesca, apenas abombado (el centro
    /// 6 % más alto) y el borde algo más oscuro. Por las dos caras (se ve
    /// desde abajo al bucear).
    /// </summary>
    public static MeshArrays Pad()
    {
        var m = new MeshArrays();
        const long segs = 12;
        const double notch = 0.55;
        // ancho de la muesca (rad)
        var center = Vector3.Create(0.0, 0.06, 0.0);
        var mid = Vector3.Create(0.24, 0.5, 0.17);
        var rim = Vector3.Create(0.17, 0.38, 0.13);
        var heart = Vector3.Create(0.3, 0.56, 0.2);
        double a0 = notch / 2L;
        double span = 2L * System.Math.PI - notch;
        Vector3 at(long k, double r)
        {
            double a = a0 + ((span * k) / segs);
            return Vector3.Create(System.Math.Cos(a) * r, 0.03 * (1L - r), System.Math.Sin(a) * r);
        }
        for (long k = 0; k < segs; k++)
        {
            var i0 = at(k, 0.55);
            var i1 = at(k + 1, 0.55);
            var o0 = at(k, 1.0);
            var o1 = at(k + 1, 1.0);
            Vector3 shade = D.IsEven(k) ? mid : mid * 0.92;
            m.Tri2(center, i1, i0, heart, shade, shade);
            m.Tri2(i0, i1, o1, shade, shade, rim);
            m.Tri2(i0, o1, o0, shade, rim, rim);
        }
        return m;
    }

    /// <summary>
    /// La flor: 6 pétalos blancos con punta rosa alrededor de un centro
    /// amarillo; se apoya en el centro de la hoja.
    /// </summary>
    public static MeshArrays Flower()
    {
        var m = new MeshArrays();
        var @base = Vector3.Create(0.0, 0.05, 0.0);
        var white = Vector3.Create(0.95, 0.92, 0.94);
        var pink = Vector3.Create(0.95, 0.62, 0.78);
        var yellow = Vector3.Create(0.98, 0.84, 0.3);
        for (long ring = 0; ring < 2; ring++)
        {
            double lean = (ring == 0) ? 0.55 : 0.32;
            double len = (ring == 0) ? 0.5 : 0.38;
            for (long k = 0; k < 6; k++)
            {
                double a = ((k + 0.5 * ring) * System.Math.PI) / 3L;
                var d = Vector3.Create(System.Math.Cos(a), 0.0, System.Math.Sin(a));
                var side = Vector3.Create(-d.Z, 0.0, d.X);
                var tip = @base + (d * (len * lean)) + Vector3.Create(0.0, len * (1L - lean * 0.6), 0.0);
                var w = @base + (d * (len * 0.25)) + Vector3.Create(0.0, len * 0.3, 0.0);
                m.Tri2(@base, w + (side * 0.1), tip, white, white, pink);
                m.Tri2(@base, tip, w - (side * 0.1), white, pink, white);
            }
        }
        // El centro.
        for (long k = 0; k < 5; k++)
        {
            double a0 = (k * 2 * System.Math.PI) / 5L;
            double a1 = ((k + 1) * 2 * System.Math.PI) / 5L;
            m.Tri(@base + Vector3.Create(0.0, 0.16, 0.0), @base + Vector3.Create(System.Math.Cos(a1) * 0.08, 0.08, System.Math.Sin(a1) * 0.08), @base + Vector3.Create(System.Math.Cos(a0) * 0.08, 0.08, System.Math.Sin(a0) * 0.08), yellow, yellow, yellow);
        }
        return m;
    }
}
