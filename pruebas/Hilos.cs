#nullable disable
using Worldloom.Features.Planet.Domain;
using Worldloom.Features.Planet.Domain.Worldgen;
using Worldloom.Features.Planet.Presentation;
namespace Worldloom.Pruebas;

/// <summary>
/// `Pruebas --hilos`: arma los mismos parches de terreno en fila y con ocho
/// hilos a la vez. Si algo cambia, dos hilos se pisan los datos
/// (`tools/por_hilo.txt`).
/// </summary>
public static class Hilos
{
    public static int Run()
    {
        var bare = new PlanetConfig(seed: 42);
        var config = bare.WithAtlas(AtlasBuilder.Build(bare));
        var level = config.MaxLevel - 2;
        var keys = new List<PatchKey>();
        for (var f = 0; f < 6; f++) for (var i = 0; i < 12; i++) keys.Add(new(f, level, (1L << (int)level) * (i + 1) / 14, (1L << (int)level) * (i % 5 + 1) / 7));
        (float[] Box, uint[] Indices, MeshData Mesh, float[] Packed, long Res, (float[] At, uint[] Tri) Shade) One(PatchKey k) =>
            PlanetRendererLib._buildPatches((config, DartList<PatchKey>.Of([k]), new DartSet<long>()))[0];
        One(keys[3]);
        var before = Compartido.Photo(("config", config));
        One(keys[40]);
        Compartido.Changes("toca al armar un parche", before, Compartido.Photo(("config", config)));
        var good = keys.ConvertAll(One);
        var bad = 0;
        for (var turn = 0; turn < 4; turn++)
        {
            var next = -1;
            var wrong = new int[keys.Count];
            var threads = new List<System.Threading.Thread>();
            for (var t = 0; t < 8; t++)
            {
                var th = new System.Threading.Thread(() =>
                {
                    int i;
                    while ((i = System.Threading.Interlocked.Increment(ref next)) < keys.Count)
                    {
                        var p = One(keys[i]).Packed;
                        for (var j = 0; j < p.Length; j++)
                            if (System.BitConverter.SingleToInt32Bits(p[j]) != System.BitConverter.SingleToInt32Bits(good[i].Packed[j]))
                            {
                                if (wrong[i]++ < 3) lock (keys) System.Console.WriteLine($"  parche {i}, vuelta {turn}: número {j} (resto 5: {j % 5}, 6: {j % 6}) {good[i].Packed[j]} -> {p[j]}");
                            }
                    }
                }, 16 << 20);
                threads.Add(th); th.Start();
            }
            foreach (var th in threads) th.Join();
            foreach (var w in wrong) if (w > 0) bad++;
        }
        System.Console.WriteLine($"{bad} parches distintos de {keys.Count * 4}");
        return bad > 0 ? 1 : 0;
    }
}
