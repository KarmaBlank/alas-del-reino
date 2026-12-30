// Traducido de test/features/planet/terrain_vertex_pack_test.dart.
#nullable disable
namespace Worldloom.Test.Features.Planet;

public static partial class TerrainVertexPackTestLib
{

    /// <summary>
    /// El vértice compacto del terreno (`rendimiento.md` §7.4): 32 B, y lo
    /// que el shader desarma es lo que se armó.
    /// </summary>
    public static void MainOf()
    {
        var config = new PlanetConfig(seed: 42L);
        var sampler = new TerrainSampler(config);
        Comprobar.Test("normales, color y alfa sobreviven al empaque", () =>
        {
            // Un parche de verdad (con relieve y la falda) y, además, normales al
            // azar en toda la esfera (también las de abajo, z < 0).
            var key = new PatchKey(2L, 9L, 300L, 211L);
            var m = TerrainPatchBuilderLib.BuildTerrainPatch(sampler, key, 16L);
            var rng = new DartRandom(5L);
            long extra = 500;
            long n = m.VertexCount + extra;
            float[] pos = new float[n * 3];
            pos.SetAll(0L, m.Positions);
            float[] nor = new float[n * 3];
            nor.SetAll(0L, m.Normals);
            float[] col = new float[n * 4];
            col.SetAll(0L, m.Colors);
            for (long v = m.VertexCount; v < n; v++)
            {
                double x = rng.NextDouble() * 2L - 1L;
                double y = rng.NextDouble() * 2L - 1L;
                double z = rng.NextDouble() * 2L - 1L;
                double l = System.Math.Sqrt(x * x + y * y + z * z);
                nor.SetAll(v * 3, DartList<double>.Of(new double[] { x / l, y / l, z / l }));
                col.SetAll(v * 4, DartList<double>.Of(new double[]
                {
                    rng.NextDouble(),
                    rng.NextDouble(),
                    rng.NextDouble(),
                    rng.NextBool() ? 1.0 : 0.0,
                }));
            }
            float[] packed = TerrainVertexPack.Pack(pos, nor, col, null);
            Comprobar.Expect(packed.Length, n * TerrainVertexPack.FloatsPerVertex);
            double worstDeg = 0.0;
            double worstColor = 0.0;
            for (long v = 0; v < n; v++)
            {
                (DartList<double> Color, DartList<double> Normal) u = TerrainVertexPack.Unpack(packed, v);
                // La posición, tal cual.
                for (long c = 0; c < 3; c++)
                {
                    Comprobar.Expect((double)packed[v * 8 + c], (double)pos[v * 3 + c]);
                }
                // Enteros exactos en un float32 y la marca.
                for (long c = 3; c < 6; c++)
                {
                    Comprobar.Expect((double)packed[v * 8 + c], D.RoundToDouble((double)packed[v * 8 + c]));
                    Comprobar.Expect((double)packed[v * 8 + c], Comprobar.LessThan(D.Shl(1L, 24)));
                }
                Comprobar.Expect((double)packed[v * 8 + 5], Comprobar.GreaterThan(1000000L));
                double dot = u.Normal[0] * (double)nor[v * 3] + u.Normal[1] * (double)nor[v * 3 + 1] + u.Normal[2] * (double)nor[v * 3 + 2];
                worstDeg = System.Math.Max(worstDeg, (System.Math.Acos(D.Clamp((double)dot, -1.0, 1.0)) * 180L) / System.Math.PI);
                for (long c = 0; c < 3; c++)
                {
                    worstColor = System.Math.Max(worstColor, System.Math.Abs((u.Color[c] - D.Clamp((double)(double)col[v * 4 + c], 0.0, 1.0))));
                }
                // Entero, no 0 o 1: ahí viaja la máscara de los charcos.
                Comprobar.Expect(System.Math.Abs(u.Color[3] - (double)col[v * 4 + 3]) < 0.0006, true);
            }
            D.Print(($"peor normal {D.ToStringAsFixed(worstDeg, 3L)}°, " + $"peor color {D.ToStringAsFixed(worstColor, 5L)}"));
            Comprobar.Expect(worstDeg, Comprobar.LessThan(0.1));
            Comprobar.Expect(worstColor, Comprobar.LessThanOrEqualTo((0.5 / 4095L) + 1e-6));
            // Los colores del terreno ya están en 0..1 (no se recorta nada).
            foreach (double c in m.Colors)
            {
                Comprobar.Expect(c, Comprobar.InInclusiveRange(0L, 1L));
            }
        });
        Comprobar.Test("sin hundidos, los índices son los de la rejilla compartida", () =>
        {
            var key = new PatchKey(2L, 9L, 300L, 211L);
            foreach (long res in DartList<long>.Of(new long[] { 8L, 16L, 64L }))
            {
                var m = TerrainPatchBuilderLib.BuildTerrainPatch(sampler, key, res);
                Comprobar.Expect(m.SharedIndices, Comprobar.IsTrue);
                Comprobar.Expect(m.Indices, TerrainPatchBuilderLib.TerrainPatchIndices(res));
            }
        });
        Comprobar.Test("con hundidos, índices propios (sin los triángulos hundidos)", () =>
        {
            var key = new PatchKey(2L, 9L, 300L, 211L);
            long chunk = VoxelGrid.ChunkAtUv(2L, key.U0 + (key.Size / 2L), key.V0 + (key.Size / 2L));
            var m = TerrainPatchBuilderLib.BuildTerrainPatch(sampler, key, 64L, sinkChunks: DartSet<long>.Of(new long[] { chunk }));
            Comprobar.Expect(m.SharedIndices, Comprobar.IsFalse);
            // Sin contar la falda de lo hundido (`cuevas_v2.md` §13.12), cuyos
            // vértices van al final.
            const long own = 4481;
            long ground = 0;
            for (long t = 0; t < m.Indices.Length; t += 3L)
            {
                if (D.Wide(m.Indices.Sublist(t, t + 3)).Every((long v) => v < own))
                {
                    ground += 3L;
                }
            }
            Comprobar.Expect(ground, Comprobar.LessThan(TerrainPatchBuilderLib.TerrainPatchIndices(64L).Length));
            Comprobar.Expect(m.Indices.Length, Comprobar.GreaterThan(ground));
        });
    }
}
