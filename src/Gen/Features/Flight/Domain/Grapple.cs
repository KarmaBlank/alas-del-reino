// Traducido de features/flight/domain/grapple.dart.
#nullable disable
namespace Worldloom.Features.Flight.Domain;


/// <summary>
/// Los números del gancho y del planeo a pie (`santuarios_y_mazmorras.md`
/// §3.1 y §3.2). Dart puro: la física los usa en su paso fijo.
/// </summary>
public static partial class GrappleTuning
{
    /// <summary>
    /// Los niveles (§3.3): hasta dónde llega el hilo (u) y a qué rapidez
    /// recoge (u/s).
    /// </summary>
    public static readonly DartList<HookLevel> Levels = DartList<HookLevel>.Unmodifiable(new HookLevel[]
    {
        new HookLevel(range: 45.0, reel: 15.0),
        new HookLevel(range: 60.0, reel: 17.0),
        new HookLevel(range: 80.0, reel: 19.0),
        new HookLevel(range: 100.0, reel: 21.0),
    });
    /// <summary>A qué rapidez vuela la punta (u/s).</summary>
    public const double ThrowSpeed = 90.0;
    /// <summary>
    /// Aceleración al recoger (u/s²). Quien ya va más rápido hacia el ancla
    /// no se frena: el impulso se respeta.
    /// </summary>
    public const double ReelAccel = 34.0;
    /// <summary>El tirón entra en este tiempo (s), así no da un golpe seco.</summary>
    public const double EaseIn = 0.16;
    /// <summary>
    /// Parte de la gravedad que se siente colgado: lo bastante para que se
    /// columpie, sin que el arco se caiga.
    /// </summary>
    public const double GravityShare = 0.55;
    /// <summary>Lo que empujan WASD de lado mientras cuelga (u/s²).</summary>
    public const double Steer = 11.0;
    /// <summary>Tope de la rapidez con el hilo (u/s).</summary>
    public const double MaxSpeed = 26.0;
    /// <summary>
    /// Cuánto de lo que va de lado se pierde al acortarse el hilo: lejos
    /// casi nada; a menos de [settle] u, lo bastante para llegar derecho.
    /// </summary>
    public const double Settle = 12.0;
    /// <summary>
    /// Cuánto de lo que va de lado se pierde al acortarse el hilo: lejos
    /// casi nada; a menos de [settle] u, lo bastante para llegar derecho.
    /// </summary>
    public const double SettleFar = 0.6;
    /// <summary>
    /// Cuánto de lo que va de lado se pierde al acortarse el hilo: lejos
    /// casi nada; a menos de [settle] u, lo bastante para llegar derecho.
    /// </summary>
    public const double SettleNear = 2.4;
    /// <summary>
    /// A esta distancia del ancla llegó: suelta y da un saltito de [mantle]
    /// u/s, para quedar encima del borde.
    /// </summary>
    public const double Arrive = 0.9;
    /// <summary>
    /// A esta distancia del ancla llegó: suelta y da un saltito de [mantle]
    /// u/s, para quedar encima del borde.
    /// </summary>
    public const double Mantle = 3.6;
    /// <summary>Con Espacio se suelta sumando esto hacia arriba (u/s).</summary>
    public const double JumpOff = 3.0;
    /// <summary>Lo que perdona de una caída tras soltarlo (u): el impulso te sube.</summary>
    public const double FallForgive = 4.0;
    /// <summary>
    /// Tras soltar: arrastre del aire (1/s), control con WASD (u/s²) y lo
    /// más que se conserva al tocar el suelo (u/s).
    /// </summary>
    public const double FlingDrag = 0.06;
    /// <summary>
    /// Tras soltar: arrastre del aire (1/s), control con WASD (u/s²) y lo
    /// más que se conserva al tocar el suelo (u/s).
    /// </summary>
    public const double AirControl = 7.0;
    /// <summary>
    /// Tras soltar: arrastre del aire (1/s), control con WASD (u/s²) y lo
    /// más que se conserva al tocar el suelo (u/s).
    /// </summary>
    public const double FlingLand = 10.0;

    /// <summary>El nivel [n] (desde 1), o null si todavía no lo tiene.</summary>
    public static HookLevel Level(long n)
    {
        return (n <= 0) ? (HookLevel)(null) : (HookLevel)(Levels[System.Math.Min(n, Levels.Length) - 1]);
    }
}

/// <summary>Los números del planeo a pie: solo baja; ni sube ni acelera solo.</summary>
public static partial class FootGlide
{
    /// <summary>Los niveles (§3.3): lo que baja (u/s) y la rapidez con W (u/s).</summary>
    public static readonly DartList<GlideLevel> Levels = DartList<GlideLevel>.Unmodifiable(new GlideLevel[]
    {
        new GlideLevel(sink: 1.3, fast: 7.5),
        new GlideLevel(sink: 1.0, fast: 9.0),
        new GlideLevel(sink: 0.75, fast: 10.5),
    });
    /// <summary>Rapidez con S (u/s).</summary>
    public const double Slow = 3.0;
    /// <summary>Lo que gira hacia donde miras (rad/s).</summary>
    public const double TurnRate = 2.2;
    /// <summary>Rapidez de sobra (del gancho o de la montura): se pierde despacio.</summary>
    public const double CarryRate = 0.35;
    /// <summary>Rapidez de sobra (del gancho o de la montura): se pierde despacio.</summary>
    public const double SpeedRate = 1.6;
    /// <summary>Con qué firmeza frena la caída al abrirse (1/s).</summary>
    public const double CatchRate = 5.0;
    /// <summary>Qué parte de una térmica lo sube.</summary>
    public const double Thermal = 0.8;
    /// <summary>Altura mínima para abrirlo (u).</summary>
    public const double OpenHeight = 0.6;

    /// <summary>El nivel [n] (desde 1), o null si todavía no lo tiene.</summary>
    public static GlideLevel Level(long n)
    {
        return (n <= 0) ? (GlideLevel)(null) : (GlideLevel)(Levels[System.Math.Min(n, Levels.Length) - 1]);
    }
}

/// <summary>Un nivel del gancho.</summary>
public partial class HookLevel
{
    public readonly double Range;
    public readonly double Reel;

    public HookLevel(double range, double reel)
    {
        this.Range = range;
        this.Reel = reel;
    }
}

/// <summary>Un nivel del planeo a pie.</summary>
public partial class GlideLevel
{
    public readonly double Sink;
    public readonly double Fast;

    public GlideLevel(double sink, double fast)
    {
        this.Sink = sink;
        this.Fast = fast;
    }

    /// <summary>Rapidez sin tocar nada.</summary>
    public double Cruise
    {
        get => Fast * 0.73;
    }
}

/// <summary>
/// El hilo prendido: su ancla (que se puede mover: tu criatura) y el
/// largo, que solo se acorta.
/// </summary>
public partial class GrappleLine
{
    /// <summary>Rapidez a la que recoge (u/s) y a qué distancia del ancla llegó (u).</summary>
    public readonly double Reel;
    /// <summary>Rapidez a la que recoge (u/s) y a qué distancia del ancla llegó (u).</summary>
    public readonly double Arrive;
    /// <summary>Dónde está prendido ahora.</summary>
    public System.Func<Vector3> Anchor;
    public double Length;
    public double Age = 0.0;

    public GrappleLine(System.Func<Vector3> anchor, double length, double reel = 15.0, double arrive = 0.9)
    {
        this.Anchor = anchor;
        this.Length = length;
        this.Reel = reel;
        this.Arrive = arrive;
    }

    /// <summary>
    /// La velocidad tras [dt] colgando en [at] con velocidad [v]. [push]:
    /// lo que piden WASD (tangente, largo 0..1).
    /// </summary>
    public Vector3 Swing(Vector3 at, Vector3 v, Vector3 up, Vector3 push, double gravity, double dt)
    {
        Age += dt;
        var to = Anchor() - at;
        double d = to.Length;
        var @out = v.Clone();
        @out.AddScaled(up, (-gravity) * GrappleTuning.GravityShare * dt);
        if (d < 1e-4)
        {
            return @out;
        }
        var dir = to / d;
        if (push is not null)
        {
            @out.AddScaled(push - (dir * push.Dot(dir)), GrappleTuning.Steer * dt);
        }
        // El hilo no se estira: lo que se aleja se convierte en columpio, sin
        // perder rapidez (en pasos discretos, cortarlo sin más la come).
        if (d < Length)
        {
            Length = d;
        }
        double speed = @out.Length;
        double along = @out.Dot(dir);
        if (along < 0L)
        {
            @out.AddScaled(dir, -along);
            double side = @out.Length;
            if (side > 0.5 && speed > side)
            {
                @out.Scale(speed / side);
            }
            along = 0.0;
        }
        if (along < Reel)
        {
            double k = System.Math.Min(1.0, Age / GrappleTuning.EaseIn);
            double ease = k * k * (3L - 2L * k);
            @out.AddScaled(dir, System.Math.Min(GrappleTuning.ReelAccel * ease * dt, Reel - along));
        }
        // Al recoger, lo que va de lado crece (como quien patina y junta los
        // brazos) y cerca del ancla daba vueltas sin llegar: se le quita a
        // medida que el hilo se acorta. Columpiándose sin recoger no toca nada.
        double closing = @out.Dot(dir);
        if (closing > 0L)
        {
            double near = D.Clamp((double)(1L - ((d - Arrive) / GrappleTuning.Settle)), 0.0, 1.0);
            double loss = GrappleTuning.SettleFar + (GrappleTuning.SettleNear - GrappleTuning.SettleFar) * near;
            var side = @out - (dir * closing);
            @out.SetFrom(side * System.Math.Exp((((-loss) * closing) / System.Math.Max(d, 0.5)) * dt));
            @out.AddScaled(dir, closing);
        }
        double now = @out.Length;
        if (now > GrappleTuning.MaxSpeed && now > v.Length)
        {
            @out.Scale(System.Math.Max(GrappleTuning.MaxSpeed, v.Length) / now);
        }
        return @out;
    }
}
