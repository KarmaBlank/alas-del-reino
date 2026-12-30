// Traducido de test/features/scenery/cluster_geometry_test.dart.
#nullable disable
namespace Worldloom.Test.Features.Scenery;

public static partial class ClusterGeometryTestLib
{

    /// <summary>Etapa 2 de la vegetación matemática (`scenery_v2.md` §26.2).</summary>
    public static void MainOf()
    {
        Comprobar.Group("ramita y roseta (§26.2)", () =>
        {
            Comprobar.Test("la ramita reparte las hojas por el ángulo áureo", () =>
            {
                var leaves = ClusterGeometryLib.TwigLeaves(start: new Vector3(default(Vector3.CtorZero)), dir: Vector3.Create(1.0, 0.0, 0.0), count: 6L);
                Comprobar.Expect(leaves, Comprobar.HasLength(7L));
                // De a lo largo del tallo, hacia la punta.
                for (long i = 1; i < 6; i++)
                {
                    Comprobar.Expect(leaves[i].Base.X, Comprobar.GreaterThan(leaves[i - 1].Base.X));
                }
                // Hojas sucesivas hacia lados distintos (no todas en fila).
                var sides = D.Build(new DartSet<double>(), l1_ =>
                {
                    foreach (var l in leaves.Take(6L))
                    {
                        l1_.Add(D.Sign(l.Axis.Z));
                    }
                });
                Comprobar.Expect(sides, Comprobar.ContainsAll(DartList<object>.Of(new object[] { 1.0, -1.0 })));
                // Más chicas en la base que al medio.
                Comprobar.Expect(leaves[0].Size, Comprobar.LessThan(leaves[3].Size));
            });
            Comprobar.Test("la roseta: verticilos cada vez más chicos y más parados", () =>
            {
                var leaves = ClusterGeometryLib.RosetteLeaves(center: new Vector3(default(Vector3.CtorZero)), rings: DartList<long>.Unmodifiable(new long[] { 8L, 6L, 5L }));
                Comprobar.Expect(leaves, Comprobar.HasLength(19L));
                Comprobar.Expect(((LeafPlacement)(object)leaves.First).Size, Comprobar.GreaterThan(((LeafPlacement)(object)leaves.Last).Size));
                Comprobar.Expect(((LeafPlacement)(object)leaves.Last).Axis.Y, Comprobar.GreaterThan(((LeafPlacement)(object)leaves.First).Axis.Y));
            });
            Comprobar.Test("appendLeaf conserva los triángulos de la hoja", () =>
            {
                var leaf = LeafGeometryLib.BuildLeaf(LeafParams.Pointed);
                var b = new MeshBuilder();
                ClusterGeometryLib.AppendLeaf(b, leaf, new LeafPlacement(Vector3.Create(1.0, 2.0, 3.0), Vector3.Create(0.0, 0.0, 1.0), Vector3.Create(0.0, 1.0, 0.0), 2.0));
                Comprobar.Expect(b.Build().TriangleCount, leaf.TriangleCount);
            });
        });
        Comprobar.Group("racimo fusionado (§26.2)", () =>
        {
            foreach (var k in DartList<LeafKind>.Of(new LeafKind[] { LeafKind.Oak, LeafKind.Pointed }))
            {
                Comprobar.Test($"{k.EnumName}: cada LOD en su tope y con menos que el anterior", () =>
                {
                    for (long seed = 1; seed <= 4; seed++)
                    {
                        var c = ClusterGeometryLib.BuildCluster(k, seed);
                        var n = DartList<long>.Of(new long[] { c.Lod0.TriangleCount, c.Lod1.TriangleCount });
                        for (long l = 0; l < 2; l++)
                        {
                            Comprobar.Expect(n[l], Comprobar.LessThanOrEqualTo(ClusterGeometryLib.ClusterBudget[l]), reason: $"lod{l}");
                        }
                        Comprobar.Expect(n[0], Comprobar.GreaterThan(n[1]));
                        // LOD0 aprovecha casi todo el tope (hojas, no casco solo).
                        Comprobar.Expect(n[0], Comprobar.GreaterThan(ClusterGeometryLib.ClusterBudget[0] * 0.8));
                    }
                });
            }
            Comprobar.Test("misma semilla, mismo racimo; otra semilla, otro", () =>
            {
                var a = ClusterGeometryLib.BuildCluster(LeafKind.Oak, 3L);
                var b = ClusterGeometryLib.BuildCluster(LeafKind.Oak, 3L);
                var c = ClusterGeometryLib.BuildCluster(LeafKind.Oak, 4L);
                Comprobar.Expect(a.Lod0.Positions, b.Lod0.Positions);
                Comprobar.Expect(a.Lod0.Positions, Comprobar.IsNot(c.Lod0.Positions));
            });
            Comprobar.Test("luz de racimo: la normal mira afuera de la envolvente", () =>
            {
                var c = ClusterGeometryLib.BuildCluster(LeafKind.Oak, 1L);
                var m = c.Lod0;
                long @out = 0;
                for (long i = 0; i < m.VertexCount; i++)
                {
                    if (m.Normal(i).Dot(m.Position(i) - c.Center) > 0L)
                    {
                        @out++;
                    }
                }
                Comprobar.Expect((double)@out / m.VertexCount, Comprobar.GreaterThan(0.9));
            });
            Comprobar.Test("rayo contra triángulo (Möller–Trumbore)", () =>
            {
                var a = Vector3.Create(0.0, 0.0, 1.0);
                var b = Vector3.Create(1.0, 0.0, 1.0);
                var c = Vector3.Create(0.0, 1.0, 1.0);
                Comprobar.Expect(ClusterGeometryLib.RayHitsTriangle(Vector3.Create(0.2, 0.2, 0.0), Vector3.Create(0.0, 0.0, 1.0), a, b, c), Comprobar.IsTrue);
                Comprobar.Expect(ClusterGeometryLib.RayHitsTriangle(Vector3.Create(0.2, 0.2, 0.0), Vector3.Create(0.0, 0.0, -1.0), a, b, c), Comprobar.IsFalse);
                Comprobar.Expect(ClusterGeometryLib.RayHitsTriangle(Vector3.Create(0.9, 0.9, 0.0), Vector3.Create(0.0, 0.0, 1.0), a, b, c), Comprobar.IsFalse);
            });
        });
    }
}
