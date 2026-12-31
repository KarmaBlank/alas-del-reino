namespace Worldloom.Features.Combat.Presentation;

/// <summary>
/// El rayo entre dos puntos (`combate_v3.md` §7.4) y los materiales de luz
/// de todos los efectos de pelea.
/// </summary>
public partial class FightZoneView
{
    /// <summary>Un cuadrado; el shader lo pone de cara a la cámara.</summary>
    public static MeshGeometry SparkQuad() => MeshGeometry.FromArrays(
        positions: [-1, -1, 0, 1, -1, 0, -1, 1, 0, 1, 1, 0],
        normals: [0, 0, 1, 0, 0, 1, 0, 0, 1, 0, 0, 1],
        colors: [1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1, 1],
        indices: [0, 1, 2, 1, 3, 2],
        bounds: new Aabb3(default(Aabb3.CtorMinMax), Vector3.All(-1), Vector3.All(1)),
        retainCpuData: false);

    /// <summary>Luz suelta: [radius] en su nodo y [halo], en radios.</summary>
    public static PreprocessedMaterial Light(double radius = 1, double halo = 2.2)
    {
        var m = new PreprocessedMaterial("chispa");
        m.Parameters.SetFloat("radius", radius);
        m.Parameters.SetFloat("halo", halo);
        return m;
    }

    static PreprocessedMaterial _wave(bool dome)
    {
        var m = new PreprocessedMaterial("onda");
        m.Parameters.SetFloat("dome", dome ? 1 : 0);
        return m;
    }

    /// <summary>
    /// Un rayo de [from] a [to]: se quiebra por la mitad una y otra vez (cada
    /// vez menos), con ramas, y parpadea [flickers] veces con otra forma.
    /// </summary>
    public void Arc(Vector3 from, Vector3 to, Vector3 color, double width = 0.03, double bend = 0.16, long flickers = 3, long branches = 2)
    {
        var len = (to - from).Length;
        if (len < 1e-3) return;
        var (t, b) = _tangents((to - from) / len);
        Vector3 Off(double r) => t * ((_rng.NextDouble() * 2 - 1) * r) + b * ((_rng.NextDouble() * 2 - 1) * r);
        for (var f = 0; f < flickers; f++)
        {
            // Cada parpadeo, más tenue y más fino.
            var k = 1 - 0.25 * f;
            var pts = new List<Vector3> { from.Clone(), to.Clone() };
            for (var (cut, r) = (0, len * bend); cut < 3; cut++, r *= 0.5)
                for (var i = pts.Count - 1; i > 0; i--)
                    pts.Insert(i, (pts[i - 1] + pts[i]) * 0.5 + Off(r));
            for (var i = 1; i < pts.Count; i++) Bar(pts[i - 1], pts[i], width * k, 0.08 * f);
            for (var n = 0; n < branches; n++)
            {
                var i = 2 + (int)_rng.NextInt(4);
                var a = pts[i];
                var mid = a + (pts[i + 1] - a).Normalized() * (len * 0.1) + Off(len * 0.1);
                Bar(a, mid, width * 0.6 * k, 0.08 * f);
                Bar(mid, mid + (mid - a) * 0.7 + Off(len * 0.06), width * 0.35 * k, 0.08 * f);
            }
        }

        void Bar(Vector3 p, Vector3 q, double w, double wait)
        {
            var d = q - p;
            var l = d.Length;
            if (l < 1e-4) return;
            var s = _take();
            s.Pos.SetFrom((p + q) * 0.5);
            s.Vel.SetZero();
            s.Axis.SetFrom(d / l);
            (s.Life, s.Age, s.Size, s.Stretch, s.Near) = (0.15, -wait, w, System.Math.Max(1.02, l / (2 * w)), 0.25);
            s.Whole = true;
            s.Color.SetFrom(color);
        }
    }
}
