// Traducido de test/features/raft/raft_build_test.dart.
#nullable disable
namespace Worldloom.Test.Features.Raft;
using Pieces = global::Worldloom.Features.Building.Domain.Pieces;

public static partial class RaftBuildTestLib
{

    /// <summary>La balsa en la obra (`balsa_y_viento.md` §2): nace, crece y se va.</summary>
    public static void MainOf()
    {
        BuildState state = default;
        BuildAuthority host = default;
        DartList<DartMap<string, object>> ask(DartMap<string, object> r)
        {
            var @out = host.Handle(D.Build(new DartMap<string, object>(), l1_ =>
            {
                l1_.AddAll(r);
                l1_["j"] = "1";
            }), 0.0);
            @out.ForEach((a0) => state.Apply(a0));
            return @out;
        }
        DartMap<string, object> put(string id, double x, double z, double h = 0.0)
        {
            return new DartMap<string, object>
            {
                { "k", "construir" },
                { "o", id },
                { "x", x },
                { "z", z },
                { "h", h },
                { "g", 0.0 },
                { "inv", Pieces.Of(id).Cost },
                { "cofres", new DartMap<string, object>() },
            };
        }
        var fb = new DartMap<string, object>
        {
            { "c", DartList<double>.Of(new double[] { 0.0, 12500.0, 0.0 }) },
            { "u", DartList<double>.Of(new double[] { 0.0, 1.0, 0.0 }) },
            { "balsa", true },
        };
        Comprobar.SetUp(() =>
        {
            var o2_ = new BuildState();
            o2_.SupportGround = (long _1) => (double x, double z) => 0.0;
            state = o2_;
            host = new BuildAuthority(state);
        });
        Comprobar.Test("el primer tronco funda la balsa; otra pieza no puede", () =>
        {
            Comprobar.Expect(ask(D.Build(new DartMap<string, object>(), l3_ =>
            {
                l3_.AddAll(put(Pieces.Pared, 0.0, 0.0));
                l3_["fb"] = fb;
            })), Comprobar.IsEmpty);
            Comprobar.Expect(ask(D.Build(new DartMap<string, object>(), l4_ =>
            {
                l4_.AddAll(put(Pieces.BalsaTroncos, 0.35, 0.35));
                l4_["fb"] = D.Also(D.Build(new DartMap<string, object>(), l6_ =>
                {
                    l6_.AddAll(fb);
                }), o5_ => { o5_.Remove("balsa"); });
            })), Comprobar.IsEmpty);
            Comprobar.Expect(ask(D.Build(new DartMap<string, object>(), l7_ =>
            {
                l7_.AddAll(put(Pieces.BalsaTroncos, 0.35, 0.35));
                l7_["fb"] = fb;
            })), Comprobar.IsNotEmpty);
            var b = ((BuildBase)(object)state.Bases.Values.Single);
            Comprobar.Expect(RaftRules.IsRaft(b.Carrier), Comprobar.IsTrue);
            Comprobar.Expect(b.Frame.Afloat, Comprobar.IsTrue);
            Comprobar.Expect(state.PiecesOf(b.Id), Comprobar.HasLength(1L));
        });
        Comprobar.Test("crece pegada, guarda su marco y se va con el último tronco", () =>
        {
            ask(D.Build(new DartMap<string, object>(), l8_ =>
            {
                l8_.AddAll(put(Pieces.BalsaTroncos, 0.35, 0.35));
                l8_["fb"] = fb;
            }));
            long id = D.L(state.Bases.Keys.Single);
            Comprobar.Expect(ask(D.Build(new DartMap<string, object>(), l9_ =>
            {
                l9_.AddAll(put(Pieces.BalsaTroncos, 1.05, 0.35));
                l9_["b"] = id;
            })), Comprobar.IsNotEmpty);
            Comprobar.Expect(ask(D.Build(new DartMap<string, object>(), l10_ =>
            {
                l10_.AddAll(put(Pieces.BalsaTroncos, 3.15, 0.35));
                l10_["b"] = id;
            })), Comprobar.IsEmpty);
            Comprobar.Expect(ask(D.Build(new DartMap<string, object>(), l11_ =>
            {
                l11_.AddAll(put(Pieces.Espadilla, 0.2, 0.35, h: 0.07));
                l11_["b"] = id;
            })), Comprobar.IsNotEmpty);
            state.Bases[id].Frame.MoveTo(Vector3.Create(12500.0, 0.0, 0.0), Vector3.Create(1.0, 0.0, 0.0), Vector3.Create(0.0, 0.0, 1.0));
            var back = new BuildState();
            back.LoadJson(state.ToJson());
            var b = back.Bases[id];
            Comprobar.Expect(b.Frame.Afloat, Comprobar.IsTrue);
            Comprobar.Expect(b.Center.X, Comprobar.CloseTo(12500L, 1e-2));
            Comprobar.Expect(b.Frame.East.Z, Comprobar.CloseTo(1L, 1e-3));
            Comprobar.Expect(back.PiecesOf(id), Comprobar.HasLength(3L));
            foreach (var p in state.PiecesOf(id).ToList().Reversed)
            {
                Comprobar.Expect(state.RemovalProblem(p.Id), Comprobar.IsNull, reason: p.Type);
                ask(new DartMap<string, object> { { "k", "desarmar" }, { "i", p.Id } });
            }
            Comprobar.Expect(state.Bases, Comprobar.IsEmpty);
        });
        Comprobar.Test("en tierra no van las piezas de balsa", () =>
        {
            ask(D.Build(new DartMap<string, object>(), l12_ =>
            {
                l12_.AddAll(put(Pieces.Suelo, 0.35, 0.35));
                l12_["fb"] = D.Also(D.Build(new DartMap<string, object>(), l14_ =>
                {
                    l14_.AddAll(fb);
                }), o13_ => { o13_.Remove("balsa"); });
            }));
            long id = D.L(state.Bases.Keys.Single);
            Comprobar.Expect(state.PlacementProblem(id, Pieces.BalsaTroncos, 1.05, 0.35, 0.0), RaftRules.NeedsWater);
            Comprobar.Expect(state.PlacementProblem(id, Pieces.MastilVela, 0.35, 0.35, 0.0), Comprobar.IsNotNull);
        });
    }
}
