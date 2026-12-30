// Traducido de test/features/creatures/codex_hints_test.dart.
#nullable disable
namespace Worldloom.Test.Features.Creatures;

public static partial class CodexHintsTestLib
{

    /// <summary>`codice_v2.md` §3.</summary>
    public static void MainOf()
    {
        const double radius = 12500.0;
        // En el ecuador, mirando +X: el norte es +Y.
        var me = Vector3.Create(radius, 0.0, 0.0);
        // Un mundo de prueba: pantano al norte, bosque en el resto.
        Habitat world(Vector3 p)
        {
            return (p.Y > 300L) ? Habitat.Wetland : Habitat.Forest;
        }
        CultureId noCulture(Vector3 p)
        {
            return null;
        }
        Comprobar.Test("rumbos: el norte es +Y y la distancia se respeta", () =>
        {
            var n = CodexHints.Toward(me, 900.0, 0L);
            Comprobar.Expect(n.Y, Comprobar.GreaterThan(800L));
            Comprobar.Expect(n.Length, Comprobar.CloseTo(radius, 0.01));
            Comprobar.Expect(CodexHints.BearingName(me, n), "al norte");
            var e = CodexHints.Toward(me, 900.0, 2L);
            Comprobar.Expect(CodexHints.BearingName(me, e), "al este");
            Comprobar.Expect(CodexHints.BearingName(me, CodexHints.Toward(me, 900.0, 5L)), "al suroeste");
        });
        Comprobar.Test("especie sin ver: dice el hábitat, nunca dónde", () =>
        {
            var c = new Codex();
            // Todo lo del bosque ya visto: la que falta vive en el pantano.
            foreach (var s in CreatureFamilyLib.CodexSpecies)
            {
                if (s.Habitats.Contains(Habitat.Forest))
                {
                    c.MarkSeen(s.Number);
                }
            }
            var h = CodexHints.UnseenSpecies(me: me, codex: c, habitatAt: world, cultureAt: noCulture);
            Comprobar.Expect(h, Comprobar.IsNotNull);
            Comprobar.Expect(h.Kind, HintKind.Species);
            Comprobar.Expect(h.Text, Comprobar.Contains(Codex.HabitatLabel(Habitat.Wetland)));
            Comprobar.Expect(h.Text, Comprobar.IsNot(Comprobar.Contains("al norte")));
            Comprobar.Expect(h.Text, Comprobar.IsNot(Comprobar.Matches(new DartRegExp("\\d+ u"))));
        });
        Comprobar.Test("sin nada por ver no hay pista de especie", () =>
        {
            var c = new Codex();
            foreach (var s in CreatureFamilyLib.CodexSpecies)
            {
                c.MarkSeen(s.Number);
            }
            Comprobar.Expect(CodexHints.UnseenSpecies(me: me, codex: c, habitatAt: world, cultureAt: noCulture), Comprobar.IsNull);
        });
        Comprobar.Test("tarea: la de tus criaturas primero, la más fácil", () =>
        {
            var s = CreatureFamilyLib.CodexSpecies.FirstWhere((SpeciesDef s2) => s2.Implemented && s2.Rideable);
            var c = new Codex();
            c.MarkBonded(s.Number);
            c.CompleteTask(s.Number, CodexTask.Bond);
            var t = CodexHints.PendingTasks(me: me, codex: c, mine: DartList<long>.Of(new long[] { s.Number }));
            Comprobar.Expect(((CodexHint)(object)t.Single).Text, $"{s.Name}: {DartString.ToLowerCase(CodexResearch.Label(s, CodexTask.Favorite))}");
            c.CompleteTask(s.Number, CodexTask.Favorite);
            var t2 = CodexHints.PendingTasks(me: me, codex: c, mine: DartList<long>.Of(new long[] { s.Number }));
            Comprobar.Expect(((CodexHint)(object)t2.Single).Text, Comprobar.Contains("montarla"));
        });
        Comprobar.Test("tarea: de las vistas, la que viste más cerca", () =>
        {
            var live = D.Build(new DartList<SpeciesDef>(), l1_ =>
            {
                foreach (var s in CreatureFamilyLib.CodexSpecies)
                {
                    if (s.Implemented)
                    {
                        l1_.Add(s);
                    }
                }
            });
            var c = new Codex();
            c.MarkSeen(live[0].Number, at: DartList<double>.Of(new double[] { 0.0, radius, 0.0 }));
            c.MarkSeen(live[1].Number, at: DartList<double>.Of(new double[] { radius, 10.0, 0.0 }));
            var t = CodexHints.PendingTasks(me: me, codex: c, mine: new DartList<long>());
            Comprobar.Expect(((CodexHint)(object)t.Single).Text, Comprobar.StartsWith(live[1].Name));
        });
        Comprobar.Test("3 pistas, sin repetir; el legendario solo con su hito", () =>
        {
            var live = D.Build(new DartList<SpeciesDef>(), l2_ =>
            {
                foreach (var s in CreatureFamilyLib.CodexSpecies)
                {
                    if (s.Implemented)
                    {
                        l2_.Add(s);
                    }
                }
            });
            var c = new Codex();
            foreach (var s in live.Take(4L))
            {
                c.MarkSeen(s.Number, at: DartList<double>.Of(new double[] { radius, 0.0, 0.0 }));
            }
            var legends = DartList<(Vector3 At, string Text)>.Of(new (Vector3 At, string Text)[]
            {
                (At: Vector3.Create(0.0, -radius, 0.0), Text: "Un legendario vive"),
            });
            DartList<CodexHint> pick()
            {
                return CodexHints.Pick(me: me, codex: c, mine: new DartList<long>(), habitatAt: world, cultureAt: noCulture, legends: legends);
            }
            var a = pick();
            Comprobar.Expect(a.Length, 3L);
            Comprobar.Expect(a.ToSet().Length, 3L);
            Comprobar.Expect(a.Map((System.Func<CodexHint, HintKind>)((CodexHint h) => h.Kind)), Comprobar.IsNot(Comprobar.Contains(HintKind.Legend)));
            Comprobar.Expect(pick(), a, reason: "determinista");
            c.Claimed.Add(130L);
            var b = pick();
            Comprobar.Expect(b.Map((System.Func<CodexHint, HintKind>)((CodexHint h) => h.Kind)), Comprobar.Contains(HintKind.Legend));
            Comprobar.Expect(b.Length, 3L);
        });
    }
}
