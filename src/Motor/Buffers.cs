namespace Worldloom.Motor;

/// <summary>Datos que comparten varias mallas (los índices de una rejilla).</summary>
public sealed class DeviceBuffer(int[] data) { public readonly int[] Data = data; }

/// <summary>Un tramo de un [DeviceBuffer], en bytes.</summary>
public sealed class BufferView(DeviceBuffer buffer, long offsetInBytes = 0, long lengthInBytes = 0)
{
    public readonly DeviceBuffer Buffer = buffer;
    public readonly long OffsetInBytes = offsetInBytes, LengthInBytes = lengthInBytes;

    /// <summary>Los índices del tramo ([width]: 2 o 4 bytes cada uno).</summary>
    public int[] Indices(int width) =>
        OffsetInBytes == 0 && LengthInBytes == Buffer.Data.Length * (long)width
            ? Buffer.Data
            : Buffer.Data[(int)(OffsetInBytes / width)..(int)((OffsetInBytes + LengthInBytes) / width)];
}

public sealed class VertexFormat(string n, long i) : DartEnum(n, i)
{
    public static readonly VertexFormat Float32x2 = new("float32x2", 0), Float32x3 = new("float32x3", 1), Float32x4 = new("float32x4", 2);
}
public sealed class VertexAttributeDescriptor(string name, VertexFormat format, long offsetInBytes = 0)
{
    public readonly string Name = name;
    public readonly VertexFormat Format = format;
    public readonly long OffsetInBytes = offsetInBytes;
}
public sealed class VertexBufferDescriptor(long strideInBytes, DartList<VertexAttributeDescriptor> attributes)
{
    public readonly long StrideInBytes = strideInBytes;
    public readonly DartList<VertexAttributeDescriptor> Attributes = attributes;
}

/// <summary>
/// Cómo viaja una copia a la placa: 20 números. El lugar por filas (12), un
/// vec4 entero (el color, o el que diga el material) y los otros dos vec4 a
/// media precisión, de a dos por número.
/// </summary>
public static class InstancePack
{
    public const int Floats = 20;

    public static void Write(System.ReadOnlySpan<float> m, System.ReadOnlySpan<float> color,
        System.ReadOnlySpan<float> own, int fullRow, System.Span<float> to)
    {
        for (var r = 0; r < 3; r++)
            for (var c = 0; c < 4; c++) to[r * 4 + c] = m[c * 4 + r];
        if (own.IsEmpty)
        {
            if (color.IsEmpty) to.Slice(12, 4).Fill(1); else color[..4].CopyTo(to[12..]);
            to.Slice(16, 4).Clear();
            return;
        }
        // Con datos propios: uno de los tres vec4 va entero.
        own.Slice(fullRow * 4, 4).CopyTo(to[12..]);
        var at = 16;
        for (var row = 0; row * 4 < own.Length; row++)
        {
            if (row == fullRow) continue;
            for (var c = 0; c < 4; c += 2) to[at++] = Halves(own[row * 4 + c], own[row * 4 + c + 1]);
        }
        while (at < 20) to[at++] = 0;
    }

    /// <summary>
    /// Una copia con doce números propios y además su color: las alturas van a
    /// media precisión y el color en los bits de uno. El material lo desarma igual
    /// (`tools/fmat2gd.py`, `CON_COLOR`).
    /// </summary>
    public static void WriteTinted(System.ReadOnlySpan<float> m, System.ReadOnlySpan<float> color,
        System.ReadOnlySpan<float> own, int fullRow, System.Span<float> to)
    {
        Write(m, color, own, fullRow, to);
        to[12] = Halves(own[fullRow * 4], own[fullRow * 4 + 2]);
        to[14] = Rgb(color[0], color[1], color[2]);
    }

    /// <summary>
    /// Un color (0–1, lineal) en 30 bits, en raíz: así lo oscuro no se escalona. El
    /// rojo no baja de 8/1023 para que nunca sea un número tan chico que la placa lo borre.
    /// </summary>
    static float Rgb(float r, float g, float b)
    {
        static int Bits(float v) => (int)(System.MathF.Sqrt(System.Math.Clamp(v, 0, 1)) * 1023 + 0.5f);
        return System.BitConverter.Int32BitsToSingle(System.Math.Max(Bits(r), 8) << 20 | Bits(g) << 10 | Bits(b));
    }

    /// <summary>Dos números a media precisión en los bits de uno (`unpackHalf2x16`).</summary>
    public static float Halves(float a, float b) => System.BitConverter.Int32BitsToSingle(
        System.BitConverter.HalfToInt16Bits((System.Half)a) & 0xffff | System.BitConverter.HalfToInt16Bits((System.Half)b) << 16);
}

/// <summary>La cámara que gira alrededor de un punto (solo para mirar el planeta sin jugador).</summary>
public class OrbitCameraController(Vector3 target = null, double distance = 10, double azimuth = 0, double polar = 1,
    double minDistance = 0, double maxDistance = double.PositiveInfinity) : Component
{
    public readonly Vector3 Target = target;
    public readonly double Distance = distance, Azimuth = azimuth, Polar = polar, MinDistance = minDistance, MaxDistance = maxDistance;
}
