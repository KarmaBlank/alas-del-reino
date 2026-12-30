// Traducido de test/features/digging/picar_test.dart.
#nullable disable
namespace Worldloom.Test.Features.Digging;

public static partial class PicarTestLib
{
    public const double _r = 12500.0;

    /// <summary>Un punto del suelo plano de radio [_r] en la dirección (x, y, z).</summary>
    public static Vector3 _surface(double x, double y, double z)
    {
        return Vector3.Create(x, y, z).Normalized() * PicarTestLib._r;
    }

    /// <summary>Puntos de muestra alrededor de [c] (en una caja de ±0,8 u).</summary>
    public static DartList<Vector3> _samples(Vector3 c)
    {
        var rnd = new DartRandom(7L);
        return D.Build(new DartList<Vector3>(), l1_ =>
        {
            for (long k = 0; k < 200; k++)
            {
                l1_.Add(c + (Vector3.Create(rnd.NextDouble() - 0.5, rnd.NextDouble() - 0.5, rnd.NextDouble() - 0.5) * 1.6));
            }
        });
    }

    public static double _f(Vector3 p, IEnumerable<DigOp> ops)
    {
        return DigOps.DensityWith(PicarTestLib._r, p.X, p.Y, p.Z, ops);
    }

    public static void MainOf()
    {
        Comprobar.Group("Rejilla (picar.md §2)", () =>
        {
            Comprobar.Test("claves de columna, cubito y trozo van y vuelven", () =>
            {
                foreach (var it2_ in DartList<(long, long, long)>.Of(new (long, long, long)[]
                {
                    (0L, 0L, 0L),
                    (3L, 12345L, 99999L),
                    (5L, 131071L, 7L),
                }))
                {
                    long face = it2_.Item1;
                    long i = it2_.Item2;
                    long j = it2_.Item3;
                    long c = VoxelGrid.ColumnKey(face, i, j);
                    Comprobar.Expect(VoxelGrid.FaceOfColumn(c), face);
                    Comprobar.Expect(VoxelGrid.IOf(c), i);
                    Comprobar.Expect(VoxelGrid.JOf(c), j);
                    foreach (long l in DartList<long>.Of(new long[] { -1024L, -3L, 0L, 200L, 3071L }))
                    {
                        long cell = VoxelGrid.CellKey(c, l);
                        Comprobar.Expect(VoxelGrid.ColumnOf(cell), c);
                        Comprobar.Expect(VoxelGrid.LayerOf(cell), l);
                    }
                    long k = VoxelGrid.ChunkOfColumn(c);
                    Comprobar.Expect(VoxelGrid.FaceOfChunk(k), face);
                    Comprobar.Expect(VoxelGrid.CiOf(k), D.DivInt(i, VoxelGrid.Chunk));
                    Comprobar.Expect(VoxelGrid.CjOf(k), D.DivInt(j, VoxelGrid.Chunk));
                }
            });
            Comprobar.Test("la dirección de una columna vuelve a la misma columna", () =>
            {
                foreach (var it3_ in DartList<(long, long, long)>.Of(new (long, long, long)[]
                {
                    (0L, 65536L, 65536L),
                    (1L, 10L, 131000L),
                    (4L, 70000L, 3000L),
                    (5L, 131071L, 0L),
                }))
                {
                    long face = it3_.Item1;
                    long i = it3_.Item2;
                    long j = it3_.Item3;
                    long c = VoxelGrid.ColumnKey(face, i, j);
                    Comprobar.Expect(VoxelGrid.ColumnAt(VoxelGrid.ColumnDirection(c)), c);
                }
            });
            Comprobar.Test("capas: la natural de arriba contiene el suelo", () =>
            {
                const double r = 12500.0;
                long top = VoxelGrid.NaturalTop(r, r + 3.07);
                Comprobar.Expect(VoxelGrid.LayerBottom(r, top), Comprobar.LessThanOrEqualTo(r + 3.07));
                Comprobar.Expect(VoxelGrid.LayerBottom(r, top + 1), Comprobar.GreaterThan(r + 3.07));
                Comprobar.Expect(VoxelGrid.LayerAt(r, r + 3.07), top);
            });
            Comprobar.Test("los trozos de alrededor solo cruzan el borde si hace falta", () =>
            {
                long c = VoxelGrid.ColumnKey(2L, 1000L * 16L + 8L, 500L * 16L + 8L);
                Comprobar.Expect(VoxelGrid.ChunksAround(c, 4L), Comprobar.HasLength(1L));
                Comprobar.Expect(VoxelGrid.ChunksAround(c, 12L), Comprobar.HasLength(9L));
                Comprobar.Expect(VoxelGrid.ChunksAround(c, 12L), Comprobar.Contains(VoxelGrid.ChunkOfColumn(c)));
            });
        });
        Comprobar.Group("Materiales (picar.md §3)", () =>
        {
            Comprobar.Test("perfil de la pradera: pasto, tierra y piedra", () =>
            {
                Comprobar.Expect(DigRules.Natural(Biome.Meadow, 0L), DigMaterial.Sod);
                Comprobar.Expect(DigRules.Natural(Biome.Meadow, 3L), DigMaterial.Soil);
                Comprobar.Expect(DigRules.Natural(Biome.Meadow, 9L), DigMaterial.Stone);
                Comprobar.Expect(DigRules.Natural(Biome.Beach, 2L), DigMaterial.Sand);
                Comprobar.Expect(DigRules.Natural(Biome.Snow, 0L), DigMaterial.Snow);
                Comprobar.Expect(DigRules.Natural(Biome.Swamp, 1L), DigMaterial.Mud);
                Comprobar.Expect(DigRules.Natural(Biome.Cliffs, 0L), DigMaterial.Stone);
            });
            Comprobar.Test("la piedra aguanta 3 golpes y da piedra", () =>
            {
                Comprobar.Expect(DigRules.Hits(DigMaterial.Stone), 3L);
                Comprobar.Expect(DigRules.Hits(DigMaterial.Soil), 1L);
                Comprobar.Expect(DigRules.YieldOf(DigMaterial.Stone), Items.Piedra);
                Comprobar.Expect(DigRules.YieldOf(DigMaterial.Sod), DigItems.Tierra);
                Comprobar.Expect(DigRules.YieldOf(DigMaterial.Air), Comprobar.IsNull);
            });
            Comprobar.Test("lo que da cada material se puede volver a poner", () =>
            {
                // Las menas (§14) no se ponen: sus objetos se funden o van a la
                // obra (`estaciones.md` §2).
                var ores = DartSet<DigMaterial>.Of(new DigMaterial[] { DigMaterial.Copper, DigMaterial.Iron, DigMaterial.Crystal, DigMaterial.Coal });
                foreach (var m in DigMaterial.Values)
                {
                    var item = DigRules.YieldOf(m);
                    if ((item is null) || ores.Contains(m))
                    {
                        continue;
                    }
                    Comprobar.Expect(DigItems.IsBlock(item), Comprobar.IsTrue, reason: item);
                    Comprobar.Expect(Items.IsKnown(item), Comprobar.IsTrue, reason: item);
                }
            });
            Comprobar.Test("el pico existe y se craftea", () =>
            {
                Comprobar.Expect(Items.Of(DigItems.Pico).Kind, ItemKind.Tool);
                Comprobar.Expect(Items.Reserved, Comprobar.IsNot(Comprobar.Contains(DigItems.Pico)));
                Comprobar.Expect(Recipes.ById(DigItems.Pico), Comprobar.IsNotNull);
            });
        });
        Comprobar.Group("Densidad (picar.md §2)", () =>
        {
            var c = PicarTestLib._surface(0.3, 1.0, 0.2);
            Comprobar.Test("cavar resta una esfera redonda y no toca lo lejano", () =>
            {
                var op = DigOp.Dig(c);
                Comprobar.Expect(PicarTestLib._f(c, DartList<DigOp>.Of(new DigOp[] { op })), Comprobar.CloseTo(-DigOps.PickAmount, 1e-4));
                var far = c + Vector3.Create(1.0, 0.0, 0.0);
                Comprobar.Expect(PicarTestLib._f(far, DartList<DigOp>.Of(new DigOp[] { op })), PicarTestLib._f(far, new DartList<DigOp>()));
                // Redondo: igual a la misma distancia en cualquier dirección.
                var up = c.Normalized();
                var side = up.Cross(Vector3.Create(1.0, 0.0, 0.0)).Normalized();
                double w1 = op.Weight(c.X + side.X * 0.2, c.Y + side.Y * 0.2, c.Z + side.Z * 0.2);
                double w2 = op.Weight(c.X + up.X * 0.2, c.Y + up.Y * 0.2, c.Z + up.Z * 0.2);
                Comprobar.Expect(w1, Comprobar.CloseTo(w2, 1e-6));
            });
            Comprobar.Test("restar y sumar lo mismo es reversible", () =>
            {
                var ops = DartList<DigOp>.Of(new DigOp[]
                {
                    DigOp.Dig(c),
                    DigOp.Dig(c + Vector3.Create(0.1, 0.0, 0.0)),
                    DigOp.Add(c + Vector3.Create(0.1, 0.0, 0.0), DigMaterial.Soil),
                    DigOp.Add(c, DigMaterial.Soil),
                });
                foreach (var p in PicarTestLib._samples(c))
                {
                    Comprobar.Expect(PicarTestLib._f(p, ops), Comprobar.CloseTo(PicarTestLib._f(p, new DartList<DigOp>()), 1e-9));
                }
            });
            Comprobar.Test("aplanar deja el plano en el centro", () =>
            {
                double plane = PicarTestLib._r - 0.3;
                var op = DigOp.Flat(c, plane);
                var d = c.Normalized();
                double? s = DigOps.SurfaceBelow((double r) => DigOps.DensityWith(PicarTestLib._r, d.X * r, d.Y * r, d.Z * r, DartList<DigOp>.Of(new DigOp[] { op })), PicarTestLib._r + 2L, PicarTestLib._r - 3L);
                Comprobar.Expect(s, Comprobar.CloseTo(plane, 0.02));
            });
            Comprobar.Test("el material: lo sumado arriba, el perfil abajo", () =>
            {
                DigMaterial nat(long d)
                {
                    return DigRules.Natural(Biome.Meadow, d);
                }
                Comprobar.Expect(DigOps.MaterialAt(0.2, DigMaterial.Sand, nat), DigMaterial.Sand);
                Comprobar.Expect(DigOps.MaterialAt(-0.01, DigMaterial.Sand, nat), DigMaterial.Sod);
                Comprobar.Expect(DigOps.MaterialAt(-1.5, null, nat), DigMaterial.Stone);
            });
        });
        Comprobar.Group("Operaciones (picar.md §4)", () =>
        {
            var c = PicarTestLib._surface(-0.4, 0.2, 1.0);
            Comprobar.Test("una operación va y vuelve en JSON", () =>
            {
                foreach (var op in DartList<DigOp>.Of(new DigOp[]
                {
                    DigOp.Dig(c),
                    DigOp.Add(c, DigMaterial.Sand),
                    DigOp.Flat(c, PicarTestLib._r - 0.2),
                }))
                {
                    Comprobar.Expect(DigOp.FromList(op.ToList()), op);
                }
                Comprobar.Expect(DigOp.FromList(DartList<long>.Of(new long[] { 9L, 0L, 0L, 0L, 1L, 1L, 0L, 0L })), Comprobar.IsNull);
                Comprobar.Expect(DigOp.FromList(DartList<long>.Of(new long[] { 0L, 0L, 0L, 0L, 99L, 1L, 0L, 0L })), Comprobar.IsNull);
            });
            Comprobar.Test("el guardado va y vuelve", () =>
            {
                var a = new DigOps(PicarTestLib._r);
                a.Push(DigOp.Dig(c));
                a.Push(DigOp.Add(c, DigMaterial.Stone));
                var b = new DigOps(PicarTestLib._r);
                b.LoadJson(a.ToJson());
                Comprobar.Expect(b.Done, a.Done);
                Comprobar.Expect(b.OpsFor(VoxelGrid.ChunkOfColumn(VoxelGrid.ColumnAt(c / PicarTestLib._r))), Comprobar.HasLength(2L));
            });
            Comprobar.Test("el orden del anfitrión da lo mismo en dos máquinas", () =>
            {
                var rnd = new DartRandom(3L);
                var host = new DigOps(PicarTestLib._r);
                DartList<DartMap<string, object>> msgs = new DartList<DartMap<string, object>>();
                for (long k = 0; k < 30; k++)
                {
                    var p = c + (Vector3.Create(rnd.NextDouble(), rnd.NextDouble(), rnd.NextDouble()) * 0.6);
                    DigOp op = ((D.Mod(k, 3)) == 2) ? DigOp.Add(p, DigMaterial.Soil) : ((D.Mod(k, 5)) == 4) ? DigOp.Flat(p, PicarTestLib._r - 0.1) : DigOp.Dig(p);
                    long n = host.Push(op);
                    msgs.Add(DigOps.Message(n, op));
                }
                DigOps replay(DartList<DartMap<string, object>> order)
                {
                    var g = new DigOps(PicarTestLib._r);
                    foreach (var m in order)
                    {
                        g.Confirm(D.ToInt((D.Num(m["n"]))), DigOp.FromList(m["op"]));
                    }
                    return g;
                }
                var inOrder = replay(msgs);
                var shuffled = replay(D.Also(D.Build(new DartList<DartMap<string, object>>(), l5_ =>
                {
                    l5_.AddAll(msgs);
                    l5_.AddAll(msgs.Take(5L));
                }), o4_ => { o4_.Shuffle(rnd); }));
                Comprobar.Expect(shuffled.Done, inOrder.Done);
                Comprobar.Expect(inOrder.Done, host.Done);
                foreach (var p in PicarTestLib._samples(c))
                {
                    Comprobar.Expect(PicarTestLib._f(p, shuffled.Done), PicarTestLib._f(p, host.Done));
                }
            });
            Comprobar.Test("lo que pide el invitado queda pendiente hasta que confirman", () =>
            {
                var guest = new DigOps(PicarTestLib._r);
                guest.PushPending("b-0", DigOp.Dig(c));
                Comprobar.Expect(guest.PendingCount, 1L);
                Comprobar.Expect(guest.All, Comprobar.HasLength(1L));
                guest.Confirm(0L, DigOp.Dig(c), id: "b-0");
                Comprobar.Expect(guest.PendingCount, 0L);
                Comprobar.Expect(guest.Length, 1L);
            });
            Comprobar.Test("la v1 de cubitos se migra a esferas", () =>
            {
                long col = VoxelGrid.ColumnAt(c / PicarTestLib._r);
                long top = VoxelGrid.LayerAt(PicarTestLib._r, PicarTestLib._r - 0.01);
                long dug = VoxelGrid.CellKey(col, top);
                long put = VoxelGrid.CellKey(col, top + 3);
                // Un pozo de 4 cubitos y un cubito puesto en el aire.
                var ops = DigOps.MigrateV1(new DartMap<string, object>
                {
                    { "v", 1L },
                    { "c", D.Build(new DartList<long>(), l6_ =>
                    {
                        l6_.Add(dug);
                        l6_.Add(DigMaterial.Air.Index);
                        l6_.Add(put);
                        l6_.Add(DigMaterial.Stone.Index);
                        for (long l = 1; l <= 3; l++)
                        {
                            l6_.AddAll(DartList<long>.Of(new long[] { VoxelGrid.CellKey(col, top - l), DigMaterial.Air.Index }));
                        }
                    }) },
                }, PicarTestLib._r, baseAt: (Vector3 _1) => PicarTestLib._r);
                Comprobar.Expect(ops, Comprobar.HasLength(5L));
                Comprobar.Expect(ops[0].Kind, DigOpKind.Dig);
                Comprobar.Expect(ops[1].Kind, DigOpKind.Add);
                Comprobar.Expect(ops[1].Material, DigMaterial.Stone);
                // El centro del cubito picado queda hueco; el puesto, sólido.
                var dc = VoxelGrid.ColumnDirection(col) * (VoxelGrid.LayerBottom(PicarTestLib._r, top) + (VoxelGrid.Layer / 2L));
                var pc = VoxelGrid.ColumnDirection(col) * (VoxelGrid.LayerBottom(PicarTestLib._r, top + 3) + (VoxelGrid.Layer / 2L));
                Comprobar.Expect(PicarTestLib._f(dc, ops), Comprobar.LessThan(0L));
                Comprobar.Expect(PicarTestLib._f(pc, ops), Comprobar.GreaterThan(0L));
                // El pozo queda hueco de arriba abajo, sin tapones entre cubitos.
                var dir = VoxelGrid.ColumnDirection(col);
                for (double r = VoxelGrid.LayerBottom(PicarTestLib._r, top - 3) + 0.05; r < PicarTestLib._r; r += 0.02)
                {
                    Comprobar.Expect(PicarTestLib._f(dir * r, ops), Comprobar.LessThan(0L), reason: $"{D.S(PicarTestLib._r - r)}");
                }
                Comprobar.Expect(DigOps.MigrateV1(new DartMap<string, object> { { "v", 1L }, { "c", "basura" } }, PicarTestLib._r), Comprobar.IsEmpty);
            });
        });
        Comprobar.Group("Física (picar.md §6)", () =>
        {
            Comprobar.Test("una criatura que cae en un cráter queda sobre el fondo", () =>
            {
                var c = PicarTestLib._surface(0.7, -0.2, 0.5);
                var d = c.Normalized();
                var ops = DartList<DigOp>.Of(new DigOp[] { DigOp.Dig(c), DigOp.Dig(c - (d * 0.2)) });
                double ground(double from)
                {
                    return DigOps.SurfaceBelow((double r2) => DigOps.DensityWith(PicarTestLib._r, d.X * r2, d.Y * r2, d.Z * r2, ops), from, PicarTestLib._r - 3L).Value;
                }
                double bottom = ground(PicarTestLib._r + 3.6);
                Comprobar.Expect(bottom, Comprobar.LessThan(PicarTestLib._r - 0.2));
                Comprobar.Expect(bottom, Comprobar.GreaterThan(PicarTestLib._r - 0.75));
                // Cae a paso fijo desde 2 u de alto hasta posarse.
                double r = PicarTestLib._r + 2L;
                double v = 0.0;
                for (long k = 0; k < 600; k++)
                {
                    v -= 9.8 / 60L;
                    r += v / 60L;
                    double g = ground(System.Math.Max(r, bottom) + 0.35);
                    if (r <= g)
                    {
                        r = g;
                        v = 0.0;
                    }
                }
                Comprobar.Expect(r, Comprobar.CloseTo(bottom, 1e-3));
                // Enterrado, sube al techo del sólido.
                Comprobar.Expect(ground(PicarTestLib._r - 1L), Comprobar.CloseTo(bottom, 1e-3));
            });
        });
        Comprobar.Group("Hierba (picar.md §1)", () =>
        {
            Comprobar.Test("las más cercanas van al shader y la esfera las contiene", () =>
            {
                var c = PicarTestLib._surface(-0.6, 0.3, 0.7);
                var up = c.Normalized();
                var side = up.Cross(Vector3.Create(0.0, 1.0, 0.0)).Normalized();
                var ops = new DigOps(PicarTestLib._r);
                for (long k = 0; k < 20; k++)
                {
                    ops.Push(DigOp.Dig(c + (side * (k * 0.4))));
                }
                ops.Push(DigOp.Dig(c + (side * 40.0)));
                // lejos
                var near = ops.Nearest(c);
                Comprobar.Expect(near, Comprobar.HasLength(DigOps.ShaderSlots));
                Comprobar.Expect(((DigOp)(object)near.First), ((DigOp)(object)ops.Done.First));
                Comprobar.Expect(near, Comprobar.IsNot(Comprobar.Contains(((DigOp)(object)ops.Done.Last))));
                (Vector4 Bound, DartList<Vector4> Holes) h = DigOps.ShaderHoles(near);
                Comprobar.Expect(h.Holes, Comprobar.HasLength(DigOps.ShaderSlots));
                var b = Vector3.Create(h.Bound.X, h.Bound.Y, h.Bound.Z);
                foreach (var hole in h.Holes)
                {
                    Comprobar.Expect(hole.W, Comprobar.CloseTo(DigOps.PickRadius + DigOps.BladeMargin, 1e-6));
                    // La esfera cubre el hoyo y su fundido.
                    Comprobar.Expect(b.DistanceTo(Vector3.Create(hole.X, hole.Y, hole.Z)) + hole.W + 0.15, Comprobar.LessThanOrEqualTo(h.Bound.W + 1e-3));
                }
                Comprobar.Expect(DigOps.ShaderHoles(new DartList<DigOp>()).Bound.W, 0L);
                // Las matas: solo muy cerca del hoyo (R + 0,1 u).
                Comprobar.Expect(ops.BareAt(c + (side * 40.0) + (up * 0.4), margin: 0.1), Comprobar.IsTrue);
                Comprobar.Expect(ops.BareAt(c + (side * 40.0) + (up * 0.5), margin: 0.1), Comprobar.IsFalse);
                // Las que recorta el shader ya no esconden teselas enteras; las
                // demás sí.
                var inShader = near.ToSet();
                Comprobar.Expect(ops.BareAt(c, except: inShader), Comprobar.IsFalse);
                Comprobar.Expect(ops.BareAt(c + (side * 40.0), except: inShader), Comprobar.IsTrue);
                // Sin ninguna en el shader, el comportamiento de antes.
                Comprobar.Expect(ops.BareAt(c), Comprobar.IsTrue);
            });
            Comprobar.Test("no crece en lo picado, aplanado o sumado; sí más allá", () =>
            {
                var c = PicarTestLib._surface(0.2, 0.9, -0.4);
                var up = c.Normalized();
                var side = up.Cross(Vector3.Create(0.0, 0.0, 1.0)).Normalized();
                var ops = new DigOps(PicarTestLib._r);
                Comprobar.Expect(ops.BareAt(c), Comprobar.IsFalse);
                ops.Push(DigOp.Dig(c));
                Comprobar.Expect(ops.BareAt(c), Comprobar.IsTrue);
                // Un centro de tesela un poco por debajo, al lado del hoyo.
                Comprobar.Expect(ops.BareAt(c + (side * 1.1) - (up * 0.2)), Comprobar.IsTrue);
                Comprobar.Expect(ops.BareAt(c + (side * 1.4)), Comprobar.IsFalse);
                var far = c + (side * 5.0);
                Comprobar.Expect(ops.BareAt(far), Comprobar.IsFalse);
                ops.Push(DigOp.Flat(far, PicarTestLib._r - 0.1));
                Comprobar.Expect(ops.BareAt(far + (side * 1.2)), Comprobar.IsTrue);
                var other = c - (side * 5.0);
                var guest = new DigOps(PicarTestLib._r);
                guest.PushPending("b-0", DigOp.Add(other, DigMaterial.Soil));
                Comprobar.Expect(guest.BareAt(other), Comprobar.IsTrue);
            });
        });
        Comprobar.Group("Hierba escondida (picar.md §1)", () =>
        {
            Comprobar.Test("la tesela escondida se entierra entera, sin ejes nulos", () =>
            {
                var config = new PlanetConfig(seed: 42L);
                var sampler = new TerrainSampler(config);
                var grid = new GrassTileGrid(radius: config.Radius, maxLevel: config.MaxLevel, patchResolution: config.PatchResolution);
                float[] d = default;
                for (long t = 0; (d is null) && t < 4000; t += 37L)
                {
                    d = GrassTileDataLib.BuildGrassTile(sampler, grid, grid.Id(2L, (D.DivInt(grid.TilesPerSide, 3)) + t, (D.DivInt(grid.TilesPerSide, 2)) + t));
                }
                Comprobar.Expect(d, Comprobar.IsNotNull);
                float[] before = DartTyped.Float32ListFromList(d);
                var m = GrassTileDataLib.BuriedGrassTransform(d);
                Comprobar.Expect(d, before);
                // no toca los datos de la tesela
                // Los ejes (de donde el shader saca «arriba» y la pendiente) siguen.
                for (long k = 0; k < 12; k++)
                {
                    Comprobar.Expect(m[k], (double)d[k]);
                }
                var origin = Vector3.Create((double)d[12], (double)d[13], (double)d[14]);
                var buried = Vector3.Create(m[12L], m[13L], m[14L]);
                Comprobar.Expect(origin.Length - buried.Length, Comprobar.CloseTo(GrassTileDataLib.GrassBuryDepth, 0.01));
                // Bajo el hoyo más hondo y el parche hundido.
                Comprobar.Expect(GrassTileDataLib.GrassBuryDepth, Comprobar.GreaterThan(VoxelGrid.Sink + 1L));
            });
        });
        Comprobar.Group("Retícula y malla (picar.md §5)", () =>
        {
            Comprobar.Test("el parche hundido conserva las normales del suelo natural", () =>
            {
                var sampler = new TerrainSampler(new PlanetConfig(seed: 42L));
                var cfg = sampler.Config;
                // Un parche fino y un trozo que cae adentro.
                var key = new PatchKey(2L, 10L, 300L, 310L);
                long res = cfg.PatchResolution;
                var plain = TerrainPatchBuilderLib.BuildTerrainPatch(sampler, key, res);
                double mid = key.Size / 2L;
                var dir = VoxelGrid.Direction(2L, key.U0 + mid, key.V0 + mid);
                long chunk = VoxelGrid.ChunkOfColumn(VoxelGrid.ColumnAt(dir));
                var sunk = TerrainPatchBuilderLib.BuildTerrainPatch(sampler, key, res, sinkChunks: DartSet<long>.Of(new long[] { chunk }));
                long lowered = 0;
                long n = (res + 1) * (res + 1);
                for (long v = 0; v < n; v++)
                {
                    var a = Vector3.Create((double)plain.Positions[v * 3], (double)plain.Positions[v * 3 + 1], (double)plain.Positions[v * 3 + 2]);
                    var b = Vector3.Create((double)sunk.Positions[v * 3], (double)sunk.Positions[v * 3 + 1], (double)sunk.Positions[v * 3 + 2]);
                    if (a.Length - b.Length > 1L)
                    {
                        lowered++;
                    }
                    for (long k = 0; k < 3; k++)
                    {
                        Comprobar.Expect((double)sunk.Normals[v * 3 + k], Comprobar.CloseTo((double)plain.Normals[v * 3 + k], 1e-6));
                    }
                }
                Comprobar.Expect(lowered, Comprobar.GreaterThan(0L));
            });
            Comprobar.Test("la interpolación sigue los dos triángulos del parche", () =>
            {
                var l = new DigLattice(maxLevel: 10L, patchResolution: 32L);
                Comprobar.Expect(l.UvStep, Comprobar.CloseTo((double)2L / 32768L, 1e-15));
                var (a, s) = l.Locate(l.UOf(100L) + l.UvStep * 0.25);
                Comprobar.Expect(a, 100L);
                Comprobar.Expect(s, Comprobar.CloseTo(0.25, 1e-6));
                Comprobar.Expect(DigLattice.Interp(0.0, 1.0, 2.0, 3.0, 0.0, 0.0), 0L);
                Comprobar.Expect(DigLattice.Interp(0.0, 1.0, 2.0, 3.0, 1.0, 1.0), 3L);
                Comprobar.Expect(DigLattice.Interp(0.0, 1.0, 2.0, 3.0, 0.5, 0.5), Comprobar.CloseTo(1.5, 1e-12));
                var (w00, w10, w01, w11) = DigLattice.Weights(0.7, 0.6);
                Comprobar.Expect(w00 + w10 + w01 + w11, Comprobar.CloseTo(1L, 1e-12));
            });
            Comprobar.Test("un trozo del planeta real: liso sin operaciones, hoyo con una", () =>
            {
                var @base = DigBase.Of(new PlanetConfig(seed: 42L));
                long chunk = VoxelGrid.ChunkKey(2L, 3000L, 3100L);
                var flat = DigChunkMesherLib.BuildDigChunk(@base, chunk, new DartList<DigOp>(), 0L);
                Comprobar.Expect(flat.TriangleCount, Comprobar.GreaterThan(400L));
                // Sin operaciones la malla sigue el suelo natural.
                long face = VoxelGrid.FaceOfChunk(chunk);
                for (long k = 0; k < flat.Positions.Length; k += 3L * 17L)
                {
                    var p = flat.Origin + Vector3.Create((double)flat.Positions[k], (double)flat.Positions[k + 1], (double)flat.Positions[k + 2]);
                    double len = p.Length;
                    (long Face, double U, double V) f2 = VoxelGrid.FaceUv(p / len);
                    Comprobar.Expect(f2.Face, face);
                    double ground = @base.RadiusAt(f2.Face, f2.U, f2.V);
                    // Lo de abajo de la falda del borde (`cuevas_v2.md` §13.12).
                    if (System.Math.Abs((len - ground + DigChunkMesherLib.DigHemDepth(1L))) < 3e-3)
                    {
                        continue;
                    }
                    Comprobar.Expect(len, Comprobar.CloseTo(ground, 0.08));
                }
                // Un hoyo en el centro baja vértices.
                long i = VoxelGrid.CiOf(chunk) * VoxelGrid.Chunk + 8;
                long j = VoxelGrid.CjOf(chunk) * VoxelGrid.Chunk + 8;
                var dir = VoxelGrid.ColumnDirection(VoxelGrid.ColumnKey(face, i, j));
                (long Face, double U, double V) f = VoxelGrid.FaceUv(dir);
                var c = dir * @base.RadiusAt(f.Face, f.U, f.V);
                var dug = DigChunkMesherLib.BuildDigChunk(@base, chunk, DartList<DigOp>.Of(new DigOp[] { DigOp.Dig(c) }), 0L);
                double deepest = 0.0;
                for (long k = 0; k < dug.Positions.Length; k += 3L)
                {
                    var p = dug.Origin + Vector3.Create((double)dug.Positions[k], (double)dug.Positions[k + 1], (double)dug.Positions[k + 2]);
                    (long Face, double U, double V) ff = VoxelGrid.FaceUv(p.Normalized());
                    deepest = System.Math.Max(deepest, @base.RadiusAt(ff.Face, ff.U, ff.V) - p.Length);
                }
                Comprobar.Expect(deepest, Comprobar.GreaterThan(0.12));
                Comprobar.Expect(dug.Normals.Length, dug.Positions.Length);
                // Sin vecinos, el borde queda en el suelo natural (sin rendija) y lo
                // de adentro sube digLift.
                long i0 = VoxelGrid.CiOf(chunk) * VoxelGrid.Chunk;
                double uEdge = VoxelGrid.Edge(i0);
                long onEdge = 0;
                for (long k = 0; k < flat.Positions.Length; k += 3L)
                {
                    var p = flat.Origin + Vector3.Create((double)flat.Positions[k], (double)flat.Positions[k + 1], (double)flat.Positions[k + 2]);
                    (long Face, double U, double V) ff = VoxelGrid.FaceUv(p.Normalized());
                    if (System.Math.Abs((ff.U - uEdge)) > 1e-9)
                    {
                        continue;
                    }
                    double h = p.Length - @base.RadiusAt(ff.Face, ff.U, ff.V);
                    if (System.Math.Abs((h + DigChunkMesherLib.DigHemDepth(1L))) < 3e-3)
                    {
                        continue;
                    }
                    onEdge++;
                    Comprobar.Expect(p.Length, Comprobar.CloseTo(@base.RadiusAt(ff.Face, ff.U, ff.V), 2e-3));
                }
                Comprobar.Expect(onEdge, Comprobar.GreaterThan(4L));
                // Origen en la rejilla (costuras sin rendijas de redondeo).
                foreach (double x in DartList<double>.Of(new double[] { dug.Origin.X, dug.Origin.Y, dug.Origin.Z }))
                {
                    Comprobar.Expect(D.Mod(x, DigChunkMesherLib.OriginGrid), 0L);
                }
                // Lejos del hoyo no hay caras que miren hacia abajo (el borde no
                // deja cuadros sin área volteados).
                for (long t = 0; t < dug.Indices.Length; t += 3L)
                {
                    Vector3 at(long k)
                    {
                        return dug.Origin + Vector3.Create((double)dug.Positions[k * 3], (double)dug.Positions[k * 3 + 1], (double)dug.Positions[k * 3 + 2]);
                    }
                    var a = at((long)dug.Indices[t]);
                    var b = at((long)dug.Indices[t + 1]);
                    var cc = at((long)dug.Indices[t + 2]);
                    var nrm = (b - a).Cross(cc - a);
                    if (nrm.Length < 1e-9 || a.DistanceTo(c) < 1L)
                    {
                        continue;
                    }
                    // La falda del borde es vertical (`cuevas_v2.md` §13.12).
                    bool hem(Vector3 p)
                    {
                        (long Face, double U, double V) g = VoxelGrid.FaceUv(p.Normalized());
                        double h = p.Length - @base.RadiusAt(g.Face, g.U, g.V);
                        return System.Math.Abs((h + DigChunkMesherLib.DigHemDepth(1L))) < 3e-3;
                    }
                    if (hem(a) || hem(b) || hem(cc))
                    {
                        continue;
                    }
                    Comprobar.Expect(nrm.Normalized().Dot(a.Normalized()), Comprobar.GreaterThan(0.3));
                }
                Comprobar.Expect(dug.Uvs.Length, (D.DivInt(dug.Positions.Length, 3)) * 2);
            });
            Comprobar.Test("las paredes de un túnel son de tierra, no del pasto", () =>
            {
                var @base = DigBase.Of(new PlanetConfig(seed: 42L));
                long chunk = VoxelGrid.ChunkKey(2L, 3000L, 3100L);
                long face = VoxelGrid.FaceOfChunk(chunk);
                long i = VoxelGrid.CiOf(chunk) * VoxelGrid.Chunk + 8;
                long j = VoxelGrid.CjOf(chunk) * VoxelGrid.Chunk + 8;
                var dir = VoxelGrid.ColumnDirection(VoxelGrid.ColumnKey(face, i, j));
                (long Face, double U, double V) f = VoxelGrid.FaceUv(dir);
                double top = @base.RadiusAt(f.Face, f.U, f.V);
                var side = dir.Cross(Vector3.Create(0.0, 1.0, 0.0)).Normalized();
                // Picando hacia adelante y abajo, como en 1.ª persona.
                var ops = D.Build(new DartList<DigOp>(), l7_ =>
                {
                    for (long k = 0; k < 5; k++)
                    {
                        l7_.Add(DigOp.Dig((dir * (top - 0.08 - 0.12 * k)) + (side * (0.12 * k))));
                    }
                });
                var m = DigChunkMesherLib.BuildDigChunk(@base, chunk, ops, 0L);
                var g = @base.At(f.Face, f.U, f.V).Color;
                long walls = 0;
                for (long k = 0; k < (D.DivInt(m.Positions.Length, 3)); k++)
                {
                    var p = m.Origin + Vector3.Create((double)m.Positions[k * 3], (double)m.Positions[k * 3 + 1], (double)m.Positions[k * 3 + 2]);
                    double dug = ops.Fold(0.0, (double w, DigOp o) => System.Math.Max(w, o.Weight(p.X, p.Y, p.Z)));
                    if (dug < 0.25)
                    {
                        continue;
                    }
                    walls++;
                    // Ni un vértice cavado con el verde del pasto.
                    double cr = (double)m.Colors[k * 4];
                    double cg = (double)m.Colors[k * 4 + 1];
                    Comprobar.Expect(System.Math.Abs((cr - g.R)) + System.Math.Abs((cg - g.G)), Comprobar.GreaterThan(0.05));
                    Comprobar.Expect(cg, Comprobar.LessThan(cr + 0.05));
                    // tierra: no más verde que roja
                }
                Comprobar.Expect(walls, Comprobar.GreaterThan(10L));
            });
            Comprobar.Test("una duna real: hoyo de arena y borde sin dobleces", () =>
            {
                // Duna del interior del mundo 1 (meseta pintada de arena).
                var @base = DigBase.Of(new PlanetConfig(seed: 1L));
                var d0 = Vector3.Create(0.9199986211338924, -0.28552634096712354, -0.2684720576254864).Normalized();
                double nat(Vector3 p)
                {
                    (long Face, double U, double V) f = VoxelGrid.FaceUv(p.Normalized());
                    return @base.RadiusAt(f.Face, f.U, f.V);
                }
                (long Face, double U, double V) f0 = VoxelGrid.FaceUv(d0);
                (Biome Biome, LinearColor Color, double Radius, bool Wet) g0 = @base.At(f0.Face, f0.U, f0.V);
                Comprobar.Expect(DigRules.Layer(g0.Biome, g0.Color, 2L), DigMaterial.Sand);
                var t0 = d0 * nat(d0);
                var e1 = d0.Cross(Vector3.Create(0.0, 0.0, 1.0)).Normalized();
                var e2 = d0.Cross(e1);
                for (long k = 0; k < 4; k++)
                {
                    // 5 golpes en el mismo hoyo, desde cada lado, como en 1.ª persona.
                    var s = (e1 * System.Math.Cos((k * System.Math.PI) / 2L)) + (e2 * System.Math.Sin((k * System.Math.PI) / 2L));
                    DartList<DigOp> ops = new DartList<DigOp>();
                    var eye0 = t0 - (s * 1.4);
                    var eye = eye0.Normalized() * (nat(eye0) + 1.6);
                    var look = ((s * System.Math.Cos(0.6)) - (d0 * System.Math.Sin(0.6)));
                    look.Normalize();
                    for (long hit = 0; hit < 5; hit++)
                    {
                        for (long j = 0; j < 200; j++)
                        {
                            var p = eye + (look * (j * 0.03));
                            if (DigOps.DensityWith(nat(p), p.X, p.Y, p.Z, ops) > 0L)
                            {
                                ops.Add(DigOp.Dig(p + (look * 0.08)));
                                break;
                            }
                        }
                    }
                    Comprobar.Expect(ops.Length, 5L);
                    var chunks = D.Build(new DartSet<long>(), l8_ =>
                    {
                        foreach (var o in ops)
                        {
                            foreach (double a in DartList<double>.Of(new double[] { -0.6, 0.0, 0.6 }))
                            {
                                foreach (double b in DartList<double>.Of(new double[] { -0.6, 0.0, 0.6 }))
                                {
                                    l8_.Add(((System.Func<long>)(() =>
                                    {
                                        (long Face, double U, double V) f = VoxelGrid.FaceUv((o.Center + (e1 * a) + (e2 * b)).Normalized());
                                        return VoxelGrid.ChunkAtUv(f.Face, f.U, f.V);
                                    }))());
                                }
                            }
                        }
                    });
                    long sides(long c)
                    {
                        long face = VoxelGrid.FaceOfChunk(c);
                        long a = VoxelGrid.CiOf(c);
                        long b = VoxelGrid.CjOf(c);
                        bool has(long aa, long bb)
                        {
                            return chunks.Contains(VoxelGrid.ChunkKey(face, aa, bb));
                        }
                        return (((has(a - 1, b) ? DigSides.LowI : 0L) | (has(a + 1, b) ? DigSides.HighI : 0L)) | (has(a, b - 1) ? DigSides.LowJ : 0L)) | (has(a, b + 1) ? DigSides.HighJ : 0L);
                    }
                    long sand = 0;
                    foreach (long c in chunks)
                    {
                        var m = DigChunkMesherLib.BuildDigChunk(@base, c, ops, sides(c));
                        Vector3 at(long v)
                        {
                            return m.Origin + Vector3.Create((double)m.Positions[v * 3], (double)m.Positions[v * 3 + 1], (double)m.Positions[v * 3 + 2]);
                        }
                        double far(Vector3 p)
                        {
                            return ops.Map((DigOp o) => o.Center.DistanceTo(p)).Reduce(System.Math.Min);
                        }
                        // Lejos del hoyo nada mira hacia abajo (ni caras ni normales).
                        for (long t = 0; t < m.Indices.Length; t += 3L)
                        {
                            var a = at((long)m.Indices[t]);
                            var b = at((long)m.Indices[t + 1]);
                            var cc = at((long)m.Indices[t + 2]);
                            var n = (b - a).Cross(cc - a);
                            if (n.Length < 1e-9 || far(a) < 0.6)
                            {
                                continue;
                            }
                            Comprobar.Expect(n.Normalized().Dot(a.Normalized()), Comprobar.GreaterThan(-0.3));
                        }
                        for (long v = 0; v < (D.DivInt(m.Positions.Length, 3)); v++)
                        {
                            var p = at(v);
                            if (far(p) > 0.7)
                            {
                                var nn = Vector3.Create((double)m.Normals[v * 3], (double)m.Normals[v * 3 + 1], (double)m.Normals[v * 3 + 2]);
                                Comprobar.Expect(nn.Dot(p.Normalized()), Comprobar.GreaterThan(0.5));
                            }
                            // Las paredes del hoyo: arena del color de la duna.
                            double dug = ops.Fold(0.0, (double w, DigOp o) => System.Math.Max(w, o.Weight(p.X, p.Y, p.Z)));
                            if (dug < 0.5)
                            {
                                continue;
                            }
                            (long Face, double U, double V) f = VoxelGrid.FaceUv(p.Normalized());
                            var top = @base.At(f.Face, f.U, f.V).Color;
                            Comprobar.Expect((double)m.Colors[v * 4], Comprobar.CloseTo(top.R, 0.02));
                            Comprobar.Expect((double)m.Colors[v * 4 + 2], Comprobar.CloseTo(top.B, 0.02));
                            sand++;
                        }
                    }
                    Comprobar.Expect(sand, Comprobar.GreaterThan(10L));
                }
            });
        });
    }
}
