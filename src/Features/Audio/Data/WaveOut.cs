#nullable disable
using System.Runtime.InteropServices;
namespace Worldloom.Features.Audio.Data;

/// <summary>
/// La salida de sonido de Windows: unos pocos bloques que se van llenando y
/// mandando en ronda.
/// </summary>
public sealed unsafe partial class WaveOut
{
    [StructLayout(LayoutKind.Sequential, Pack = 1)]
    struct Format { public ushort Tag, Channels; public uint Rate, BytesPerSecond; public ushort BlockAlign, Bits, Extra; }

    struct Header { public nint Data; public uint Length, Recorded; public nint User; public uint Flags, Loops; public nint Next, Reserved; }

    [LibraryImport("winmm")] private static partial uint waveOutOpen(out nint handle, uint device, in Format format, nint callback, nint instance, uint flags);
    [LibraryImport("winmm")] private static partial uint waveOutPrepareHeader(nint handle, Header* header, uint size);
    [LibraryImport("winmm")] private static partial uint waveOutUnprepareHeader(nint handle, Header* header, uint size);
    [LibraryImport("winmm")] private static partial uint waveOutWrite(nint handle, Header* header, uint size);
    [LibraryImport("winmm")] private static partial uint waveOutReset(nint handle);
    [LibraryImport("winmm")] private static partial uint waveOutClose(nint handle);

    const uint AnyDevice = 0xFFFFFFFF, Done = 1;

    readonly nint _handle;
    readonly Header*[] _headers;
    readonly short[] _block;
    int _next;
    bool _closed;

    /// <summary>Muestras por bloque (cada una, izquierda y derecha).</summary>
    public readonly long Frames;

    WaveOut(nint handle, long frames, long buffers)
    {
        (_handle, Frames, _headers, _block) = (handle, frames, new Header*[buffers], new short[frames * 2]);
        for (var i = 0; i < buffers; i++)
        {
            var h = (Header*)NativeMemory.AllocZeroed((nuint)sizeof(Header));
            h->Data = (nint)NativeMemory.AllocZeroed((nuint)(frames * 4));
            h->Length = (uint)frames * 4;
            waveOutPrepareHeader(handle, h, (uint)sizeof(Header));
            // Libre para llenar desde el principio.
            h->Flags |= Done;
            _headers[i] = h;
        }
    }

    /// <summary>null si no hay salida de sonido.</summary>
    public static WaveOut Open(long rate = 44100, long frames = 2048, long buffers = 8)
    {
        if (!DartPlatform.IsWindows || DartPlatform.Environment["WL_MUDO"] == "1" && DartPlatform.Environment["WL_SONIDO"] == null) return null;
        var f = new Format
        {
            Tag = 1, Channels = 2, Rate = (uint)rate, BytesPerSecond = (uint)rate * 4, BlockAlign = 4, Bits = 16,
        };
        return waveOutOpen(out var handle, AnyDevice, f, 0, 0, 0) == 0 ? new(handle, frames, buffers) : null;
    }

    /// <summary>`WL_SONIDO=archivo` graba lo que sonaría (16 bits, estéreo) y al parlante va silencio.</summary>
    readonly System.IO.FileStream _tape = DartPlatform.Environment["WL_SONIDO"] is { } f ? System.IO.File.Create(f) : null;

    /// <summary>Un bloque para llenar, o null si todos están sonando.</summary>
    public short[] FreeBuffer() => !_closed && (Volatile(_next) & Done) != 0 ? _block : null;

    uint Volatile(int i) => System.Threading.Volatile.Read(ref _headers[i]->Flags);

    /// <summary>Manda a sonar el bloque de [FreeBuffer].</summary>
    public void Submit()
    {
        var h = _headers[_next];
        if (_tape != null)
        {
            _tape.Write(MemoryMarshal.AsBytes(new System.ReadOnlySpan<short>(_block)));
            System.Array.Clear(_block);
        }
        Marshal.Copy(_block, 0, h->Data, _block.Length);
        h->Flags &= ~Done;
        waveOutWrite(_handle, h, (uint)sizeof(Header));
        _next = (_next + 1) % _headers.Length;
    }

    public void Close()
    {
        if (_closed) return;
        _closed = true;
        waveOutReset(_handle);
        _tape?.Dispose();
        foreach (var h in _headers)
        {
            waveOutUnprepareHeader(_handle, h, (uint)sizeof(Header));
            NativeMemory.Free((void*)h->Data);
            NativeMemory.Free(h);
        }
        waveOutClose(_handle);
    }
}
