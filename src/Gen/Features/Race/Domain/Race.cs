// Traducido de features/race/domain/race.dart.
#nullable disable
namespace Worldloom.Features.Race.Domain;


/// <summary>
/// Un aro de viento (`coop_loop.md` §3): se pasa cruzando su plano por
/// dentro.
/// </summary>
public partial class RaceRing
{
    /// <summary>Radio del aro. Generoso: el ave mide 2–4 u de punta a punta.</summary>
    public const double Radius = 4.5;
    public readonly Vector3 Center;
    /// <summary>Hacia dónde se cruza (sentido de la carrera).</summary>
    public readonly Vector3 Normal;

    public RaceRing(Vector3 center, Vector3 normal)
    {
        this.Center = center;
        this.Normal = normal;
    }
}

/// <summary>
/// Un circuito cerrado de aros alrededor de un punto de salida. Sale solo
/// de la salida, el frente y el terreno: con el mismo planeta, todos
/// arman el mismo circuito.
/// </summary>
public partial class RaceCourse
{
    public const long RingCount = 10;
    /// <summary>
    /// Largo del circuito: un óvalo de ~600 × 350 u con curvas en S, a
    /// 12–24 u sobre el suelo: ~150 u entre aros y algo más de un minuto
    /// volando. Con 150 × 90 las carreras eran muy cortas (pedido del dueño).
    /// </summary>
    public const double Length = 600.0;
    /// <summary>
    /// Largo del circuito: un óvalo de ~600 × 350 u con curvas en S, a
    /// 12–24 u sobre el suelo: ~150 u entre aros y algo más de un minuto
    /// volando. Con 150 × 90 las carreras eran muy cortas (pedido del dueño).
    /// </summary>
    public const double Width = 350.0;
    /// <summary>
    /// Qué tan arriba va cada aro (0 abajo, 1 en las nubes); el 0 es la
    /// salida. Sube, cruza las nubes, picada; otra vez; y baja a la meta.
    /// </summary>
    public static readonly DartList<double> Climb = DartList<double>.Unmodifiable(new double[] { 0.0, 0.0, 0.5, 1.0, 1.0, 0.0, 0.0, 1.0, 1.0, 0.4, 0.0 });
    /// <summary>Altura de la salida sobre el suelo.</summary>
    public const double StartHeight = 14.0;
    public readonly DartList<RaceRing> Rings;
    /// <summary>Centro de la línea de salida (en el aire) y hacia dónde se sale.</summary>
    public readonly Vector3 Start;
    public readonly Vector3 Forward;

    public struct CtorPrivate { }
    public RaceCourse(CtorPrivate _, DartList<RaceRing> rings, Vector3 start, Vector3 forward)
    {
        this.Rings = rings;
        this.Start = start;
        this.Forward = forward;
    }

    /// <summary>
    /// Un circuito ya armado (las carreras de tierra y agua,
    /// `carreras_tierra_agua.md` §2).
    /// </summary>
    public struct CtorCustom { }
    public RaceCourse(CtorCustom _, DartList<RaceRing> rings, Vector3 start, Vector3 forward)
    {
        this.Rings = rings;
        this.Start = start;
        this.Forward = forward;
    }

    /// <summary>
    /// [groundRadius]: distancia del centro del planeta al suelo en esa
    /// dirección (normalizada).
    /// </summary>
    public static RaceCourse Around(Vector3 position, Vector3 forward, System.Func<Vector3, double> groundRadius, double? cloudRadius = default)
    {
        var up = position.Normalized();
        var f = (forward - (up * forward.Dot(up))).Normalized();
        var r = up.Cross(f);
        r.Normalize();
        double @base = position.Length;
        // Un punto del óvalo en el plano tangente: a = 0 es la salida.
        // Sale hacia adelante (la tangente en a = 0 es [f]) y el óvalo se
        // abre hacia la derecha.
        Vector3 flat(double a)
        {
            return (up * @base) + (f * ((Width / 2L) * System.Math.Sin(a) + 60L * System.Math.Sin(3L * a))) + (r * ((Length / 2L) * (1L - System.Math.Cos(a))));
        }
        // Lo sube sobre el suelo más alto de alrededor (sin aros en la roca).
        Vector3 lift(Vector3 p, double height)
        {
            var dir = p.Normalized();
            var side = dir.Cross(f).Normalized();
            double ground = groundRadius(dir);
            foreach (var o in DartList<Vector3>.Of(new Vector3[] { f * 8.0, f * (-8.0), side * 8.0, side * (-8.0) }))
            {
                ground = System.Math.Max(ground, groundRadius((p + o).Normalized()));
            }
            return dir * (ground + height);
        }
        double heightAt(double a)
        {
            return 18L + 6L * System.Math.Sin(2L * a + 1L);
        }
        // Montaña rusa (pedido del dueño): con nubes, el circuito sube a la
        // capa de nubes, la cruza y baja en picada, dos veces.
        double level(double a)
        {
            double u = D.Clamp((double)((a / (2L * System.Math.PI)) * RingCount), 0.0, RingCount * 1.0);
            long i = D.Clamp(D.Floor(u), 0L, RingCount - 1);
            double k = u - i;
            double s = k * k * (3L - 2L * k);
            return Climb[i] * (1L - s) + Climb[i + 1] * s;
        }
        Vector3 at(double a)
        {
            var low = lift(flat(a), heightAt(a));
            double? cloud = cloudRadius;
            if (cloud is null)
            {
                return low;
            }
            double l = level(a);
            if (l <= 0L)
            {
                return low;
            }
            double high = System.Math.Max(cloud.Value, low.Length + 30L);
            return low.Normalized() * (low.Length + (high - low.Length) * l);
        }
        DartList<RaceRing> rings = new DartList<RaceRing>();
        for (long k = 1; k <= RingCount; k++)
        {
            double a = (2L * System.Math.PI * k) / RingCount;
            var c = at(a);
            var tangent = (at(a + 0.02) - at(a - 0.02));
            tangent.Normalize();
            rings.Add(new RaceRing(c, tangent));
        }
        var start = lift(flat(0.0), StartHeight);
        return new RaceCourse(default(RaceCourse.CtorPrivate), rings, start, f);
    }

    /// <summary>
    /// Dónde va el jugador [slot] en la línea de salida (de a dos, uno al
    /// lado del otro, detrás de la línea).
    /// </summary>
    public Vector3 Slot(long slot)
    {
        var up = Start.Normalized();
        var r = up.Cross(Forward);
        r.Normalize();
        double side = (D.IsEven(slot) ? -1L : 1L) * 3.0;
        double back = 4.0 + 5.0 * (D.DivInt(slot, 2));
        return Start + (r * side) - (Forward * back);
    }

    /// <summary>
    /// Si ir de [from] a [to] cruza el plano del aro [i] por dentro (en
    /// cualquier sentido: volver a pasarlo no cuesta nada y así nunca se
    /// pierde un aro bien pasado). Con un margen de 30 % sobre el radio,
    /// porque el ave es ancha.
    /// </summary>
    public bool Crosses(long i, Vector3 from, Vector3 to)
    {
        var ring = Rings[i];
        double s0 = (from - ring.Center).Dot(ring.Normal);
        double s1 = (to - ring.Center).Dot(ring.Normal);
        if ((s0 == s1) || ((s0 > 0L) == (s1 > 0L)) && (s0 != 0) && (s1 != 0))
        {
            return false;
        }
        double t = s0 / (s0 - s1);
        var hit = from + ((to - from) * t);
        return hit.DistanceTo(ring.Center) <= RaceRing.Radius * 1.3;
    }
}

/// <summary>El avance de un jugador: qué aro le toca y sus tiempos.</summary>
public partial class RaceProgress
{
    public readonly RaceCourse Course;
    /// <summary>El próximo aro (== cantidad de aros: terminó).</summary>
    public long Next = 0;
    /// <summary>Tiempo al pasar cada aro (segundos desde la largada).</summary>
    public readonly DartList<double> Splits = new DartList<double>();

    public RaceProgress(RaceCourse course)
    {
        this.Course = course;
    }

    public bool Finished
    {
        get => Next >= Course.Rings.Length;
    }

    public double? FinishTime
    {
        get => Finished ? (double?)(D.R(Splits.Last)) : (double?)(null);
    }

    /// <summary>
    /// Se movió de [from] a [to] en el tiempo [time] de carrera. Devuelve
    /// el aro que pasó, o `null`. Saltarse un aro no descalifica: hay que
    /// volver a él (los de más adelante no cuentan).
    /// </summary>
    public long? Advance(Vector3 from, Vector3 to, double time)
    {
        if (Finished)
        {
            return null;
        }
        if (!Course.Crosses(Next, from, to))
        {
            return null;
        }
        Splits.Add(time);
        return Next++;
    }

    /// <summary>Distancia al próximo aro (para ordenar a los que van en el mismo).</summary>
    public double DistanceToNext(Vector3 at)
    {
        return Finished ? 0.0 : at.DistanceTo(Course.Rings[Next].Center);
    }
}

/// <summary>
/// Reglas de la carrera (`coop_loop.md` §3): impulso al pasar un aro, más
/// para el último (ayuda suave), y rebufo detrás de otro.
/// </summary>
public static partial class RaceRules
{
    /// <summary>Rapidez que da pasar un aro (u/s).</summary>
    public const double RingBoost = 4.0;
    /// <summary>Extra para el que va último (si hay más de uno corriendo).</summary>
    public const double LastBoost = 2.5;
    /// <summary>Rebufo: hasta este largo detrás de otro.</summary>
    public const double DraftRange = 14.0;
    /// <summary>Aceleración máxima del rebufo (u/s²), pegado detrás.</summary>
    public const double DraftAccel = 4.0;
    /// <summary>
    /// El lugar (1 = primero) de quien lleva [next] aros y está a [dist] del
    /// próximo, entre [others] (aros, distancia). Los que terminaron se
    /// ordenan aparte por tiempo.
    /// Segundos que se espera a los demás después de que llega el primero
    /// (pedido del dueño): después quedan en el lugar que iban.
    /// </summary>
    public const double Cutoff = 20.0;

    public static double BoostFor(long place, long racers)
    {
        return RingBoost + ((racers > 1 && (place == racers)) ? (double)(LastBoost) : (double)(0L));
    }

    /// <summary>
    /// Aceleración por ir detrás de alguno de [others], volando hacia
    /// [forward] desde [me]: más fuerte cuanto más cerca y más alineado.
    /// </summary>
    public static double Draft(Vector3 me, Vector3 forward, IEnumerable<Vector3> others)
    {
        double best = 0.0;
        foreach (var o in others)
        {
            var d = o - me;
            double dist = d.Length;
            if (dist < 1.5 || dist > DraftRange)
            {
                continue;
            }
            double align = d.Dot(forward) / dist;
            if (align < 0.85)
            {
                continue;
            }
            double strength = ((1L - (dist / DraftRange)) * (align - 0.85)) / 0.15;
            best = System.Math.Max(best, strength);
        }
        return DraftAccel * D.Clamp((double)best, 0.0, 1.0);
    }

    /// <summary>
    /// El orden final: los que llegaron por tiempo y detrás los que no,
    /// por aros pasados y distancia al siguiente. Devuelve los índices.
    /// </summary>
    public static DartList<long> Standings(DartList<(double Dist, long Next, double? Time)> racers)
    {
        var order = DartList<long>.Generate(racers.Length, (long i) => i);
        order.Sort((long ia, long ib) =>
        {
            (double Dist, long Next, double? Time) a = racers[ia];
            (double Dist, long Next, double? Time) b = racers[ib];
            double? ta = a.Time;
            double? tb = b.Time;
            if ((ta is not null) && (tb is not null))
            {
                return D.Compare(ta.Value, tb.Value);
            }
            if (ta is not null)
            {
                return -1;
            }
            if (tb is not null)
            {
                return 1;
            }
            if (a.Next != b.Next)
            {
                return D.Compare(b.Next, a.Next);
            }
            return D.Compare(a.Dist, b.Dist);
        });
        return order;
    }

    public static long PlaceOf((double Dist, long Next) me, IEnumerable<(double Dist, long Next)> others)
    {
        long place = 1;
        foreach ((double Dist, long Next) o in others)
        {
            if (o.Next > me.Next || ((o.Next == me.Next) && o.Dist < me.Dist))
            {
                place++;
            }
        }
        return place;
    }
}

/// <summary>
/// Poderes de las plumas (`coop_loop.md` §3). En broma: nada te tira del
/// ave ni te hace perder aros.
/// </summary>
public sealed partial class RacePower : DartEnum
{
    /// <summary>Soplo hacia adelante: empuja de lado al primero que alcanza.</summary>
    public static readonly RacePower Gust = new("gust", 0, "Ráfaga");
    /// <summary>Una nube detrás: quien la cruza va más lento y ve borroso.</summary>
    public static readonly RacePower Fog = new("fog", 1, "Neblina");
    /// <summary>Un remolino al que va justo adelante: lo hace girar y frena un poco.</summary>
    public static readonly RacePower Whirl = new("whirl", 2, "Remolino");
    /// <summary>Te protege del siguiente poder o aletazo.</summary>
    public static readonly RacePower Shield = new("shield", 3, "Escudo de viento");
    /// <summary>Un impulso para ti.</summary>
    public static readonly RacePower Tailwind = new("tailwind", 4, "Viento a favor");

    public static readonly DartList<RacePower> Values = DartList<RacePower>.Unmodifiable(new RacePower[] { Gust, Fog, Whirl, Shield, Tailwind });
    public readonly string Label;

    public RacePower(string enumName, long enumIndex, string label) : base(enumName, enumIndex)
    {
        this.Label = label;
    }
}

/// <summary>Plumas de poder y efectos (`coop_loop.md` §3).</summary>
public static partial class RacePowers
{
    /// <summary>
    /// Cuánto frena un golpe como máximo (fracción de la rapidez) y cuánto
    /// dura la neblina.
    /// </summary>
    public const double Slowdown = 0.3;
    public const double FogSeconds = 1.5;
    public const double FogRadius = 5.0;
    public const double FogLife = 8.0;
    /// <summary>
    /// Empujón de lado (u/s al empezar; se apaga en ~0,5 s).
    /// Empujón inicial (u/s) y cuánto se apaga por segundo: corre ~8 u de
    /// lado (antes 1,5 u: casi no se notaba).
    /// </summary>
    public const double PushSpeed = 24.0;
    /// <summary>
    /// Empujón de lado (u/s al empezar; se apaga en ~0,5 s).
    /// Empujón inicial (u/s) y cuánto se apaga por segundo: corre ~8 u de
    /// lado (antes 1,5 u: casi no se notaba).
    /// </summary>
    public const double PushDecay = 3.0;
    /// <summary>Impulso del viento a favor (u/s).</summary>
    public const double TailwindBoost = 6.0;
    /// <summary>Giro del remolino (rad).</summary>
    public const double WhirlTurn = 0.7;
    /// <summary>Alcance de la ráfaga y del aletazo.</summary>
    public const double GustRange = 120.0;
    // 14 u: la posición del otro llega atrasada por el ping, y «pegados» en
    // una pantalla son varios metros en la otra (pedido del dueño).
    public const double SlapRange = 14.0;
    public const double SlapCooldown = 6.0;
    /// <summary>Radio para tomar una pluma.</summary>
    public const double PickRadius = 6.0;
    /// <summary>Separación de las plumas de una fila.</summary>
    public const double FeatherGap = 7.0;

    /// <summary>
    /// Si al ir de [from] a [to] en un cuadro pasaste a menos de
    /// [pickRadius] de la pluma [at] (a toda velocidad un cuadro salta
    /// metros: no basta con mirar dónde quedaste).
    /// </summary>
    public static bool Passes(Vector3 at, Vector3 from, Vector3 to)
    {
        var d = to - from;
        double len2 = d.Length2;
        double t = (len2 < 1e-9) ? 0.0 : D.Clamp((double)((at - from).Dot(d) / len2), 0.0, 1.0);
        return (from + (d * t)).DistanceTo(at) <= PickRadius;
    }

    /// <summary>
    /// Las plumas del circuito: una entre cada par de aros, corrida a un
    /// costado de la línea (hay que desviarse un poco para tomarla).
    /// </summary>
    public static DartList<Vector3> FeathersOf(RaceCourse course)
    {
        DartList<Vector3> @out = new DartList<Vector3>();
        var rings = course.Rings;
        for (long i = 1; i < rings.Length; i++)
        {
            var a = rings[i - 1].Center;
            var b = rings[i].Center;
            var mid = (a + b) * 0.5;
            var up = mid.Normalized();
            var along = (b - a).Normalized();
            var side = up.Cross(along);
            side.Normalize();
            // Una fila de tres cruzando la ruta (como una puerta): pasando
            // derecho al próximo aro siempre tomas una.
            foreach (long k in DartList<long>.Unmodifiable(new long[] { -1L, 0L, 1L }))
            {
                @out.Add(mid + (side * (k * FeatherGap)));
            }
        }
        return @out;
    }

    /// <summary>
    /// Qué poder te toca según tu lugar (`coop_loop.md` §3, «justo»): el
    /// primero saca más escudos, el último más impulsos. [roll] en [0, 1).
    /// </summary>
    public static RacePower Draw(long place, long racers, double roll)
    {
        // 0 = va primero, 1 = va último.
        double behind = (racers <= 1) ? 0.5 : (double)(place - 1) / (racers - 1);
        var weights = new DartMap<RacePower, double>
        {
            { RacePower.Gust, 1.0 },
            { RacePower.Fog, 1.0 },
            { RacePower.Whirl, 0.4 + 0.8 * behind },
            { RacePower.Shield, 1.6 - 1.2 * behind },
            { RacePower.Tailwind, 0.4 + 1.6 * behind },
        };
        double total = weights.Values.Fold(0.0, (double a, double b) => a + b);
        double x = D.Clamp((double)roll, 0.0, 0.999999) * total;
        foreach (var e in weights.Entries)
        {
            if (x < D.R(e.Value))
            {
                return ((RacePower)(object)e.Key);
            }
            x -= D.R(e.Value);
        }
        return RacePower.Tailwind;
    }

    /// <summary>
    /// El primero de [others] (id, posición) que alcanza una ráfaga lanzada
    /// desde [me] hacia [forward]: adelante, en un cono, el más cercano.
    /// </summary>
    public static long? GustTarget(Vector3 me, Vector3 forward, IEnumerable<(long, Vector3)> others)
    {
        long? best = default;
        double bestDist = DartDouble.Infinity;
        foreach (var it1_ in others)
        {
            long id = it1_.Item1;
            var at = it1_.Item2;
            var d = at - me;
            double dist = d.Length;
            if (dist < 0.5 || dist > GustRange)
            {
                continue;
            }
            if ((d.Dot(forward) / dist) < 0.4)
            {
                continue;
            }
            if (dist < bestDist)
            {
                bestDist = dist;
                best = id;
            }
        }
        return best;
    }

    /// <summary>El más cercano a menos de [slapRange] (aletazo).</summary>
    public static long? SlapTarget(Vector3 me, IEnumerable<(long, Vector3)> others)
    {
        long? best = default;
        double bestDist = SlapRange;
        foreach (var it2_ in others)
        {
            long id = it2_.Item1;
            var at = it2_.Item2;
            double dist = at.DistanceTo(me);
            if (dist < bestDist)
            {
                bestDist = dist;
                best = id;
            }
        }
        return best;
    }

    /// <summary>
    /// Hacia dónde empujar a quien está en [target] desde [from]: de lado
    /// (en el plano del suelo), alejándolo.
    /// </summary>
    public static Vector3 PushDirection(Vector3 from, Vector3 target)
    {
        var up = target.Normalized();
        var d = target - from;
        var flat = d - (up * d.Dot(up));
        return (flat.Length2 < 1e-6) ? new Vector3(default(Vector3.CtorZero)) : flat.Normalized();
    }
}

/// <summary>
/// La vuelta grabada para el fantasma (`coop_loop.md` §3): dónde iba el
/// ave y hacia dónde miraba cada [step] segundos desde la largada.
/// </summary>
public partial class RaceGhost
{
    public const double Step = 0.1;
    public readonly DartList<Vector3> _at = new DartList<Vector3>();
    public readonly DartList<Vector3> _forward = new DartList<Vector3>();
    /// <summary>Tiempo final de la vuelta (null mientras se graba).</summary>
    public double? Time;

    public RaceGhost()
    {
    }

    public bool IsEmpty
    {
        get => _at.IsEmpty;
    }

    public double Duration
    {
        get => D.Clamp((_at.Length - 1), 0L, D.Shl(1L, 30)) * Step;
    }

    /// <summary>
    /// Graba hasta [t] (s desde la largada), repitiendo la última posición
    /// si un cuadro largo se saltó muestras.
    /// </summary>
    public void Record(double t, Vector3 at, Vector3 forward)
    {
        while (_at.Length * Step <= t)
        {
            _at.Add(at.Clone());
            _forward.Add(forward.Clone());
        }
    }

    /// <summary>Dónde iba en [t]: interpola entre muestras; null si no hay vuelta.</summary>
    public (Vector3 At, Vector3 Forward)? Sample(double t)
    {
        if (_at.IsEmpty)
        {
            return null;
        }
        double x = D.Clamp((double)(t / Step), 0.0, (double)(_at.Length - 1));
        long i = D.Floor(x);
        long j = System.Math.Min(i + 1, _at.Length - 1);
        double k = x - i;
        var f = (_forward[i] * (1L - k)) + (_forward[j] * k);
        return (At: (_at[i] * (1L - k)) + (_at[j] * k), Forward: (f.Length2 > 1e-8) ? f.Normalized() : _forward[i].Clone());
    }
}
public static partial class RaceLib
{

    /// <summary>Cuenta regresiva: «3», «2», «1», «¡Ya!» (y nada después de 1 s).</summary>
    public static string CountdownLabel(double secondsToStart)
    {
        if (secondsToStart > 3L)
        {
            return null;
        }
        if (secondsToStart > 0L)
        {
            return $"{D.Ceil(secondsToStart)}";
        }
        if (secondsToStart > (-1L))
        {
            return "¡Ya!";
        }
        return null;
    }

    /// <summary>«1:05,3»</summary>
    public static string FormatRaceTime(double seconds)
    {
        double s = System.Math.Max(0.0, seconds);
        long m = D.ToInt((double)s / 60L);
        double rest = s - m * 60;
        long whole = D.Floor(rest);
        long tenth = D.Floor(((rest - whole) * 10L));
        return $"{m}:{DartString.PadLeft(D.S(whole), 2L, "0")},{tenth}";
    }
}
