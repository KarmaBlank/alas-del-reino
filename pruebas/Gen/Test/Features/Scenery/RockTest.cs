// Traducido de test/features/scenery/rock_test.dart.
#nullable disable
namespace Worldloom.Test.Features.Scenery;

public static partial class RockTestLib
{

    /// <summary>Piedras de la escenografía v2 (`docs/specs/scenery_v2.md`).</summary>
    public static void MainOf()
    {
        var config = new PlanetConfig(seed: 42L);
        var variants = RockVariantsLib.BuildRockVariants(config.Seed);
        Comprobar.Group("variantes", () =>
        {
            Comprobar.Test("hay 4 y la misma semilla da las mismas", () =>
            {
                Comprobar.Expect(variants, Comprobar.HasLength(RockVariantsLib.RockVariantCount));
                var again = RockVariantsLib.BuildRockVariants(config.Seed);
                for (long v = 0; v < RockVariantsLib.RockVariantCount; v++)
                {
                    Comprobar.Expect(again[v].Lod0.Positions, variants[v].Lod0.Positions);
                }
                var other = RockVariantsLib.BuildRockVariants(7L);
                Comprobar.Expect(other[0].Lod0.Positions, Comprobar.IsNot(variants[0].Lod0.Positions));
            });
            Comprobar.Test("redonda con facetas (§24.4): ≤ 220 triángulos", () =>
            {
                foreach (var v in variants)
                {
                    Comprobar.Expect(v.Lod0.TriangleCount, Comprobar.InInclusiveRange(40L, 220L));
                    // Los dos niveles son la misma malla (el fundido no cambia nada).
                    Comprobar.Expect(D.Identical(v.Lod1, v.Lod0), Comprobar.IsTrue);
                }
            });
            // Aristas por posición (cada cara trae sus propios vértices).
            string key(Vector3 a, Vector3 b)
            {
                string k(Vector3 p)
                {
                    return ($"{D.Round((p.X * 1e4))}," + $"{D.Round((p.Y * 1e4))},{D.Round((p.Z * 1e4))}");
                }
                var ka = k(a);
                var kb = k(b);
                return (string.CompareOrdinal(ka, kb) < 0) ? $"{ka}|{kb}" : $"{kb}|{ka}";
            }
            Comprobar.Test("mallas cerradas: cada arista la comparten dos caras", () =>
            {
                foreach (var v in variants)
                {
                    var m = v.Lod0;
                    Vector3 at(long i)
                    {
                        return Vector3.Create((double)m.Positions[i * 3], (double)m.Positions[i * 3 + 1], (double)m.Positions[i * 3 + 2]);
                    }
                    // Por cara (abanico): sus aristas de borde.
                    var edges = new DartMap<string, long>();
                    for (long t = 0; t < m.Indices.Length; t += 3L)
                    {
                        for (long e = 0; e < 3; e++)
                        {
                            var k = key(at((long)m.Indices[t + e]), at((long)m.Indices[t + (D.Mod((e + 1), 3))]));
                            edges[k] = (edges.Get(k) ?? 0) + 1;
                        }
                    }
                    // En una malla cerrada de triángulos cada arista sale 2 veces
                    // (las diagonales del abanico, dentro de la cara, también).
                    Comprobar.Expect(edges.Values.Every((long n) => n == 2), Comprobar.IsTrue);
                }
            });
            Comprobar.Test("las caras miran hacia afuera y son planas (facetas netas)", () =>
            {
                foreach (var v in variants)
                {
                    var m = v.Lod0;
                    Vector3 at(long i)
                    {
                        return Vector3.Create((double)m.Positions[i * 3], (double)m.Positions[i * 3 + 1], (double)m.Positions[i * 3 + 2]);
                    }
                    Vector3 normal(long i)
                    {
                        return Vector3.Create((double)m.Normals[i * 3], (double)m.Normals[i * 3 + 1], (double)m.Normals[i * 3 + 2]);
                    }
                    // Centro del sólido: dentro de un convexo, toda cara le da la
                    // espalda.
                    var c = new Vector3(default(Vector3.CtorZero));
                    for (long i = 0; i < m.VertexCount; i++)
                    {
                        c.Add(at(i));
                    }
                    c.Scale((double)1 / m.VertexCount);
                    for (long t = 0; t < m.Indices.Length; t += 3L)
                    {
                        long a = (long)m.Indices[t];
                        long b = (long)m.Indices[t + 1];
                        long cc = (long)m.Indices[t + 2];
                        var fn = (at(b) - at(a)).Cross(at(cc) - at(a));
                        Comprobar.Expect(fn.Dot(normal(a)), Comprobar.GreaterThan(0L));
                        Comprobar.Expect(normal(a).Dot(at(a) - c), Comprobar.GreaterThan(0L));
                        // §24.4: bordes suaves. La normal de cada vértice se abre hacia
                        // la redondez, pero sigue cerca de la de su cara (la faceta se
                        // ve): menos de ~50°.
                        var face = fn.Normalized();
                        foreach (long i in DartList<long>.Of(new long[] { a, b, cc }))
                        {
                            Comprobar.Expect(normal(i).Dot(face), Comprobar.GreaterThan(0.64));
                        }
                    }
                }
            });
            Comprobar.Test("se asienta: la base bajo el suelo y la cima a su alto", () =>
            {
                for (long v = 0; v < RockVariantsLib.RockVariantCount; v++)
                {
                    float[] p = variants[v].Lod0.Positions;
                    double lo = DartDouble.Infinity;
                    double hi = -DartDouble.Infinity;
                    for (long i = 1; i < p.Length; i += 3L)
                    {
                        lo = System.Math.Min(lo, (double)p[i]);
                        hi = System.Math.Max(hi, (double)p[i]);
                    }
                    Comprobar.Expect(lo, Comprobar.LessThan(0L));
                    Comprobar.Expect(hi, Comprobar.GreaterThan(0L));
                    double h = RockVariantsLib.RockVariantHeight(config.Seed, v);
                    Comprobar.Expect(h, Comprobar.CloseTo(variants[v].Height, 1e-9));
                    Comprobar.Expect(hi, Comprobar.LessThan(h * 1.15));
                    Comprobar.Expect(hi, Comprobar.GreaterThan(h * 0.6));
                }
            });
            Comprobar.Test("las losas son más bajas que las redondeadas", () =>
            {
                double tall(long v)
                {
                    return variants[v].Height;
                }
                double slabs = RockVariantsLib.SlabVariants.Map(tall).Reduce(System.Math.Max);
                double round = RockVariantsLib.RoundRockVariants.Map(tall).Reduce(System.Math.Min);
                Comprobar.Expect(slabs, Comprobar.LessThan(round));
            });
        });
        Comprobar.Group("fundido (§4)", () =>
        {
            double cov(long lod, double d, double age = 1000000000.0, bool big = false)
            {
                return SceneryFade.RockCoverage(lod: lod, distance: d, outStart: big ? SceneryFade.BigRockOutStart : SceneryFade.SmallRockOutStart, outEnd: big ? SceneryFade.BigRockOutEnd : SceneryFade.SmallRockOutEnd, age: age);
            }
            Comprobar.Test("entre LOD0 y LOD1 nunca hay hueco ni doble", () =>
            {
                for (double d = 0.0; d <= 60L; d += 0.25)
                {
                    double c0 = cov(0L, d);
                    double c1 = cov(1L, d);
                    Comprobar.Expect(SceneryFade.Visible(c0) + SceneryFade.Visible(c1), Comprobar.CloseTo(1L, 1e-9), reason: $"a {D.S(d)} u");
                    // Patrones complementarios: uno positivo y el otro negativo.
                    if (c0 > 0L && c0 < 1L)
                    {
                        Comprobar.Expect(c1, Comprobar.LessThan(0L));
                    }
                }
            });
            Comprobar.Test("cerca, solo el detalle; pasada la banda, solo el simple", () =>
            {
                Comprobar.Expect(cov(0L, 10.0), 1L);
                Comprobar.Expect(SceneryFade.Visible(cov(1L, 10.0)), 0L);
                Comprobar.Expect(cov(0L, 40.0), 0L);
                Comprobar.Expect(cov(1L, 40.0), 1L);
            });
            Comprobar.Test("las chicas se van antes que los peñones, de a poco", () =>
            {
                Comprobar.Expect(cov(1L, 110.0), Comprobar.CloseTo(0.5, 1e-9));
                Comprobar.Expect(cov(1L, 130.0), 0L);
                Comprobar.Expect(cov(1L, 130.0, big: true), 1L);
                Comprobar.Expect(cov(1L, 520.0, big: true), Comprobar.CloseTo(0.5, 1e-9));
                Comprobar.Expect(cov(1L, 600.0, big: true), 0L);
            });
            Comprobar.Test("lo que aparece entra con fundido", () =>
            {
                Comprobar.Expect(cov(1L, 50.0, age: 0.0), 0L);
                Comprobar.Expect(cov(1L, 50.0, age: 0.25), Comprobar.CloseTo(0.5, 1e-9));
                Comprobar.Expect(cov(1L, 50.0, age: 0.5), 1L);
            });
        });
        Comprobar.Group("reparto", () =>
        {
            var sampler = new TerrainSampler(config);
            long level = config.MaxLevel - 2;
            PatchKey find(System.Func<Biome, bool> wanted)
            {
                var rng = new DartRandom(3L);
                long n = D.Shl(1L, level);
                while (true)
                {
                    var k = new PatchKey(rng.NextInt(6L), level, rng.NextInt(n), rng.NextInt(n));
                    var d = k.CenterDirection;
                    if (wanted(sampler.Sample(d.X, d.Y, d.Z).Biome))
                    {
                        return k;
                    }
                }
            }
            Comprobar.Test("las colinas tienen piedras; cerca y lejos, las mismas", () =>
            {
                var k = find((Biome b) => b == Biome.Hills);
                var near = SceneryPlacementLib.PlaceScenery(sampler, k, near: true);
                var far = SceneryPlacementLib.PlaceScenery(sampler, k, near: false);
                Comprobar.Expect(near.RockCount, Comprobar.GreaterThan(5L));
                Comprobar.Expect(far.Rocks, near.Rocks);
                Comprobar.Expect(SceneryPlacementLib.PlaceScenery(sampler, k, near: true).Rocks, near.Rocks);
            });
            Comprobar.Test("cada piedra: matriz sin espejar, sobre la tierra, datos válidos", () =>
            {
                var k = find((Biome b) => b == Biome.Hills);
                float[] r = SceneryPlacementLib.PlaceScenery(sampler, k, near: false).Rocks;
                for (long off = 0; off < r.Length; off += SceneryRecordsLib.RecordStride)
                {
                    var m = Matrix4.FromList(D.Wide(r.Sublist(off, off + 16)));
                    Comprobar.Expect(m.Determinant(), Comprobar.GreaterThan(0L));
                    var origin = Vector3.Create((double)r[off + 12], (double)r[off + 13], (double)r[off + 14]);
                    Comprobar.Expect(origin.Length, Comprobar.GreaterThan(config.Radius));
                    long v = SceneryRecordsLib.PrototypeOf(r, off);
                    Comprobar.Expect(v, Comprobar.InInclusiveRange(0L, RockVariantsLib.RockVariantCount - 1));
                    // Fundido de salida en orden; musgo entre 0 y 1, o la marca del
                    // pasto encima (1 + k, `scenery_v2.md` §20.7).
                    Comprobar.Expect((double)r[off + 18], Comprobar.GreaterThan((double)r[off + 17]));
                    double moss = (double)r[off + 23];
                    if (moss > 1.1)
                    {
                        Comprobar.Expect(moss, Comprobar.CloseTo(RockInstancesLib.GrassCapAmount, 1e-6));
                    }
                    else
                    {
                        Comprobar.Expect(moss, Comprobar.InInclusiveRange(0L, 1.1));
                    }
                    // Los peñones (anchos) llegan más lejos.
                    double width = Vector3.Create((double)r[off], (double)r[off + 1], (double)r[off + 2]).Length;
                    Comprobar.Expect((double)r[off + 18], (width >= SceneryFade.BigRockWidth) ? SceneryFade.BigRockOutEnd : SceneryFade.SmallRockOutEnd);
                }
            });
            // §20.6: el choque es el poliedro exacto de la malla (antes un
            // elipsoide que en la base de las losas dejaba ~0,6 u afuera).
            Comprobar.Test("el choque cubre toda la malla y nada más", () =>
            {
                var k = find((Biome b) => b == Biome.Hills);
                var patch = SceneryPlacementLib.PlaceScenery(sampler, k, near: true);
                var hulls = RockVariantsLib.BuildRockHulls(config.Seed);
                DartList<Obstacle> solids = new DartList<Obstacle>();
                float[] o = patch.Obstacles;
                for (long i = 0; i + Obstacle.Stride <= o.Length; i += Obstacle.Stride)
                {
                    var ob = new Obstacle(Vector3.Create((double)o[i], (double)o[i + 1], (double)o[i + 2]), Vector3.Create((double)o[i + 3], (double)o[i + 4], (double)o[i + 5]), (double)o[i + 6], halfLength: (double)o[i + 7], squash: (double)o[i + 8]);
                    if (ob.IsRock)
                    {
                        solids.Add(ob);
                    }
                }
                Comprobar.Expect(solids, Comprobar.HasLength(patch.RockCount));
                float[] r = patch.Rocks;
                for (long n = 0; n < solids.Length; n++)
                {
                    long off = n * SceneryRecordsLib.RecordStride;
                    var ob = solids[n];
                    long v = SceneryRecordsLib.PrototypeOf(r, off);
                    Comprobar.Expect(RockHull.VariantOf(ob.Squash), v);
                    var m = Matrix4.FromList(D.Wide(r.Sublist(off, off + 16)));
                    float[] pos = variants[v].Lod0.Positions;
                    float[] nor = variants[v].Lod0.Normals;
                    double width = Vector3.Create((double)r[off], (double)r[off + 1], (double)r[off + 2]).Length;
                    for (long q = 0; q < pos.Length; q += 3L)
                    {
                        var local = Vector3.Create((double)pos[q], (double)pos[q + 1], (double)pos[q + 2]);
                        var world = m.Transformed3(local);
                        // Cada vértice (cada punta de una losa larga) está dentro.
                        Comprobar.Expect(ob.Push(world, 0.01, hulls), Comprobar.IsNotNull, reason: $"vértice {q} de la piedra {n} (variante {v})");
                        // Un poco afuera del centro de su cara, ya no toca.
                        if ((D.Mod(q, 9)) == 0)
                        {
                            var face = Vector3.Create((double)nor[q], (double)nor[q + 1], (double)nor[q + 2]);
                            var @out = m.Transformed3(local) + ((D.Also(m.GetRotation().Transformed(face), o1_ => { o1_.Normalize(); })) * (0.03 * width + 0.02));
                            var p = ob.Push(@out, 0.01, hulls);
                            if (p is not null)
                            {
                                Comprobar.Expect(p.Length, Comprobar.LessThan(0.03 * width + 0.02));
                            }
                        }
                    }
                    // Una esfera dentro sale del todo con su empuje.
                    var inside = m.Transformed3(Vector3.Create(0.0, 0.1, 0.0));
                    var push = ob.Push(inside, 0.15, hulls);
                    var again = ob.Push(inside + (push * 1.001), 0.15, hulls);
                    Comprobar.Expect((again is null) || again.Length < 1e-3, Comprobar.IsTrue);
                }
            });
            Comprobar.Test("una losa enorme e inclinada (la de la captura) también", () =>
            {
                var hulls = RockVariantsLib.BuildRockHulls(config.Seed);
                var up = Vector3.Create(0.3, 1.0, -0.2);
                up.Normalize();
                for (long v = 0; v < RockVariantsLib.RockVariantCount; v++)
                {
                    const double width = 3.5;
                    const double yaw = 2.3;
                    var ob = Obstacle.Rock(Vector3.Create(5.0, 2.0, 1.0), up, width, v, yaw);
                    var x = RockHull.SideAxis(up, yaw);
                    var z = x.Cross(up);
                    float[] pos = variants[v].Lod0.Positions;
                    double far = 0.0;
                    for (long q = 0; q < pos.Length; q += 3L)
                    {
                        var w = Vector3.Create(5.0, 2.0, 1.0) + (((x * (double)pos[q]) + (up * (double)pos[q + 1]) + (z * (double)pos[q + 2])) * width);
                        Comprobar.Expect(ob.Push(w, 0.01, hulls), Comprobar.IsNotNull);
                        far = System.Math.Max(far, w.DistanceTo(Vector3.Create(5.0, 2.0, 1.0)));
                    }
                    // Lo descarta rápido solo más allá de su punta más lejana.
                    Comprobar.Expect(far, Comprobar.LessThan(width * (1L + RockHull.ReachBeyondWidth)));
                }
            });
            Comprobar.Test("nada bajo el agua", () =>
            {
                var k = find((Biome b) => b == Biome.DeepSea);
                Comprobar.Expect(SceneryPlacementLib.PlaceScenery(sampler, k, near: true).RockCount, 0L);
            });
        });
    }
}
