// Traducido de features/combat/domain/wild_strike.dart.
#nullable disable
namespace Worldloom.Features.Combat.Domain;


/// <summary>Fase del tajo de una salvaje (`combate.md` §2.1).</summary>
public sealed partial class StrikePhase : DartEnum
{
    public static readonly StrikePhase Warn = new("warn", 0);
    public static readonly StrikePhase Charge = new("charge", 1);
    public static readonly StrikePhase Windup = new("windup", 2);
    public static readonly StrikePhase Lunge = new("lunge", 3);
    public static readonly StrikePhase Recover = new("recover", 4);
    public static readonly StrikePhase Done = new("done", 5);

    public static readonly DartList<StrikePhase> Values = DartList<StrikePhase>.Unmodifiable(new StrikePhase[] { Warn, Charge, Windup, Lunge, Recover, Done });

    private StrikePhase(string enumName, long enumIndex) : base(enumName, enumIndex) { }
}

/// <summary>Cómo terminó (para el aviso y los tests).</summary>
public sealed partial class StrikeEnd : DartEnum
{
    public static readonly StrikeEnd None = new("none", 0);
    public static readonly StrikeEnd Calmed = new("calmed", 1);
    public static readonly StrikeEnd GaveUp = new("gaveUp", 2);
    public static readonly StrikeEnd TooHigh = new("tooHigh", 3);
    public static readonly StrikeEnd Missed = new("missed", 4);
    public static readonly StrikeEnd Hit = new("hit", 5);

    public static readonly DartList<StrikeEnd> Values = DartList<StrikeEnd>.Unmodifiable(new StrikeEnd[] { None, Calmed, GaveUp, TooHigh, Missed, Hit });

    private StrikeEnd(string enumName, long enumIndex) : base(enumName, enumIndex) { }
}

/// <summary>
/// «Si ella me pega, empieza ella, con un tajo» (`combate.md` §2.1): la
/// territorial asustada advierte 3 s, carga si sigues cerca y a su
/// altura, anticipa 0,7 s con una marca y lanza el tajo. La zona se abre
/// solo si conecta. La nocturna que te busca ([hunting]) carga sin
/// advertir y repite tras fallar.
///
/// Dart puro: el controlador le pasa posiciones y mueve el cuerpo hacia
/// [goal] a [speed] mirando a [look]. Sin `new Vector3` por paso.
/// </summary>
public partial class WildStrike
{
    public const double WarnTime = 3.0;
    public const double Feint = 1.5;
    public const double CalmDistance = 12.0;
    public const double ChargeDistance = 8.0;
    public const double ChargeTime = 4.0;
    public const double GiveUpDistance = 16.0;
    public const double HuntLose = 30.0;
    public const double WindupTime = 0.7;
    public const double LungeTime = 0.3;
    public const double RecoverTime = 1.5;
    public const double MarkRadius = 1.6;
    public const double LungeSpeed = 8.0;
    public const double StepBack = 0.3;
    /// <summary>Paso máximo de la lógica (física a paso fijo).</summary>
    public const double MaxStep = 0.03333333333333333;
    /// <summary>Como mucho tantas a la vez (sumando nocturnas).</summary>
    public const long MaxAtOnce = 2;
    /// <summary>La criatura (clave del controlador de criaturas).</summary>
    public readonly string Key;
    /// <summary>Su tamaño (alcance y altura del tajo).</summary>
    public readonly double Size;
    /// <summary>
    /// Nocturna que te busca (§9): sin advertencia, sin tope de carga y
    /// repite mientras estés a &lt; [huntLose].
    /// </summary>
    public readonly bool Hunting;
    public StrikePhase Phase;
    public double Timer;
    public StrikeEnd End = StrikeEnd.None;
    /// <summary>Dónde cae el tajo (fijo al empezar a anticipar).</summary>
    public readonly Vector3 Mark = new Vector3(default(Vector3.CtorZero));
    /// <summary>Lo que pide al cuerpo: meta, rapidez (u/s) y a dónde mirar.</summary>
    public readonly Vector3 Goal = new Vector3(default(Vector3.CtorZero));
    public readonly Vector3 Look = new Vector3(default(Vector3.CtorZero));
    public double Speed = 0.0;
    // Sin basura por paso.
    public readonly Vector3 _anchor = new Vector3(default(Vector3.CtorZero));
    public readonly Vector3 _dir = new Vector3(default(Vector3.CtorZero));
    public readonly Vector3 _flat = new Vector3(default(Vector3.CtorZero));
    public bool _anchored = false;

    public WildStrike(string key, double size, bool hunting = false)
    {
        this.Key = key;
        this.Size = size;
        this.Hunting = hunting;
        this.Phase = hunting ? StrikePhase.Charge : StrikePhase.Warn;
        this.Timer = hunting ? 0.0 : WarnTime;
    }

    /// <summary>Alcance horizontal desde su centro para empezar el tajo (u).</summary>
    public static double ReachFor(double size)
    {
        return 1.6 + 0.6 * size;
    }

    /// <summary>Hasta qué altura sobre el suelo llega el tajo (u).</summary>
    public static double HeightFor(double size)
    {
        return 1.2 + 0.8 * size;
    }

    public double Reach
    {
        get => ReachFor(Size);
    }

    public double Height
    {
        get => HeightFor(Size);
    }

    /// <summary>Se agacha (anticipación): el cuerpo baja el anca.</summary>
    public bool Crouched
    {
        get => Phase == StrikePhase.Windup;
    }

    /// <summary>0–1 de la anticipación (para la marca que se llena).</summary>
    public double WindupProgress
    {
        get => (Phase == StrikePhase.Windup) ? 1L - (Timer / WindupTime) : 0.0;
    }

    public bool Finished
    {
        get => Phase == StrikePhase.Done;
    }

    /// <summary>
    /// Avanza [dt] (en pasos de ≤ [maxStep]). [me]: centro de la criatura;
    /// [player] y [playerAlt]: el jugador y su altura sobre el suelo; [up]:
    /// arriba local. Devuelve true en el paso en que el tajo cae (el
    /// controlador decide con [hits] si conectó y llama a [resolve]).
    /// </summary>
    public bool Step(double dt, Vector3 me, Vector3 player, double playerAlt, Vector3 up, double runSpeed)
    {
        bool struck = false;
        double left = dt;
        while (left > 1e-9 && (!Finished))
        {
            double h = System.Math.Min(left, MaxStep);
            left -= h;
            if (_tick(h, me, player, playerAlt, up, runSpeed))
            {
                struck = true;
            }
            if (struck)
            {
                break;
            }
            // el controlador resuelve antes de seguir
        }
        return struck;
    }

    public bool _tick(double dt, Vector3 me, Vector3 player, double alt, Vector3 up, double runSpeed)
    {
        // Hacia el jugador, en el plano del suelo.
        var o1_ = _flat;
        o1_.SetFrom(player);
        o1_.Sub(me);
        _flat.AddScaled(up, -_flat.Dot(up));
        double d = _flat.Length;
        if (d > 1e-6)
        {
            var o2_ = _dir;
            o2_.SetFrom(_flat);
            o2_.Scale(1L / d);
        }
        Look.SetFrom(player);
        bool high = alt > Height;
        switch (Phase)
        {
            case var c3_ when c3_ == StrikePhase.Warn:
                if (!_anchored)
                {
                    _anchor.SetFrom(me);
                    _anchored = true;
                }
                // Amago: avanza 1,5 u hacia ti y se planta.
                var o4_ = Goal;
                o4_.SetFrom(_anchor);
                o4_.AddScaled(_dir, Feint);
                Speed = 2.0;
                Timer -= dt;
                if (d > CalmDistance)
                {
                    _finish(StrikeEnd.Calmed);
                }
                else if (Timer <= 0L)
                {
                    if (high)
                    {
                        _finish(StrikeEnd.TooHigh);
                    }
                    else if (d <= ChargeDistance)
                    {
                        Phase = StrikePhase.Charge;
                        Timer = ChargeTime;
                    }
                    else
                    {
                        _finish(StrikeEnd.Calmed);
                    }
                }
                break;
            case var c5_ when c5_ == StrikePhase.Charge:
                Goal.SetFrom(player);
                Speed = runSpeed;
                if (!Hunting)
                {
                    Timer -= dt;
                }
                if (d > (Hunting ? HuntLose : GiveUpDistance) || ((!Hunting) && Timer <= 0L))
                {
                    _finish(StrikeEnd.GaveUp);
                }
                else if (d <= Reach && (!high))
                {
                    Phase = StrikePhase.Windup;
                    Timer = WindupTime;
                    Mark.SetFrom(player);
                    Mark.AddScaled(up, -alt);
                    // en el suelo
                    // Se frena y retrocede un poco (anticipación).
                    var o6_ = Goal;
                    o6_.SetFrom(me);
                    o6_.AddScaled(_dir, -StepBack);
                    Speed = 1.0;
                }
                break;
            case var c7_ when c7_ == StrikePhase.Windup:
                Timer -= dt;
                if (Timer <= 0L)
                {
                    Phase = StrikePhase.Lunge;
                    Timer = LungeTime;
                    // Se lanza a la marca y un poco más allá.
                    var o8_ = _flat;
                    o8_.SetFrom(Mark);
                    o8_.Sub(me);
                    _flat.AddScaled(up, -_flat.Dot(up));
                    double l = _flat.Length;
                    Goal.SetFrom(Mark);
                    if (l > 1e-6)
                    {
                        Goal.AddScaled(_flat, 1L / l);
                    }
                    Speed = LungeSpeed;
                }
                break;
            case var c9_ when c9_ == StrikePhase.Lunge:
                Timer -= dt;
                if (Timer <= 0L)
                {
                    Phase = StrikePhase.Recover;
                    Timer = RecoverTime;
                    return true;
                }
                break;
            case var c10_ when c10_ == StrikePhase.Recover:
                var o11_ = Goal;
                o11_.SetFrom(me);
                o11_.AddScaled(_dir, -2.0);
                Speed = 1.0;
                Timer -= dt;
                if (Timer <= 0L)
                {
                    if (Hunting && (End == StrikeEnd.Missed))
                    {
                        Phase = StrikePhase.Charge;
                        End = StrikeEnd.None;
                    }
                    else
                    {
                        Phase = StrikePhase.Done;
                    }
                }
                break;
            case var c12_ when c12_ == StrikePhase.Done:
                break;
            default: throw new DartStateError("switch");
        }
        return false;
    }

    /// <summary>
    /// Si el tajo conecta: estás a ≤ [markRadius] + [targetRadius] de la
    /// marca (en el plano), a su altura y sin esquivar.
    /// </summary>
    public bool Hits(Vector3 player, double playerAlt, Vector3 up, bool dodging, double targetRadius = 0.3)
    {
        if (dodging || playerAlt > Height)
        {
            return false;
        }
        var o13_ = _flat;
        o13_.SetFrom(player);
        o13_.Sub(Mark);
        _flat.AddScaled(up, -_flat.Dot(up));
        return _flat.Length <= MarkRadius + targetRadius;
    }

    /// <summary>Anota cómo terminó el tajo (conectó o no).</summary>
    public void Resolve(bool hit)
    {
        End = hit ? StrikeEnd.Hit : StrikeEnd.Missed;
        if (hit)
        {
            Phase = StrikePhase.Done;
        }
    }

    /// <summary>Desiste (sin con qué pelear, empezó otra pelea, de día…).</summary>
    public void Cancel()
    {
        _finish(StrikeEnd.GaveUp);
    }

    public void _finish(StrikeEnd e)
    {
        End = e;
        Phase = StrikePhase.Done;
        Speed = 0.0;
    }
}
