// Traducido de test/features/creatures/planet_codex_test.dart.
#nullable disable
namespace Worldloom.Test.Features.Creatures;

public static partial class PlanetCodexTestLib
{

    /// <summary>El Códice por planeta (`fauna_por_planeta.md` §6, F3b).</summary>
    public static void MainOf()
    {
        Comprobar.TearDown(() => { PlanetCodex.Use(0L, CodexMode.Classic); });
        var seeds = DartList<long>.Unmodifiable(new long[] { 20261214L, 777001L, 31337L, 42L });
        Comprobar.Group("151 ranuras por semilla", () =>
        {
            foreach (long seed in seeds)
            {
                Comprobar.Test($"semilla {seed}: 143 especies y 8 legendarios, #001–#151", () =>
                {
                    var c = PlanetCodex.Generate(seed);
                    Comprobar.Expect(c.Species, Comprobar.HasLength(143L));
                    Comprobar.Expect(c.Legends, Comprobar.HasLength(8L));
                    var numbers = D.Build(new DartList<long>(), l1_ =>
                    {
                        foreach (var s in c.Species)
                        {
                            l1_.Add(s.Number);
                        }
                        foreach (var l in c.Legends)
                        {
                            l1_.Add(l.Number);
                        }
                    });
                    Comprobar.Expect(numbers, D.Build(new DartList<long>(), l2_ =>
                    {
                        for (long i = 1; i <= 151; i++)
                        {
                            l2_.Add(i);
                        }
                    }));
                });
            }
            Comprobar.Test("determinista: la misma semilla, el mismo Códice", () =>
            {
                var a = PlanetCodex.Niches(777001L);
                var b = PlanetCodex.Niches(777001L);
                Comprobar.Expect(D.Build(new DartList<(Habitat, Realm, NicheRole)>(), l3_ =>
                {
                    foreach (var n in a)
                    {
                        l3_.Add((n.Biome, n.Realm, n.Role));
                    }
                }), D.Build(new DartList<(Habitat, Realm, NicheRole)>(), l4_ =>
                {
                    foreach (var n in b)
                    {
                        l4_.Add((n.Biome, n.Realm, n.Role));
                    }
                }));
                var x = PlanetCodex.Generate(777001L).Species;
                // Otra vez desde cero (sin el caché).
                for (long i = 0; i < 10; i++)
                {
                    var again = PlanetCodex.Generate(777001L).Species[i];
                    Comprobar.Expect(again.Name, x[i].Name);
                    Comprobar.Expect(again.Palette.Base, x[i].Palette.Base);
                }
            });
            Comprobar.Test("dos semillas dan Códices distintos (nombres y colores)", () =>
            {
                var a = PlanetCodex.Generate(20261214L).Species;
                var b = PlanetCodex.Generate(777001L).Species;
                long sameName = 0;
                long sameColor = 0;
                for (long i = 0; i < a.Length; i++)
                {
                    if (a[i].Name == b[i].Name)
                    {
                        sameName++;
                    }
                    if (a[i].Palette.Base == b[i].Palette.Base)
                    {
                        sameColor++;
                    }
                }
                Comprobar.Expect(sameName, Comprobar.LessThan(3L));
                Comprobar.Expect(sameColor, Comprobar.LessThan(3L));
            });
            Comprobar.Test("hay monturas de tierra, agua y aladas; compañeras y fauna", () =>
            {
                var c = PlanetCodex.Generate(31337L).Species;
                Comprobar.Expect(c.Where((SpeciesDef s) => s.Mount == MountKind.Land), Comprobar.IsNotEmpty);
                Comprobar.Expect(c.Where((SpeciesDef s) => s.Mount == MountKind.Water), Comprobar.IsNotEmpty);
                Comprobar.Expect(c.Where((SpeciesDef s) => s.Wings), Comprobar.IsNotEmpty);
                Comprobar.Expect(c.Where((SpeciesDef s) => !s.Rideable).Length, Comprobar.GreaterThan(90L));
            });
        });
        Comprobar.Group("reglas del bioma (§6)", () =>
        {
            var all = D.Build(new DartList<SpeciesDef>(), l5_ =>
            {
                foreach (long s in seeds)
                {
                    l5_.AddAll(PlanetCodex.Generate(s).Species);
                }
            });
            Comprobar.Test("ninguna es un pez: las acuáticas son nadadoras grandes", () =>
            {
                Comprobar.Expect(all.Where((SpeciesDef s) => s.Plan == BodyPlan.Fish), Comprobar.IsEmpty);
                foreach (var s in all.Where((SpeciesDef s2) => s2.FinCount > 0 || s2.Aquatic))
                {
                    Comprobar.Expect(s.MaxSize, Comprobar.GreaterThan(0.85), reason: s.Name);
                }
                Comprobar.Expect(all.Where((SpeciesDef s) => s.Name == "Carpa dorada"), Comprobar.IsEmpty);
            });
            Comprobar.Test("el frío da pelaje y masa; el desierto, orejas grandes", () =>
            {
                var cold = all.Where((SpeciesDef s) => ((Habitat)(object)s.Habitats.First) == Habitat.Frost);
                var dry = all.Where((SpeciesDef s) => ((Habitat)(object)s.Habitats.First) == Habitat.Dryland);
                long wool = cold.Where((SpeciesDef s) => s.Coat == CoatStyle.Wool).Length;
                Comprobar.Expect((double)wool / cold.Length, Comprobar.GreaterThan(0.3));
                foreach (var s in dry.Where((SpeciesDef s2) => s2.Ears != EarStyle.None))
                {
                    Comprobar.Expect(s.EarSize, Comprobar.GreaterThan(1.5), reason: s.Name);
                }
            });
            Comprobar.Test("cada una arma un cuerpo y una malla sanos", () =>
            {
                foreach (var s in PlanetCodex.Generate(20261214L).Species.Take(40L))
                {
                    var g = CreatureGenome.Create(s, 3L);
                    var m = new CreatureMesh(g);
                    Comprobar.Expect(m.Main.Positions.Every((double v) => double.IsFinite(v)), Comprobar.IsTrue);
                    long tris = m.Main.TriangleCount + m.Glow.TriangleCount;
                    Comprobar.Expect(tris, Comprobar.InInclusiveRange(300L, CreatureMesh.Budget(s.Number)), reason: s.Name);
                    Comprobar.Expect(new CreatureBody(g).Joints, Comprobar.IsNotEmpty);
                }
            });
        });
        Comprobar.Group("nombres (§6)", () =>
        {
            Comprobar.Test("se pronuncian: 2–3 sílabas, nunca 3 consonantes seguidas", () =>
            {
                foreach (long seed in seeds)
                {
                    foreach (var s in PlanetCodex.Generate(seed).Species)
                    {
                        Comprobar.Expect(Phonotactics.Pronounceable(s.Name), Comprobar.IsTrue, reason: s.Name);
                        Comprobar.Expect(new DartRegExp("[^aeiou]{3}").HasMatch(DartString.ToLowerCase(s.Name)), Comprobar.IsFalse, reason: s.Name);
                    }
                }
                Comprobar.Expect(Phonotactics.Pronounceable("Theithdei"), Comprobar.IsFalse);
                Comprobar.Expect(Phonotactics.Pronounceable("Velkari"), Comprobar.IsTrue);
            });
            Comprobar.Test("nunca el de un animal real", () =>
            {
                foreach (long seed in seeds)
                {
                    foreach (var s in PlanetCodex.Generate(seed).Species)
                    {
                        Comprobar.Expect(RealAnimals.Matches(s.Name), Comprobar.IsFalse, reason: s.Name);
                    }
                }
            });
            Comprobar.Test("casi todos distintos dentro de un planeta", () =>
            {
                var names = D.Build(new DartSet<string>(), l6_ =>
                {
                    foreach (var s in PlanetCodex.Generate(42L).Species)
                    {
                        l6_.Add(s.Name);
                    }
                });
                Comprobar.Expect(names.Length, Comprobar.GreaterThan(130L));
            });
            Comprobar.Test("debajo, el descriptor por rol y bioma", () =>
            {
                var s = ((SpeciesDef)(object)PlanetCodex.Generate(42L).Species.First);
                Comprobar.Expect(s.MythIdea, Comprobar.StartsWith("de pradera"));
                Comprobar.Expect(s.MythIdea, Comprobar.EndsWith("· se monta"));
            });
        });
        Comprobar.Group("legendarios (§6): reglas más estrictas", () =>
        {
            Comprobar.Test("grandes, con aura y con la condición de su ranura", () =>
            {
                var c = PlanetCodex.Generate(777001L);
                for (long i = 0; i < 8; i++)
                {
                    var l = c.Legends[i];
                    Comprobar.Expect(l.Species.MinSize, Comprobar.GreaterThanOrEqualTo(2.5));
                    Comprobar.Expect(l.Species.Palette.Glow, Comprobar.IsNotNull);
                    Comprobar.Expect(l.Condition, LegendariesLib.ClassicLegends[i].Condition);
                    Comprobar.Expect(l.Species.MythIdea, Comprobar.StartsWith("legendario"));
                }
            });
        });
        Comprobar.Group("el Códice activo", () =>
        {
            Comprobar.Test("por defecto el clásico", () =>
            {
                Comprobar.Expect(PlanetCodex.Active.IsClassic, Comprobar.IsTrue);
                Comprobar.Expect(D.Identical(CreatureFamilyLib.CodexSpecies, CreatureFamilyLib.ClassicSpecies), Comprobar.IsTrue);
                Comprobar.Expect(CreatureFamilyLib.SpeciesByNumber(46L).Name, "Jaguar de jade");
            });
            Comprobar.Test("en un planeta nuevo: especies, legendarios, tareas y salidas", () =>
            {
                PlanetCodex.Use(777001L, CodexMode.Planet);
                var c = PlanetCodex.Generate(777001L);
                Comprobar.Expect(CreatureFamilyLib.CodexSpecies, Comprobar.Same(c.Species));
                Comprobar.Expect(LegendariesLib.Legends, Comprobar.Same(c.Legends));
                Comprobar.Expect(CreatureFamilyLib.SpeciesByNumber(46L).Name, c.Species[45].Name);
                Comprobar.Expect(CreatureFamilyLib.SpeciesByNumber(150L).Name, c.Legends[6].Species.Name);
                Comprobar.Expect(LegendariesLib.LegendByNumber(144L), Comprobar.Same(((Legend)(object)c.Legends.First)));
                // Las tareas del Códice v2 salen de los datos de la especie.
                var s = CreatureFamilyLib.SpeciesByNumber(1L);
                Comprobar.Expect(s.Rideable, Comprobar.IsTrue);
                Comprobar.Expect(CodexResearch.TasksOf(s), Comprobar.Contains(CodexTask.Ride));
                Comprobar.Expect(CodexResearch.TotalTasks, Comprobar.GreaterThan(143L * 3L));
                // Salen en cada bioma.
                foreach (var h in DartList<Habitat>.Of(new Habitat[]
                {
                    Habitat.Meadow,
                    Habitat.Forest,
                    Habitat.Frost,
                    Habitat.Dryland,
                    Habitat.Wetland,
                    Habitat.Rocky,
                    Habitat.Peaks,
                }))
                {
                    var list = SpawnTable.Candidates(h, DayPhase.Day);
                    Comprobar.Expect(list, Comprobar.IsNotEmpty, reason: $"{D.S(h)}");
                    Comprobar.Expect(list.Every(((SpeciesDef, double) e) => e.Item1.Number <= 143), Comprobar.IsTrue);
                }
                Comprobar.Expect(EggNests.Hatchable, Comprobar.IsNotEmpty);
                Comprobar.Expect(EggNests.Hatchable.Every((SpeciesDef s2) => c.Species.Contains(s2)), Comprobar.IsTrue);
            });
            Comprobar.Test("volver al clásico limpia los cachés", () =>
            {
                PlanetCodex.Use(777001L, CodexMode.Planet);
                var planet = SpawnTable.Candidates(Habitat.Meadow, DayPhase.Day);
                PlanetCodex.Use(0L, CodexMode.Classic);
                var classic = SpawnTable.Candidates(Habitat.Meadow, DayPhase.Day);
                Comprobar.Expect((((SpeciesDef, double))(object)classic.First).Item1, Comprobar.IsNot(Comprobar.Same((((SpeciesDef, double))(object)planet.First).Item1)));
                Comprobar.Expect(classic.Every(((SpeciesDef, double) e) => CreatureFamilyLib.ClassicSpecies.Contains(e.Item1)), Comprobar.IsTrue);
            });
        });
        Comprobar.Group("partidas guardadas (§6)", () =>
        {
            DartDirectory dir = default;
            Comprobar.SetUp(() => dir = DartDirectory.SystemTemp.CreateTempSync("codice_"));
            Comprobar.TearDown(() => { dir.DeleteSync(recursive: true); });
            Comprobar.Test("una partida vieja sigue en modo clásico; una nueva genera", () =>
            {
                var f = new DartFile($"{dir.Path}/criaturas.json");
                f.WriteAsStringSync("{\"42\": {\"codice\": {}, \"grupo\": {}}}");
                var store = new CreatureStore(file: f);
                Comprobar.Expect(store.ModeOf(42L), CodexMode.Classic);
                Comprobar.Expect(store.ModeOf(9L), CodexMode.Planet);
            });
            Comprobar.Test("el modo se guarda con la partida", () =>
            {
                var f = new DartFile($"{dir.Path}/criaturas.json");
                var store = new CreatureStore(file: f);
                PlanetCodex.Use(9L, CodexMode.Planet);
                store.Save(9L, new Codex(), new CompanionParty(), new DartSet<string>());
                PlanetCodex.Use(42L, CodexMode.Classic);
                store.Save(42L, new Codex(), new CompanionParty(), new DartSet<string>());
                Comprobar.Expect(store.ModeOf(9L), CodexMode.Planet);
                Comprobar.Expect(store.ModeOf(42L), CodexMode.Classic);
            });
        });
        Comprobar.Group("libro del Códice (§6.2)", () =>
        {
            Comprobar.Test("clásico: por familia, sin secciones vacías", () =>
            {
                var secs = PlanetCodex.Classic.Sections();
                Comprobar.Expect(secs.Every((CodexSection s) => s.Species.IsNotEmpty), Comprobar.IsTrue);
                Comprobar.Expect(secs.Expand((System.Func<CodexSection, IEnumerable<SpeciesDef>>)((CodexSection s) => s.Species)).Length, CreatureFamilyLib.ClassicSpecies.Length);
                Comprobar.Expect(((CodexSection)(object)secs.First).Title, Comprobar.Contains("·"));
            });
            Comprobar.Test("generado: por bioma y rol, todas las ranuras, ninguna vacía", () =>
            {
                foreach (long seed in seeds)
                {
                    var c = PlanetCodex.Generate(seed);
                    var secs = c.Sections();
                    Comprobar.Expect(secs.Every((CodexSection s) => s.Species.IsNotEmpty), Comprobar.IsTrue);
                    var shown = D.Build(new DartList<SpeciesDef>(), l7_ =>
                    {
                        foreach (var s in secs)
                        {
                            l7_.AddAll(s.Species);
                        }
                    });
                    Comprobar.Expect(shown, Comprobar.HasLength(143L));
                    Comprobar.Expect(shown.ToSet(), Comprobar.HasLength(143L));
                    Comprobar.Expect(((CodexSection)(object)secs.First).Title, "Se monta · Pradera");
                    Comprobar.Expect(secs.Map((System.Func<CodexSection, string>)((CodexSection s) => s.Title)), Comprobar.Contains("Se monta · Bahía y mar"));
                    foreach (var s in secs)
                    {
                        Comprobar.Expect(s.Title, Comprobar.IsNot(Comprobar.Contains("Japón")));
                    }
                }
            });
        });
        Comprobar.Group("ganado (§6): nombre del planeta, rol de siempre", () =>
        {
            Comprobar.Test("el animal cargado: «Tavua (gallina) dormida»", () =>
            {
                var item = FarmAnimals.Hen.Item;
                Comprobar.Expect(Items.Of(item).Name, "Gallina de monte (dormida)");
                PlanetCodex.Use(777001L, CodexMode.Planet);
                var name = Items.Of(item).Name;
                Comprobar.Expect(name, $"{FarmAnimals.Hen.Name} dormida");
                Comprobar.Expect(name, Comprobar.EndsWith(" (gallina) dormida"));
                Comprobar.Expect(Items.Of(FarmAnimals.Pig.Item).Name, Comprobar.EndsWith("(cerdo) dormido"));
                Comprobar.Expect(Items.Of(item).Stack, 1L);
                // Los demás objetos no cambian.
                Comprobar.Expect(Items.Of("madera").Name, "Madera");
            });
            Comprobar.Test("«Nombre (vaca)» en un planeta generado", () =>
            {
                Comprobar.Expect(FarmAnimals.Aurochs.Name, Animals.Aurochs.Name);
                PlanetCodex.Use(777001L, CodexMode.Planet);
                var cow = FarmAnimals.Aurochs.Name;
                Comprobar.Expect(cow, Comprobar.EndsWith(" (vaca)"));
                Comprobar.Expect(FarmAnimals.Sheep.Name, Comprobar.EndsWith(" (oveja)"));
                Comprobar.Expect(FarmAnimals.Pig.Name, Comprobar.EndsWith(" (cerdo)"));
                Comprobar.Expect(FarmAnimals.Hen.Name, Comprobar.EndsWith(" (gallina)"));
                var own = DartString.Substring(cow, 0L, DartString.IndexOf(cow, " ("));
                Comprobar.Expect(Phonotactics.Pronounceable(own), Comprobar.IsTrue);
                // Lo que come y lo que da no cambia.
                Comprobar.Expect(FarmAnimals.Aurochs.Id, "uro");
                Comprobar.Expect(FarmAnimals.Aurochs.Product, "leche");
            });
        });
    }
}
