// Traducido de test/features/scenery/tree_geometry_test.dart.
#nullable disable
namespace Worldloom.Test.Features.Scenery;

public static partial class TreeGeometryTestLib
{

    /// <summary>Etapa 4 de la vegetación matemática (`scenery_v2.md` §26.4).</summary>
    public static void MainOf()
    {
        Comprobar.Group("árbol de hoja (§26.4)", () =>
        {
            for (long seedLoop = 1; seedLoop <= 4; seedLoop++)
            {
                long seed = seedLoop;
                Comprobar.Test($"semilla {seed}: entra en los topes y las partes cubren la malla", () =>
                {
                    var t = TreeGeometryLib.BuildTree(seed);
                    Comprobar.Expect(t.Lod0.Mesh.TriangleCount, Comprobar.LessThanOrEqualTo(TreeGeometryLib.TreeBudget.Lod0));
                    Comprobar.Expect(t.Lod1.Mesh.TriangleCount, Comprobar.LessThanOrEqualTo(TreeGeometryLib.TreeBudget.Lod1));
                    foreach (var lod in DartList<TreeLod>.Of(new TreeLod[] { t.Lod0, t.Lod1 }))
                    {
                        // Partes en orden, contiguas y sin huecos: la tala parte por
                        // rangos de índices.
                        Comprobar.Expect(lod.Parts.Map((System.Func<TreePart, string>)((TreePart p) => p.Name)), DartList<string>.Of(new string[] { "tocon", "tronco", "ramas", "raices", "copa" }));
                        long at = 0;
                        foreach (var p in lod.Parts)
                        {
                            Comprobar.Expect(p.Start, at);
                            at = p.End;
                        }
                        Comprobar.Expect(at, lod.Mesh.Indices.Length);
                        Comprobar.Expect(lod.Part("tocon").Triangles, Comprobar.GreaterThan(0L));
                        Comprobar.Expect(lod.Part("copa").Triangles, Comprobar.GreaterThan(D.DivInt(lod.Mesh.TriangleCount, 2)));
                    }
                });
            }
            Comprobar.Test("misma semilla, misma malla", () =>
            {
                Comprobar.Expect(TreeGeometryLib.BuildTree(3L).Lod0.Mesh.Positions, TreeGeometryLib.BuildTree(3L).Lod0.Mesh.Positions);
            });
        });
        Comprobar.Group("árbol con copa de planos (§26.5)", () =>
        {
            var atlas = LeafAtlasLib.BuildClumpAtlas(LeafKind.Oak, size: 256L);
            for (long seedLoop = 1; seedLoop <= 3; seedLoop++)
            {
                long seed = seedLoop;
                Comprobar.Test($"semilla {seed}: topes, planos de outlineSides−2 triángulos y UV dentro del atlas", () =>
                {
                    var t = TreeGeometryLib.BuildCardTree(seed, atlas);
                    Comprobar.Expect(t.Lod0.Faces, Comprobar.LessThanOrEqualTo(TreeGeometryLib.TreeBudget.Lod0));
                    Comprobar.Expect(t.Lod1.Faces, Comprobar.LessThanOrEqualTo(TreeGeometryLib.TreeBudget.Lod1));
                    // Ramitas (§3.12): solo en el LOD0, con su tope.
                    Comprobar.Expect(t.Lod0.TwigFaces, Comprobar.InInclusiveRange(1L, TreeGeometryLib.MaxTwigFaces));
                    Comprobar.Expect(t.Lod1.TwigFaces, 0L);
                    var copa0 = t.Lod0.Part("copa");
                    var copa1 = t.Lod1.Part("copa");
                    // Cada plano: sus caras y las de atrás.
                    const long per = 8;
                    Comprobar.Expect(t.Lod0.Twins * 2, copa0.Triangles);
                    Comprobar.Expect(D.Mod(copa0.Triangles, per), 0L);
                    Comprobar.Expect(D.DivInt(copa0.Triangles, per), Comprobar.InInclusiveRange(40L, 120L));
                    Comprobar.Expect(D.DivInt(copa1.Triangles, per), Comprobar.LessThan(D.DivInt(copa0.Triangles, per)));
                    // Las matas miran a la cámara (§3.10 de vegetacion_matematica.md):
                    // cada una en su centro, y abierta hacia cualquier vista queda de
                    // frente a ella.
                    var m = t.Lod0.Mesh;
                    float[] uv = m.Uvs;
                    Vector3 at(MeshArraysOfMeshArrays mm, long v)
                    {
                        return Vector3.Create((double)mm.Positions[v * 3], (double)mm.Positions[v * 3 + 1], (double)mm.Positions[v * 3 + 2]);
                    }
                    foreach (var view in DartList<Vector3>.Of(new Vector3[] { Vector3.Create(1.0, 0.2, 0.3), Vector3.Create(-0.4, 0.1, -1.0) }))
                    {
                        view.Normalize();
                        var open = LeafAtlasLib.ExpandBillboards(m, view, atlas.Tiles);
                        for (long i = copa0.Start; i < copa0.End; i += 3L)
                        {
                            var ix = D.Build(new DartList<long>(), l1_ =>
                            {
                                for (long k = 0; k < 3; k++)
                                {
                                    l1_.Add((long)m.Indices[i + k]);
                                }
                            });
                            Comprobar.Expect(at(m, ix[0]).DistanceTo(at(m, ix[1])), Comprobar.LessThan(1e-5));
                            var fn = (at(open, ix[1]) - at(open, ix[0])).Cross(at(open, ix[2]) - at(open, ix[0]));
                            if (fn.Length2 < 1e-12)
                            {
                                continue;
                            }
                            Comprobar.Expect(System.Math.Abs(fn.Normalized().Dot(view)), Comprobar.GreaterThan(0.999));
                            foreach (long v in ix)
                            {
                                Comprobar.Expect(LeafAtlasLib.CardAtlasCoord((double)uv[v * 2]), Comprobar.InInclusiveRange(0.0, 1.0));
                                Comprobar.Expect(LeafAtlasLib.CardAtlasCoord((double)uv[v * 2 + 1]), Comprobar.InInclusiveRange(0.0, 1.0));
                            }
                        }
                    }
                    // Las hojas sueltas (§3.9): la parte entera es la normal del plano
                    // (la del triángulo, salvo el redondeo de 64 pasos).
                    var hojas = t.Lod0.Part("hojas");
                    for (long i = hojas.Start; i < hojas.End; i += 3L)
                    {
                        var ix = D.Build(new DartList<long>(), l2_ =>
                        {
                            for (long k = 0; k < 3; k++)
                            {
                                l2_.Add((long)m.Indices[i + k]);
                            }
                        });
                        var fn = (at(m, ix[1]) - at(m, ix[0])).Cross(at(m, ix[2]) - at(m, ix[0]));
                        if (fn.Length2 < 1e-12)
                        {
                            continue;
                        }
                        foreach (long v in ix)
                        {
                            Comprobar.Expect(System.Math.Abs(LeafAtlasLib.UnpackCardNormal((double)uv[v * 2], (double)uv[v * 2 + 1]).Dot(fn.Normalized())), Comprobar.GreaterThan(0.98));
                        }
                    }
                });
            }
        });
    }
}
