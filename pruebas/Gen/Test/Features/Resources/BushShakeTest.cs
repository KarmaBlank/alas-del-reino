// Traducido de test/features/resources/bush_shake_test.dart.
#nullable disable
namespace Worldloom.Test.Features.Resources;

public static partial class BushShakeTestLib
{

    /// <summary>Sacudir arbustos da ramas (`recursos.md` §5.7, 2026-12-09).</summary>
    public static ResourceNode _bush(long id = 41, bool berries = false, bool dry = false)
    {
        return new ResourceNode(id: id, kind: NodeKind.Bush, @base: Vector3.Create(0.0, 100.0, 0.0), up: Vector3.Create(0.0, 1.0, 0.0), height: 0.4, species: dry ? ResourceNode.DrySpecies : PlantKind.RoundBush.Index + 1, hasBerries: berries);
    }

    public static DartMap<string, object> _shake(ResourceNode n)
    {
        return new DartMap<string, object> { { "k", "tomar" }, { "n", n.Id }, { "node", WorldAuthorityLib.NodeJson(n) } };
    }

    public static DartMap<string, object> _hit(ResourceNode n)
    {
        return new DartMap<string, object>
        {
            { "k", "golpe" },
            { "n", n.Id },
            { "a", 0.0 },
            { "d", 1.0 },
            { "node", WorldAuthorityLib.NodeJson(n) },
        };
    }

    /// <summary>Juega un pedido como el anfitrión: decide y aplica a [worlds].</summary>
    public static DartMap<string, long> _play(WorldAuthority a, DartMap<string, object> req, double t, string me = "yo", DartList<WorldChanges> also = null)
    {
        also ??= new DartList<WorldChanges>();
        var gained = new DartMap<string, long>();
        foreach (var c in a.Handle(D.Build(new DartMap<string, object>(), l1_ =>
        {
            l1_.AddAll(req);
            l1_["j"] = me;
        }), t))
        {
            a.World.Apply(c, me: me).ForEach((string k, long v) => { gained[k] = (gained.Get(k) ?? 0) + v; });
            foreach (var w in also)
            {
                w.Apply(c, me: "otro");
            }
        }
        return gained;
    }

    public static void MainOf()
    {
        Comprobar.Test("el de rama seca es la especie que marca la escenografía", () =>
        {
            Comprobar.Expect(ResourceNode.DrySpecies, PlantKind.DryBush.Index + 1);
            Comprobar.Expect(BushShakeTestLib._bush(dry: true).IsDryBush, Comprobar.IsTrue);
            Comprobar.Expect(BushShakeTestLib._bush().IsDryBush, Comprobar.IsFalse);
        });
        Comprobar.Test("un arbusto sin bayas da 1–2 palos y nada más hasta el otro día", () =>
        {
            var w = new WorldChanges();
            var a = new WorldAuthority(w);
            var n = BushShakeTestLib._bush();
            var got = BushShakeTestLib._play(a, BushShakeTestLib._shake(n), 10.0);
            Comprobar.Expect(got.Keys, DartList<string>.Of(new string[] { Items.Palo }));
            Comprobar.Expect(got.Get(Items.Palo), Comprobar.InInclusiveRange(1L, 2L));
            // Ya sacudido: no da nada, ni a otro jugador.
            Comprobar.Expect(BushShakeTestLib._play(a, BushShakeTestLib._shake(n), 20.0), Comprobar.IsEmpty);
            Comprobar.Expect(BushShakeTestLib._play(a, BushShakeTestLib._shake(n), 20.0, me: "ana"), Comprobar.IsEmpty);
            Comprobar.Expect(w.CanShake(n.Id, 10L + ChopTuning.Day - 1L), Comprobar.IsFalse);
            // Al día vuelve a dar, y el arbusto nunca desaparece.
            Comprobar.Expect(w.PresenceOf(n.Id, 30.0).Show, NodeShow.Present);
            Comprobar.Expect(BushShakeTestLib._play(a, BushShakeTestLib._shake(n), 10L + ChopTuning.Day).Get(Items.Palo), Comprobar.InInclusiveRange(1L, 2L));
        });
        Comprobar.Test("con bayas da bayas y palos", () =>
        {
            var a = new WorldAuthority(new WorldChanges());
            var got = BushShakeTestLib._play(a, BushShakeTestLib._shake(BushShakeTestLib._bush(berries: true)), 0.0);
            Comprobar.Expect(got.Get(Items.Baya), Yields.BerriesPerShake);
            Comprobar.Expect(got.Get(Items.Palo), Comprobar.InInclusiveRange(1L, 2L));
        });
        Comprobar.Test("el de rama seca da más palos", () =>
        {
            for (long id = 1; id < 60; id++)
            {
                var a = new WorldAuthority(new WorldChanges());
                var got = BushShakeTestLib._play(a, BushShakeTestLib._shake(BushShakeTestLib._bush(id: id, dry: true)), 0.0);
                Comprobar.Expect(got.Get(Items.Palo), Comprobar.InInclusiveRange(2L, 3L));
            }
            long dry = 0;
            long round = 0;
            for (long id = 1; id < 200; id++)
            {
                dry += Yields.ShakeSticks(ChoppingLib.RollOf(id, 5L), dry: true);
                round += Yields.ShakeSticks(ChoppingLib.RollOf(id, 5L));
            }
            Comprobar.Expect(dry, round + 199);
        });
        Comprobar.Test("un golpe lo sacude; el segundo lo corta (y arranca el seco)", () =>
        {
            var w = new WorldChanges();
            var a = new WorldAuthority(w);
            var n = BushShakeTestLib._bush(berries: true);
            var first = BushShakeTestLib._play(a, BushShakeTestLib._hit(n), 0.0);
            Comprobar.Expect(first.Get(Items.Baya), Yields.BerriesPerShake);
            Comprobar.Expect(first.Get(Items.Palo), Comprobar.InInclusiveRange(1L, 2L));
            // El corte ya no repite las bayas que soltó la sacudida.
            var cut = BushShakeTestLib._play(a, BushShakeTestLib._hit(n), 1.0);
            Comprobar.Expect(cut.Get(Items.Baya), Comprobar.IsNull);
            Comprobar.Expect(cut.Get(Items.Palo), Comprobar.InInclusiveRange(1L, 2L));
            Comprobar.Expect(cut.Get(Items.Hoja), Comprobar.InInclusiveRange(2L, 3L));
            Comprobar.Expect(w.PresenceOf(n.Id, 2.0).Show, NodeShow.Gone);
            Comprobar.Expect(w.PresenceOf(n.Id, 1L + ChopTuning.Day).Show, NodeShow.Present);
            var w2 = new WorldChanges();
            var a2 = new WorldAuthority(w2);
            var dry = BushShakeTestLib._bush(id: 42L, dry: true);
            BushShakeTestLib._play(a2, BushShakeTestLib._hit(dry), 0.0);
            var pulled = BushShakeTestLib._play(a2, BushShakeTestLib._hit(dry), 1.0);
            Comprobar.Expect(pulled.Get(Items.Palo), Comprobar.InInclusiveRange(3L, 4L));
            Comprobar.Expect(pulled.Get(Items.Hoja) ?? 0, Comprobar.InInclusiveRange(0L, 1L));
        });
        Comprobar.Test("la sacudida se guarda y le llega igual a un invitado", () =>
        {
            var w = new WorldChanges();
            var guest = new WorldChanges();
            var a = new WorldAuthority(w);
            var n = BushShakeTestLib._bush();
            BushShakeTestLib._play(a, BushShakeTestLib._shake(n), 5.0, also: DartList<WorldChanges>.Of(new WorldChanges[] { guest }));
            var back = new WorldChanges();
            back.LoadJson(w.ToJson(6.0));
            foreach (var x in DartList<WorldChanges>.Of(new WorldChanges[] { w, guest, back }))
            {
                Comprobar.Expect(x.CanShake(n.Id, 6.0), Comprobar.IsFalse);
                Comprobar.Expect(x.CanShake(n.Id, 5L + ChopTuning.Day), Comprobar.IsTrue);
            }
        });
    }
}
