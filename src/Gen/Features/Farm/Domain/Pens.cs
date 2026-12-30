// Traducido de features/farm/domain/pens.dart.
#nullable disable
namespace Worldloom.Features.Farm.Domain;


/// <summary>Números del corral (`granja.md` §6). Dart puro.</summary>
public static partial class PenRules
{
    /// <summary>
    /// Mitad del lado de la cerca (4×4 celdas, menos el grueso del poste),
    /// igual que la malla del corral, que se arma a la escala del modelo y
    /// se agranda ×[BaseRules.scale] (`construccion.md` §3.1): 1,35 u.
    /// </summary>
    public const double Half = 1.3475000000000001;
    /// <summary>Hasta dónde pasean adentro (a ≥ 0,15 u de la cerca).</summary>
    public const double Roam = 1.1975000000000002;
    /// <summary>
    /// Lo que se mantiene F para faenar (s, `fauna_por_planeta.md` §3) y a
    /// cuánto del animal.
    /// </summary>
    public const double ButcherSec = 1.2;
    /// <summary>
    /// Lo que se mantiene F para faenar (s, `fauna_por_planeta.md` §3) y a
    /// cuánto del animal.
    /// </summary>
    public const double ButcherReach = 1.2;
    /// <summary>Animales por corral (adultos y crías) y corrales por base.</summary>
    public const long Capacity = 8;
    public const long PerBase = 4;
    /// <summary>
    /// Se suelta o se encierra a ≤ esta distancia del centro del corral
    /// (adentro, o justo en la tranquera).
    /// </summary>
    public const double EnterReach = 1.5975000000000001;

    /// <summary>
    /// El punto local (x, z) del corral [pen] (sin giro) que corresponde al
    /// punto (x, z) de la grilla de su base.
    /// </summary>
    public static (double X, double Z) ToPen(PieceRecord pen, double x, double z)
    {
        double dx = x - pen.X;
        double dz = z - pen.Z;
        double c = System.Math.Cos(pen.Yaw);
        double s = System.Math.Sin(pen.Yaw);
        return (X: dx * c + dz * s, Z: (-dx) * s + dz * c);
    }

    /// <summary>Al revés: del punto local del corral a la grilla de la base.</summary>
    public static (double X, double Z) ToBase(PieceRecord pen, double px, double pz)
    {
        double c = System.Math.Cos(pen.Yaw);
        double s = System.Math.Sin(pen.Yaw);
        return (X: pen.X + px * c - pz * s, Z: pen.Z + px * s + pz * c);
    }

    /// <summary>Si el punto local está adentro de la cerca.</summary>
    public static bool Inside(double px, double pz)
    {
        return System.Math.Abs(px) < Half - 0.04 && System.Math.Abs(pz) < Half - 0.04;
    }

    /// <summary>Los corrales de [base].</summary>
    public static IEnumerable<PieceRecord> Of(BuildState b, long @base)
    {
        return b.Pieces.WithUse(@base, PieceUse.Pen);
    }
}

/// <summary>Crianza como Minecraft (`granja.md` §7).</summary>
public static partial class BreedRules
{
    public const double LoveSec = 30.0;
    public const double CoolSec = 600.0;
    public const double GrowSec = 1200.0;
    public const double FeedCut = 120.0;
    public const double BabySize = 0.55;
}

/// <summary>Productos del corral (`granja.md` §8): salen de la hora.</summary>
public static partial class ProductRules
{
    public const long MaxStored = 3;

    /// <summary>
    /// Cuántos productos tiene listos [a] a la hora [now] (0 si es cría o
    /// si no da nada vivo).
    /// </summary>
    public static long Ready(PenAnimal a, double now)
    {
        return _count(a, now, a.Species.Product, a.Species.Every);
    }

    public static long _count(PenAnimal a, double now, string item, double every)
    {
        if ((item is null) || DartString.IsEmpty(item) || every <= 0L || (!a.Adult(now)))
        {
            return 0;
        }
        double from = System.Math.Max(a.Since, a.AdultAt);
        long n = D.Floor(((now - from) / every));
        return D.Clamp(n, 0L, MaxStored);
    }

    /// <summary>
    /// Todo lo listo de [a]: el producto y el segundo (las plumas de la
    /// gallina, `fauna_por_planeta.md` §3).
    /// </summary>
    public static DartMap<string, long> LootOf(PenAnimal a, double now)
    {
        var s = a.Species;
        long n = Ready(a, now);
        long x = _count(a, now, s.Extra, s.ExtraEvery);
        return D.Build(new DartMap<string, long>(), l1_ =>
        {
            if (n > 0)
            {
                l1_[s.Product] = n;
            }
            if (x > 0)
            {
                l1_[s.Extra] = x;
            }
        });
    }

    /// <summary>Lo listo de todo un corral: producto → cantidad.</summary>
    public static DartMap<string, long> Of(IEnumerable<PenAnimal> all, double now)
    {
        var @out = new DartMap<string, long>();
        foreach (var a in all)
        {
            foreach (var e in LootOf(a, now).Entries)
            {
                @out[((string)(object)e.Key)] = (@out.Get(((string)(object)e.Key)) ?? 0) + D.L(e.Value);
            }
        }
        return @out;
    }
}

/// <summary>
/// Lo que la granja le prohíbe a la construcción (`construccion.md`
/// §16). Lo consulta `BuildState` (anfitrión y avisos).
/// </summary>
public static partial class FarmGuards
{

    /// <summary>Por qué no se puede poner [def] en (x, z) de [base], o null.</summary>
    public static string Place(FarmState farm, BuildState build, long @base, PieceDef def, double x, double z)
    {
        if ((def.Use == PieceUse.Pen) && PenRules.Of(build, @base).Length >= PenRules.PerBase)
        {
            return $"Ya hay {PenRules.PerBase} corrales en esta base";
        }
        var tilled = farm.PlotsOf(@base);
        if (tilled.IsEmpty)
        {
            return null;
        }
        if (def.Snap == Snap.Cell)
        {
            if ((def.Layer != CellLayer.Floor) && (def.Layer != CellLayer.Block))
            {
                return null;
            }
            var (i, j) = PlotRules.CellOf(x, z);
            return tilled.ContainsKey(PlotRules.Key(i, j)) ? (string)("Ahí hay huerta") : (string)(null);
        }
        if (def.Snap == Snap.Edge)
        {
            return null;
        }
        // Libres y de esquina: un círculo contra el cuadrado de cada celda.
        const double h = 0.35;
        foreach (long k in tilled.Keys)
        {
            var (i, j) = PlotRules.Unkey(k);
            var (cx, cz) = PlotRules.Center(i, j);
            double dx = System.Math.Max(System.Math.Abs((x - cx)) - h, 0.0);
            double dz = System.Math.Max(System.Math.Abs((z - cz)) - h, 0.0);
            if (dx * dx + dz * dz < def.Radius * def.Radius)
            {
                return "Ahí hay huerta";
            }
        }
        return null;
    }

    /// <summary>Por qué no se puede desarmar [p], o null.</summary>
    public static string Dismantle(FarmState farm, PieceRecord p)
    {
        return ((p.Def.Use == PieceUse.Pen) && farm.PenAnimals(p.Id).IsNotEmpty) ? (string)("Saca a los animales primero") : (string)(null);
    }
}

/// <summary>
/// Un animal del corral (`granja.md` §6–§8). Lo que se comparte es solo
/// quién es y sus horas; dónde pasea se calcula en cada PC.
/// </summary>
public partial class PenAnimal
{
    public readonly long Id;
    public readonly FarmSpecies Species;
    public readonly long Seed;
    /// <summary>
    /// Hora del mundo en que nació en el corral (crías); los que se
    /// encierran ya grandes nacen «antes del mundo» (adultos).
    /// </summary>
    public readonly double Born;
    /// <summary>Desde cuándo junta su producto (§8).</summary>
    public double Since;
    /// <summary>Enamorado hasta y sin poder criar hasta (§7).</summary>
    public double LoveUntil = 0.0;
    /// <summary>Enamorado hasta y sin poder criar hasta (§7).</summary>
    public double CoolUntil = 0.0;
    /// <summary>Segundos que le quitó la comida a su crecer (crías, §7).</summary>
    public double Fed = 0.0;

    public PenAnimal(long id, FarmSpecies species, long seed, double born, double since)
    {
        this.Id = id;
        this.Species = species;
        this.Seed = seed;
        this.Born = born;
        this.Since = since;
    }

    /// <summary>Hora en que es (o fue) adulto.</summary>
    public double AdultAt
    {
        get => Born + BreedRules.GrowSec - Fed;
    }

    public bool Adult(double now)
    {
        return now >= AdultAt;
    }

    /// <summary>Tamaño: la cría nace a 0,55 y llega a 1 al hacerse adulta.</summary>
    public double Size(double now)
    {
        if (Adult(now))
        {
            return 1.0;
        }
        double k = D.Clamp((double)((now - Born) / (AdultAt - Born)), 0.0, 1.0);
        return BreedRules.BabySize + (1L - BreedRules.BabySize) * k;
    }

    public bool InLove(double now)
    {
        return LoveUntil > now;
    }

    /// <summary>
    /// Si come [food] ahora: crías siempre; adultos si no están
    /// enamorados ni en su enfriamiento.
    /// </summary>
    public bool Wants(string food, double now)
    {
        if (!Species.Eats(food))
        {
            return false;
        }
        if (!Adult(now))
        {
            return true;
        }
        return (!InLove(now)) && now >= CoolUntil;
    }

    public DartMap<string, object> ToJson()
    {
        return D.Build(new DartMap<string, object>(), l2_ =>
        {
            l2_["i"] = Id;
            l2_["sp"] = Species.Id;
            l2_["sd"] = Seed;
            l2_["n"] = Born;
            l2_["d"] = Since;
            if (LoveUntil > 0L)
            {
                l2_["am"] = LoveUntil;
            }
            if (CoolUntil > 0L)
            {
                l2_["en"] = CoolUntil;
            }
            if (Fed > 0L)
            {
                l2_["co"] = Fed;
            }
        });
    }

    public static PenAnimal FromJson(object j)
    {
        if (!(D.IsMap(j)))
        {
            return null;
        }
        var sp = FarmAnimals.Of(((string)D.AsMap<object, object>(j)["sp"]) ?? "");
        if (sp is null)
        {
            return null;
        }
        var o3_ = new PenAnimal(id: ((D.NumOrNull(D.AsMap<object, object>(j)["i"])) is { } t4_ ? D.ToInt(t4_) : default(long?)) ?? 0, species: sp, seed: ((D.NumOrNull(D.AsMap<object, object>(j)["sd"])) is { } t5_ ? D.ToInt(t5_) : default(long?)) ?? 0, born: ((D.NumOrNull(D.AsMap<object, object>(j)["n"])) is { } t6_ ? t6_ : default(double?)) ?? (-1e9), since: ((D.NumOrNull(D.AsMap<object, object>(j)["d"])) is { } t7_ ? t7_ : default(double?)) ?? 0.0);
        o3_.LoveUntil = ((D.NumOrNull(D.AsMap<object, object>(j)["am"])) is { } t8_ ? t8_ : default(double?)) ?? 0.0;
        o3_.CoolUntil = ((D.NumOrNull(D.AsMap<object, object>(j)["en"])) is { } t9_ ? t9_ : default(double?)) ?? 0.0;
        o3_.Fed = ((D.NumOrNull(D.AsMap<object, object>(j)["co"])) is { } t10_ ? t10_ : default(double?)) ?? 0.0;
        return o3_;
    }
}

/// <summary>Un corral con sus animales, por id de la pieza.</summary>
public partial class PenState
{
    public readonly long Base;
    public readonly DartMap<long, PenAnimal> Animals = new DartMap<long, PenAnimal>();

    public PenState(long @base)
    {
        this.Base = @base;
    }

    public bool Full
    {
        get => Animals.Length >= PenRules.Capacity;
    }

    public DartMap<string, object> ToJson()
    {
        return new DartMap<string, object>
        {
            { "b", Base },
            { "a", D.Build(new DartList<DartMap<string, object>>(), l11_ =>
            {
                foreach (var a in Animals.Values)
                {
                    l11_.Add(a.ToJson());
                }
            }) },
        };
    }

    public static PenState FromJson(object j)
    {
        if (!(D.IsMap(j)))
        {
            return null;
        }
        var p = new PenState(((D.NumOrNull(D.AsMap<object, object>(j)["b"])) is { } t12_ ? D.ToInt(t12_) : default(long?)) ?? 0);
        foreach (var a in (D.AsList<object>(D.AsMap<object, object>(j)["a"])) ?? new DartList<object>())
        {
            var x = PenAnimal.FromJson(a);
            if (x is not null)
            {
                p.Animals[x.Id] = x;
            }
        }
        return p;
    }
}

public sealed partial class PenMove : DartEnum
{
    public static readonly PenMove Stand = new("stand", 0);
    public static readonly PenMove Walk = new("walk", 1);
    public static readonly PenMove Graze = new("graze", 2);
    public static readonly PenMove Sleep = new("sleep", 3);

    public static readonly DartList<PenMove> Values = DartList<PenMove>.Unmodifiable(new PenMove[] { Stand, Walk, Graze, Sleep });

    private PenMove(string enumName, long enumIndex) : base(enumName, enumIndex) { }
}

/// <summary>
/// El paseo de un animal dentro del corral (`granja.md` §6): elige un
/// punto al azar a ≥ 0,15 u de la cerca, camina, pasta 2–6 s y de noche
/// duerme. Paso fijo de 30 Hz, determinista por su semilla. Coordenadas
/// locales del corral (x, z).
/// </summary>
public partial class PenWalker
{
    public const double Step = 0.03333333333333333;
    public readonly DartRandom _rng;
    public readonly double WalkSpeed;
    public double X = 0.0;
    public double Z = 0.0;
    public double Heading = 0.0;
    public double Speed = 0.0;
    public double _tx = 0.0;
    public double _tz = 0.0;
    public double _timer = 0.0;
    public PenMove Move = PenMove.Stand;
    /// <summary>0 despierto … 1 dormido (se echa de a poco).</summary>
    public double SleepK = 0.0;

    public PenWalker(long seed, double walkSpeed)
    {
        this.WalkSpeed = walkSpeed;
        this._rng = new DartRandom(seed);
        X = (_rng.NextDouble() * 2L - 1L) * PenRules.Roam;
        Z = (_rng.NextDouble() * 2L - 1L) * PenRules.Roam;
        Heading = _rng.NextDouble() * 2L * System.Math.PI;
        _timer = 0.5 + _rng.NextDouble() * 2L;
    }

    /// <summary>Un paso fijo; [night] 0 día … 1 noche.</summary>
    public void Advance(double night)
    {
        const double dt = 0.03333333333333333;
        bool sleepy = night > 0.6;
        SleepK += ((sleepy ? 1.0 : 0.0) - SleepK) * (1L - System.Math.Exp((-dt) / 0.8));
        if (sleepy)
        {
            Move = PenMove.Sleep;
            Speed = 0.0;
            return;
        }
        if (Move == PenMove.Sleep)
        {
            Move = PenMove.Stand;
            _timer = 1.0;
        }
        _timer -= dt;
        switch (Move)
        {
            case var c13_ when c13_ == PenMove.Walk:
                double dx = _tx - X;
                double dz = _tz - Z;
                double d = System.Math.Sqrt(dx * dx + dz * dz);
                if (d < 0.04 || _timer <= 0L)
                {
                    Move = PenMove.Graze;
                    _timer = 2L + _rng.NextDouble() * 4L;
                    Speed = 0.0;
                    break;
                }
                double want = System.Math.Atan2(dz, dx);
                double turn = want - Heading;
                while (turn > System.Math.PI)
                {
                    turn -= 2L * System.Math.PI;
                }
                while (turn < (-System.Math.PI))
                {
                    turn += 2L * System.Math.PI;
                }
                Heading += D.Clamp((double)turn, (-3L) * dt, 3L * dt);
                Speed += (WalkSpeed - Speed) * (1L - System.Math.Exp((-dt) / 0.3));
                X += System.Math.Cos(Heading) * Speed * dt;
                Z += System.Math.Sin(Heading) * Speed * dt;
                X = D.Clamp((double)X, -PenRules.Roam, PenRules.Roam);
                Z = D.Clamp((double)Z, -PenRules.Roam, PenRules.Roam);
                // Rodea el comedero y el bebedero (§6.1).
                (double, double) @out = FarmSolids.OutOfTroughs(X, Z, 0.08);
                X = @out.Item1;
                Z = @out.Item2;
                break;
            case var c14_ when c14_ == PenMove.Graze:
            case var c15_ when c15_ == PenMove.Stand:
            case var c16_ when c16_ == PenMove.Sleep:
                Speed *= System.Math.Exp((-dt) / 0.2);
                if (_timer <= 0L)
                {
                    if (_rng.NextDouble() < 0.7)
                    {
                        _tx = (_rng.NextDouble() * 2L - 1L) * PenRules.Roam;
                        _tz = (_rng.NextDouble() * 2L - 1L) * PenRules.Roam;
                        Move = PenMove.Walk;
                        _timer = 8.0;
                    }
                    else
                    {
                        Move = PenMove.Stand;
                        _timer = 1L + _rng.NextDouble() * 2L;
                    }
                }
                break;
            default: throw new DartStateError("switch");
        }
    }
}
