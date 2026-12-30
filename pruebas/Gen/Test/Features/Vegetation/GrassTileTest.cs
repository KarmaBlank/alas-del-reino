// Traducido de test/features/vegetation/grass_tile_test.dart.
#nullable disable
namespace Worldloom.Test.Features.Vegetation;

public static partial class GrassTileTestLib
{

    public static void MainOf()
    {
        var config = new PlanetConfig(seed: 42L);
        var sampler = new TerrainSampler(config);
        var grid = new GrassTileGrid(radius: config.Radius, maxLevel: config.MaxLevel, patchResolution: config.PatchResolution);
        Comprobar.Test("faceCoords invierte la proyección del cubo a la esfera", () =>
        {
            foreach (var it1_ in DartList<(double, double)>.Of(new (double, double)[] { (0.3, -0.7), (-0.95, 0.9), (0.0, 0.0) }))
            {
                double u = it1_.Item1;
                double v = it1_.Item2;
                for (long face = 0; face < 6; face++)
                {
                    var d = new PatchKey(face, 0L, 0L, 0L).Direction(u, v);
                    var (ru, rv) = grid.FaceCoords(face, d);
                    Comprobar.Expect(ru, Comprobar.CloseTo(u, 1e-6));
                    Comprobar.Expect(rv, Comprobar.CloseTo(v, 1e-6));
                }
            }
        });
        Comprobar.Test("around da las teselas dentro del alcance, sin repetir", () =>
        {
            var player = new PatchKey(2L, 0L, 0L, 0L).Direction(0.2, 0.1) * config.Radius;
            var tiles = grid.Around(player, 20.0);
            var ids = tiles.Map(((double Distance, long Id) t) => t.Id).ToSet();
            Comprobar.Expect(ids.Length, tiles.Length);
            // Área del círculo / área de una tesela (~1,2 × 1,2 u).
            Comprobar.Expect(tiles.Length, Comprobar.InInclusiveRange(700L, 1300L));
            foreach ((double Distance, long Id) t in tiles)
            {
                (long Face, long Ti, long Tj) c = grid.Decode(t.Id);
                var center = grid.VertexDirection(c.Face, c.Ti * 2 + 1, c.Tj * 2 + 1) * config.Radius;
                Comprobar.Expect(center.DistanceTo(player), Comprobar.CloseTo(t.Distance, 0.05));
            }
        });
        Comprobar.Test("around cruza el borde entre caras del cubo", () =>
        {
            // Justo en la arista entre dos caras.
            var edge = new PatchKey(0L, 0L, 0L, 0L).Direction(1.0, 0.0) * config.Radius;
            var faces = grid.Around(edge, 10.0).Map(((double Distance, long Id) t) => grid.Decode(t.Id).Face);
            Comprobar.Expect(faces.ToSet().Length, 2L);
        });
        Comprobar.Test("around no rompe en ningún lugar del planeta (NaN de faceCoords, 2026-12-17)", () =>
        {
            // Un punto de la cara vecina que pasa el filtro de 60° arrancaba
            // Newton fuera de donde la proyección existe: NaN → toInt rompía la
            // revisión y el pasto quedaba quieto. Era ~10 % del planeta.
            var rng = new DartRandom(1L);
            for (long i = 0; i < 20000; i++)
            {
                var d2 = Vector3.Create(rng.NextDouble() * 2L - 1L, rng.NextDouble() * 2L - 1L, rng.NextDouble() * 2L - 1L);
                d2.Normalize();
                Comprobar.Expect(() => grid.Around(d2 * (config.Radius + 5L), 60.0), Comprobar.ReturnsNormally, reason: $"{D.S(d2)}");
            }
            // El caso que salía en el juego: cara 0 con u, v = NaN.
            var d = Vector3.Create(0.5513927936553955, 0.19567182660102844, 0.8109738230705261);
            d.Normalize();
            var (u, v) = grid.FaceCoords(0L, d);
            Comprobar.Expect(double.IsFinite(u) && double.IsFinite(v), Comprobar.IsTrue);
        });
        Comprobar.Test("las alturas de la tesela son los vértices del terreno", () =>
        {
            // Una tesela con hierba: se busca alrededor de un punto de tierra.
            float[] data = default;
            long id = default;
            foreach ((double Distance, long Id) t in grid.Around(new PatchKey(4L, 0L, 0L, 0L).Direction(0.31, 0.27) * config.Radius, 200.0))
            {
                data = GrassTileDataLib.BuildGrassTile(sampler, grid, t.Id);
                if (data is not null)
                {
                    id = t.Id;
                    break;
                }
            }
            Comprobar.Expect(data, Comprobar.IsNotNull, reason: "no se encontró pasto cerca");
            var m = new Matrix4(default(Matrix4.CtorFromFloat32List), DartTyped.Float32ListSublistView(data, 0L, 16L));
            var up = Vector3.Create(m[4L], m[5L], m[6L]);
            var heights = D.Build(new DartList<double>(), l2_ =>
            {
                for (long k = 0; k < 9; k++)
                {
                    l2_.Add((double)data[16 + k]);
                }
            });
            (long Face, long Ti, long Tj) c = grid.Decode(id);
            // El parche fino del terreno que contiene la tesela.
            long res = config.PatchResolution;
            var key = new PatchKey(c.Face, config.MaxLevel, D.DivInt((c.Ti * 2), res), D.DivInt((c.Tj * 2), res));
            var patch = TerrainPatchBuilderLib.BuildTerrainPatch(sampler, key, res);
            for (long j = 0; j <= 2; j++)
            {
                for (long i = 0; i <= 2; i++)
                {
                    long gi = c.Ti * 2 + i - key.X * res;
                    long gj = c.Tj * 2 + j - key.Y * res;
                    if (gi > res || gj > res)
                    {
                        continue;
                    }
                    long v = (gj * (res + 1) + gi) * 3;
                    var terrain = Vector3.Create((double)patch.Positions[v], (double)patch.Positions[v + 1], (double)patch.Positions[v + 2]);
                    var p = m.Transform3(Vector3.Create((double)i, 0.0, (double)j)) + (up * heights[j * 3 + i]);
                    // Lo mismo que dibuja el terreno, a menos de 1 cm.
                    Comprobar.Expect(p.DistanceTo(terrain), Comprobar.LessThan(0.01));
                }
            }
        });
        Comprobar.Test("las tres versiones de la tesela comparten las matas de rango bajo", () =>
        {
            var full = GrassTileMeshLib.BuildGrassTileMesh(quadSize: 0.6);
            var sparse = GrassTileMeshLib.BuildGrassTileMesh(quadSize: 0.6, maxRank: 0.2);
            Comprobar.Expect(sparse.VertexCount, Comprobar.LessThan(full.VertexCount * 0.3));
            // Cada raíz de la rala está en la completa.
            var roots = D.Build(new DartSet<string>(), l3_ =>
            {
                for (long k = 0; k < full.VertexCount; k++)
                {
                    l3_.Add($"{D.S((double)full.Positions[k * 3])},{D.S((double)full.Positions[k * 3 + 2])}");
                }
            });
            for (long k = 0; k < sparse.VertexCount; k++)
            {
                Comprobar.Expect(roots, Comprobar.Contains($"{D.S((double)sparse.Positions[k * 3])},{D.S((double)sparse.Positions[k * 3 + 2])}"));
            }
        });
        Comprobar.Test("la hoja con tramos es la misma, partida en tres", () =>
        {
            var straight = GrassTileMeshLib.BuildGrassTileMesh(quadSize: 0.6);
            var curved = GrassTileMeshLib.BuildGrassTileMesh(quadSize: 0.6, rows: 3L);
            // Los extremos de cada hoja (raíz, ángulo, lado y tirada) no cambian.
            DartSet<string> ends(GrassTileMesh m)
            {
                return D.Build(new DartSet<string>(), l4_ =>
                {
                    for (long k = 0; k < m.VertexCount; k++)
                    {
                        if (((double)m.Uvs[k * 2] == 0) || ((double)m.Uvs[k * 2] == 1))
                        {
                            l4_.Add(DartList<double>.Of(new double[]
                            {
                                (double)m.Positions[k * 3],
                                (double)m.Positions[k * 3 + 2],
                                (double)m.Normals[k * 3],
                                (double)m.Normals[k * 3 + 1],
                                (double)m.Uvs[k * 2],
                            }).Join(","));
                        }
                    }
                });
            }
            Comprobar.Expect(ends(curved), ends(straight));
            // Por cada hoja: cuatro vértices y cuatro triángulos más por lado.
            long blades = D.DivInt(D.Build(new DartList<long>(), l5_ =>
            {
                for (long k = 0; k < straight.VertexCount; k++)
                {
                    if ((double)straight.Positions[k * 3 + 1] == 0)
                    {
                        l5_.Add(k);
                    }
                }
            }).Length, 4);
            Comprobar.Expect(curved.VertexCount - straight.VertexCount, blades * 4);
            Comprobar.Expect(curved.Indices.Length - straight.Indices.Length, blades * 24);
            Comprobar.Expect(D.Wide(curved.Indices).Reduce((long a, long b) => (a > b) ? a : b), curved.VertexCount - 1);
        });
        Comprobar.Test("los anillos cambian con margen (sin ir y venir en el borde)", () =>
        {
            var rings = new GrassRings();
            Comprobar.Expect(rings.RingFor(5.0, -1L), 0L);
            Comprobar.Expect(rings.RingFor(8.1, 0L), 0L);
            Comprobar.Expect(rings.RingFor(8.1, 1L), 1L);
            Comprobar.Expect(rings.RingFor(10.0, -1L), 1L);
            Comprobar.Expect(rings.RingFor(16.1, 1L), 1L);
            // se queda (margen)
            Comprobar.Expect(rings.RingFor(16.1, 2L), 2L);
            // no vuelve hasta bajar más
            Comprobar.Expect(rings.RingFor(15.6, 2L), 1L);
            Comprobar.Expect(rings.RingFor(40.0, 2L), 3L);
            Comprobar.Expect(rings.RingFor(52.2, 3L), 3L);
            Comprobar.Expect(rings.RingFor(52.2, -1L), -1L);
            Comprobar.Expect(rings.RingFor(60.0, 3L), -1L);
        });
    }
}
