#nullable disable
namespace Worldloom.Features.Creatures.Domain;

/// <summary>Qué le parece a una salvaje lo que llevas en la mano (`criaturas.md` §17.10.7).</summary>
public enum FoodMood { None, Wants, Curious, Refuses }

/// <summary>
/// La doma se entiende por el cuerpo (`criaturas.md` §17.10.7): cómo responde una
/// salvaje a tu comida y cómo te ofrece el lomo o la cabeza. Reglas puras.
/// </summary>
public static class BodyTalk
{
    /// <summary>Hasta dónde nota lo que llevas en la mano (u).</summary>
    public const double Notice = 10;
    /// <summary>Con la confianza llena se ofrece si estás a menos de esto de su cuerpo (u).</summary>
    public const double Offer = 4;
    /// <summary>Cuánto baja el lomo al ofrecerlo, en partes de su alto de pie.</summary>
    public const double KneelDepth = 0.42;
    /// <summary>Lo que dura contenta: con su favorita y con lo demás (s).</summary>
    public const double JoyLoved = 2.4, JoyLiked = 1.1;
    /// <summary>Las de hasta este tamaño dan saltitos; las grandes, solo la cola y la cabeza.</summary>
    public const double Hopper = 1.3;

    public static FoodMood MoodFor(SpeciesDef s, string held, bool grown = true)
    {
        if (!FoodClick.Feeds(held, inFight: false)) return FoodMood.None;
        var t = TameDiet.Taste(s, held, grown: grown);
        return t == Taste.Loved || t == Taste.Half ? FoodMood.Wants : t == Taste.Liked ? FoodMood.Curious : FoodMood.Refuses;
    }

    /// <summary>Las orejas: −0,3 adelante (atenta), 0 sueltas, +0,6 atrás (no le gusta).</summary>
    public static double Ears(FoodMood m) => m switch
    {
        FoodMood.Wants => -0.3, FoodMood.Curious => -0.12, FoodMood.Refuses => 0.6, _ => 0,
    };

    /// <summary>
    /// A qué distancia de tu lado se queda la que te sigue: con cada corazón, más
    /// cerca. La tímida que aún no confía no baja de lo que la asusta.
    /// </summary>
    public static double Gap(double size, long hearts, bool shy)
    {
        double gap = size + 2.5 - 0.4 * System.Math.Min(hearts, 4);
        return shy && hearts < 3 ? System.Math.Max(gap, size + TrustRules.ShyMinDistance) : gap;
    }

    /// <summary>
    /// Se acerca a la comida sin que se la hayas dado: si le gusta, si vas con calma
    /// y si no está huyendo, dormida ni amenazando.
    /// </summary>
    public static bool Comes(FoodMood m, double distance, PlayerMotion motion, BrainStateOfCreatureBrain state) =>
        m == FoodMood.Wants && distance < Notice && motion != PlayerMotion.Running && motion != PlayerMotion.FlyingLow
        && state != BrainStateOfCreatureBrain.Flee && state != BrainStateOfCreatureBrain.Sleep && state != BrainStateOfCreatureBrain.Warn;

    /// <summary>
    /// Las riendas que se escurren de las manos cuando son flojas para ella: de 0
    /// (agarradas) a 1 (se fueron); se van de a poco y las vuelves a tomar de golpe.
    /// </summary>
    public static double Slide(double time, long missing)
    {
        if (missing <= 0) return 0;
        double period = missing == 1 ? 1.3 : 0.9, t = time % period / period;
        return t < 0.8 ? t / 0.8 * (t / 0.8) : 1 - (t - 0.8) / 0.2;
    }
}
