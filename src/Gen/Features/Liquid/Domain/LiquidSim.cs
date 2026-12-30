// Traducido de features/liquid/domain/liquid_sim.dart.
#nullable disable
namespace Worldloom.Features.Liquid.Domain;


/// <summary>
/// Lo que la simulación del agua pregunta del terreno (`water.md` §12.1).
/// La implementa un adaptador con la semilla y los cubitos cambiados
/// (`PlanetLiquidTerrain`); las pruebas usan uno de juguete.
/// </summary>
public interface LiquidTerrain
{

    /// <summary>
    /// Si ya se puede leer lo natural de la celda [cell] y de sus vecinas
    /// (en el juego se calcula de a poco; false: la celda espera).
    /// </summary>
    bool Ready(long cell);

    /// <summary>Si la celda es sólida (roca, tierra, un cubito puesto).</summary>
    bool Solid(long cell);

    /// <summary>
    /// La última capa bajo el agua natural (mar, río, lago) de la columna
    /// [column], o null si la columna es seca.
    /// </summary>
    long? SourceTop(long column);

    /// <summary>
    /// La primera capa del agua natural de [column] (la de su lecho, con el
    /// margen de un canal): más abajo es roca o una cueva, no lago
    /// (`water.md` §22).
    /// </summary>
    long SourceBottom(long column);

    /// <summary>
    /// Si el agua que descansa sobre la celda [cell] se escurre: es la capa
    /// natural de arriba de una columna sin picar y de tierra, pasto, arena,
    /// nieve o barro (la piedra no).
    /// </summary>
    bool Soaks(long cell);
}

/// <summary>
/// El agua líquida por celdas (`water.md` §12): cada cubito de
/// [VoxelGrid] guarda un nivel entero de 1 a [full]. Las reglas son las
/// de §12.2 (baja, se reparte a los lados, se seca la película, se
/// escurre en el suelo sin picar) y se aplican a paso fijo de [hz] solo a
/// las celdas despiertas, en orden fijo: el resultado es el mismo en todas
/// las PCs y no depende de los FPS. El mar, los ríos y los lagos de la
/// semilla son fuentes infinitas (no son celdas). Dart puro.
/// </summary>
public partial class LiquidSim
{
    /// <summary>Nivel de una celda llena.</summary>
    public const long Full = 64;
    /// <summary>Pasos por segundo.</summary>
    public const long Hz = 10;
    /// <summary>Celdas por paso como mucho (las que sobran van primero al siguiente).</summary>
    public const long MaxPerTick = 1500;
    /// <summary>Celdas con agua como mucho en el mundo.</summary>
    public const long MaxCells = 60000;
    /// <summary>Desde cuánto se reparte a los lados.</summary>
    public const long SpreadFrom = 4;
    /// <summary>
    /// Un charco de esto o menos sobre suelo (sin agua encima y sin que lo
    /// llene el agua natural) se seca de a poco: 1 cada [dryEvery] pasos.
    /// Con niveles enteros el reparto se para en una loma de un nivel por
    /// celda; sin esto un balde en la piedra quedaría para siempre.
    /// </summary>
    public const long Film = 16;
    /// <summary>Pasos por nivel que se seca un charco (`water.md` §12.2).</summary>
    public const long DryEvery = 10;
    /// <summary>
    /// Lo que se escurre en el suelo natural sin picar: [soak] cada
    /// [soakEvery] pasos (de a poco: un balde en el pasto se ve unos
    /// segundos, `water.md` §12.4).
    /// </summary>
    public const long Soak = 1;
    /// <summary>
    /// Lo que se escurre en el suelo natural sin picar: [soak] cada
    /// [soakEvery] pasos (de a poco: un balde en el pasto se ve unos
    /// segundos, `water.md` §12.4).
    /// </summary>
    public const long SoakEvery = 8;
    /// <summary>Suavizado del flujo por paso y tope de la corriente (u/s).</summary>
    public const double FlowKeep = 0.7;
    /// <summary>Suavizado del flujo por paso y tope de la corriente (u/s).</summary>
    public const double MaxCurrent = 1.6;
    public readonly LiquidTerrain Terrain;
    public readonly DartMap<long, long> _level = new DartMap<long, long>();
    public readonly DartMap<long, DartSet<long>> _byChunk = new DartMap<long, DartSet<long>>();
    public DartSet<long> _awake = new DartSet<long>();
    public DartList<long> _queue = new DartList<long>();
    public long _queuePos = 0;
    public readonly FixedStep _clock = new FixedStep(hz: Hz, maxFrame: 0.5);
    public readonly DartStopwatch _watch = new DartStopwatch();
    public long _ticksDue = 0;
    /// <summary>Flujo suavizado de cada celda: (i, j) de la cara, en niveles por paso.</summary>
    public readonly DartMap<long, (double, double)> _flow = new DartMap<long, (double, double)>();
    public readonly DartMap<long, (double, double)> _flowNow = new DartMap<long, (double, double)>();
    /// <summary>
    /// Celdas «con presión» (`water.md` §12.2): llenas y empujadas desde
    /// una fuente o con agua encima; empujan lo que sobra del reparto a las
    /// vecinas (si no, un canal largo quedaría en pendiente de un nivel por
    /// celda y el agua no llegaría lejos). Guarda de qué lados vino el
    /// empujón (bits 1 &lt;&lt; k): hacia ahí no se empuja de vuelta.
    /// </summary>
    public DartMap<long, long> _pressured = new DartMap<long, long>();
    /// <summary>
    /// Celdas «con presión» (`water.md` §12.2): llenas y empujadas desde
    /// una fuente o con agua encima; empujan lo que sobra del reparto a las
    /// vecinas (si no, un canal largo quedaría en pendiente de un nivel por
    /// celda y el agua no llegaría lejos). Guarda de qué lados vino el
    /// empujón (bits 1 &lt;&lt; k): hacia ahí no se empuja de vuelta.
    /// </summary>
    public DartMap<long, long> _pressuredNext = new DartMap<long, long>();
    /// <summary>
    /// Trozos cuya agua cambió desde la última vez que se leyó
    /// [takeChanged] (para rehacer mallas y mandarlos en coop).
    /// </summary>
    public readonly DartSet<long> _changed = new DartSet<long>();
    /// <summary>Pasos completos hechos.</summary>
    public long Ticks = 0;
    /// <summary>
    /// Si una celda debe simularse ahora (cerca de algún jugador); las que
    /// no, duermen hasta que [wakeSleeping] las despierte.
    /// </summary>
    public System.Func<long, bool> IsNear;
    public readonly DartSet<long> _sleeping = new DartSet<long>();

    public LiquidSim(LiquidTerrain terrain)
    {
        this.Terrain = terrain;
    }

    /// <summary>Celdas con agua.</summary>
    public long Length
    {
        get => _level.Length;
    }

    /// <summary>Celdas despiertas (por revisar).</summary>
    public long Pending
    {
        get => _awake.Length + _queue.Length - _queuePos;
    }

    /// <summary>Pasos que tocan y todavía no empezaron.</summary>
    public long TicksDue
    {
        get => _ticksDue;
    }

    /// <summary>Si hay un paso a medio hacer (repartido en varios cuadros).</summary>
    public bool Busy
    {
        get => _queuePos < _queue.Length;
    }

    /// <summary>Si no hay nada que simular.</summary>
    public bool Settled
    {
        get => Pending == 0;
    }

    /// <summary>Trozos que tienen agua.</summary>
    public IEnumerable<long> Chunks
    {
        get => _byChunk.Keys;
    }

    /// <summary>Las celdas con agua del trozo [chunk].</summary>
    public IEnumerable<long> CellsIn(long chunk)
    {
        return _byChunk[chunk] ?? new DartSet<long>();
    }

    /// <summary>El nivel guardado de la celda (sin contar fuentes).</summary>
    public long StoredAt(long cell)
    {
        return _level.Get(cell) ?? 0;
    }

    /// <summary>El nivel de la celda: 0..[full] ([full] en una fuente natural).</summary>
    public long LevelAt(long cell)
    {
        return IsSource(cell) ? Full : (_level.Get(cell) ?? 0);
    }

    /// <summary>Si la celda está bajo el agua natural (mar, río, lago).</summary>
    public bool IsSource(long cell)
    {
        long? st = Terrain.SourceTop(VoxelGrid.ColumnOf(cell));
        if (st is null)
        {
            return false;
        }
        long l = VoxelGrid.LayerOf(cell);
        return l <= st.Value && l >= Terrain.SourceBottom(VoxelGrid.ColumnOf(cell));
    }

    /// <summary>Si el agua de la celda está cayendo (aire o agua sin llenar abajo).</summary>
    public bool Falling(long cell)
    {
        if ((_level.Get(cell) ?? 0) == 0)
        {
            return false;
        }
        long? d = Below(cell);
        if ((d is null) || Terrain.Solid(d.Value) || IsSource(d.Value))
        {
            return false;
        }
        return (_level.Get(d.Value) ?? 0) < Full;
    }

    /// <summary>El flujo suavizado (i, j de la cara; niveles por paso).</summary>
    public (double, double) FlowAt(long cell)
    {
        return _flow.Get(cell) ?? (0.0, 0.0);
    }

    /// <summary>Los trozos que cambiaron desde la última vez (y los olvida).</summary>
    public DartSet<long> TakeChanged()
    {
        var @out = DartSet<long>.Of(_changed);
        _changed.Clear();
        return @out;
    }

    /// <summary>
    /// La vecina de la misma capa hacia [k] (0: −i, 1: +i, 2: −j, 3: +j), o
    /// null al borde de la cara (cuenta como pared, `water.md` §12.2).
    /// </summary>
    public static long? SideOf(long cell, long k)
    {
        long col = VoxelGrid.ColumnOf(cell);
        long li = cell & (VoxelGrid.LayerCount - 1);
        long face = VoxelGrid.FaceOfColumn(col);
        long i = VoxelGrid.IOf(col);
        long j = VoxelGrid.JOf(col);
        switch (k)
        {
            case 0:
                i--;
                break;
            case 1:
                i++;
                break;
            case 2:
                j--;
                break;
            default:
                j++;
                break;
        }
        if (i < 0 || j < 0 || i >= VoxelGrid.Cells || j >= VoxelGrid.Cells)
        {
            return null;
        }
        return (D.Shl(VoxelGrid.ColumnKey(face, i, j), 12)) | li;
    }

    public static long? Above(long cell)
    {
        return ((cell & (VoxelGrid.LayerCount - 1)) < VoxelGrid.LayerCount - 1) ? (long?)(cell + 1) : (long?)(null);
    }

    public static long? Below(long cell)
    {
        return ((cell & (VoxelGrid.LayerCount - 1)) > 0) ? (long?)(cell - 1) : (long?)(null);
    }

    public static long ChunkOf(long cell)
    {
        return VoxelGrid.ChunkOfColumn(VoxelGrid.ColumnOf(cell));
    }

    // ── Cambiar ────────────────────────────────────────────────────────
    public void _set(long cell, long level)
    {
        long had = _level.Get(cell) ?? 0;
        if (had == level)
        {
            return;
        }
        long chunk = ChunkOf(cell);
        if (level <= 0)
        {
            _level.RemoveOrNull(cell);
            var s = _byChunk[chunk];
            if (s is not null)
            {
                s.Remove(cell);
                if (s.IsEmpty)
                {
                    _byChunk.Remove(chunk);
                }
            }
        }
        else
        {
            _level[cell] = System.Math.Min(level, Full);
            if (had == 0)
            {
                _ = (_byChunk[chunk] ??= new DartSet<long>()).Add(cell);
            }
        }
        _changed.Add(chunk);
    }

    /// <summary>
    /// Despierta la celda [cell] y sus 6 vecinas (alguien picó, puso o
    /// echó agua ahí).
    /// </summary>
    public void Wake(long cell)
    {
        _awake.Add(cell);
        long? u = Above(cell);
        long? d = Below(cell);
        if (u is not null)
        {
            _awake.Add(u.Value);
        }
        if (d is not null)
        {
            _awake.Add(d.Value);
        }
        for (long k = 0; k < 4; k++)
        {
            long? s = SideOf(cell, k);
            if (s is not null)
            {
                _awake.Add(s.Value);
            }
        }
    }

    /// <summary>
    /// Vuelve a despertar las celdas que dormían lejos (cada tanto, por si
    /// alguien se acercó).
    /// </summary>
    public void WakeSleeping()
    {
        _awake.AddAll(_sleeping);
        _sleeping.Clear();
    }

    /// <summary>
    /// Echa [amount] de agua en la celda de aire [cell]: llena primero su
    /// capa (hasta 9 celdas a la redonda) y luego hacia arriba (hasta 8
    /// capas). Devuelve lo que cupo (`water.md` §12.4).
    /// </summary>
    public long Pour(long cell, long amount)
    {
        long left = amount;
        long start = cell;
        // Si la celda quedó dentro de algo sólido, sube hasta el aire.
        for (long k = 0; k < 8 && Terrain.Solid(start); k++)
        {
            long? up = Above(start);
            if (up is null)
            {
                break;
            }
            start = up.Value;
        }
        for (long layer = 0; layer < 8 && left > 0; layer++)
        {
            if (Terrain.Solid(start))
            {
                break;
            }
            var seen = DartSet<long>.Of(new long[] { start });
            var queue = DartList<long>.Of(new long[] { start });
            // Solo por celdas de aire (las sólidas no cuentan para las 9).
            for (long q = 0; q < queue.Length && left > 0 && q < 9; q++)
            {
                long c = queue[q];
                if (IsSource(c))
                {
                    // Echar agua en el mar: se la traga.
                    left = 0L;
                    break;
                }
                long have = _level.Get(c) ?? 0;
                long put = ((have == 0) && _level.Length >= MaxCells) ? 0L : System.Math.Min(left, Full - have);
                if (put > 0)
                {
                    _set(c, have + put);
                    left -= put;
                    Wake(c);
                }
                for (long k = 0; k < 4; k++)
                {
                    long? s = SideOf(c, k);
                    if ((s is not null) && seen.Add(s.Value) && (!Terrain.Solid(s.Value)))
                    {
                        queue.Add(s.Value);
                    }
                }
            }
            long? up = Above(start);
            if (up is null)
            {
                break;
            }
            start = up.Value;
        }
        return amount - left;
    }

    /// <summary>
    /// Lo que [take] sacaría de [cell] (hasta [amount]) sin sacarlo: el
    /// aviso del balde dice antes si alcanza (`water.md` §12.4).
    /// </summary>
    public long Reachable(long cell, long amount)
    {
        var connected = _connected(cell);
        if (connected is null)
        {
            return amount;
        }
        long got = 0;
        foreach (long c in connected)
        {
            got += _level.Get(c) ?? 0;
            if (got >= amount)
            {
                return amount;
            }
        }
        return got;
    }

    /// <summary>
    /// Saca hasta [amount] de la celda [cell] y de las celdas con agua
    /// conectadas (las de más arriba primero). De una fuente natural saca
    /// todo. Devuelve lo que sacó.
    /// </summary>
    public long Take(long cell, long amount)
    {
        var queue = _connected(cell);
        if (queue is null)
        {
            return amount;
        }
        long got = 0;
        foreach (long c in queue)
        {
            if (got >= amount)
            {
                break;
            }
            long have = _level.Get(c) ?? 0;
            long t = System.Math.Min(have, amount - got);
            _set(c, have - t);
            got += t;
            Wake(c);
        }
        return got;
    }

    /// <summary>
    /// Las celdas con agua conectadas a [cell] (hasta 64), de arriba abajo;
    /// null si es una fuente natural (no se acaba).
    /// </summary>
    public DartList<long> _connected(long cell)
    {
        if (IsSource(cell))
        {
            return null;
        }
        for (long k = 0; k < 4; k++)
        {
            long? s = SideOf(cell, k);
            if (((_level.Get(cell) ?? 0) == 0) && (s is not null) && IsSource(s.Value))
            {
                return null;
            }
        }
        if ((_level.Get(cell) ?? 0) == 0)
        {
            return new DartList<long>();
        }
        // Las conectadas (hasta 64), y se vacían de arriba abajo.
        var seen = DartSet<long>.Of(new long[] { cell });
        var queue = DartList<long>.Of(new long[] { cell });
        for (long q = 0; q < queue.Length && queue.Length < 64; q++)
        {
            long c = queue[q];
            foreach (long? n in D.Build(new DartList<long?>(), l1_ =>
            {
                l1_.Add(Above(c));
                l1_.Add(Below(c));
                for (long k = 0; k < 4; k++)
                {
                    l1_.Add(SideOf(c, k));
                }
            }))
            {
                if ((n is null) || ((_level.Get(n.Value) ?? 0) == 0) || (!seen.Add(n.Value)))
                {
                    continue;
                }
                queue.Add(n.Value);
            }
        }
        queue.Sort((long a, long b) =>
        {
            long la = a & (VoxelGrid.LayerCount - 1);
            long lb = b & (VoxelGrid.LayerCount - 1);
            return (la != lb) ? D.Compare(lb, la) : D.Compare(a, b);
        });
        return queue;
    }

    /// <summary>
    /// Avanza [dt] s reales: suma los pasos que tocan y revisa como mucho
    /// [budget] celdas en este cuadro, y deja de revisar al pasar
    /// [maxMicros] µs (un paso grande se reparte en varios cuadros; el
    /// resultado es el mismo, solo se ve más lento).
    /// </summary>
    public void Update(double dt, long budget = 300, long maxMicros = 600)
    {
        _ticksDue = System.Math.Min(_ticksDue + _clock.Advance(dt), 3L);
        long left = budget;
        var o2_ = _watch;
        o2_.Reset();
        o2_.Start();
        while (left > 0)
        {
            if (((left & 31) == 0) && _watch.ElapsedMicroseconds > maxMicros)
            {
                break;
            }
            if (_queuePos >= _queue.Length)
            {
                if (_ticksDue == 0)
                {
                    break;
                }
                if (_queue.IsNotEmpty)
                {
                    _endTick();
                }
                _ticksDue--;
                _beginTick();
                if (_queue.IsEmpty)
                {
                    _endTick();
                    continue;
                }
            }
            long cell = _queue[_queuePos++];
            left--;
            _process(cell);
            if (_queuePos >= _queue.Length)
            {
                _endTick();
            }
        }
    }

    /// <summary>Corre [n] pasos completos de una vez (pruebas, cargar un mundo).</summary>
    public void RunTicks(long n)
    {
        for (long t = 0; t < n; t++)
        {
            if (_queuePos < _queue.Length)
            {
                while (_queuePos < _queue.Length)
                {
                    _process(_queue[_queuePos++]);
                }
                _endTick();
                continue;
            }
            _beginTick();
            while (_queuePos < _queue.Length)
            {
                _process(_queue[_queuePos++]);
            }
            _endTick();
        }
    }

    public void _beginTick()
    {
        // El flujo se suaviza: lo de antes pesa [flowKeep].
        _flowNow.Clear();
        _pressured = _pressuredNext;
        _pressuredNext = new DartMap<long, long>();
        // Orden fijo: capa de abajo primero y luego por columna. Se ordena
        // una clave entera (capa << 37 | columna): sin comparador, rápido.
        long[] keys = new long[_awake.Length];
        long n = 0;
        foreach (long c in _awake)
        {
            keys[n++] = (D.Shl((c & (VoxelGrid.LayerCount - 1)), 37)) | (D.Shr(c, 12));
        }
        _awake = new DartSet<long>();
        keys.Sort();
        var cells = D.Build(new DartList<long>(), l3_ =>
        {
            foreach (long k in keys)
            {
                l3_.Add((D.Shl((k & ((D.Shl(1L, 37)) - 1L)), 12)) | (D.Shr(k, 37)));
            }
        });
        System.Func<long, bool> near = IsNear;
        DartList<long> take = new DartList<long>();
        foreach (long c in cells)
        {
            if (take.Length >= MaxPerTick)
            {
                _awake.Add(c);
                continue;
            }
            if ((near is not null) && (!near(c)))
            {
                _sleeping.Add(c);
                continue;
            }
            take.Add(c);
        }
        _queue = take;
        _queuePos = 0L;
    }

    public void _endTick()
    {
        _queue = new DartList<long>();
        _queuePos = 0L;
        Ticks++;
        // Lo viejo se apaga y lo de este paso se suma (sin armar conjuntos).
        _flow.UpdateAll((long c, (double, double) f) => (f.Item1 * FlowKeep, f.Item2 * FlowKeep));
        _flowNow.ForEach((long c, (double, double) n) =>
        {
            (double, double) f = _flow.Get(c) ?? (0.0, 0.0);
            _flow[c] = (f.Item1 + n.Item1 * (1L - FlowKeep), f.Item2 + n.Item2 * (1L - FlowKeep));
        });
        _flow.RemoveWhere((long c, (double, double) f) => System.Math.Abs(f.Item1) + System.Math.Abs(f.Item2) < 0.05 || ((_level.Get(c) ?? 0) == 0));
        // Lo que sigue corriendo vuelve a mirarse aunque no cambie de nivel
        // (para que el flujo se apague solo).
        foreach (long c in _flowNow.Keys)
        {
            if ((_level.Get(c) ?? 0) > 0)
            {
                _awake.Add(c);
            }
        }
    }

    public void _addFlow(long cell, long k, long amount)
    {
        (double, double) f = _flowNow.Get(cell) ?? (0.0, 0.0);
        double a = (double)amount;
        _flowNow[cell] = (((double, double))(k switch
        {
            0 => (f.Item1 - a, f.Item2),
            1 => (f.Item1 + a, f.Item2),
            2 => (f.Item1, f.Item2 - a),
            _ => (f.Item1, f.Item2 + a),
        }));
    }

    public void _process(long c)
    {
        if (!Terrain.Ready(c))
        {
            _awake.Add(c);
            return;
        }
        long start = _level.Get(c) ?? 0;
        long a = start;
        if (Terrain.Solid(c))
        {
            // Le pusieron algo encima: el agua sube (o se pierde si está tapada).
            if (a > 0)
            {
                _set(c, 0L);
                long? u = Above(c);
                if ((u is not null) && (!Terrain.Solid(u.Value)) && (!IsSource(u.Value)))
                {
                    _set(u.Value, (_level.Get(u.Value) ?? 0) + a);
                    Wake(u.Value);
                }
                Wake(c);
            }
            return;
        }
        if (IsSource(c))
        {
            if (a > 0)
            {
                _set(c, 0L);
            }
            return;
        }
        // Al lado del agua natural (y a su altura): se llena sola.
        long layer = VoxelGrid.LayerOf(c);
        bool fed = false;
        bool moved = false;
        for (long k = 0; k < 4; k++)
        {
            long? s = SideOf(c, k);
            if (s is null)
            {
                continue;
            }
            long? st = Terrain.SourceTop(VoxelGrid.ColumnOf(s.Value));
            if ((st is not null) && layer <= st.Value && layer >= Terrain.SourceBottom(VoxelGrid.ColumnOf(s.Value)))
            {
                if ((a == 0) && _level.Length >= MaxCells)
                {
                    break;
                }
                fed = true;
                if (a < Full)
                {
                    _addFlow(c, k ^ 1, Full - a);
                    moved = true;
                }
                a = Full;
                break;
            }
        }
        if (a == 0)
        {
            if (start != 0)
            {
                _set(c, 0L);
            }
            return;
        }
        // 1. Abajo.
        long? d = Below(c);
        bool floor = (d is null) || Terrain.Solid(d.Value);
        if (!floor)
        {
            if (IsSource(d.Value))
            {
                a = 0L;
                // cae al mar o al lago: se va
            }
            else
            {
                long bd = _level.Get(d.Value) ?? 0;
                long f = System.Math.Min(a, Full - bd);
                if (f > 0)
                {
                    _set(d.Value, bd + f);
                    a -= f;
                    moved = true;
                    Wake(d.Value);
                }
            }
        }
        // 2. A los lados: se reparte con las más bajas. Con presión (llena y
        // empujada), lo que no se divide exacto va a las vecinas.
        long? up = Above(c);
        long back = _pressured.Get(c) ?? 0;
        bool push = (a == Full) && (fed || _pressured.ContainsKey(c) || ((up is not null) && (_level.Get(up.Value) ?? 0) > 0));
        if (a >= SpreadFrom)
        {
            long total = a;
            DartList<(long, long, long)> open = new DartList<(long, long, long)>();
            for (long k = 0; k < 4; k++)
            {
                long? s = SideOf(c, k);
                if ((s is null) || Terrain.Solid(s.Value) || IsSource(s.Value))
                {
                    continue;
                }
                long wn = _level.Get(s.Value) ?? 0;
                if (push && (((D.Shr(back, k)) & 1) == 1))
                {
                    // No se empuja de vuelta hacia de donde vino la presión.
                    if (wn >= a - 1)
                    {
                        continue;
                    }
                }
                else if (wn >= (push ? a : a - 1))
                {
                    continue;
                }
                if ((wn == 0) && _level.Length >= MaxCells)
                {
                    continue;
                }
                open.Add((s.Value, k, wn));
                total += wn;
            }
            if (open.IsNotEmpty)
            {
                long share = D.DivInt(total, (open.Length + 1));
                long rest = push ? D.Mod(total, (open.Length + 1)) : 0L;
                long given = 0;
                foreach (var it5_ in open)
                {
                    long s = it5_.Item1;
                    long k = it5_.Item2;
                    long wn = it5_.Item3;
                    long to = share;
                    if (rest > 0 && (((D.Shr(back, k)) & 1) == 0))
                    {
                        to++;
                        rest--;
                    }
                    if (to <= wn)
                    {
                        continue;
                    }
                    _set(s, to);
                    given += to - wn;
                    _addFlow(c, k, to - wn);
                    if (push && (to == Full))
                    {
                        _pressuredNext[s] = (_pressuredNext.Get(s) ?? 0) | (D.Shl(1L, (k ^ 1)));
                    }
                    Wake(s);
                }
                a -= given;
                if (given > 0)
                {
                    moved = true;
                }
            }
        }
        // 3. Charco: se seca de a poco (y se sigue mirando hasta que se
        // acaba, aunque no cambie en este paso).
        bool drying = false;
        if (a > 0 && floor && (!fed) && a <= Film && ((up is null) || ((_level.Get(up.Value) ?? 0) == 0)))
        {
            drying = true;
            if (_due(c, DryEvery))
            {
                a--;
            }
        }
        // 4. Se escurre en el suelo natural sin picar.
        if (a > 0 && floor && (d is not null) && Terrain.Soaks(d.Value))
        {
            drying = true;
            if (_due(c, SoakEvery))
            {
                a = System.Math.Max(0L, a - Soak);
            }
        }
        if (a != start)
        {
            _set(c, a);
        }
        // Lo que pasó agua (aunque quede igual, como la de al lado del lago
        // que da y se vuelve a llenar) se mira de nuevo el paso siguiente.
        if (moved || (a != start) || (drying && a > 0))
        {
            Wake(c);
        }
    }

    /// <summary>
    /// Si en este paso le toca a la celda [c] lo que pasa cada [every]
    /// pasos (desfasado por columna: los charcos no bajan todos a la vez;
    /// igual en todas las PCs).
    /// </summary>
    public bool _due(long c, long every)
    {
        return (D.Mod((Ticks + (D.Shr(c, 12))), every)) == 0;
    }

    /// <summary>
    /// La velocidad del agua en la celda [cell] (u/s, en el mundo; tangente
    /// al planeta) con el planeta de radio [radius]. Cero sin agua o quieta.
    /// </summary>
    public Vector3 CurrentOf(long cell, double radius)
    {
        (double, double)? f = _flow.Get(cell);
        if ((f is null) || ((_level.Get(cell) ?? 0) == 0))
        {
            return new Vector3(default(Vector3.CtorZero));
        }
        long col = VoxelGrid.ColumnOf(cell);
        long face = VoxelGrid.FaceOfColumn(col);
        double u = VoxelGrid.Edge(VoxelGrid.IOf(col)) + (VoxelGrid.CellSize / 2L);
        double v = VoxelGrid.Edge(VoxelGrid.JOf(col)) + (VoxelGrid.CellSize / 2L);
        const double h = 0.00000762939453125;
        var di = VoxelGrid.Direction(face, u + h, v) - VoxelGrid.Direction(face, u - h, v);
        var dj = VoxelGrid.Direction(face, u, v + h) - VoxelGrid.Direction(face, u, v - h);
        di.Normalize();
        dj.Normalize();
        double w = VoxelGrid.ColumnWidth(radius);
        var @out = ((di * f.Value.Item1) + (dj * f.Value.Item2)) * ((w * Hz) / Full);
        double s = @out.Length;
        if (s > MaxCurrent)
        {
            @out.Scale(MaxCurrent / s);
        }
        return @out;
    }

    /// <summary>`{"v":1,"c":[clave, nivel, …]}`, por clave (igual en todas las PCs).</summary>
    public DartMap<string, object> ToJson()
    {
        var keys = _level.Keys.ToList();
        keys.Sort();
        return new DartMap<string, object>
        {
            { "v", 1L },
            { "c", D.Build(new DartList<long?>(), l6_ =>
            {
                foreach (long k in keys)
                {
                    l6_.AddAll(DartList<long?>.Of(new long?[] { k, _level.Get(k) }));
                }
            }) },
        };
    }

    /// <summary>Carga lo guardado (reemplaza todo) y despierta cada celda.</summary>
    public void LoadJson(DartMap<string, object> j)
    {
        Clear();
        _readCells(j["c"]);
    }

    public void _readCells(object c, long? onlyChunk = default)
    {
        if (!(D.IsList(c)))
        {
            return;
        }
        for (long k = 0; k + 1 < D.AsList<object>(c).Length; k += 2L)
        {
            var key = D.AsList<object>(c)[k];
            var lv = D.AsList<object>(c)[k + 1];
            if ((!(D.IsNum(key))) || (!(D.IsNum(lv))))
            {
                continue;
            }
            long cell = D.ToInt(D.Num(key));
            if ((onlyChunk is not null) && (ChunkOf(cell) != onlyChunk.Value))
            {
                continue;
            }
            _set(cell, D.Clamp(D.ToInt(D.Num(lv)), 0L, Full));
            Wake(cell);
        }
    }

    /// <summary>Todas las celdas con agua del trozo [chunk]: `[clave, nivel, …]`.</summary>
    public DartList<long> ChunkCells(long chunk)
    {
        var keys = CellsIn(chunk).ToList();
        keys.Sort();
        return D.Build(new DartList<long>(), l7_ =>
        {
            foreach (long k in keys)
            {
                l7_.AddAll(DartList<long>.Of(new long[] { k, _level.Get(k).Value }));
            }
        });
    }

    /// <summary>
    /// Reemplaza el agua del trozo [chunk] con [cells] (lo que mandó el
    /// anfitrión).
    /// </summary>
    public void ApplyChunk(long chunk, DartList<object> cells)
    {
        foreach (long c in CellsIn(chunk).ToList())
        {
            _set(c, 0L);
            Wake(c);
        }
        _readCells(cells, chunk);
    }

    public void Clear()
    {
        _level.Clear();
        _byChunk.Clear();
        _awake.Clear();
        _sleeping.Clear();
        _queue = new DartList<long>();
        _queuePos = 0L;
        _flow.Clear();
        _flowNow.Clear();
        _pressured.Clear();
        _pressuredNext.Clear();
        _changed.Clear();
        _ticksDue = 0L;
        _clock.Reset();
    }

    /// <summary>Mensaje de un trozo (`{"k":"aguatrozo","t":trozo,"w":[…]}`).</summary>
    public DartMap<string, object> ChunkMessage(long chunk)
    {
        return new DartMap<string, object> { { "k", "aguatrozo" }, { "t", chunk }, { "w", ChunkCells(chunk) } };
    }

    /// <summary>Mensaje del balde (`{"k":"balde","c":clave,"n":±cantidad}`).</summary>
    public static DartMap<string, object> BucketMessage(long cell, long amount)
    {
        return new DartMap<string, object> { { "k", "balde" }, { "c", cell }, { "n", amount } };
    }
}
