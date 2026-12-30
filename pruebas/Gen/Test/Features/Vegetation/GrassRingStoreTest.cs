// Traducido de test/features/vegetation/grass_ring_store_test.dart.
#nullable disable
namespace Worldloom.Test.Features.Vegetation;

public static partial class GrassRingStoreTestLib
{

    /// <summary>
    /// El almacén del anillo da lo mismo que armar todo de nuevo, como hacía el
    /// motor (`rendimiento.md` §4.10).
    /// </summary>
    public static void MainOf()
    {
        var rnd = new DartRandom(4L);
        Matrix4 random()
        {
            var m = Matrix4.Compose(Vector3.Create(rnd.NextDouble() * 100L, 600.0, rnd.NextDouble() * 100L), Quaternion.Random(rnd), Vector3.Create(0.6, 1.0, 0.6));
            // En algunas caras del planeta la tesela sale espejada.
            if (rnd.NextInt(3L) == 0)
            {
                m.ScaleByVector3(Vector3.Create(-1.0, 1.0, 1.0));
            }
            return m;
        }
        float[] tile()
        {
            return DartTyped.Float32ListFromList(D.Build(new DartList<double>(), l1_ =>
            {
                for (long i = 0; i < GrassTileDataLib.GrassTileFloats; i++)
                {
                    l1_.Add(rnd.NextDouble());
                }
            }));
        }
        var (cx, cy, cz) = GrassRingStore.BoxCenter;
        var (hx, hy, hz) = GrassRingStore.BoxHalf;
        var box = Aabb3.CenterAndHalfExtents(Vector3.Create(cx, cy, cz), Vector3.Create(hx, hy, hz));
        foreach (bool source in DartList<bool>.Of(new bool[] { false, true }))
        {
            Comprobar.Test($"poner, mover y quitar al azar (malla al revés: {D.S(source)})", () =>
            {
                var store = new GrassRingStore(sourceFlipped: source);
                var want = new DartMap<long, (float[], Matrix4)>();
                for (long step = 0; step < 6000; step++)
                {
                    long id = rnd.NextInt(900L);
                    var m = random();
                    (float[], Matrix4)? had = want.Get(id);
                    if (had is null)
                    {
                        float[] d = tile();
                        store.Add(id, d, D.Wide(m.Storage));
                        want[id] = (d, m);
                    }
                    else if (rnd.NextBool())
                    {
                        store.SetTransform(id, D.Wide(m.Storage));
                        want[id] = (had.Value.Item1, m);
                    }
                    else
                    {
                        store.Remove(id);
                        want.RemoveOrNull(id);
                    }
                }
                Comprobar.Expect(store.Ids.ToSet(), want.Keys.ToSet());
                Comprobar.Expect(store.Records.Length, want.Length * 32);
                Comprobar.Expect(store.Flipped.Length, want.Length);
                var planes = D.Build(new DartList<PlaneOfPlane>(), l2_ =>
                {
                    for (long i = 0; i < 6; i++)
                    {
                        l2_.Add(new PlaneOfPlane(default(PlaneOfPlane.CtorNormalconstant), D.Also(Vector3.Random(rnd), o3_ => { o3_.Sub(Vector3.All(0.5)); }), rnd.NextDouble() * 20L));
                    }
                });
                double[] flat = DartTyped.Float64ListFromList(D.Build(new DartList<double>(), l4_ =>
                {
                    foreach (var p in planes)
                    {
                        l4_.AddAll(D.Build(new DartList<double>(), l5_ =>
                        {
                            l5_.AddAll(D.Wide(p.Normal.Storage));
                            l5_.Add(p.Constant);
                        }));
                    }
                }));
                DartList<long> seen = new DartList<long>();
                store.Visible(flat, seen);
                for (long i = 0; i < store.Length; i++)
                {
                    var (d, m) = want.Get(store.Ids[i]).Value;
                    Comprobar.Expect(store.SlotOf(store.Ids[i]), i);
                    Comprobar.Expect(store.Records.Sublist(i * 32, i * 32 + 32), D.Build(new DartList<double>(), l6_ =>
                    {
                        l6_.AddAll(D.Wide(m.Storage));
                        l6_.Add((double)d[28]);
                        l6_.Add((double)d[29]);
                        l6_.Add((double)d[30]);
                        l6_.Add(1.0);
                        l6_.AddAll(D.Wide(d.Sublist(16L, 28L)));
                    }));
                    Comprobar.Expect((long)store.Flipped[i], (source != (m.Determinant() < 0L)) ? 1L : 0L);
                    var b = new Aabb3(default(Aabb3.CtorCopy), box);
                    b.Transform(m);
                    for (long k = 0; k < 3; k++)
                    {
                        Comprobar.Expect((double)store.Bounds[i * 6 + k], Comprobar.CloseTo(b.Min[k], 1e-3));
                        Comprobar.Expect((double)store.Bounds[i * 6 + 3 + k], Comprobar.CloseTo(b.Max[k], 1e-3));
                    }
                    bool @out = planes.Any((PlaneOfPlane p) => D.Build(new DartList<double>(), l7_ =>
                    {
                        foreach (double x in DartList<double>.Of(new double[] { b.Min.X, b.Max.X }))
                        {
                            foreach (double y in DartList<double>.Of(new double[] { b.Min.Y, b.Max.Y }))
                            {
                                foreach (double z in DartList<double>.Of(new double[] { b.Min.Z, b.Max.Z }))
                                {
                                    l7_.Add(p.DistanceToVector3(Vector3.Create(x, y, z)));
                                }
                            }
                        }
                    }).Reduce(System.Math.Max) < 0L);
                    Comprobar.Expect(seen.Contains(i), !@out);
                }
            });
        }
    }
}
