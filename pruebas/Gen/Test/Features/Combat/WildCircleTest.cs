// Traducido de test/features/combat/wild_circle_test.dart.
#nullable disable
namespace Worldloom.Test.Features.Combat;

public static partial class WildCircleTestLib
{
    public const double Dt = 0.016666666666666666;
    public const double R = 12500.0;

    /// <summary>
    /// `combate.md` §18.2: la salvaje ronda de frente, no te rodea (si te
    /// rodea, el bloqueo de frente no sirve).
    /// </summary>
    public static void MainOf()
    {
        Comprobar.Test("una salvaje no te rodea: queda en ~45° de donde empezó", () =>
        {
            foreach (long seed in DartList<long>.Of(new long[] { 1L, 2L, 3L, 4L, 5L }))
            {
                var c = new Combatant(id: "w0", side: Side.Wild, species: 2L, seed: seed, level: 3L, elements: DartList<CreatureElement>.Unmodifiable(new CreatureElement[] { CreatureElement.Fire }), maxHp: 5000L, atk: 5.0, def: 0.0, spd: 6.0, techniques: new DartList<string>());
                var f = new ActionFight(zoneId: 1L, wild: DartList<Fighter>.Of(new Fighter[] { new Fighter(c, size: 1.0) }), seed: seed);
                f.FirstStrikePending = false;
                f.Join("a");
                var me = Vector3.Create(0.0, WildCircleTestLib.R, 0.0);
                var w = f.Fighters["w0"];
                w.Pos.SetValues(0.0, WildCircleTestLib.R, 3.0);
                double widest = 0.0;
                for (long i = 0; i < 60L * 20L; i++)
                {
                    f.Players["a"].Pos.SetFrom(me);
                    f.Step(WildCircleTestLib.Dt);
                    var to = w.Goal - w.Pos;
                    double step = w.Speed * WildCircleTestLib.Dt;
                    w.Pos.Add((to.Length > step) ? to.Normalized() * step : to);
                    double ang = System.Math.Abs(System.Math.Atan2(w.Pos.X, w.Pos.Z));
                    if (ang > widest)
                    {
                        widest = ang;
                    }
                }
                Comprobar.Expect((widest * 180L) / System.Math.PI, Comprobar.LessThan(45L), reason: $"semilla {seed}");
            }
        });
    }
}
