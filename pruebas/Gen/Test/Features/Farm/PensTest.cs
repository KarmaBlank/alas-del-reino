// Traducido de test/features/farm/pens_test.dart.
#nullable disable
namespace Worldloom.Test.Features.Farm;
using Pieces = global::Worldloom.Features.Building.Domain.Pieces;

public static partial class PensTestLib
{

    public static BuildState _build()
    {
        var b = new BuildState();
        b.Bases[1L] = new BuildBase(1L, Vector3.Create(0.0, 100.0, 0.0), Vector3.Create(0.0, 1.0, 0.0), "Prueba");
        // Un corral girado 90° en (0,8; 0,8) y un cofre para que la base viva.
        b.Apply(new DartMap<string, object>
        {
            { "k", "construida" },
            { "i", 20L },
            { "b", 1L },
            { "o", Pieces.Corral },
            { "x", 0.8 },
            { "z", 0.8 },
            { "h", 0L },
            { "g", System.Math.PI / 2L },
            { "e", 21L },
        });
        b.Apply(new DartMap<string, object>
        {
            { "k", "construida" },
            { "i", 22L },
            { "b", 1L },
            { "o", Pieces.Cofre },
            { "x", -2.0 },
            { "z", -2.0 },
            { "h", 0L },
            { "g", 0L },
            { "e", 23L },
        });
        return b;
    }

    public static void MainOf()
    {
        Comprobar.Group("pieza", () =>
        {
            Comprobar.Test("el corral va después de las viejas, de esquina y de corral", () =>
            {
                var d = Pieces.Of(Pieces.Corral);
                Comprobar.Expect(Pieces.IndexOf(Pieces.Corral), Comprobar.GreaterThan(Pieces.IndexOf(Pieces.Hastial)));
                Comprobar.Expect(d.Snap, Snap.Vertex);
                Comprobar.Expect(d.Use, PieceUse.Pen);
                Comprobar.Expect(d.Cost, new DartMap<string, long> { { "madera", 4L }, { "palo", 12L }, { "fibra", 4L } });
            });
            Comprobar.Test("de la grilla al corral y de vuelta", () =>
            {
                var pen = PensTestLib._build().Pieces[20L];
                foreach (var it1_ in DartList<(double, double)>.Of(new (double, double)[] { (0.0, 0.0), (1.1, 0.3), (-0.4, 2.0) }))
                {
                    double x = it1_.Item1;
                    double z = it1_.Item2;
                    (double X, double Z) q2 = PenRules.ToPen(pen, x, z);
                    (double X, double Z) g = PenRules.ToBase(pen, q2.X, q2.Z);
                    Comprobar.Expect(g.X, Comprobar.CloseTo(x, 1e-9));
                    Comprobar.Expect(g.Z, Comprobar.CloseTo(z, 1e-9));
                }
                // Girado 90°: su +x local es el +z de la base.
                (double X, double Z) q = PenRules.ToPen(pen, 0.8, 1.3);
                Comprobar.Expect(q.X, Comprobar.CloseTo(0.5, 1e-9));
                Comprobar.Expect(q.Z, Comprobar.CloseTo(0L, 1e-9));
                Comprobar.Expect(PenRules.Inside(q.X, q.Z), Comprobar.IsTrue);
                Comprobar.Expect(PenRules.Inside(PenRules.Half + 0.1, 0.0), Comprobar.IsFalse);
            });
        });
        Comprobar.Group("paseo", () =>
        {
            Comprobar.Test("no sale de la cerca, es determinista y de noche duerme", () =>
            {
                var a = new PenWalker(7L, walkSpeed: 0.45);
                var b = new PenWalker(7L, walkSpeed: 0.45);
                double walked = 0.0;
                for (long i = 0; i < 30L * 120L; i++)
                {
                    double x0 = a.X;
                    double z0 = a.Z;
                    a.Advance(0.0);
                    b.Advance(0.0);
                    walked += System.Math.Sqrt(D.Pow(a.X - x0, 2L) + D.Pow(a.Z - z0, 2L));
                    Comprobar.Expect(System.Math.Abs(a.X), Comprobar.LessThanOrEqualTo(PenRules.Roam + 1e-9));
                    Comprobar.Expect(System.Math.Abs(a.Z), Comprobar.LessThanOrEqualTo(PenRules.Roam + 1e-9));
                }
                Comprobar.Expect(a.X, b.X);
                Comprobar.Expect(a.Z, b.Z);
                Comprobar.Expect(walked, Comprobar.GreaterThan(2L));
                for (long i = 0; i < 30L * 5L; i++)
                {
                    a.Advance(1.0);
                }
                Comprobar.Expect(a.Move, PenMove.Sleep);
                Comprobar.Expect(a.SleepK, Comprobar.GreaterThan(0.9));
            });
        });
        Comprobar.Group("autoridad", () =>
        {
            BuildState build = default;
            FarmState state = default;
            FarmAuthority host = default;
            Comprobar.SetUp(() =>
            {
                build = PensTestLib._build();
                state = new FarmState();
                host = new FarmAuthority(state, () => build);
            });
            DartMap<string, object> soltar(string sp, double now)
            {
                return host.Decide(new DartMap<string, object> { { "k", "soltar" }, { "pen", 20L }, { "sp", sp } }, now: now, who: "yo");
            }
            Comprobar.Test("soltar gasta el animal de la mano y entra al corral", () =>
            {
                var fx = state.Apply(soltar("oveja", 5.0), me: "yo");
                Comprobar.Expect(fx.Spent, new DartMap<string, long> { { "animal_oveja", 1L } });
                var a = ((PenAnimal)(object)state.PenAnimals(20L).Values.Single);
                Comprobar.Expect(a.Species, FarmAnimals.Sheep);
                Comprobar.Expect(state.Pens[20L].Base, 1L);
                // En un cofre no se suelta.
                Comprobar.Expect(host.Decide(new DartMap<string, object> { { "k", "soltar" }, { "pen", 22L }, { "sp", "oveja" } }, now: 6.0, who: "yo"), Comprobar.IsNull);
            });
            Comprobar.Test("tope de 8 y sacar lo devuelve a la mano", () =>
            {
                for (long i = 0; i < PenRules.Capacity; i++)
                {
                    state.Apply(soltar("gallina", (double)i));
                }
                Comprobar.Expect(host.Decide(new DartMap<string, object> { { "k", "soltar" }, { "pen", 20L }, { "sp", "gallina" } }, now: 9.0, who: "yo"), Comprobar.IsNull);
                long id = D.L(state.PenAnimals(20L).Keys.First);
                var fx = state.Apply(host.Decide(new DartMap<string, object> { { "k", "sacar" }, { "pen", 20L }, { "a", id } }, now: 10.0, who: "yo"), me: "yo");
                Comprobar.Expect(fx.Gained, new DartMap<string, long> { { "animal_gallina", 1L } });
                Comprobar.Expect(state.PenAnimals(20L).Length, PenRules.Capacity - 1);
            });
            Comprobar.Test("encerrar al que seguía: gasta la comida y se va del mundo", () =>
            {
                var r = new DartMap<string, object>
                {
                    { "k", "encerrar" },
                    { "pen", 20L },
                    { "i", 77L },
                    { "sp", "cerdo" },
                    { "f", "baya" },
                };
                var fx = state.Apply(host.Decide(r, now: 3.0, who: "yo"), me: "yo");
                Comprobar.Expect(fx.Spent, new DartMap<string, long> { { "baya", 1L } });
                Comprobar.Expect(state.Alive(77L, 100.0), Comprobar.IsFalse);
                Comprobar.Expect(host.Decide(r, now: 4.0, who: "yo"), Comprobar.IsNull);
                // La oveja no come bayas.
                Comprobar.Expect(host.Decide(D.Build(new DartMap<string, object>(), l2_ =>
                {
                    l2_.AddAll(r);
                    l2_["i"] = 78L;
                    l2_["sp"] = "oveja";
                }), now: 5.0, who: "yo"), Comprobar.IsNull);
            });
            Comprobar.Test("no se desarma con animales; borrar el corral lo limpia", () =>
            {
                state.Apply(soltar("cabra", 1.0));
                Comprobar.Expect(FarmGuards.Dismantle(state, build.Pieces[20L]), Comprobar.IsNotNull);
                var ba = new BuildAuthority(build);
                Comprobar.Expect(ba.Handle(new DartMap<string, object> { { "k", "desarmar" }, { "i", 20L }, { "j", "yo" } }, 2.0), Comprobar.IsNotEmpty);
                build.DismantleGuard = (PieceRecord p) => FarmGuards.Dismantle(state, p);
                Comprobar.Expect(ba.Handle(new DartMap<string, object> { { "k", "desarmar" }, { "i", 20L }, { "j", "yo" } }, 2.0), Comprobar.IsEmpty);
                build.Pieces.Remove(20L);
                var c = host.Cleanup(3.0);
                state.Apply(c);
                Comprobar.Expect(state.Pens, Comprobar.IsEmpty);
                Comprobar.Expect(host.Cleanup(4.0), Comprobar.IsNull);
            });
            Comprobar.Test("ni suelo sobre la huerta ni cuatro corrales de más; JSON", () =>
            {
                state.Apply(host.Decide(new DartMap<string, object>
                {
                    { "k", "arar" },
                    { "b", 1L },
                    { "c", DartList<long>.Of(new long[] { PlotRules.Key(-3L, 0L) }) },
                }, now: 0.0, who: "yo"));
                var (cx, cz) = PlotRules.Center(-3L, 0L);
                var floor = Pieces.Of(Pieces.Suelo);
                Comprobar.Expect(FarmGuards.Place(state, build, 1L, floor, cx, cz), "Ahí hay huerta");
                Comprobar.Expect(FarmGuards.Place(state, build, 1L, floor, cx + 0.4, cz), Comprobar.IsNull);
                var pen = Pieces.Of(Pieces.Corral);
                Comprobar.Expect(FarmGuards.Place(state, build, 1L, pen, cx, cz), "Ahí hay huerta");
                for (long k = 0; k < 3; k++)
                {
                    build.Apply(new DartMap<string, object>
                    {
                        { "k", "construida" },
                        { "i", 30 + k },
                        { "b", 1L },
                        { "o", Pieces.Corral },
                        { "x", (-2.0) + 2 * k },
                        { "z", 3.2 },
                        { "h", 0L },
                        { "g", 0L },
                        { "e", 40 + k },
                    });
                }
                Comprobar.Expect(FarmGuards.Place(state, build, 1L, pen, 3.0, -3.0), Comprobar.IsNotNull);
                state.Apply(soltar("oveja", 1.0));
                var copy = new FarmState();
                copy.LoadJson(state.ToJson());
                Comprobar.Expect(D.S(copy.ToJson()), D.S(state.ToJson()));
                Comprobar.Expect(copy.NextId, state.NextId);
            });
        });
        Comprobar.Group("crianza", () =>
        {
            BuildState build = default;
            FarmState state = default;
            FarmAuthority host = default;
            Comprobar.SetUp(() =>
            {
                build = PensTestLib._build();
                state = new FarmState();
                host = new FarmAuthority(state, () => build);
                foreach (var sp in DartList<string>.Of(new string[] { "oveja", "oveja", "gallina" }))
                {
                    state.Apply(host.Decide(new DartMap<string, object> { { "k", "soltar" }, { "pen", 20L }, { "sp", sp } }, now: 0.0, who: "yo"));
                }
            });
            DartMap<string, object> feed(long a, string f, double now)
            {
                return host.Decide(new DartMap<string, object> { { "k", "alimentar" }, { "pen", 20L }, { "a", a }, { "f", f } }, now: now, who: "yo");
            }
            Comprobar.Test("dos de la misma especie enamoradas tienen una cría", () =>
            {
                var ids = state.PenAnimals(20L).Keys.ToList();
                // La gallina no come trigo... sí; la oveja no come bayas.
                Comprobar.Expect(feed(ids[0], "baya", 10.0), Comprobar.IsNull);
                var c1 = feed(ids[0], "trigo_dorado", 10.0);
                Comprobar.Expect(c1["cr"], Comprobar.IsNull);
                Comprobar.Expect(state.Apply(c1, me: "yo").Spent, new DartMap<string, long> { { "trigo_dorado", 1L } });
                Comprobar.Expect(state.PenAnimals(20L)[ids[0]].InLove(20.0), Comprobar.IsTrue);
                // Enamorada ya no come: se pasa a la otra.
                var c2 = feed(ids[0], "trigo_dorado", 20.0);
                Comprobar.Expect(c2["a"], ids[1]);
                Comprobar.Expect(c2["cr"], Comprobar.IsNotNull);
                state.Apply(c2);
                var pen = state.PenAnimals(20L);
                Comprobar.Expect(pen.Length, 4L);
                var baby = ((PenAnimal)(object)pen.Values.Last);
                Comprobar.Expect(baby.Species, FarmAnimals.Sheep);
                Comprobar.Expect(baby.Adult(20.0), Comprobar.IsFalse);
                Comprobar.Expect(baby.Size(20.0), Comprobar.CloseTo(BreedRules.BabySize, 1e-9));
                Comprobar.Expect(baby.Adult(20L + BreedRules.GrowSec), Comprobar.IsTrue);
                // Los padres: sin amor y 600 s sin criar.
                foreach (long id in ids.Take(2L))
                {
                    Comprobar.Expect(pen[id].InLove(21.0), Comprobar.IsFalse);
                    Comprobar.Expect(pen[id].Wants("trigo_dorado", 300.0), Comprobar.IsFalse);
                    Comprobar.Expect(pen[id].Wants("trigo_dorado", 621.0), Comprobar.IsTrue);
                }
                // A la cría la comida le resta 120 s.
                state.Apply(feed(baby.Id, "trigo_dorado", 30.0));
                Comprobar.Expect(baby.AdultAt, 20L + BreedRules.GrowSec - BreedRules.FeedCut);
                // Por JSON queda igual.
                var copy = new FarmState();
                copy.LoadJson(state.ToJson());
                Comprobar.Expect(D.S(copy.ToJson()), D.S(state.ToJson()));
            });
            Comprobar.Test("solas no crían; el amor se pasa a los 30 s", () =>
            {
                var hen = ((PenAnimal)(object)state.PenAnimals(20L).Values.Last);
                state.Apply(feed(hen.Id, "trigo_dorado", 0.0));
                Comprobar.Expect(hen.InLove(29.0), Comprobar.IsTrue);
                Comprobar.Expect(hen.InLove(31.0), Comprobar.IsFalse);
                Comprobar.Expect(state.PenAnimals(20L).Length, 3L);
            });
        });
        Comprobar.Group("productos", () =>
        {
            Comprobar.Test("se juntan con la hora hasta 3, se recogen y la cría no da", () =>
            {
                var build = PensTestLib._build();
                var state = new FarmState();
                var host = new FarmAuthority(state, () => build);
                foreach (var sp in DartList<string>.Of(new string[] { "gallina", "oveja" }))
                {
                    state.Apply(host.Decide(new DartMap<string, object> { { "k", "soltar" }, { "pen", 20L }, { "sp", sp } }, now: 0.0, who: "yo"));
                }
                var pen = state.PenAnimals(20L).Values.ToList();
                Comprobar.Expect(ProductRules.Of(pen, 299.0), Comprobar.IsEmpty);
                Comprobar.Expect(host.Decide(new DartMap<string, object> { { "k", "recoger" }, { "pen", 20L } }, now: 299.0, who: "yo"), Comprobar.IsNull);
                // La gallina da también plumas viva (`fauna_por_planeta.md` §3).
                Comprobar.Expect(ProductRules.Of(pen, 650.0), new DartMap<string, long> { { "huevo", 2L }, { "pluma", 1L }, { "lana", 1L } });
                Comprobar.Expect(ProductRules.Of(pen, 10000.0), new DartMap<string, long> { { "huevo", 3L }, { "pluma", 3L }, { "lana", 3L } });
                var fx = state.Apply(host.Decide(new DartMap<string, object> { { "k", "recoger" }, { "pen", 20L } }, now: 650.0, who: "yo"), me: "yo");
                Comprobar.Expect(fx.Gained, new DartMap<string, long> { { "huevo", 2L }, { "pluma", 1L }, { "lana", 1L } });
                Comprobar.Expect(ProductRules.Of(pen, 700.0), Comprobar.IsEmpty);
                Comprobar.Expect(ProductRules.Ready(pen[0], 950.0), 1L);
                var baby = new PenAnimal(id: 99L, species: FarmAnimals.Hen, seed: 1L, born: 0.0, since: 0.0);
                Comprobar.Expect(ProductRules.Ready(baby, 1100.0), 0L);
                Comprobar.Expect(ProductRules.Ready(baby, BreedRules.GrowSec + 300L), 1L);
            });
        });
        Comprobar.Test("el corral cabe en 4×4 celdas", () => { Comprobar.Expect(PenRules.Half * 2L, Comprobar.LessThan(4L * BaseRules.Cell)); });
    }
}
