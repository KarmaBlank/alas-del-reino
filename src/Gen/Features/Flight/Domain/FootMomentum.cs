// Traducido de features/flight/domain/foot_momentum.dart.
#nullable disable
namespace Worldloom.Features.Flight.Domain;


/// <summary>
/// El viajero a pie con inercia (`flight.md` «Momentum a pie», pedido
/// del dueño 2026-12-09: «que mantengas inercia… que se sienta divertido
/// moverse por el mapa»). Solo números y curvas: la física los usa en el
/// paso fijo con [FlightTuning.footMomentum]. Las monturas no lo llevan.
/// </summary>
public static partial class FootMomentum
{
    /// <summary>
    /// Arranque: resorte (1/s) y aceleración máxima (u/s²). De quieto a
    /// correr (4,2) llega al 90 % en ~0,5 s; a caminar en ~0,4 s.
    /// </summary>
    public const double AccelRate = 6.0;
    /// <summary>
    /// Arranque: resorte (1/s) y aceleración máxima (u/s²). De quieto a
    /// correr (4,2) llega al 90 % en ~0,5 s; a caminar en ~0,4 s.
    /// </summary>
    public const double AccelMax = 9.0;
    /// <summary>
    /// Frenada sin teclas o pidiendo menos: resorte y desaceleración
    /// máxima. Corriendo se detiene en ~0,55 u; caminando en ~0,25 u.
    /// </summary>
    public const double BrakeRate = 9.0;
    /// <summary>
    /// Frenada sin teclas o pidiendo menos: resorte y desaceleración
    /// máxima. Corriendo se detiene en ~0,55 u; caminando en ~0,25 u.
    /// </summary>
    public const double BrakeMax = 20.0;
    /// <summary>
    /// Más rápido que lo pedido sin soltar (bajaste una loma): se pierde
    /// despacio, así la rapidez ganada se lleva al llano.
    /// </summary>
    public const double CarryRate = 1.5;
    /// <summary>Bajo esto, sin pedir nada, se queda quieto (sin arrastrarse).</summary>
    public const double StopBelow = 0.05;
    /// <summary>
    /// Agarre del suelo (1/s): lo que queda de la rapidez vieja al girar se
    /// apaga así (el derrape). En el agua resbala menos (frena el agua).
    /// </summary>
    public const double Grip = 8.0;
    /// <summary>
    /// Agarre del suelo (1/s): lo que queda de la rapidez vieja al girar se
    /// apaga así (el derrape). En el agua resbala menos (frena el agua).
    /// </summary>
    public const double WaterGrip = 14.0;
    /// <summary>Tope del derrape (u/s).</summary>
    public const double DriftMax = 5.0;
    /// <summary>Distancia (u) hacia adelante donde se mide la pendiente.</summary>
    public const double SlopeProbe = 0.4;
    /// <summary>
    /// En el aire tras saltar o bajar un escalón: se conserva casi toda la
    /// rapidez (1/s de arrastre; ~5 % en un salto). La caída de verdad usa el suyo.
    /// </summary>
    public const double HopDrag = 0.05;
    /// <summary>
    /// Al tocar el suelo, el tope de la rapidez (× correr): lo ganado
    /// bajando se lleva un poco más allá de correr.
    /// </summary>
    public const double LandCarry = 1.6;

    /// <summary>
    /// Una vuelta de la rapidez hacia [target] en [dt] con la curva de
    /// arriba (nunca instantánea, nunca se pasa).
    /// Lo que pasa de [carryAbove] (lo ganado bajando, más que correr) se
    /// pierde despacio si se sigue andando; lo demás frena firme (soltar
    /// Shift, el combate que frena: responden enseguida).
    /// </summary>
    public static double Approach(double speed, double target, double dt, double carryAbove = double.PositiveInfinity)
    {
        if (dt <= 0L)
        {
            return speed;
        }
        double gap = target - speed;
        bool same = target * speed >= 0L;
        double rate = default;
        double cap = default;
        if (same && System.Math.Abs(target) > System.Math.Abs(speed))
        {
            rate = AccelRate;
            cap = AccelMax;
        }
        else if (same && System.Math.Abs(target) > StopBelow && System.Math.Abs(speed) > System.Math.Max(System.Math.Abs(target), carryAbove))
        {
            // Pide menos de lo que lleva pero sigue andando.
            rate = CarryRate;
            cap = DartDouble.Infinity;
        }
        else
        {
            rate = BrakeRate;
            cap = BrakeMax;
        }
        double dv = gap * (1L - System.Math.Exp((-rate) * dt));
        double most = cap * dt;
        if (System.Math.Abs(dv) > most)
        {
            dv = D.IsNegative(dv) ? -most : most;
        }
        double next = speed + dv;
        if ((target == 0) && System.Math.Abs(next) < StopBelow)
        {
            return 0.0;
        }
        return next;
    }

    /// <summary>
    /// Cuánto puede girar el cuerpo (rad/s) según la rapidez: al paso,
    /// como siempre (10); corriendo a 4,2, ~5,5 (media vuelta en ~0,6 s).
    /// </summary>
    public static double TurnRate(double speed)
    {
        return 10L / (1L + 0.4 * System.Math.Max(0.0, System.Math.Abs(speed) - 2.2));
    }

    /// <summary>
    /// Lo que se pide según la pendiente hacia adelante ([grade]: subida
    /// por unidad avanzada; − baja): bajando gana hasta +55 % (pendiente
    /// 1:1), subiendo pierde hasta −30 %.
    /// </summary>
    public static double SlopeScale(double grade)
    {
        if (grade < 0L)
        {
            return 1L + 0.55 * System.Math.Min(-grade, 1.0);
        }
        return 1L - 0.3 * System.Math.Min(grade, 1.0);
    }

    /// <summary>
    /// Al aterrizar las piernas absorben: lo que se conserva de la rapidez
    /// según la bajada ([impact], u/s). Saltar en el llano (~3) no pierde
    /// nada; una caída de 8 u/s deja ~80 %.
    /// </summary>
    public static double LandKeep(double impact)
    {
        return 1L - 0.04 * D.Clamp((double)System.Math.Max(0.0, impact - 3L), 0.0, 10.0);
    }
}

/// <summary>
/// Deslizarse agachado (`flight.md` «Deslizarse con C», dueño
/// 2026-12-09: «si vas corriendo y te agachas con la C, que te empieces a
/// deslizar… si estoy en una pendiente, me voy a ir deslizando»).
/// </summary>
public static partial class FootSlide
{
    /// <summary>Rapidez mínima para entrar (corriendo) y bajo la cual se levanta.</summary>
    public const double Start = 3.2;
    /// <summary>Rapidez mínima para entrar (corriendo) y bajo la cual se levanta.</summary>
    public const double Stop = 1.0;
    /// <summary>Roce en llano (u/s²): de correr (4,2) se para en ~2,5 s y ~4 u.</summary>
    public const double Friction = 1.3;
    /// <summary>
    /// Cuánto de la gravedad (7 u/s²) empuja por la pendiente: bajando
    /// 0,3 ya gana rapidez.
    /// </summary>
    public const double SlopePull = 5.6000000000000005;
    /// <summary>Tope de la rapidez deslizando (u/s).</summary>
    public const double MaxSpeed = 10.0;
    /// <summary>Lo que se puede corregir la dirección (rad/s).</summary>
    public const double Steer = 1.2;

    /// <summary>
    /// La rapidez tras [dt] deslizando con pendiente [grade] hacia
    /// adelante (+ sube, − baja).
    /// </summary>
    public static double Next(double speed, double grade, double dt)
    {
        double accel = (-Friction) - SlopePull * grade;
        return D.Clamp((double)(speed + accel * dt), 0.0, MaxSpeed);
    }
}
