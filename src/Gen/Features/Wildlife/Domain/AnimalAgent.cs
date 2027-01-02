// Traducido de features/wildlife/domain/animal_agent.dart.
#nullable disable
namespace Worldloom.Features.Wildlife.Domain;


/// <summary>
/// Qué hace un animal (`pesca_y_cocina.md` §3.3 y §13.3–13.4).
/// [back]: vuelve caminando a su casa pasado el susto. [sleep]: echado.
/// [waking]: se levanta (0,5 s) y después huye o pasea.
/// </summary>
public sealed partial class AnimalState : DartEnum
{
    public static readonly AnimalState Graze = new("graze", 0);
    public static readonly AnimalState Walk = new("walk", 1);
    public static readonly AnimalState Alert = new("alert", 2);
    public static readonly AnimalState Flee = new("flee", 3);
    public static readonly AnimalState Back = new("back", 4);
    public static readonly AnimalState Sleep = new("sleep", 5);
    public static readonly AnimalState Waking = new("waking", 6);
    public static readonly AnimalState Dying = new("dying", 7);
    /// <summary>Bebe en la orilla (`fauna_por_planeta.md` §8.6).</summary>
    public static readonly AnimalState Drink = new("drink", 8);
    /// <summary>El zorro se acerca agachado a su presa.</summary>
    public static readonly AnimalState Stalk = new("stalk", 9);
    /// <summary>La corre un momento.</summary>
    public static readonly AnimalState Chase = new("chase", 10);

    public static readonly DartList<AnimalState> Values = DartList<AnimalState>.Unmodifiable(new AnimalState[] { Graze, Walk, Alert, Flee, Back, Sleep, Waking, Dying, Drink, Stalk, Chase });

    private AnimalState(string enumName, long enumIndex) : base(enumName, enumIndex) { }
}

/// <summary>Lo que el animal pregunta del mundo (como `FlightWorld`, sin conocerlo).</summary>
public interface AnimalGround
{

    /// <summary>Radio del suelo en la dirección unitaria [d].</summary>
    double FloorRadius(Vector3 d);

    /// <summary>Hay agua en [d].</summary>
    bool IsWater(Vector3 d);
}

/// <summary>
/// Un suelo que sabe el de cada animal por la altura de sus pies
/// (`fauna_por_planeta.md` §8.1): lo picado de su propia sección, no la
/// del viajero. NaN: ahí no hay malla todavía (da la vuelta).
/// </summary>
public interface AnimalGroundAt
{

    double FloorRadiusAt(Vector3 d, double feet);
}

/// <summary>
/// Las rocas, los troncos y lo construido (`fauna_por_planeta.md` §8.10):
/// cuánto hay que correr una esfera de radio [r] en [p] para que no los toque
/// (null si no toca nada).
/// </summary>
public interface AnimalSolids
{
    Vector3 Push(Vector3 p, double r);
}

/// <summary>
/// Un animal vivo: casa, posición sobre el suelo y su cerebro de fórmulas
/// (§3.3). Sin física: camina sobre la esfera y se apoya en el suelo, que
/// consulta a 5 Hz (escalonado entre animales).
/// </summary>
public partial class AnimalAgent
{
    /// <summary>Tope del giro de la cabeza (rad, ~70°, `pesca_y_cocina.md` §13.3).</summary>
    public const double LookMax = 1.2;
    /// <summary>Se vuelve a preguntar el suelo al moverse más que esto (u).</summary>
    public const double GroundReuse = 0.01;
    /// <summary>
    /// Quieto, cada cuánto se vuelve a preguntar (s): el suelo puede irse
    /// de abajo (lo picaste, o la boca de una cueva llegó después que él) y
    /// quedaba parado en el aire (`fauna_por_planeta.md` §8.5).
    /// </summary>
    public const double GroundRecheck = 1.5;
    /// <summary>
    /// Un borde: el suelo cambia más de [cliffStep] u en un paso y con más
    /// pendiente que [cliffSlope]. No lo cruza (§8.5).
    /// </summary>
    public const double CliffStep = 0.6;
    /// <summary>
    /// Un borde: el suelo cambia más de [cliffStep] u en un paso y con más
    /// pendiente que [cliffSlope]. No lo cruza (§8.5).
    /// </summary>
    public const double CliffSlope = 3.0;
    /// <summary>
    /// Ladera que ningún animal de tierra sube ni baja (tangente, 50°, §8.11)
    /// y el tramo en que se mide (u): una piedra suelta no cuenta.
    /// </summary>
    public const double SteepSlope = 1.2, SteepRun = 0.8;

    /// <summary>Si en [dir] el suelo es una pared (§8.11): ahí no nace nadie.</summary>
    public static bool IsWall(System.Func<Vector3, double> floor, Vector3 dir)
    {
        double r = floor(dir);
        if (!double.IsFinite(r)) return false;
        var t = dir.Cross(System.Math.Abs(dir.Y) < 0.9 ? Vector3.Create(0.0, 1.0, 0.0) : Vector3.Create(1.0, 0.0, 0.0));
        t.Normalize();
        var b = dir.Cross(t);
        double slope(Vector3 way)
        {
            double h1 = floor((dir * r + way * SteepRun).Normalized()), h2 = floor((dir * r - way * SteepRun).Normalized());
            return double.IsFinite(h1 - h2) ? (h1 - h2) / (2 * SteepRun) : 0.0;
        }
        double x = slope(t), y = slope(b);
        return x * x + y * y > SteepSlope * SteepSlope;
    }

    readonly Vector3 _steepFrom = new Vector3(default(Vector3.CtorZero));
    double _steepFloor = double.NaN, _steepAge;

    /// <summary>
    /// Si desde hace [SteepRun] u viene subiendo o bajando una pared: el que
    /// llevas atado va contigo.
    /// </summary>
    bool _onWall(double floor)
    {
        if (Lead is not null || !double.IsFinite(floor)) { _steepFloor = double.NaN; return false; }
        double run = _steepFrom.DistanceTo(Position);
        if (double.IsFinite(_steepFloor) && _steepAge < 1.5)
        {
            double rise = System.Math.Abs(floor - _steepFloor);
            run = System.Math.Sqrt(System.Math.Max(0, run * run - System.Math.Pow(Position.Length - _steepFrom.Length, 2)));
            if (run > SteepRun * 0.5 && rise > SteepSlope * run) return true;
            if (run < SteepRun) return false;
        }
        _steepFrom.SetFrom(Position);
        _steepFloor = floor;
        _steepAge = 0;
        return false;
    }
    /// <summary>
    /// Escondido detrás de algo (`pesca_y_cocina.md` §13.3.1): solo te oye,
    /// a esta fracción de la distancia de alerta.
    /// </summary>
    public const double HiddenScale = 0.4;
    public readonly long Id;
    public readonly AnimalDef Def;
    /// <summary>Grupo de la manada (−1: va solo). Al huir uno, huye el grupo (§13.3).</summary>
    public readonly long Group;
    /// <summary>Noche a la que cambia de despierto a dormido (0,35–0,65, §13.4).</summary>
    public double SleepThreshold;
    /// <summary>Casa (sobre el suelo).</summary>
    public readonly Vector3 Home;
    public readonly double Size;
    public readonly DartRandom _rand;
    public readonly Vector3 Position = new Vector3(default(Vector3.CtorZero));
    /// <summary>Hacia dónde mira (tangente al suelo, unitario).</summary>
    public readonly Vector3 Heading = Vector3.Create(1.0, 0.0, 0.0);
    public AnimalState State = AnimalState.Graze;
    public double _stateT = 0.0;
    public double Speed = 0.0;
    /// <summary>Paso: avanza con la distancia recorrida (para las patas).</summary>
    public double Gait = 0.0;
    /// <summary>Cabeza baja al comer (0–1) y alerta (0–1), suavizadas.</summary>
    public double HeadDown = 0.0;
    /// <summary>Cabeza baja al comer (0–1) y alerta (0–1), suavizadas.</summary>
    public double Alertness = 0.0;
    /// <summary>
    /// Giro de la cabeza respecto del cuerpo (rad, + a la derecha),
    /// echado (0 de pie, 1 dormido), agachado antes de huir (0–1) y giro
    /// del rumbo (rad/s, + a la derecha, para inclinarse en las curvas).
    /// Todo suavizado. La cabeza va con `HeadAim` (`criaturas.md` §4.5.5):
    /// topes, resorte exacto y meta estable, sin saltar de un lado al otro
    /// cuando la amenaza queda detrás.
    /// </summary>
    public double SleepK = 0.0;
    /// <summary>
    /// Giro de la cabeza respecto del cuerpo (rad, + a la derecha),
    /// echado (0 de pie, 1 dormido), agachado antes de huir (0–1) y giro
    /// del rumbo (rad/s, + a la derecha, para inclinarse en las curvas).
    /// Todo suavizado. La cabeza va con `HeadAim` (`criaturas.md` §4.5.5):
    /// topes, resorte exacto y meta estable, sin saltar de un lado al otro
    /// cuando la amenaza queda detrás.
    /// </summary>
    public double Crouch = 0.0;
    /// <summary>
    /// Giro de la cabeza respecto del cuerpo (rad, + a la derecha),
    /// echado (0 de pie, 1 dormido), agachado antes de huir (0–1) y giro
    /// del rumbo (rad/s, + a la derecha, para inclinarse en las curvas).
    /// Todo suavizado. La cabeza va con `HeadAim` (`criaturas.md` §4.5.5):
    /// topes, resorte exacto y meta estable, sin saltar de un lado al otro
    /// cuando la amenaza queda detrás.
    /// </summary>
    public double TurnRate = 0.0;
    private HeadAim _aimLate;
    private bool _aimLateSet;
    public HeadAim _aim
    {
        get
        {
            if (!_aimLateSet) { _aimLate = new HeadAim(new HeadLimits(yawMax: LookMax, omega: 9.0).Scaled(Def.Length * Size)); _aimLateSet = true; }
            return _aimLate;
        }
        set { _aimLate = value; _aimLateSet = true; }
    }
    /// <summary>Nocturno de día ya en su casa: se desvanece (§13.4).</summary>
    public bool Hidden = false;
    /// <summary>Huyó este paso (para contagiar a la manada).</summary>
    public bool StartedFleeing = false;
    /// <summary>Golpes que lleva.</summary>
    public long Wounds = 0;
    /// <summary>Muerte: segundos desde que cayó (−1 vivo).</summary>
    public double DyingT = -1.0;
    /// <summary>Aparecer (0 → 1 en 0,8 s).</summary>
    public double Fade = 0.0;
    public readonly Vector3 _goal = new Vector3(default(Vector3.CtorZero));
    /// <summary>Dónde estaba antes de avanzar este paso.</summary>
    public readonly Vector3 _from = new Vector3(default(Vector3.CtorZero));
    /// <summary>La última consulta del suelo y dónde se hizo.</summary>
    public double _floorAt = DartDouble.Nan;
    public double _floorAge = 0.0;
    public readonly Vector3 _floorFrom = new Vector3(default(Vector3.CtorZero));
    public double _groundT;
    public double _radius = 0.0;
    public double _radiusTarget = 0.0;
    public double _zig = 0.0;
    public double _idlePhase = 0.0;
    public double _clock = 0.0;
    public double _threatDist = DartDouble.Infinity;
    public double _closing = 0.0;
    public double _panicIn = -1.0;
    public bool _wakeToFlee = false;
    public bool _glancing = false;
    public bool _hideAtHome = false;
    public readonly Vector3 _threat = new Vector3(default(Vector3.CtorZero));
    public readonly Vector3 _panicFrom = new Vector3(default(Vector3.CtorZero));
    // Temporales (sin `Vector3` nuevos por cuadro).
    public readonly Vector3 _up = new Vector3(default(Vector3.CtorZero));
    // Temporales (sin `Vector3` nuevos por cuadro).
    public readonly Vector3 _want = new Vector3(default(Vector3.CtorZero));
    // Temporales (sin `Vector3` nuevos por cuadro).
    public readonly Vector3 _tmp = new Vector3(default(Vector3.CtorZero));
    // Temporales (sin `Vector3` nuevos por cuadro).
    public readonly Vector3 _ahead = new Vector3(default(Vector3.CtorZero));
    // Temporales (sin `Vector3` nuevos por cuadro).
    public readonly Vector3 _prevHeading = new Vector3(default(Vector3.CtorZero));
    /// <summary>
    /// Granja (`granja.md` §5.4): a quien sigue (atraído con comida; no
    /// huye mientras tanto) y cuánto le queda dormido por un dardo.
    /// </summary>
    public Vector3 Lead;
    public double Drowsy = 0.0;
    /// <summary>
    /// Tope de lo rápido que sigue a [lead], en partes de su huida: 0,7
    /// con comida; atado con el lazo, 1 (sigue a la montura,
    /// `fauna_por_planeta.md` §3).
    /// </summary>
    public double LeadPace = 0.7;

    public AnimalAgent(long id, AnimalDef def, Vector3 home, double size, long seed, double groundPhase = 0.0, long group = -1)
    {
        this.Id = id;
        this.Def = def;
        this.Home = home;
        this.Size = size;
        this.Group = group;
        this._rand = new DartRandom(seed);
        this._groundT = groundPhase;
        Position.SetFrom(Home);
        _goal.SetFrom(Home);
        _stateT = 1L + _rand.NextDouble() * 4L;
        SleepThreshold = 0.35 + 0.3 * _rand.NextDouble();
        _idlePhase = _rand.NextDouble() * 20L;
        _seedLife();
        var up = Home.Normalized();
        var t = up.Cross(Vector3.Create(0.0, 1.0, 0.0));
        if (t.Length2 < 1e-6)
        {
            t = up.Cross(Vector3.Create(1.0, 0.0, 0.0));
        }
        Heading.SetFrom(D.Also(t, o1_ => { o1_.Normalize(); }));
    }

    public double LookYaw
    {
        get => _aim.Yaw;
    }

    /// <summary>De qué huye o a qué mira (la amenaza de este paso).</summary>
    public Vector3 Threat
    {
        get => _threat;
    }

    public bool Dead
    {
        get => DyingT >= 0L;
    }

    /// <summary>
    /// Lo que avanza en un ciclo de patas (u): la zancada del cuerpo de
    /// esqueleto con el largo de su pata (`fauna_por_planeta.md` §8.6). El
    /// ritmo sube apenas con la rapidez: a zancada fija un conejo huyendo
    /// daba 30 pasos por segundo y se veía como piezas sueltas.
    /// </summary>
    public double StrideAt(double v) => AnimalRig.Stride(Def, Def.Length * Size, v);

    /// <summary>Lo atraen o lo durmieron: no le teme a nada.</summary>
    public bool Calm
    {
        get => (Lead is not null) || Drowsy > 0L;
    }

    /// <summary>Distancia de alerta: la mitad si el jugador va despacio.</summary>
    public double AlertRange(double playerSpeed)
    {
        return (playerSpeed < 1L) ? Def.Alert * 0.5 : Def.Alert;
    }

    /// <summary>Recibe un golpe. Devuelve true si murió con este.</summary>
    public bool Hit(long damage)
    {
        if (Dead)
        {
            return false;
        }
        Wounds += damage;
        if (Wounds >= Def.Hits)
        {
            State = AnimalState.Dying;
            DyingT = 0.0;
            Speed = 0.0;
            return true;
        }
        State = AnimalState.Flee;
        _panicked = false;
        Quarry = null;
        _stateT = 4.0;
        SleepK = System.Math.Min(SleepK, 0.3);
        return false;
    }

    /// <summary>Un compañero de manada huyó de [from]: huye en [delay] s (§13.3).</summary>
    public void Panic(Vector3 from, double delay)
    {
        if (Dead || (State == AnimalState.Flee) || _panicIn >= 0L)
        {
            return;
        }
        _panicIn = delay;
        _panicFrom.SetFrom(from);
    }

    /// <summary>
    /// Un paso de [dt] con el jugador en [player] yendo a [playerSpeed].
    /// El ave ([bird] a [birdSpeed]) también asusta (§13.3); [mounted]:
    /// el jugador va en el ave y solo cuenta ella. [night]: 0 día, 1 noche.
    /// </summary>
    public void Step(double dt, Vector3 player, double playerSpeed, AnimalGround g, Vector3 bird = null, double birdSpeed = 0.0, bool mounted = false, double night = 0.0, bool playerHidden = false, double worldAge = double.NaN)
    {
        Fade = System.Math.Min(1.0, Fade + (dt / 0.8));
        StartedFleeing = false;
        if (Dead)
        {
            DyingT += dt;
            return;
        }
        _clock += dt;
        var o2_ = _up;
        o2_.SetFrom(Position);
        o2_.Normalize();
        _prevHeading.SetFrom(Heading);
        // La amenaza que más asusta: la de menor distancia / alerta.
        if (Drowsy > 0L)
        {
            Drowsy = System.Math.Max(0.0, Drowsy - dt);
            if (State != AnimalState.Sleep)
            {
                _goToSleep();
            }
        }
        double range = AlertRange(playerSpeed) * (playerHidden ? (double)(HiddenScale) : (double)(1L));
        double dist = (mounted || Calm) ? DartDouble.Infinity : Position.DistanceTo(player);
        double threatSpeed = playerSpeed;
        _threat.SetFrom(player);
        if ((bird is not null) && (!Calm))
        {
            double br = (birdSpeed > 4L) ? Def.Alert * 1.6 : AlertRange(birdSpeed);
            double bd = Position.DistanceTo(bird);
            if ((bd / br) < (dist / range))
            {
                range = br;
                dist = bd;
                threatSpeed = birdSpeed;
                _threat.SetFrom(bird);
            }
        }
        if (dt > 0L && double.IsFinite(_threatDist) && double.IsFinite(dist))
        {
            _closing = _ease(_closing, (_threatDist - dist) / dt, 4.0, dt);
        }
        _threatDist = dist;
        bool awake = Drowsy <= 0L && Animals.Awake(Def, night, SleepThreshold);
        _stateT -= dt;
        if (_panicIn >= 0L)
        {
            _panicIn -= dt;
            if (_panicIn < 0L)
            {
                _flee(3.0);
                _panicked = true;
            }
        }
        // Huye de lo que lo asustó hasta que quien juega esté a la vista.
        if (_panicked && ((State != AnimalState.Flee) || dist < range))
        {
            _panicked = false;
        }
        if (_panicked)
        {
            _threat.SetFrom(_panicFrom);
        }
        _stepLife(dt, worldAge, g, _groundT - dt <= 0);
        if (!_followLead(dt))
        {
            switch (State)
            {
                case var c3_ when c3_ == AnimalState.Graze:
                    Speed = _ease(Speed, 0.0, 8.0, dt);
                    if (dist < range)
                    {
                        _enter(AnimalState.Alert, 4.0);
                    }
                    else if (!awake)
                    {
                        _goToSleep();
                    }
                    else if (_stateT <= 0L)
                    {
                        _nextErrand(night);
                    }
                    break;
                case var c4_ when c4_ == AnimalState.Walk:
                    double left = _groundWay(_goal);
                    // De espaldas a su meta gira casi en el sitio: con el arco
                    // abierto se metía al agua al salir de la orilla.
                    double facing = (left > 1e-6) ? D.Clamp((double)(_want.Dot(Heading) / left), 0.15, 1.0) : 1.0;
                    Speed = _ease(Speed, Def.WalkSpeed * Size * facing, 4.0, dt);
                    if (dist < range)
                    {
                        _enter(AnimalState.Alert, 4.0);
                    }
                    else if (!awake)
                    {
                        _goToSleep();
                    }
                    else if (left < System.Math.Max(0.05, Speed * 0.25) || _stateT <= 0L)
                    {
                        _enter(AnimalState.Graze, _grazeTime());
                    }
                    else
                    {
                        _turnToward(_want, 3.0, dt);
                    }
                    break;
                case var c6_ when c6_ == AnimalState.Alert:
                    Speed = _ease(Speed, 0.0, 10.0, dt);
                    // Primero la cabeza; el cuerpo solo si queda muy de costado.
                    var o7_ = _want;
                    o7_.SetFrom(_threat);
                    o7_.Sub(Position);
                    if (System.Math.Abs(_yawTo(_want)) > 1.0)
                    {
                        _turnToward(_want, 1.5, dt);
                    }
                    double held = 4L - _stateT;
                    if (dist < range * 0.6 || (held > 0.6 && (_closing > 0.3 || threatSpeed > 3L)))
                    {
                        _flee(3.0);
                    }
                    else if (dist > range * 1.3 || _stateT <= 0L)
                    {
                        // Se quedó quieto: vuelve a comer, con ojeadas.
                        _enter(AnimalState.Graze, 2L + _rand.NextDouble() * 2L);
                    }
                    break;
                case var c8_ when c8_ == AnimalState.Flee:
                    Speed = _ease(Speed, Def.FleeSpeed, 6.0, dt);
                    var o9_ = _want;
                    o9_.SetFrom(Position);
                    o9_.Sub(_threat);
                    if ((Def.Kind == AnimalKind.Rabbit) || (Def.Kind == AnimalKind.Fox))
                    {
                        // Zigzag del conejo (y un poco del zorro).
                        _zig += dt * 5L;
                        _up.CrossInto(_want, _tmp);
                        _want.AddScaled(_tmp, System.Math.Sin(_zig) * ((Def.Kind == AnimalKind.Fox) ? 0.3 : 0.8));
                    }
                    _turnToward(_want, 8.0, dt);
                    if (Position.DistanceTo(_threat) > Def.Alert * 3L && _stateT <= 0L)
                    {
                        _enter(AnimalState.Back, 30.0);
                    }
                    break;
                case var c10_ when c10_ == AnimalState.Back:
                    // Vuelve a casa caminando, un poco más rápido que al pasear.
                    Speed = _ease(Speed, Def.WalkSpeed * Size * 1.4, 3.0, dt);
                    var o11_ = _want;
                    o11_.SetFrom(Home);
                    o11_.Sub(Position);
                    if (dist < range)
                    {
                        _enter(AnimalState.Alert, 4.0);
                    }
                    else if (_want.Length < 0.6 || _stateT <= 0L)
                    {
                        if ((!awake) && (Def.Activity == AnimalActivity.Day))
                        {
                            _enter(AnimalState.Sleep, 0.0);
                        }
                        else if (_hideAtHome && (!awake))
                        {
                            Hidden = true;
                            _enter(AnimalState.Graze, 99.0);
                        }
                        else
                        {
                            _hideAtHome = false;
                            _enter(AnimalState.Graze, _grazeTime());
                        }
                    }
                    else
                    {
                        _turnToward(_want, 3.0, dt);
                    }
                    break;
                case var c12_ when c12_ == AnimalState.Sleep:
                    Speed = _ease(Speed, 0.0, 6.0, dt);
                    if (dist < range * 0.35)
                    {
                        _enter(AnimalState.Waking, 0.5);
                        _wakeToFlee = true;
                    }
                    else if (awake && _stateT <= 0L)
                    {
                        _enter(AnimalState.Waking, 1.0);
                        _wakeToFlee = false;
                    }
                    break;
                case var c13_ when c13_ == AnimalState.Waking:
                    Speed = 0.0;
                    if (_stateT <= 0L)
                    {
                        if (_wakeToFlee)
                        {
                            _flee(3.0);
                        }
                        else
                        {
                            _enter(AnimalState.Graze, 1L + _rand.NextDouble() * 2L);
                        }
                    }
                    break;
                case var c14_ when c14_ == AnimalState.Dying:
                    break;
                case var c30_ when c30_ == AnimalState.Drink:
                    Speed = _ease(Speed, 0.0, 12.0, dt);
                    if (dist < range)
                    {
                        _enter(AnimalState.Alert, 4.0);
                    }
                    else if (_stateT <= 0L)
                    {
                        _pickGoal();
                        _enter(AnimalState.Walk, 14.0);
                    }
                    break;
                case var c31_ when (c31_ == AnimalState.Stalk) || (c31_ == AnimalState.Chase):
                    _stepHunt(dt, dist < range);
                    break;
                default: throw new DartStateError("switch");
            }
        }
        _updateLook(dt, dist, range);
        double targetHead = (((State == AnimalState.Graze) && _stateT > 0.5 && (!_glancing)) || (State == AnimalState.Sleep) || (State == AnimalState.Drink)) ? 1.0 : 0.0;
        HeadDown = _ease(HeadDown, targetHead, 3.0, dt);
        Alertness = _ease(Alertness, (State == AnimalState.Alert) ? 1.0 : 0.0, 6.0, dt);
        bool lying = State == AnimalState.Sleep;
        SleepK = _ease(SleepK, lying ? 1.0 : 0.0, ((State == AnimalState.Waking) && _wakeToFlee) ? 8.0 : 2.0, dt);
        // Se agacha si la amenaza se acerca (anticipa la huida).
        double wantCrouch = (State == AnimalState.Alert) ? (D.Clamp((double)_closing, 0.0, 1.0) * 0.6 + (1L - D.Clamp((double)(dist / range), 0.0, 1.0)) * 0.4) : ((State == AnimalState.Stalk) ? 0.8 : 0.0);
        Crouch = _ease(Crouch, wantCrouch, 6.0, dt);
        // Avanzar sobre la esfera; no entrar al agua.
        _from.SetFrom(Position);
        if (Speed > 1e-4)
        {
            double step = Speed * dt;
            Position.AddScaled(Heading, step);
            Gait += step / StrideAt(Speed);
        }
        if (g is AnimalSolids solids && (Speed > 1e-4 || Fade < 0.2)) _goAround(solids, dt);
        _groundT -= dt;
        if (_groundT <= 0L)
        {
            // El agua, a 5 Hz cerca o huyendo; lejos y tranquilo, 2,5 Hz.
            _groundT = (dist > 12L && (State != AnimalState.Flee) && (!_toShore)) ? 0.4 : 0.2;
            var o15_ = _ahead;
            o15_.SetFrom(Position);
            o15_.AddScaled(Heading, 0.4);
            o15_.Normalize();
            // Parado no mira: quieto en la orilla se daba vuelta cada vez.
            if (Speed > 0.02 && (State != AnimalState.Dying) && (State != AnimalState.Drink) && g.IsWater(_ahead))
            {
                if (_toShore && (State == AnimalState.Walk))
                {
                    // Llegó a beber: se queda de este lado.
                    _enter(AnimalState.Drink, 5.0 + 4.0 * _rand.NextDouble());
                }
                else
                {
                    // Agua adelante: media vuelta.
                    Heading.Negate();
                    if (State == AnimalState.Walk)
                    {
                        _pickGoal(alone: true);
                    }
                }
            }
        }
        // El suelo, en cada paso (`fauna_por_planeta.md` §8.1): antes se
        // tomaba cada 0,2–0,4 s y se suavizaba, y huyendo por una loma el
        // animal se enterraba y desaparecía. Caché: quieto (menos de
        // [groundReuse] desde la última consulta) no pregunta.
        double floor = _floorAt;
        _floorAge += dt;
        if (_floorAge > GroundRecheck || _floorFrom.DistanceToSquared(Position) > GroundReuse * GroundReuse || (!double.IsFinite(_floorAt)))
        {
            var o16_ = _tmp;
            o16_.SetFrom(Position);
            o16_.Normalize();
            floor = _askFloor(g, _tmp);
            _steepAge += dt;
            if (_atEdge(g, floor) || _onWall(floor))
            {
                // Un barranco o la pared de un pozo: se queda de este lado y
                // sigue por el borde.
                Position.SetFrom(_from);
                _up.CrossInto(Heading, _tmp);
                Heading.SetFrom(_tmp);
                if (D.IsOdd(Id))
                {
                    Heading.Negate();
                }
                if ((State == AnimalState.Walk) || (State == AnimalState.Back))
                {
                    _pickGoal(alone: true);
                }
                floor = _floorAt;
            }
            else
            {
                _floorAt = floor;
                _floorFrom.SetFrom(Position);
            }
            _floorAge = 0.0;
        }
        if (!double.IsFinite(floor))
        {
            // Ahí no hay suelo mallado (lo picado aún sin malla): no entra, da
            // la vuelta.
            Position.SetFrom(_from);
            Heading.Negate();
            if ((State == AnimalState.Walk) || (State == AnimalState.Back))
            {
                _pickGoal(alone: true);
            }
            floor = (_radius > 0L) ? _radius : Position.Length;
        }
        _radiusTarget = floor;
        // Hasta la primera consulta _radius vale 0: escalar con eso llevaba al
        // animal al centro del planeta y de ahí a NaN.
        if (_radius == 0)
        {
            _radius = _radiusTarget;
        }
        // Sube al instante (nunca bajo el suelo); al bajar, se suaviza apenas
        // (queda un pelo por encima, nunca por debajo).
        _radius = (_radiusTarget >= _radius) ? _radiusTarget : _ease(_radius, _radiusTarget, 30.0, dt);
        double len = Position.Length;
        if (len > 0L && _radius > 0L)
        {
            Position.Scale(_radius / len);
        }
        // Que la cabeza siga tangente al nuevo arriba.
        var o17_ = _up;
        o17_.SetFrom(Position);
        o17_.Normalize();
        Heading.AddScaled(_up, -Heading.Dot(_up));
        if (Heading.Length2 > 1e-12)
        {
            Heading.Normalize();
        }
        if (dt > 0L)
        {
            _prevHeading.CrossInto(Heading, _tmp);
            double yawRate = System.Math.Asin(D.Clamp((double)_tmp.Dot(_up), -1.0, 1.0)) / dt;
            TurnRate = _ease(TurnRate, D.Clamp((double)yawRate, -6.0, 6.0), 6.0, dt);
        }
        _recover();
    }

    double _blocked;

    /// <summary>
    /// No atraviesa lo sólido (§8.10): mira el pecho y la cadera, sale de lo
    /// que toque sin levantarse del suelo y dobla para rodearlo. Trabado un
    /// segundo, va a otro lado.
    /// </summary>
    void _goAround(AnimalSolids solids, double dt)
    {
        double length = Def.Length * Size, r = System.Math.Clamp(length * 0.2, 0.02, 1.2);
        // Al aparecer dentro de una piedra sale de una vez; andando, a su paso.
        double most = Fade < 0.2 ? length * 2 + 2 : (Speed * 1.6 + 0.4) * dt;
        var hit = false;
        for (var part = 0; part < 2; part++)
        {
            var push = solids.Push(Position + Heading * (length * (part == 0 ? 0.35 : -0.25)) + _up * (r * 1.4), r);
            if (push is null) continue;
            var side = push - _up * push.Dot(_up);
            var far = side.Length;
            if (far < 1e-5) continue;
            side = side / far;
            Position.AddScaled(side, System.Math.Min(far, most));
            if (part > 0 || Heading.Dot(side) > -0.05) continue;
            hit = true;
            // A lo largo de la pared, hacia donde ya iba; de frente, siempre al mismo lado.
            var along = Heading - side * Heading.Dot(side);
            if (along.Length < 0.25) along = _up.Cross(side) * (D.IsOdd(Id) ? 1.0 : -1.0);
            _turnToward(along + side * 0.25, 10.0, dt);
        }
        _blocked = hit ? _blocked + dt : System.Math.Max(0, _blocked - dt * 0.5);
        if (_blocked < 1) return;
        _blocked = 0;
        if (State == AnimalState.Back) _enter(AnimalState.Graze, 3.0);
        else if (State == AnimalState.Walk) _pickGoal(alone: true);
    }

    public double _askFloor(AnimalGround g, Vector3 d)
    {
        return ((g is AnimalGroundAt) && _radius > 0L) ? ((AnimalGroundAt)g).FloorRadiusAt(d, _radius) : g.FloorRadius(d);
    }

    /// <summary>
    /// Si el suelo [floor] del punto al que dio el paso está al otro lado de
    /// un borde. Si el que cambió es el de donde estaba (se lo picaron), no
    /// es un borde: cae. El que te sigue atado baja contigo.
    /// </summary>
    public bool _atEdge(AnimalGround g, double floor)
    {
        if (_radius <= 0L || (Lead is not null) || (!double.IsFinite(floor)))
        {
            return false;
        }
        if (!double.IsFinite(_floorAt))
        {
            return false;
        }
        double moved = _floorFrom.DistanceTo(Position);
        bool jump(double a, double b)
        {
            return System.Math.Abs((a - b)) > CliffStep && System.Math.Abs((a - b)) > CliffSlope * moved;
        }
        if (!jump(floor, _floorAt))
        {
            return false;
        }
        var o18_ = _tmp;
        o18_.SetFrom(_from);
        o18_.Normalize();
        return !jump(_askFloor(g, _tmp), _floorAt);
    }

    public void _flee(double t)
    {
        if (State != AnimalState.Flee)
        {
            StartedFleeing = true;
        }
        _panicIn = -1.0;
        _enter(AnimalState.Flee, t);
    }

    /// <summary>
    /// Sigue a [lead] (`granja.md` §5.4): camina detrás, a 0,5 u más su
    /// largo. false si no hay a quién seguir (o duerme).
    /// </summary>
    public bool _followLead(double dt)
    {
        var l = Lead;
        if ((l is null) || Drowsy > 0L)
        {
            return false;
        }
        var o19_ = _want;
        o19_.SetFrom(l);
        o19_.Sub(Position);
        _want.AddScaled(_up, -_want.Dot(_up));
        double gap = _want.Length;
        double keep = 0.5 + Def.Length * Size;
        if (gap > keep)
        {
            if (State != AnimalState.Walk)
            {
                _enter(AnimalState.Walk, 1.0);
            }
            double want = System.Math.Min(Def.FleeSpeed * LeadPace, Def.WalkSpeed * Size * (1L + 2L * (gap - keep)));
            Speed = _ease(Speed, want, 5.0, dt);
            _turnToward(_want, 5.0, dt);
        }
        else
        {
            if (State != AnimalState.Graze)
            {
                _enter(AnimalState.Graze, 1.0);
            }
            Speed = _ease(Speed, 0.0, 8.0, dt);
        }
        return true;
    }

    public void _goToSleep()
    {
        if (Def.Activity == AnimalActivity.Night)
        {
            // Nocturno de día: a su madriguera y se desvanece.
            _hideAtHome = true;
            _enter(AnimalState.Back, 30.0);
        }
        else if (Drowsy <= 0L && (Def.Activity == AnimalActivity.Day) && _groundWay(Home) > 1.5)
        {
            // De noche, a su casa antes de echarse.
            _enter(AnimalState.Back, 30.0);
        }
        else
        {
            _enter(AnimalState.Sleep, 0.0);
        }
    }

    /// <summary>
    /// Giro de la cabeza: a la amenaza en alerta, de reojo al comer cerca de
    /// ella, acurrucado al dormir y mirando alrededor al pasear.
    /// </summary>
    public void _updateLook(double dt, double dist, double range)
    {
        double want = 0.0;
        _glancing = false;
        switch (State)
        {
            case var c20_ when c20_ == AnimalState.Alert:
                var o21_ = _want;
                o21_.SetFrom(_threat);
                o21_.Sub(Position);
                want = _yawTo(_want);
                break;
            case var c22_ when c22_ == AnimalState.Sleep:
                want = (D.IsEven(Id) ? 1L : -1L) * 0.9;
                break;
            case var c23_ when c23_ == AnimalState.Graze:
                if (dist < range * 2L && System.Math.Sin(_clock * 0.9 + _idlePhase) > 0.6)
                {
                    // Ojeada: levanta la cabeza y mira.
                    var o24_ = _want;
                    o24_.SetFrom(_threat);
                    o24_.Sub(Position);
                    want = _yawTo(_want);
                    _glancing = true;
                }
                else
                {
                    want = 0.5 * System.Math.Sin(_clock * 0.35 + _idlePhase);
                }
                break;
            case var c25_ when c25_ == AnimalState.Walk:
            case var c26_ when c26_ == AnimalState.Back:
                want = 0.3 * System.Math.Sin(_clock * 0.5 + _idlePhase);
                break;
            default:
                want = 0.0;
                break;
        }
        _aim.Step(dt, wantYaw: want);
    }

    /// <summary>
    /// Ángulo (rad, + a la derecha) de [v] respecto del rumbo, en el plano
    /// del suelo (derecha = arriba × adelante, como el marco del dibujo).
    /// </summary>
    public double _yawTo(Vector3 v)
    {
        double f = v.Dot(Heading);
        _up.CrossInto(Heading, _tmp);
        double r = v.Dot(_tmp);
        if ((f == 0) && (r == 0))
        {
            return 0.0;
        }
        return System.Math.Atan2(r, f);
    }

    /// <summary>
    /// Red de seguridad: si algo dejó la posición o el rumbo sin número
    /// (NaN o infinito), vuelve a su casa en vez de contagiar al mundo.
    /// </summary>
    public void _recover()
    {
        if (_finite(Position) && _finite(Heading) && Heading.Length2 > 0.5)
        {
            return;
        }
        Position.SetFrom(Home);
        _radius = 0.0;
        _radiusTarget = 0.0;
        Speed = 0.0;
        var up = Home.Normalized();
        var t = up.Cross(Vector3.Create(0.0, 1.0, 0.0));
        if (t.Length2 < 1e-6)
        {
            t = up.Cross(Vector3.Create(1.0, 0.0, 0.0));
        }
        Heading.SetFrom(D.Also(t, o27_ => { o27_.Normalize(); }));
    }

    public static bool _finite(Vector3 v)
    {
        return double.IsFinite(v.X) && double.IsFinite(v.Y) && double.IsFinite(v.Z);
    }

    public void _enter(AnimalState s, double t)
    {
        State = s;
        _stateT = t;
        _toShore = false;
    }

    /// <summary>
    /// El próximo lugar donde comer: el sitio de su grupo en esta hora, y
    /// cada uno un poco suelto; sin grupo (o [alone]), a ≤ 3 u de su casa.
    /// </summary>
    public void _pickGoal(bool alone = false)
    {
        double a = _rand.NextDouble() * 2L * System.Math.PI;
        double r = System.Math.Sqrt(_rand.NextDouble());
        if (alone || Group < 0)
        {
            _around(Home, System.Math.Cos(a) * r * 3.0, System.Math.Sin(a) * r * 3.0, _goal);
            return;
        }
        var (x, z) = FaunaLife.Spot(Group, _age, System.Math.Min(FaunaLife.SpotReach, Def.WalkSpeed * 12.0));
        double loose = System.Math.Min(FaunaLife.Loose, Def.WalkSpeed * 2.5);
        _around(Home, x + System.Math.Cos(a) * r * loose, z + System.Math.Sin(a) * r * loose, _goal);
    }

    public void _turnToward(Vector3 want, double rate, double dt)
    {
        // Proyecta al plano tangente y gira la cabeza hacia ahí.
        want.AddScaled(_up, -want.Dot(_up));
        if (want.Length2 < 1e-10)
        {
            return;
        }
        want.Normalize();
        double k = 1L - System.Math.Exp((-rate) * dt);
        var o29_ = Heading;
        o29_.Scale(1L - k);
        o29_.AddScaled(want, k);
        if (Heading.Length2 < 1e-10)
        {
            Heading.SetFrom(want);
        }
        Heading.Normalize();
    }

    public static double _ease(double v, double to, double rate, double dt)
    {
        return v + (to - v) * (1L - System.Math.Exp((-rate) * dt));
    }
}
