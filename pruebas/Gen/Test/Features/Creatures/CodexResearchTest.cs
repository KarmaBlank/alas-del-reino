// Traducido de test/features/creatures/codex_research_test.dart.
#nullable disable
namespace Worldloom.Test.Features.Creatures;

public static partial class CodexResearchTestLib
{

    /// <summary>`codice_v2.md` §1–§2 y §5.</summary>
    public static void MainOf()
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
        Comprobar.Group("Tareas por especie (§1)", () =>
        {
            Comprobar.Test("de 3 a 5 tareas, en el orden de §1, sin repetir", () =>
            {
                foreach (var s in live)
                {
                    var ts = CodexResearch.TasksOf(s);
                    Comprobar.Expect(ts.Length, Comprobar.InInclusiveRange(3L, 5L), reason: s.Name);
                    Comprobar.Expect(ts.Take(3L), DartList<CodexTask>.Of(new CodexTask[] { CodexTask.Sight, CodexTask.Favorite, CodexTask.Bond }), reason: s.Name);
                    Comprobar.Expect(ts.ToSet().Length, ts.Length, reason: s.Name);
                    for (long i = 1; i < ts.Length; i++)
                    {
                        Comprobar.Expect(ts[i].Index, Comprobar.GreaterThan(ts[i - 1].Index), reason: s.Name);
                    }
                    Comprobar.Expect(ts.Contains(CodexTask.Ride), s.Rideable, reason: s.Name);
                }
            });
            Comprobar.Test("las mismas siempre y nada para los legendarios", () =>
            {
                var s = ((SpeciesDef)(object)live.First);
                Comprobar.Expect(CodexResearch.TasksOf(s), Comprobar.Same(CodexResearch.TasksOf(s)));
                for (long n = CreatureFamilyLib.CodexSpecies.Length + 1; n <= Codex.Total; n++)
                {
                    var l = CreatureFamilyLib.SpeciesByNumber(n);
                    if (l is not null)
                    {
                        Comprobar.Expect(CodexResearch.TasksOf(l), Comprobar.IsEmpty);
                    }
                }
            });
            Comprobar.Test("verla cuenta según su hora o su hábitat", () =>
            {
                foreach (var s in live)
                {
                    switch (CodexResearch.SightOf(s))
                    {
                        case var c2_ when c2_ == SightKind.Night:
                            Comprobar.Expect(CodexResearch.SightCounts(s, habitat: null, nightness: 1.0), Comprobar.IsTrue);
                            Comprobar.Expect(CodexResearch.SightCounts(s, habitat: null, nightness: 0.0), Comprobar.IsFalse);
                            break;
                        case var c3_ when c3_ == SightKind.Dusk:
                            Comprobar.Expect(CodexResearch.SightCounts(s, habitat: null, nightness: 0.5), Comprobar.IsTrue);
                            break;
                        case var c4_ when c4_ == SightKind.Habitat:
                            if (s.Habitats.IsEmpty)
                            {
                                continue;
                            }
                            Comprobar.Expect(CodexResearch.SightCounts(s, habitat: ((Habitat)(object)s.Habitats.First), nightness: 0.0), Comprobar.IsTrue);
                            Comprobar.Expect(CodexResearch.SightCounts(s, habitat: null, nightness: 0.0), Comprobar.IsFalse);
                            break;
                        default: throw new DartStateError("switch");
                    }
                }
            });
            Comprobar.Test("cumplir suma un punto una vez y marca la página vista", () =>
            {
                var c = new Codex();
                var s = ((SpeciesDef)(object)live.First);
                (DartList<(long Points, ResearchReward Reward)> Milestones, SpeciesDef Species, bool Studied, CodexTask Task)? d = c.CompleteTask(s.Number, CodexTask.Favorite);
                Comprobar.Expect(d, Comprobar.IsNotNull);
                Comprobar.Expect(c.Points, 1L);
                Comprobar.Expect(c.LevelOf(s.Number), CodexLevel.Seen);
                Comprobar.Expect(c.CompleteTask(s.Number, CodexTask.Favorite), Comprobar.IsNull);
                Comprobar.Expect(c.Points, 1L);
            });
            Comprobar.Test("una tarea que la especie no tiene no cuenta", () =>
            {
                var s = live.FirstWhere((SpeciesDef s2) => !s2.Rideable);
                var c = new Codex();
                if (!CodexResearch.TasksOf(s).Contains(CodexTask.Ride))
                {
                    Comprobar.Expect(c.CompleteTask(s.Number, CodexTask.Ride), Comprobar.IsNull);
                    Comprobar.Expect(c.Points, 0L);
                }
            });
            Comprobar.Test("estudiada con todas sus tareas", () =>
            {
                var c = new Codex();
                var s = ((SpeciesDef)(object)live.First);
                var ts = CodexResearch.TasksOf(s);
                (DartList<(long Points, ResearchReward Reward)> Milestones, SpeciesDef Species, bool Studied, CodexTask Task)? last = default;
                foreach (var t in ts)
                {
                    Comprobar.Expect(c.Studied(s.Number), Comprobar.IsFalse);
                    last = c.CompleteTask(s.Number, t);
                }
                Comprobar.Expect(last.Value.Studied, Comprobar.IsTrue);
                Comprobar.Expect(c.Studied(s.Number), Comprobar.IsTrue);
                Comprobar.Expect(c.StudiedCount, 1L);
                Comprobar.Expect(c.Points, ts.Length);
            });
        });
        Comprobar.Group("Hitos (§2)", () =>
        {
            Comprobar.Test("se cobran una vez, en orden, al cruzar el umbral", () =>
            {
                var c = new Codex();
                DartList<ResearchReward> got = new DartList<ResearchReward>();
                foreach (var s in live)
                {
                    foreach (var t in CodexResearch.TasksOf(s))
                    {
                        (DartList<(long Points, ResearchReward Reward)> Milestones, SpeciesDef Species, bool Studied, CodexTask Task) d = c.CompleteTask(s.Number, t).Value;
                        foreach ((long Points, ResearchReward Reward) m in d.Milestones)
                        {
                            Comprobar.Expect(c.Points, Comprobar.GreaterThanOrEqualTo(m.Points));
                            got.Add(m.Reward);
                        }
                    }
                }
                Comprobar.Expect(got, D.Build(new DartList<ResearchReward>(), l5_ =>
                {
                    foreach ((long Points, ResearchReward Reward) m in CodexResearch.Milestones)
                    {
                        l5_.Add(m.Reward);
                    }
                }));
                Comprobar.Expect(c.ClaimDue(), Comprobar.IsEmpty);
            });
            Comprobar.Test("todos se pueden conseguir", () =>
            {
                Comprobar.Expect(CodexResearch.TotalTasks, Comprobar.GreaterThanOrEqualTo((((long Points, ResearchReward Reward))(object)CodexResearch.Milestones.Last).Points));
            });
            Comprobar.Test("una partida de antes cobra lo que le falta al cargar", () =>
            {
                var c = new Codex();
                long n = 0;
                foreach (var s in live)
                {
                    foreach (var t in CodexResearch.TasksOf(s))
                    {
                        if (n++ >= 25)
                        {
                            break;
                        }
                        c.CompleteTask(s.Number, t);
                    }
                }
                c.Claimed.Clear();
                var back = Codex.FromJson((D.AsMap<object, object>(D.JsonDecode(D.JsonEncode(c.ToJson())))).Cast<string, object>());
                Comprobar.Expect(back.ClaimDue().Map(((long Points, ResearchReward Reward) m) => m.Points), DartList<long>.Of(new long[] { 5L, 20L }));
                Comprobar.Expect(back.HasReward(ResearchReward.AmuletRecipes), Comprobar.IsTrue);
                Comprobar.Expect(back.HasReward(ResearchReward.RareCoat), Comprobar.IsFalse);
            });
            // Nada supone que tienes ave (dueño, 2026-12-14).
            Comprobar.Test("ningún premio es solo para el ave", () =>
            {
                foreach ((long Points, ResearchReward Reward) m in CodexResearch.Milestones)
                {
                    var label = DartString.ToLowerCase(CodexResearch.RewardLabel(m.Reward));
                    Comprobar.Expect(label, Comprobar.IsNot(Comprobar.Contains(" ave")), reason: label);
                    Comprobar.Expect(label, Comprobar.IsNot(Comprobar.Contains("pluma")), reason: label);
                }
            });
            Comprobar.Test("próximo hito", () =>
            {
                Comprobar.Expect(CodexResearch.Next(new DartSet<long>()).Value.Points, 5L);
                Comprobar.Expect(CodexResearch.Next(DartSet<long>.Of(new long[] { 5L, 20L })).Value.Reward, ResearchReward.RareCoat);
                Comprobar.Expect(CodexResearch.Next(D.Build(new DartSet<long>(), l6_ =>
                {
                    foreach ((long Points, ResearchReward Reward) m in CodexResearch.Milestones)
                    {
                        l6_.Add(m.Points);
                    }
                })), Comprobar.IsNull);
            });
        });
        Comprobar.Group("Guardado (§5)", () =>
        {
            Comprobar.Test("ida y vuelta con t y h", () =>
            {
                var c = new Codex();
                var s = live[3];
                c.CompleteTask(s.Number, CodexTask.Sight);
                c.CompleteTask(s.Number, CodexTask.Bond);
                c.Claimed.Add(5L);
                var j = D.AsMap<string, object>(D.JsonDecode(D.JsonEncode(c.ToJson())));
                Comprobar.Expect(j["h"], DartList<long>.Of(new long[] { 5L }));
                var back = Codex.FromJson(j);
                Comprobar.Expect(back.Entry(s.Number).Done(CodexTask.Sight), Comprobar.IsTrue);
                Comprobar.Expect(back.Entry(s.Number).Done(CodexTask.Bond), Comprobar.IsTrue);
                Comprobar.Expect(back.Entry(s.Number).Done(CodexTask.Favorite), Comprobar.IsFalse);
                Comprobar.Expect(back.Claimed, DartSet<long>.Of(new long[] { 5L }));
                Comprobar.Expect(back.Points, 2L);
            });
            Comprobar.Test("el JSON viejo carga sin tareas ni hitos", () =>
            {
                var back = Codex.FromJson(new DartMap<string, object>
                {
                    { "v", 1L },
                    { "e", new DartMap<string, DartMap<string, object>>
                    {
                        { $"{((SpeciesDef)(object)live.First).Number}", new DartMap<string, object> { { "l", 3L }, { "d", 0L }, { "f", true }, { "b", 1L } } },
                    } },
                });
                Comprobar.Expect(back.LevelOf(((SpeciesDef)(object)live.First).Number), CodexLevel.Bonded);
                Comprobar.Expect(back.Points, 0L);
                Comprobar.Expect(back.Claimed, Comprobar.IsEmpty);
            });
            Comprobar.Test("una partida de antes: lo vinculado ya cumple «vincularla»", () =>
            {
                var c = new Codex();
                c.MarkBonded(((SpeciesDef)(object)live.First).Number);
                c.Backfill();
                Comprobar.Expect(c.Entry(((SpeciesDef)(object)live.First).Number).Done(CodexTask.Bond), Comprobar.IsTrue);
                Comprobar.Expect(c.Points, 1L);
                Comprobar.Expect(c.Claimed, Comprobar.IsEmpty);
            });
            Comprobar.Test("pelaje raro: se pone, se quita y se guarda (§2, §5)", () =>
            {
                var s = live.FirstWhere((SpeciesDef s2) => s2.RarePalette is null);
                long seed = 1;
                while (CreatureGenome.Create(s, seed).Rare)
                {
                    seed++;
                }
                var c = new Companion(genome: CreatureGenome.Create(s, seed), name: s.Name);
                long plain = c.Genome.Palette.Base;
                c.Coat = true;
                Comprobar.Expect(c.Genome.Rare, Comprobar.IsFalse);
                Comprobar.Expect(c.Genome.Palette.Base, Comprobar.IsNot(plain));
                var back = Companion.FromJson((D.AsMap<object, object>(D.JsonDecode(D.JsonEncode(c.ToJson())))).Cast<string, object>());
                Comprobar.Expect(back.Coat, Comprobar.IsTrue);
                Comprobar.Expect(back.Genome.Size, c.Genome.Size);
                back.Coat = false;
                Comprobar.Expect(back.Genome.Palette.Base, plain);
                Comprobar.Expect(back.ToJson().ContainsKey("p"), Comprobar.IsFalse);
            });
        });
    }
}
