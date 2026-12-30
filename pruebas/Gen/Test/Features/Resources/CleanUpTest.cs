// Traducido de test/features/resources/clean_up_test.dart.
#nullable disable
namespace Worldloom.Test.Features.Resources;

public static partial class CleanUpTestLib
{

    /// <summary>
    /// La limpieza (`rendimiento.md` §9.6): troncos y sueltos sin tocar se
    /// funden y se borran a los 2 min; el estado curado se poda de la memoria.
    /// </summary>
    public static void MainOf()
    {
        const double r0 = 12500.0;
        const double after = 120.0;
        // Tala un árbol a la hora [t0] (golpes cada 0,5 s) y devuelve el mundo,
        // su autoridad y la hora a la que cayó.
        (WorldChanges, WorldAuthority, double) fell(double t0)
        {
            var w = new WorldChanges();
            var a = new WorldAuthority(w);
            var dir = Vector3.Create(0.0, 1.0, 0.0);
            var n = new ResourceNode(id: 9L, kind: NodeKind.Tree, @base: dir * r0, up: dir, height: 5.4, trunkRadius: 0.16);
            double t = t0;
            for (long k = 0; k < 30 && w.Logs.IsEmpty; k++)
            {
                t = t0 + k * 0.5;
                foreach (var c in a.Handle(new DartMap<string, object>
                {
                    { "k", "golpe" },
                    { "n", n.Id },
                    { "a", System.Math.PI },
                    { "d", 1.0 },
                    { "y", 0.3 },
                    { "node", WorldAuthorityLib.NodeJson(n) },
                    { "j", "yo" },
                }, t))
                {
                    w.Apply(c, me: "yo");
                }
            }
            Comprobar.Expect(w.Logs, Comprobar.IsNotEmpty, reason: "el árbol no cayó");
            return (w, a, t);
        }
        void run(WorldChanges w, WorldAuthority a, DartMap<string, object> req, double now)
        {
            foreach (var c in a.Handle(D.Build(new DartMap<string, object>(), l1_ =>
            {
                l1_.AddAll(req);
                l1_["j"] = "yo";
            }), now))
            {
                w.Apply(c, me: "yo");
            }
        }
        Comprobar.Test("el tronco y la copa caídos vencen a los 2 min, no antes", () =>
        {
            var (w, a, t) = fell(10.0);
            Comprobar.Expect(w.Drops, Comprobar.IsNotEmpty, reason: "la copa suelta su botín");
            run(w, a, new DartMap<string, object> { { "k", "vencer" } }, t + after - 1L);
            Comprobar.Expect(w.Logs, Comprobar.IsNotEmpty);
            Comprobar.Expect(w.Drops, Comprobar.IsNotEmpty);
            run(w, a, new DartMap<string, object> { { "k", "vencer" } }, t + after + 0.1);
            Comprobar.Expect(w.Logs, Comprobar.IsEmpty);
            Comprobar.Expect(w.Drops, Comprobar.IsEmpty);
        });
        Comprobar.Test("un hachazo al tronco le da otros 2 min", () =>
        {
            var (w, a, t) = fell(10.0);
            var log = ((LogRecord)(object)w.Logs.Values.First);
            run(w, a, new DartMap<string, object> { { "k", "golpeTronco" }, { "l", log.Id }, { "a", 0.0 }, { "d", 1.0 } }, t + 100L);
            run(w, a, new DartMap<string, object> { { "k", "vencer" } }, t + after + 1L);
            Comprobar.Expect(w.Logs.ContainsKey(log.Id), Comprobar.IsTrue);
            run(w, a, new DartMap<string, object> { { "k", "vencer" } }, t + 100L + after + 0.1);
            Comprobar.Expect(w.Logs.ContainsKey(log.Id), Comprobar.IsFalse);
        });
        Comprobar.Test("empujarlo también cuenta como tocarlo", () =>
        {
            var (w, a, t) = fell(10.0);
            var log = ((LogRecord)(object)w.Logs.Values.First);
            run(w, a, new DartMap<string, object>
            {
                { "k", "tronco" },
                { "l", log.Id },
                { "c", DartList<double>.Of(new double[] { log.Center.X, log.Center.Y, log.Center.Z }) },
                { "x", DartList<double>.Of(new double[] { log.Axis.X, log.Axis.Y, log.Axis.Z }) },
            }, t + 90L);
            Comprobar.Expect(w.ExpiredLogs(t + after + 1L), Comprobar.IsEmpty);
        });
        Comprobar.Test("el fundido: entero hasta 1,5 s antes, 0 al vencer, suave", () =>
        {
            const double t = 50.0;
            Comprobar.Expect(WorldChanges.FadeOf(t, t), 1L);
            Comprobar.Expect(WorldChanges.FadeOf(t, t + after - WorldChanges.ExpireFade), 1L);
            Comprobar.Expect(WorldChanges.FadeOf(t, t + after), 0L);
            double mid = WorldChanges.FadeOf(t, t + after - (WorldChanges.ExpireFade / 2L));
            Comprobar.Expect(mid, Comprobar.CloseTo(0.5, 1e-9));
            double last = 1.0;
            for (double s = 0.0; s <= WorldChanges.ExpireFade; s += 0.1)
            {
                double k = WorldChanges.FadeOf(t, t + after - WorldChanges.ExpireFade + s);
                Comprobar.Expect(k, Comprobar.LessThanOrEqualTo(last));
                last = k;
            }
        });
        Comprobar.Test("sin troncos ni sueltos vencidos, vencer no emite nada", () =>
        {
            var (w, a, t) = fell(10.0);
            Comprobar.Expect(a.Handle(new DartMap<string, object> { { "k", "vencer" }, { "j", "yo" } }, t + 5L), Comprobar.IsEmpty);
        });
        Comprobar.Test("guardado: la hora del toque viaja; lo viejo cuenta desde la carga", () =>
        {
            var (w, _, t) = fell(10.0);
            var saved = w.ToJson(t + 30L);
            var back = new WorldChanges();
            back.LoadJson(D.Build(new DartMap<string, object>(), l2_ =>
            {
                l2_.AddAll(saved);
                l2_["edad"] = t + 30L;
            }));
            Comprobar.Expect(((LogRecord)(object)back.Logs.Values.First).Touched, Comprobar.CloseTo(t, 1e-9));
            Comprobar.Expect(((DropRecord)(object)back.Drops.Values.First).Touched, Comprobar.CloseTo(t, 1e-9));
            // Un guardado de antes de §9.6 (sin `v`).
            var old = D.Build(new DartMap<string, object>(), l3_ =>
            {
                l3_.AddAll(saved);
                l3_["troncos"] = D.Build(new DartList<DartMap<object, object>>(), l4_ =>
                {
                    foreach (var l in D.AsList<object>(saved["troncos"]))
                    {
                        l4_.Add(D.Also(D.Build(new DartMap<object, object>(), l6_ =>
                        {
                            l6_.AddAll((D.AsMap<object, object>(l)));
                        }), o5_ => { o5_.Remove("v"); }));
                    }
                });
                l3_["sueltos"] = D.Build(new DartList<DartMap<object, object>>(), l7_ =>
                {
                    foreach (var d in D.AsList<object>(saved["sueltos"]))
                    {
                        l7_.Add(D.Also(D.Build(new DartMap<object, object>(), l9_ =>
                        {
                            l9_.AddAll((D.AsMap<object, object>(d)));
                        }), o8_ => { o8_.Remove("v"); }));
                    }
                });
                l3_["edad"] = 5000.0;
            });
            var legacy = new WorldChanges();
            legacy.LoadJson(old);
            Comprobar.Expect(((LogRecord)(object)legacy.Logs.Values.First).Touched, 5000L);
            Comprobar.Expect(legacy.ExpiredLogs(5000L + after - 1L), Comprobar.IsEmpty);
            Comprobar.Expect(legacy.ExpiredLogs(5000L + after), Comprobar.IsNotEmpty);
        });
        Comprobar.Test("podar quita lo que ya rebrotó y deja lo que no", () =>
        {
            var (w, _, t) = fell(10.0);
            const double now = 1450.0;
            w.Berries[1L] = 0.0;
            w.Berries[2L] = now - 1L;
            w.Taken[3L] = 0.0;
            // El árbol talado sigue (tocón) hasta que vuelve a crecer.
            Comprobar.Expect(w.Felled, Comprobar.IsNotEmpty);
            w.Prune(now);
            Comprobar.Expect(w.Berries.Keys, DartList<long>.Of(new long[] { 2L }));
            Comprobar.Expect(w.Taken, Comprobar.IsEmpty);
            Comprobar.Expect(w.Felled, Comprobar.IsNotEmpty, reason: "todavía no volvió a crecer");
            Comprobar.Expect(ChopTuning.GrownAt, Comprobar.GreaterThan(now - t));
            w.Prune(t + ChopTuning.GrownAt + 1L);
            Comprobar.Expect(w.Felled, Comprobar.IsEmpty);
            // Lo podado es justo lo que el guardado ya salteaba.
            var saved = w.ToJson(t + ChopTuning.GrownAt + 1L);
            Comprobar.Expect((D.AsMap<object, object>(saved["talados"])), Comprobar.IsEmpty);
        });
    }
}
