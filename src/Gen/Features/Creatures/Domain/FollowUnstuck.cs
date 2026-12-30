// Traducido de features/creatures/domain/follow_unstuck.dart.
#nullable disable
namespace Worldloom.Features.Creatures.Domain;


/// <summary>
/// Qué hace la compañera que te sigue si queda trabada contra algo
/// sólido (`criaturas.md` §7.2). Dart puro.
/// </summary>
public sealed partial class UnstuckAction : DartEnum
{
    /// <summary>Sigue derecho hacia su puesto.</summary>
    public static readonly UnstuckAction None = new("none", 0);
    /// <summary>Rodea: va de costado ([FollowUnstuck.steer]) un rato.</summary>
    public static readonly UnstuckAction Detour = new("detour", 1);
    /// <summary>Salta hacia su puesto, sin chocar mientras está en el aire.</summary>
    public static readonly UnstuckAction Hop = new("hop", 2);
    /// <summary>Aparece al lado del jugador con el fundido de luz.</summary>
    public static readonly UnstuckAction Reappear = new("reappear", 3);

    public static readonly DartList<UnstuckAction> Values = DartList<UnstuckAction>.Unmodifiable(new UnstuckAction[] { None, Detour, Hop, Reappear });

    private UnstuckAction(string enumName, long enumIndex) : base(enumName, enumIndex) { }
}

/// <summary>
/// Si quiere moverse y en [stuckTime] s no se acerca [progress] u a su
/// puesto, prueba en orden: rodear por un costado, saltar y, al final,
/// aparecer al lado del jugador. Al avanzar o llegar, vuelve a empezar.
/// </summary>
public partial class FollowUnstuck
{
    /// <summary>Segundos sin avanzar para darla por trabada.</summary>
    public const double StuckTime = 3.0;
    /// <summary>Cuánto tiene que acercarse (u) para que cuente como avance.</summary>
    public const double Progress = 0.25;
    /// <summary>Cuánto dura el rodeo (s) y cuánto se abre del camino (rad, 75°).</summary>
    public const double DetourTime = 1.5;
    /// <summary>Cuánto dura el rodeo (s) y cuánto se abre del camino (rad, 75°).</summary>
    public const double DetourAngle = 1.3089969389957472;
    /// <summary>Cuánto dura el salto (s): el saltito de siempre.</summary>
    public const double HopTime = 0.9;
    /// <summary>Más cerca que esto (u) de su puesto, llegó.</summary>
    public const double Arrived = 1.0;
    public double _stuck = 0.0;
    public double _best = DartDouble.Infinity;
    public double _detour = 0.0;
    public double _hop = 0.0;
    public long _tries = 0;
    public long _side = 1;

    /// <summary>Cuántas veces se trabó seguidas (0: ninguna).</summary>
    public long Tries
    {
        get => _tries;
    }

    /// <summary>Saltando: el cuerpo no choca.</summary>
    public bool Hopping
    {
        get => _hop > 0L;
    }

    /// <summary>Rodeando: hacia qué lado (+1 izquierda, −1 derecha), o 0.</summary>
    public long DetourSide
    {
        get => (_detour > 0L) ? _side : 0L;
    }

    public void Reset()
    {
        _stuck = 0.0;
        _best = DartDouble.Infinity;
        _detour = 0.0;
        _hop = 0.0;
        _tries = 0L;
    }

    /// <summary>
    /// Un paso de [dt] s. [distance]: lo que le falta a su puesto (en
    /// planta); [moving]: si quiere moverse. Devuelve lo que empieza ahora
    /// (o [UnstuckAction.none]).
    /// </summary>
    public UnstuckAction Step(double dt, double distance, bool moving)
    {
        if (_detour > 0L)
        {
            _detour = System.Math.Max(0.0, _detour - dt);
        }
        if (_hop > 0L)
        {
            _hop = System.Math.Max(0.0, _hop - dt);
        }
        if (distance < Arrived)
        {
            Reset();
            return UnstuckAction.None;
        }
        if (distance < _best - Progress)
        {
            _best = distance;
            _stuck = 0.0;
            // Avanzó de verdad (no solo el rodeo): todo vuelve a empezar.
            if (_detour <= 0L && _hop <= 0L)
            {
                _tries = 0L;
            }
            return UnstuckAction.None;
        }
        if ((!moving) || _hop > 0L)
        {
            return UnstuckAction.None;
        }
        _stuck += dt;
        if (_stuck < StuckTime)
        {
            return UnstuckAction.None;
        }
        _stuck = 0.0;
        _best = distance;
        _tries++;
        switch (_tries)
        {
            case 1:
                _side = -_side;
                _detour = DetourTime;
                return UnstuckAction.Detour;
            case 2:
                _hop = HopTime;
                return UnstuckAction.Hop;
            default:
                Reset();
                return UnstuckAction.Reappear;
        }
    }

    /// <summary>
    /// La dirección (tangente, unitaria) en que tiene que ir: hacia [to]
    /// o, rodeando, abierta [detourAngle] hacia el costado.
    /// </summary>
    public Vector3 Steer(Vector3 to, Vector3 up)
    {
        var t = to - (up * to.Dot(up));
        if (t.Length2 < 1e-12)
        {
            return new Vector3(default(Vector3.CtorZero));
        }
        t.Normalize();
        if (_detour <= 0L)
        {
            return t;
        }
        var side = up.Cross(t);
        side.Scale((double)_side);
        var o1_ = ((t * System.Math.Cos(DetourAngle)) + (side * System.Math.Sin(DetourAngle)));
        o1_.Normalize();
        return o1_;
    }
}
