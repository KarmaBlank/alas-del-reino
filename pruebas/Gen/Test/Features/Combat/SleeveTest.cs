// Traducido de test/features/combat/sleeve_test.dart.
#nullable disable
namespace Worldloom.Test.Features.Combat;

public static partial class SleeveTestLib
{

    /// <summary>`combate.md` §18.7: la manga nunca se estira por la vista.</summary>
    public static void MainOf()
    {
        WeaponPose at(SwingKind k, MeleePhase phase, double progress)
        {
            var m = new Melee();
            m.Swing = k;
            m.Phase = phase;
            var (wu, a, r) = Melee.Timings.Get(k).Value;
            m.T = progress * ((double)(phase switch
            {
                var c1_ when c1_ == MeleePhase.Windup => wu,
                var c2_ when c2_ == MeleePhase.Active => a,
                _ => r,
            }));
            return WeaponPose.Of(m);
        }
        Comprobar.Test("en todo golpe y fase, el antebrazo queda abajo a la derecha", () =>
        {
            foreach (var k in SwingKind.Values)
            {
                foreach (var ph in MeleePhase.Values)
                {
                    for (long i = 0; i <= 20; i++)
                    {
                        var arm = HandView.WeaponArm(at(k, ph, (double)i / 20));
                        var @fixed = HandView.SleeveFix(arm) * arm;
                        var e = Vector3.Create(0.0, 0.0, -1.0);
                        e.ApplyQuaternion(@fixed);
                        Comprobar.Expect(HandView.SleeveMargin(e), Comprobar.GreaterThanOrEqualTo(-1e-6), reason: $"{D.S(k)} {D.S(ph)} {D.S((double)i / 20)}: codo {D.S(e)}");
                        // El arma, con el inverso en el puño, apunta igual que antes.
                        var tip = Vector3.Create(0.0, -1.0, 0.0);
                        tip.ApplyQuaternion(arm * HandView.ItemInFist);
                        var tip2 = Vector3.Create(0.0, -1.0, 0.0);
                        tip2.ApplyQuaternion(@fixed * (@fixed.Conjugated() * arm * HandView.ItemInFist));
                        Comprobar.Expect((tip - tip2).Length, Comprobar.LessThan(1e-6));
                    }
                }
            }
        });
        Comprobar.Test("en guardia no corrige nada", () =>
        {
            var arm = HandView.WeaponArm(WeaponPose.Rest);
            var fix = HandView.SleeveFix(arm);
            Comprobar.Expect(System.Math.Abs(fix.W), Comprobar.CloseTo(1L, 1e-9));
        });
        // §18.32: el martillo y el pico alzados llevaban el codo arriba y la
        // manga tapaba media vista.
        Comprobar.Test("en el golpe de trabajo la manga tampoco cruza la vista", () =>
        {
            long outside = 0;
            foreach (bool overhead in DartList<bool>.Of(new bool[] { true, false }))
            {
                foreach (bool tool in DartList<bool>.Of(new bool[] { true, false }))
                {
                    foreach (bool hit in DartList<bool>.Of(new bool[] { true, false }))
                    {
                        for (long i = 0; i <= 40; i++)
                        {
                            double t = (ChopSwing.Duration * i) / 40L;
                            var c = new ChopPose();
                            ChopSwing.Pose(t, hit, c);
                            double pitch = overhead ? (c.Sweep - ChopSwing.Guard) * 0.9 : 0.0;
                            double yaw = (overhead ? ChopSwing.Guard : c.Sweep) * 0.8;
                            var arm = HandView.SwingArm(c.Raise, pitch, yaw, overhead: overhead, tool: tool);
                            var raw = Vector3.Create(0.0, 0.0, -1.0);
                            raw.ApplyQuaternion(arm);
                            if (HandView.SleeveMargin(raw) < 0L)
                            {
                                outside++;
                            }
                            var @fixed = HandView.SleeveFix(arm) * arm;
                            var e = Vector3.Create(0.0, 0.0, -1.0);
                            e.ApplyQuaternion(@fixed);
                            Comprobar.Expect(HandView.SleeveMargin(e), Comprobar.GreaterThanOrEqualTo(-1e-6), reason: $"overhead {D.S(overhead)} tool {D.S(tool)} t {D.S(t)}: codo {D.S(e)}");
                            Quaternion inFist = tool ? HandView.ToolInFist : HandView.ItemInFist;
                            var tip = Vector3.Create(0.0, -1.0, 0.0);
                            tip.ApplyQuaternion(arm * inFist);
                            var tip2 = Vector3.Create(0.0, -1.0, 0.0);
                            tip2.ApplyQuaternion(@fixed * (@fixed.Conjugated() * arm * inFist));
                            Comprobar.Expect((tip - tip2).Length, Comprobar.LessThan(1e-6));
                        }
                    }
                }
            }
            // Sin la corrección, algún momento del golpe sacaba el codo del cono.
            Comprobar.Expect(outside, Comprobar.GreaterThan(0L));
        });
    }
}
