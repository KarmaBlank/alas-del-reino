#nullable disable
using System.Linq;
using Worldloom.Features.Digging.Data;
using Worldloom.Features.Digging.Domain;
using Worldloom.Features.Planet.Domain;
using V3 = Worldloom.Engine.VectorMath.Vector3;
namespace Worldloom.Pruebas;

/// <summary>
/// `Pruebas --voxeles [gruta|picado|lejos]`: arma las secciones de una cueva con lago, dice en
/// qué se va el tiempo y da una huella de todas las mallas: si cambia un solo
/// bit de una pared, cambia la huella (`cuevas_v2.md` §15.8).
/// </summary>
public static class MedirVoxeles
{
    public static int Run(string mode)
    {
        var config = new PlanetConfig(seed: 42L);
        var land = DigBase.Of(config);
        var field = CaveV3SwitchLib.CaveFieldOf(config, land);
        double sea = config.Radius;
        var start = PracticeSite.StartOf(new TerrainSampler(config));
        var on = start * (sea / start.Length);
        Grotto cave = null;
        long ci = (long)System.Math.Floor(on.X / 90), cj = (long)System.Math.Floor(on.Y / 90), ck = (long)System.Math.Floor(on.Z / 90);
        for (int far = 0; cave is null && far <= 12; far++)
            for (int a = -far; a <= far; a++) for (int b = -far; b <= far; b++) for (int d = -far; d <= far; d++)
                if (System.Math.Max(System.Math.Abs(a), System.Math.Max(System.Math.Abs(b), System.Math.Abs(d))) == far && field.EntranceSite(ci + a, cj + b, ck + d) is { } site && field.GrottoOf(site) is { Wet: true } g) cave ??= g;
        var keys = new SortedSet<long>();
        void add(V3 p)
        {
            var (face, u, v) = VoxelGrid.FaceUv(p.Normalized());
            keys.Add(VoxelGrid.SectionKey(VoxelGrid.ChunkAtUv(face, u, v), (long)System.Math.Floor((p.Length - sea) / (VoxelGrid.Layer * VoxelGrid.SectionLayers))));
        }
        foreach (var p in cave.Path) add(p);
        var up = cave.Cavern.Normalized();
        var (e, n) = CavernDecor.Axes(up);
        for (double x = -24; x <= 24; x += 3) for (double y = -24; y <= 24; y += 3) for (double h = -1; h <= 14; h += 5) add(cave.Cavern + (e * x) + (n * y) + (up * h));
        var ops = new DartList<DigOp>();
        if (mode == "picado") for (int i = 0; i < 12; i++) ops.Add(DigOp.Carve(cave.Path[i * (cave.Path.Length - 1) / 11] + e * 1.5, 1.2));
        long stride = mode == "lejos" ? 2L : 1L;
        var all = keys.ToArray();
        for (int i = 0; i < 60; i++) DigChunkMesherLib.BuildDigSection(land, field, all[i % all.Length], ops, 15L, stride: stride);
        System.Threading.Thread.Sleep(300);
        using var sha = System.Security.Cryptography.IncrementalHash.CreateHash(System.Security.Cryptography.HashAlgorithmName.SHA256);
        void put<T>(T[] a) where T : struct { if (a != null) sha.AppendData(System.Runtime.InteropServices.MemoryMarshal.AsBytes<T>(a)); }
        var parts = new double[5]; int many = 0;
        foreach (long k in all)
        {
            var m = DigChunkMesherLib.BuildDigSection(land, field, k, ops, 15L, stride: stride);
            put(m.Positions); put(m.Normals); put(m.Colors); put(m.Uvs); put(m.Indices); put(m.Spots); put(new[] { m.Links, m.Touches });
            if (m.Water is { } w) { put(w.Positions); put(w.Normals); put(w.Colors); put(w.Uvs); put(w.Indices); }
            if (m.Indices.Length == 0) continue;
            many++;
            for (int i = 0; i < 5; i++) parts[i] += DigChunkMesherLib.Stages[i];
        }
        System.Console.WriteLine($"{mode}: {many} de {all.Length} con pared; ms: suelo {parts[0] / many:0.00}  ruido {parts[1] / many:0.00}  densidad {parts[2] / many:0.00}  malla {parts[3] / many:0.00}  luz {parts[4] / many:0.00}  total {parts.Sum() / many:0.00}");
        System.Console.WriteLine($"{mode}: huella {System.Convert.ToHexString(sha.GetHashAndReset())[..24]}");
        return 0;
    }
}
