// Traducido de features/villages/domain/guardian_mood.dart.
#nullable disable
namespace Worldloom.Features.Villages.Domain;


/// <summary>En qué está un guardián de santuario (`aldeas_y_liga.md` §9.4).</summary>
public sealed partial class GuardianState : DartEnum
{
    /// <summary>Nadie cerca: echado (o enroscado), respira y mira alrededor.</summary>
    public static readonly GuardianState Rest = new("rest", 0);
    /// <summary>Te notó: se levanta y se sacude (o alza la cabeza) ~1,2 s.</summary>
    public static readonly GuardianState Rise = new("rise", 1);
    /// <summary>Te mira, gira el cuerpo hacia ti y espera la E.</summary>
    public static readonly GuardianState Watch = new("watch", 2);

    public static readonly DartList<GuardianState> Values = DartList<GuardianState>.Unmodifiable(new GuardianState[] { Rest, Rise, Watch });

    private GuardianState(string enumName, long enumIndex) : base(enumName, enumIndex) { }
}

/// <summary>
/// Lo que el guardián quiere hacer en este paso: el controlador lo pasa
/// al cuerpo (gesto, adónde mira, si gira hacia el jugador).
/// </summary>
public partial class GuardianIntent
{
    /// <summary>Acaba de notarte (un aviso y el gesto, una vez por acercamiento).</summary>
    public bool Noticed = false;
    /// <summary>Mirar al jugador (si no, mira hacia [idleYaw] / [idlePitch]).</summary>
    public bool LookAtPlayer = false;
    /// <summary>Girar el cuerpo hacia el jugador (pasos cortos en el lugar).</summary>
    public bool FacePlayer = false;
    /// <summary>Echado (true) o de pie.</summary>
    public bool Resting = true;
    /// <summary>Sacudirse (el gesto de alzarse).</summary>
    public bool Shake = false;
    /// <summary>
    /// Mirada de reposo: giro a los lados y arriba-abajo respecto del
    /// cuerpo (rad).
    /// </summary>
    public double IdleYaw = 0.0;
    /// <summary>
    /// Mirada de reposo: giro a los lados y arriba-abajo respecto del
    /// cuerpo (rad).
    /// </summary>
    public double IdlePitch = 0.0;

    public GuardianIntent()
    {
    }
}

/// <summary>
/// La conducta de un guardián de santuario (`aldeas_y_liga.md` §9.4):
/// aunque nadie se acerque respira y mira alrededor; al acercarte te nota,
/// se alza con un gesto, te mira y gira hacia ti. Al alejarte vuelve a
/// echarse. Dart puro y determinista (semilla).
/// </summary>
public partial class GuardianMood
{
    /// <summary>
    /// A esta distancia te nota; más allá de [forgetRadius] vuelve a echarse
    /// (histéresis: no parpadea en el borde).
    /// </summary>
    public const double NoticeRadius = 28.0;
    /// <summary>
    /// A esta distancia te nota; más allá de [forgetRadius] vuelve a echarse
    /// (histéresis: no parpadea en el borde).
    /// </summary>
    public const double ForgetRadius = 42.0;
    /// <summary>Lo que dura el gesto de alzarse (s).</summary>
    public const double RiseTime = 1.2;
    public readonly DartRandom _rng;
    public GuardianState State = GuardianState.Rest;
    public double _t = 0.0;
    public double _lookLeft = 0.0;
    public double _yaw = 0.0;
    public double _pitch = 0.0;
    public readonly GuardianIntent Intent = new GuardianIntent();

    public GuardianMood(long seed)
    {
        this._rng = new DartRandom(seed);
        _pickLook();
    }

    public void _pickLook()
    {
        _lookLeft = 2.5 + _rng.NextDouble() * 3L;
        // Casi siempre hacia los lados; a veces al frente o al cielo.
        _yaw = (_rng.NextDouble() * 2L - 1L) * 1.2;
        _pitch = (_rng.NextDouble() < 0.2) ? 0.35 : (_rng.NextDouble() - 0.5) * 0.3;
    }

    /// <summary>
    /// Avanza [dt] con el jugador a [distance] u. [facingError]: ángulo (rad)
    /// entre adónde mira el cuerpo y el jugador.
    /// </summary>
    public GuardianIntent Step(double dt, double distance, double facingError)
    {
        _t += dt;
        var i = Intent;
        i.Noticed = false;
        switch (State)
        {
            case var c1_ when c1_ == GuardianState.Rest:
                if (distance < NoticeRadius)
                {
                    State = GuardianState.Rise;
                    _t = 0.0;
                    i.Noticed = true;
                }
                break;
            case var c2_ when c2_ == GuardianState.Rise:
                if (_t >= RiseTime)
                {
                    State = GuardianState.Watch;
                    _t = 0.0;
                }
                break;
            case var c3_ when c3_ == GuardianState.Watch:
                if (distance > ForgetRadius)
                {
                    State = GuardianState.Rest;
                    _t = 0.0;
                    _pickLook();
                }
                break;
            default: throw new DartStateError("switch");
        }
        _lookLeft -= dt;
        if (_lookLeft <= 0L)
        {
            _pickLook();
        }
        i.Resting = State == GuardianState.Rest;
        // Se sacude a mitad del gesto, ya de pie.
        i.Shake = (State == GuardianState.Rise) && _t >= 0.4 && _t < 0.4 + dt;
        i.LookAtPlayer = State != GuardianState.Rest;
        i.FacePlayer = (State == GuardianState.Watch) && facingError > 0.5;
        i.IdleYaw = _yaw;
        i.IdlePitch = _pitch;
        return i;
    }
}
