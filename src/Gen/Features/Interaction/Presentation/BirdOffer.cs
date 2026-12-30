// Traducido de features/interaction/presentation/bird_offer.dart.
#nullable disable
namespace Worldloom.Features.Interaction.Presentation;

public static partial class BirdOfferLib
{

    /// <summary>
    /// El ave como objetivo único de la E (`recursos.md` §5.1): solo si es el
    /// objetivo bajo el punto de mira, la E la monta (a ≤ [Ride.mountGap] de
    /// su cuerpo y esperando) o la llama (`mount.md` §15.7).
    /// Salvaje, la E le da las bayas con [feed] (`mount.md` §16);
    /// descansando, no está.
    /// </summary>
    public static IEnumerable<InteractOffer> BirdOffers(WorldGame game, System.Func<bool> feed = null)
    {
        var r = game.LocalState;
        if (r.Mounted || r.Mounting)
        {
            yield break;
        }
        var bird = r.Bird;
        double size = bird.Genome.Size;
        if (r.Status == BirdStatus.Resting)
        {
            yield break;
        }
        if (r.Status == BirdStatus.Wild)
        {
            if (feed is null)
            {
                yield break;
            }
            yield return new InteractOffer(key: "ave", point: bird.Body.Position.Clone(), radius: 0.45 * size, reach: Ride.TameReach + bird.Genome.GroundOffset, label: $"E  Dar {Ride.TameBerries} bayas", name: "Ave salvaje", act: feed);
            yield break;
        }
        // El juego ya publica «se puede montar» (`mount.md` §5) cada cuadro.
        bool canMount = (((Vector3 BirdComing, DartList<(Vector3 At, double Far, long Hearts, string Hint, double Loved, double Progress, double Pulse, string Ride, long Which)> Hearts, Vector3 MountPrompt, DartList<(Vector3 At, double Far, string Name)> Tags))(object)game.Marks.Value).MountPrompt is not null;
        yield return new InteractOffer(key: "ave", point: bird.Body.Position.Clone(), radius: 0.45 * size, reach: DartDouble.Infinity, shyNear: Ride.MountReach(bird.Genome) + bird.Genome.GroundOffset, label: canMount ? "E  Montar" : "E  Llamar al ave", name: "Ave", act: () =>
        {
            game.Interact(aimed: true);
            return true;
        });
    }
}
