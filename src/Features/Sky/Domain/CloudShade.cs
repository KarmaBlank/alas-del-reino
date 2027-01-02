#nullable disable
using V = System.Numerics.Vector3;
namespace Worldloom.Features.Sky.Domain;

/// <summary>
/// Un plano del suelo alrededor con la sombra de cada nube (`clouds.md` §19.4): lo
/// leen el terreno, las plantas y el agua, así la sombra cae bajo la nube que se ve.
/// Se dibuja aparte, unas dos veces por segundo.
/// </summary>
public sealed class CloudShade
{
    public const int Size = 256;
    public const double Half = 3600;

    /// <summary>El plano listo: dos números por punto (la sombra hacia donde cae el sol, y la nube vista desde abajo), su centro y sus lados.</summary>
    public sealed record Plane(byte[] Cells, V At, V X, V Y, long Version);
    /// <summary>El de ahora (null: no hay nubes todavía).</summary>
    public static Plane Now;

    public sealed record Order(CloudShapes.Baked Shapes, SkyClouds.Put[] Clouds, V At, V X, V Y, V Sun, long Version);

    public static Plane Draw(Order o)
    {
        var to = new byte[Size * Size * 2];
        var up = V.Normalize(o.At);
        var high = System.Math.Max(V.Dot(o.Sun, up), 0.05f);
        const float unit = (float)(Half * 2 / Size);
        foreach (var c in o.Clouds)
        {
            var cu = V.Normalize(c.At);
            var cz = V.Cross(c.Side, cu);
            var s = c.Cloud.Size;
            foreach (var b in o.Shapes.Masses[c.Cloud.Shape])
            {
                var r = (b.R * 1.12f - (1 - c.Cloud.Grown) * SkyClouds.Shrink) * s;
                if (r < unit * .3f) continue;
                var p = c.At + (c.Side * b.At.X + cu * b.At.Y + cz * b.At.Z) * s - o.At;
                Spot(to, 0, p - o.Sun * (V.Dot(p, up) / high), o, r / unit);
                Spot(to, 1, p, o, r / unit);
            }
        }
        return new(to, o.At, o.X, o.Y, o.Version);
    }

    static void Spot(byte[] to, int channel, V p, Order o, float r)
    {
        const float unit = (float)(Half * 2 / Size);
        float x = V.Dot(p, o.X) / unit + Size / 2f - .5f, y = V.Dot(p, o.Y) / unit + Size / 2f - .5f, edge = r + 1.5f;
        if (x < -edge || y < -edge || x > Size + edge || y > Size + edge) return;
        int x0 = System.Math.Max(0, (int)(x - edge)), x1 = System.Math.Min(Size - 1, (int)(x + edge) + 1), y0 = System.Math.Max(0, (int)(y - edge)), y1 = System.Math.Min(Size - 1, (int)(y + edge) + 1);
        for (var j = y0; j <= y1; j++)
            for (var i = x0; i <= x1; i++)
            {
                float dx = i - x, dy = j - y, d = System.MathF.Sqrt(dx * dx + dy * dy);
                if (d >= edge) continue;
                var v = (byte)(255 * System.Math.Min(1, (edge - d) / 3));
                var at = (j * Size + i) * 2 + channel;
                if (v > to[at]) to[at] = v;
            }
    }
}
