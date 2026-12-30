// Traducido de features/combat/domain/arm_dummy.dart.
#nullable disable
namespace Worldloom.Features.Combat.Domain;


/// <summary>
/// El muñeco de brazo del claro de práctica (`tutorial_combate.md` §3):
/// barre al frente con ritmo fijo, solo si estás cerca y de frente. No
/// quita vida, solo un poco de estamina (lo resuelve el controlador).
/// Dart puro.
///
/// Dueño, 2026-12-15: «se mueve medio raro» y no quedaba claro cómo
/// esquivarlo. Ahora el golpe es lento y legible: quieto con el brazo
/// colgando; **aviso** de [windup] s (se alza, tiembla y brilla); un
/// **barrido** simple de lado a lado al frente en [swingTime] s, que pega
/// a la mitad. Cualquier esquiva durante el aviso o la primera mitad del
/// barrido lo esquiva ([noteDodge]), hacia el lado que sea.
/// </summary>
public partial class ArmDummy
{
    /// <summary>
    /// Un barrido cada [period] s, con [windup] s de aviso; el barrido dura
    /// [swingTime] s y pega a la mitad.
    /// </summary>
    public const double Period = 3.0;
    /// <summary>
    /// Un barrido cada [period] s, con [windup] s de aviso; el barrido dura
    /// [swingTime] s y pega a la mitad.
    /// </summary>
    public const double Windup = 0.6;
    /// <summary>
    /// Un barrido cada [period] s, con [windup] s de aviso; el barrido dura
    /// [swingTime] s y pega a la mitad.
    /// </summary>
    public const double SwingTime = 0.35;
    /// <summary>El brazo llega arriba en esta parte del aviso y ahí se queda.</summary>
    public const double RaiseIn = 0.25;
    /// <summary>Alcance del brazo (u), su arco (grados) y desde dónde se despierta.</summary>
    public const double Reach = 1.6;
    /// <summary>Alcance del brazo (u), su arco (grados) y desde dónde se despierta.</summary>
    public const double ArcDeg = 90.0;
    /// <summary>Alcance del brazo (u), su arco (grados) y desde dónde se despierta.</summary>
    public const double WakeRange = 3.0;
    /// <summary>Su peso para la guardia (como una salvaje de nivel 1).</summary>
    public const double Weight = 1.0;
    /// <summary>Su peso para la guardia (como una salvaje de nivel 1).</summary>
    public const long Level = 1;
    /// <summary>
    /// Lo que cuesta de estamina un barrido que te da de lleno (la vida no
    /// baja, §3): poco; si te pega, solo hay que repetir.
    /// </summary>
    public const double HitStamina = 8.0;
    public const double _strike = 0.175;
    /// <summary>Reloj desde que te vio (s); 0 mientras está quieto.</summary>
    public double T = 0.0;
    /// <summary>Esquivaste durante este aviso (se borra al pegar).</summary>
    public bool DodgeSeen = false;

    /// <summary>
    /// Avanza [dt]. [awake]: estás cerca y de frente; si no, se queda
    /// quieto y empieza de nuevo (salvo a mitad de un golpe). true en el instante del golpe (a la
    /// mitad del barrido).
    ///
    /// Un golpe que ya avisó **sigue** aunque te alejes: si esquivaste hacia
    /// atrás y saliste del alcance, igual cuenta como esquivado.
    /// </summary>
    public bool Step(double dt, bool awake)
    {
        if ((!awake) && Warning <= 0L && Swing <= 0L)
        {
            T = 0.0;
            DodgeSeen = false;
            return false;
        }
        double before = T;
        T += dt;
        if (T - _strike < Period)
        {
            return false;
        }
        return D.Floor(((T - _strike) / Period)) > D.Floor(((before - _strike) / Period));
    }

    /// <summary>Cuánto del aviso pasó (0–1; 0 fuera del aviso).</summary>
    public double Warning
    {
        get
        {
            if (T <= 0L)
            {
                return 0.0;
            }
            double toHit = Period - (D.Mod(T, Period));
            return (toHit <= Windup) ? 1L - (toHit / Windup) : 0.0;
        }
    }

    /// <summary>
    /// Cuánto tiene el brazo alzado (0 colgando, 1 arriba): sube rápido al
    /// empezar el aviso y se queda arriba temblando.
    /// </summary>
    public double Raise
    {
        get => D.Clamp((double)(Warning / RaiseIn), 0.0, 1.0);
    }

    /// <summary>El barrido (0–1; 0 si no está barriendo).</summary>
    public double Swing
    {
        get
        {
            if (T < Period)
            {
                return 0.0;
            }
            double since = D.Mod(T, Period);
            return (since < SwingTime) ? since / SwingTime : 0.0;
        }
    }

    /// <summary>
    /// Esquivaste ahora: si es durante el aviso o antes de que el barrido
    /// llegue al frente, este golpe queda esquivado.
    /// </summary>
    public void NoteDodge()
    {
        if (Warning > 0L || (Swing > 0L && Swing < 0.5))
        {
            DodgeSeen = true;
        }
    }
}
