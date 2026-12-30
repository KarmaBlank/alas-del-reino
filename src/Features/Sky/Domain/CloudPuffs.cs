#nullable disable
namespace Worldloom.Features.Sky.Domain;

/// <summary>
/// Los bollos de las nubes pintadas (`clouds.md` §16), calculados una vez: un
/// cubo que se repite sin costura. En cada punto, dos números de 0 a 255: qué
/// tan adentro de un bollo está (1 en el centro) y un ruido suave. La placa lo
/// lee en vez de sacar la cuenta miles de veces por píxel.
/// </summary>
public static class CloudPuffs
{
    /// <summary>Puntos por lado, bollos por lado y ondas del ruido por lado.</summary>
    public const int Size = 128, Cells = 16, Waves = 32;

    static readonly System.Lazy<System.Threading.Tasks.Task<byte[]>> _made = new(() => System.Threading.Tasks.Task.Run(Bake));

    /// <summary>Empieza a calcularlos aparte, para que estén listos al dibujar.</summary>
    public static void Prepare() => _ = _made.Value;

    /// <summary>Los números, dos por punto (x, luego y, luego z).</summary>
    public static byte[] Data => _made.Value.Result;

    /// <summary>Lo que lee la placa en ese punto del cubo (0 a 1 por lado, se repite): 0 el bollo, 1 el ruido.</summary>
    public static double Read(double x, double y, double z, int channel)
    {
        var data = Data;
        double u = x * Size - 0.5, v = y * Size - 0.5, w = z * Size - 0.5;
        double fu = System.Math.Floor(u), fv = System.Math.Floor(v), fw = System.Math.Floor(w), sum = 0;
        int i = (int)((long)fu & (Size - 1)), j = (int)((long)fv & (Size - 1)), k = (int)((long)fw & (Size - 1));
        for (var n = 0; n < 8; n++)
        {
            int ox = n & 1, oy = (n >> 1) & 1, oz = n >> 2;
            var at = ((((k + oz) & (Size - 1)) * Size + ((j + oy) & (Size - 1))) * Size + ((i + ox) & (Size - 1))) * 2 + channel;
            sum += data[at] * (ox == 1 ? u - fu : 1 - u + fu) * (oy == 1 ? v - fv : 1 - v + fv) * (oz == 1 ? w - fw : 1 - w + fw);
        }
        return sum / 255;
    }

    static float Hash(int x, int y, int z, int salt)
    {
        var h = unchecked((uint)(x * 374761393 + y * 668265263 + z * 2147483647 + salt * 1274126177));
        h = unchecked((h ^ (h >> 13)) * 1274126177);
        h = unchecked((h ^ (h >> 16)) * 2246822519);
        return ((h ^ (h >> 15)) & 0xffffff) / 16777216f;
    }

    static int Wrap(int v, int n) => ((v % n) + n) % n;

    static byte[] Bake()
    {
        // Cada bollo: su centro, corrido al azar, y su tamaño (unos el doble que otros).
        var puffs = new (float X, float Y, float Z, float Inv)[Cells * Cells * Cells];
        for (var i = 0; i < puffs.Length; i++)
        {
            int x = i % Cells, y = i / Cells % Cells, z = i / (Cells * Cells);
            var w = 0.62f + 0.58f * Hash(x, y, z, 4);
            puffs[i] = (0.25f + 0.5f * Hash(x, y, z, 1), 0.25f + 0.5f * Hash(x, y, z, 2), 0.25f + 0.5f * Hash(x, y, z, 3), 1 / (w * w));
        }
        var data = new byte[Size * Size * Size * 2];
        System.Threading.Tasks.Parallel.For(0, Size, new() { MaxDegreeOfParallelism = System.Math.Max(1, System.Environment.ProcessorCount / 2) }, k =>
        {
            for (var j = 0; j < Size; j++)
            for (var i = 0; i < Size; i++)
            {
                var at = ((k * Size + j) * Size + i) * 2;
                data[at] = (byte)(PuffAt(puffs, i + 0.5f, j + 0.5f, k + 0.5f) * 255 + 0.5f);
                data[at + 1] = (byte)(NoiseAt(i + 0.5f, j + 0.5f, k + 0.5f) * 255 + 0.5f);
            }
        });
        return data;
    }

    static float PuffAt((float X, float Y, float Z, float Inv)[] puffs, float i, float j, float k)
    {
        const float s = Cells / (float)Size;
        float x = i * s, y = j * s, z = k * s, near = 4;
        int bx = (int)System.MathF.Floor(x - 0.5f), by = (int)System.MathF.Floor(y - 0.5f), bz = (int)System.MathF.Floor(z - 0.5f);
        for (var n = 0; n < 8; n++)
        {
            int cx = bx + (n & 1), cy = by + ((n >> 1) & 1), cz = bz + (n >> 2);
            var c = puffs[(Wrap(cz, Cells) * Cells + Wrap(cy, Cells)) * Cells + Wrap(cx, Cells)];
            float dx = cx + c.X - x, dy = cy + c.Y - y, dz = cz + c.Z - z;
            near = System.MathF.Min(near, (dx * dx + dy * dy + dz * dz) * c.Inv);
        }
        return System.MathF.Max(1 - System.MathF.Sqrt(near), 0);
    }

    static float NoiseAt(float i, float j, float k)
    {
        const float s = Waves / (float)Size;
        float x = i * s, y = j * s, z = k * s;
        int bx = (int)x, by = (int)y, bz = (int)z;
        float fx = Ease(x - bx), fy = Ease(y - by), fz = Ease(z - bz), sum = 0;
        for (var n = 0; n < 8; n++)
        {
            int ox = n & 1, oy = (n >> 1) & 1, oz = n >> 2;
            sum += Hash(Wrap(bx + ox, Waves), Wrap(by + oy, Waves), Wrap(bz + oz, Waves), 7) *
                (ox == 1 ? fx : 1 - fx) * (oy == 1 ? fy : 1 - fy) * (oz == 1 ? fz : 1 - fz);
        }
        return sum;
    }

    static float Ease(float f) => f * f * (3 - 2 * f);
}
