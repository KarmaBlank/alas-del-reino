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

    /// <summary>El animal de quien se muestra la comida, o null (`granja.md` §7.2).</summary>
    public readonly ValueNotifier<FarmSpecies> Meal = new(null);
    double _mealAt;

    void _stepMeal()
    {
        if (_age < _mealAt && _age > _mealAt - 1) return;
        _mealAt = _age + 0.15;
        Meal.Value = _mealOf();
    }

    FarmSpecies _mealOf()
    {
        if (!Camp.FreeOnFoot || Game.LocalState.Mounted) return null;
        var hand = Camp.InHand?.Id;
        if (hand is not null && FarmAnimals.OfItem(hand) is not null) return null;
        // Solo si se nota que te interesa: agachado, o con comida o un lazo en la mano.
        bool food = hand is not null && hand != FarmItems.Lazo && System.Linq.Enumerable.Any(FarmAnimals.All, a => a.Eats(hand));
        if (!Game.Crouch.Crouched && hand != FarmItems.Lazo && !food) return null;
        var near = _wild?.Nearest(_pos, 3.0) is { } l && l.Agent.Drowsy <= 0 ? l.Species : null;
        if (near is null && _penHere() is { } pen)
            foreach (var a in _state.PenAnimals(pen.Id).Values) { near = a.Species; break; }
        return near;
    }
}

/// <summary>Lo que come el ganado que tienes al lado: dibujos, no texto (`ui.md` §12.5).</summary>
public class PenMealView(FarmController farm) : StatelessWidget
{
    static FarmSpecies _last;
    public override Widget Build(BuildContext context)
    {
        double k = UiScale.Of(context);
        return new RepaintBoundary(child: new ValueListenableBuilder<FarmSpecies>(valueListenable: farm.Meal, builder: (_, now, _) =>
        {
            _last = now ?? _last;
            if (_last is not { } s) return new SizedBox(default(SizedBox.CtorShrink));
            var l = new DartList<Widget>();
            foreach (var id in PenFeeding.Shown(s))
            {
                if (l.Length > 0) l.Add(new SizedBox(width: UiSpace.Md * k));
                l.Add(new ItemIcon(id, size: 34 * k));
            }
            return new Align(alignment: new Alignment(0.0, 0.38), child: new UiFade(visible: now is not null, child: new UiCard(padding: new EdgeInsets(default(EdgeInsets.CtorAll), UiSpace.Md * k), child: new Row(mainAxisSize: MainAxisSize.Min, children: l))));
        }));
    }
}
