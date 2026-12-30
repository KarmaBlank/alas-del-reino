// Traducido de features/flight/domain/flight_state.dart.
#nullable disable
namespace Worldloom.Features.Flight.Domain;


/// <summary>
/// En el suelo (caminando o nadando en la superficie), en el aire
/// (planeando con alas que aletean: el ave), cayendo (el viajero: caída
/// libre, picada o planeo corto con las alas de luz, `mount.md` §6) o bajo
/// el agua (buceando).
/// </summary>
public sealed partial class MotionMode : DartEnum
{
    public static readonly MotionMode Grounded = new("grounded", 0);
    public static readonly MotionMode Airborne = new("airborne", 1);
    public static readonly MotionMode Falling = new("falling", 2);
    public static readonly MotionMode Diving = new("diving", 3);

    public static readonly DartList<MotionMode> Values = DartList<MotionMode>.Unmodifiable(new MotionMode[] { Grounded, Airborne, Falling, Diving });

    private MotionMode(string enumName, long enumIndex) : base(enumName, enumIndex) { }
}

/// <summary>Estado del movimiento de un jugador. Es justo lo que se mandará por red.</summary>
public partial class FlightState
{
    /// <summary>
    /// Planeando montada, cerró las alas con Espacio y cae (`criaturas.md`
    /// §20.4); Espacio otra vez las abre. Se apaga al tocar el suelo.
    /// </summary>
    public bool WingsShut;
    /// <summary>
    /// A pie (`santuarios_y_mazmorras.md` §3): [gliding] planea con la tela
    /// de luz; [hooked] cuelga del gancho; [fling] va por el aire con el
    /// impulso que traía al soltarlo o al dejar el planeo.
    /// </summary>
    public bool Gliding;
    /// <summary>
    /// A pie (`santuarios_y_mazmorras.md` §3): [gliding] planea con la tela
    /// de luz; [hooked] cuelga del gancho; [fling] va por el aire con el
    /// impulso que traía al soltarlo o al dejar el planeo.
    /// </summary>
    public bool Hooked;
    /// <summary>
    /// A pie (`santuarios_y_mazmorras.md` §3): [gliding] planea con la tela
    /// de luz; [hooked] cuelga del gancho; [fling] va por el aire con el
    /// impulso que traía al soltarlo o al dejar el planeo.
    /// </summary>
    public bool Fling;
    /// <summary>Deslizándose agachado a pie (`flight.md` «Deslizarse con C»).</summary>
    public bool Sliding;
    /// <summary>
    /// En el aire porque saltó o bajó un escalón a pie (no soltándose del
    /// ave): ahí se conserva la rapidez (`flight.md` «Momentum a pie»).
    /// </summary>
    public bool Hop;
    /// <summary>
    /// A pie con inercia (`flight.md` «Momentum a pie»): lo que queda de la
    /// velocidad vieja que no va hacia [forward] (el derrape al girar
    /// corriendo, u/s, tangente). Se apaga con el agarre del suelo. No
    /// viaja por red (lo rehace la física de cada uno).
    /// </summary>
    public readonly Vector3 Drift;
    /// <summary>Posición en el mundo (el centro del planeta es el origen).</summary>
    public Vector3 Position;
    /// <summary>Dirección horizontal hacia donde mira, tangente a la superficie.</summary>
    public Vector3 Forward;
    public MotionMode Mode;
    /// <summary>
    /// Rapidez horizontal (unidades/segundo). En el suelo puede ser negativa
    /// (caminar hacia atrás).
    /// </summary>
    public double Speed;
    /// <summary>Inclinación de la nariz en radianes (+ sube, − pica).</summary>
    public double PitchAngle;
    /// <summary>Alabeo visual al girar, en radianes.</summary>
    public double Bank;
    /// <summary>
    /// Empuje hacia arriba que dan las alas ahora mismo. Sigue a
    /// [flapPower] con un poco de retraso: así el aleteo crece y se apaga
    /// suave en vez de dar un tirón.
    /// </summary>
    public double Lift;
    /// <summary>Cuánto empuje pidió el último aleteo; se desvanece solo.</summary>
    public double FlapPower;
    /// <summary>Velocidad vertical real (con inercia: no cambia de golpe).</summary>
    public double Climb;
    /// <summary>Aleteos disponibles (puede ser fraccionario mientras recarga).</summary>
    public double Charges;
    /// <summary>Fase de la animación de alas o de pasos (radianes, crece sin límite).</summary>
    public double WingPhase;
    /// <summary>Si el cuadro anterior tenía la acción presionada (para el flanco).</summary>
    public bool ActionHeld;
    /// <summary>Si está parado o flotando sobre agua.</summary>
    public bool InWater;
    /// <summary>
    /// Flota en agua honda: los pies no tocan el fondo (el viajero a pie,
    /// `pesca_y_cocina.md` §5.4). Vadeando, [inWater] sin [afloat].
    /// </summary>
    public bool Afloat;
    /// <summary>
    /// El viajero a pie en el agua (`pesca_y_cocina.md` §5.4.2): caminar,
    /// vadear o nadar, con histéresis. [stanceHeld]: segundos en él;
    /// [wadeDepth]: la hondura bajo los pies, suavizada (u).
    /// </summary>
    public WaterStance Stance = WaterStance.Walk;
    public double StanceHeld = 0.0;
    public double WadeDepth = 0.0;
    /// <summary>Subida que le está dando el aire ahora mismo (para efectos y HUD).</summary>
    public double Updraft;
    /// <summary>
    /// Segundos que le quedan a la voltereta al caer fuerte al suelo (0: de
    /// pie). Mientras dura no se controla.
    /// </summary>
    public double Tumble;
    /// <summary>
    /// Segundos que le quedan a la esquiva (0: no está esquivando,
    /// `loop_criaturas.md` §14). Mientras dura no se controla.
    /// </summary>
    public double Dodge;
    /// <summary>Segundos hasta poder esquivar otra vez.</summary>
    public double DodgeCooldown;
    /// <summary>
    /// Esquiva montada (`combate.md` §14, salto lateral): −1 a la izquierda,
    /// +1 a la derecha, 0 si la esquiva es la rodada de a pie.
    /// </summary>
    public double DodgeSide;
    /// <summary>
    /// Rapidez de bajada (u/s) con la que tocó el suelo en este paso, o 0
    /// si no aterrizó. La lee el juego para el daño por caída (§14.1); no
    /// viaja por red.
    /// </summary>
    public double Impact;

    public FlightState(Vector3 position, Vector3 forward, MotionMode mode = null, double speed = 0.0, double pitchAngle = 0.0, double bank = 0.0, double lift = 0.0, double flapPower = 0.0, double climb = 0.0, double charges = 0.0, double wingPhase = 0.0, bool actionHeld = false, bool inWater = false, bool afloat = false, double updraft = 0.0, double tumble = 0.0, double dodge = 0.0, double dodgeCooldown = 0.0, double dodgeSide = 0.0, double impact = 0.0, Vector3 drift = null, bool hop = false, bool sliding = false, bool wingsShut = false, bool gliding = false, bool hooked = false, bool fling = false)
    {
        mode ??= MotionMode.Grounded;
        this.Position = position;
        this.Forward = forward;
        this.Mode = mode;
        this.Speed = speed;
        this.PitchAngle = pitchAngle;
        this.Bank = bank;
        this.Lift = lift;
        this.FlapPower = flapPower;
        this.Climb = climb;
        this.Charges = charges;
        this.WingPhase = wingPhase;
        this.ActionHeld = actionHeld;
        this.InWater = inWater;
        this.Afloat = afloat;
        this.Updraft = updraft;
        this.Tumble = tumble;
        this.Dodge = dodge;
        this.DodgeCooldown = dodgeCooldown;
        this.DodgeSide = dodgeSide;
        this.Impact = impact;
        this.Hop = hop;
        this.Sliding = sliding;
        this.WingsShut = wingsShut;
        this.Gliding = gliding;
        this.Hooked = hooked;
        this.Fling = fling;
        this.Drift = drift ?? new Vector3(default(Vector3.CtorZero));
    }

    /// <summary>Vadeando: agua de la rodilla al pecho, con el arma en la mano.</summary>
    public bool Wading
    {
        get => InWater && (Stance == WaterStance.Wade);
    }

    /// <summary>Una copia independiente.</summary>
    public FlightState Copy()
    {
        var o1_ = new FlightState(position: Position.Clone(), forward: Forward.Clone());
        o1_.SetFrom(this);
        return o1_;
    }

    /// <summary>Copia [o] en este estado (sin crear vectores nuevos).</summary>
    public void SetFrom(FlightState o)
    {
        Position.SetFrom(o.Position);
        Forward.SetFrom(o.Forward);
        Mode = o.Mode;
        Speed = o.Speed;
        PitchAngle = o.PitchAngle;
        Bank = o.Bank;
        Lift = o.Lift;
        FlapPower = o.FlapPower;
        Climb = o.Climb;
        Charges = o.Charges;
        WingPhase = o.WingPhase;
        ActionHeld = o.ActionHeld;
        InWater = o.InWater;
        Afloat = o.Afloat;
        Stance = o.Stance;
        StanceHeld = o.StanceHeld;
        WadeDepth = o.WadeDepth;
        Updraft = o.Updraft;
        Tumble = o.Tumble;
        Dodge = o.Dodge;
        DodgeCooldown = o.DodgeCooldown;
        DodgeSide = o.DodgeSide;
        Impact = o.Impact;
        Drift.SetFrom(o.Drift);
        Hop = o.Hop;
        Sliding = o.Sliding;
        WingsShut = o.WingsShut;
        Gliding = o.Gliding;
        Hooked = o.Hooked;
        Fling = o.Fling;
    }

    /// <summary>
    /// Este estado pasa a ser el punto [t] (0..1) entre [a] y [b]: lo que se
    /// dibuja entre dos pasos de la física. Lo discreto (modo, agua) es el de
    /// [b].
    /// </summary>
    public void SetLerp(FlightState a, FlightState b, double t)
    {
        double mix(double x, double y)
        {
            return x + (y - x) * t;
        }
        SetFrom(b);
        var o2_ = Position;
        o2_.SetFrom(a.Position);
        o2_.Scale(1L - t);
        o2_.AddScaled(b.Position, t);
        // Adelante: entre los dos, tangente al "arriba" nuevo.
        var f = (a.Forward * (1L - t));
        f.AddScaled(b.Forward, t);
        var u = Position.Normalized();
        f.AddScaled(u, -f.Dot(u));
        if (f.Length2 > 1e-12)
        {
            Forward.SetFrom(f.Normalized());
        }
        Speed = mix(a.Speed, b.Speed);
        PitchAngle = mix(a.PitchAngle, b.PitchAngle);
        Bank = mix(a.Bank, b.Bank);
        Lift = mix(a.Lift, b.Lift);
        FlapPower = mix(a.FlapPower, b.FlapPower);
        Climb = mix(a.Climb, b.Climb);
        Charges = mix(a.Charges, b.Charges);
        WingPhase = mix(a.WingPhase, b.WingPhase);
        Updraft = mix(a.Updraft, b.Updraft);
        Tumble = mix(a.Tumble, b.Tumble);
        Dodge = mix(a.Dodge, b.Dodge);
        DodgeCooldown = mix(a.DodgeCooldown, b.DodgeCooldown);
        var o3_ = Drift;
        o3_.SetFrom(a.Drift);
        o3_.Scale(1L - t);
        o3_.AddScaled(b.Drift, t);
    }

    /// <summary>
    /// Velocidad en el mundo (horizontal hacia adelante + vertical). En el
    /// aire con alas, [speed] va a lo largo de la nariz inclinada.
    /// </summary>
    public Vector3 Velocity
    {
        get => (Forward * ((Mode == MotionMode.Airborne) ? Speed * System.Math.Cos(PitchAngle) : Speed)) + (Up * Climb) + Drift;
    }

    public bool IsGrounded
    {
        get => Mode == MotionMode.Grounded;
    }

    public bool IsDiving
    {
        get => Mode == MotionMode.Diving;
    }

    public bool IsFalling
    {
        get => Mode == MotionMode.Falling;
    }

    /// <summary>"Arriba" local: desde el centro del planeta hacia el jugador.</summary>
    public Vector3 Up
    {
        get => Position.Normalized();
    }

    /// <summary>Derecha local (regla de la mano derecha: derecha = arriba × adelante).</summary>
    public Vector3 Right
    {
        get
        {
            var o4_ = Up.Cross(Forward);
            o4_.Normalize();
            return o4_;
        }
    }
}
