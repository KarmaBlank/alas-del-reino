#nullable disable
namespace Worldloom.Test.Features.Planet;

using Worldloom.Features.Planet.Domain;

/// <summary>
/// Con `WL_MAPA=carpeta`, el mapa de alturas de un mundo entero en cada terreno (`worldgen.md`
/// §24): `mapa_N.raw`, 1600 × 800 alturas en float, para mirar cómo se reparten las montañas.
/// Sin ella no hace nada.
/// </summary>
public static class MapaDelMundoTestLib
{
    public static void MainOf()
    {
        Comprobar.Test("el mapa del mundo, si se pide", () =>
        {
            if (System.Environment.GetEnvironmentVariable("WL_MAPA") is not { Length: > 0 } dir) return;
            foreach (long terrain in new long[] { 4, 5 })
            {
                var c = MassifPlace.Put(new PlanetConfig(seed: 42, terrain: terrain));
                var map = new float[1600 * 800];
                System.Threading.Tasks.Parallel.For(0, 800, new System.Threading.Tasks.ParallelOptions { MaxDegreeOfParallelism = 5 }, () => new TerrainSampler(c), (j, _, s) =>
                {
                    double y = System.Math.Cos((j + 0.5) * System.Math.PI / 800), r = System.Math.Sqrt(1 - y * y);
                    for (int i = 0; i < 1600; i++) { double a = (i + 0.5) * System.Math.PI / 800; map[j * 1600 + i] = (float)s.GroundHeight(r * System.Math.Cos(a), y, r * System.Math.Sin(a)); }
                    return s;
                }, _ => { });
                System.IO.File.WriteAllBytes($"{dir}/mapa_{terrain}.raw", System.Runtime.InteropServices.MemoryMarshal.AsBytes(new System.ReadOnlySpan<float>(map)).ToArray());
            }
        });
    }
}
