// Traducido de features/fishing/domain/rod_aim.dart.
#nullable disable
namespace Worldloom.Features.Fishing.Domain;


/// <summary>
/// Hacia dónde apunta la caña en la mano de la vista mientras pescas
/// (`pesca_y_cocina.md` §4.2.3), en los ejes de la cámara: [elevation]
/// es el ángulo sobre el adelante (0 = horizontal, π/2 = vertical) y
/// [side] el ángulo hacia la derecha de la pantalla (positivo = derecha).
/// Lo suaviza [RodAim.step]; la vista solo lo convierte en giro.
/// </summary>
public partial class RodAim
{
    /// <summary>Elevación con la línea afuera y sin pelea.</summary>
    public const double RestElevation = 0.55;
    /// <summary>
    /// Cuánto sube al cargar el lance a tope (la caña atrás, sin salirse
    /// de la vista; §4.2.5).
    /// </summary>
    public const double ChargeLift = 0.5;
    /// <summary>
    /// Hacia el centro de la pantalla (rad, negativo = izquierda): la
    /// punta queda a la vista.
    /// </summary>
    public const double CenterBias = -0.12;
    /// <summary>Latigazo del lance (§4.2.5): cuánto baja y cuánto dura.</summary>
    public const double WhipDip = 0.35;
    /// <summary>Latigazo del lance (§4.2.5): cuánto baja y cuánto dura.</summary>
    public const double WhipSec = 0.45;
    /// <summary>Punta doblada hacia el sedal (rad por unidad de tensión).</summary>
    public const double TipBend = 0.9;
    /// <summary>Peleando: sube un poco; más al recoger; la tensión la baja.</summary>
    public const double FightLift = 0.1;
    /// <summary>Peleando: sube un poco; más al recoger; la tensión la baja.</summary>
    public const double ReelLift = 0.25;
    /// <summary>Peleando: sube un poco; más al recoger; la tensión la baja.</summary>
    public const double TensionDrop = 0.3;
    /// <summary>Cuánto se dobla hacia el lado al que jalas (rad por unidad de jalar).</summary>
    public const double SideBend = 0.35;
    /// <summary>Temblor con la tensión en rojo (rad) y su ritmo (rad/s).</summary>
    public const double ShakeAmp = 0.03;
    /// <summary>Temblor con la tensión en rojo (rad) y su ritmo (rad/s).</summary>
    public const double ShakeRate = 55.0;
    /// <summary>Rapidez del resorte (1/s); más rápida al cargar y en el vuelo.</summary>
    public const double Follow = 10.0;
    /// <summary>Rapidez del resorte (1/s); más rápida al cargar y en el vuelo.</summary>
    public const double FollowCast = 25.0;
    /// <summary>
    /// Peleando, el lado sigue un resorte con rebote: al cruzar de un lado
    /// al otro la caña pasa de largo un poco y vuelve (tiene peso).
    /// Frecuencia (rad/s) y amortiguación (&lt; 1 rebota; 0,45 ≈ 20 %).
    /// </summary>
    public const double SwingFreq = 9.0;
    /// <summary>
    /// Peleando, el lado sigue un resorte con rebote: al cruzar de un lado
    /// al otro la caña pasa de largo un poco y vuelve (tiene peso).
    /// Frecuencia (rad/s) y amortiguación (&lt; 1 rebota; 0,45 ≈ 20 %).
    /// </summary>
    public const double SwingDamping = 0.45;
    /// <summary>
    /// Rapidez con que la tensión y lo tenso del sedal siguen al minijuego
    /// (1/s).
    /// </summary>
    public const double StrainFollow = 6.0;
    /// <summary>
    /// Rapidez con que la tensión y lo tenso del sedal siguen al minijuego
    /// (1/s).
    /// </summary>
    public const double TautFollow = 5.0;
    /// <summary>
    /// Giro del tronco hacia el lado al que jalas (rad, a tope de tensión)
    /// e inclinación hacia ese lado (rad).
    /// </summary>
    public const double TorsoYawMax = 0.35;
    /// <summary>
    /// Giro del tronco hacia el lado al que jalas (rad, a tope de tensión)
    /// e inclinación hacia ese lado (rad).
    /// </summary>
    public const double TorsoRollMax = 0.12;
    /// <summary>
    /// Lo que gira (≈ 4°) e inclina (≈ 3°) la cámara hacia el lado al que
    /// jalas, a tope de tensión. Sin jalar vuelve al centro.
    /// </summary>
    public const double CamYawMax = 0.07;
    /// <summary>
    /// Lo que gira (≈ 4°) e inclina (≈ 3°) la cámara hacia el lado al que
    /// jalas, a tope de tensión. Sin jalar vuelve al centro.
    /// </summary>
    public const double CamRollMax = 0.05;
    /// <summary>
    /// Desde qué tensión tiembla la punta; temblor de la punta en el tope
    /// (rad, al doblez).
    /// </summary>
    public const double TrembleFrom = 0.7;
    /// <summary>
    /// Desde qué tensión tiembla la punta; temblor de la punta en el tope
    /// (rad, al doblez).
    /// </summary>
    public const double TrembleAmp = 0.12;
    public double Elevation = RestElevation;
    public double Side = CenterBias;
    public double _sideVel = 0.0;
    /// <summary>Tensión suavizada 0..1.</summary>
    public double Strain = 0.0;
    /// <summary>
    /// Lo tenso del sedal 0 (cuelga) .. 1 (recto): tenso cuando el pez
    /// tira (corre) o cuando recoges; flojo si descansa y no recoges.
    /// </summary>
    public double Taut = 0.0;

    /// <summary>
    /// Cuánto va la caña hacia un lado, −1 izquierda .. +1 derecha (con el
    /// rebote puede pasar un poco de 1).
    /// </summary>
    public double Lean
    {
        get => (Side - CenterBias) / SideBend;
    }

    /// <summary>Peso que da la tensión al giro del cuerpo y de la cámara.</summary>
    public double _load
    {
        get => 0.4 + 0.6 * Strain;
    }

    /// <summary>
    /// Giro del tronco (rad, en Y del modelo, + izquierda: el modelo
    /// tiene +X a la izquierda).
    /// </summary>
    public double TorsoYaw
    {
        get => (-TorsoYawMax) * D.Clamp((double)Lean, -1.3, 1.3) * _load;
    }

    /// <summary>Inclinación del tronco (rad, en Z del modelo, + baja la derecha).</summary>
    public double TorsoRoll
    {
        get => TorsoRollMax * D.Clamp((double)Lean, -1.3, 1.3) * _load;
    }

    /// <summary>
    /// Giro de la cámara (rad, + derecha) y su inclinación (rad, + baja la
    /// derecha).
    /// </summary>
    public double CamYaw
    {
        get => CamYawMax * D.Clamp((double)Lean, -1.3, 1.3) * _load;
    }

    public double CamRoll
    {
        get => CamRollMax * D.Clamp((double)Lean, -1.3, 1.3) * _load;
    }

    /// <summary>
    /// Lo que se dobla la punta hacia el sedal (mezcla 0..1 en 3 tramos):
    /// en arco con la tensión, temblando cerca del tope.
    /// </summary>
    public double Bend(double clock)
    {
        double shake = (Strain > TrembleFrom) ? ((TrembleAmp * (Strain - TrembleFrom)) / (1L - TrembleFrom)) * System.Math.Sin(clock * ShakeRate * 0.8) : 0.0;
        return D.Clamp((double)(0.1 + TipBend * Strain + shake), 0.0, 1.0);
    }

    /// <summary>Lo que pide el sedal ahora (sin suavizar).</summary>
    public static double TautTarget(FishingMinigame g)
    {
        if (!g.Fighting)
        {
            return 0.0;
        }
        bool pulling = g.Mood == FishMood.Run;
        // El pez corriendo tira: recto de la punta al corcho, siempre en el
        // tramo que endereza (> 0,9; §4.2.15). Antes 0,45 + 0,55·tensión: con
        // poca tensión colgaba ~0,4 u y no se veía tenso.
        double t = pulling ? (FishingLine.Legacy ? 0.45 + 0.55 * g.Tension : 0.92 + 0.08 * g.Tension) : 0.5 * g.Tension;
        // Recoger: tenso; recoger al pez cansado lo trae recto del todo
        // (§4.2.14).
        if (g.Reeling)
        {
            t = System.Math.Max(t, (g.Mood == FishMood.Tired) ? 1.0 : 0.6);
        }
        return D.Clamp((double)t, 0.0, 1.0);
    }

    /// <summary>Lo que pide el minijuego ahora (sin suavizar).</summary>
    public static (double, double) Target(FishingMinigame g, double clock)
    {
        double e = RestElevation;
        double s = CenterBias;
        if (g.Phase == FishPhase.Charging)
        {
            e += ChargeLift * g.Power;
        }
        else if (g.Phase == FishPhase.Flying)
        {
            double t = D.Clamp((double)(g.PhaseTime / WhipSec), 0.0, 1.0);
            e -= WhipDip * System.Math.Sin(System.Math.PI * t);
        }
        else if (g.Fighting)
        {
            e += (g.Reeling ? ReelLift : FightLift) - TensionDrop * g.Tension;
            s += SideBend * g.Pull;
            if (g.Tension > 0.85)
            {
                s += System.Math.Sin(clock * ShakeRate) * ShakeAmp;
            }
        }
        return (e, s);
    }

    /// <summary>Avanza el resorte [dt] segundos hacia [target].</summary>
    public void Step(FishingMinigame g, double dt, double clock)
    {
        var (e, s) = Target(g, clock);
        bool fast = (g.Phase == FishPhase.Charging) || (g.Phase == FishPhase.Flying);
        double k = 1L - System.Math.Exp((-(fast ? FollowCast : Follow)) * dt);
        Elevation += (e - Elevation) * k;
        if (g.Fighting)
        {
            // Resorte de segundo orden: cruza con peso.
            const double w = 9.0;
            _sideVel += (w * w * (s - Side) - 2L * SwingDamping * w * _sideVel) * dt;
            Side += _sideVel * dt;
        }
        else
        {
            Side += (s - Side) * k;
            _sideVel = 0.0;
        }
        double ks = 1L - System.Math.Exp((-StrainFollow) * dt);
        Strain += ((g.Fighting ? g.Tension : 0.0) - Strain) * ks;
        double kt = 1L - System.Math.Exp((-TautFollow) * dt);
        Taut += (TautTarget(g) - Taut) * kt;
    }
}
