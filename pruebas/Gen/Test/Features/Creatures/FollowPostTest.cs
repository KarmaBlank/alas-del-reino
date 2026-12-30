// Traducido de test/features/creatures/follow_post_test.dart.
#nullable disable
namespace Worldloom.Test.Features.Creatures;

public static partial class FollowPostTestLib
{

    /// <summary>`criaturas.md` §7.2.1: «que se acerque, pero no tan cerca».</summary>
    public static void MainOf()
    {
        var up = Vector3.Create(0.0, 1.0, 0.0);
        var me = Vector3.Create(0.0, 100.0, 0.0);
        var still = new Vector3(default(Vector3.CtorZero));
        Vector3 goal(Vector3 center, Vector3 velocity = null, double? gap = default)
        {
            return FollowPost.Goal(me: me, up: up, velocity: velocity ?? still, center: center, gap: gap ?? ((center - me).Length - 0.5), dist: FollowPost.Distance(1.0, 1.0));
        }
        Comprobar.Test("su puesto deja el borde de su cuerpo a ≥ 0,8 u (~2,7 m)", () =>
        {
            foreach (double size in DartList<double>.Of(new double[] { 0.4, 1.0, 2.0, 3.0 }))
            {
                foreach (double half in DartList<double>.Of(new double[] { 0.3, 1.0, 2.5 }))
                {
                    double d = FollowPost.Distance(size, half);
                    Comprobar.Expect(d - half, Comprobar.GreaterThanOrEqualTo(FollowPost.MinGap - 1e-9));
                }
            }
        });
        Comprobar.Test("quieto: no te rodea aunque gires (se queda donde está)", () =>
        {
            // Delante de ti a 3 u: antes daba la vuelta para quedar detrás.
            Comprobar.Expect(goal(me + Vector3.Create(3.0, 0.0, 0.0)), Comprobar.IsNull);
            Comprobar.Expect(goal(me + Vector3.Create(0.0, 0.0, -3.0)), Comprobar.IsNull);
        });
        Comprobar.Test("quieto y lejos: viene derecho y para en su lado, no a tu lado", () =>
        {
            var from = me + Vector3.Create(20.0, 0.0, 5.0);
            var g = goal(from);
            double dist = FollowPost.Distance(1.0, 1.0);
            Comprobar.Expect(g.DistanceTo(me), Comprobar.CloseTo(dist, 1e-5));
            // En la misma dirección desde ti que donde estaba.
            var a = (g - me);
            a.Normalize();
            var b = (from - me);
            b.Normalize();
            Comprobar.Expect(a.Dot(b), Comprobar.CloseTo(1L, 1e-5));
        });
        Comprobar.Test("quieto y tú te le acercas (a montarla): no se aparta", () =>
        {
            Comprobar.Expect(goal(me + Vector3.Create(1.0, 0.0, 0.0), gap: 0.2), Comprobar.IsNull);
        });
        Comprobar.Test("caminando: detrás de hacia donde vas, del costado en que está", () =>
        {
            var v = Vector3.Create(0.0, 0.0, 3.0);
            // hacia +z
            double dist = FollowPost.Distance(1.0, 1.0);
            foreach (double sx in DartList<double>.Of(new double[] { -1.0, 1.0 }))
            {
                var g = goal(me + Vector3.Create(sx * 4L, 0.0, 0.0), velocity: v);
                var rel = g - me;
                Comprobar.Expect(rel.Z, Comprobar.CloseTo(-dist, 1e-5), reason: "detrás");
                Comprobar.Expect(D.Sign(rel.X), sx, reason: "no cruza por delante");
                Comprobar.Expect(rel.Length, Comprobar.GreaterThan(dist));
            }
        });
        Comprobar.Test("el borde más cercano del cuerpo, en planta (lomo alto)", () =>
        {
            var pos = DartList<double>.Of(new double[] { 0.0, 102.0, 3.0, 0.0, 102.0, 2.0, 0.0, 102.0, 1.0 });
            var (i, gap) = MountPickup.NearestLink(DartTyped.Float64ListFromList(pos), DartTyped.Float64ListFromList(DartList<double>.Of(new double[] { 0.4, 0.5, 0.3 })), me);
            Comprobar.Expect(i, 2L);
            Comprobar.Expect(gap, Comprobar.CloseTo(0.7, 1e-6));
            Comprobar.Expect(gap, Comprobar.LessThan(System.Math.Sqrt(1L + 4L) - 0.3));
        });
    }
}
