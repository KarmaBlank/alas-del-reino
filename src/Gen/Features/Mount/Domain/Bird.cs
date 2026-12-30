// Traducido de features/mount/domain/bird.dart.
#nullable disable
namespace Worldloom.Features.Mount.Domain;


/// <summary>Qué está haciendo el ave (`mount.md` §4–7).</summary>
public sealed partial class BirdMode : DartEnum
{
    /// <summary>Quieta en el suelo (o flotando en el agua), esperando.</summary>
    public static readonly BirdMode Waiting = new("waiting", 0);
    /// <summary>
    /// Viene volando sola hacia el viajero (llamada con E, o porque te
    /// alejaste mucho).
    /// </summary>
    public static readonly BirdMode Coming = new("coming", 1);
    /// <summary>Baja a posarse en [BirdState.anchor].</summary>
    public static readonly BirdMode Landing = new("landing", 2);
    /// <summary>
    /// Da vueltas en el aire alrededor de [BirdState.anchor] (te bajaste en
    /// pleno vuelo).
    /// </summary>
    public static readonly BirdMode Circling = new("circling", 3);
    /// <summary>Con el viajero encima: la controla el jugador.</summary>
    public static readonly BirdMode Mounted = new("mounted", 4);
    /// <summary>
    /// Quedaste muy lejos: vuela en círculos bien arriba de ti, lista para
    /// bajar cuando la llames (`mount.md` §15). Va al final: el coop manda
    /// el índice.
    /// </summary>
    public static readonly BirdMode Escort = new("escort", 5);

    public static readonly DartList<BirdMode> Values = DartList<BirdMode>.Unmodifiable(new BirdMode[] { Waiting, Coming, Landing, Circling, Mounted, Escort });

    private BirdMode(string enumName, long enumIndex) : base(enumName, enumIndex) { }
}

/// <summary>
/// Estado del ave. Cuerpo como [FlightState] (lo mismo que se dibuja y se
/// manda por red) y, volando sola, su velocidad en el mundo.
/// </summary>
public partial class BirdState
{
    public readonly FlightState Body;
    /// <summary>Qué ave es (tamaño, colores, forma): sale de una semilla.</summary>
    public BirdGenome Genome;
    /// <summary>Velocidad en el mundo mientras vuela sola (el piloto la integra).</summary>
    public readonly Vector3 Velocity;
    /// <summary>Centro de las vueltas o punto donde se posa.</summary>
    public readonly Vector3 Anchor;
    public BirdMode Mode;
    /// <summary>Segundos en el modo actual (las vueltas duran un rato y luego baja).</summary>
    public double Timer;

    public BirdState(FlightState body, BirdGenome genome, Vector3 velocity = null, Vector3 anchor = null, BirdMode mode = null, double timer = 0.0)
    {
        mode ??= BirdMode.Waiting;
        this.Body = body;
        this.Genome = genome;
        this.Mode = mode;
        this.Timer = timer;
        this.Velocity = velocity ?? new Vector3(default(Vector3.CtorZero));
        this.Anchor = anchor ?? new Vector3(default(Vector3.CtorZero));
    }

    public BirdState Copy()
    {
        var o1_ = new BirdState(body: Body.Copy(), genome: Genome);
        o1_.SetFrom(this);
        return o1_;
    }

    public void SetFrom(BirdState o)
    {
        Body.SetFrom(o.Body);
        Velocity.SetFrom(o.Velocity);
        Anchor.SetFrom(o.Anchor);
        Mode = o.Mode;
        Timer = o.Timer;
        Genome = o.Genome;
    }

    public void SetLerp(BirdState a, BirdState b, double t)
    {
        SetFrom(b);
        Body.SetLerp(a.Body, b.Body, t);
        var o2_ = Velocity;
        o2_.SetFrom(a.Velocity);
        o2_.Scale(1L - t);
        o2_.AddScaled(b.Velocity, t);
    }

    /// <summary>
    /// Dónde va sentado el viajero: sobre el lomo, según la inclinación y el
    /// alabeo del ave.
    /// </summary>
    public Vector3 Saddle
    {
        get => SaddleOf(Body, Genome.SaddleHeight);
    }

    public static Vector3 SaddleOf(FlightState body, double height)
    {
        var up = body.Up;
        double cp = System.Math.Cos(body.PitchAngle);
        double sp = System.Math.Sin(body.PitchAngle);
        var nose = (body.Forward * cp) + (up * sp);
        var pitchedUp = (up * cp) - (body.Forward * sp);
        double cb = System.Math.Cos(body.Bank);
        double sb = System.Math.Sin(body.Bank);
        var u = (pitchedUp * cb) + (body.Right * sb);
        return body.Position + (u * height) - (nose * (height * 0.12));
    }
}
public static partial class BirdLib
{
    /// <summary>Aletea cuanto quieras y no hay techo.</summary>
    public static readonly FlightAbilities BirdAbilities = new FlightAbilities(level: 5L, flapCharges: 99L, ceiling: DartDouble.Infinity, glideSink: 0.35, flapLift: 3.8, airRecharge: 99.0, canBoost: true);
    /// <summary>El viajero a pie: no aletea (solo cae y planea corto, `mount.md` §8).</summary>
    public static readonly FlightAbilities WalkerAbilities = new FlightAbilities(level: 1L, flapCharges: 0L, ceiling: 16.0, glideSink: 0.6, flapLift: 0.0, airRecharge: 0.0, canBoost: false);
}
