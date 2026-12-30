// Traducido de features/creatures/domain/food_click.dart.
#nullable disable
namespace Worldloom.Features.Creatures.Domain;


/// <summary>
/// Dar de comer con el clic (`criaturas.md` §17.10.4): con bayas o pez en
/// la mano y fuera de una pelea, el clic se lo da a la criatura de al
/// lado, a pie, nadando o montado; nunca le pega.
/// </summary>
public static partial class FoodClick
{
    /// <summary>
    /// La compañera recibe la comida a pie solo si está a menos de esto (u)
    /// y más cerca que la salvaje (§17.4).
    /// </summary>
    public const double CompanionReach = 3.0;

    /// <summary>
    /// La comida que se le puede dar a una criatura con [held] en la mano
    /// (bayas, peces, cosecha: `TameDiet.foodOf`, §17.12).
    /// </summary>
    public static Food Of(string held)
    {
        return TameDiet.FoodOf(held);
    }

    /// <summary>
    /// Si el clic es para dar de comer y no de la pelea: comida en la mano
    /// y sin pelea en curso ([inFight]). Montado o nadando da igual.
    /// </summary>
    public static bool Feeds(string held, bool inFight)
    {
        return (!inFight) && ((Of(held) is not null) || IsDish(held));
    }

    /// <summary>Un plato (`progreso_doma.md` §4).</summary>
    public static bool IsDish(string held)
    {
        return (held is not null) && (Dishes.OfItem(held) is not null);
    }

    /// <summary>
    /// A quién va la comida: el índice en [wildGaps] (distancia de cada
    /// salvaje a ti, del borde del cuerpo) de la más cercana a menos de
    /// [TrustRules.feedReach]; -1 para la compañera de afuera (a
    /// [companionDistance] de ti); null si nadie.
    ///
    /// Montado ([riding]) la compañera es la montura que llevas debajo: la
    /// comida va a la salvaje si hay alguna a tiro (antes se la comía la
    /// montura, que siempre está a menos de 3 u).
    /// </summary>
    public static long? Target(DartList<double> wildGaps, double? companionDistance = default, bool riding = false)
    {
        long? best = default;
        double bd = TrustRules.FeedReach;
        for (long i = 0; i < wildGaps.Length; i++)
        {
            if (wildGaps[i] < bd)
            {
                bd = wildGaps[i];
                best = i;
            }
        }
        double? c = companionDistance;
        if (c is null)
        {
            return best;
        }
        if (riding)
        {
            return best ?? ((c.Value < CompanionReach) ? (long?)(-1L) : (long?)(null));
        }
        return (c.Value < ((bd < CompanionReach) ? bd : CompanionReach)) ? (long?)(-1L) : (long?)(best);
    }
}
