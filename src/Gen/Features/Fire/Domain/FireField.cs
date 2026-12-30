// Traducido de features/fire/domain/fire_field.dart.
#nullable disable
namespace Worldloom.Features.Fire.Domain;


/// <summary>Qué arde en una celda (`fuego.md` §1).</summary>
public sealed partial class FireFuel : DartEnum
{
    /// <summary>Nada: agua, arena, roca, nieve, pantano o construcciones.</summary>
    public static readonly FireFuel None = new("none", 0);
    /// <summary>Pasto verde: arde poco y se propaga corto.</summary>
    public static readonly FireFuel Grass = new("grass", 1);
    /// <summary>Pasto seco: arde fuerte y se propaga mucho.</summary>
    public static readonly FireFuel DryGrass = new("dryGrass", 2);
    /// <summary>Un árbol (madera y hojas): arde largo y alto.</summary>
    public static readonly FireFuel Tree = new("tree", 3);

    public static readonly DartList<FireFuel> Values = DartList<FireFuel>.Unmodifiable(new FireFuel[] { None, Grass, DryGrass, Tree });

    private FireFuel(string enumName, long enumIndex) : base(enumName, enumIndex) { }

    /// <summary>Cuánto arde (s, sin lluvia).</summary>
    public double BurnTime
    {
        get => ((double)(this switch
        {
            var c1_ when c1_ == None => 0.0,
            var c2_ when c2_ == Grass => 3.0,
            var c3_ when c3_ == DryGrass => 6.0,
            var c4_ when c4_ == Tree => 14.0,
        }));
    }

    /// <summary>Probabilidad de prender cada vecino en cada paso (sin lluvia).</summary>
    public double Spread
    {
        get => ((double)(this switch
        {
            var c5_ when c5_ == None => 0.0,
            var c6_ when c6_ == Grass => 0.015,
            var c7_ when c7_ == DryGrass => 0.10,
            var c8_ when c8_ == Tree => 0.06,
        }));
    }
}

/// <summary>Una celda que arde.</summary>
public partial class FireCell
{
    /// <summary>La celda en la rejilla ([FireField.keyOf]).</summary>
    public readonly long Key;
    /// <summary>El punto del suelo donde arde.</summary>
    public readonly Vector3 Center;
    public readonly FireFuel Fuel;
    /// <summary>Lo que le falta por arder (s, sin lluvia).</summary>
    public double Left;
    /// <summary>
    /// Cuántas celdas de pasto verde seguidas lleva la cadena (§1): con
    /// [FireField.grassHops] ya no prende más pasto verde.
    /// </summary>
    public readonly long Hops;

    public FireCell(long key, Vector3 center, FireFuel fuel, double left, long hops)
    {
        this.Key = key;
        this.Center = center;
        this.Fuel = fuel;
        this.Left = left;
        this.Hops = hops;
    }

    /// <summary>1 recién prendida, 0 apagándose.</summary>
    public double Strength
    {
        get => D.Clamp((double)(Left / Fuel.BurnTime), 0.0, 1.0);
    }
}

/// <summary>
/// El fuego que se propaga por celdas del suelo (`fuego.md` §2). Dart
/// puro, a paso fijo y determinista: el dado es un hash de la semilla, la
/// celda, el paso y la dirección.
/// </summary>
public partial class FireField
{
    /// <summary>Radio de la llama de la antorcha como fuente de fuego (u, §5).</summary>
    public const double TorchRadius = 0.25;
    /// <summary>Lado de la celda (u), paso fijo (s), topes y recuperación (s).</summary>
    public const double Cell = 0.8;
    /// <summary>Lado de la celda (u), paso fijo (s), topes y recuperación (s).</summary>
    public const double Tick = 0.25;
    /// <summary>Lado de la celda (u), paso fijo (s), topes y recuperación (s).</summary>
    public const long MaxActive = 96;
    /// <summary>Lado de la celda (u), paso fijo (s), topes y recuperación (s).</summary>
    public const long MaxBurned = 512;
    /// <summary>Lado de la celda (u), paso fijo (s), topes y recuperación (s).</summary>
    public const double Recover = 240.0;
    /// <summary>Lado de la celda (u), paso fijo (s), topes y recuperación (s).</summary>
    public const long MaxFuelCache = 4096;
    /// <summary>Lado de la celda (u), paso fijo (s), topes y recuperación (s).</summary>
    public const long GrassHops = 3;
    /// <summary>Con esta lluvia una flecha encendida se apaga al caer.</summary>
    public const double RainDouses = 0.6;
    public readonly long Seed;
    /// <summary>Qué arde en ese punto del suelo (lo dice el mundo).</summary>
    public readonly System.Func<Vector3, FireFuel> FuelAt;
    /// <summary>[p] llevado al suelo (por la vertical del planeta).</summary>
    public readonly System.Func<Vector3, Vector3> ToGround;
    /// <summary>Pasos dados desde que nació el campo.</summary>
    public long Step = 0;
    /// <summary>
    /// Sigue a otro (el invitado del coop, §6): no propaga ni apaga por su
    /// cuenta; solo aplica los cambios del anfitrión ([applyEvents]) y deja
    /// correr el reloj.
    /// </summary>
    public bool Follower = false;
    /// <summary>
    /// Lo que cambió desde el último [takeEvents] (el anfitrión lo manda):
    /// `[0, clave, x, y, z, combustible, resto, saltos]` cuando prende una
    /// celda y `[1, clave, paso]` cuando se apaga.
    /// </summary>
    public readonly DartList<DartList<double>> _events = new DartList<DartList<double>>();
    public double _acc = 0.0;
    /// <summary>Las celdas que arden, por clave.</summary>
    public readonly DartMap<long, FireCell> Burning = new DartMap<long, FireCell>();
    /// <summary>Las quemadas, en el orden en que se apagaron.</summary>
    public readonly DartMap<long, (long At, Vector3 Center)> Burned = new DartMap<long, (long At, Vector3 Center)>();
    public readonly DartMap<long, FireFuel> _fuel = new DartMap<long, FireFuel>();
    public readonly DartList<(Vector3, long, FireFuel)> _new = new DartList<(Vector3, long, FireFuel)>();
    public readonly DartList<long> _out = new DartList<long>();

    public FireField(long seed, System.Func<Vector3, FireFuel> fuelAt, System.Func<Vector3, Vector3> toGround)
    {
        this.Seed = seed;
        this.FuelAt = fuelAt;
        this.ToGround = toGround;
    }

    /// <summary>
    /// Los árboles que terminaron de arder en los eventos [events] (§7.1):
    /// las celdas de árbol que prenden se anotan en [tracked] (clave →
    /// centro) y, al apagarse, se devuelve su centro.
    /// </summary>
    public static DartList<Vector3> TreesBurnt(DartList<DartList<double>> events, DartMap<long, Vector3> tracked)
    {
        DartList<Vector3> @out = new DartList<Vector3>();
        foreach (var e in events)
        {
            if (e.Length < 2)
            {
                continue;
            }
            long key = D.ToInt(e[1]);
            if ((e[0] == 0) && e.Length >= 6 && (e[5] == FireFuel.Tree.Index))
            {
                tracked[key] = Vector3.Create(e[2], e[3], e[4]);
            }
            else if (e[0] == 1)
            {
                var c = tracked.Remove(key);
                if (c is not null)
                {
                    @out.Add(c);
                }
            }
        }
        // Sin crecer sin tope si se pierden eventos.
        if (tracked.Length > MaxActive * 2)
        {
            tracked.Clear();
        }
        return @out;
    }

    /// <summary>Los cambios acumulados, y los olvida.</summary>
    public DartList<DartList<double>> TakeEvents()
    {
        var @out = DartList<DartList<double>>.Of(_events);
        _events.Clear();
        return @out;
    }

    /// <summary>Aplica los cambios del anfitrión, que iba en el paso [hostStep].</summary>
    public void ApplyEvents(DartList<object> events, long hostStep)
    {
        foreach (var e in events.Cast<DartList<object>>())
        {
            long key = D.ToInt((D.Num(e[1])));
            if (D.ToInt((D.Num(e[0]))) == 0)
            {
                Burned.RemoveOrNull(key);
                Burning[key] = new FireCell(key, Vector3.Create((D.Num(e[2])), (D.Num(e[3])), (D.Num(e[4]))), FireFuel.Values[D.ToInt((D.Num(e[5])))], (D.Num(e[6])), D.ToInt((D.Num(e[7]))));
            }
            else
            {
                var c = Burning.Remove(key);
                if (c is not null)
                {
                    Burned[key] = (At: D.ToInt((D.Num(e[2]))), Center: c.Center);
                }
            }
        }
        if (hostStep > Step)
        {
            Step = hostStep;
            _acc = 0.0;
        }
        _forget();
    }

    public bool Active
    {
        get => Burning.IsNotEmpty;
    }

    /// <summary>La celda del punto [p] (ya en el suelo) en la rejilla de [cell] u.</summary>
    public static long KeyOf(Vector3 p)
    {
        long q(double v)
        {
            return (D.Floor((v / Cell)) + 32768) & 0xffff;
        }
        return ((D.Shl(q(p.X), 32)) | (D.Shl(q(p.Y), 16))) | q(p.Z);
    }

    /// <summary>
    /// Prende el suelo bajo [p]. false si no hay qué arda, ya arde, está
    /// quemado, llueve fuerte o se llegó a [maxActive].
    /// </summary>
    public bool Ignite(Vector3 p, double rain = 0.0)
    {
        if (rain >= RainDouses)
        {
            return false;
        }
        var g = ToGround(p);
        return _light(KeyOf(g), g, 0L);
    }

    public bool _light(long key, Vector3 ground, long fromHops, FireFuel from = null)
    {
        if (Burning.Length >= MaxActive || Burning.ContainsKey(key))
        {
            return false;
        }
        (long At, Vector3 Center)? b = Burned.Get(key);
        if (b is not null)
        {
            if ((Step - b.Value.At) * Tick < Recover)
            {
                return false;
            }
            Burned.RemoveOrNull(key);
        }
        var fuel = _fuelOf(key, ground);
        if (fuel == FireFuel.None)
        {
            return false;
        }
        long hops = 0;
        if (fuel == FireFuel.Grass)
        {
            hops = (from == FireFuel.Grass) ? fromHops + 1 : ((from is null) ? 0L : 1L);
            if (hops > GrassHops)
            {
                return false;
            }
        }
        var c = Burning[key] = new FireCell(key, ground.Clone(), fuel, fuel.BurnTime, hops);
        _events.Add(DartList<double>.Of(new double[] { 0L, key, c.Center.X, c.Center.Y, c.Center.Z, fuel.Index, c.Left, hops }));
        return true;
    }

    public FireFuel _fuelOf(long key, Vector3 ground)
    {
        var known = _fuel[key];
        if (known is not null)
        {
            return known;
        }
        if (_fuel.Length >= MaxFuelCache)
        {
            _fuel.Clear();
        }
        return _fuel[key] = FuelAt(ground);
    }

    /// <summary>Avanza [dt] con la lluvia [rain] (0–1) del lugar.</summary>
    public void Update(double dt, double rain = 0.0)
    {
        if (Follower)
        {
            // Solo el reloj y el consumirse a la vista; apaga el anfitrión.
            _acc += dt;
            long n = D.Floor((_acc / Tick));
            _acc -= n * Tick;
            if (n > 0)
            {
                Step += n;
                foreach (var c in Burning.Values)
                {
                    c.Left = System.Math.Max(0.05, c.Left - n * Tick);
                }
                _forget();
            }
            return;
        }
        if (Burning.IsEmpty)
        {
            // Sin fuego, el reloj sigue (lo quemado se recupera igual).
            _acc += dt;
            long n = D.Floor((_acc / Tick));
            Step += n;
            _acc -= n * Tick;
            if (n > 0)
            {
                _forget();
            }
            return;
        }
        _acc += dt;
        while (_acc >= Tick)
        {
            _acc -= Tick;
            _tick(D.Clamp((double)rain, 0.0, 1.0));
        }
    }

    public void _tick(double rain)
    {
        Step++;
        double burnRate = 1L / System.Math.Max(0.3, 1L - 0.7 * rain);
        _new.Clear();
        _out.Clear();
        foreach (var c in Burning.Values)
        {
            c.Left -= Tick * burnRate;
            // La lluvia frena la propagación; fuerte (≥ 0,5), la para.
            double p = c.Fuel.Spread * System.Math.Max(0.0, 1L - 2L * rain);
            for (long d = 0; d < 8; d++)
            {
                if (_roll(c.Key, d) >= p)
                {
                    continue;
                }
                var n = _neighbor(c.Center, d);
                _new.Add((n, c.Hops, c.Fuel));
            }
            if (c.Left <= 0L)
            {
                _out.Add(c.Key);
            }
        }
        foreach (long k in _out)
        {
            var c = Burning.Remove(k);
            Burned[k] = (At: Step, Center: c.Center);
            _events.Add(DartList<double>.Of(new double[] { 1L, k, Step }));
        }
        foreach (var it9_ in _new)
        {
            var n = it9_.Item1;
            long hops = it9_.Item2;
            var from = it9_.Item3;
            long k = KeyOf(n);
            _light(k, n, hops, from: from);
        }
        _forget();
    }

    public void _forget()
    {
        while (Burned.Length > MaxBurned)
        {
            Burned.RemoveOrNull(D.L(Burned.Keys.First));
        }
        DartList<long> old = new DartList<long>();
        foreach (var e in Burned.Entries)
        {
            if ((Step - (((long At, Vector3 Center))(object)e.Value).At) * Tick < Recover)
            {
                break;
            }
            old.Add(D.L(e.Key));
        }
        old.ForEach(((a0) => Burned.Remove(a0)));
    }

    /// <summary>
    /// La celda vecina en la dirección [d] (0–7, cada 45°) del plano
    /// tangente, llevada al suelo.
    /// </summary>
    public Vector3 _neighbor(Vector3 center, long d)
    {
        var up = center.Normalized();
        Vector3 @ref = (System.Math.Abs(up.Y) < 0.9) ? Vector3.Create(0.0, 1.0, 0.0) : Vector3.Create(1.0, 0.0, 0.0);
        var e = @ref.Cross(up);
        e.Normalize();
        var n = up.Cross(e);
        double a = (d * System.Math.PI) / 4L;
        return ToGround(center + (((e * System.Math.Cos(a)) + (n * System.Math.Sin(a))) * (Cell * (D.IsOdd(d) ? (double)(1.42) : (double)(1L)))));
    }

    /// <summary>El dado (0–1) de la celda [key] en este paso y dirección [d].</summary>
    public double _roll(long key, long d)
    {
        long h = (((Seed * 0x9E3779B1L) ^ key) ^ (Step * 0x85EBCA77L)) ^ (d * 0xC2B2AE3DL);
        h = (h ^ (D.Shr(h, 31))) * 0x7FEB352D;
        h = (h ^ (D.Shr(h, 29))) * 0x846CA68BL;
        h ^= D.Shr(h, 32);
        return (double)(h & 0xffffff) / 0x1000000;
    }

    /// <summary>Cuánto se recuperó lo quemado en [key] (0 recién quemado, 1 listo).</summary>
    public double Recovered((long At, Vector3 Center) b)
    {
        return D.Clamp((double)(((Step - b.At) * Tick) / Recover), 0.0, 1.0);
    }

    /// <summary>Las fuentes que prenden flechas: centro y radio (§5).</summary>
    public IEnumerable<(Vector3 Center, double Radius)> Sources
    {
        get
        {
            foreach (var c in Burning.Values)
            {
                yield return (Center: c.Center, Radius: 0.5);
            }
        }
    }

    public DartMap<string, object> ToJson()
    {
        return new DartMap<string, object>
        {
            { "s", Step },
            { "b", D.Build(new DartList<DartList<double>>(), l10_ =>
            {
                foreach (var c in Burning.Values)
                {
                    l10_.Add(DartList<double>.Of(new double[] { c.Key, c.Center.X, c.Center.Y, c.Center.Z, c.Fuel.Index, c.Left, c.Hops }));
                }
            }) },
            { "q", D.Build(new DartList<DartList<double>>(), l11_ =>
            {
                foreach (var e in Burned.Entries)
                {
                    l11_.Add(DartList<double>.Of(new double[]
                    {
                        D.L(e.Key),
                        (((long At, Vector3 Center))(object)e.Value).Center.X,
                        (((long At, Vector3 Center))(object)e.Value).Center.Y,
                        (((long At, Vector3 Center))(object)e.Value).Center.Z,
                        (((long At, Vector3 Center))(object)e.Value).At,
                    }));
                }
            }) },
        };
    }

    /// <summary>Sin fuego ni quemado (un mundo nuevo).</summary>
    public void Reset()
    {
        Step = 0L;
        _acc = 0.0;
        Burning.Clear();
        Burned.Clear();
        _events.Clear();
    }

    public void LoadJson(DartMap<string, object> j)
    {
        Step = D.ToInt((D.Num(j["s"])));
        _acc = 0.0;
        _events.Clear();
        Burning.Clear();
        Burned.Clear();
        foreach (var r in (D.AsList<object>(j["b"])).Cast<DartList<object>>())
        {
            long key = D.ToInt((D.Num(r[0])));
            Burning[key] = new FireCell(key, Vector3.Create((D.Num(r[1])), (D.Num(r[2])), (D.Num(r[3]))), FireFuel.Values[D.ToInt((D.Num(r[4])))], (D.Num(r[5])), D.ToInt((D.Num(r[6]))));
        }
        foreach (var r in (D.AsList<object>(j["q"])).Cast<DartList<object>>())
        {
            Burned[D.ToInt((D.Num(r[0])))] = (At: D.ToInt((D.Num(r[4]))), Center: Vector3.Create((D.Num(r[1])), (D.Num(r[2])), (D.Num(r[3]))));
        }
    }
}
