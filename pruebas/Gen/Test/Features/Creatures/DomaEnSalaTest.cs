// Traducido de test/features/creatures/doma_en_sala_test.dart.
#nullable disable
namespace Worldloom.Test.Features.Creatures;

public static partial class DomaEnSalaTestLib
{

    /// <summary>
    /// Domar en una sala (`doma_ganada.md` §6, `criaturas.md` §17): lo que le
    /// pasó al dueño el 2026-12-28 jugando de invitado.
    /// </summary>
    public static void MainOf()
    {
        Comprobar.Group("un susto", () =>
        {
            var run = new TrustContext(distance: 5.0, abrupt: true);
            Comprobar.Test("de medio segundo cuesta uno, no todos los corazones", () =>
            {
                foreach (var it1_ in DartList<(Temperament, double)>.Of(new (Temperament, double)[]
                {
                    (Temperament.Shy, 15.0),
                    (Temperament.Curious, 5.0),
                }))
                {
                    var t = it1_.Item1;
                    double cost = it1_.Item2;
                    var s = new TrustState(value: 55.0);
                    for (long i = 0; i < 5; i++)
                    {
                        TrustRules.Tick(s, t, run, 0.1);
                    }
                    Comprobar.Expect(s.Value, 55L - cost, reason: $"{D.S(t)}");
                }
            });
            Comprobar.Test("no se asusta la que te sigue ni la que ya confía", () =>
            {
                var fed = new TrustState(value: 20.0);
                TrustRules.Feed(fed, Food.Fruit, Food.Fruit);
                double had = fed.Value;
                Comprobar.Expect(TrustRules.Tick(fed, Temperament.Shy, run, 0.1), TrustReaction.None);
                Comprobar.Expect(fed.Value, had);
                var ready = new TrustState(value: 65.0);
                Comprobar.Expect(TrustRules.Tick(ready, Temperament.Shy, run, 0.1), TrustReaction.None);
                Comprobar.Expect(ready.Value, 65L);
            });
            Comprobar.Test("su cabeza tampoco huye si confía", () =>
            {
                foreach (bool trusting in DartList<bool>.Of(new bool[] { false, true }))
                {
                    var b = new CreatureBrain(temperament: Temperament.Shy, active: ActiveTime.Always, home: Vector3.Create(0.0, 100.0, 0.0), size: 1.0, seed: 1L);
                    b.Trusting = trusting;
                    b.Decide(0.1, Vector3.Create(0.0, 100.0, 0.0), Vector3.Create(1.0, 0.0, 0.0), DartList<PlayerSighting>.Of(new PlayerSighting[]
                    {
                        new PlayerSighting(position: Vector3.Create(3.0, 100.0, 0.0), motion: PlayerMotion.Running),
                    }));
                    Comprobar.Expect(b.State == BrainStateOfCreatureBrain.Flee, !trusting);
                }
            });
        });
        Comprobar.Group("la confianza por clave", () =>
        {
            Comprobar.Test("sigue ahí si la criatura se va y vuelve a armarse", () =>
            {
                var book = new TrustBook();
                book.Of("12:0").Value = 47.0;
                // Se fue dos minutos: se enfría el corazón a medias, no los llenos.
                for (long i = 0; i < 60; i++)
                {
                    book.Rest(2.0, (string _1) => false);
                }
                Comprobar.Expect(book.Of("12:0").Hearts, 2L);
                Comprobar.Expect(book.Of("12:0").Value, 40L);
                Comprobar.Expect(book.Of("13:0").Value, 0L);
            });
            Comprobar.Test("la que está no se enfría aquí, y las de cero se olvidan", () =>
            {
                var book = new TrustBook();
                book.Of("a").Value = 47.0;
                book.Of("b");
                book.Rest(10.0, (string k) => k == "a");
                Comprobar.Expect(book.Of("a").Value, 47L);
                Comprobar.Expect(book.Length, 1L);
            });
        });
        Comprobar.Group("no se va mientras te la ganas", () =>
        {
            Comprobar.Test("con un corazón o siguiéndote, cerca", () =>
            {
                Comprobar.Expect(TrustRules.Stays(new TrustState(value: 20.0), distance: 40.0), Comprobar.IsTrue);
                Comprobar.Expect(TrustRules.Stays(new TrustState(value: 19.0), distance: 5.0), Comprobar.IsFalse);
                Comprobar.Expect(TrustRules.Stays(new TrustState(value: 60.0), distance: 70.0), Comprobar.IsFalse);
                var fed = new TrustState();
                fed.Follow = 10.0;
                Comprobar.Expect(TrustRules.Stays(fed, distance: 40.0), Comprobar.IsTrue);
            });
            Comprobar.Test("o si se la está ganando otro de la sala", () =>
            {
                Comprobar.Expect(TrustRules.Stays(new TrustState(), distance: 900.0, claimed: true), Comprobar.IsTrue);
            });
        });
        Comprobar.Group("lo que el anfitrión sabe", () =>
        {
            Comprobar.Test("sigue al que le dio de comer y vence si no avisa más", () =>
            {
                var c = new TameClaims();
                Comprobar.Expect(c.Apply(2L, "k", TameMode.Follow, 10.0), Comprobar.IsTrue);
                Comprobar.Expect(c.Leader("k", 11.0), 2L);
                Comprobar.Expect(c.Held("k", 11.0), Comprobar.IsTrue);
                // Otro que solo está cerca no se la quita.
                c.Apply(3L, "k", TameMode.Near, 11.0);
                Comprobar.Expect(c.Leader("k", 11.0), 2L);
                Comprobar.Expect(c.Held("k", 10L + TameClaims.Ttl), Comprobar.IsFalse);
                Comprobar.Expect(c.Leader("k", 10L + TameClaims.Ttl), Comprobar.IsNull);
            });
            Comprobar.Test("la monta uno solo; al soltarla vuelve a ser de todos", () =>
            {
                var c = new TameClaims();
                c.Apply(2L, "k", TameMode.Ride, 0.0);
                Comprobar.Expect(c.Apply(3L, "k", TameMode.Ride, 1.0), Comprobar.IsFalse);
                Comprobar.Expect(c.Apply(3L, "k", TameMode.Mine, 1.0), Comprobar.IsFalse);
                Comprobar.Expect(c.Rider("k", 1.0), 2L);
                Comprobar.Expect(c.Apply(2L, "k", TameMode.LetGo, 2.0), Comprobar.IsTrue);
                Comprobar.Expect(c.Rider("k", 2.0), Comprobar.IsNull);
                Comprobar.Expect(c.Apply(3L, "k", TameMode.Ride, 3.0), Comprobar.IsTrue);
            });
            Comprobar.Test("si se le corta a quien la monta, otro puede", () =>
            {
                var c = new TameClaims();
                c.Apply(2L, "k", TameMode.Ride, 0.0);
                Comprobar.Expect(c.Apply(3L, "k", TameMode.Ride, TameClaims.Ttl + 0.1), Comprobar.IsTrue);
            });
            Comprobar.Test("el mensaje va y vuelve; lo raro se ignora", () =>
            {
                var at = DartList<double>.Unmodifiable(new double[] { 1.5, -2.0, 3.0 });
                foreach (var m in TameMode.Values)
                {
                    var d = CombatNet.Tame("7:1", m, at);
                    (DartList<double> At, string Key, TameMode Mode) r = CombatNet.ReadTame(d).Value;
                    Comprobar.Expect((r.Key, r.Mode), ("7:1", m));
                    Comprobar.Expect(r.At, at);
                }
                Comprobar.Expect(CombatNet.ReadTame(new DartMap<string, object> { { "k", "f7doma" } }), Comprobar.IsNull);
                Comprobar.Expect(CombatNet.ReadTame(new DartMap<string, object>
                {
                    { "w", "a" },
                    { "m", 99L },
                    { "p", DartList<long>.Of(new long[] { 0L, 0L, 0L }) },
                }), Comprobar.IsNull);
                Comprobar.Expect(CombatNet.ReadTame(new DartMap<string, object>
                {
                    { "w", "a" },
                    { "m", 1L },
                    { "p", DartList<object>.Of(new object[] { 0L, "x", 0L }) },
                }), Comprobar.IsNull);
            });
        });
        Comprobar.Test("tras tirarte espera un poco; una comida la calma ya", () =>
        {
            var s = new TrustState(value: 60.0);
            s.Upset = TrustRules.UpsetTime;
            TrustRules.Tick(s, Temperament.Curious, new TrustContext(distance: 5.0), 5.0);
            Comprobar.Expect(s.Upset, TrustRules.UpsetTime - 5L);
            Comprobar.Expect(s.Hearts, 3L);
            Comprobar.Expect(s.Willing, Comprobar.IsFalse);
            // ni E ni H
            TrustRules.Feed(s, Food.Fruit, Food.Fruit);
            Comprobar.Expect(s.Upset, 0L);
            Comprobar.Expect(s.Willing, Comprobar.IsTrue);
        });
        Comprobar.Test("en cada tirón dice la tecla, no solo la primera vez", () =>
        {
            var h = new HoldOn(seed: 9L);
            var said = new DartMap<Buck, long>();
            var was = h.Phase;
            while (h.Result == HoldResult.Going)
            {
                h.Step((double)1L / 60L, (h.Buck is { } t2_ ? ((double?)t2_.X) : default(double?)) ?? 0.0, (h.Buck is { } t3_ ? ((double?)t3_.Y) : default(double?)) ?? 0.0);
                var c = WildCue.Of(h);
                Comprobar.Expect(c.Key is null, h.Buck is null);
                if (h.Buck is not null)
                {
                    Comprobar.Expect(c.Key, new DartMap<Buck, string> { { Buck.Left, "A" }, { Buck.Right, "D" }, { Buck.Stop, "S" } }[h.Buck]);
                }
                if ((h.Phase == BuckPhase.Tell) && (was != h.Phase))
                {
                    said[h.Buck] = (said.Get(h.Buck) ?? 0) + 1;
                }
                was = h.Phase;
            }
            Comprobar.Expect(said.Values.Reduce((long a, long b) => a + b), Comprobar.GreaterThanOrEqualTo(3L));
            Comprobar.Expect(said.Length, 3L);
        });
    }
}
