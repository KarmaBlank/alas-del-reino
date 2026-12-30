// Traducido de test/features/villages/far_town_test.dart.
#nullable disable
namespace Worldloom.Test.Features.Villages;
using Pieces = global::Worldloom.Features.Building.Domain.Pieces;

public static partial class FarTownTestLib
{

    /// <summary>
    /// `rendimiento.md` §10.8: la aldea lejana en una malla pinta lo mismo que
    /// sus casas de a una.
    /// </summary>
    public static void MainOf()
    {
        Matrix4 frame(double lat, double lon)
        {
            var up = Vector3.Create(System.Math.Cos(lat) * System.Math.Cos(lon), System.Math.Sin(lat), System.Math.Cos(lat) * System.Math.Sin(lon));
            var east = Vector3.Create(0.0, 1.0, 0.0).Cross(up);
            east.Normalize();
            var north = east.Cross(up);
            var at = up * 12500.0;
            return Matrix4.Create(east.X, east.Y, east.Z, 0.0, up.X, up.Y, up.Z, 0.0, north.X, north.Y, north.Z, 0.0, at.X, at.Y, at.Z, 1.0);
        }
        DartList<FusePart> house(long i)
        {
            return D.Build(new DartList<FusePart>(), l1_ =>
            {
                foreach (var it2_ in DartList<string>.Of(new string[] { Pieces.Pared, Pieces.ParedPiedra, Pieces.TechoTejas, Pieces.Suelo }).Indexed)
                {
                    long k = it2_.Item1;
                    var t = it2_.Item2;
                    l1_.Add(new FusePart(t, 0L, (D.Also(Matrix4.Identity(), o3_ => { o3_.SetTranslationRaw(k * 1.0, k * 0.3 - 0.2, i * 0.5); })).Storage, tint: 0.94 + i * 0.03));
                }
            });
        }
        Comprobar.Test("cada vértice cae donde lo pone su casa y lleva su altura", () =>
        {
            var frames = D.Build(new DartList<Matrix4>(), l4_ =>
            {
                for (long i = 0; i < 4; i++)
                {
                    l4_.Add(frame(0.4 + i * 0.002, i * 0.003));
                }
            });
            var far = D.Build(new DartList<DartList<(MeshArraysOfMeshArrays Mesh, bool Stone)>>(), l5_ =>
            {
                for (long i = 0; i < 4; i++)
                {
                    l5_.Add(ObraMeshes.Fuse(house(i)).Far);
                }
            });
            var town = ObraMeshes.JoinTown(D.Build(new DartList<(DartList<(MeshArraysOfMeshArrays Mesh, bool Stone)> Far, float[] ToTown)>(), l6_ =>
            {
                for (long i = 0; i < 4; i++)
                {
                    l6_.Add((Far: far[i], ToTown: FolkRecordsLib.HouseToTown(frames[0], frames[i])));
                }
            }));
            foreach (bool stone in DartList<bool>.Of(new bool[] { true, false }))
            {
                var one = ((MeshArraysOfMeshArrays)(object)D.Build(new DartList<MeshArraysOfMeshArrays>(), l7_ =>
                {
                    foreach ((MeshArraysOfMeshArrays Mesh, bool Stone) c in town)
                    {
                        if (c.Stone == stone)
                        {
                            l7_.Add(c.Mesh);
                        }
                    }
                }).Single);
                long v = 0;
                long n = 0;
                long wrong = 0;
                double off = 0.0;
                double turned = 0.0;
                for (long i = 0; i < 4; i++)
                {
                    foreach ((MeshArraysOfMeshArrays Mesh, bool Stone) c in far[i].Where(((MeshArraysOfMeshArrays Mesh, bool Stone) c2) => c2.Stone == stone))
                    {
                        var m = c.Mesh;
                        for (long k = 0; k < m.VertexCount; k++, v++)
                        {
                            Vector3 at(Matrix4 f, DartList<double> p, long j)
                            {
                                return f.Transformed3(Vector3.Create(p[j * 3], p[j * 3 + 1], p[j * 3 + 2]));
                            }
                            off = System.Math.Max(off, at(frames[0], D.Wide(one.Positions), v).DistanceTo(at(frames[i], D.Wide(m.Positions), k)));
                            Vector3 dir(Matrix4 f, DartList<double> p, long j)
                            {
                                return D.As<Vector3>(f.GetRotation() * Vector3.Create(p[j * 3], p[j * 3 + 1], p[j * 3 + 2]));
                            }
                            turned = System.Math.Max(turned, dir(frames[0], D.Wide(one.Normals), v).DistanceTo(dir(frames[i], D.Wide(m.Normals), k)));
                            if ((double)one.Uvs[v * 2] != System.Math.Max((double)0L, (double)m.Positions[k * 3 + 1]))
                            {
                                wrong++;
                            }
                            for (long a = 0; a < 4; a++)
                            {
                                if ((double)one.Colors[v * 4 + a] != (double)m.Colors[k * 4 + a])
                                {
                                    wrong++;
                                }
                            }
                        }
                        n += m.Indices.Length;
                    }
                }
                Comprobar.Expect(off, Comprobar.LessThan(0.005));
                Comprobar.Expect(turned, Comprobar.LessThan(1e-4));
                Comprobar.Expect(wrong, 0L);
                Comprobar.Expect(one.VertexCount, v);
                Comprobar.Expect(one.Indices.Length, n);
            }
        });
        Comprobar.Test("ninguna pieza simple usa la UV (marca de hoja)", () =>
        {
            foreach (var p in Pieces.All)
            {
                var m = PieceMeshes.Lod(p.Id);
                Comprobar.Expect(D.Build(new DartList<double>(), l8_ =>
                {
                    for (long k = 3; k < m.Colors.Length; k += 4L)
                    {
                        l8_.Add((double)m.Colors[k]);
                    }
                }).Any((double a) => a > 0.8 && a < 0.97), Comprobar.IsFalse, reason: p.Id);
            }
        });
        Comprobar.Test("el hilo guarda las casas y trae la aldea", async () =>
        {
            var w = ObraFuseWorker.Instance;
            var frames = DartList<Matrix4>.Of(new Matrix4[] { frame(0.4, 0.0), frame(0.402, 0.003) });
            for (long i = 0; i < 2; i++)
            {
                await w.Fuse(house(i), house: (9L, i));
            }
            var town = await w.FuseTown(9L, D.Build(new DartMap<long, float[]>(), l9_ =>
            {
                for (long i = 0; i < 2; i++)
                {
                    l9_[i] = FolkRecordsLib.HouseToTown(frames[0], frames[i]);
                }
            }));
            Comprobar.Expect(town.Near, Comprobar.IsEmpty);
            Comprobar.Expect(town.Far.Length, 2L);
            w.ForgetTown(9L);
            // Sin sus casas no hay aldea: avisa y el hilo sigue.
            await Comprobar.ExpectLater(w.FuseTown(9L, new DartMap<long, float[]>()), Comprobar.ThrowsStateError);
        });
    }
}
