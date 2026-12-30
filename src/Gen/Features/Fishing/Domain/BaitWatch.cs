// Traducido de features/fishing/domain/bait_watch.dart.
#nullable disable
namespace Worldloom.Features.Fishing.Domain;


/// <summary>Lo que pasa en el corcho en un paso de [BaitWatch].</summary>
public sealed partial class BaitEvent : DartEnum
{
    public static readonly BaitEvent None = new("none", 0);
    public static readonly BaitEvent Nibble = new("nibble", 1);
    public static readonly BaitEvent Bite = new("bite", 2);

    public static readonly DartList<BaitEvent> Values = DartList<BaitEvent>.Unmodifiable(new BaitEvent[] { None, Nibble, Bite });

    private BaitEvent(string enumName, long enumIndex) : base(enumName, enumIndex) { }
}

/// <summary>Hacia dónde nada un pez que mira el corcho, y a qué velocidad (u/s).</summary>
public partial class BaitGoal
{
    public readonly Vector3 At = new Vector3(default(Vector3.CtorZero));
    public double Speed = 0.0;
    /// <summary>Sube cerca de la superficie (va al corcho): se lee desde la orilla.</summary>
    public bool Rise = false;
}

public partial class Watcher
{
    public double NoticeIn;
    public bool Interested = false;
    public readonly double Ring;
    public readonly double Side;
    public readonly BaitGoal Goal = new BaitGoal();

    public Watcher(double noticeIn, double ring, double side)
    {
        this.NoticeIn = noticeIn;
        this.Ring = ring;
        this.Side = side;
    }
}

public partial class Flee
{
    public readonly double Until;
    public readonly BaitGoal Goal = new BaitGoal();

    public Flee(double until)
    {
        this.Until = until;
    }
}

/// <summary>
/// Los peces que se ven y el corcho (`pesca_y_cocina.md` §4.2.15): los que
/// están a ≤ [range] u lo notan (o no), se acercan y el primero que llega
/// hace 0–3 señuelos y pica. Sin peces cerca no pica nada. Puro: la vista
/// le pasa los peces a la vista y lee [goalOf] para moverlos.
/// </summary>
public partial class BaitWatch
{
    /// <summary>Hasta dónde lo ven (u, en el plano del agua).</summary>
    public const double Range = 4.0;
    /// <summary>Lo notan tras [noticeBase] + [noticePerU]·distancia + 0..[noticeRand] s.</summary>
    public const double NoticeBase = 0.4;
    /// <summary>Lo notan tras [noticeBase] + [noticePerU]·distancia + 0..[noticeRand] s.</summary>
    public const double NoticePerU = 0.5;
    /// <summary>Lo notan tras [noticeBase] + [noticePerU]·distancia + 0..[noticeRand] s.</summary>
    public const double NoticeRand = 1.5;
    /// <summary>Parte que no se interesa; lo vuelven a pensar a los [rethinkSec] s.</summary>
    public const double IgnoreChance = 0.25;
    /// <summary>Parte que no se interesa; lo vuelven a pensar a los [rethinkSec] s.</summary>
    public const double RethinkSec = 4.0;
    /// <summary>Velocidad al ir al corcho (u/s) y a qué distancia ya «llegó».</summary>
    public const double SwimSpeed = 0.45;
    /// <summary>Velocidad al ir al corcho (u/s) y a qué distancia ya «llegó».</summary>
    public const double Arrive = 0.35;
    /// <summary>Los que esperan su turno rondan a esta distancia del corcho (u).</summary>
    public const double RingMin = 0.6;
    /// <summary>Los que esperan su turno rondan a esta distancia del corcho (u).</summary>
    public const double RingMax = 1.2;
    /// <summary>
    /// Señuelos antes de picar (0..[nibblesMax]), cada [nibbleMin]..
    /// [nibbleMax] s.
    /// </summary>
    public const long NibblesMax = 3;
    /// <summary>
    /// Señuelos antes de picar (0..[nibblesMax]), cada [nibbleMin]..
    /// [nibbleMax] s.
    /// </summary>
    public const double NibbleMin = 0.6;
    /// <summary>
    /// Señuelos antes de picar (0..[nibblesMax]), cada [nibbleMin]..
    /// [nibbleMax] s.
    /// </summary>
    public const double NibbleMax = 1.6;
    /// <summary>Sin que ninguno lo note en este tiempo, se avisa (s).</summary>
    public const double QuietSec = 12.0;
    /// <summary>
    /// Un pez perdido huye [fleeDist] u a [fleeSpeed] u/s durante [fleeSec]
    /// s y no vuelve a picar en [spookSec] s.
    /// </summary>
    public const double FleeDist = 2.0;
    /// <summary>
    /// Un pez perdido huye [fleeDist] u a [fleeSpeed] u/s durante [fleeSec]
    /// s y no vuelve a picar en [spookSec] s.
    /// </summary>
    public const double FleeSpeed = 1.2;
    /// <summary>
    /// Un pez perdido huye [fleeDist] u a [fleeSpeed] u/s durante [fleeSec]
    /// s y no vuelve a picar en [spookSec] s.
    /// </summary>
    public const double FleeSec = 2.0;
    /// <summary>
    /// Un pez perdido huye [fleeDist] u a [fleeSpeed] u/s durante [fleeSec]
    /// s y no vuelve a picar en [spookSec] s.
    /// </summary>
    public const double SpookSec = 30.0;
    public readonly System.Func<double> _rand;
    public readonly DartMap<long, Watcher> _watch = new DartMap<long, Watcher>();
    public readonly DartMap<long, Flee> _flee = new DartMap<long, Flee>();
    public readonly DartMap<long, double> _spooked = new DartMap<long, double>();
    public readonly Vector3 _bait = new Vector3(default(Vector3.CtorZero));
    public readonly Vector3 _up = new Vector3(default(Vector3.CtorZero));
    public readonly Vector3 _tmp = new Vector3(default(Vector3.CtorZero));
    public bool _active = false;
    public double _clock = 0.0;
    /// <summary>Segundos desde que cayó el corcho.</summary>
    public double Time = 0.0;
    /// <summary>Alguno lo notó en este lance.</summary>
    public bool NoticedAny = false;
    /// <summary>El pez que va (o está) en el corcho: el que pica.</summary>
    public long? Biter;
    /// <summary>Ya picó (espera que la vista clave o lo pierda).</summary>
    public bool Bitten = false;
    public bool _arrived = false;
    public long _nibblesLeft = 0;
    public double _nextIn = 0.0;

    public BaitWatch(System.Func<double> _rand)
    {
        this._rand = _rand;
    }

    /// <summary>Mirando un corcho en el agua.</summary>
    public bool Active
    {
        get => _active;
    }

    /// <summary>Nadie lo notó en [quietSec] s.</summary>
    public bool Quiet
    {
        get => _active && (!NoticedAny) && Time >= QuietSec;
    }

    /// <summary>Empieza a mirar el corcho en [bait] (un punto de la superficie).</summary>
    public void Start(Vector3 bait)
    {
        _active = true;
        _bait.SetFrom(bait);
        var o1_ = _up;
        o1_.SetFrom(bait);
        o1_.Normalize();
        Time = 0.0;
        NoticedAny = false;
        Biter = null;
        Bitten = false;
        _arrived = false;
        _watch.Clear();
    }

    /// <summary>Ya no hay corcho: todos vuelven a lo suyo (los que huyen siguen).</summary>
    public void Stop()
    {
        _active = false;
        Biter = null;
        Bitten = false;
        _arrived = false;
        _watch.Clear();
    }

    /// <summary>El pez [id] en [from] se perdió: huye y no pica por [spookSec] s.</summary>
    public void Spook(long id, Vector3 from)
    {
        _watch.Remove(id);
        if (Biter == id)
        {
            Biter = null;
            Bitten = false;
            _arrived = false;
        }
        _spooked[id] = _clock + SpookSec;
        var f = _flee[id] = new Flee(_clock + FleeSec);
        _flatFrom(from, _bait, _tmp);
        if (_tmp.Length2 < 1e-8)
        {
            _anyTangent(from.Normalized(), _tmp);
        }
        _tmp.Normalize();
        var o2_ = f.Goal;
        o2_.At.SetFrom(from);
        o2_.At.AddScaled(_tmp, FleeDist);
        o2_.Speed = FleeSpeed;
    }

    /// <summary>Puede picar ahora (no se asustó hace poco).</summary>
    public bool Calm(long id)
    {
        return (_spooked.Get(id) ?? (-1.0)) <= _clock;
    }

    /// <summary>Hacia dónde nada [id] ahora, o null (anda a lo suyo).</summary>
    public BaitGoal GoalOf(long id)
    {
        var f = _flee[id];
        if (f is not null)
        {
            return f.Goal;
        }
        var w = _watch[id];
        if ((w is null) || (!w.Interested))
        {
            return null;
        }
        return w.Goal;
    }

    /// <summary>Avanza [dt] s con los peces a la vista [fish].</summary>
    public BaitEvent Step(double dt, DartList<(long Id, Vector3 Position)> fish)
    {
        _clock += dt;
        _flee.RemoveWhere((long _1, Flee f) => f.Until <= _clock);
        _spooked.RemoveWhere((long _1, double u) => u <= _clock);
        if (!_active)
        {
            return BaitEvent.None;
        }
        Time += dt;
        if (Bitten)
        {
            return BaitEvent.None;
        }
        // El que iba se fue (lejos, comido o escondido): sigue el próximo.
        if ((Biter is not null) && (!fish.Any(((long Id, Vector3 Position) f) => f.Id == Biter)))
        {
            _watch.Remove(Biter);
            Biter = null;
            _arrived = false;
        }
        foreach ((long Id, Vector3 Position) f in fish)
        {
            if (_flee.ContainsKey(f.Id) || (!Calm(f.Id)))
            {
                continue;
            }
            _flatFrom(f.Position, _bait, _tmp);
            double d = _tmp.Length;
            var w = _watch[f.Id];
            if (w is null)
            {
                if (d > Range)
                {
                    continue;
                }
                w = _watch[f.Id] = new Watcher(NoticeBase + NoticePerU * d + NoticeRand * _rand(), RingMin + (RingMax - RingMin) * _rand(), (_rand() < 0.5) ? -1.0 : 1.0);
            }
            if (!w.Interested)
            {
                // Solo cuenta mientras está cerca.
                if (d > Range)
                {
                    continue;
                }
                w.NoticeIn -= dt;
                if (w.NoticeIn > 0L)
                {
                    continue;
                }
                if (_rand() < IgnoreChance)
                {
                    w.NoticeIn = RethinkSec;
                    continue;
                }
                w.Interested = true;
                NoticedAny = true;
            }
            // El primero que llega es el que pica; los demás rondan.
            if ((Biter is null) && d <= Arrive)
            {
                Biter = f.Id;
            }
            var g = w.Goal;
            if ((Biter is null) || (Biter == f.Id))
            {
                g.At.SetFrom(_bait);
                g.Speed = SwimSpeed;
                g.Rise = true;
            }
            else
            {
                // Un punto del anillo de espera, de su lado, que gira despacio.
                if (_tmp.Length2 < 1e-8)
                {
                    _anyTangent(_up, _tmp);
                }
                _tmp.Normalize();
                var side = _tmp.Cross(_up);
                side.Scale(0.35 * w.Side);
                g.At.SetFrom(_bait);
                g.At.AddScaled(_tmp, w.Ring);
                g.At.Add(side);
                g.Speed = SwimSpeed * 0.6;
                g.Rise = false;
            }
        }
        long? b = Biter;
        if (b is null)
        {
            return BaitEvent.None;
        }
        if (!_arrived)
        {
            _arrived = true;
            _nibblesLeft = D.Clamp(D.Floor((_rand() * (NibblesMax + 1))), 0L, NibblesMax);
            _nextIn = NibbleMin + (NibbleMax - NibbleMin) * _rand();
            return BaitEvent.None;
        }
        _nextIn -= dt;
        if (_nextIn > 0L)
        {
            return BaitEvent.None;
        }
        if (_nibblesLeft > 0)
        {
            _nibblesLeft--;
            _nextIn = NibbleMin + (NibbleMax - NibbleMin) * _rand();
            return BaitEvent.Nibble;
        }
        Bitten = true;
        return BaitEvent.Bite;
    }

    /// <summary>[p] − [bait] en el plano del agua (sin lo de arriba).</summary>
    public void _flatFrom(Vector3 p, Vector3 bait, Vector3 @out)
    {
        var o3_ = @out;
        o3_.SetFrom(p);
        o3_.Sub(bait);
        @out.AddScaled(_up, -@out.Dot(_up));
    }

    public static void _anyTangent(Vector3 up, Vector3 @out)
    {
        up.CrossInto((System.Math.Abs(up.X) < 0.9) ? Vector3.Create(1.0, 0.0, 0.0) : Vector3.Create(0.0, 0.0, 1.0), @out);
        if (@out.Length2 < 1e-12)
        {
            @out.SetValues(1.0, 0.0, 0.0);
        }
        @out.Normalize();
    }

    /// <summary>Para las pruebas: cuántos lo están mirando.</summary>
    public long Watching
    {
        get => _watch.Values.Where((Watcher w) => w.Interested).Length;
    }

    /// <summary>Para las pruebas: tiempo propio.</summary>
    public double Clock
    {
        get => _clock;
    }
}
