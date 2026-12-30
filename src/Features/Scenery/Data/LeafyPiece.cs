#nullable disable
using V = System.Numerics.Vector3;
namespace Worldloom.Features.Scenery.Data;

/// <summary>
/// Las hojas de cerca de una copa facetada (`vegetacion_matematica.md` §3.18):
/// cada pieza es un bulto oscuro vestido con hojas dobladas por el nervio, con
/// punta y tono propio. De lejos sigue siendo la pieza lisa de siempre.
/// </summary>
public static partial class TreeGeometryLib
{
    /// <summary>Hojas por pieza, antes de quitar las que miran hacia adentro.</summary>
    public const int LeavesPerPiece = 34;

    static float _roll(double phase, int k)
    {
        var x = System.Math.Sin(phase * 127.1 + k * 311.7) * 43758.5453;
        return (float)(x - System.Math.Floor(x));
    }

    /// <summary>
    /// Como [AddFacetPiece] con el icosaedro, y encima las hojas. [facing]: hacia
    /// dónde queda el aire desde el centro de la masa.
    /// </summary>
    public static void AddLeafyPiece(MeshBuilder b, Vector3 at, DartList<Vector3> local, double phase, double weight, Vector3 facing, System.Func<Vector3, Vector3, (Vector3, Vector3)> vertex)
    {
        static Vector3 G(V v) => Vector3.Create(v.X, v.Y, v.Z);
        static V N(Vector3 v) => new((float)v.X, (float)v.Y, (float)v.Z);
        AddFacetPiece(b, at, D.Build(new DartList<Vector3>(), l => { foreach (var v in local) l.Add(v * 0.84); }), FacetIcoFaces, phase, weight, (q, own) =>
        {
            var (n, c) = vertex(q, own);
            return (n, c * 0.7);
        });
        V half = default;
        foreach (var v in local) half = V.Max(half, V.Abs(N(v)));
        V o = N(at), air = V.Normalize(N(facing) + new V(0, 0.35f, 0));
        var size = (half.X + half.Y + half.Z) / 3;
        var turn = _roll(phase, 1) * 6.2832f;
        for (var k = 0; k < LeavesPerPiece; k++)
        {
            // Repartidas parejo por la esfera, cada una corrida un poco.
            float y = 1 - 2 * (k + 0.5f) / LeavesPerPiece, a = k * 2.39996f + turn + (_roll(phase, k + 7) - 0.5f) * 0.7f, ring = System.MathF.Sqrt(1 - y * y);
            V d = new(ring * System.MathF.Cos(a), y, ring * System.MathF.Sin(a));
            if (V.Dot(d, air) < -0.25f) continue;
            // La hoja sale de la piel, mira afuera y su punta cae.
            var fall = V.Normalize(new V(0, -1, 0) + d * 0.02f);
            var lie = fall - d * V.Dot(fall, d);
            lie = lie.LengthSquared() > 1e-4f ? V.Normalize(lie) : V.Normalize(V.Cross(d, V.UnitX));
            var spin = (_roll(phase, k + 31) - 0.5f) * 1.9f;
            lie = V.Normalize(lie * System.MathF.Cos(spin) + V.Cross(d, lie) * System.MathF.Sin(spin));
            var way = V.Normalize(lie + d * (0.42f + 0.5f * _roll(phase, k + 53)));
            var side = V.Normalize(V.Cross(way, d));
            var up = V.Cross(side, way);
            if (V.Dot(up, d) < 0) up = -up;
            float len = size * (0.5f + 0.26f * _roll(phase, k + 71)), wide = len * 0.29f;
            V root = o + d * half * 0.8f - way * (len * 0.3f), mid = root + way * (len * 0.34f), tip = root + way * len - d * (len * 0.12f);
            var tone = 0.88 + 0.34 * _roll(phase, k + 97);
            var tint = Vector3.Create(1 + 0.14 * (_roll(phase, k + 13) - 0.5), 1, 1 - 0.2 * (_roll(phase, k + 17) - 0.5));
            long Put(V p, double shade)
            {
                var (n, c) = vertex(G(p), G(d));
                c = c * (tone * shade * 1.06);
                c.Multiply(tint);
                return b.Vertex(G(p), n, c, SurfaceMark.FacetLeaves, u: phase, v: weight);
            }
            long r0 = Put(root, 0.72), t0 = Put(tip, 1.22), l0 = Put(mid + side * wide - up * (wide * 0.35f), 1.02), l1 = Put(mid - side * wide - up * (wide * 0.35f), 0.96);
            b.Triangle(r0, l0, t0); b.Triangle(r0, t0, l1);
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
