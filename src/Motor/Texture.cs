namespace Worldloom.Motor;

public sealed class PixelFormat(string n, long i, int bytes) : DartEnum(n, i)
{
    public readonly int Bytes = bytes;
    public static readonly PixelFormat R8g8b8a8UNormInt = new("r8g8b8a8UNormInt", 0, 4), R8UNormInt = new("r8UNormInt", 1, 1),
        R16g16b16a16Float = new("r16g16b16a16Float", 2, 8), R32g32b32a32Float = new("r32g32b32a32Float", 3, 16),
        Rgba8888 = new("rgba8888", 4, 4);
}

public sealed class MinMagFilter(string n, long i) : DartEnum(n, i)
{
    public static readonly MinMagFilter Nearest = new("nearest", 0), Linear = new("linear", 1);
}

public sealed class SamplerAddressMode(string n, long i) : DartEnum(n, i)
{
    public static readonly SamplerAddressMode ClampToEdge = new("clampToEdge", 0), Repeat = new("repeat", 1);
}

public class SamplerOptions(
    MinMagFilter minFilter = null, MinMagFilter magFilter = null, object mipFilter = null,
    SamplerAddressMode widthAddressMode = null, SamplerAddressMode heightAddressMode = null, long maxAnisotropy = 1)
{
    public readonly bool Nearest = (magFilter ?? MinMagFilter.Nearest) == MinMagFilter.Nearest;
    public readonly bool Repeat = widthAddressMode == SamplerAddressMode.Repeat;
}

/// <summary>Una imagen para los shaders. Los datos se pueden rehacer.</summary>
public class Texture(long width, long height, PixelFormat format, bool mipmaps = false)
{
    public readonly long Width = width, Height = height;
    public readonly PixelFormat Format = format;
    public readonly bool Mipmaps = mipmaps;
    /// <summary>Si es un color en sRGB (se pasa a lineal al leerlo).</summary>
    public bool Srgb;
    public byte[] Data;
    public int Version;
    public System.IDisposable Drawn;

    public void Overwrite(DartByteData sourceBytes, long mipLevel = 0, long slice = 0)
    {
        if (mipLevel != 0) return;
        Data = sourceBytes.ToBytes();
        Version++;
    }
}

public sealed class TextureContent(string n, long i) : DartEnum(n, i)
{
    public static readonly TextureContent Color = new("color", 0), Data = new("data", 1);
}

public sealed class DataTextureFormat(string n, long i) : DartEnum(n, i)
{
    public static readonly DataTextureFormat Rgba8 = new("rgba8", 0), R8 = new("r8", 1);
}

public class TextureSampling(
    bool mipmaps = true, long? maxMipmapLevels = null, MinMagFilter minFilter = null, MinMagFilter magFilter = null,
    object mipFilter = null, long maxAnisotropy = 1, SamplerAddressMode addressMode = null)
{
    public readonly bool Mipmaps = mipmaps;
    public readonly SamplerOptions Options = new(minFilter ?? MinMagFilter.Linear, magFilter ?? MinMagFilter.Linear,
        widthAddressMode: addressMode ?? SamplerAddressMode.Repeat);
}

public class Texture2D(Texture gpuTexture, SamplerOptions sampledSampler)
{
    public readonly Texture GpuTexture = gpuTexture;
    public readonly SamplerOptions SampledSampler = sampledSampler;

    public static Texture2D FromPixels(byte[] pixels, long width, long height, TextureContent content = null, TextureSampling sampling = null)
    {
        sampling ??= new TextureSampling();
        return new(new Texture(width, height, PixelFormat.R8g8b8a8UNormInt, sampling.Mipmaps)
        {
            Data = pixels,
            Srgb = (content ?? TextureContent.Color) == TextureContent.Color,
        }, sampling.Options);
    }

    public static Texture2D FromData(System.Array data, long width, long height, DataTextureFormat format = null, TextureSampling sampling = null)
    {
        sampling ??= new TextureSampling(mipmaps: false);
        var f = format == DataTextureFormat.R8 ? PixelFormat.R8UNormInt : PixelFormat.R8g8b8a8UNormInt;
        return new(new Texture(width, height, f, false) { Data = (byte[])data }, sampling.Options);
    }
}
