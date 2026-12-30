// Traducido de features/update/domain/sha256.dart.
#nullable disable
namespace Worldloom.Features.Update.Domain;


/// <summary>
/// SHA-256 (FIPS 180-4) incremental en Dart puro: el proyecto no suma
/// dependencias (`package:crypto`) solo para verificar el instalador
/// descargado. Se alimenta por trozos mientras se baja el archivo.
/// </summary>
public partial class Sha256
{
    public static readonly DartList<long> _init = DartList<long>.Unmodifiable(new long[]
    {
        0x6a09e667L,
        0xbb67ae85L,
        0x3c6ef372L,
        0xa54ff53aL,
        0x510e527fL,
        0x9b05688cL,
        0x1f83d9abL,
        0x5be0cd19L,
    });
    public static readonly DartList<long> _k = DartList<long>.Unmodifiable(new long[]
    {
        0x428a2f98L,
        0x71374491L,
        0xb5c0fbcfL,
        0xe9b5dba5L,
        0x3956c25bL,
        0x59f111f1L,
        0x923f82a4L,
        0xab1c5ed5L,
        0xd807aa98L,
        0x12835b01L,
        0x243185beL,
        0x550c7dc3L,
        0x72be5d74L,
        0x80deb1feL,
        0x9bdc06a7L,
        0xc19bf174L,
        0xe49b69c1L,
        0xefbe4786L,
        0x0fc19dc6L,
        0x240ca1ccL,
        0x2de92c6fL,
        0x4a7484aaL,
        0x5cb0a9dcL,
        0x76f988daL,
        0x983e5152L,
        0xa831c66dL,
        0xb00327c8L,
        0xbf597fc7L,
        0xc6e00bf3L,
        0xd5a79147L,
        0x06ca6351L,
        0x14292967L,
        0x27b70a85L,
        0x2e1b2138L,
        0x4d2c6dfcL,
        0x53380d13L,
        0x650a7354L,
        0x766a0abbL,
        0x81c2c92eL,
        0x92722c85L,
        0xa2bfe8a1L,
        0xa81a664bL,
        0xc24b8b70L,
        0xc76c51a3L,
        0xd192e819L,
        0xd6990624L,
        0xf40e3585L,
        0x106aa070L,
        0x19a4c116L,
        0x1e376c08L,
        0x2748774cL,
        0x34b0bcb5L,
        0x391c0cb3L,
        0x4ed8aa4aL,
        0x5b9cca4fL,
        0x682e6ff3L,
        0x748f82eeL,
        0x78a5636fL,
        0x84c87814L,
        0x8cc70208L,
        0x90befffaL,
        0xa4506cebL,
        0xbef9a3f7L,
        0xc67178f2L,
    });
    public readonly uint[] _h = new uint[8L];
    public readonly byte[] _block = new byte[64L];
    public readonly uint[] _w = new uint[64L];
    public long _blockLen = 0;
    public long _length = 0;
    public bool _closed = false;

    public Sha256()
    {
        _h.SetAll(0L, _init);
    }

    /// <summary>Agrega bytes al resumen.</summary>
    public void Add(DartList<long> data)
    {
        if (_closed)
        {
            throw new DartStateError("Sha256 ya cerrado");
        }
        _length += data.Length;
        foreach (long b in data)
        {
            _block[_blockLen++] = (byte)(b);
            if (_blockLen == 64)
            {
                _compress();
                _blockLen = 0L;
            }
        }
    }

    /// <summary>Termina y devuelve el resumen en hex minúscula (64 caracteres).</summary>
    public string Close()
    {
        if (_closed)
        {
            throw new DartStateError("Sha256 ya cerrado");
        }
        long bitLength = _length * 8;
        _block[_blockLen++] = (byte)(0x80L);
        if (_blockLen > 56)
        {
            while (_blockLen < 64)
            {
                _block[_blockLen++] = (byte)(0L);
            }
            _compress();
            _blockLen = 0L;
        }
        while (_blockLen < 56)
        {
            _block[_blockLen++] = (byte)(0L);
        }
        // Largo en bits, big-endian de 64 bits (alto/bajo para no depender de
        // enteros de 64 bits en web).
        long hi = (D.DivInt(bitLength, 0x100000000L)) & 0xffffffffL;
        long lo = bitLength & 0xffffffffL;
        for (long i = 0; i < 4; i++)
        {
            _block[56 + i] = (byte)((D.Shr(hi, (24 - 8 * i))) & 0xff);
            _block[60 + i] = (byte)((D.Shr(lo, (24 - 8 * i))) & 0xff);
        }
        _compress();
        _closed = true;
        var @out = new DartStringBuffer();
        foreach (long word in _h)
        {
            @out.Write(DartString.PadLeft(D.ToRadixString(word, 16L), 8L, "0"));
        }
        return D.S(@out);
    }

    /// <summary>Resumen de un buffer completo.</summary>
    public static string Of(DartList<long> data)
    {
        return (D.Also(new Sha256(), o1_ => { o1_.Add(data); })).Close();
    }

    public static long _rotr(long x, long n)
    {
        return ((D.Shr(x, n)) | (D.Shl(x, (32 - n)))) & 0xffffffffL;
    }

    public void _compress()
    {
        uint[] w = _w;
        for (long i = 0; i < 16; i++)
        {
            w[i] = (uint)((((D.Shl((long)_block[i * 4], 24)) | (D.Shl((long)_block[i * 4 + 1], 16))) | (D.Shl((long)_block[i * 4 + 2], 8))) | (long)_block[i * 4 + 3]);
        }
        for (long i = 16; i < 64; i++)
        {
            long x = (long)w[i - 15];
            long y = (long)w[i - 2];
            long s0 = (_rotr(x, 7L) ^ _rotr(x, 18L)) ^ (D.Shr(x, 3));
            long s1 = (_rotr(y, 17L) ^ _rotr(y, 19L)) ^ (D.Shr(y, 10));
            w[i] = (uint)(((long)w[i - 16] + s0 + (long)w[i - 7] + s1) & 0xffffffffL);
        }
        long a = (long)_h[0];
        long b = (long)_h[1];
        long c = (long)_h[2];
        long d = (long)_h[3];
        long e = (long)_h[4];
        long f = (long)_h[5];
        long g = (long)_h[6];
        long h = (long)_h[7];
        for (long i = 0; i < 64; i++)
        {
            long s1 = (_rotr(e, 6L) ^ _rotr(e, 11L)) ^ _rotr(e, 25L);
            long ch = (e & f) ^ (((~e) & 0xffffffffL) & g);
            long t1 = (h + s1 + ch + _k[i] + (long)w[i]) & 0xffffffffL;
            long s0 = (_rotr(a, 2L) ^ _rotr(a, 13L)) ^ _rotr(a, 22L);
            long maj = ((a & b) ^ (a & c)) ^ (b & c);
            long t2 = (s0 + maj) & 0xffffffffL;
            h = g;
            g = f;
            f = e;
            e = (d + t1) & 0xffffffffL;
            d = c;
            c = b;
            b = a;
            a = (t1 + t2) & 0xffffffffL;
        }
        _h[0] = (uint)(((long)_h[0] + a) & 0xffffffffL);
        _h[1] = (uint)(((long)_h[1] + b) & 0xffffffffL);
        _h[2] = (uint)(((long)_h[2] + c) & 0xffffffffL);
        _h[3] = (uint)(((long)_h[3] + d) & 0xffffffffL);
        _h[4] = (uint)(((long)_h[4] + e) & 0xffffffffL);
        _h[5] = (uint)(((long)_h[5] + f) & 0xffffffffL);
        _h[6] = (uint)(((long)_h[6] + g) & 0xffffffffL);
        _h[7] = (uint)(((long)_h[7] + h) & 0xffffffffL);
    }
}
public static partial class Sha256Lib
{

    /// <summary>
    /// Primer hash hex de 64 caracteres de un archivo `.sha256` (formato
    /// `sha256sum`: `&lt;hash&gt;  &lt;archivo&gt;`, o solo el hash). `null` si no hay.
    /// </summary>
    public static string ParseSha256File(string text)
    {
        var m = new DartRegExp("\\b([0-9a-fA-F]{64})\\b").FirstMatch(text);
        return (m is { } t3_ && t3_.Group(1L) is { } t2_ ? DartString.ToLowerCase(t2_) : default(string));
    }
}
