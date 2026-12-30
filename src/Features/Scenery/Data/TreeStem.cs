#nullable disable
namespace Worldloom.Features.Scenery.Data;

/// <summary>
/// El tronco de un árbol sin ramas ni hojas (`recursos.md` §5.11.7): lo que
/// queda en el suelo al talarlo es la misma madera que estaba de pie.
/// </summary>
public static class TreeStem
{
    /// <summary>
    /// Centro y radio del tronco que se ve a la altura [y]: el promedio de
    /// 12 rayos del centro a la corteza (sin pasar de [nominal] × 1,3, que
    /// ya es una rama). Null si ahí no hay tronco.
    /// </summary>
    public static (Vector3 Center, double Radius)? At(TreeTrunk trunk, double y, double nominal)
    {
        var level = trunk._level(y, nominal);
        if (level is null) return null;
        var (cuts, c) = level.Value; var sum = 0.0;
        for (var i = 0; i < 12; i++)
        {
            var a = i * System.Math.PI / 6; var v = Vector3.Create(System.Math.Cos(a), 0.0, System.Math.Sin(a)); var far = 0.0;
            // Los tramos se tocan: el rayo sigue mientras uno arranque dentro del anterior.
            for (var pass = 0; pass < 3; pass++) foreach (var cut in cuts)
                if (TreeTrunk._ray(cut, c, v) is { } t && t.Item1 <= far + 0.01) far = System.Math.Max(far, t.Item2);
            sum += System.Math.Min(far, nominal * 1.3);
        }
        return (c, sum / 12);
    }

    /// <summary>
    /// La corteza de [mesh] entre [from] y [to] que pertenece al tronco, con
    /// la punta tapada en madera clara. [nominal]: el radio que dice el árbol.
    /// </summary>
    public static MeshArraysOfMeshArrays Of(MeshArraysOfMeshArrays mesh, double from, double to, double nominal)
    {
        const int levels = 12;
        var trunk = new TreeTrunk(mesh); var at = new (Vector3 Center, double Radius)[levels + 1]; var top = to;
        for (var i = 0; i <= levels; i++)
        {
            var y = from + (to - from) * System.Math.Max(0.002, i / (double)levels - 0.002);
            if (At(trunk, y, nominal) is { } l && l.Radius > nominal * 0.12) at[i] = l;
            else if (i > 0) { at[i] = at[i - 1]; if (top == to) top = System.Math.Max(from, y - (to - from) / levels); }
            else at[i] = (Vector3.Create(0.0, y, 0.0), nominal);
        }
        (Vector3, double) Near(double y)
        {
            var f = D.Clamp((y - from) / System.Math.Max(to - from, 1e-6), 0.0, 1.0) * levels; var i = System.Math.Min((int)f, levels - 1); f -= i;
            return (at[i].Center * (1 - f) + at[i + 1].Center * f, at[i].Radius * (1 - f) + at[i + 1].Radius * f);
        }
        var o = new Out();
        for (long t = 0; t < mesh.Indices.Length / 3; t++)
        {
            if (!TreeCutter._all(mesh, t, TreeCutter._isBark)) continue;
            var poly = new List<DartList<double>>(); var stem = true;
            for (long k = 0; k < 3; k++) poly.Add(TreeCutter._vertex(mesh, (long)mesh.Indices[t * 3 + k]));
            poly = Clip(Clip(poly, from, 1), top, -1);
            if (poly.Count < 3) continue;
            foreach (var v in poly)
            {
                var (c, r) = Near(v[1]); double x = v[0] - c.X, z = v[2] - c.Z;
                if (x * x + z * z > 2.6 * r * r) { stem = false; break; }
            }
            if (stem) o.Polygon(DartList<DartList<double>>.Of(poly.ToArray()));
        }
        if (trunk._level(top - 0.002, nominal) is { } end)
        {
            var (_, r) = Near(top);
            foreach (var cut in end.Item1)
            {
                var m = new Vector3(default(Vector3.CtorZero)); foreach (var p in cut) m.Add(p); m.Scale(1.0 / cut.Length);
                if (m.DistanceTo(end.Item2) < r * 1.2) o.Cap(cut, Vector3.Create(0.0, 1.0, 0.0), TreeCutter.WoodColor);
            }
        }
        return o.Build();
    }

    /// <summary>Lo de [poly] arriba (o abajo, con [side] −1) de la altura [y].</summary>
    static List<DartList<double>> Clip(List<DartList<double>> poly, double y, int side)
    {
        var r = new List<DartList<double>>();
        for (var i = 0; i < poly.Count; i++)
        {
            var a = poly[i]; var b = poly[(i + 1) % poly.Count]; double fa = (a[1] - y) * side, fb = (b[1] - y) * side;
            if (fa >= 0) r.Add(a);
            if (fa >= 0 != fb >= 0) { var k = fa / (fa - fb); var m = new DartList<double>(); for (var j = 0; j < a.Length; j++) m.Add(a[j] + (b[j] - a[j]) * k); r.Add(m); }
        }
        return r;
    }
}
