// Traducido de features/player/domain/health.dart.
#nullable disable
namespace Worldloom.Features.Player.Domain;


/// <summary>Números de la vida del jugador (`loop_criaturas.md` §14.1).</summary>
public partial class HealthTuning
{
    /// <summary>
    /// Metros por unidad del mundo: el viajero mide 0,2 u ≈ 1,7 m
    /// (`coop.md`).
    /// </summary>
    public const double MetersPerUnit = 8.5;
    /// <summary>Vida llena.</summary>
    public readonly double Max;
    /// <summary>Segundos sin daño antes de empezar a recuperarse.</summary>
    public readonly double RegenDelay;
    /// <summary>Vida por segundo que se recupera.</summary>
    public readonly double RegenRate;
    /// <summary>
    /// Caer a pie hasta [fallFree] m no duele (saltos y lomas); más alto,
    /// cada metro quita 1 % de [max] y [fallLethal] m quitan la vida entera
    /// (2026-12-16, pedido del dueño: «tiene que ser unos 100 metros… un
    /// metro, un porcentaje de vida»).
    /// </summary>
    public readonly double FallFree;
    /// <summary>
    /// Caer a pie hasta [fallFree] m no duele (saltos y lomas); más alto,
    /// cada metro quita 1 % de [max] y [fallLethal] m quitan la vida entera
    /// (2026-12-16, pedido del dueño: «tiene que ser unos 100 metros… un
    /// metro, un porcentaje de vida»).
    /// </summary>
    public readonly double FallLethal;

    public HealthTuning(double max = 100.0, double regenDelay = 5.0, double regenRate = 10.0, double fallFree = 3.5, double fallLethal = 100.0)
    {
        this.Max = max;
        this.RegenDelay = regenDelay;
        this.RegenRate = regenRate;
        this.FallFree = fallFree;
        this.FallLethal = fallLethal;
    }
}

/// <summary>
/// La vida del jugador: baja con caídas altas y golpes, se recupera sola
/// y al llegar a 0 el jugador reaparece sin perder nada (§14.1).
///
/// Dart puro: la usa el juego en el bucle fijo y se prueba sola.
/// </summary>
public partial class Health
{
    /// <summary>
    /// Herramientas de desarrollo (`herramientas_dev.md` §4): «sin daño».
    /// No se guarda; vale para todos los [Health] del proceso.
    /// </summary>
    public static bool Invulnerable = false;
    public HealthTuning Tuning;
    /// <summary>Vida actual, de 0 a [HealthTuning.max].</summary>
    public double Value;
    /// <summary>Segundos desde el último daño.</summary>
    public double SinceHurt = DartDouble.Infinity;
    /// <summary>
    /// Con hambre no se regenera, por ningún lado
    /// (`progresion_y_automatizacion.md` §3.1). Nunca quita vida.
    /// </summary>
    public bool NoRegen = false;

    public Health(HealthTuning tuning = null)
    {
        tuning ??= new HealthTuning();
        this.Tuning = tuning;
        this.Value = tuning.Max;
    }

    /// <summary>
    /// Vida de más por los santuarios (`santuarios_y_mazmorras.md` §3.3): al
    /// ganarla se llena esa parte.
    /// </summary>
    public double Bonus
    {
        set
        {
            double most = new HealthTuning().Max + @value;
            if (most == Tuning.Max)
            {
                return;
            }
            double gain = most - Tuning.Max;
            Tuning = new HealthTuning(max: most);
            Value = D.Clamp((double)(Value + System.Math.Max((double)0L, gain)), 0.0, most);
        }
    }

    public bool IsDead
    {
        get => Value <= 0L;
    }

    public bool IsFull
    {
        get => Value >= Tuning.Max;
    }

    /// <summary>0..1 para dibujar el arco junto a la mira.</summary>
    public double Fraction
    {
        get => D.Clamp((double)(Value / Tuning.Max), 0.0, 1.0);
    }

    /// <summary>
    /// Daño de caer [drop] u a pie (§14.1): nada hasta
    /// [HealthTuning.fallFree] m; más alto, la proporción de la vida entera
    /// que es la altura de [HealthTuning.fallLethal] (1 % por metro: 40 m
    /// quitan 40; 100 m o más, todo). Desde la vida llena solo mata 100 m;
    /// de menos, solo si ya estabas herido.
    /// </summary>
    public static double FallDamage(double drop, HealthTuning t = null)
    {
        t ??= new HealthTuning();
        double m = drop * HealthTuning.MetersPerUnit;
        if (m <= t.FallFree)
        {
            return 0.0;
        }
        return t.Max * System.Math.Min(1.0, m / t.FallLethal);
    }

    /// <summary>
    /// Quita [amount] de vida (nunca baja de 0). Devuelve si lo dejó sin
    /// vida con este golpe.
    /// </summary>
    public bool Hurt(double amount)
    {
        if (amount <= 0L || IsDead || Invulnerable)
        {
            return false;
        }
        Value = System.Math.Max(0.0, Value - amount);
        SinceHurt = 0.0;
        return IsDead;
    }

    /// <summary>
    /// Avanza [dt] segundos: tras [HealthTuning.regenDelay] sin daño,
    /// recupera [HealthTuning.regenRate] por segundo. Sin vida no se
    /// recupera sola: espera a [restore] (al reaparecer).
    /// </summary>
    public void Step(double dt)
    {
        if (IsDead)
        {
            return;
        }
        SinceHurt += dt;
        if (NoRegen)
        {
            return;
        }
        if (SinceHurt >= Tuning.RegenDelay && (!IsFull))
        {
            Value = System.Math.Min(Tuning.Max, Value + Tuning.RegenRate * dt);
        }
    }

    /// <summary>Vida llena otra vez (al reaparecer).</summary>
    public void Restore()
    {
        Value = Tuning.Max;
        SinceHurt = DartDouble.Infinity;
    }
}

/// <summary>
/// Cuánto caíste a pie (`loop_criaturas.md` §14.1): guarda el punto más
/// alto de la caída y, al aterrizar, devuelve la altura (u) desde ahí.
/// Planear con las alas, montar, bucear o nadar vuelve a empezar la
/// cuenta; caer al agua no cuenta. Va un paso fijo de la física a la vez,
/// así que no depende de los FPS. Dart puro.
/// </summary>
public partial class FallMeter
{
    /// <summary>
    /// Lo más que sube un salto a pie (u): 0,73 en el llano; corriendo
    /// cuesta arriba, más (`flight.md`).
    /// </summary>
    public const double JumpMost = 2.0;
    /// <summary>
    /// Distancia al centro del planeta en lo más alto de la caída (null:
    /// no está cayendo).
    /// </summary>
    public double? Top;
    /// <summary>
    /// Lo que subió por su propio salto (u): esa parte no cuenta. Se mide
    /// desde donde despegó, hasta [jumpMost].
    /// </summary>
    public double _from = 0.0;
    public bool _jumped = false;

    /// <summary>
    /// Lo que lo lleva (el lomo de un titán) subió [rise] u en pleno salto: la
    /// caída se mide contra él, no contra el planeta.
    /// </summary>
    public void Carried(double rise)
    {
        if (Top is { } t) Top = t + rise;
        _from += rise;
    }

    /// <summary>
    /// Un paso, ya movido. [radius]: distancia al centro del planeta;
    /// [falling]: en caída libre a pie (o saltando); [landed]: tocó tierra
    /// en este paso (la física deja `impact` &gt; 0, nunca al caer al agua);
    /// [safe]: montado, planeando, buceando o en el agua; [jumped]: esta
    /// caída la empezó un salto (solo se mira al despegar). Devuelve lo que
    /// cayó (u) si aterrizó en este paso; si no, 0.
    /// </summary>
    public double Step(double radius, bool falling, bool landed, bool safe = false, bool jumped = false)
    {
        if (safe)
        {
            Top = null;
            return 0.0;
        }
        if (landed)
        {
            double? from = Top;
            Top = null;
            if (from is null)
            {
                return 0.0;
            }
            double rise = _jumped ? System.Math.Min(JumpMost, from.Value - _from) : 0.0;
            return System.Math.Max(0.0, from.Value - rise - radius);
        }
        if (falling)
        {
            double? t = Top;
            if (t is null)
            {
                _from = radius;
                _jumped = jumped;
            }
            else if (jumped && !_jumped)
            {
                // Saltó cuando ya se había despegado un pelo (el lomo de un
                // titán que baja, el borde de un escalón): lo que suba desde
                // aquí tampoco cuenta.
                _from = radius;
                _jumped = true;
            }
            Top = (t is null) ? radius : System.Math.Max(t.Value, radius);
            return 0.0;
        }
        Top = null;
        return 0.0;
    }
}
