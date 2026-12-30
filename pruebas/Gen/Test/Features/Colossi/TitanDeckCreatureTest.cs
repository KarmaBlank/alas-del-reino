// Traducido de test/features/colossi/titan_deck_creature_test.dart.
#nullable disable
namespace Worldloom.Test.Features.Colossi;

public static partial class TitanDeckCreatureTestLib
{
    public const double _r = 12500.0;

    /// <summary>
    /// Criaturas paradas en el lomo de un titán que camina y dobla
    /// (`colosales.md` §12.6.4; pedido del dueño, 2026-12-13: «las criaturas
    /// y el ave, al subirse a un titán, tiemblan o resbalan mucho»). Como
    /// `CreatureController._decksMoved`: cada paso del titán la criatura va
    /// con el movimiento del lomo en su punto ([ColossusCollider.deckMotion]).
    /// Antes recibía el paso del viajero (y solo si él iba encima).
    /// </summary>
    public static void MainOf()
    {
        var kinds = CreatureFamilyLib.CodexSpecies.Where((SpeciesDef s) => s.Implemented && (s.Plan != BodyPlan.Bird) && (!s.Aquatic) && (s.Plan != BodyPlan.Fish) && (s.Plan != BodyPlan.Manta)).Take(3L).ToList();
        // Cuánto resbala (u, en el marco del lomo) en [seconds] s quieta a
        // 0,6 del radio. [rule]: 'nueva' (su punto), 'vieja' (el paso del
        // viajero, parado en el centro) o 'nada' (sin viajero encima).
        (double Jerk, double Slide, double Turned) stand(SpeciesDef s, string rule, double seconds = 120.0)
        {
            var kind = ColossusKind.Tortuga;
            var from = Vector3.Create(0.0, 1.0, 0.0);
            double a = 1500L / TitanDeckCreatureTestLib._r;
            var mid = Vector3.Create(System.Math.Sin(a), System.Math.Cos(a), 0.0);
            // Dobla 70° en el medio: ahí se nota el giro del lomo.
            var end = (mid + (((Vector3.Create(System.Math.Cos(a), -System.Math.Sin(a), 0.0) * System.Math.Cos(1.22)) + (Vector3.Create(0.0, 0.0, 1.0) * System.Math.Sin(1.22))) * (1500L / TitanDeckCreatureTestLib._r))).Normalized();
            var w = new ColossusWalker(new ColossusRoute(DartList<Vector3>.Of(new Vector3[] { from, mid, end }), TitanDeckCreatureTestLib._r), (Vector3 _1) => TitanDeckCreatureTestLib._r, scale: kind.Scale);
            var col = new ColossusCollider(kind);
            // Hasta cerca de la vuelta.
            while (w.Center.Normalized().AngleTo(mid) * TitanDeckCreatureTestLib._r > 60L)
            {
                w.Update((double)1L / 30L);
            }
            col.Update(w);
            double sc = kind.Scale;
            Vector3 deckAt(Vector3 p)
            {
                var pose = col.Pose;
                var l = pose.ToLocal(p);
                double h = col.DeckHeight(l.X, l.Z) ?? 0.0;
                return pose.ToWorld(Vector3.Create(l.X, h, l.Z));
            }
            double lx = kind.ShellW * sc * 0.6 * 0.6;
            double lz = kind.ShellL * sc * 0.6 * 0.8;
            var start = deckAt(col.Pose.ToWorld(Vector3.Create(lx, 0.0, lz)));
            var g = CreatureGenome.Create(s, 7L);
            var body = new CreatureBody(g, position: start, ground: LocalGround.Fit(start, deckAt, up: col.Pose.Up));
            body.FootQuery = deckAt;
            body.GroundSource = (Vector3 p, double reach) => LocalGround.Fit(p, deckAt, up: col.Pose.Up, reach: reach);
            // El viajero, en el centro del lomo.
            var me = deckAt(col.Pose.ToWorld(Vector3.Create(0.0, 0.0, 0.0)));
            const double dt = 0.03333333333333333;
            DartList<Vector3> local = new DartList<Vector3>();
            var heading0 = w.Forward.Clone();
            for (long i = 0; i < (seconds / dt); i++)
            {
                var before = col.Pose;
                if (rule != "quieto")
                {
                    w.Update(dt);
                    col.Update(w);
                }
                switch (rule)
                {
                    case "nueva":
                        var m = col.DeckMotion(body.Center, before, above: g.Size * 2L + 1L);
                        if (m is not null)
                        {
                            body.CarryEach((Vector3 p) => col.DeckMotion(p, before, above: 1e9) ?? m);
                        }
                        break;
                    case "vieja":
                        var step = col.Carry(me, before) - me;
                        me = me + step;
                        body.Carry(step);
                        break;
                }
                body.Step(dt);
                if (body.Speed < 0.2)
                {
                    body.SettleFeet();
                }
                if (i * dt > 2L)
                {
                    local.Add(col.Pose.ToLocal(body.Center));
                }
            }
            var jerks = D.Build(new DartList<double>(), l1_ =>
            {
                for (long i = 2; i < local.Length; i++)
                {
                    l1_.Add((local[i] - (local[i - 1] * 2.0) + local[i - 2]).Length);
                }
            });
            return (Jerk: jerks.Reduce(System.Math.Max), Slide: ((Vector3)(object)local.Last).DistanceTo(((Vector3)(object)local.First)), Turned: (heading0.AngleTo(w.Forward) * 180L) / System.Math.PI);
        }
        foreach (var s in kinds)
        {
            Comprobar.Test($"{s.Name}: firme en el lomo mientras el titán dobla", () =>
            {
                (double Jerk, double Slide, double Turned) now = stand(s, "nueva");
                (double Jerk, double Slide, double Turned) old = stand(s, "vieja");
                (double Jerk, double Slide, double Turned) none = stand(s, "nada");
                (double Jerk, double Slide, double Turned) still = stand(s, "quieto");
                D.Print(($"{s.Name}: giró {D.ToStringAsFixed(now.Turned, 0L)}°; resbala " + $"nueva {D.ToStringAsFixed((now.Slide * 1000L), 1L)} mm, " + $"vieja {D.ToStringAsFixed(old.Slide, 2L)} u, " + $"sin viajero {D.ToStringAsFixed(none.Slide, 0L)} u, " + $"titán quieto {D.ToStringAsFixed((still.Slide * 1000L), 1L)} mm; " + $"temblor nueva {D.ToStringAsFixed((now.Jerk * 1000L), 2L)} mm, " + $"vieja {D.ToStringAsFixed((old.Jerk * 1000L), 2L)} mm"));
                Comprobar.Expect(now.Turned, Comprobar.GreaterThan(20L), reason: "la prueba no dobla");
                // Lo que se mueve la criatura sobre el lomo, quieta: < 25 cm en
                // 118 s (~1 mm/s: se reacomoda en sus patas mientras el lomo se
                // mece; antes resbalaba ~125 u y, sin el viajero encima, se quedaba
                // atrás cientos de u).
                Comprobar.Expect(now.Slide, Comprobar.LessThan(0.25));
                Comprobar.Expect(old.Slide, Comprobar.GreaterThan(now.Slide * 10L));
                Comprobar.Expect(now.Jerk, Comprobar.LessThan(0.01));
            });
        }
    }
}
