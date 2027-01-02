#nullable disable
namespace Worldloom.Features.Player.Domain;

/// <summary>
/// El cuerpo propio en 1.ª persona (`primera_persona_v2.md` §3): hacia dónde
/// mira mientras la vista gira, y dónde queda el codo de cada brazo.
/// Los rumbos son ángulos (rad) alrededor del arriba.
/// </summary>
public sealed class OwnBody
{
    /// <summary>Hasta aquí gira solo la cabeza.</summary>
    public const double HeadTurn = 50 * System.Math.PI / 180;
    /// <summary>
    /// Y mirando derecho abajo, hasta aquí: nadie se mira los pies de costado,
    /// y con el cuerpo girado el codo quedaba delante de los ojos.
    /// </summary>
    public const double HeadTurnDown = 12 * System.Math.PI / 180;

    /// <summary>Cuánto gira sola la cabeza mirando [down] hacia abajo (0 al frente, 1 a los pies).</summary>
    public static double Limit(double down)
    {
        var t = System.Math.Clamp((down - 0.3) / 0.45, 0, 1);
        return HeadTurn + (HeadTurnDown - HeadTurn) * t * t * (3 - 2 * t);
    }
    /// <summary>
    /// Montado, mirando hacia atrás (§3.6): cuánto se endereza el cuerpo y se pone
    /// detrás de la vista. [a]: lo girado de la vista (rad). Echado adelante como va el
    /// jinete, uno se veía su propio torso sin cabeza.
    /// </summary>
    public static double LookingBack(double a)
    {
        var t = System.Math.Clamp((System.Math.Abs(a) * 180 / System.Math.PI - 45) / 55, 0, 1);
        return t * t * (3 - 2 * t);
    }

    /// <summary>Al dar el paso, se para cuando le falta esto para la vista.</summary>
    public const double Settled = 4 * System.Math.PI / 180;
    /// <summary>Más de costado que esto, camina hacia atrás (y no de lado).</summary>
    public const double Backing = 100 * System.Math.PI / 180, BackingOut = 80 * System.Math.PI / 180;

    /// <summary>Cuánto más largo que la mitad del camino es cada hueso estirado: el codo queda doblado y el brazo entra por la esquina.</summary>
    public const double Slack = 1.22;

    /// <summary>Está dando el paso para alcanzar la vista.</summary>
    public bool Stepping { get; private set; }
    /// <summary>Camina hacia atrás: las piernas van al revés.</summary>
    public bool Back { get; private set; }

    public static double Wrap(double a) => System.Math.IEEERemainder(a, 2 * System.Math.PI);

    /// <summary>
    /// El rumbo que quiere el cuerpo. [body]: el que lleva; [view]: el de la
    /// vista; [move]: hacia dónde camina (null, quieto); [down]: cuánto mira
    /// hacia abajo (0–1).
    /// </summary>
    public double Heading(double body, double view, double? move, double down = 0)
    {
        var limit = Limit(down);
        if (move is { } m)
        {
            Stepping = false;
            var a = Wrap(m - view);
            Back = System.Math.Abs(a) > (Back ? BackingOut : Backing);
            if (Back) a = Wrap(a + System.Math.PI);
            return view + System.Math.Clamp(a, -limit, limit);
        }
        Back = false;
        var off = System.Math.Abs(Wrap(view - body));
        Stepping = off > limit || Stepping && off > Settled;
        return Stepping ? view : body;
    }

    /// <summary>
    /// El antebrazo más largo que se dibuja, contra el de verdad: unos tres puños
    /// de la muñeca al codo, como en una persona.
    /// </summary>
    public const double MostForearm = 1.25;

    /// <summary>
    /// Lo más largo del brazo de arriba. Lo que falte hasta el hombro queda detrás de la
    /// vista: antes se estiraba hasta 11 huesos y cruzaba la pantalla (§3.5).
    /// </summary>
    public const double MostUpper = 4;
    /// <summary>Lo más lejos que una mano queda de su hombro (huesos), y cuánto se acerca a lo más.</summary>
    public const double MostReach = 4.9, MostNear = 0.45;

    /// <summary>
    /// Cuánto acercar [wrist] al ojo (el origen), por su rayo, para que el brazo alcance
    /// desde [shoulder]: 1 si ya llega.
    /// </summary>
    public static double Within(Vector3 shoulder, Vector3 wrist, double bones)
    {
        double most = bones * MostReach;
        if (wrist.DistanceTo(shoulder) <= most) return 1;
        double lo = MostNear, hi = 1;
        for (int i = 0; i < 12; i++)
        {
            double k = (lo + hi) / 2;
            if ((wrist * k).DistanceTo(shoulder) <= most) lo = k; else hi = k;
        }
        return lo;
    }

    /// <summary>Dónde empieza el brazo de arriba: el hombro, o más cerca si no llega.</summary>
    public static Vector3 Shoulder(Vector3 elbow, Vector3 shoulder, double bones)
    {
        var way = shoulder - elbow;
        double far = way.Length, most = bones * MostUpper;
        return far <= most ? shoulder : elbow + way * (most / far);
    }

    /// <summary>
    /// El codo entre [shoulder] y [wrist], hacia [pole]. Los dos huesos miden
    /// lo mismo; si la mano queda más lejos que [bones] cada uno, se estiran
    /// lo justo, y el codo sigue apenas doblado.
    /// </summary>
    public static Vector3 Elbow(Vector3 shoulder, Vector3 wrist, Vector3 pole, double bones)
    {
        var way = wrist - shoulder;
        var half = way.Length / 2;
        if (half < 1e-9) return shoulder + pole.Normalized() * bones;
        way.Normalize();
        var side = pole - way * pole.Dot(way);
        if (side.Length2 < 1e-10) side = System.Math.Abs(way.Y) < 0.9 ? Vector3.Create(0, -1, 0) - way * -way.Y : Vector3.Create(1, 0, 0) - way * way.X;
        side.Normalize();
        var bone = System.Math.Max(bones, half * Slack);
        // El antebrazo no crece: pasado su largo, el codo se queda a esa distancia de
        // la mano, con el mismo doblez, y lo que falta lo pone el brazo de arriba,
        // que ya sale del cuadro.
        var fore = System.Math.Min(bone, bones * MostForearm);
        var straight = half / bone;
        return wrist - way * (fore * straight) + side * (fore * System.Math.Sqrt(1 - straight * straight));
    }
}
