// Traducido de test/features/combat/lunge_reach_test.dart.
#nullable disable
namespace Worldloom.Test.Features.Combat;

public static partial class LungeReachTestLib
{

    /// <summary>
    /// `combate.md` §18.8: el cuerpo de verdad llega a tocar en el tiempo del
    /// golpe (lo mide el controlador contra su cuerpo real).
    /// </summary>
    public static void MainOf()
    {
        Comprobar.Test("desde su distancia, en biteTime el cuerpo queda a su alcance", () =>
        {
            var species = D.Build(new DartList<SpeciesDef>(), l1_ =>
            {
                foreach (var s in CreatureFamilyLib.CodexSpecies)
                {
                    if (s.Implemented && (s.LegCount == 4))
                    {
                        l1_.Add(s);
                    }
                }
            }).Take(4L);
            foreach (var s in species)
            {
                var g = CreatureGenome.Create(s, 2L);
                var b = new CreatureBody(g, position: new Vector3(default(Vector3.CtorZero)));
                for (long i = 0; i < 120; i++)
                {
                    b.Step((double)1L / 60L);
                }
                var f = new Fighter(new Combatant(id: "w0", side: Side.Wild, species: s.Number, seed: 2L, level: 3L, elements: new DartList<CreatureElement>(), maxHp: 50L, atk: 5.0, def: 5.0, spd: 5.0, techniques: new DartList<string>()), size: g.Size);
                var me = b.Center + Vector3.Create(0.0, 0.0, f.StrikeGap + 0.01);
                var goal = me - Vector3.Create(0.0, 0.0, f.PlayerTouchGap);
                double speed = System.Math.Max(8.0, ((f.StrikeGap - f.PlayerTouchGap) / ActionFight.BiteTime) * 1.3);
                for (double t = 0.0; t < ActionFight.BiteTime; t += (double)1L / 60L)
                {
                    b.AccelScale = CreatureBody.DashAccel;
                    var to = goal - b.Center;
                    to.Y = 0.0;
                    double dist = to.Length;
                    double v = System.Math.Min(speed, dist * 12L);
                    b.DesiredVelocity.SetFrom((dist < 0.15) ? new Vector3(default(Vector3.CtorZero)) : to * (v / dist));
                    b.Step((double)1L / 60L);
                }
                var flat = me - b.Center;
                flat.Y = 0.0;
                Comprobar.Expect(flat.Length, Comprobar.LessThanOrEqualTo(f.ContactReach + 0.3), reason: s.Name);
                // Y lo que se ve llega al cuerpo del jugador (`golpes_reales.md` §3.6).
                double gap = DartDouble.Infinity;
                foreach (var it2_ in b.HitSpheres())
                {
                    var at = it2_.Item2;
                    double r = it2_.Item3;
                    double d = Vector3.Create(at.X - me.X, 0.0, at.Z - me.Z).Length;
                    gap = System.Math.Min(gap, d - r - BodyContact.PlayerRadius);
                }
                Comprobar.Expect(gap, Comprobar.LessThanOrEqualTo(0.4), reason: $"{s.Name}: no me toca");
            }
        });
    }
}
