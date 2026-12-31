#nullable disable
namespace Worldloom.Test.Features.Farm;
using Inventory = global::Worldloom.Features.Inventory.Domain.Inventory;

/// <summary>Que se entienda cómo empezar y cómo automatizar (`estaciones.md` §4.1, `granja.md` §9.2).</summary>
public static class OficiosTestLib
{
    static Companion Pal(long seed) => new(genome: CreatureGenome.Create(CreatureFamilyLib.CodexSpecies[0], seed), name: $"c{seed}", bond: 100);

    public static void MainOf()
    {
        Comprobar.Test("«Estaciones» es la primera pestaña y empieza por la mesa de trabajo", () =>
        {
            Comprobar.Expect(PieceCategory.Values[0], PieceCategory.Stations);
            var l = Pieces.InCategory(PieceCategory.Stations);
            Comprobar.Expect(l[0].Id, Pieces.Mesa);
            foreach (var p in l) Comprobar.Expect(PieceGuide.Says(p.Id), Comprobar.IsNotNull, reason: p.Id);
            foreach (var p in Pieces.All)
                if (StationRules.OfPiece(p.Id) is not null) Comprobar.Expect(p.Category, PieceCategory.Stations, reason: p.Id);
        });
        Comprobar.Test("del grupo al establo, sin perder cuál iba contigo", () =>
        {
            var p = new CompanionParty();
            var pals = new[] { Pal(1), Pal(2), Pal(3) };
            foreach (var c in pals) p.Add(c);
            p.Equip(pals[2]);
            Comprobar.Expect(p.Rest(pals[0]), Comprobar.IsTrue);
            Comprobar.Expect(D.Identical(p.Equipped, pals[2]), Comprobar.IsTrue);
            Comprobar.Expect(p.Stable.Contains(pals[0]), Comprobar.IsTrue);
            Comprobar.Expect(p.Rest(pals[0]), Comprobar.IsFalse);
            Comprobar.Expect(p.Rest(pals[2]), Comprobar.IsTrue);
            Comprobar.Expect(D.Identical(p.Equipped, pals[1]), Comprobar.IsTrue);
            Comprobar.Expect(p.Rest(pals[1]), Comprobar.IsTrue);
            Comprobar.Expect(p.Equipped, Comprobar.IsNull);
            p.Equip(pals[0]);
            Comprobar.Expect(D.Identical(p.Equipped, pals[0]), Comprobar.IsTrue);
        });
        Comprobar.Test("cada estación que se automatiza dice quién sabe", () =>
        {
            foreach (var s in new[] { StationOfRecipes.Workbench, StationOfRecipes.Kiln, StationOfRecipes.Anvil, StationOfRecipes.Loom, StationOfRecipes.Woodpile })
                Comprobar.Expect(CrewWords.Missing(CrewWords.JobOf(s), stable: false), Comprobar.Contains("establo"));
            Comprobar.Expect(CrewWords.JobOf(StationOfRecipes.Mason), Comprobar.IsNull);
        });
        Comprobar.Test("quien cuida animales da de comer a una pareja con lo del cofre, y nace una cría", () =>
        {
            var b = PensTestLib._build();
            var state = new FarmState();
            var host = new FarmAuthority(state, () => b);
            var pen = new PenState(1L);
            state.Pens[20L] = pen;
            foreach (long id in new[] { 5L, 6L, 7L }) pen.Animals[id] = new PenAnimal(id: id, species: FarmAnimals.Hen, seed: id, born: -5000.0, since: 0.0);
            var chest = new Inventory(size: 8L);
            b.Chests[22L] = chest;
            Comprobar.Expect(PenFeeding.Pair(pen.Animals.Values, b.ChestsOf(1L), 10.0) is null, Comprobar.IsTrue);
            chest.Add("trigo_dorado", 1L);
            Comprobar.Expect(PenFeeding.Pair(pen.Animals.Values, b.ChestsOf(1L), 10.0) is null, Comprobar.IsTrue, reason: "una sola comida no alcanza");
            chest.Add("trigo_dorado", 4L);
            var pair = PenFeeding.Pair(pen.Animals.Values, b.ChestsOf(1L), 10.0).Value;
            Comprobar.Expect(pair.A, 5L);
            Comprobar.Expect(pair.B, 6L);
            // El cofre paga las dos, todo o nada.
            var build = new BuildAuthority(b);
            foreach (var c in build.Handle(new DartMap<string, object> { { "k", "ayuda" }, { "j", "yo" }, { "b", 1L }, { "q", new DartMap<string, long> { { "trigo_dorado", 9L } } } }, now: 10.0)) b.Apply(c);
            Comprobar.Expect(chest.Count("trigo_dorado"), 5L);
            foreach (var c in build.Handle(new DartMap<string, object> { { "k", "ayuda" }, { "j", "yo" }, { "b", 1L }, { "q", new DartMap<string, long> { { pair.Food, 2L } } } }, now: 10.0)) b.Apply(c);
            Comprobar.Expect(chest.Count("trigo_dorado"), 3L);
            foreach (var a in new[] { pair.A, pair.B })
            {
                var fx = state.Apply(host.Decide(new DartMap<string, object> { { "k", "alimentar" }, { "pen", 20L }, { "a", a }, { "f", pair.Food }, { "ay", true } }, now: 10.0, who: "yo"), me: "yo");
                Comprobar.Expect(fx.Spent.IsEmpty, Comprobar.IsTrue, reason: "no sale de tu mochila");
            }
            Comprobar.Expect(pen.Animals.Length, 4L);
            // Descansan: la que queda no tiene con quién.
            Comprobar.Expect(PenFeeding.Pair(pen.Animals.Values, b.ChestsOf(1L), 20.0) is null, Comprobar.IsTrue);
            Comprobar.Expect(PenFeeding.Pair(pen.Animals.Values, b.ChestsOf(1L), 700.0) is null, Comprobar.IsFalse);
            // Lleno, no se gasta más comida.
            for (long id = 30; pen.Animals.Length < PenRules.Capacity; id++) pen.Animals[id] = new PenAnimal(id: id, species: FarmAnimals.Hen, seed: id, born: -5000.0, since: 0.0);
            Comprobar.Expect(PenFeeding.Pair(pen.Animals.Values, b.ChestsOf(1L), 700.0) is null, Comprobar.IsTrue);
        });
        Comprobar.Test("el corral dice qué le conviene", () =>
        {
            PenAnimal hen(long id, double born = -5000.0) => new(id: id, species: FarmAnimals.Hen, seed: id, born: born, since: 0.0);
            Comprobar.Expect(PenFeeding.Say(new PenAnimal[0], 0.0), Comprobar.Contains("lazo"));
            Comprobar.Expect(PenFeeding.Say(new[] { hen(1) }, 0.0), Comprobar.Contains("otro igual"));
            Comprobar.Expect(PenFeeding.Say(new[] { hen(1), hen(2) }, 0.0), Comprobar.Contains("trigo dorado"));
            Comprobar.Expect(PenFeeding.Say(new[] { hen(1), hen(2, 0.0) }, 0.0), Comprobar.Contains("creciendo"));
            var tired = hen(3); tired.CoolUntil = 600.0;
            Comprobar.Expect(PenFeeding.Say(new[] { hen(1), tired }, 0.0), Comprobar.Contains("10 min"));
        });
    }
}
