#nullable disable
namespace Worldloom.Features.Farm.Presentation;

/// <summary>El ciclo de los animales de corral: que se entienda mirándolos y que alguien pueda darles de comer por ti (`granja.md` §7.1 y §7.2).</summary>
public partial class FarmController
{
    /// <summary>Saca cosas de los cofres de una base.</summary>
    public System.Action<long, DartMap<string, long>> FromChest;

    /// <summary>La que cuida animales da de comer a una pareja por corral, con comida del cofre y si cabe la cría.</summary>
    void _feedPens(long @base)
    {
        if (FromChest is null) return;
        var chests = Build().ChestsOf(@base);
        foreach (var pen in PenRules.Of(Build(), @base))
        {
            if (PenFeeding.Pair(_state.PenAnimals(pen.Id).Values, chests, _age) is not { } pair) continue;
            FromChest(@base, new DartMap<string, long> { { pair.Food, 2L } });
            foreach (var a in new[] { pair.A, pair.B })
                _request(new DartMap<string, object> { { "k", "alimentar" }, { "pen", pen.Id }, { "a", a }, { "f", pair.Food }, { "ay", true } });
            // Un corral por vuelta: los cofres ya cambiaron.
            return;
        }
    }

    /// <summary>Qué hacer con el animal que tienes delante, si no hay otra cosa que avisar.</summary>
    string _animalHint()
    {
        if (!Camp.FreeOnFoot || Game.LocalState.Mounted) return null;
        var hand = Camp.InHand?.Id;
        if (hand is not null && FarmAnimals.OfItem(hand) is not null) return null;
        if (_penHere() is { } pen)
        {
            var all = _state.PenAnimals(pen.Id).Values;
            if (hand is not null && _feedTarget(pen.Id, hand) is not null) return null;
            return PenFeeding.Say(all, _age);
        }
        if (_wild?.Nearest(_pos, 2.0) is { } l && !l.Tied && l.Agent.Drowsy <= 0 && l.Lure.Left <= 0 && hand != FarmItems.Lazo)
            return $"{l.Species.Name}: come {PenFeeding.Foods(l.Species)}. Con eso en la mano o un lazo, te sigue a un corral";
        return null;
    }
}
