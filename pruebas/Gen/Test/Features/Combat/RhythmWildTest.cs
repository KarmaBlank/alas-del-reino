// Traducido de test/features/combat/rhythm_wild_test.dart.
#nullable disable
namespace Worldloom.Test.Features.Combat;

public static partial class RhythmWildTestLib
{
    public const double Dt = 0.016666666666666666;
    public const double R = 12500.0;

    public static Fighter RhythmWild()
    {
        var c = new Combatant(id: "w0", side: Side.Wild, species: 2L, seed: 3L, level: 3L, elements: DartList<CreatureElement>.Unmodifiable(new CreatureElement[] { CreatureElement.Water }), maxHp: 500L, atk: 5.0, def: 0.0, spd: 6.0, techniques: new DartList<string>());
        var o1_ = new Fighter(c, size: 1.0);
        o1_.Rhythm = true;
        return o1_;
    }

    public static void MainOf()
    {
        Comprobar.Test("la de ritmo muerde cada 2,5 s exactos y no se va de su sitio (§18.10)", () =>
        {
            var f = new ActionFight(zoneId: 1L, wild: DartList<Fighter>.Of(new Fighter[] { RhythmWildTestLib.RhythmWild() }), seed: 1L);
            f.FirstStrikePending = false;
            f.Join("a");
            var me = Vector3.Create(0.0, RhythmWildTestLib.R, 0.0);
            var w = f.Fighters["w0"];
            w.Pos.SetValues(0.0, RhythmWildTestLib.R, 3.0);
            DartList<double> hits = new DartList<double>();
            DartList<double> windupAt = new DartList<double>();
            double t = 0.0;
            double farthest = 0.0;
            var prev = w.State;
            for (long i = 0; i < 60L * 11L; i++)
            {
                f.Players["a"].Pos.SetFrom(me);
                f.Step(RhythmWildTestLib.Dt);
                t += RhythmWildTestLib.Dt;
                if ((w.State == BrainState.Windup) && (prev != BrainState.Windup))
                {
                    windupAt.Add(t);
                }
                prev = w.State;
                var to = w.Goal - w.Pos;
                double step = w.Speed * RhythmWildTestLib.Dt;
                w.Pos.Add((to.Length > step) ? to.Normalized() * step : to);
                var off = w.Pos - Vector3.Create(0.0, RhythmWildTestLib.R, 3.0);
                if (off.Length > farthest)
                {
                    farthest = off.Length;
                }
                foreach (var e in f.Events)
                {
                    if ((e.Kind == FightEventKind.Impact) && (e.Actor == "w0"))
                    {
                        hits.Add(t);
                        Comprobar.Expect(e.Text, Comprobar.IsEmpty, reason: "nunca técnica");
                        Comprobar.Expect(w.LastMove, Comprobar.Same(WildMoves.Bite));
                    }
                }
                f.Events.Clear();
            }
            Comprobar.Expect(hits.Length, 4L);
            for (long k = 0; k < hits.Length; k++)
            {
                Comprobar.Expect(hits[k], Comprobar.CloseTo((k + 1) * ActionFight.RhythmPeriod, RhythmWildTestLib.Dt + 1e-9));
            }
            // La preparación empieza 0,8 s + el tirón antes de cada golpe.
            for (long k = 0; k < 4; k++)
            {
                Comprobar.Expect(windupAt[k], Comprobar.CloseTo((k + 1) * ActionFight.RhythmPeriod - ActionFight.RhythmWindup - ActionFight.BiteTime, RhythmWildTestLib.Dt + 1e-9));
            }
            // Clavada: nunca se mueve de su sitio (solo gira).
            Comprobar.Expect(farthest, Comprobar.LessThan(1e-6));
        });
        Comprobar.Test("viaja en la sala con su compás", () =>
        {
            var w = RhythmWildTestLib.RhythmWild();
            w.RhythmT = 1.7;
            w.Home.SetValues(1.0, 2.0, 3.0);
            var back = Fighter.FromJson(w.ToJson());
            Comprobar.Expect(back.Rhythm, Comprobar.IsTrue);
            Comprobar.Expect(back.RhythmT, 1.7);
            Comprobar.Expect(back.Home, Vector3.Create(1.0, 2.0, 3.0));
            Comprobar.Expect(Fighter.FromJson(new Fighter(w.C).ToJson()).Rhythm, Comprobar.IsFalse);
        });
        Comprobar.Test("la línea del registro", () =>
        {
            Comprobar.Expect(RhythmLog.Line(t: 5.0, result: RhythmResult.Blocked, damage: 1.25, staminaBefore: 80.0, staminaAfter: 66.0), "golpe t=5.00 s → bloqueado, daño 1.3, estamina 80 → 66");
            Comprobar.Expect(RhythmResult.Values.Map((System.Func<RhythmResult, string>)((RhythmResult v) => v.Label)), DartList<string>.Of(new string[] { "bloqueado", "parry", "esquivado", "recibido", "fuera de alcance" }));
        });
        Comprobar.Test("si te alejas, se pone a 3 u de ti y vuelve a pegarte (§18.15)", () =>
        {
            var f = new ActionFight(zoneId: 1L, wild: DartList<Fighter>.Of(new Fighter[] { RhythmWildTestLib.RhythmWild() }), seed: 1L);
            f.FirstStrikePending = false;
            f.Join("a");
            var w = f.Fighters["w0"];
            w.Pos.SetValues(0.0, RhythmWildTestLib.R, 3.0);
            // Te fuiste a 7 u del otro lado.
            var me = Vector3.Create(0.0, RhythmWildTestLib.R, -4.0);
            long inReach = 0;
            for (long i = 0; i < 60L * 6L; i++)
            {
                f.Players["a"].Pos.SetFrom(me);
                f.Step(RhythmWildTestLib.Dt);
                var to = w.Goal - w.Pos;
                double step = w.Speed * RhythmWildTestLib.Dt;
                w.Pos.Add((to.Length > step) ? to.Normalized() * step : to);
                foreach (var e in f.Events)
                {
                    if ((e.Kind == FightEventKind.Impact) && w.Pos.DistanceTo(me) <= ActionFight.RhythmReach)
                    {
                        inReach++;
                    }
                }
                f.Events.Clear();
            }
            Comprobar.Expect(w.Pos.DistanceTo(me), Comprobar.CloseTo(ActionFight.RhythmGap, 0.1));
            Comprobar.Expect(inReach, Comprobar.GreaterThanOrEqualTo(2L));
        });
        Comprobar.Test("nunca se cansa: a la de ritmo se le repone el aguante", () =>
        {
            var f = new ActionFight(zoneId: 1L, wild: DartList<Fighter>.Of(new Fighter[] { RhythmWildTestLib.RhythmWild() }), seed: 1L);
            f.FirstStrikePending = false;
            f.Join("a");
            var w = f.Fighters["w0"];
            w.Pos.SetValues(0.0, RhythmWildTestLib.R, 3.0);
            f.Players["a"].Pos.SetValues(0.0, RhythmWildTestLib.R, 0.0);
            for (long i = 0; i < 200; i++)
            {
                f.PlayerHit("a", "w0", new PlayerHit(@base: 60.0));
                f.Step(RhythmWildTestLib.Dt);
                Comprobar.Expect(w.Tired, Comprobar.IsFalse);
            }
            Comprobar.Expect(f.Result, Comprobar.IsNull);
        });
        Comprobar.Test("el registro dice cuánto hacía que alzaste el escudo", () =>
        {
            (double Damage, RhythmResult Result, double StaminaAfter, double StaminaBefore, double T) @base = (Damage: 0.0, Result: RhythmResult.Parried, StaminaAfter: 80.0, StaminaBefore: 80.0, T: 5.0);
            Comprobar.Expect(RhythmLog.Line(t: @base.T, result: @base.Result, damage: @base.Damage, staminaBefore: @base.StaminaBefore, staminaAfter: @base.StaminaAfter, guard: 0.12, armed: true, withGuard: true), Comprobar.EndsWith(", escudo arriba hace 0.12 s (parry armado)"));
            Comprobar.Expect(RhythmLog.Line(t: @base.T, result: RhythmResult.Hit, damage: 2.0, staminaBefore: 80.0, staminaAfter: 80.0, withGuard: true), Comprobar.EndsWith(", escudo abajo"));
        });
    }
}
