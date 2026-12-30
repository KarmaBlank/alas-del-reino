// Traducido de test/features/digging/op_cells_test.dart.
#nullable disable
namespace Worldloom.Test.Features.Digging;

public static partial class OpCellsTestLib
{

    /// <summary>
    /// `rendimiento.md` §10.8: preguntar por la celda propia da lo mismo, bit a
    /// bit, que revisar todas las operaciones del trozo.
    /// </summary>
    public static void MainOf()
    {
        const double radius = 12500.0;
        DigOp op(DartRandom r, Vector3 c, double @base)
        {
            double j(double a)
            {
                return (r.NextDouble() * 2L - 1L) * a;
            }
            var p = c + Vector3.Create(j(5.0), j(5.0), j(5.0));
            return ((DigOp)(r.NextInt(6L) switch
            {
                0 => DigOp.Add(p, DigMaterial.Values[1 + r.NextInt(3L)]),
                1 => DigOp.Flat(p, @base + j(1.0)),
                2 => DigOp.Flat(p, @base + j(1.0), fill: false),
                3 => DigOp.Dig(p),
                _ => DigOp.Carve(p),
            }));
        }
        Comprobar.Test("misma densidad y mismo material en 60 000 puntos", () =>
        {
            var caves = CaveField.Of(7L, radius);
            long zeros = 0;
            long asked = 0;
            for (long seed = 0; seed < 12; seed++)
            {
                var r = new DartRandom(seed);
                double j(double a)
                {
                    return (r.NextDouble() * 2L - 1L) * a;
                }
                var dir = Vector3.Create(j(1.0), j(1.0), j(1.0) + 0.01);
                dir.Normalize();
                double @base = radius + 30L;
                var c = dir * @base;
                var ops = D.Build(new DartList<DigOp>(), l2_ =>
                {
                    for (long i = 0; i < 20 + 40 * seed; i++)
                    {
                        l2_.Add(op(r, c, @base));
                    }
                });
                var cells = new OpCells(ops);
                for (long i = 0; i < 5000; i++)
                {
                    var p = c + Vector3.Create(j(7.0), j(7.0), j(7.0));
                    var own = cells.At(p.X, p.Y, p.Z);
                    asked++;
                    if (own.IsEmpty)
                    {
                        zeros++;
                    }
                    Comprobar.Expect(DigOps.DensityWith(@base, p.X, p.Y, p.Z, own, caves: caves), DigOps.DensityWith(@base, p.X, p.Y, p.Z, ops, caves: caves));
                    (bool Added, double Dug, DigMaterial M) mat(DartList<DigOp> l)
                    {
                        return DigOps.MaterialWith(p.X, p.Y, p.Z, @base, l, (long d) => (d < 2) ? DigMaterial.Soil : DigMaterial.Stone, DigMaterial.Soil);
                    }
                    Comprobar.Expect(mat(own), mat(ops));
                }
            }
            D.Print($"celdas en cero: {D.DivInt((100 * zeros), asked)} %");
        });
        Comprobar.Test("un golpe cambia solo los trozos que toca", () =>
        {
            var ops = new DigOps(radius);
            var a = Vector3.Create(1.0, 0.1, 0.2);
            a.Normalize();
            var b = Vector3.Create(0.1, 1.0, 0.2);
            b.Normalize();
            ops.Push(DigOp.Carve(a * radius));
            long v = ops.Version;
            Comprobar.Expect(ops.ChangedSince(v), Comprobar.IsEmpty);
            ops.Push(DigOp.Carve(b * radius));
            var changed = ops.ChangedSince(v);
            Comprobar.Expect(changed, Comprobar.Contains(VoxelGrid.ChunkOfColumn(VoxelGrid.ColumnAt(b))));
            Comprobar.Expect(changed, Comprobar.IsNot(Comprobar.Contains(VoxelGrid.ChunkOfColumn(VoxelGrid.ColumnAt(a)))));
            ops.Clear();
            Comprobar.Expect(ops.ChangedSince(v), Comprobar.IsNull);
        });
        Comprobar.Test("pendientes y confirmadas: ningún trozo queda con datos viejos", () =>
        {
            var r = new DartRandom(3L);
            var ops = new DigOps(radius);
            var kept = new DartMap<long, DartList<DigOp>>();
            var chunks = new DartSet<long>();
            long seen = ops.Version;
            long n = 0;
            for (long i = 0; i < 400; i++)
            {
                var d = Vector3.Create(1.0, r.NextDouble() * 0.004, r.NextDouble() * 0.004);
                d.Normalize();
                var o = DigOp.Carve(d * radius);
                chunks.AddAll(ops.Touched(o));
                switch (r.NextInt(4L))
                {
                    case 0:
                        ops.PushPending($"p{i}", o);
                        break;
                    case var c3_ when c3_ == 1L && (ops.PendingCount > 0):
                        ops.Confirm(n++, o, id: $"p{i - 1}");
                        break;
                    case 2:
                        ops.Confirm(n++, o);
                        break;
                    default:
                        ops.Push(o);
                        n = ops.Length;
                        break;
                }
                n = ops.Length;
                var changed = ops.ChangedSince(seen);
                seen = ops.Version;
                if (changed is null)
                {
                    kept.Clear();
                }
                else
                {
                    changed.ForEach(((a0) => kept.Remove(a0)));
                }
                foreach (long k in chunks)
                {
                    Comprobar.Expect((kept[k] ??= ops.OpsFor(k)), ops.OpsFor(k));
                }
            }
        });
    }
}
