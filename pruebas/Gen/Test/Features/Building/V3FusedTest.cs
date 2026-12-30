// Traducido de test/features/building/v3_fused_test.dart.
#nullable disable
namespace Worldloom.Test.Features.Building;
using Pieces = global::Worldloom.Features.Building.Domain.Pieces;

public static partial class V3FusedTestLib
{

    /// <summary>
    /// Las obras unidas (`construccion_v3.md` §10): las piezas quietas de una
    /// obra van en pocas mallas (piedra y lo demás, de cerca y de lejos).
    /// </summary>
    public static void MainOf()
    {
        float[] at(double x, double h, double z, double yaw = 0.0)
        {
            var m = Matrix4.Identity();
            m.SetTranslationRaw(x, h, z);
            m.RotateY(-yaw);
            return DartTyped.Float32ListFromList(m.Storage);
        }
        Comprobar.Test("une por grupo, lleva cada pieza a su lugar y hornea el tinte", () =>
        {
            var wall = PieceMeshes.Build(Pieces.Pared);
            var stone = PieceMeshes.Build(Pieces.ParedPiedra);
            long depth = PillarDepth.MaskFor(0.5);
            var post = WallHoleMeshes.Build(Pieces.PilarPiedra, depth);
            var f = ObraMeshes.Fuse(DartList<FusePart>.Of(new FusePart[]
            {
                new FusePart(Pieces.Pared, 0L, at(0.0, 0.0, 0.0), tint: 0.5),
                new FusePart(Pieces.Pared, 0L, at(3.0, 0.735, 0.0)),
                new FusePart(Pieces.ParedPiedra, 0L, at(0.0, 0.0, 2.0)),
                new FusePart(Pieces.PilarPiedra, depth, at(1.0, 0.0, 1.0)),
            }));
            // El pilar no lleva musgo (`PieceDef.stone`): va con lo demás.
            Comprobar.Expect(f.PlainNear.VertexCount, 2 * wall.VertexCount + post.VertexCount);
            Comprobar.Expect(f.PlainNear.TriangleCount, 2 * wall.TriangleCount + post.TriangleCount);
            Comprobar.Expect(f.StoneNear.VertexCount, stone.VertexCount);
            // Lejos: la simple, menos el pilar (su variante, que llega al suelo).
            Comprobar.Expect(f.PlainFar.VertexCount, 2 * PieceMeshes.Lod(Pieces.Pared).VertexCount + post.VertexCount);
            Comprobar.Expect(f.StoneFar.VertexCount, PieceMeshes.Lod(Pieces.ParedPiedra).VertexCount);
            // La segunda pared, corrida 3 u y un nivel arriba.
            long n = wall.VertexCount;
            float[] p = f.PlainNear.Positions;
            Comprobar.Expect((double)p[n * 3], Comprobar.CloseTo((double)wall.Positions[0] + 3L, 1e-5));
            Comprobar.Expect((double)p[n * 3 + 1], Comprobar.CloseTo((double)wall.Positions[1] + 0.735, 1e-5));
            // El tinte de la primera, en el color; el alfa (la marca) queda.
            Comprobar.Expect((double)f.PlainNear.Colors[0], Comprobar.CloseTo((double)wall.Colors[0] * 0.5, 1e-6));
            Comprobar.Expect((double)f.PlainNear.Colors[3], (double)wall.Colors[3]);
            // Los índices de la segunda corren detrás de los de la primera.
            Comprobar.Expect((long)f.PlainNear.Indices[wall.Indices.Length], (long)wall.Indices[0] + n);
        });
        Comprobar.Test("sin piedra no hay malla de piedra", () =>
        {
            var f = ObraMeshes.Fuse(DartList<FusePart>.Of(new FusePart[] { new FusePart(Pieces.Suelo, 0L, at(0.0, 0.0, 0.0)) }));
            Comprobar.Expect(f.StoneNear, Comprobar.IsNull);
            Comprobar.Expect(f.PlainNear, Comprobar.IsNotNull);
        });
        Comprobar.Test("en trozos de a lo más chunkVertices, sin partir piezas", () =>
        {
            var wall = PieceMeshes.Build(Pieces.ParedLadrillo);
            long n = D.DivInt((3 * ObraMeshes.ChunkVertices), wall.VertexCount);
            var f = ObraMeshes.Fuse(D.Build(new DartList<FusePart>(), l1_ =>
            {
                for (long k = 0; k < n; k++)
                {
                    l1_.Add(new FusePart(Pieces.ParedLadrillo, 0L, at(k * 0.7, 0.0, 0.0)));
                }
            }));
            Comprobar.Expect(f.Near.Length, Comprobar.GreaterThanOrEqualTo(3L));
            long total = 0;
            foreach ((MeshArraysOfMeshArrays Mesh, bool Stone) c in f.Near)
            {
                Comprobar.Expect(c.Mesh.VertexCount, Comprobar.LessThanOrEqualTo(ObraMeshes.ChunkVertices));
                Comprobar.Expect(D.Mod(c.Mesh.VertexCount, wall.VertexCount), 0L);
                total += c.Mesh.VertexCount;
            }
            Comprobar.Expect(total, n * wall.VertexCount);
        });
        Comprobar.Test("el empaque transferible devuelve lo mismo y su caja lo encierra", () =>
        {
            var f = ObraMeshes.Fuse(DartList<FusePart>.Of(new FusePart[]
            {
                new FusePart(Pieces.Pared, 0L, at(0.0, 0.0, 0.0)),
                new FusePart(Pieces.ParedPiedra, 0L, at(2.0, 0.735, 1.0)),
            }));
            var p = PackedObra.Of(f);
            Comprobar.Expect(p.Near.Length, f.Near.Length);
            for (long k = 0; k < f.Near.Length; k++)
            {
                var m = f.Near[k].Mesh;
                var c = p.Near[k];
                Comprobar.Expect(c.Stone, f.Near[k].Stone);
                (float[] Colors, ushort[] Indices, float[] Normals, float[] Positions, float[] Uvs) a = c.Open();
                Comprobar.Expect(a.Positions, m.Positions);
                Comprobar.Expect(a.Normals, m.Normals);
                Comprobar.Expect(a.Colors, m.Colors);
                Comprobar.Expect(a.Uvs, m.Uvs);
                Comprobar.Expect(a.Indices, m.Indices);
                for (long i = 0; i < m.VertexCount; i++)
                {
                    for (long j = 0; j < 3; j++)
                    {
                        double v = (double)m.Positions[i * 3 + j];
                        Comprobar.Expect(v, Comprobar.InInclusiveRange((double)c.Bounds[j], (double)c.Bounds[3 + j]));
                    }
                }
            }
        });
        Comprobar.Test("el hilo fijo hornea varias obras seguidas", async () =>
        {
            var w = ObraFuseWorker.Instance;
            var r = await DartFuture.Wait(D.Build(new DartList<Task<PackedObra>>(), l2_ =>
            {
                for (long k = 0; k < 3; k++)
                {
                    l2_.Add(w.Fuse(DartList<FusePart>.Of(new FusePart[] { new FusePart(Pieces.Pared, 0L, at(k * 1.0, 0.0, 0.0)) })));
                }
            }));
            long one = PieceMeshes.Build(Pieces.Pared).VertexCount;
            foreach (var o in r)
            {
                Comprobar.Expect(((PackedChunk)(object)o.Near.Single).VertexCount, one);
                Comprobar.Expect(o.Far, Comprobar.IsNotEmpty);
            }
        });
    }
}
