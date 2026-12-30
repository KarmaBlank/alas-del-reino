// Traducido de features/creatures/domain/body/leg_ik.dart.
#nullable disable
namespace Worldloom.Features.Creatures.Domain.Body;


/// <summary>
/// Estado de un pie (`criaturas.md` §4.3): apoyado (quieto en el suelo) o
/// en vuelo de un apoyo al siguiente en un arco.
/// </summary>
public partial class FootState
{
    /// <summary>Último apoyo firme.</summary>
    public readonly Vector3 Planted;
    public readonly Vector3 From;
    public readonly Vector3 To;
    public readonly Vector3 _swingPos = new Vector3(default(Vector3.CtorZero));
    public bool _swinging = false;
    public double _t = 0.0;
    public double _duration = 0.2;
    public double _arc = 0.1;
    public double _soft = 1.0;
    /// <summary>Segundos apoyado desde el último paso.</summary>
    public double Resting = 1.0;
    /// <summary>Si el paso en curso es largo (trote o galope).</summary>
    public bool Climb = false;
    /// <summary>Apoyos desde que se armó (cada vez que el pie toca el suelo).</summary>
    public long Touchdowns = 0;

    public FootState(Vector3 at)
    {
        this.Planted = at.Clone();
        this.From = at.Clone();
        this.To = at.Clone();
    }

    /// <summary>Dónde está el pie ahora.</summary>
    public Vector3 Position
    {
        get => _swinging ? _swingPos : Planted;
    }

    public bool Swinging
    {
        get => _swinging;
    }

    /// <summary>Avance del paso en curso (0–1); 0 si está apoyado.</summary>
    public double SwingProgress
    {
        get => _swinging ? D.Clamp((double)_t, 0.0, 1.0) : 0.0;
    }

    /// <summary>Lo corre todo [d] (lo lleva el suelo que se mueve).</summary>
    public void Shift(Vector3 d)
    {
        Planted.Add(d);
        From.Add(d);
        To.Add(d);
        _swingPos.Add(d);
    }

    /// <summary>
    /// Empieza un paso hacia [target].
    /// [climb]: paso largo de trote o galope; en vuelo no baja del suelo
    /// (`StepPlanner.update`).
    /// [soft]: cuánto se suaviza el despegue y la llegada (1 del todo, 0
    /// avance parejo). Suavizado, el pie se atrasa de la cadera hasta un
    /// 9,6 % de la zancada: en una larga eso pasa el largo de la pata y la
    /// despegaba del cuerpo (`criaturas.md` §5.2.5).
    /// </summary>
    public void Lift(Vector3 target, double duration, double arc, bool climb = false, double soft = 1.0)
    {
        this.Climb = climb;
        _soft = soft;
        From.SetFrom(Planted);
        To.SetFrom(target);
        _swingPos.SetFrom(Planted);
        _t = 0.0;
        _duration = System.Math.Max(0.05, duration);
        _arc = arc;
        _swinging = true;
        Fresh = true;
    }

    /// <summary>Avanza el vuelo del pie; [up] es la normal del suelo.</summary>
    public void Advance(double dt, Vector3 up)
    {
        if (!_swinging)
        {
            Resting += dt;
            return;
        }
        _t += dt / _duration;
        if (_t >= 1L)
        {
            Planted.SetFrom(To);
            _swinging = false;
            Touchdowns++;
            Resting = 0.0;
            return;
        }
        // Suave al despegar y al llegar; arco senoidal.
        double s = _t + (_t * _t * (3L - 2L * _t) - _t) * _soft;
        var o1_ = _swingPos;
        o1_.SetFrom(From);
        o1_.Scale(1L - s);
        o1_.AddScaled(To, s);
        o1_.AddScaled(up, System.Math.Sin(_t * System.Math.PI) * _arc);
    }

    /// <summary>
    /// Sube el pie en vuelo [dh] a lo largo de [up] (pasa por encima de
    /// una loma entre apoyos).
    /// </summary>
    public void Raise(double dh, Vector3 up)
    {
        if (_swinging)
        {
            _swingPos.AddScaled(up, dh);
        }
    }

    /// <summary>La velocidad del cuerpo con que se eligió [To] (`criaturas.md` §5.2.6).</summary>
    public readonly Vector3 AimedAt = new Vector3(default(Vector3.CtorZero));
    /// <summary>Acaba de despegar: falta anotar [AimedAt].</summary>
    public bool Fresh = false;

    /// <summary>Lo que le falta al vuelo (s).</summary>
    public double Remaining => _swinging ? System.Math.Max(0.0, (1.0 - _t) * _duration) : 0.0;

    /// <summary>En vuelo, no más lejos de su cadera [hip] que [reach] (`criaturas.md` §5.2.6).</summary>
    public void Hold(Vector3 hip, double reach)
    {
        if (!_swinging)
        {
            return;
        }
        double far = _swingPos.DistanceTo(hip);
        if (far > reach)
        {
            double k = reach / far;
            _swingPos.SetValues(hip.X + (_swingPos.X - hip.X) * k, hip.Y + (_swingPos.Y - hip.Y) * k, hip.Z + (_swingPos.Z - hip.Z) * k);
        }
    }

    /// <summary>Pone el pie en [p] sin paso (al armar el cuerpo o al teletransportar).</summary>
    public void Snap(Vector3 p)
    {
        Planted.SetFrom(p);
        _swinging = false;
    }
}

/// <summary>Andares que salen solos de la regla de coordinación (§4.3).</summary>
public sealed partial class Gait : DartEnum
{
    public static readonly Gait Walk = new("walk", 0);
    public static readonly Gait Trot = new("trot", 1);
    public static readonly Gait Gallop = new("gallop", 2);

    public static readonly DartList<Gait> Values = DartList<Gait>.Unmodifiable(new Gait[] { Walk, Trot, Gallop });

    private Gait(string enumName, long enumIndex) : base(enumName, enumIndex) { }
}

/// <summary>
/// Planifica los pasos de un juego de patas (`criaturas.md` §4.3).
///
/// Cada pie tiene un punto ideal (bajo su cadera, adelantado según la
/// velocidad). Si el apoyado queda más lejos que el largo de paso, levanta,
/// siempre que su pareja (diagonal al trote y al paso, la del mismo par al
/// galope) no esté en el aire. El andar sale de la velocidad relativa al
/// largo de la pata.
/// </summary>
public partial class StepPlanner
{
    /// <summary>Velocidad relativa (1/s) donde termina el paso y empieza el trote.</summary>
    public const double TrotEdge = 0.8;
    /// <summary>
    /// Lo más que el pie en vuelo se atrasa de la cadera por suavizar su
    /// salida, en largos de pata (`criaturas.md` §5.2.5).
    /// </summary>
    public const double SwingLag = 0.12;
    /// <summary>La mayor distancia entre la curva suave 3t² − 2t³ y la recta (√3/18).</summary>
    public const double _smoothGap = 0.0962;
    /// <summary>El largo más grande de un apoyo, en largos de pata (§4.3.1).</summary>
    public const double ContactMax = 0.9;
    public static readonly DartList<DartList<long>> _pair = DartList<DartList<long>>.Unmodifiable(new DartList<long>[]
    {
        DartList<long>.Unmodifiable(new long[] { 1L }),
        DartList<long>.Unmodifiable(new long[] { 0L }),
    });
    public static readonly DartList<DartList<long>> _walk = DartList<DartList<long>>.Unmodifiable(new DartList<long>[]
    {
        DartList<long>.Unmodifiable(new long[] { 1L, 2L, 3L }),
        DartList<long>.Unmodifiable(new long[] { 0L, 2L, 3L }),
        DartList<long>.Unmodifiable(new long[] { 0L, 1L, 3L }),
        DartList<long>.Unmodifiable(new long[] { 0L, 1L, 2L }),
    });
    public readonly long LegCount;
    public readonly double LegLength;
    /// <summary>
    /// Anda a saltos (`criaturas.md` §16.3): al trotar también van juntas
    /// las delanteras y juntas las traseras (liebres, ranas, gacelas).
    /// </summary>
    public readonly bool Bounds;
    /// <summary>Andar actual según la última velocidad.</summary>
    public global::Worldloom.Features.Creatures.Domain.Body.Gait Gait = global::Worldloom.Features.Creatures.Domain.Body.Gait.Walk;
    /// <summary>Fase del ciclo (0–1) de los andares rápidos.</summary>
    public double Phase = 0.0;
    public DartList<FootState> _feet = new DartList<FootState>();
    public readonly DartList<long> _order = new DartList<long>();

    public StepPlanner(long legCount, double legLength, bool bounds = false)
    {
        this.LegCount = legCount;
        this.LegLength = legLength;
        this.Bounds = bounds;
    }

    public static global::Worldloom.Features.Creatures.Domain.Body.Gait GaitFor(double speed, double legLength, global::Worldloom.Features.Creatures.Domain.Body.Gait current = null)
    {
        double r = speed / System.Math.Max(1e-6, legLength);
        // Histéresis del 12 %: cerca del borde no salta de un andar a otro
        // en cada paso (las transiciones se ven suaves).
        double up = (current is null) ? 1.0 : 1.06;
        double down = (current is null) ? 1.0 : 0.94;
        double edge(double e, global::Worldloom.Features.Creatures.Domain.Body.Gait above)
        {
            return ((current is not null) && current.Index >= above.Index) ? e * down : e * up;
        }
        if (r > edge(1.8, global::Worldloom.Features.Creatures.Domain.Body.Gait.Gallop))
        {
            return global::Worldloom.Features.Creatures.Domain.Body.Gait.Gallop;
        }
        if (r > edge(0.8, global::Worldloom.Features.Creatures.Domain.Body.Gait.Trot))
        {
            return global::Worldloom.Features.Creatures.Domain.Body.Gait.Trot;
        }
        return global::Worldloom.Features.Creatures.Domain.Body.Gait.Walk;
    }

    /// <summary>
    /// Ciclos de zancada por segundo de cada pata (§4.3.1, dueño
    /// 2026-12-09: «que sea la velocidad, no que entre más rápido sean los
    /// pasitos»). Al paso, como siempre; más rápido crece con la potencia
    /// 0,32 de la rapidez (al doble, × 1,25) y la rapidez sale de una
    /// zancada más larga con fase en el aire.
    /// </summary>
    public double CyclesFor(double speed) => CyclesAt(speed, LegLength);

    /// <summary>Lo mismo para una pata de [legLength], sin planificador (el dibujo simple).</summary>
    public static double CyclesAt(double speed, double legLength)
    {
        double r = System.Math.Abs(speed) / System.Math.Max(1e-6, legLength);
        if (r <= TrotEdge)
        {
            return r / (0.45 + 0.25 * r);
        }
        return (TrotEdge / (0.45 + 0.25 * TrotEdge)) * D.Pow(r / TrotEdge, 0.32);
    }

    /// <summary>Lo que avanza cada pata en un ciclo (u): la zancada entera.</summary>
    public double StrideFor(double speed) => StrideAt(speed, LegLength);

    public static double StrideAt(double speed, double legLength)
    {
        double r = System.Math.Abs(speed) / System.Math.Max(1e-6, legLength);
        if (r <= TrotEdge)
        {
            return legLength * (0.45 + 0.25 * r);
        }
        return System.Math.Abs(speed) / CyclesAt(speed, legLength);
    }

    /// <summary>
    /// Parte del ciclo con el pie apoyado: 0,65 al paso, 0,4 al galope, y
    /// nunca un apoyo más largo que [contactMax] (la pata no alcanza).
    /// </summary>
    public double DutyFor(double speed) => DutyAt(speed, LegLength);

    public static double DutyAt(double speed, double legLength)
    {
        double r = System.Math.Abs(speed) / System.Math.Max(1e-6, legLength);
        double @base = (r <= TrotEdge) ? 0.65 : D.Clamp((double)(0.65 - 0.25 * ((r - TrotEdge) / (1.8 - TrotEdge))), 0.4, 0.65);
        double d = StrideAt(speed, legLength);
        return (d <= 0L) ? @base : System.Math.Min(@base, (ContactMax * legLength) / d);
    }

    /// <summary>
    /// Cuánto se puede suavizar un paso de [far] u (0–1) sin pasar
    /// [swingLag].
    /// </summary>
    public double SoftFor(double far)
    {
        return (far <= 0L) ? 1.0 : System.Math.Min(1.0, (SwingLag * LegLength) / (_smoothGap * far));
    }

    /// <summary>
    /// Cuánto se mezcla la zancada nueva: 0 al paso, 1 desde un trote
    /// franco (sin saltos en el borde).
    /// </summary>
    public double Fastness(double speed)
    {
        double r = System.Math.Abs(speed) / System.Math.Max(1e-6, LegLength);
        double t = D.Clamp((double)((r - TrotEdge) / 0.4), 0.0, 1.0);
        return t * t * (3L - 2L * t);
    }

    /// <summary>
    /// Tiempo en el aire de un paso. Al paso baja con la velocidad y crece
    /// con el largo de la pata (un animal grande mueve las patas más
    /// despacio, con peso). Más rápido, lo que queda del ciclo fuera del
    /// apoyo: así la zancada larga se vuela, no se arrastra.
    /// </summary>
    public double SwingTimeFor(double speed)
    {
        double walk = WalkSwingTimeFor(speed);
        double k = Fastness(speed);
        if (k <= 0L)
        {
            return walk;
        }
        double run = System.Math.Max(0.12, (1L - DutyFor(speed)) / CyclesFor(speed));
        return walk + (run - walk) * k;
    }

    /// <summary>
    /// El tiempo de vuelo del paso (también volando y nadando, donde las
    /// patas no galopan).
    /// </summary>
    public double WalkSwingTimeFor(double speed)
    {
        return D.Clamp((double)(0.32 - 0.05 * System.Math.Min(speed / LegLength, 3.0)), 0.12, 0.32) * D.Clamp((double)System.Math.Sqrt(LegLength / 0.6), 1.0, 1.6);
    }

    /// <summary>
    /// Cuánto se adelanta el punto ideal de un pie (s × velocidad): lo que
    /// dura el vuelo y, corriendo, medio apoyo más (el pie pisa adelante de
    /// la cadera y despega atrás, parejo).
    /// </summary>
    public double LeadFor(double speed)
    {
        double ts = SwingTimeFor(speed);
        double v = System.Math.Abs(speed);
        if (v < 1e-6)
        {
            return ts;
        }
        double half = (0.5 * DutyFor(speed) * StrideFor(speed)) / v;
        return ts + half * Fastness(speed);
    }

    /// <summary>
    /// Momento del ciclo (0–1) en que pisa cada pata, por andar
    /// (§4.3.1). Patas: 0 delantera izq., 1 delantera der., 2 trasera
    /// izq., 3 trasera der.
    /// </summary>
    public double TouchAt(long leg)
    {
        if (LegCount == 2)
        {
            return (leg == 0) ? 0.0 : 0.5;
        }
        if (LegCount != 4)
        {
            return D.IsOdd(leg) ? 0.5 : 0.0;
        }
        switch (Gait)
        {
            case var c2_ when c2_ == global::Worldloom.Features.Creatures.Domain.Body.Gait.Walk:
                return DartList<double>.Unmodifiable(new double[] { 0.25, 0.75, 0.0, 0.5 })[leg];
            case var c3_ when c3_ == global::Worldloom.Features.Creatures.Domain.Body.Gait.Trot && Bounds:
            case var c4_ when c4_ == global::Worldloom.Features.Creatures.Domain.Body.Gait.Gallop && Bounds:
                // A saltos: las traseras juntas, después las delanteras.
                return DartList<double>.Unmodifiable(new double[] { 0.45, 0.5, 0.0, 0.05 })[leg];
            case var c5_ when c5_ == global::Worldloom.Features.Creatures.Domain.Body.Gait.Trot:
                return DartList<double>.Unmodifiable(new double[] { 0.0, 0.5, 0.5, 0.0 })[leg];
            case var c6_ when c6_ == global::Worldloom.Features.Creatures.Domain.Body.Gait.Gallop:
                // Tres tiempos, «ta-ta-tam»: una trasera, la otra trasera con la
                // delantera opuesta y la delantera que guía; después, en el aire.
                return DartList<double>.Unmodifiable(new double[] { 0.2, 0.4, 0.0, 0.2 })[leg];
            default: throw new DartStateError("switch");
        }
    }

    /// <summary>Apoyos de todas las patas desde que se armó.</summary>
    public long Touchdowns
    {
        get
        {
            long n = 0;
            foreach (var f in _feet)
            {
                n += f.Touchdowns;
            }
            return n;
        }
    }

    /// <summary>
    /// Pata que tiene que estar apoyada para que [leg] pueda levantar.
    /// Patas en orden: 0 delantera izq., 1 delantera der., 2 trasera izq.,
    /// 3 trasera der. (las bípedas solo 0 y 1).
    /// </summary>
    public DartList<long> Blockers(long leg)
    {
        if (LegCount == 2)
        {
            return _pair[leg & 1];
        }
        if (LegCount != 4)
        {
            // Muchas patas: los vecinos.
            return DartList<long>.Of(new long[] { D.Mod((leg + 1), LegCount), D.Mod((leg + LegCount - 1), LegCount) });
        }
        switch (Gait)
        {
            case var c7_ when c7_ == global::Worldloom.Features.Creatures.Domain.Body.Gait.Walk:
                // De a una: ninguna otra puede estar en el aire.
                return _walk[leg];
            case var c8_ when c8_ == global::Worldloom.Features.Creatures.Domain.Body.Gait.Trot && Bounds:
                return (leg < 2) ? DartList<long>.Unmodifiable(new long[] { 2L, 3L }) : DartList<long>.Unmodifiable(new long[] { 0L, 1L });
            case var c9_ when c9_ == global::Worldloom.Features.Creatures.Domain.Body.Gait.Trot:
                // En diagonal: 0 con 3 y 1 con 2. Bloquean las de la otra diagonal.
                return ((leg == 0) || (leg == 3)) ? DartList<long>.Unmodifiable(new long[] { 1L, 2L }) : DartList<long>.Unmodifiable(new long[] { 0L, 3L });
            case var c10_ when c10_ == global::Worldloom.Features.Creatures.Domain.Body.Gait.Gallop:
                // Delanteras juntas y traseras juntas.
                return (leg < 2) ? DartList<long>.Unmodifiable(new long[] { 2L, 3L }) : DartList<long>.Unmodifiable(new long[] { 0L, 1L });
            default: throw new DartStateError("switch");
        }
    }

    /// <summary>
    /// Decide qué pies levantan este paso. [ideal] es el punto ideal de cada
    /// pie ya proyectado al suelo; [pickTarget] elige el apoyo final (puede
    /// corregirlo para evitar agua honda o rocas).
    /// </summary>
    public void Update(double dt, DartList<FootState> feet, DartList<Vector3> ideal, double speed, Vector3 up, System.Func<long, Vector3, Vector3> pickTarget = null, bool phased = true, System.Func<Vector3, double> heightOf = null)
    {
        _feet = feet;
        Gait = GaitFor(speed, LegLength, Gait);
        double stride = StrideFor(speed);
        double swing = phased ? SwingTimeFor(speed) : WalkSwingTimeFor(speed);
        for (long i = 0; i < feet.Length; i++)
        {
            var f = feet[i];
            f.Advance(dt, up);
            // En vuelo, nunca bajo el suelo: la zancada larga pasa sobre lomas.
            if ((heightOf is not null) && f.Swinging && f.Climb)
            {
                double h = heightOf(f.Position);
                if (h < 0.01)
                {
                    f.Raise(0.01 - h, up);
                }
            }
        }
        // Trote y galope (§4.3.1): cada pata despega a su hora del ciclo, para
        // pisar en su tiempo. El paso sigue siendo por distancia.
        double was = Phase;
        Phase = D.Mod((Phase + CyclesFor(speed) * dt), 1.0);
        if (phased && (Gait != global::Worldloom.Features.Creatures.Domain.Body.Gait.Walk))
        {
            double away = 1L - DutyFor(speed);
            // Más alto con la zancada, pero nunca más de 0,3 × la pata: más
            // arriba el pie llega a la cadera y la rodilla se dobla de golpe.
            double arc = System.Math.Min(LegLength * 0.3, LegLength * 0.18 + stride * 0.15);
            bool any = false;
            for (long i = 0; i < feet.Length; i++)
            {
                var f = feet[i];
                if (f.Swinging)
                {
                    continue;
                }
                double far = _flat(f.Planted, ideal[i], up);
                double lift = D.Mod((TouchAt(i) - away), 1.0);
                bool crossed = (was <= Phase) ? (lift > was && lift <= Phase) : (lift > was || lift <= Phase);
                // Sin moverse (gira en el lugar) no pisa por la hora: por distancia.
                if ((!(crossed && far > 0.25 * stride * DutyFor(speed))) && far < stride * 2.2)
                {
                    continue;
                }
                var target = (pickTarget is { } t11_ ? t11_(i, ideal[i]) : default(Vector3)) ?? ideal[i];
                f.Lift(target, swing, arc, climb: true, soft: SoftFor(target.DistanceTo(f.Planted)));
                any = true;
            }
            if (any || System.Math.Abs(speed) > 0.3 * LegLength)
            {
                return;
            }
        }
        // El pie más atrasado respecto de su ideal elige primero.
        // (Orden por inserción sobre una lista fija: sin basura por paso.)
        var order = _order;
        if (order.Length != feet.Length)
        {
            order.Clear();
            order.AddAll(DartList<long>.Generate(feet.Length, (long i) => i));
        }
        for (long k = 0; k < order.Length; k++)
        {
            order[k] = k;
        }
        for (long k = 1; k < order.Length; k++)
        {
            long v = order[k];
            double dv = feet[v].Planted.DistanceToSquared(ideal[v]);
            long m = k - 1;
            while (m >= 0 && feet[order[m]].Planted.DistanceToSquared(ideal[order[m]]) < dv)
            {
                order[m + 1] = order[m];
                m--;
            }
            order[m + 1] = v;
        }
        foreach (long i in order)
        {
            var f = feet[i];
            if (f.Swinging)
            {
                continue;
            }
            double far = _flat(f.Planted, ideal[i], up);
            // Quieta pide más: el cuerpo se mece con cada paso y, en una loma,
            // eso volvía a mover el ideal y daba pasos en el lugar sin fin.
            bool still = System.Math.Abs(speed) < 0.05 * LegLength;
            if (far < stride * (still ? (double)(1.6) : (double)(1L)))
            {
                continue;
            }
            if (still && f.Resting < 1.0)
            {
                continue;
            }
            bool blocked = false;
            foreach (long b in Blockers(i))
            {
                if (b < feet.Length && feet[b].Swinging)
                {
                    blocked = true;
                    break;
                }
            }
            // Si se quedó muy atrás (un tirón), levanta igual: nunca arrastra.
            if (blocked && far < stride * 2.2)
            {
                continue;
            }
            var target = (pickTarget is { } t12_ ? t12_(i, ideal[i]) : default(Vector3)) ?? ideal[i];
            f.Lift(target, swing, LegLength * 0.18 + far * 0.15);
        }
    }

    /// <summary>
    /// Distancia en planta de [a] a [b]: la altura del ideal es la del
    /// plano aproximado del suelo y en una loma no coincide con la real;
    /// contarla hacía dar pasos en el lugar, uno tras otro.
    /// </summary>
    public static double _flat(Vector3 a, Vector3 b, Vector3 up)
    {
        double dx = a.X - b.X;
        double dy = a.Y - b.Y;
        double dz = a.Z - b.Z;
        double v = dx * up.X + dy * up.Y + dz * up.Z;
        return System.Math.Sqrt(System.Math.Max(0.0, dx * dx + dy * dy + dz * dz - v * v));
    }

    /// <summary>Cuántos pies van en el aire.</summary>
    public static long Airborne(DartList<FootState> feet)
    {
        return feet.Where((FootState f) => f.Swinging).Length;
    }
}
public static partial class LegIkLib
{

    /// <summary>
    /// IK analítica de dos huesos (`criaturas.md` §4.3), ley del coseno.
    ///
    /// Dada la cadera, el objetivo del pie, el largo del muslo [upper] y de la
    /// pierna [lower], devuelve la rodilla. La rodilla queda en el plano que
    /// contiene [pole] (hacia dónde dobla: adelante en las traseras, atrás en
    /// las delanteras de un cuadrúpedo). Si el objetivo no alcanza, la pata
    /// se estira recta hacia él. Nunca devuelve NaN.
    /// </summary>
    public static Vector3 SolveTwoBone(Vector3 hip, Vector3 target, double upper, double lower, Vector3 pole, Vector3 @out = null)
    {
        // Todo en escalares: sin Vector3 nuevos por paso (§10, sin basura).
        double dx = target.X - hip.X;
        double dy = target.Y - hip.Y;
        double dz = target.Z - hip.Z;
        double dist = System.Math.Sqrt(dx * dx + dy * dy + dz * dz);
        if (dist > 1e-9)
        {
            dx /= dist;
            dy /= dist;
            dz /= dist;
        }
        else
        {
            dx = 0.0;
            dy = -1.0;
            dz = 0.0;
        }
        double reach = upper + lower;
        dist = D.Clamp((double)dist, System.Math.Max(1e-6, System.Math.Abs((upper - lower)) + 1e-6), reach);
        // Ángulo en la cadera entre la dirección al pie y el muslo.
        double cosA = D.Clamp((double)((upper * upper + dist * dist - lower * lower) / (2L * upper * dist)), -1.0, 1.0);
        double sinA = System.Math.Sqrt(1L - cosA * cosA);
        // Dirección hacia la que dobla: el polo sin su parte a lo largo de dir.
        double pd = pole.X * dx + pole.Y * dy + pole.Z * dz;
        double bx = pole.X - dx * pd;
        double by = pole.Y - dy * pd;
        double bz = pole.Z - dz * pd;
        double bl = bx * bx + by * by + bz * bz;
        if (bl < 1e-12)
        {
            // El polo es paralelo: cualquier perpendicular sirve.
            if (System.Math.Abs(dx) < 0.9)
            {
                bx = 0.0;
                by = dz;
                bz = -dy;
                // dir × (1, 0, 0)
            }
            else
            {
                bx = dy;
                by = -dx;
                bz = 0.0;
                // dir × (0, 0, 1)
            }
            bl = bx * bx + by * by + bz * bz;
        }
        bl = System.Math.Sqrt(bl);
        bx /= bl;
        by /= bl;
        bz /= bl;
        var o = @out ?? new Vector3(default(Vector3.CtorZero));
        o.SetValues(hip.X + (dx * cosA + bx * sinA) * upper, hip.Y + (dy * cosA + by * sinA) * upper, hip.Z + (dz * cosA + bz * sinA) * upper);
        return o;
    }
}
