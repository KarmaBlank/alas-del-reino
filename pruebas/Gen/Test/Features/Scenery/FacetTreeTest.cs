// Traducido de test/features/scenery/facet_tree_test.dart.
#nullable disable
namespace Worldloom.Test.Features.Scenery;

public static partial class FacetTreeTestLib
{

    /// <summary>Roble facetado (§3.16 de vegetacion_matematica.md).</summary>
    public static void MainOf()
    {
        foreach (long seed in DartList<long>.Of(new long[] { 1L, 3L, 11L }))
        {
            Comprobar.Test($"roble facetado {seed}: copa sin recorte, vértices compartidos", () =>
            {
                var t = TreeGeometryLib.BuildFacetTree(seed);
                foreach (var lod in DartList<TreeLod>.Of(new TreeLod[] { t.Lod0, t.Lod1 }))
                {
                    var m = lod.Mesh;
                    var copa = lod.Part("copa");
                    var seen = new DartSet<long>();
                    for (long k = copa.Start; k < copa.End; k++)
                    {
                        seen.Add((long)m.Indices[k]);
                    }
                    Comprobar.Expect(seen, Comprobar.IsNotEmpty);
                    foreach (long i in seen)
                    {
                        // Marca de pieza facetada; uv = fase y peso del vaivén, en 0..1.
                        Comprobar.Expect((double)m.Colors[i * 4 + 3], Comprobar.CloseTo(SurfaceMark.FacetLeaves, 1e-4));
                        Comprobar.Expect((double)m.Uvs[i * 2], Comprobar.InInclusiveRange(0.0, 1.0));
                        Comprobar.Expect((double)m.Uvs[i * 2 + 1], Comprobar.InInclusiveRange(0.0, 1.0));
                    }
                    // Hojas de cerca (§3.18): 4 vértices por cada 2 triángulos.
                    Comprobar.Expect(seen.Length, Comprobar.LessThan(copa.Triangles * 2 + 1));
                }
                // El presupuesto de las hojas de cerca (§3.18); el de planos (§3.16: 2 236–2 357
                // triángulos y 102–107 KB).
                long bytes(MeshArraysOfMeshArrays m)
                {
                    return m.VertexCount * 48 + m.Indices.Length * 4;
                }
                Comprobar.Expect(t.Lod0.Mesh.TriangleCount, Comprobar.LessThan(9000L));
                Comprobar.Expect(bytes(t.Lod0.Mesh), Comprobar.LessThan(760L * 1024L));
                // El tronco es el del roble de planos: la tala corta lo mismo.
                Comprobar.Expect(t.Lod0.Part("tocon").Triangles, Comprobar.GreaterThan(0L));
            });
            Comprobar.Test($"el roble del juego es el facetado {seed}", () =>
            {
                var p = PlantGeneratorLib.BuildPlant(PlantKind.Oak, seed, 0L);
                long facets = 0;
                for (long i = 0; i < p.Lod0.VertexCount; i++)
                {
                    double a = (double)p.Lod0.Colors[i * 4 + 3];
                    Comprobar.Expect(SurfaceMark.IsCard(a), Comprobar.IsFalse);
                    if (System.Math.Abs((a - SurfaceMark.FacetLeaves)) < 1e-4)
                    {
                        facets++;
                    }
                }
                Comprobar.Expect(facets, Comprobar.GreaterThan(100L));
                Comprobar.Expect(p.Masses, Comprobar.InInclusiveRange(5L, 8L));
            });
        }
        foreach (var it1_ in DartList<(long, long)>.Of(new (long, long)[] { (1L, 0L), (3L, 1L) }))
        {
            long seed = it1_.Item1;
            long variant = it1_.Item2;
            Comprobar.Test($"pino facetado {seed}/{variant}: los pisos del de frondas, sin recorte", () =>
            {
                var f = PlantGeneratorLib.BuildFacetPine(seed, variant);
                // Es el pino del juego, con la silueta del de frondas: sus pisos
                // y sus medidas.
                (Vector3 CrownCenter, Vector3 CrownRadii, double Height, double TrunkRadius) m0 = PlantGeneratorLib.MeasurePlant(PlantKind.Pine, seed, variant);
                Comprobar.Expect(PlantGeneratorLib.BuildPlant(PlantKind.Pine, seed, variant).Lod0.Positions, f.Lod0.Positions);
                Comprobar.Expect(f.Tiers, Comprobar.InInclusiveRange(12L, 18L));
                Comprobar.Expect(f.CrownRadii, m0.CrownRadii);
                foreach (var m in DartList<MeshArraysOfMeshArrays>.Of(new MeshArraysOfMeshArrays[] { f.Lod0, f.Lod1 }))
                {
                    long leaves = 0;
                    for (long i = 0; i < m.VertexCount; i++)
                    {
                        double a = (double)m.Colors[i * 4 + 3];
                        if (a > 0.8 && a < 0.97)
                        {
                            Comprobar.Expect(a, Comprobar.CloseTo(SurfaceMark.FacetLeaves, 1e-4));
                            leaves++;
                        }
                    }
                    Comprobar.Expect(leaves, Comprobar.GreaterThan(0L));
                }
                // Costo parecido al de frondas de cerca (§3.16: 1 176–1 216
                // triángulos, ≤ 1,5×) y menos memoria de lejos (89–90 KB).
                long bytes(MeshArraysOfMeshArrays m)
                {
                    return m.VertexCount * 48 + m.Indices.Length * 4;
                }
                Comprobar.Expect(f.Lod0.TriangleCount, Comprobar.LessThan(9000L));
                Comprobar.Expect(bytes(f.Lod1), Comprobar.LessThan(89L * 1024L));
            });
        }
        foreach (var kind in DartList<PlantKind>.Of(new PlantKind[] { PlantKind.Birch, PlantKind.TallForest, PlantKind.Willow }))
        {
            foreach (var it2_ in DartList<(long, long)>.Of(new (long, long)[] { (1L, 0L), (3L, 1L) }))
            {
                long seed = it2_.Item1;
                long variant = it2_.Item2;
                Comprobar.Test($"{kind.EnumName} facetado {seed}/{variant}: las masas de siempre, sin recorte", () =>
                {
                    var f = PlantGeneratorLib.BuildFacetPlant(kind, seed, variant);
                    // Es el árbol del juego, con las medidas de su especie.
                    Comprobar.Expect(PlantGeneratorLib.BuildPlant(kind, seed, variant).Lod0.Positions, f.Lod0.Positions);
                    Comprobar.Expect(f.Masses, Comprobar.GreaterThan(0L));
                    Comprobar.Expect(f.CrownRadii, PlantGeneratorLib.MeasurePlant(kind, seed, variant).CrownRadii);
                    foreach (var m in DartList<MeshArraysOfMeshArrays>.Of(new MeshArraysOfMeshArrays[] { f.Lod0, f.Lod1 }))
                    {
                        long leaves = 0;
                        for (long i = 0; i < m.VertexCount; i++)
                        {
                            double a = (double)m.Colors[i * 4 + 3];
                            if (a > 0.8 && a < 0.97)
                            {
                                Comprobar.Expect(a, Comprobar.CloseTo(SurfaceMark.FacetLeaves, 1e-4));
                                leaves++;
                            }
                        }
                        Comprobar.Expect(leaves, Comprobar.GreaterThan(0L));
                    }
                    // Contra el de tarjetas (§3.16, el más grande de cada especie):
                    // LOD1 ≤ 1,8×; de cerca, el presupuesto de las hojas (§3.18).
                    long bytes(MeshArraysOfMeshArrays m)
                    {
                        return m.VertexCount * 48 + m.Indices.Length * 4;
                    }
                    var (kb, tri1) = (((long, long))(kind switch
                    {
                        var c3_ when c3_ == PlantKind.Birch => (87L, 292L),
                        var c4_ when c4_ == PlantKind.TallForest => (104L, 372L),
                        _ => (117L, 424L),
                    }));
                    Comprobar.Expect(bytes(f.Lod0), Comprobar.LessThan(760L * 1024L));
                    Comprobar.Expect(f.Lod1.TriangleCount, Comprobar.LessThan(tri1 * 1.8));
                });
            }
        }
    }
}
