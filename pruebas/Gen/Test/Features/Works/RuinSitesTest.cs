// Traducido de test/features/works/ruin_sites_test.dart.
#nullable disable
namespace Worldloom.Test.Features.Works;

public static partial class RuinSitesTestLib
{

    /// <summary>`obras_grandes.md` §2: hay un sitio para la torre en cada ruina.</summary>
    public static void MainOf()
    {
        foreach (long seed in DartList<long>.Unmodifiable(new long[] { 42L, 7L, 1234L, 99L }))
        {
            Comprobar.Test($"semilla {seed}: cada ruina tiene su claro", () =>
            {
                var bare = new PlanetConfig(seed: seed);
                var config = bare.WithAtlas(AtlasBuilder.Build(bare));
                var world = VillagePlanner.Build(config);
                var ground = new TerrainSampler(config);
                var ruins = world.Villages.Where((Village v) => v.Kind == VillageKind.Ruin).ToList();
                Comprobar.Expect(ruins, Comprobar.IsNotEmpty);
                foreach (var v in ruins)
                {
                    var s = new SpotSearch(v, (double u, double w) =>
                    {
                        var d = v.At(u, w, config.Radius);
                        if (ground.LakeLevel(d.X, d.Y, d.Z) is not null)
                        {
                            return null;
                        }
                        double r = ground.SurfaceRadius(d.X, d.Y, d.Z);
                        return (r <= config.Radius) ? (double?)(null) : (double?)(r);
                    });
                    while (!s.Done)
                    {
                        s.Step();
                    }
                    Comprobar.Expect(s.Best, Comprobar.IsNotNull, reason: $"ruina {v.Id}");
                }
                D.Print($"semilla {seed}: {ruins.Length} ruinas");
            });
        }
    }
}
