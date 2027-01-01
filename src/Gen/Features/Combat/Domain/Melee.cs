// Traducido de features/combat/domain/melee.dart.
#nullable disable
namespace Worldloom.Features.Combat.Domain;


/// <summary>En qué anda el brazo del jugador (`combate.md` §4).</summary>
public sealed partial class MeleePhase : DartEnum
{
    public static readonly MeleePhase Idle = new("idle", 0);
    public static readonly MeleePhase Windup = new("windup", 1);
    public static readonly MeleePhase Active = new("active", 2);
    public static readonly MeleePhase Recover = new("recover", 3);
    public static readonly MeleePhase Charging = new("charging", 4);
    public static readonly MeleePhase Blocking = new("blocking", 5);
    public static readonly MeleePhase Staggered = new("staggered", 6);

    public static readonly DartList<MeleePhase> Values = DartList<MeleePhase>.Unmodifiable(new MeleePhase[] { Idle, Windup, Active, Recover, Charging, Blocking, Staggered });

    private MeleePhase(string enumName, long enumIndex) : base(enumName, enumIndex) { }
}

/// <summary>Qué golpe: los tres del combo débil o el fuerte.</summary>
public sealed partial class SwingKind : DartEnum
{
    public static readonly SwingKind Light1 = new("light1", 0);
    public static readonly SwingKind Light2 = new("light2", 1);
    public static readonly SwingKind Light3 = new("light3", 2);
    public static readonly SwingKind Heavy = new("heavy", 3);

    public static readonly DartList<SwingKind> Values = DartList<SwingKind>.Unmodifiable(new SwingKind[] { Light1, Light2, Light3, Heavy });

    private SwingKind(string enumName, long enumIndex) : base(enumName, enumIndex) { }
}

/// <summary>Cómo le fue al jugador contra un golpe de una salvaje (§4.4).</summary>
public sealed partial class GuardResult : DartEnum
{
    public static readonly GuardResult Hit = new("hit", 0);
    public static readonly GuardResult Blocked = new("blocked", 1);
    public static readonly GuardResult Parried = new("parried", 2);
    public static readonly GuardResult GuardBroken = new("guardBroken", 3);

    public static readonly DartList<GuardResult> Values = DartList<GuardResult>.Unmodifiable(new GuardResult[] { Hit, Blocked, Parried, GuardBroken });

    private GuardResult(string enumName, long enumIndex) : base(enumName, enumIndex) { }
}

/// <summary>
/// El golpe que acaba de empezar a cortar: el controlador busca a quién
/// toca con el arco del arma.
/// </summary>
public partial class MeleeStrike
{
    public readonly SwingKind Kind;
    public readonly double DamageMult;
    public readonly double PoiseMult;
    /// <summary>Carga del fuerte (0–1); 0 en los débiles.</summary>
    public readonly double Charge;

    public MeleeStrike(SwingKind kind, double damageMult, double poiseMult, double charge)
    {
        this.Kind = kind;
        this.DamageMult = damageMult;
        this.PoiseMult = poiseMult;
        this.Charge = charge;
    }

    public bool Heavy
    {
        get => Kind == SwingKind.Heavy;
    }
}

/// <summary>
/// El jugador con el arma en la mano: combo débil, fuerte con carga,
/// bloqueo y parry (§4.2–4.4). Dart puro, a paso fijo (`CombatStep`).
/// </summary>
public partial class Melee
{
    // ── Números de §4.2–4.4 ──
    public const double ChargeStart = 0.28;
    // ── Números de §4.2–4.4 ──
    public const double ChargeFull = 0.9;
    public const double ComboReset = 0.45;
    public const double ParryCooldown = 0.35;
    public const double HurtStagger = 0.25;
    public const double HeavyHurtStagger = 0.6;
    public const double BlockFrontCos = 0.34;
    /// <summary>(preparación, golpe, reposo) de los tres débiles y del fuerte.</summary>
    public static readonly DartMap<SwingKind, (double, double, double)> Timings = new DartMap<SwingKind, (double, double, double)>
    {
        { SwingKind.Light1, (0.14, 0.12, 0.24) },
        { SwingKind.Light2, (0.14, 0.12, 0.24) },
        { SwingKind.Light3, (0.18, 0.12, 0.30) },
        { SwingKind.Heavy, (0.12, 0.16, 0.45) },
    };
    public WeaponProfile Weapon;
    public readonly PlayerStamina Stamina = new PlayerStamina();
    public MeleePhase Phase = MeleePhase.Idle;
    public SwingKind Swing = SwingKind.Light1;
    /// <summary>Segundos dentro de la fase actual.</summary>
    public double T = 0.0;
    /// <summary>El próximo débil del combo (0–2).</summary>
    public long Combo = 0;
    /// <summary>Carga del fuerte en curso o del último fuerte (0–1).</summary>
    public double Charge = 0.0;
    /// <summary>Tambaleado (no ataca). Con la guardia rota tampoco bloquea.</summary>
    public double Stagger = 0.0;
    public bool GuardBroken = false;
    public bool _attackWas = false;
    public double _hold = 0.0;
    public bool _queued = false;
    public bool _wantHeavy = false;
    public double _idle = 0.0;
    public double _sinceBlockRelease = DartDouble.Infinity;
    public bool _parryArmed = false;

    public Melee(WeaponProfile weapon = null)
    {
        weapon ??= Weapons.Fists;
        this.Weapon = weapon;
    }

    public static Melee FromJson(DartMap<string, object> j)
    {
        var m = new Melee(Weapons.Of((string)j["w"]));
        m.Phase = MeleePhase.Values[D.WholeOrNull(j["ph"]) ?? 0];
        m.Swing = SwingKind.Values[D.WholeOrNull(j["sw"]) ?? 0];
        m.T = ((D.NumOrNull(j["t"])) is { } t3_ ? t3_ : default(double?)) ?? 0.0;
        m.Combo = D.WholeOrNull(j["c"]) ?? 0;
        m.Charge = ((D.NumOrNull(j["ch"])) is { } t5_ ? t5_ : default(double?)) ?? 0.0;
        m.Stagger = ((D.NumOrNull(j["st"])) is { } t6_ ? t6_ : default(double?)) ?? 0.0;
        m.GuardBroken = D.Eq(j["gb"], true);
        m.Stamina.ReadJson(((D.AsMap<object, object>(j["po"])) is { } t7_ ? t7_.Cast<string, object>() : default(DartMap<string, object>)) ?? new DartMap<string, object>());
        return m;
    }

    /// <summary>
    /// Avanza [dt] con los botones de este paso. Devuelve el golpe si en
    /// este paso empezó a cortar.
    /// </summary>
    public MeleeStrike Step(double dt, bool attack, bool block)
    {
        MeleeStrike @out = default;
        Stamina.Step(dt, blocking: Phase == MeleePhase.Blocking);
        _sinceBlockRelease += dt;
        bool pressed = attack && (!_attackWas);
        bool released = (!attack) && _attackWas;
        _attackWas = attack;
        if (attack)
        {
            _hold += dt;
        }
        // Tambaleado: cuenta y no deja hacer nada (salvo bloquear si no fue
        // la guardia rota).
        if (Stagger > 0L)
        {
            Stagger -= dt;
            if (Stagger > 0L)
            {
                if (block && (!GuardBroken))
                {
                    Stagger = 0.0;
                }
                else
                {
                    Phase = MeleePhase.Staggered;
                    if (pressed)
                    {
                        _hold = 0.0;
                    }
                    return null;
                }
            }
            Stagger = 0.0;
            GuardBroken = false;
            Phase = MeleePhase.Idle;
            T = 0.0;
        }
        // Bloqueo: desde quieto, el reposo o la carga.
        bool canGuard = (Phase == MeleePhase.Idle) || (Phase == MeleePhase.Recover) || (Phase == MeleePhase.Charging) || (Phase == MeleePhase.Blocking);
        if (block && canGuard && (!Weapon.IsBow))
        {
            if (Phase != MeleePhase.Blocking)
            {
                Phase = MeleePhase.Blocking;
                T = 0.0;
                _parryArmed = _sinceBlockRelease >= ParryCooldown;
                _queued = false;
                _wantHeavy = false;
            }
        }
        else if (Phase == MeleePhase.Blocking)
        {
            Phase = MeleePhase.Idle;
            T = 0.0;
            _sinceBlockRelease = 0.0;
        }
        if (pressed)
        {
            _hold = 0.0;
        }
        if ((Phase != MeleePhase.Blocking) && (!Weapon.IsBow))
        {
            bool busy = (Phase == MeleePhase.Windup) || (Phase == MeleePhase.Active) || (Phase == MeleePhase.Recover);
            // Mantener: carga (o la pide para después del golpe en curso).
            if (attack && _hold >= ChargeStart)
            {
                if ((Phase == MeleePhase.Idle) && Stamina.CanAct)
                {
                    Phase = MeleePhase.Charging;
                    T = 0.0;
                }
                else if (busy)
                {
                    _wantHeavy = true;
                }
            }
            if (released)
            {
                if (Phase == MeleePhase.Charging)
                {
                    Charge = D.Clamp((double)((_hold - ChargeStart) / (ChargeFull - ChargeStart)), 0.0, 1.0);
                    Stamina.Spend(PlayerStamina.HeavyCost(Charge) * Weapon.StaminaMult);
                    _start(SwingKind.Heavy);
                }
                else if (_hold < ChargeStart)
                {
                    if (Phase == MeleePhase.Idle)
                    {
                        if (Stamina.CanAct)
                        {
                            _startLight();
                        }
                    }
                    else if (busy && (Swing != SwingKind.Heavy))
                    {
                        _queued = true;
                    }
                }
                _wantHeavy = false;
            }
        }
        // Cargar el fuerte gasta mientras (§4.1); agotado, sale con la carga
        // que tenía.
        if (Phase == MeleePhase.Charging)
        {
            Stamina.Drain(PlayerStamina.HeavyHold * Weapon.StaminaMult, dt);
            if (Stamina.Exhausted)
            {
                Charge = D.Clamp((double)((_hold - ChargeStart) / (ChargeFull - ChargeStart)), 0.0, 1.0);
                _start(SwingKind.Heavy);
                _wantHeavy = false;
            }
        }
        // Avanza la fase.
        T += dt;
        var (w, a, r) = _timing(Swing);
        switch (Phase)
        {
            case var c8_ when c8_ == MeleePhase.Windup:
                if (T >= w)
                {
                    Phase = MeleePhase.Active;
                    T -= w;
                    @out = _strike();
                }
                break;
            case var c9_ when c9_ == MeleePhase.Active:
                if (T >= a)
                {
                    Phase = MeleePhase.Recover;
                    T -= a;
                }
                break;
            case var c10_ when c10_ == MeleePhase.Recover:
                if (T >= r)
                {
                    Phase = MeleePhase.Idle;
                    T = 0.0;
                    _idle = 0.0;
                    if (_wantHeavy && attack && Stamina.CanAct)
                    {
                        Phase = MeleePhase.Charging;
                    }
                    else if (_queued)
                    {
                        _queued = false;
                        if (Stamina.CanAct)
                        {
                            _startLight();
                        }
                    }
                    _wantHeavy = false;
                }
                break;
            case var c11_ when c11_ == MeleePhase.Idle:
                _idle += dt;
                if (_idle > ComboReset)
                {
                    Combo = 0L;
                }
                break;
            case var c12_ when c12_ == MeleePhase.Charging:
            case var c13_ when c13_ == MeleePhase.Blocking:
            case var c14_ when c14_ == MeleePhase.Staggered:
                break;
            default: throw new DartStateError("switch");
        }
        return @out;
    }

    public void _startLight()
    {
        Stamina.Spend(((Combo == 2) ? PlayerStamina.ThrustCost : PlayerStamina.LightCost) * Weapon.StaminaMult);
        _start(SwingKind.Values[Combo]);
        Combo = D.Mod((Combo + 1), 3);
        Charge = 0.0;
    }

    public void _start(SwingKind k)
    {
        Swing = k;
        Phase = MeleePhase.Windup;
        T = 0.0;
        _queued = false;
        if (k == SwingKind.Heavy)
        {
            Combo = 0L;
        }
    }

    public (double, double, double) _timing(SwingKind k)
    {
        var (w, a, r) = Timings.Get(k).Value;
        double s = Weapon.Speed;
        return (w / s, a / s, r / s);
    }

    public MeleeStrike _strike()
    {
        return ((MeleeStrike)(Swing switch
        {
            var c15_ when (c15_ == SwingKind.Light1 || c15_ == SwingKind.Light2) => new MeleeStrike(Swing, 1.0, 1.0, 0.0),
            var c16_ when c16_ == SwingKind.Light3 => new MeleeStrike(Swing, 1.4, 1.6, 0.0),
            var c17_ when c17_ == SwingKind.Heavy => new MeleeStrike(Swing, 2.2 * (1L + 0.5 * Charge), 3.0, Charge),
        }));
    }

    /// <summary>Duración de la fase actual (para la pose).</summary>
    public double PhaseDuration
    {
        get
        {
            var (w, a, r) = _timing(Swing);
            return ((double)(Phase switch
            {
                var c18_ when c18_ == MeleePhase.Windup => w,
                var c19_ when c19_ == MeleePhase.Active => a,
                var c20_ when c20_ == MeleePhase.Recover => r,
                var c21_ when c21_ == MeleePhase.Charging => ChargeFull - ChargeStart,
                _ => 1.0,
            }));
        }
    }

    /// <summary>Progreso 0–1 dentro de la fase actual.</summary>
    public double Progress
    {
        get => D.Clamp((double)(T / PhaseDuration), 0.0, 1.0);
    }

    /// <summary>Carga mientras se mantiene (para la pose y la mira).</summary>
    public double ChargeNow
    {
        get => (Phase == MeleePhase.Charging) ? D.Clamp((double)((_hold - ChargeStart) / (ChargeFull - ChargeStart)), 0.0, 1.0) : 0.0;
    }

    public bool Blocking
    {
        get => Phase == MeleePhase.Blocking;
    }

    /// <summary>Puede esquivar: le queda estamina y no tiene la guardia rota (§4.7).</summary>
    public bool CanDodge
    {
        get => Stamina.CanAct && (!(GuardBroken && Stagger > 0L));
    }

    /// <summary>
    /// Empezó una esquiva: gasta su estamina (§4.1). Cancela el reposo de
    /// un golpe o la carga del fuerte (§17.8: dominar es cortar a tiempo);
    /// la preparación y el golpe ya no se cortan.
    /// </summary>
    public void Dodged()
    {
        Stamina.Spend(PlayerStamina.DodgeCost);
        if ((Phase == MeleePhase.Recover) || (Phase == MeleePhase.Charging))
        {
            Phase = MeleePhase.Idle;
            T = 0.0;
            _queued = false;
            _wantHeavy = false;
        }
    }

    /// <summary>Cuánto camina mientras (carga 60 %, bloqueo 50 %).</summary>
    public double MoveFactor
    {
        get => ((double)(Phase switch
        {
            var c23_ when c23_ == MeleePhase.Charging => 0.6,
            var c24_ when c24_ == MeleePhase.Blocking => 0.5,
            _ => 1.0,
        })) * (Stamina.Exhausted ? PlayerStamina.ExhaustedWalk : 1.0);
    }

    /// <summary>
    /// Cuánto hace que alzaste la guardia (s de juego), o null si no
    /// bloqueas; y si el parry está armado (§18.15, el registro de F8).
    /// </summary>
    public double? GuardFor
    {
        get => (Phase == MeleePhase.Blocking) ? (double?)(T) : (double?)(null);
    }

    public bool ParryArmed
    {
        get => _parryArmed;
    }

    /// <summary>
    /// Un golpe de una salvaje llega. [frontal]: dentro del cono de 140° de
    /// donde miras (sobre el suelo). [weight]: el peso del golpe (§8.2). [relief]: la Pluma
    /// ligera (0,3). Aplica el tambaleo y la postura.
    /// </summary>
    public GuardResult Receive(bool frontal, double weight, double relief = 0.0)
    {
        if ((Phase == MeleePhase.Blocking) && frontal)
        {
            if (_parryArmed && Weapon.ParryWindow > 0L && T <= Weapon.ParryWindow)
            {
                Stamina.Parry();
                // La hoja liviana queda lista para el golpe que sigue de la
                // cadena, sin soltar (`combate_v3.md` §5.1).
                _parryArmed = Weapon.Nimble;
                if (Weapon.Nimble) T = 0.0;
                return GuardResult.Parried;
            }
            if (Stamina.Block(weight * Weapon.BlockStamina, relief: relief))
            {
                _stagger(PlayerStamina.BrokenStagger, broken: true);
                return GuardResult.GuardBroken;
            }
            return GuardResult.Blocked;
        }
        _stagger((weight >= 1.5) ? HeavyHurtStagger : HurtStagger);
        return GuardResult.Hit;
    }

    public void _stagger(double s, bool broken = false)
    {
        Stagger = System.Math.Max(Stagger, s);
        GuardBroken = GuardBroken || broken;
        Phase = MeleePhase.Staggered;
        T = 0.0;
        _queued = false;
        _wantHeavy = false;
    }

    /// <summary>
    /// Si un golpe desde [dirToAttacker] (normalizado, del jugador hacia la
    /// salvaje) entra en el cono del bloqueo mirando a [look].
    /// </summary>
    public static bool Frontal(double lookX, double lookY, double lookZ, double toX, double toY, double toZ)
    {
        return lookX * toX + lookY * toY + lookZ * toZ >= BlockFrontCos;
    }

    /// <summary>El daño que pasa de un golpe de [damage] según el resultado.</summary>
    public double DamageThrough(GuardResult r, double damage)
    {
        return ((double)(r switch
        {
            var c26_ when c26_ == GuardResult.Hit => damage,
            var c27_ when (c27_ == GuardResult.Blocked || c27_ == GuardResult.GuardBroken) => damage * Weapon.BlockPass,
            var c28_ when c28_ == GuardResult.Parried => 0.0,
        }));
    }

    public DartMap<string, object> ToJson()
    {
        return new DartMap<string, object>
        {
            { "w", Weapon.Id },
            { "ph", Phase.Index },
            { "sw", Swing.Index },
            { "t", T },
            { "c", Combo },
            { "ch", Charge },
            { "st", Stagger },
            { "gb", GuardBroken },
            { "po", Stamina.ToJson() },
        };
    }
}
