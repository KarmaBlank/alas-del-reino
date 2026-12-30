// Traducido de test/features/villages/arenas_test.dart.
#nullable disable
namespace Worldloom.Test.Features.Villages;

public static partial class ArenasTestLib
{

    /// <summary>`carreras_tierra_agua.md` §6 y §9.</summary>
    public static void MainOf()
    {
        var bare = new PlanetConfig(seed: 42L);
        PlanetConfig config = default;
        VillageWorld world = default;
        TerrainSampler sampler = default;
        DartList<Arena> arenas = default;
        Comprobar.SetUpAll(() =>
        {
            config = bare.WithAtlas(AtlasBuilder.Build(bare));
            sampler = new TerrainSampler(config);
            world = VillagePlanner.Build(config);
            arenas = Arenas.Plan(world, sampler);
        });
        Comprobar.Test("una por aldea, fuera de su radio y en llano", () =>
        {
            // Solo las de la liga tienen arena (§14.2).
            var towns = world.Villages.Where((Village v) => v.LeagueSite).ToList();
            D.Print($"arenas: {arenas.Length} de {towns.Length} aldeas");
            Comprobar.Expect(arenas.Length, Comprobar.GreaterThanOrEqualTo(towns.Length * 0.6));
            var ids = new DartSet<long>();
            foreach (var a in arenas)
            {
                Comprobar.Expect(ids.Add(a.VillageId), Comprobar.IsTrue, reason: "una por aldea");
                var v = world.Villages.FirstWhere((Village v2) => v2.Id == a.VillageId);
                Comprobar.Expect(v.Kind, Comprobar.IsNot(VillageKind.Camp));
                double dist = Vector3.Create(v.X, v.Y, v.Z).Normalized().AngleTo(a.Direction) * config.Radius;
                Comprobar.Expect(dist, Comprobar.GreaterThanOrEqualTo(v.Radius + Arena.Radius));
                Comprobar.Expect(dist, Comprobar.LessThanOrEqualTo(Arenas.MaxDistance + 1L));
                double hc = sampler.Elevation(a.X, a.Y, a.Z) * config.MaxElevation;
                Comprobar.Expect(hc, Comprobar.CloseTo(a.Ground, 1e-6));
                Comprobar.Expect(sampler.LakeLevel(a.X, a.Y, a.Z), Comprobar.IsNull);
            }
            // Determinista.
            var again = Arenas.Plan(world, sampler);
            Comprobar.Expect(again.Map((Arena a) => a.Direction.X), arenas.Map((Arena a) => a.Direction.X));
        });
        Comprobar.Test("el guardián es de tierra, con el nivel de la región + 5", () =>
        {
            foreach (var a in arenas)
            {
                var s = CreatureFamilyLib.SpeciesByNumber(a.Guardian.Species);
                Comprobar.Expect(s.Aquatic, Comprobar.IsFalse);
                Comprobar.Expect((s.Plan == BodyPlan.Quadruped) || (s.Plan == BodyPlan.Biped), Comprobar.IsTrue);
                Comprobar.Expect(a.Guardian.Level, Comprobar.InInclusiveRange(10L, 45L));
                var v = world.Villages.FirstWhere((Village v2) => v2.Id == a.VillageId);
                Comprobar.Expect(a.Guardian.Level, Arenas.LevelAt(v, sampler));
            }
            var r = Arenas.Request(((Arena)(object)arenas.First), config.Radius);
            Comprobar.Expect(r.Kind, DuelKind.Arena);
            Comprobar.Expect(r.ZoneRadius, Arena.Radius);
            Comprobar.Expect(r.Center.Length, Comprobar.CloseTo(config.Radius + ((Arena)(object)arenas.First).Ground, 0.01));
        });
        Comprobar.Test("una vez por día y el progreso de ida y vuelta", () =>
        {
            var a = ((Arena)(object)arenas.First);
            var p = new VillageProgress();
            Comprobar.Expect(Arenas.Blocked(a, p, 3L), Comprobar.IsNull);
            var prize = Arenas.Win(a, p, 3L, 0.9);
            Comprobar.Expect(prize, new DartMap<string, long> { { "escama", 2L }, { "cristal", 1L } });
            Comprobar.Expect(Arenas.Win(a, new VillageProgress(), 3L, 0.1).Get("cristal"), 2L);
            Comprobar.Expect(Arenas.Blocked(a, p, 3L), Comprobar.IsNotNull);
            Comprobar.Expect(Arenas.Blocked(a, p, 4L), Comprobar.IsNull);
            var back = VillageProgress.FromJson(D.AsMap<string, object>(D.JsonDecode(D.JsonEncode(p.ToJson()))));
            Comprobar.Expect(back.ArenaDay, new DartMap<string, long> { { a.Key, 3L } });
        });
    }
}
