// Traducido de features/audio/data/wav_recorder.dart.
#nullable disable
namespace Worldloom.Features.Audio.Data;


/// <summary>
/// Graba la mezcla en un `.wav` (16 bits estéreo) para el video por
/// cuadros (`trailer.md` §6): recibe bloques a [inRate] y los pasa a
/// [outRate] con interpolación lineal, sin cortes entre bloques. Dart
/// puro.
/// </summary>
public partial class WavRecorder
{
    public readonly long InRate;
    public readonly long OutRate;
    public readonly DartBytesBuilder _data = new DartBytesBuilder(copy: false);
    // La última muestra del bloque anterior (para interpolar el borde) y
    // dónde cae la próxima de salida, en muestras de entrada desde ella.
    public double _prevL = 0.0;
    // La última muestra del bloque anterior (para interpolar el borde) y
    // dónde cae la próxima de salida, en muestras de entrada desde ella.
    public double _prevR = 0.0;
    // La última muestra del bloque anterior (para interpolar el borde) y
    // dónde cae la próxima de salida, en muestras de entrada desde ella.
    public double _pos = 0.0;
    public bool _started = false;

    public WavRecorder(long inRate, long outRate = 48000)
    {
        this.InRate = inRate;
        this.OutRate = outRate;
    }

    /// <summary>Muestras (estéreo) de salida grabadas.</summary>
    public long Frames
    {
        get => D.DivInt(_data.Length, 4);
    }

    /// <summary>Agrega [count] muestras estéreo intercaladas de [block].</summary>
    public void Add(short[] block, long count)
    {
        if (count <= 0)
        {
            return;
        }
        double step = (double)InRate / OutRate;
        var @out = new DartBytesBuilder(copy: false);
        var tmp = new DartByteData(4L);
        if (!_started)
        {
            _started = true;
            _prevL = (double)(long)block[0];
            _prevR = (double)(long)block[1];
            _pos = 0.0;
        }
        // Índice -1 = la muestra previa; 0..count-1 = el bloque.
        double at(long i, long ch)
        {
            return (i < 0) ? ((ch == 0) ? _prevL : _prevR) : (double)(long)block[2 * i + ch];
        }
        // _pos cuenta desde la previa (índice -1).
        while (_pos < count)
        {
            long i = D.Floor(_pos);
            double f = _pos - i;
            double l = at(i - 1, 0L) + (at(i, 0L) - at(i - 1, 0L)) * f;
            double r = at(i - 1, 1L) + (at(i, 1L) - at(i - 1, 1L)) * f;
            tmp.SetInt16(0L, D.Clamp(D.Round(l), -32768L, 32767L), DartEndian.Little);
            tmp.SetInt16(2L, D.Clamp(D.Round(r), -32768L, 32767L), DartEndian.Little);
            @out.Add(DartTyped.Uint8ListFromList(tmp.Buffer.AsUint8List()));
            _pos += step;
        }
        _pos -= count;
        _prevL = (double)(long)block[2 * (count - 1)];
        _prevR = (double)(long)block[2 * (count - 1) + 1];
        _data.Add(@out.TakeBytes());
    }

    /// <summary>El archivo completo (cabecera RIFF + datos).</summary>
    public byte[] ToWav()
    {
        byte[] data = _data.ToBytes();
        var h = new DartByteData(44L);
        void tag(long at, string s)
        {
            for (long i = 0; i < 4; i++)
            {
                h.SetUint8(at + i, DartString.CodeUnitAt(s, i));
            }
        }
        tag(0L, "RIFF");
        h.SetUint32(4L, 36 + data.Length, DartEndian.Little);
        tag(8L, "WAVE");
        tag(12L, "fmt ");
        h.SetUint32(16L, 16L, DartEndian.Little);
        h.SetUint16(20L, 1L, DartEndian.Little);
        // PCM
        h.SetUint16(22L, 2L, DartEndian.Little);
        h.SetUint32(24L, OutRate, DartEndian.Little);
        h.SetUint32(28L, OutRate * 4, DartEndian.Little);
        h.SetUint16(32L, 4L, DartEndian.Little);
        h.SetUint16(34L, 16L, DartEndian.Little);
        tag(36L, "data");
        h.SetUint32(40L, data.Length, DartEndian.Little);
        return (D.Also(new DartBytesBuilder(copy: false), o1_ =>
        {
            o1_.Add(h.Buffer.AsUint8List());
            o1_.Add(data);
        })).ToBytes();
    }
}
