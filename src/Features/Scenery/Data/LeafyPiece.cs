#nullable disable
using V = System.Numerics.Vector3;
namespace Worldloom.Features.Scenery.Data;

/// <summary>
/// Las hojas de cerca de una copa facetada (`vegetacion_matematica.md` §3.18):
/// cada pieza es un ramito: una varilla que sale de la rama más cercana y hojas
/// grandes, dobladas por el nervio y con punta, abiertas en abanico alrededor.
/// Se ven por las dos caras y entre ellas pasa el cielo.
/// </summary>
public static partial class TreeGeometryLib
{
    /// <summary>Hojas por ramito.</summary>
    public const int LeavesPerPiece = 20;
    /// <summary>De lejos, pocas y grandes: un triángulo con punta de la misma superficie, sin varilla.</summary>
    public const int FarLeaves = 5;

    /// <summary>El punto de la madera ([wood]: tramos) más cercano a [p].</summary>
    public static Vector3 NearestWood(DartList<(Vector3 A, Vector3 B)> wood, Vector3 p, double phase = 0)
    {
        Vector3 best = null;
        var least = double.MaxValue;
        foreach (var (a, b) in wood)
        {
            var d = b - a;
            var t = d.Length2 > 1e-12 ? System.Math.Clamp((p - a).Dot(d) / d.Length2, 0, 1) : 0;
            var far = (a + d * t - p).Length2;
            // Repartidas por la rama: de la pura punta salían como rayos de paraguas.
            if (far < least) { least = far; best = a + d * (t * (1 - 0.7 * phase)); }
        }
        return best ?? p;
    }

    static float _roll(double phase, int k)
    {
        var x = System.Math.Sin(phase * 127.1 + k * 311.7) * 43758.5453;
        return (float)(x - System.Math.Floor(x));
    }

    /// <summary>
    /// Un ramito en [at], del porte de [local]. [from]: de dónde sale en la
    /// rama. [vertex] da la normal y el color, como en [AddFacetPiece].
    /// </summary>
    public static void AddLeafyPiece(MeshBuilder b, Vector3 at, DartList<Vector3> local, double phase, double weight, Vector3 from, bool far, System.Func<Vector3, Vector3, (Vector3, Vector3)> vertex)
    {
        static Vector3 G(V v) => Vector3.Create(v.X, v.Y, v.Z);
        static V N(Vector3 v) => new((float)v.X, (float)v.Y, (float)v.Z);
        static V Unit(V v, V other) => v.LengthSquared() > 1e-6f ? V.Normalize(v) : other;
        V half = default;
        foreach (var v in local) half = V.Max(half, V.Abs(N(v)));
        V o = N(at), start = N(from);
        var size = (half.X + half.Y + half.Z) / 3;
        var grow = Unit(o - start + new V(0, size * 0.4f, 0), V.UnitY);
        var leaves = far ? FarLeaves - (_roll(phase, 3) < 0.2f ? 1 : 0) : LeavesPerPiece;
        // La varilla: tres caras, de la rama al centro del ramito y un poco más.
        var bark = Vector3.Create(0.2, 0.13, 0.08);
        V end = o + grow * (size * 0.35f), s1 = V.Normalize(V.Cross(grow, System.Math.Abs(grow.Y) > 0.9f ? V.UnitX : V.UnitY)), s2 = V.Cross(grow, s1);
        var ids = new long[4];
        if (!far) for (var k = 0; k < 3; k++)
        {
            var r = s1 * System.MathF.Cos(k * 2.0944f) + s2 * System.MathF.Sin(k * 2.0944f);
            ids[k] = b.Vertex(G(start + r * (size * 0.055f)), G(r), bark, SurfaceMark.FacetLeaves, u: phase, v: weight * 0.3);
        }
        if (!far) ids[3] = b.Vertex(G(end), G(grow), bark, SurfaceMark.FacetLeaves, u: phase, v: weight);
        if (!far) for (var k = 0; k < 3; k++) b.Triangle(ids[k], ids[(k + 1) % 3], ids[3]);
        var turn = _roll(phase, 1) * 6.2832f;
        for (var k = 0; k < leaves; k++)
        {
            // Abiertas para todos lados, corridas un poco; nacen a lo largo de la varilla.
            float y = 1 - 2 * (k + 0.5f) / leaves, a = k * 2.39996f + turn + (_roll(phase, k + 7) - 0.5f) * 0.8f, ring = System.MathF.Sqrt(1 - y * y);
            V d = new(ring * System.MathF.Cos(a), y, ring * System.MathF.Sin(a));
            var way = Unit(d + grow * 0.35f - V.UnitY * 0.22f, d);
            // La cara mira arriba y afuera, como buscando la luz.
            var up = V.UnitY * 0.8f + d * 0.55f + new V(_roll(phase, k + 31) - 0.5f, 0, _roll(phase, k + 53) - 0.5f) * 0.9f;
            up = Unit(up - way * V.Dot(up, way), s1);
            var side = V.Cross(way, up);
            float len = size * (0.85f + 0.35f * _roll(phase, k + 71)) * (far ? 1.75f : 1), wide = len * ((far ? 0.4f : 0.31f) + 0.06f * _roll(phase, k + 83));
            V root = o + d * half * 0.3f + grow * (size * 0.3f * y), mid = root + way * (len * 0.5f), tip = root + way * len - V.UnitY * (len * 0.14f);
            var tone = 0.82 + 0.36 * _roll(phase, k + 97);
            var tint = Vector3.Create(1 + 0.16 * (_roll(phase, k + 13) - 0.5), 1, 1 - 0.2 * (_roll(phase, k + 17) - 0.5));
            long Put(V p, double shade)
            {
                var (n, c) = vertex(G(p), G(d));
                c = c * (tone * shade);
                c.Multiply(tint);
                return b.Vertex(G(p), n, c, SurfaceMark.FacetLeaves, u: phase, v: weight);
            }
            if (far)
            {
                V foot = root + way * (len * 0.12f);
                long f0 = Put(foot + side * wide, 0.8), f1 = Put(foot - side * wide, 0.74), f2 = Put(tip, 1.16);
                b.Triangle(f0, f2, f1); b.Triangle(f0, f1, f2);
                continue;
            }
            long r0 = Put(root, 0.68), t0 = Put(tip, 1.16), l0 = Put(mid + side * wide + up * (wide * 0.4f), 1.04), l1 = Put(mid - side * wide + up * (wide * 0.4f), 0.94);
            b.Triangle(r0, l0, t0); b.Triangle(r0, t0, l1);
            // Por debajo también es hoja.
            b.Triangle(r0, t0, l0); b.Triangle(r0, l1, t0);
        }
    }

    /// <summary>
    /// Una hebra de sauce de cerca: varas finas que caen con panza hacia
    /// afuera, con hojas largas de a pares. El vaivén crece hacia abajo.
    /// </summary>
    public static void AddWillowStrand(MeshBuilder b, Vector3 top, Vector3 outward, double length, double width, Vector3 color, double phase, System.Func<Vector3, Vector3> crownNormal)
    {
        static Vector3 G(V v) => Vector3.Create(v.X, v.Y, v.Z);
        static V N(Vector3 v) => new((float)v.X, (float)v.Y, (float)v.Z);
        V start = N(top) - V.UnitY * (float)(length * 0.1), o = N(outward), side = new(-o.Z, 0, o.X);
        float len = (float)length, w = (float)width;
        const int Wands = 4, Leaves = 9;
        for (var h = 0; h < Wands; h++)
        {
            float a = (h + _roll(phase, h)) * 6.2832f / Wands, reach = len * (0.78f + 0.3f * _roll(phase, h + 5)), lean = 0.05f + 0.1f * _roll(phase, h + 9);
            V from = start + side * (w * 0.75f * System.MathF.Cos(a)) + o * (w * 0.45f * System.MathF.Sin(a));
            V At(float f) => from - V.UnitY * (reach * f) + o * (reach * lean * System.MathF.Sin(System.MathF.PI * f * 0.75f));
            long Put(V p, V n, double shade, float f)
            {
                var m = n * 0.5f + N(crownNormal(G(p))) * 0.5f;
                return b.Vertex(G(p), G(V.Normalize(m)), color * shade, SurfaceMark.FacetLeaves, u: phase, v: 0.25 + 0.75 * f);
            }
            for (var k = 0; k < Leaves; k++)
            {
                float f = (k + 0.2f) / Leaves, turn = a + k * 2.4f, tone = 0.8f + 0.42f * _roll(phase, h * 20 + k + 11);
                V p = At(f), next = At(System.Math.Min(1, f + 0.12f)), down = V.Normalize(next - p);
                V away = V.Normalize(side * System.MathF.Cos(turn) + o * System.MathF.Sin(turn));
                var way = V.Normalize(down + away * (0.28f - 0.12f * f));
                var across = V.Normalize(V.Cross(way, away));
                float l = reach * (0.34f - 0.12f * f), thin = System.Math.Min(l * 0.085f, w * 0.4f);
                V mid = p + way * (l * 0.28f) + away * (thin * 0.5f), tip = p + way * l;
                long r0 = Put(p, away, tone * 0.8, f), t0 = Put(tip, away, tone * 1.18, System.Math.Min(1, f + 0.2f));
                long l0 = Put(mid + across * thin, away, tone, f + 0.08f), l1 = Put(mid - across * thin, away, tone * 0.94, f + 0.08f);
                b.Triangle(r0, l0, t0); b.Triangle(r0, t0, l1);
            }
        }
    }
}
