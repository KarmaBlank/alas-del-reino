#nullable disable
namespace Worldloom.Features.Planet.Data;

/// <summary>
/// La malla con que un parche de suelo hace sombra (`rendimiento.md` §10.23):
/// una celda de cada [Step] en cada sentido, o sea 1 triángulo de cada 16. La
/// sombra de una loma no distingue celdas de medio metro.
///
/// Nunca queda por encima del suelo de verdad (se baja lo justo donde el suelo
/// fino se hunde entre sus puntos): si no, el suelo se haría sombra a sí mismo
/// en manchas. Donde faltan triángulos (bocas y hoyos) van los finos, tal cual.
/// </summary>
public static class TerrainShade
{
    public const int Step = 4;
    /// <summary>
    /// Lo que se hunde además (u): los bultos más bajos que esto no se hacen
    /// sombra; con el sol bajo llenaban el prado de manchitas.
    /// </summary>
    public const float Sink = 1.1f;

    /// <summary>[positions] e [indices] del parche de [res] celdas (`TerrainPatchBuilder`).</summary>
    public static (float[] At, uint[] Tri) Of(float[] positions, uint[] indices, int res, bool whole)
    {
        var side = res + 1;
        var grid = side * side;
        // Qué triángulos finos hay: con hoyos, algunos no están.
        bool[] low = null, high = null;
        var extra = new System.Collections.Generic.List<uint>();
        if (!whole)
        {
            (low, high) = (new bool[res * res], new bool[res * res]);
            for (var k = 0; k + 2 < indices.Length; k += 3)
            {
                int a = (int)indices[k], b = (int)indices[k + 1], c = (int)indices[k + 2];
                if (a == b && b == c) continue;
                if (a < grid && b == a + 1 && c == a + side && c < grid) low[a / side * res + a % side] = true;
                else if (a < grid && b == a + side && c == b - 1 && b < grid) high[a / side * res + a % side - 1] = true;
                // El borde de lo hundido: sus vértices van después de la falda.
                else if (System.Math.Max(a, System.Math.Max(b, c)) >= grid + 4 * res) extra.AddRange([indices[k], indices[k + 1], indices[k + 2]]);
            }
        }
        var n = res / Step;
        var lift = new float[side * side];
        for (var v = 0; v < lift.Length; v++)
            lift[v] = System.MathF.Sqrt(positions[v * 3] * positions[v * 3] + positions[v * 3 + 1] * positions[v * 3 + 1] + positions[v * 3 + 2] * positions[v * 3 + 2]);
        var drop = new float[(n + 1) * (n + 1)];
        var broken = new bool[n * n];
        for (var j = 0; j < n; j++)
            for (var i = 0; i < n; i++)
            {
                if (!whole)
                    for (var y = 0; y < Step; y++)
                        for (var x = 0; x < Step; x++)
                        {
                            var f = (j * Step + y) * res + i * Step + x;
                            if (!low[f] || !high[f]) broken[j * n + i] = true;
                        }
                if (broken[j * n + i]) continue;
                float H(int x, int y) => lift[(j * Step + y) * side + i * Step + x];
                float h00 = H(0, 0), h10 = H(Step, 0), h01 = H(0, Step), h11 = H(Step, Step), over = 0;
                for (var y = 0; y <= Step; y++)
                    for (var x = 0; x <= Step; x++)
                    {
                        float a = x / (float)Step, b = y / (float)Step;
                        var flat = a + b <= 1 ? h00 + (h10 - h00) * a + (h01 - h00) * b : h11 + (h01 - h11) * (1 - a) + (h10 - h11) * (1 - b);
                        over = System.MathF.Max(over, flat - H(x, y));
                    }
                foreach (var c in new[] { j * (n + 1) + i, j * (n + 1) + i + 1, (j + 1) * (n + 1) + i, (j + 1) * (n + 1) + i + 1 })
                    drop[c] = System.MathF.Max(drop[c], over);
            }

        var at = new System.Collections.Generic.List<float>((n + 1) * (n + 1) * 3 + n * 24);
        var tri = new System.Collections.Generic.List<uint>(n * n * 6 + n * 24);
        // Junto a un hoyo no se hunde: por la rendija entraría el sol.
        var tight = new bool[drop.Length];
        for (var j = 0; j < n; j++)
            for (var i = 0; i < n; i++)
                if (broken[j * n + i]) tight[j * (n + 1) + i] = tight[j * (n + 1) + i + 1] = tight[(j + 1) * (n + 1) + i] = tight[(j + 1) * (n + 1) + i + 1] = true;
        for (var j = 0; j <= n; j++)
            for (var i = 0; i <= n; i++) Put(j * Step * side + i * Step, drop[j * (n + 1) + i] + (tight[j * (n + 1) + i] ? 0 : Sink));
        void Put(int v, float down)
        {
            var k = 1 - down / lift[v];
            for (var c = 0; c < 3; c++) at.Add(positions[v * 3 + c] * k);
        }
        var fine = new System.Collections.Generic.Dictionary<uint, uint>();
        uint Fine(uint v)
        {
            if (fine.TryGetValue(v, out var known)) return known;
            fine[v] = known = (uint)(at.Count / 3);
            for (var c = 0; c < 3; c++) at.Add(positions[v * 3 + c]);
            return known;
        }
        for (var strip = 0; strip < n; strip += 8)
        for (var j = 0; j < n; j++)
            for (var i = strip; i < System.Math.Min(strip + 8, n); i++)
            {
                uint v00 = (uint)(j * (n + 1) + i), v10 = v00 + 1, v01 = v00 + (uint)n + 1, v11 = v01 + 1;
                if (!broken[j * n + i]) { tri.AddRange([v00, v10, v01, v10, v11, v01]); continue; }
                for (var y = j * Step; y < (j + 1) * Step; y++)
                    for (var x = i * Step; x < (i + 1) * Step; x++)
                    {
                        uint f00 = (uint)(y * side + x), f10 = f00 + 1, f01 = f00 + (uint)side, f11 = f01 + 1;
                        if (low[y * res + x]) tri.AddRange([Fine(f00), Fine(f10), Fine(f01)]);
                        if (high[y * res + x]) tri.AddRange([Fine(f10), Fine(f11), Fine(f01)]);
                    }
            }
        foreach (var v in extra) tri.Add(Fine(v));

        // La falda del borde: por ahí no se cuela el sol entre dos parches.
        var ring = new System.Collections.Generic.List<uint>(n * 4);
        for (var i = 0; i < n; i++) ring.Add((uint)i);
        for (var j = 0; j < n; j++) ring.Add((uint)(j * (n + 1) + n));
        for (var i = n; i > 0; i--) ring.Add((uint)(n * (n + 1) + i));
        for (var j = n; j > 0; j--) ring.Add((uint)(j * (n + 1)));
        var first = (uint)(at.Count / 3);
        // La misma hondura que la falda fina de este parche.
        var deep = lift[0] - System.MathF.Sqrt(Sq(positions[grid * 3]) + Sq(positions[grid * 3 + 1]) + Sq(positions[grid * 3 + 2]));
        static float Sq(float x) => x * x;
        foreach (var v in ring)
        {
            var i = (int)v * 3;
            var k = 1 - System.MathF.Max(deep, 0.6f) / System.MathF.Sqrt(Sq(at[i]) + Sq(at[i + 1]) + Sq(at[i + 2]));
            for (var c = 0; c < 3; c++) at.Add(at[i + c] * k);
        }
        for (var k = 0; k < ring.Count; k++)
        {
            var m = (k + 1) % ring.Count;
            uint a = ring[k], b = ring[m], la = first + (uint)k, lb = first + (uint)m;
            // Las dos caras, como la falda fina.
            tri.AddRange([a, la, b, b, la, lb, a, b, la, b, lb, la]);
        }
        return (at.ToArray(), tri.ToArray());
    }
}
