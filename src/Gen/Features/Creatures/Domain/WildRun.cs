// Traducido de features/creatures/domain/wild_run.dart.
#nullable disable
namespace Worldloom.Features.Creatures.Domain;


/// <summary>
/// Por dónde corre la salvaje mientras la aguantas (`doma_ganada.md` §3):
/// convierte los tirones de [hold] en los controles de la montura. Dart
/// puro; el mundo se pregunta con [free].
/// </summary>
public partial class WildRun
{
    public const double Range = 30.0;
    public const double Ahead = 5.0;
    /// <summary>Lo más que tarda en bajar a tirarte (s, §2).</summary>
    public const double LandTime = 15.0;
    public readonly HoldOn Hold;
    /// <summary>Dónde empezó: no se aleja más de [range] u.</summary>
    public readonly Vector3 Home;
    /// <summary>Hacia dónde corre (tangente al suelo).</summary>
    public Vector3 Heading;
    /// <summary>La de agua se hunde en vez de corcovear.</summary>
    public readonly bool Swims;
    /// <summary>Con cuánta calma despega (null: no vuela).</summary>
    public readonly double? TakeOffAt;
    /// <summary>
    /// Hasta qué alto sube volando (u). Quien la lleva lo baja si hay
    /// nubes: dentro no se ve hacia dónde tira.
    /// </summary>
    public double Top;
    public double _t = 0.0;
    public double _landing = 0.0;
    public double _hop = 0.0;
    public readonly double _phase;
    /// <summary>Sin agarre y ya en el suelo: te tira ahora.</summary>
    public bool Thrown = false;
    /// <summary>Lo que te inclinas, suavizado (−1 izquierda, 1 derecha).</summary>
    public double Lean = 0.0;

    public WildRun(HoldOn hold, Vector3 position, Vector3 forward, bool swims = false, double? takeOffAt = default, double top = 25.0, long seed = 0)
    {
        this.Hold = hold;
        this.Swims = swims;
        this.TakeOffAt = takeOffAt;
        this.Top = top;
        this.Home = position.Clone();
        this.Heading = forward.Clone();
        this._phase = (double)(D.Mod(seed, 628)) / 100;
    }

    public bool Flying
    {
        get => (TakeOffAt is not null) && Hold.Calm >= TakeOffAt.Value;
    }

    /// <summary>
    /// Un cuadro de [dt] s. [lean]: las teclas del viajero en [input];
    /// [free]: si se puede seguir hacia ese rumbo; [altitude] sobre el
    /// suelo; [airborne] si ya vuela; [aloft] si va en un salto.
    /// </summary>
    public FlightInput Step(double dt, FlightInput input, Vector3 position, Vector3 forward, System.Func<Vector3, bool> free, double altitude = 0.0, bool airborne = false, bool aloft = false)
    {
        _t += dt;
        Lean += (input.Turn - Lean) * (1L - System.Math.Exp((-8L) * dt));
        if (Hold.Result == HoldResult.Going)
        {
            Hold.Step(dt, input.Turn, input.Pitch);
        }
        var up = position.Normalized();
        if (Hold.Result == HoldResult.Thrown)
        {
            // En el aire no te suelta: baja y te tira al llegar (§2).
            _landing += dt;
            if ((!airborne) && (!aloft) || _landing > LandTime)
            {
                Thrown = true;
            }
            return new FlightInput(pitch: airborne ? -0.7 : 0.0, walk: new Vector3(default(Vector3.CtorZero)));
        }
        Buck pull = (Hold.Phase == BuckPhase.Pull) ? (Buck)(Hold.Buck) : (Buck)(null);
        // Lo que se aparta de casa manda volver; si no, un vaivén suave.
        var off = position - Home;
        var flat = off - (up * off.Dot(up));
        double yaw = 0.5 * System.Math.Sin(_t * 0.9 + _phase);
        if (flat.Length > Range)
        {
            double side = up.Cross(Heading).Dot(flat);
            yaw = (Heading.Dot(flat) > (-0.5) * flat.Length) ? ((side > 0L) ? -1.2 : 1.2) : 0.0;
        }
        if (pull == Buck.Left)
        {
            yaw = -2.0;
        }
        if (pull == Buck.Right)
        {
            yaw = 2.0;
        }
        if (airborne)
        {
            Heading = forward - (up * forward.Dot(up));
            if (Heading.Length2 > 1e-9)
            {
                Heading.Normalize();
            }
            double climb = (altitude < Top * 0.7) ? 0.35 : (altitude > Top) ? -0.3 : 0.0;
            return new FlightInput(turn: D.Clamp((double)(yaw / 2.0), -1.0, 1.0), pitch: ((pull == Buck.Stop) && altitude > System.Math.Min((double)6L, Top * 0.4)) ? -0.8 : climb, action: altitude < Top && (pull != Buck.Stop) && (D.Mod(_t, 0.7)) < 0.1, walk: new Vector3(default(Vector3.CtorZero)));
        }
        // En el suelo o en el agua: nunca hacia donde no puede seguir.
        if (!free(Heading))
        {
            yaw = 2.6;
            foreach (double a in DartList<double>.Unmodifiable(new double[] { 0.7, -0.7, 1.4, -1.4, 2.2, -2.2 }))
            {
                if (free(_turned(Heading, up, a)))
                {
                    yaw = D.Sign(a) * 2.6;
                    break;
                }
            }
        }
        Heading = _turned(Heading, up, yaw * dt);
        bool stop = pull == Buck.Stop;
        _hop = stop ? _hop + dt : 0.0;
        return new FlightInput(walk: Heading * ((stop && (!Swims)) ? 0.12 : 1.0), action: (stop && (!Swims) && (D.Mod(_hop, 0.45)) < 0.1) || Flying && (D.Mod(_t, 0.4)) < 0.2, descend: stop && Swims);
    }

    /// <summary>[v] girado [a] hacia la derecha alrededor de [up].</summary>
    public static Vector3 _turned(Vector3 v, Vector3 up, double a)
    {
        var f = v - (up * v.Dot(up));
        if (f.Length2 < 1e-9)
        {
            return v;
        }
        f.Normalize();
        var o1_ = ((f * System.Math.Cos(a)) + (up.Cross(f) * System.Math.Sin(a)));
        o1_.Normalize();
        return o1_;
    }
}
