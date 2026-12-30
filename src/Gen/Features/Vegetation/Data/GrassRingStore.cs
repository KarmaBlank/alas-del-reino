// Traducido de features/vegetation/data/grass_ring_store.dart.
#nullable disable
namespace Worldloom.Features.Vegetation.Data;


/// <summary>
/// Las teselas de un anillo de hierba, ya empaquetadas como las quiere la
/// GPU (`rendimiento.md` §4.10).
///
/// El motor, cuando cambia una sola instancia, rehace los datos de toda la
/// malla (~4000–5000 teselas, ~2 ms volando, en 1 de cada 4 cuadros). Aquí
/// poner, quitar o mover una tesela escribe solo lo suyo.
/// </summary>
public partial class GrassRingStore
{
    /// <summary>Matriz (16), color (4) y atributos (12): el registro del motor.</summary>
    public const long RecordFloats = 32;
    /// <summary>
    /// La caja de la malla en unidades de la tesela (x, z: cuadros; y: u).
    /// Con margen para lo que el shader mueve (alturas del suelo, inclinación,
    /// viento, empujón): si es justa, al girar se recortan teselas en el borde
    /// de la vista.
    /// </summary>
    public static readonly (double, double, double) BoxCenter = (1.0, 0.25, 1.0);
    /// <summary>
    /// La caja de la malla en unidades de la tesela (x, z: cuadros; y: u).
    /// Con margen para lo que el shader mueve (alturas del suelo, inclinación,
    /// viento, empujón): si es justa, al girar se recortan teselas en el borde
    /// de la vista.
    /// </summary>
    public static readonly (double, double, double) BoxHalf = (2.0, 1.75, 2.0);
    public readonly bool SourceFlipped;
    public float[] _records = SharedMemory.Floats(0L);
    public float[] _bounds = SharedMemory.Floats(0L);
    public byte[] _flipped = SharedMemory.Bytes(0L);
    public readonly DartList<long> Ids = new DartList<long>();
    /// <summary>En qué casilla está cada tesela.</summary>
    public readonly DartMap<long, long> _slotOf = new DartMap<long, long>();
    /// <summary>Sube con cada cambio (para no repetir el recorte).</summary>
    public long Version = 0;
    public float[] _recordsView;
    public byte[] _flippedView;
    public int[] _seen = new int[0L];

    /// <summary>[sourceFlipped]: si la malla base trae las caras al revés.</summary>
    public GrassRingStore(bool sourceFlipped = false)
    {
        this.SourceFlipped = sourceFlipped;
    }

    public long Length
    {
        get => Ids.Length;
    }

    public long? SlotOf(long id)
    {
        return _slotOf.Get(id);
    }

    /// <summary>Los registros puestos, justos (son la misma memoria, no una copia).</summary>
    public float[] Records
    {
        get => (_recordsView ??= DartTyped.Float32ListSublistView(_records, 0L, Length * RecordFloats));
    }

    /// <summary>1 si a la tesela se le ven las caras al revés.</summary>
    public byte[] Flipped
    {
        get => (_flippedView ??= DartTyped.Uint8ListSublistView(_flipped, 0L, Length));
    }

    /// <summary>Las cajas en el mundo: 6 floats por tesela (mín. y máx.).</summary>
    public float[] Bounds
    {
        get => _bounds;
    }

    /// <summary>
    /// Los registros y las caras con el lugar de sobra, como están en la
    /// memoria que lee el ayudante (`GrassAhead`).
    /// </summary>
    public float[] AllRecords
    {
        get => _records;
    }

    public byte[] AllFlipped
    {
        get => _flipped;
    }

    public void _resized()
    {
        _recordsView = null;
        _flippedView = null;
        Version++;
    }

    public void _grow()
    {
        if (Length * RecordFloats < _records.Length)
        {
            return;
        }
        long n = (Length == 0) ? 256L : Length * 2;
        var o1_ = SharedMemory.Floats(n * RecordFloats);
        o1_.SetAll(0L, _records);
        _records = o1_;
        var o2_ = SharedMemory.Floats(n * 6);
        o2_.SetAll(0L, _bounds);
        _bounds = o2_;
        var o3_ = SharedMemory.Bytes(n);
        o3_.SetAll(0L, _flipped);
        _flipped = o3_;
    }

    /// <summary>
    /// Pone la tesela [id] ([data] de [buildGrassTile]) con la matriz
    /// [transform] (16 floats, por columnas).
    /// </summary>
    public void Add(long id, float[] data, DartList<double> transform)
    {
        _grow();
        long slot = Length;
        Ids.Add(id);
        _slotOf[id] = slot;
        long o = slot * RecordFloats;
        var o4_ = _records;
        o4_[o + 16] = (float)((double)data[28]);
        o4_[o + 17] = (float)((double)data[29]);
        o4_[o + 18] = (float)((double)data[30]);
        o4_[o + 19] = (float)(1.0);
        o4_.SetRange(o + 20, o + 32, data, 16L);
        _write(slot, transform);
        _resized();
    }

    /// <summary>Cambia solo la matriz de la tesela [id], si está.</summary>
    public void SetTransform(long id, DartList<double> transform)
    {
        long? slot = _slotOf.Get(id);
        if (slot is null)
        {
            return;
        }
        _write(slot.Value, transform);
        Version++;
    }

    public void _write(long slot, DartList<double> m)
    {
        _records.SetRange(slot * RecordFloats, slot * RecordFloats + 16, m);
        var (cx, cy, cz) = BoxCenter;
        var (hx, hy, hz) = BoxHalf;
        long b = slot * 6;
        for (long r = 0; r < 3; r++)
        {
            double x = m[r];
            double y = m[4 + r];
            double z = m[8 + r];
            double c = x * cx + y * cy + z * cz + m[12 + r];
            double h = System.Math.Abs(x) * hx + System.Math.Abs(y) * hy + System.Math.Abs(z) * hz;
            _bounds[b + r] = (float)(c - h);
            _bounds[b + 3 + r] = (float)(c + h);
        }
        double det = m[0] * (m[5] * m[10] - m[6] * m[9]) - m[4] * (m[1] * m[10] - m[2] * m[9]) + m[8] * (m[1] * m[6] - m[2] * m[5]);
        _flipped[slot] = (byte)((SourceFlipped != (det < 0L)) ? 1L : 0L);
    }

    /// <summary>Quita la tesela [id]: la última pasa a su casilla.</summary>
    public void Remove(long id)
    {
        long? slot = _slotOf.RemoveOrNull(id);
        if (slot is null)
        {
            return;
        }
        long last = Length - 1;
        if (slot.Value != last)
        {
            _records.SetRange(slot.Value * RecordFloats, (slot.Value + 1) * RecordFloats, _records, last * RecordFloats);
            _bounds.SetRange(slot.Value * 6, (slot.Value + 1) * 6, _bounds, last * 6);
            _flipped[slot.Value] = (byte)((long)_flipped[last]);
            long moved = Ids[last];
            Ids[slot.Value] = moved;
            _slotOf[moved] = slot.Value;
        }
        Ids.RemoveLast();
        _resized();
    }

    /// <summary>
    /// Junta en [out] las casillas que no quedan del todo detrás de algún
    /// plano ([planes]: normal y constante de cada uno, 4 números).
    /// </summary>
    public void Visible(double[] planes, DartList<long> @out)
    {
        if (_seen.Length < Length)
        {
            _seen = new int[Length * 2];
        }
        long n = Cut(_bounds, Length, planes, _seen);
        @out.Clear();
        for (long i = 0; i < n; i++)
        {
            @out.Add((long)_seen[i]);
        }
    }

    /// <summary>La cuenta de [visible] sobre [n] cajas; devuelve cuántas puso en [out].</summary>
    public static long Cut(float[] b, long n, double[] planes, int[] @out)
    {
        long p = planes.Length;
        long seen = 0;
        for (long i = 0; i < n; i++)
        {
            long o = i * 6;
            bool inside = true;
            for (long k = 0; k < p; k += 4L)
            {
                double x = planes[k];
                double y = planes[k + 1];
                double z = planes[k + 2];
                if (x * (double)b[(x < 0L) ? o : o + 3] + y * (double)b[(y < 0L) ? o + 1 : o + 4] + z * (double)b[(z < 0L) ? o + 2 : o + 5] + planes[k + 3] < 0L)
                {
                    inside = false;
                    break;
                }
            }
            if (inside)
            {
                @out[seen++] = (int)(i);
            }
        }
        return seen;
    }
}
