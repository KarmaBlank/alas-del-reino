// Traducido de features/creatures/domain/creature_brain.dart.
#nullable disable
namespace Worldloom.Features.Creatures.Domain;


/// <summary>Estados del cerebro (`criaturas.md` §5.2).</summary>
public sealed partial class BrainStateOfCreatureBrain : DartEnum
{
    public static readonly BrainStateOfCreatureBrain Graze = new("graze", 0);
    public static readonly BrainStateOfCreatureBrain Wander = new("wander", 1);
    public static readonly BrainStateOfCreatureBrain Sleep = new("sleep", 2);
    public static readonly BrainStateOfCreatureBrain Curious = new("curious", 3);
    public static readonly BrainStateOfCreatureBrain Flee = new("flee", 4);
    public static readonly BrainStateOfCreatureBrain Warn = new("warn", 5);
    public static readonly BrainStateOfCreatureBrain Calm = new("calm", 6);
    public static readonly BrainStateOfCreatureBrain Follow = new("follow", 7);

    public static readonly DartList<BrainStateOfCreatureBrain> Values = DartList<BrainStateOfCreatureBrain>.Unmodifiable(new BrainStateOfCreatureBrain[] { Graze, Wander, Sleep, Curious, Flee, Warn, Calm, Follow });

    private BrainStateOfCreatureBrain(string enumName, long enumIndex) : base(enumName, enumIndex) { }
}

/// <summary>Cómo se mueve un jugador, para el oído de la criatura (§5.2).</summary>
public sealed partial class PlayerMotion : DartEnum
{
    public static readonly PlayerMotion Crouched = new("crouched", 0);
    public static readonly PlayerMotion Walking = new("walking", 1);
    public static readonly PlayerMotion Running = new("running", 2);
    public static readonly PlayerMotion FlyingLow = new("flyingLow", 3);
    public static readonly PlayerMotion Still = new("still", 4);

    public static readonly DartList<PlayerMotion> Values = DartList<PlayerMotion>.Unmodifiable(new PlayerMotion[] { Crouched, Walking, Running, FlyingLow, Still });

    private PlayerMotion(string enumName, long enumIndex) : base(enumName, enumIndex) { }
}

/// <summary>Lo que ve una criatura de un jugador.</summary>
public partial class PlayerSighting
{
    public readonly Vector3 Position;
    public readonly PlayerMotion Motion;
    public readonly long Id;
    /// <summary>
    /// Algo tapa la vista (una loma, un árbol, una roca; §5.2.1): no te ve
    /// y te oye menos.
    /// </summary>
    public readonly bool Hidden;

    public PlayerSighting(Vector3 position, PlayerMotion motion, long id = 0, bool hidden = false)
    {
        this.Position = position;
        this.Motion = motion;
        this.Id = id;
        this.Hidden = hidden;
    }
}

/// <summary>
/// Un cerebro chico (§5.2): decide a 10 Hz y deja metas (velocidad y
/// punto de mirada) que el cuerpo sigue a paso fijo. No conoce el mundo.
/// </summary>
public partial class CreatureBrain
{
    /// <summary>Intentos para encontrar una meta que no evite.</summary>
    public const long AvoidTries = 4;
    /// <summary>
    /// Vista: cono de 200° y 20 u (10 de noche). §5.2.1 (2026-12-07: antes
    /// 220° y 35/18 u, te veían desde demasiado lejos).
    /// </summary>
    public const double ViewAngle = 3.490658503988659;
    /// <summary>Escondido detrás de algo se oye a esta fracción.</summary>
    public const double Muffled = 0.5;
    /// <summary>Solo te advierte o huye si irrumpes a menos de esto (antes 10).</summary>
    public const double ProvokeRange = 6.0;
    /// <summary>
    /// Su territorio: [homeRadius] × esto alrededor del hogar. Fuera no
    /// advierte ni te sigue, y si se salió, vuelve.
    /// </summary>
    public const double TerritoryScale = 1.5;
    /// <summary>«Arriba» en el hogar (la normal del suelo; en el planeta, radial).</summary>
    public readonly Vector3 Up;
    public readonly global::Worldloom.Features.Creatures.Domain.Temperament Temperament;
    public readonly ActiveTime Active;
    public readonly Vector3 Home;
    public readonly double Size;
    public readonly double HomeRadius;
    public readonly DartRandom _random;
    public BrainStateOfCreatureBrain State = BrainStateOfCreatureBrain.Graze;
    public double _timer = 0.0;
    /// <summary>Pastando: cuánto falta para cambiar entre comer y mirar (§5.2.7).</summary>
    public double _biteLeft = 0.0;
    public bool _headDown = false;
    public readonly Vector3 _goal = new Vector3(default(Vector3.CtorZero));
    /// <summary>
    /// A quién sigue tras darle de comer (`criaturas.md` §17.2); null: a
    /// nadie. Lo pone quien la maneja antes de [decide].
    /// </summary>
    public Vector3 Trail;
    /// <summary>Ya confía en ti (3 corazones): que corras no la espanta (§17.2).</summary>
    public bool Trusting = false;
    /// <summary>
    /// Lugares que evita al pasear (`criaturas.md` §18.2): el agua para las
    /// de tierra, la tierra para las acuáticas. null: ninguno.
    /// </summary>
    public System.Func<Vector3, bool> Avoid;
    /// <summary>Un ruido que fue a ver (flecha silbadora, `combate_v3.md` §4) y cuánto le dura.</summary>
    public readonly Vector3 Noise = new Vector3(default(Vector3.CtorZero));
    public double NoiseLeft = 0.0;
    public const double NoiseRange = 18.0;
    public const double NoiseTime = 7.0;

    /// <summary>Oyó algo en [at]: mientras le dura, no te ve (te oye igual).</summary>
    public void Hear(Vector3 at)
    {
        Noise.SetFrom(at);
        NoiseLeft = NoiseTime;
    }

    /// <summary>Lo que pide al cuerpo.</summary>
    public readonly Vector3 DesiredVelocity = new Vector3(default(Vector3.CtorZero));
    public Vector3 LookAt;
    public bool Eating = false;

    public CreatureBrain(global::Worldloom.Features.Creatures.Domain.Temperament temperament, ActiveTime active, Vector3 home, double size, long seed, double homeRadius = 20.0, Vector3 up = null)
    {
        this.Temperament = temperament;
        this.Active = active;
        this.Home = home;
        this.Size = size;
        this.HomeRadius = homeRadius;
        this.Up = up ?? Vector3.Create(0.0, 1.0, 0.0);
        this._random = new DartRandom(seed);
    }

    /// <summary>Distancia a la que sigue a [trail] (u); null: la de siempre (§17.10.7).</summary>
    public double? Closer;
    public double TrailGap
    {
        get => Closer ?? 2.5 + Size;
    }

    public static double ViewRange(bool night)
    {
        return night ? 10.0 : 20.0;
    }

    /// <summary>Oído según cómo se mueve el jugador (§5.2.1; antes el doble).</summary>
    public static double Hearing(PlayerMotion m)
    {
        return ((double)(m switch
        {
            var c1_ when c1_ == PlayerMotion.Still => 0.0,
            var c2_ when c2_ == PlayerMotion.Crouched => 2.0,
            var c3_ when c3_ == PlayerMotion.Walking => 6.0,
            var c4_ when c4_ == PlayerMotion.Running => 12.0,
            var c5_ when c5_ == PlayerMotion.FlyingLow => 20.0,
        }));
    }

    public double Territory
    {
        get => HomeRadius * TerritoryScale;
    }

    /// <summary>Si [p] está dentro de su territorio.</summary>
    public bool InTerritory(Vector3 p)
    {
        return p.DistanceTo(Home) <= Territory;
    }

    /// <summary>Si [player] lo percibe desde [position] mirando a [forward].</summary>
    public static bool Perceives(PlayerSighting player, Vector3 position, Vector3 forward, double nightness = 0.0)
    {
        double d = player.Position.DistanceTo(position);
        double hear = Hearing(player.Motion) * (player.Hidden ? (double)(Muffled) : (double)(1L));
        if (d < hear)
        {
            return true;
        }
        if (player.Hidden || d >= ViewRange(night: nightness > 0.5))
        {
            return false;
        }
        if (d < 1e-6)
        {
            return true;
        }
        var to = (player.Position - position);
        to.Scale(1L / d);
        return System.Math.Acos(D.Clamp((double)to.Dot(forward), -1L, 1L)) < (ViewAngle / 2L);
    }

    public double WalkSpeed
    {
        get => 0.6 * System.Math.Sqrt(Size) + 0.2;
    }

    public double RunSpeed
    {
        get => 3.0 * System.Math.Sqrt(Size) + 0.8;
    }

    /// <summary>¿Le toca dormir a esta hora? [nightness]: 0 de día, 1 de noche.</summary>
    public bool SleepyNow(double nightness)
    {
        return ((bool)(Active switch
        {
            var c6_ when c6_ == ActiveTime.Day => nightness > 0.7,
            var c7_ when c7_ == ActiveTime.Night => nightness < 0.3,
            var c8_ when c8_ == ActiveTime.Dusk => nightness < 0.15 || nightness > 0.85,
            var c9_ when c9_ == ActiveTime.Always => false,
        }));
    }

    /// <summary>
    /// Un tick de decisión (10 Hz). [forward] es hacia dónde mira el
    /// cuerpo; [position] dónde está. [peaceful]: sin peleas (`--medir`,
    /// `combate.md` §2): la territorial no advierte.
    /// </summary>
    public void Decide(double dt, Vector3 position, Vector3 forward, DartList<PlayerSighting> players, double nightness = 0.0, bool calmWindow = false, bool peaceful = false)
    {
        _timer -= dt;
        Eating = false;
        NoiseLeft = System.Math.Max(0.0, NoiseLeft - dt);
        bool distracted = NoiseLeft > 0.0;
        // El jugador más cercano que percibe.
        PlayerSighting near = default;
        double nearD = DartDouble.Infinity;
        foreach (var p in players)
        {
            double d = p.Position.DistanceTo(position);
            if (d >= nearD)
            {
                continue;
            }
            if (Perceives(p, position, forward, nightness: nightness) && (!distracted || d < Hearing(p.Motion)))
            {
                near = p;
                nearD = d;
            }
        }
        // Fuera de su territorio no le importas (§5.2.1).
        bool mine = (near is not null) && InTerritory(near.Position);
        bool abrupt = (near is not null) && (this.Trail is null) && (!Trusting) && ((near.Motion == PlayerMotion.Running) || (near.Motion == PlayerMotion.FlyingLow)) && nearD < ProvokeRange;
        // Se salió de su territorio (siguiéndote o huyendo): vuelve a casa.
        // Si te sigue porque le diste de comer, no: va contigo (§17.2).
        var trail = this.Trail;
        bool strayed = (!InTerritory(position)) && (trail is null);
        if (calmWindow)
        {
            State = BrainStateOfCreatureBrain.Calm;
        }
        else if (State == BrainStateOfCreatureBrain.Sleep)
        {
            // Duerme hasta su hora o un ruido fuerte cerca (no si es dormilona).
            bool loud = abrupt && (Temperament != global::Worldloom.Features.Creatures.Domain.Temperament.Sleepy);
            if ((!SleepyNow(nightness)) || loud)
            {
                State = BrainStateOfCreatureBrain.Graze;
            }
        }
        else if (abrupt && (mine || (Temperament != global::Worldloom.Features.Creatures.Domain.Temperament.Territorial)))
        {
            State = ((BrainStateOfCreatureBrain)(Temperament switch
            {
                var c10_ when (c10_ == global::Worldloom.Features.Creatures.Domain.Temperament.Shy || c10_ == global::Worldloom.Features.Creatures.Domain.Temperament.Curious) => BrainStateOfCreatureBrain.Flee,
                var c11_ when c11_ == global::Worldloom.Features.Creatures.Domain.Temperament.Territorial => peaceful ? State : BrainStateOfCreatureBrain.Warn,
                var c12_ when c12_ == global::Worldloom.Features.Creatures.Domain.Temperament.Sleepy => State,
            }));
            if ((!peaceful) || (Temperament != global::Worldloom.Features.Creatures.Domain.Temperament.Territorial))
            {
                _timer = 3.0;
            }
        }
        else if ((trail is not null) && (State != BrainStateOfCreatureBrain.Flee) && (State != BrainStateOfCreatureBrain.Sleep))
        {
            // Le diste de comer: te sigue y no te advierte (§17.2).
            State = BrainStateOfCreatureBrain.Curious;
        }
        else if ((State == BrainStateOfCreatureBrain.Warn) && ((near is null) || (!mine)))
        {
            // Te escondiste o saliste de su terreno: se calma.
            State = BrainStateOfCreatureBrain.Graze;
            _timer = 0.0;
        }
        else if (strayed && (State != BrainStateOfCreatureBrain.Flee))
        {
            // Vuelve a casa caminando.
            State = BrainStateOfCreatureBrain.Wander;
            _goal.SetFrom(Home);
            _timer = 8.0;
        }
        else if (State == BrainStateOfCreatureBrain.Flee)
        {
            if ((near is null) || nearD > 40L)
            {
                State = BrainStateOfCreatureBrain.Graze;
            }
        }
        else if (State == BrainStateOfCreatureBrain.Warn)
        {
            // Amaga y, si el jugador no se va en 3 s, se aparta (§6.2).
            if (_timer <= 0L)
            {
                State = BrainStateOfCreatureBrain.Flee;
                _timer = 4.0;
            }
        }
        else if (SleepyNow(nightness))
        {
            State = BrainStateOfCreatureBrain.Sleep;
        }
        else if ((near is not null) && mine && (Temperament != global::Worldloom.Features.Creatures.Domain.Temperament.Shy) && (near.Motion != PlayerMotion.Running))
        {
            State = BrainStateOfCreatureBrain.Curious;
        }
        else if (State == BrainStateOfCreatureBrain.Curious)
        {
            State = BrainStateOfCreatureBrain.Graze;
        }
        DesiredVelocity.SetZero();
        if (distracted && (trail is null) && (!calmWindow) && (State != BrainStateOfCreatureBrain.Flee) && (State != BrainStateOfCreatureBrain.Warn))
        {
            // Va a ver qué sonó; la tímida mira desde donde está.
            State = BrainStateOfCreatureBrain.Graze;
            LookAt = Noise;
            var go = Noise - position;
            if ((Temperament != global::Worldloom.Features.Creatures.Domain.Temperament.Shy) && go.Length > 1.5 + Size && InTerritory(Noise))
            {
                DesiredVelocity.SetFrom(go.Normalized() * (WalkSpeed * 1.5));
            }
            return;
        }
        LookAt = (near is { } t13_ ? t13_.Position : default(Vector3));
        switch (State)
        {
            case var c14_ when c14_ == BrainStateOfCreatureBrain.Graze:
            case var c15_ when c15_ == BrainStateOfCreatureBrain.Wander:
                // Pasta un rato en un lugar y después camina hasta otro (§5.2.7).
                if ((State == BrainStateOfCreatureBrain.Wander) && (_timer <= 0L || position.DistanceTo(_goal) < 0.5 * Size + 0.3))
                {
                    State = BrainStateOfCreatureBrain.Graze;
                    _timer = 8L + _random.NextDouble() * 10L;
                }
                else if (_timer <= 0L)
                {
                    _pickGoal();
                    State = BrainStateOfCreatureBrain.Wander;
                    _timer = 20.0;
                }
                var to = _goal - position;
                if (State == BrainStateOfCreatureBrain.Graze)
                {
                    _biteLeft -= dt;
                    if (_biteLeft <= 0L)
                    {
                        _headDown = !_headDown;
                        _biteLeft = _headDown ? 4L + _random.NextDouble() * 5L : 1.5 + _random.NextDouble() * 2L;
                    }
                    Eating = _headDown;
                }
                else if (to.Length > 0.01)
                {
                    DesiredVelocity.SetFrom(to.Normalized() * WalkSpeed);
                }
                break;
            case var c16_ when c16_ == BrainStateOfCreatureBrain.Curious:
                var target = trail ?? near.Position;
                LookAt = target;
                var to2 = target - position;
                double stop = (trail is not null) ? TrailGap : 6.0;
                if (to2.Length > stop)
                {
                    // Si se queda atrás, trota para alcanzarte.
                    double pace = ((trail is not null) && to2.Length > stop + 4L) ? RunSpeed * 0.7 : WalkSpeed;
                    DesiredVelocity.SetFrom(to2.Normalized() * pace);
                }
                break;
            case var c17_ when c17_ == BrainStateOfCreatureBrain.Flee:
                if (near is not null)
                {
                    var away = (position - near.Position);
                    away.Normalize();
                    DesiredVelocity.SetFrom(away * RunSpeed);
                    LookAt = near.Position;
                    // mira atrás mientras huye
                }
                break;
            case var c18_ when c18_ == BrainStateOfCreatureBrain.Warn:
                LookAt = (near is { } t19_ ? t19_.Position : default(Vector3));
                break;
            case var c20_ when c20_ == BrainStateOfCreatureBrain.Sleep:
            case var c21_ when c21_ == BrainStateOfCreatureBrain.Calm:
            case var c22_ when c22_ == BrainStateOfCreatureBrain.Follow:
                break;
            default: throw new DartStateError("switch");
        }
    }

    public void _pickGoal()
    {
        System.Func<Vector3, bool> no = Avoid;
        for (long i = 0; i < AvoidTries; i++)
        {
            _pickGoalOnce();
            if ((no is null) || (!no(_goal)))
            {
                return;
            }
        }
        // Nada mejor alrededor: se queda en casa.
        _goal.SetFrom(Home);
    }

    public void _pickGoalOnce()
    {
        double a = _random.NextDouble() * 2L * System.Math.PI;
        double r = HomeRadius * System.Math.Sqrt(_random.NextDouble());
        // Sobre el plano tangente del hogar (sin conocer el mundo).
        var t = Up.Cross(Vector3.Create(0.0, 0.0, 1.0));
        if (t.Length2 < 1e-6)
        {
            t = Up.Cross(Vector3.Create(1.0, 0.0, 0.0));
        }
        t.Normalize();
        var b = Up.Cross(t);
        b.Normalize();
        var o23_ = _goal;
        o23_.SetFrom(Home);
        o23_.AddScaled(t, System.Math.Cos(a) * r);
        o23_.AddScaled(b, System.Math.Sin(a) * r);
    }
}
