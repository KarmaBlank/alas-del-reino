// Traducido de test/features/scenery/branch_skeleton_test.dart.
#nullable disable
namespace Worldloom.Test.Features.Scenery;

public static partial class BranchSkeletonTestLib
{

    /// <summary>Etapa 3 de la vegetación matemática (`scenery_v2.md` §26.3).</summary>
    public static void MainOf()
    {
        Comprobar.Group("esqueleto por colonización del espacio (§26.3)", () =>
        {
            var s = SkeletonParams.Oak;
            var sk = BranchSkeletonLib.GrowSkeleton(s, 1L);
            Comprobar.Test("misma semilla, mismo árbol; otra, otro", () =>
            {
                var again = BranchSkeletonLib.GrowSkeleton(s, 1L);
                var other = BranchSkeletonLib.GrowSkeleton(s, 2L);
                Comprobar.Expect(D.Build(new DartList<double>(), l1_ =>
                {
                    foreach (var n in again.Nodes)
                    {
                        l1_.Add(n.P.X);
                    }
                }), D.Build(new DartList<double>(), l2_ =>
                {
                    foreach (var n in sk.Nodes)
                    {
                        l2_.Add(n.P.X);
                    }
                }));
                Comprobar.Expect((other.Nodes.Length == sk.Nodes.Length) && (D.Eq(((BranchNode)(object)other.Nodes.Last).P, ((BranchNode)(object)sk.Nodes.Last).P)), Comprobar.IsFalse);
            });
            Comprobar.Test("un solo tronco desde el pie y muchas puntas en la copa", () =>
            {
                Comprobar.Expect(((BranchNode)(object)sk.Nodes.First).Parent, -1L);
                Comprobar.Expect(sk.Nodes.Where((BranchNode n) => n.Parent < 0), Comprobar.HasLength(1L));
                var tips = sk.Tips.ToList();
                Comprobar.Expect(tips.Length, Comprobar.GreaterThan(30L));
                foreach (long i in tips)
                {
                    // Las puntas, arriba del arranque de la copa.
                    Comprobar.Expect(sk.Nodes[i].P.Y, Comprobar.GreaterThan(s.CrownBottom * 0.8));
                }
            });
            Comprobar.Test("regla de Leonardo: r^2,5 del padre = suma de los hijos", () =>
            {
                long @checked = 0;
                foreach (var n in sk.Nodes)
                {
                    if (n.Children.Length < 2 || n.P.Y < 1L)
                    {
                        continue;
                    }
                    double sum = n.Children.Fold(0.0, (double a, long c) => a + D.Pow(sk.Nodes[c].Radius, 2.5));
                    Comprobar.Expect(D.Pow(n.Radius, 2.5), Comprobar.CloseTo(sum, sum * 0.02));
                    @checked++;
                }
                Comprobar.Expect(@checked, Comprobar.GreaterThan(10L));
                // Del pie a la punta, más fino.
                Comprobar.Expect(((BranchNode)(object)sk.Nodes.First).Radius, Comprobar.GreaterThan(s.TipRadius * 5L));
            });
            Comprobar.Test("sin rizos: ninguna rama vuelve hacia atrás (> ~110°)", () =>
            {
                for (long seed = 1; seed <= 4; seed++)
                {
                    var k = BranchSkeletonLib.GrowSkeleton(s, seed);
                    foreach (var n in k.Nodes)
                    {
                        if (n.Parent < 0)
                        {
                            continue;
                        }
                        var par = k.Nodes[n.Parent];
                        if (par.Parent < 0)
                        {
                            continue;
                        }
                        var a = (par.P - k.Nodes[par.Parent].P).Normalized();
                        var b = (n.P - par.P).Normalized();
                        Comprobar.Expect(a.Dot(b), Comprobar.GreaterThan(-0.35), reason: $"semilla {seed}");
                    }
                }
            });
            Comprobar.Test("la base del tronco queda bajo el piso", () => { Comprobar.Expect(((BranchNode)(object)sk.Nodes.First).P.Y, Comprobar.LessThan(0L)); });
            Comprobar.Test("las raíces se abren al pie y se hunden", () =>
            {
                Comprobar.Expect(sk.Roots, Comprobar.HasLength(s.Roots));
                foreach (var r in sk.Roots)
                {
                    Comprobar.Expect((((Vector3, double))(object)r.Last).Item1.Y, Comprobar.LessThan(0L));
                    Comprobar.Expect((((Vector3, double))(object)r.Last).Item2, Comprobar.LessThan((((Vector3, double))(object)r.First).Item2));
                    double reach = System.Math.Sqrt((((Vector3, double))(object)r.Last).Item1.X * (((Vector3, double))(object)r.Last).Item1.X + (((Vector3, double))(object)r.Last).Item1.Z * (((Vector3, double))(object)r.Last).Item1.Z);
                    // Más allá del pie ya ensanchado (×1,9).
                    Comprobar.Expect(reach, Comprobar.GreaterThan(((BranchNode)(object)sk.Nodes.First).Radius * 1.3));
                }
            });
            Comprobar.Test("la malla de corteza: triángulos acotados y hacia afuera", () =>
            {
                var m = BranchSkeletonLib.BuildSkeletonMesh(sk);
                Comprobar.Expect(m.TriangleCount, Comprobar.InInclusiveRange(1200L, 2600L));
                long @out = 0;
                long total = 0;
                for (long t = 0; t < m.Indices.Length; t += 3L)
                {
                    var a = m.Position((long)m.Indices[t]);
                    var b = m.Position((long)m.Indices[t + 1]);
                    var c = m.Position((long)m.Indices[t + 2]);
                    var n = (b - a).Cross(c - a);
                    if (n.Length2 < 1e-14)
                    {
                        continue;
                    }
                    total++;
                    if (n.Dot(m.Normal((long)m.Indices[t]) + m.Normal((long)m.Indices[t + 1]) + m.Normal((long)m.Indices[t + 2])) > 0L)
                    {
                        @out++;
                    }
                }
                Comprobar.Expect((double)@out / total, Comprobar.GreaterThan(0.95));
            });
        });
    }
}
