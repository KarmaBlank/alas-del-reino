// Traducido de features/combat/domain/aerial_combo.dart.
#nullable disable
namespace Worldloom.Features.Combat.Domain;


/// <summary>Cómo salió un silbido en el aire (`combate.md` §17.10.3).</summary>
public sealed partial class Rescue : DartEnum
{
    /// <summary>Con tiempo: el ave llega.</summary>
    public static readonly Rescue Normal = new("normal", 0);
    /// <summary>
    /// En el último medio segundo de la ventana, o sobre el enemigo: el
    /// rescate justo (destello, sonido y +25 % al siguiente golpe).
    /// </summary>
    public static readonly Rescue Just = new("just", 1);
    /// <summary>Tarde: puede no llegar (caes con el daño de siempre).</summary>
    public static readonly Rescue Late = new("late", 2);

    public static readonly DartList<Rescue> Values = DartList<Rescue>.Unmodifiable(new Rescue[] { Normal, Just, Late });

    private Rescue(string enumName, long enumIndex) : base(enumName, enumIndex) { }
}

/// <summary>
/// Los combos con tu montura (`combate.md` §17.10): caer de ella y
/// pelear en el aire, el tiempo bala, el rescate del ave, el golpe en
/// caída y la recompensa. Dart puro y serializable (el coop lo manda).
/// </summary>
public partial class AerialCombo
{
    /// <summary>
    /// Tiempo bala al tensar o cargar en el aire: dura, a qué velocidad y
    /// cuánta estamina cuesta (una vez por caída).
    /// </summary>
    public const double BulletTime = 0.5;
    /// <summary>
    /// Tiempo bala al tensar o cargar en el aire: dura, a qué velocidad y
    /// cuánta estamina cuesta (una vez por caída).
    /// </summary>
    public const double BulletScale = 0.4;
    /// <summary>
    /// Tiempo bala al tensar o cargar en el aire: dura, a qué velocidad y
    /// cuánta estamina cuesta (una vez por caída).
    /// </summary>
    public const double BulletCost = 20.0;
    /// <summary>
    /// El ave llega si silbas con al menos esto de caída por delante (s);
    /// el último [justWindow] de esa ventana es el rescate justo.
    /// </summary>
    public const double CatchLead = 1.2;
    /// <summary>
    /// El ave llega si silbas con al menos esto de caída por delante (s);
    /// el último [justWindow] de esa ventana es el rescate justo.
    /// </summary>
    public const double JustWindow = 0.5;
    /// <summary>
    /// El golpe en caída pega ×1,5; la recompensa, +25 % al siguiente
    /// (los extras no pasan del +25 %, §17.8).
    /// </summary>
    public const double PlungeMult = 1.5;
    /// <summary>
    /// El golpe en caída pega ×1,5; la recompensa, +25 % al siguiente
    /// (los extras no pasan del +25 %, §17.8).
    /// </summary>
    public const double Bonus = 1.25;
    /// <summary>
    /// Cuenta como golpe en caída si bajas a más de esto (u/s): un saltito
    /// en el lugar no.
    /// </summary>
    public const double PlungeSpeed = 3.0;
    /// <summary>
    /// Embestir con la montura: desde esta rapidez (u/s), daño = peso ×
    /// rapidez × [ramFactor]; a cada salvaje, una vez cada [ramEvery] s.
    /// </summary>
    public const double RamSpeed = 8.0;
    /// <summary>
    /// Embestir con la montura: desde esta rapidez (u/s), daño = peso ×
    /// rapidez × [ramFactor]; a cada salvaje, una vez cada [ramEvery] s.
    /// </summary>
    public const double RamFactor = 0.9;
    /// <summary>
    /// Embestir con la montura: desde esta rapidez (u/s), daño = peso ×
    /// rapidez × [ramFactor]; a cada salvaje, una vez cada [ramEvery] s.
    /// </summary>
    public const double RamEvery = 1.0;
    /// <summary>Cayendo sin montura (soltado o saltando) y desde cuándo (s).</summary>
    public bool Falling;
    public double FallT;
    /// <summary>El tiempo bala de esta caída ya se usó.</summary>
    public bool BulletUsed;
    /// <summary>Cómo silbaste en esta caída (null: no silbaste).</summary>
    public Rescue Whistle;
    /// <summary>El siguiente golpe lleva el +25 %.</summary>
    public bool BonusReady;

    public AerialCombo(bool falling = false, double fallT = 0.0, bool bulletUsed = false, Rescue whistle = null, bool bonusReady = false)
    {
        this.Falling = falling;
        this.FallT = fallT;
        this.BulletUsed = bulletUsed;
        this.Whistle = whistle;
        this.BonusReady = bonusReady;
    }

    /// <summary>
    /// Avanza [dt]. [airborne]: el viajero va en caída libre; [mounted]:
    /// va montado. Devuelve cómo te rescató el ave si te atrapó en este
    /// paso (caías y ahora vas montado), o null.
    /// </summary>
    public Rescue Step(double dt, bool airborne, bool mounted)
    {
        if (airborne && (!mounted))
        {
            if (!Falling)
            {
                Falling = true;
                FallT = 0.0;
                BulletUsed = false;
                Whistle = null;
            }
            FallT += dt;
            return null;
        }
        if (!Falling)
        {
            return null;
        }
        Falling = false;
        var w = Whistle;
        Whistle = null;
        if (!mounted)
        {
            return null;
        }
        // llegaste al suelo
        var r = w ?? Rescue.Normal;
        if (r == Rescue.Just)
        {
            BonusReady = true;
        }
        return r;
    }

    /// <summary>
    /// Al tensar el arco o cargar un hechizo en el aire: si toca el tiempo
    /// bala (cayendo, no usado, con estamina y tiempo de caída por
    /// delante). Si toca, queda usado.
    /// </summary>
    public bool TryBulletTime(double stamina, double timeLeft)
    {
        if ((!Falling) || BulletUsed)
        {
            return false;
        }
        if (stamina < BulletCost || timeLeft < BulletTime + 0.3)
        {
            return false;
        }
        BulletUsed = true;
        return true;
    }

    /// <summary>
    /// Silbaste (X) cayendo con [timeLeft] s hasta el suelo; [overEnemy]:
    /// hay una salvaje justo debajo. Fuera de una caída, null.
    /// </summary>
    public Rescue Whistled(double timeLeft, bool overEnemy = false)
    {
        if (!Falling)
        {
            return null;
        }
        Rescue r = (timeLeft < CatchLead) ? Rescue.Late : (timeLeft < CatchLead + JustWindow || overEnemy) ? Rescue.Just : Rescue.Normal;
        // El primer silbido decide (silbar de nuevo no lo mejora).
        Whistle ??= r;
        return Whistle;
    }

    /// <summary>
    /// Si un golpe a pie ahora es golpe en caída: cayendo y bajando a más
    /// de [plungeSpeed]. [downSpeed]: rapidez hacia abajo (u/s).
    /// </summary>
    public bool Plunging(double downSpeed)
    {
        return Falling && downSpeed > PlungeSpeed;
    }

    /// <summary>
    /// Un golpe en caída o un tiro en el aire acertó: el siguiente golpe
    /// lleva el +25 %.
    /// </summary>
    public void Reward()
    {
        BonusReady = true;
    }

    /// <summary>El multiplicador del golpe que sale ahora (lo gasta).</summary>
    public double TakeBonus()
    {
        if (!BonusReady)
        {
            return 1.0;
        }
        BonusReady = false;
        return Bonus;
    }

    /// <summary>
    /// Daño de embestir con una montura de [weight] a [speed] u/s (0 si va
    /// despacio).
    /// </summary>
    public static double RamDamage(double weight, double speed)
    {
        return (speed < RamSpeed) ? 0.0 : weight * speed * RamFactor;
    }

    /// <summary>
    /// Cuánto falta para tocar el suelo desde [height] u, bajando a
    /// [downSpeed] u/s, con [gravity] y la velocidad final [terminal] (la
    /// misma cuenta que la caída libre de `FlightPhysics`).
    /// </summary>
    public static double FallTime(double height, double downSpeed, double gravity = 7.0, double terminal = 12.0)
    {
        if (height <= 0L)
        {
            return 0.0;
        }
        const double dt = 0.016666666666666666;
        double h = height;
        double v = downSpeed;
        double t = 0.0;
        while (h > 0L && t < 30L)
        {
            double a = gravity - ((gravity * v * System.Math.Abs(v)) / (terminal * terminal));
            a = D.Clamp((double)a, (-2L) * gravity, gravity);
            v += a * dt;
            h -= System.Math.Max(v, (double)0L) * dt;
            t += dt;
            if (v <= 0L && a <= 0L)
            {
                return DartDouble.Infinity;
            }
        }
        return t;
    }

    public DartMap<string, object> ToJson()
    {
        return D.Build(new DartMap<string, object>(), l1_ =>
        {
            if (Falling)
            {
                l1_["cae"] = FallT;
            }
            if (BulletUsed)
            {
                l1_["bala"] = true;
            }
            if (Whistle is not null)
            {
                l1_["silbo"] = Whistle.EnumName;
            }
            if (BonusReady)
            {
                l1_["extra"] = true;
            }
        });
    }

    public static AerialCombo FromJson(DartMap<string, object> j)
    {
        var cae = j["cae"];
        var silbo = j["silbo"];
        return new AerialCombo(falling: D.IsNum(cae), fallT: (D.IsNum(cae)) ? D.Num(cae) : 0.0, bulletUsed: D.Eq(j["bala"], true), whistle: (silbo is string) ? (Rescue)(((Rescue)(object)Rescue.Values.Where((Rescue r) => r.EnumName == ((string)silbo)).FirstOrNull)) : (Rescue)(null), bonusReady: D.Eq(j["extra"], true));
    }
}
