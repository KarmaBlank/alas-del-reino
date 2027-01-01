// Traducido de features/planet/data/atlas_loader.dart.
#nullable disable
namespace Worldloom.Features.Planet.Data;


/// <summary>
/// Arma el atlas de una semilla (`worldgen.md` §15): las 6 caras del cubo
/// en isolates a la vez y el armado final en otro. Lo guarda en disco por
/// semilla y versión: la segunda carga del mismo mundo lo lee.
/// </summary>
public static partial class AtlasLoader
{

    public static async Task<WorldAtlas> Load(PlanetConfig config)
    {
        var bare = config.WithAtlas(null);
        var file = _cacheFile(config);
        try
        {
            if ((file is not null) && file.ExistsSync())
            {
                byte[] bytes = file.ReadAsBytesSync();
                double[] data = bytes.Buffer.AsFloat64List(bytes.OffsetInBytes, D.DivInt(bytes.LengthInBytes, 8));
                var atlas = WorldAtlas.Decode(data, config.Seed, config.Radius, new TerrainSampler(bare).Plates);
                if (atlas is not null)
                {
                    return atlas;
                }
            }
        }
        catch (System.Exception _)
        {
        }
        var faces = await DartFuture.Wait(D.Build(new DartList<Task<DartList<CellProposal>>>(), l1_ =>
        {
            for (long fLoop = 0; fLoop < 6; fLoop++)
            {
                long f = fLoop;
                l1_.Add(DartIsolate.Run(() => AtlasBuilder.ProposeFace(bare, f)));
            }
        }));
        double[] encoded = await DartIsolate.Run(() => AtlasBuilder.Assemble(bare, D.Build(new DartList<CellProposal>(), l2_ =>
        {
            foreach (var f in faces)
            {
                l2_.AddAll(f);
            }
        })).Encode());
        try
        {
            if (file is { } t3_) t3_.Parent.CreateSync(recursive: true);
            if (file is { } t4_) t4_.WriteAsBytesSync(encoded.Buffer.AsUint8List(encoded.OffsetInBytes, encoded.LengthInBytes));
        }
        catch (System.Exception _)
        {
        }
        return WorldAtlas.Decode(encoded, config.Seed, config.Radius, new TerrainSampler(bare).Plates);
    }

    public static DartFile _cacheFile(PlanetConfig c)
    {
        try
        {
            var dir = DartDirectory.SystemTemp.Path;
            return new DartFile(($"{dir}{DartPlatform.PathSeparator}alas_atlas" + $"{DartPlatform.PathSeparator}s{c.Seed}_r{D.Round(c.Radius)}" + $"_v{WorldAtlas.Version}{(c.Terrain >= 2 ? $"_t{c.Terrain}" : "")}.bin"));
        }
        catch (System.Exception _)
        {
            return null;
        }
    }
}
