#nullable disable
using Worldloom.Features.Villages.Domain;
using M = System.Math;
namespace Worldloom.Features.Villages.Data;

/// <summary>De qué está hecha una cara; lo dibuja `pueblo.gdshader` (`aldeas_y_liga.md` §19.7).</summary>
public enum Surf { Plain, Stone, Wood, Thatch, Plaster, Cloth, Bark, Leaf, Dirt, Feather, Grass }

public partial class VillageMeshBuilderBuilder
{
    /// <summary>De qué son las caras que siguen.</summary>
    public Surf Of;
    Frame _fr;
    int _from;

    /// <summary>Empieza un edificio: sus dibujos se miden desde su piso.</summary>
    public void Begin(Frame fr, Surf of) { _fr = fr; Of = of; _from = (int)_pos.Length; }

    /// <summary>
    /// Material y medidas de la cara, en la UV: x = material × 256 + 128 + lo
    /// que corre de costado; y = lo que sube. En unidades del edificio.
    /// </summary>
    (double, double) Uv(Vector3 p, Vector3 n)
    {
        if (_fr is null || Of == Surf.Plain) return (0, 0);
        var q = p - _fr.P(0, 0, _fr.H0);
        var side = _fr.Up.Cross(n);
        if (side.Length2 < 0.02) side = Vector3.Create(_fr.S.X, _fr.S.Y, _fr.S.Z);
        side.Normalize();
        return ((int)Of * 256 + 128 + q.Dot(side) / _fr.K, q.Dot(n.Cross(side)) / _fr.K);
    }

    /// <summary>Un vértice tal cual, con las medidas de su dibujo ya sabidas.</summary>
    public long Raw(Vector3 p, Vector3 n, Vector3 c, Surf of, double u, double v)
    {
        _pos.AddAll(DartList<double>.Of(new[] { p.X, p.Y, p.Z }));
        _nor.AddAll(DartList<double>.Of(new[] { n.X, n.Y, n.Z }));
        _col.AddAll(DartList<double>.Of(new[] { c.X, c.Y, c.Z, 1.0 }));
        _uv.AddAll(DartList<double>.Of(new[] { (int)of * 256 + 128 + u, v }));
        return _count - 1;
    }

    /// <summary>Un tramo redondo de [p] a [q], de [sides] caras y sin tapas a la vista.</summary>
    public void Tube(Frame fr, (double A, double B, double H) p, (double A, double B, double H) q, double r0, double r1, Vector3 col, Surf of, int sides)
    {
        Vector3 a = fr.P(p.A, p.B, p.H), b = fr.P(q.A, q.B, q.H), d = b - a;
        if (d.Length2 < 1e-12) return;
        d.Normalize();
        var x = d.Cross(M.Abs(d.Y) < 0.9 ? Vector3.Create(0, 1, 0) : Vector3.Create(1, 0, 0));
        x.Normalize();
        var y = d.Cross(x);
        Of = of;
        for (var i = 0; i < sides; i++)
        {
            double t0 = i * 2 * M.PI / sides, t1 = (i + 1) * 2 * M.PI / sides;
            Vector3 u = x * M.Cos(t0) + y * M.Sin(t0), v = x * M.Cos(t1) + y * M.Sin(t1);
            Face(DartList<Vector3>.Of(new[] { a + u * (r0 * fr.K), a + v * (r0 * fr.K), b + v * (r1 * fr.K), b + u * (r1 * fr.K) }), u + v, col);
            Face(DartList<Vector3>.Of(new[] { b, b + u * (r1 * fr.K), b + v * (r1 * fr.K) }), d, col);
        }
    }

    /// <summary>
    /// Termina el edificio: los rincones reciben menos cielo. Cuenta, desde
    /// cada punto, cuántos rumbos tapa el propio edificio o el suelo.
    /// </summary>
    public void Shade()
    {
        if (_fr is null) return;
        const double cell = 0.07;
        int n = ((int)_pos.Length - _from) / 3, first = _from / 3;
        var at = new (double A, double B, double H)[n];
        var o = _fr.P(0, 0, _fr.H0);
        for (var i = 0; i < n; i++)
        {
            var q = Vector3.Create(_pos[_from + i * 3], _pos[_from + i * 3 + 1], _pos[_from + i * 3 + 2]) - o;
            at[i] = (q.Dot(_fr.F) / _fr.K, q.Dot(_fr.S) / _fr.K, q.Dot(_fr.Up) / _fr.K);
        }
        // Las caras, marcadas en una grilla.
        var full = new HashSet<(int, int, int)>();
        for (var t = 0; t < _idx.Length; t += 3)
        {
            if (_idx[t] < first) continue;
            var (a, b, c) = (at[(int)_idx[t] - first], at[(int)_idx[t + 1] - first], at[(int)_idx[t + 2] - first]);
            double size = M.Max(M.Abs(a.A - b.A) + M.Abs(a.B - b.B) + M.Abs(a.H - b.H), M.Max(M.Abs(a.A - c.A) + M.Abs(a.B - c.B) + M.Abs(a.H - c.H), M.Abs(c.A - b.A) + M.Abs(c.B - b.B) + M.Abs(c.H - b.H)));
            var steps = M.Min((int)(size / (cell * 0.8)) + 1, 80);
            for (var i = 0; i <= steps; i++)
                for (var j = 0; i + j <= steps; j++)
                {
                    double u = (double)i / steps, v = (double)j / steps, w = 1 - u - v;
                    full.Add(((int)M.Floor((a.A * w + b.A * u + c.A * v) / cell), (int)M.Floor((a.B * w + b.B * u + c.B * v) / cell), (int)M.Floor((a.H * w + b.H * u + c.H * v) / cell)));
                }
        }
        for (var i = 0; i < n; i++)
        {
            var p = at[i];
            var nn = Vector3.Create(_nor[_from + i * 3], _nor[_from + i * 3 + 1], _nor[_from + i * 3 + 2]);
            double na = nn.Dot(_fr.F), nb = nn.Dot(_fr.S), nh = nn.Dot(_fr.Up), hit = 0, all = 0;
            foreach (var (x, y, z) in Rays)
            {
                var facing = x * na + y * nb + z * nh;
                if (facing < 0.15) continue;
                all += facing;
                for (var s = 1; s <= 5; s++)
                {
                    double r = cell * (0.6 + s * 1.15), a = p.A + na * cell * 1.1 + x * r, b = p.B + nb * cell * 1.1 + y * r, h = p.H + nh * cell * 1.1 + z * r;
                    if (h > -0.01 && !full.Contains(((int)M.Floor(a / cell), (int)M.Floor(b / cell), (int)M.Floor(h / cell)))) continue;
                    hit += facing * (1.15 - s * 0.15);
                    break;
                }
            }
            var open = 1 - 0.62 * M.Min(all > 0 ? hit / all : 0, 1);
            for (var k = 0; k < 3; k++) _col[(first + i) * 4 + k] *= open;
        }
        _fr = null;
    }

    static readonly (double, double, double)[] Rays = MakeRays();
    static (double, double, double)[] MakeRays()
    {
        var all = new (double, double, double)[22];
        for (var i = 0; i < all.Length; i++)
        {
            double z = 1 - (2 * i + 1.0) / all.Length, r = M.Sqrt(1 - z * z), t = i * 2.399963;
            all[i] = (M.Cos(t) * r, M.Sin(t) * r, z);
        }
        return all;
    }
}
