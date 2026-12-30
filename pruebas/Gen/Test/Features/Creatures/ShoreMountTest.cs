// Traducido de test/features/creatures/shore_mount_test.dart.
#nullable disable
namespace Worldloom.Test.Features.Creatures;

public static partial class ShoreMountTestLib
{

    /// <summary>
    /// `criaturas.md` §5.1.1 y §8.2.1: en la costa hay montura de agua
    /// asegurada y el Códice (y F1) dicen dónde vive y cómo se doma.
    /// </summary>
    public static void MainOf()
    {
        var made = D.Build(new DartList<SpeciesDef>(), l1_ =>
        {
            foreach (var s in CreatureFamilyLib.CodexSpecies)
            {
                if (s.Implemented && (s.Plan != BodyPlan.Bird))
                {
                    l1_.Add(s);
                }
            }
        });
        bool waterish(SpeciesDef s)
        {
            return (s.Mount == MountKind.Water) || (s.Mount == MountKind.Amphibious);
        }
        Comprobar.Test(("en el humedal, solo anfibias de peces; en la bahía, también " + "las de agua que nadan"), () =>
        {
            var wet = D.Build(new DartList<long>(), l2_ =>
            {
                foreach (var s in made)
                {
                    if (SpawnTable.IsShoreMount(s, Habitat.Wetland))
                    {
                        l2_.Add(s.Number);
                    }
                }
            });
            var bay = D.Build(new DartList<long>(), l3_ =>
            {
                foreach (var s in made)
                {
                    if (SpawnTable.IsShoreMount(s, Habitat.Bay))
                    {
                        l3_.Add(s.Number);
                    }
                }
            });
            Comprobar.Expect(wet, Comprobar.Contains(63L));
            // Guardián del juncal
            Comprobar.Expect(bay, Comprobar.ContainsAll(DartList<object>.Of(new object[] { 27L, 63L, 82L, 116L, 124L })));
            foreach (long n in D.Build(new DartList<long>(), l4_ =>
            {
                l4_.AddAll(wet);
                l4_.AddAll(bay);
            }))
            {
                var s = CreatureFamilyLib.SpeciesByNumber(n);
                Comprobar.Expect(s.Implemented, Comprobar.IsTrue);
                Comprobar.Expect(waterish(s), Comprobar.IsTrue);
                Comprobar.Expect(s.Favorite, Food.Fish);
            }
            foreach (long n in wet)
            {
                Comprobar.Expect(CreatureFamilyLib.SpeciesByNumber(n).Mount, MountKind.Amphibious);
            }
            // Fuera de la orilla no aplica.
            Comprobar.Expect(made.Where((SpeciesDef s) => SpawnTable.IsShoreMount(s, Habitat.Forest)), Comprobar.IsEmpty);
        });
        Comprobar.Test(("la ranura de la orilla en humedal o bahía siempre es una montura " + "de agua de peces, la misma con la misma semilla"), () =>
        {
            foreach (var h in DartList<Habitat>.Of(new Habitat[] { Habitat.Wetland, Habitat.Bay }))
            {
                long found = 0;
                for (long seed = 1; seed <= 40; seed++)
                {
                    for (long cx = -3; cx <= 3; cx++)
                    {
                        var a = new SpawnTable(seed).Slot(cx, 48L, 0L, SpawnTable.ShoreSlot, 0L, DayPhase.Day, (Vector3 _1) => h);
                        var b = new SpawnTable(seed).Slot(cx, 48L, 0L, SpawnTable.ShoreSlot, 0L, DayPhase.Night, (Vector3 _1) => h);
                        foreach (var p in DartList<SpawnPlan>.Of(new SpawnPlan[] { a, b }))
                        {
                            if (p is null)
                            {
                                continue;
                            }
                            // 25 % vacías
                            found++;
                            Comprobar.Expect(SpawnTable.IsShoreMount(p.Species, h), Comprobar.IsTrue);
                        }
                        if (a is not null)
                        {
                            var again = new SpawnTable(seed).Slot(cx, 48L, 0L, SpawnTable.ShoreSlot, 0L, DayPhase.Day, (Vector3 _1) => h);
                            Comprobar.Expect(again.Species, a.Species);
                            Comprobar.Expect(again.Seed, a.Seed);
                            Comprobar.Expect(again.Position, a.Position);
                        }
                    }
                }
                Comprobar.Expect(found, Comprobar.GreaterThan(300L));
            }
        });
        Comprobar.Test("las otras ranuras siguen variadas", () =>
        {
            var species = new DartSet<long>();
            for (long seed = 1; seed <= 60; seed++)
            {
                var p = new SpawnTable(seed).Slot(0L, 48L, 0L, 1L, 0L, DayPhase.Day, (Vector3 _1) => Habitat.Wetland);
                if (p is not null)
                {
                    species.Add(p.Species.Number);
                }
            }
            Comprobar.Expect(species.Length, Comprobar.GreaterThan(3L));
            Comprobar.Expect(species.Any((long n) => !SpawnTable.IsShoreMount(CreatureFamilyLib.SpeciesByNumber(n), Habitat.Wetland)), Comprobar.IsTrue);
        });
        Comprobar.Test("cerca de una costa hay una montura de agua activa", () =>
        {
            // Medio mundo es orilla (x < 0), el otro bosque; el jugador, en la
            // raya. Con cualquier semilla aparece al menos una a < 400 u.
            var me = Vector3.Create(0.0, 12500.0, 0.0);
            Habitat habitatAt(Vector3 p)
            {
                return (p.X < 0L) ? Habitat.Wetland : Habitat.Forest;
            }
            for (long seed = 1; seed <= 20; seed++)
            {
                var pop = new WildPopulation(new SpawnTable(seed));
                var (added, _) = pop.Update(DartList<Vector3>.Of(new Vector3[] { me }), 0.0, DayPhase.Day, habitatAt);
                long water = added.Where((SpawnPlan p) => waterish(p.Species)).Length;
                Comprobar.Expect(water, Comprobar.GreaterThan(0L), reason: $"semilla {seed}");
            }
        });
        Comprobar.Test(("el Códice dice qué montura es, dónde vive y cómo se doma, aun " + "sin verla"), () =>
        {
            var juncal = CreatureFamilyLib.SpeciesByNumber(63L);
            Comprobar.Expect(Codex.DisplayName(juncal, CodexLevel.Unknown), "???");
            var h = Codex.Hints(juncal);
            Comprobar.Expect(((string)(object)h.First), Comprobar.StartsWith("Se monta: agua y tierra"));
            Comprobar.Expect(((string)(object)h.First), Comprobar.Contains("pantanos y orillas"));
            Comprobar.Expect(((string)(object)h.First), Comprobar.Contains("bahías"));
            Comprobar.Expect(h, Comprobar.Contains("Se doma con peces (pesca con caña)"));
            var manta = CreatureFamilyLib.SpeciesByNumber(25L);
            Comprobar.Expect(((string)(object)Codex.Hints(manta).First), Comprobar.Contains("Se monta: agua"));
            Comprobar.Expect(((string)(object)Codex.Hints(manta).First), Comprobar.Contains("mar poco hondo"));
            // Las de algas: se pueden domar con lo que hay, más lento.
            Comprobar.Expect(((string)(object)Codex.Hints(CreatureFamilyLib.SpeciesByNumber(26L)).Last), Comprobar.Contains("peces"));
            // Una de tierra: solo dónde vive. Las no montables, nada.
            var land = made.FirstWhere((SpeciesDef s) => s.Mount == MountKind.Land);
            Comprobar.Expect(Codex.Hints(land), Comprobar.HasLength(1L));
            Comprobar.Expect(((string)(object)Codex.Hints(land).First), Comprobar.StartsWith("Se monta: tierra"));
            Comprobar.Expect(Codex.Hints(made.FirstWhere((SpeciesDef s) => !s.Rideable)), Comprobar.IsEmpty);
            foreach (var s in made.Where(waterish))
            {
                Comprobar.Expect(Codex.Hints(s), Comprobar.HasLength(2L), reason: s.Name);
            }
        });
        Comprobar.Test("F1 explica dónde está la montura de agua", () =>
        {
            (string, DartList<(string, string)>) creatures = ControlsLib.ControlSections.FirstWhere(((string, DartList<(string, string)>) s) => s.Item1 == "Criaturas");
            (string, string) line = creatures.Item2.FirstWhere(((string, string) l) => l.Item1 == "Montura de agua");
            Comprobar.Expect(line.Item2, Comprobar.Contains("orillas"));
            Comprobar.Expect(line.Item2, Comprobar.Contains("peces"));
        });
    }
}
