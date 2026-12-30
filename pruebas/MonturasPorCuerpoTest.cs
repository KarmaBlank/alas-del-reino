#nullable disable
using Worldloom.Features.Creatures.Domain;
using Worldloom.Features.Creatures.Data;
using Worldloom.Features.Camp.Domain;
namespace Worldloom.Test.Features.Creatures;

/// <summary>El cuerpo decide quién se monta (`criaturas.md` §19.4).</summary>
public static class MonturasPorCuerpoTestLib
{
    public static void MainOf()
    {
        long[] seeds = { 7L, 42L, 777001L, 20260101L, 99L, 123456L };

        Comprobar.Test("se monta desde 1,1 si hay dónde sentarse; los peces y las aves, no", () =>
        {
            foreach (var list in Codices(seeds))
            {
                foreach (var s in list)
                {
                    if (s.Plan == BodyPlan.Bird || !s.Implemented) continue;
                    bool seat = s.Plan != BodyPlan.Fish && s.Plan != BodyPlan.Tentacled;
                    bool big = (s.MinSize + s.MaxSize) / 2 >= 1.1 - 1e-9;
                    if (seat && big) Comprobar.Expect(s.Rideable, true, reason: s.Name);
                    // Las que ya se montaban siguen, midan lo que midan.
                    else Comprobar.Expect(s.MountByBody, false, reason: s.Name);
                    if (!seat) Comprobar.Expect(s.Rideable, false, reason: s.Name);
                }
            }
        });

        Comprobar.Test("la que gana va por donde la lleva su cuerpo", () =>
        {
            long gained = 0;
            foreach (var list in Codices(seeds))
            {
                foreach (var s in list)
                {
                    if (!s.MountByBody) continue;
                    gained++;
                    var kind = s.Aquatic ? MountKind.Water : (s.FinCount > 0 && s.LegCount > 0) ? MountKind.Amphibious : MountKind.Land;
                    Comprobar.Expect(s.Mount, kind, reason: s.Name);
                    var g = CreatureGenome.Create(s, 5L);
                    Comprobar.Expect(g.Rideable, true);
                    Comprobar.Expect(g.StatPotentials.Length, 4L);
                    Comprobar.Expect(MountTuning.SaddleHeight(g) > 0.1, true, reason: s.Name);
                    Comprobar.Expect(MountTuning.ForGenome(g) is not null, true);
                }
            }
            Comprobar.Expect(gained > 30, true, reason: $"{gained}");
        });

        Comprobar.Test("lo demás de la especie no cambia: ni cuerpo, ni color, ni aire", () =>
        {
            foreach (long seed in seeds)
            {
                foreach (var s in PlanetCodex.Generate(seed).Species)
                {
                    if (!s.MountByBody) continue;
                    var before = Before(s);
                    var a = CreatureGenome.Create(before, 11L);
                    var b = CreatureGenome.Create(s, 11L);
                    Comprobar.Expect(b.Size, a.Size);
                    Comprobar.Expect(b.SpineLength, a.SpineLength);
                    Comprobar.Expect(b.Rare, a.Rare);
                    Comprobar.Expect(b.Temperament, a.Temperament);
                    Comprobar.Expect(b.LegLength, a.LegLength);
                    Comprobar.Expect(s.AirStyle, AirStyle.None, reason: s.Name);
                }
            }
        });

        Comprobar.Test("salen tanto como antes y las otras conservan su clase", () =>
        {
            foreach (var list in Codices(seeds))
            {
                var before = new DartList<SpeciesDef>();
                foreach (var s in list) before.Add(s.MountByBody ? Before(s) : s);
                var now = MountClass.Rank(list);
                var was = MountClass.Rank(before);
                foreach (var s in list)
                {
                    if (s.MountByBody)
                    {
                        Comprobar.Expect(now[s.Number] is not null, true, reason: s.Name);
                        Comprobar.Expect(MountClass.WeightAt(s, 0.0), 1.0);
                        Comprobar.Expect(SpawnTable.IsStarter(s), false);
                        Comprobar.Expect(SpawnTable.IsShoreMount(s, Habitat.Bay), false);
                    }
                    else Comprobar.Expect(now[s.Number], was[s.Number], reason: s.Name);
                }
            }
        });

        Comprobar.Test("Códice, F10 y descriptor dicen lo mismo que la regla", () =>
        {
            foreach (long seed in seeds)
            {
                var codex = PlanetCodex.Generate(seed);
                var inMounts = new HashSet<long>();
                foreach (var section in codex.Sections())
                {
                    if (!section.Title.StartsWith("Se monta")) continue;
                    foreach (var s in section.Species) inMounts.Add(s.Number);
                }
                foreach (var s in codex.Species)
                {
                    Comprobar.Expect(inMounts.Contains(s.Number), s.Rideable, reason: s.Name);
                    Comprobar.Expect(s.MythIdea.EndsWith("· se monta"), s.Rideable, reason: s.MythIdea);
                    Comprobar.Expect(Codex.RideLabel(s) != "No se monta", s.Rideable, reason: s.Name);
                    Comprobar.Expect(global::Worldloom.Features.Devtools.Domain.DevCreatureFilter.Rides.Has(s), s.Rideable, reason: s.Name);
                }
            }
        });
    }

    private static IEnumerable<DartList<SpeciesDef>> Codices(long[] seeds)
    {
        yield return CreatureFamilyLib.ClassicSpecies;
        foreach (long seed in seeds) yield return PlanetCodex.Generate(seed).Species;
    }

    /// <summary>La especie como era antes de la regla: sin montura.</summary>
    private static SpeciesDef Before(SpeciesDef s) => s.WithBodyMount(MountKind.None);
}
