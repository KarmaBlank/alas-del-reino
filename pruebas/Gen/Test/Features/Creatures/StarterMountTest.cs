// Traducido de test/features/creatures/starter_mount_test.dart.
#nullable disable
namespace Worldloom.Test.Features.Creatures;

public static partial class StarterMountTestLib
{

    /// <summary>
    /// `combate.md` §14.3: cerca del inicio siempre hay una montura de tierra
    /// o agua del lugar, la misma con la misma semilla.
    /// </summary>
    public static void MainOf()
    {
        var start = Vector3.Create(0.0, 12500.0, 0.0);
        Comprobar.Test("hay una montable de tierra o agua a < 150 u del inicio", () =>
        {
            foreach (var h in DartList<Habitat>.Of(new Habitat[] { Habitat.Forest, Habitat.ShallowSea }))
            {
                var plan = new SpawnTable(7L).StarterMount(start, (Vector3 _1) => h);
                if (plan is null)
                {
                    continue;
                }
                // sin montables en ese hábitat
                Comprobar.Expect(plan.Species.Rideable, Comprobar.IsTrue);
                Comprobar.Expect(plan.Species.Mount, Comprobar.IsNot(MountKind.Air));
                Comprobar.Expect(plan.Species.Habitats, Comprobar.Contains(h));
                Comprobar.Expect(plan.Position.DistanceTo(start), Comprobar.LessThan(150L));
                Comprobar.Expect(plan.Position.DistanceTo(start), Comprobar.GreaterThan(30L));
            }
            Comprobar.Expect(new SpawnTable(7L).StarterMount(start, (Vector3 _1) => Habitat.Forest), Comprobar.IsNotNull);
        });
        Comprobar.Test("misma semilla, misma montura; su id no choca con las celdas", () =>
        {
            var a = new SpawnTable(11L).StarterMount(start, (Vector3 _1) => Habitat.Forest);
            var b = new SpawnTable(11L).StarterMount(start, (Vector3 _1) => Habitat.Forest);
            Comprobar.Expect(a.Species, b.Species);
            Comprobar.Expect(a.Seed, b.Seed);
            Comprobar.Expect(a.Position, b.Position);
            Comprobar.Expect(a.Id, SpawnTable.StarterId);
            // Las celdas usan las ranuras 0–5.
            Comprobar.Expect(SpawnTable.IdFor(0xffffffL, 5L, 31L), Comprobar.IsNot(SpawnTable.StarterId));
        });
        Comprobar.Test("donde no vive nada no hay montura", () =>
        {
            Comprobar.Expect(new SpawnTable(3L).StarterMount(start, (Vector3 _1) => null), Comprobar.IsNull);
        });
        Comprobar.Test("la población la activa cerca y no vuelve si se domó", () =>
        {
            var table = new SpawnTable(11L);
            var starter = table.StarterMount(start, (Vector3 _1) => Habitat.Forest);
            var pop = new WildPopulation(table);
            var (added, _) = pop.Update(DartList<Vector3>.Of(new Vector3[] { start }), 0.0, DayPhase.Night, (Vector3 _1) => null, starter: starter);
            Comprobar.Expect(added.Map((SpawnPlan p) => p.Id), Comprobar.Contains(SpawnTable.StarterId));
            var pop2 = new WildPopulation(table);
            pop2.Spent.Add(SpawnTable.StarterId);
            var (again, _) = pop2.Update(DartList<Vector3>.Of(new Vector3[] { start }), 0.0, DayPhase.Day, (Vector3 _1) => null, starter: starter);
            Comprobar.Expect(again, Comprobar.IsEmpty);
        });
    }
}
