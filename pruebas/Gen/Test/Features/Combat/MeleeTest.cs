// Traducido de test/features/combat/melee_test.dart.
#nullable disable
namespace Worldloom.Test.Features.Combat;

public static partial class MeleeTestLib
{
    public const double Dt = 0.016666666666666666;

    /// <summary>Corre [m] [seconds] con los botones dados; junta los golpes.</summary>
    public static DartList<MeleeStrike> Run(Melee m, double seconds, bool attack = false, bool block = false)
    {
        DartList<MeleeStrike> @out = new DartList<MeleeStrike>();
        long n = D.Round((seconds / MeleeTestLib.Dt));
        for (long i = 0; i < n; i++)
        {
            var s = m.Step(MeleeTestLib.Dt, attack: attack, block: block);
            if (s is not null)
            {
                @out.Add(s);
            }
        }
        return @out;
    }

    /// <summary>Un clic corto (0,05 s apretado y se suelta).</summary>
    public static DartList<MeleeStrike> Click(Melee m)
    {
        return D.Build(new DartList<MeleeStrike>(), l1_ =>
        {
            l1_.AddAll(MeleeTestLib.Run(m, 0.05, attack: true));
            l1_.AddAll(MeleeTestLib.Run(m, MeleeTestLib.Dt));
        });
    }

    public static void MainOf()
    {
        Comprobar.Group("paso fijo", () =>
        {
            Comprobar.Test("reparte el tiempo en pasos iguales", () =>
            {
                var s = new CombatStep();
                long n = 0;
                for (long i = 0; i < 30; i++)
                {
                    n += s.Take((double)1L / 30L);
                }
                Comprobar.Expect(n, Comprobar.CloseTo(60L, 1L));
            });
            Comprobar.Test("el mismo combo da lo mismo a 30 y a 144 FPS", () =>
            {
                DartList<SwingKind> play(double frame)
                {
                    var m = new Melee(Weapons.Of(CombatItems.Espada));
                    var step = new CombatStep();
                    DartList<SwingKind> @out = new DartList<SwingKind>();
                    double t = 0.0;
                    while (t < 1.6)
                    {
                        bool held = (D.Mod(t, 0.3)) < 0.05;
                        for (long i = step.Take(frame); i > 0; i--)
                        {
                            var s = m.Step(MeleeTestLib.Dt, attack: held, block: false);
                            if (s is not null)
                            {
                                @out.Add(s.Kind);
                            }
                        }
                        t += frame;
                    }
                    return @out;
                }
                Comprobar.Expect(play((double)1L / 30L), play((double)1L / 144L));
            });
        });
        Comprobar.Group("combo débil (§4.2)", () =>
        {
            Comprobar.Test("tres golpes encolados: 1, 2 y 3", () =>
            {
                var m = new Melee(Weapons.Of(CombatItems.Espada));
                DartList<MeleeStrike> hits = new DartList<MeleeStrike>();
                hits.AddAll(MeleeTestLib.Click(m));
                hits.AddAll(MeleeTestLib.Run(m, 0.1));
                hits.AddAll(MeleeTestLib.Click(m));
                // encola durante el golpe o el reposo
                hits.AddAll(MeleeTestLib.Run(m, 0.3));
                hits.AddAll(MeleeTestLib.Click(m));
                hits.AddAll(MeleeTestLib.Run(m, 1.0));
                Comprobar.Expect(hits.Map((System.Func<MeleeStrike, SwingKind>)((MeleeStrike h) => h.Kind)), DartList<SwingKind>.Of(new SwingKind[] { SwingKind.Light1, SwingKind.Light2, SwingKind.Light3 }));
                Comprobar.Expect(((MeleeStrike)(object)hits.Last).DamageMult, 1.4);
                Comprobar.Expect(((MeleeStrike)(object)hits.Last).PoiseMult, 1.6);
            });
            Comprobar.Test("sin clic en 0,45 s vuelve al golpe 1", () =>
            {
                var m = new Melee();
                var first = D.Build(new DartList<MeleeStrike>(), l2_ =>
                {
                    l2_.AddAll(MeleeTestLib.Click(m));
                    l2_.AddAll(MeleeTestLib.Run(m, 1.0));
                });
                var again = D.Build(new DartList<MeleeStrike>(), l3_ =>
                {
                    l3_.AddAll(MeleeTestLib.Click(m));
                    l3_.AddAll(MeleeTestLib.Run(m, 0.5));
                });
                Comprobar.Expect(((MeleeStrike)(object)first.Single).Kind, SwingKind.Light1);
                Comprobar.Expect(((MeleeStrike)(object)again.Single).Kind, SwingKind.Light1);
            });
            Comprobar.Test("un arma lenta tarda más en cortar", () =>
            {
                double timeToStrike(string id)
                {
                    var m = new Melee(Weapons.Of(id));
                    m.Step(MeleeTestLib.Dt, attack: true, block: false);
                    double t = 0.0;
                    while (m.Step(MeleeTestLib.Dt, attack: false, block: false) is null)
                    {
                        t += MeleeTestLib.Dt;
                        if (t > 2L)
                        {
                            break;
                        }
                    }
                    return t;
                }
                Comprobar.Expect(timeToStrike(CombatItems.Maza), Comprobar.GreaterThan(timeToStrike(CombatItems.Espada)));
            });
        });
        Comprobar.Group("golpe fuerte (§4.3)", () =>
        {
            Comprobar.Test("mantener carga y soltar da un fuerte", () =>
            {
                var m = new Melee(Weapons.Of(CombatItems.Espada));
                MeleeTestLib.Run(m, 0.5, attack: true);
                Comprobar.Expect(m.Phase, MeleePhase.Charging);
                Comprobar.Expect(m.MoveFactor, 0.6);
                var hits = D.Build(new DartList<MeleeStrike>(), l4_ =>
                {
                    l4_.AddAll(MeleeTestLib.Run(m, MeleeTestLib.Dt));
                    l4_.AddAll(MeleeTestLib.Run(m, 1.0));
                });
                Comprobar.Expect(((MeleeStrike)(object)hits.Single).Kind, SwingKind.Heavy);
                Comprobar.Expect(((MeleeStrike)(object)hits.Single).DamageMult, Comprobar.GreaterThan(2.2));
                Comprobar.Expect(((MeleeStrike)(object)hits.Single).PoiseMult, 3L);
            });
            Comprobar.Test("a tope (0,9 s) hace +50 %", () =>
            {
                var m = new Melee();
                MeleeTestLib.Run(m, 1.0, attack: true);
                var hits = D.Build(new DartList<MeleeStrike>(), l5_ =>
                {
                    l5_.AddAll(MeleeTestLib.Run(m, MeleeTestLib.Dt));
                    l5_.AddAll(MeleeTestLib.Run(m, 1.0));
                });
                Comprobar.Expect(((MeleeStrike)(object)hits.Single).Charge, 1L);
                Comprobar.Expect(((MeleeStrike)(object)hits.Single).DamageMult, Comprobar.CloseTo(3.3, 1e-9));
            });
            Comprobar.Test("menos de 0,28 s es un débil", () =>
            {
                var m = new Melee();
                var hits = D.Build(new DartList<MeleeStrike>(), l6_ =>
                {
                    l6_.AddAll(MeleeTestLib.Run(m, 0.2, attack: true));
                    l6_.AddAll(MeleeTestLib.Run(m, 1.0));
                });
                Comprobar.Expect(((MeleeStrike)(object)hits.Single).Kind, SwingKind.Light1);
            });
        });
        Comprobar.Group("bloqueo y parry (§4.4)", () =>
        {
            Comprobar.Test("parry en los primeros 0,22 s", () =>
            {
                var m = new Melee(Weapons.Of(CombatItems.Espada));
                MeleeTestLib.Run(m, 0.1, block: true);
                Comprobar.Expect(m.Receive(frontal: true, weight: 1.0), GuardResult.Parried);
            });
            Comprobar.Test("más tarde es bloqueo y deja pasar el % del arma", () =>
            {
                var m = new Melee(Weapons.Of(CombatItems.Espada));
                MeleeTestLib.Run(m, 0.4, block: true);
                var r = m.Receive(frontal: true, weight: 1.0);
                Comprobar.Expect(r, GuardResult.Blocked);
                Comprobar.Expect(m.DamageThrough(r, 10.0), Comprobar.CloseTo(3L, 1e-9));
                // Mantener el bloqueo también gasta (3/s, §4.1).
                Comprobar.Expect(m.Stamina.Value, Comprobar.CloseTo(PlayerStamina.Max - PlayerStamina.BlockCost - PlayerStamina.BlockHold * 0.4, 0.1));
            });
            Comprobar.Test("por la espalda no se bloquea", () =>
            {
                var m = new Melee();
                MeleeTestLib.Run(m, 0.4, block: true);
                Comprobar.Expect(m.Receive(frontal: false, weight: 1.0), GuardResult.Hit);
                Comprobar.Expect(m.Phase, MeleePhase.Staggered);
            });
            Comprobar.Test("spamear el bloqueo no da ventana de parry", () =>
            {
                var m = new Melee();
                MeleeTestLib.Run(m, 0.1, block: true);
                MeleeTestLib.Run(m, 0.1);
                // suelta
                MeleeTestLib.Run(m, 0.05, block: true);
                // vuelve antes de 0,35 s
                Comprobar.Expect(m.Receive(frontal: true, weight: 1.0), GuardResult.Blocked);
            });
            Comprobar.Test("sin estamina, un golpe bloqueado rompe la guardia", () =>
            {
                var m = new Melee();
                MeleeTestLib.Run(m, 0.4, block: true);
                GuardResult last = default;
                for (long i = 0; i < 12; i++)
                {
                    last = m.Receive(frontal: true, weight: 1.0);
                    if (last == GuardResult.GuardBroken)
                    {
                        break;
                    }
                }
                Comprobar.Expect(last, GuardResult.GuardBroken);
                Comprobar.Expect(m.GuardBroken, Comprobar.IsTrue);
                // Con la guardia rota no se bloquea.
                MeleeTestLib.Run(m, 0.3, block: true);
                Comprobar.Expect(m.Phase, MeleePhase.Staggered);
            });
        });
        Comprobar.Test("la esquiva corta el reposo y la carga, no el golpe (§17.8)", () =>
        {
            var m = new Melee(Weapons.Of(CombatItems.Espada));
            MeleeTestLib.Run(m, 0.02, attack: true);
            MeleeTestLib.Run(m, 0.02);
            while (m.Phase != MeleePhase.Recover)
            {
                m.Step(CombatStep.Dt, attack: false, block: false);
            }
            m.Dodged();
            Comprobar.Expect(m.Phase, MeleePhase.Idle);
            var h = new Melee(Weapons.Of(CombatItems.Espada));
            MeleeTestLib.Run(h, 0.02, attack: true);
            MeleeTestLib.Run(h, 0.02);
            Comprobar.Expect(h.Phase, MeleePhase.Windup);
            h.Dodged();
            Comprobar.Expect(h.Phase, MeleePhase.Windup, reason: "la preparación no se corta");
        });
        Comprobar.Group("estamina (§4.1)", () =>
        {
            Comprobar.Test("atacar, cargar y esquivar la gastan; vuelve sola", () =>
            {
                var m = new Melee(Weapons.Of(CombatItems.Espada));
                MeleeTestLib.Run(m, 0.05, attack: true);
                MeleeTestLib.Run(m, 0.05);
                Comprobar.Expect(m.Stamina.Value, PlayerStamina.Max - PlayerStamina.LightCost);
                m.Dodged();
                Comprobar.Expect(m.Stamina.Value, PlayerStamina.Max - PlayerStamina.LightCost - PlayerStamina.DodgeCost);
                MeleeTestLib.Run(m, 3.0);
                Comprobar.Expect(m.Stamina.Value, PlayerStamina.Max);
            });
            Comprobar.Test("la estocada cuesta más y el fuerte según la carga", () =>
            {
                Comprobar.Expect(PlayerStamina.ThrustCost, Comprobar.GreaterThan(PlayerStamina.LightCost));
                Comprobar.Expect(PlayerStamina.HeavyCost(0.0), PlayerStamina.HeavyBase);
                Comprobar.Expect(PlayerStamina.HeavyCost(1.0), Comprobar.CloseTo(24L, 1e-9));
            });
            Comprobar.Test("cargar el fuerte gasta mientras; agotado sale con lo que tenía", () =>
            {
                var m = new Melee(Weapons.Of(CombatItems.Espada));
                MeleeTestLib.Run(m, 0.6, attack: true);
                Comprobar.Expect(m.Phase, MeleePhase.Charging);
                Comprobar.Expect(m.Stamina.Value, Comprobar.LessThan(PlayerStamina.Max - 2L));
                m.Stamina.Value = 0.5;
                MeleeTestLib.Run(m, 0.1, attack: true);
                Comprobar.Expect(m.Phase, Comprobar.IsNot(MeleePhase.Charging));
                Comprobar.Expect(m.Charge, Comprobar.GreaterThan(0L));
            });
            Comprobar.Test("mantener el bloqueo baja la estamina y no la recupera", () =>
            {
                var m = new Melee(Weapons.Of(CombatItems.Espada));
                m.Stamina.Spend(50.0);
                MeleeTestLib.Run(m, 2.0, block: true);
                Comprobar.Expect(m.Stamina.Value, Comprobar.LessThan(50L));
                Comprobar.Expect(m.Stamina.Value, Comprobar.CloseTo(50L - PlayerStamina.BlockHold * 2L, 0.1));
            });
            Comprobar.Test("agotado camina al 70 %", () =>
            {
                var m = new Melee(Weapons.Of(CombatItems.Espada));
                m.Stamina.Spend(PlayerStamina.Max);
                Comprobar.Expect(m.MoveFactor, Comprobar.CloseTo(PlayerStamina.ExhaustedWalk, 1e-9));
            });
            Comprobar.Test("agotado no ataca ni esquiva hasta volver a 30", () =>
            {
                var m = new Melee(Weapons.Of(CombatItems.Espada));
                m.Stamina.Spend(PlayerStamina.Max);
                Comprobar.Expect(m.Stamina.Exhausted, Comprobar.IsTrue);
                Comprobar.Expect(m.CanDodge, Comprobar.IsFalse);
                MeleeTestLib.Run(m, 0.05, attack: true);
                MeleeTestLib.Run(m, 0.05);
                Comprobar.Expect(m.Phase, MeleePhase.Idle, reason: "no sale el golpe");
                MeleeTestLib.Run(m, 0.7 + 0.9);
                // espera y recupera ~31
                Comprobar.Expect(m.Stamina.Exhausted, Comprobar.IsFalse);
                Comprobar.Expect(m.CanDodge, Comprobar.IsTrue);
            });
            Comprobar.Test("con lo que quede, el golpe sale", () =>
            {
                var m = new Melee(Weapons.Of(CombatItems.Espada));
                m.Stamina.Spend(PlayerStamina.Max - 4L);
                MeleeTestLib.Run(m, 0.05, attack: true);
                MeleeTestLib.Run(m, 0.05);
                Comprobar.Expect(m.Phase, Comprobar.IsNot(MeleePhase.Idle));
                Comprobar.Expect(m.Stamina.Value, 0L);
                Comprobar.Expect(m.Stamina.Exhausted, Comprobar.IsTrue);
            });
            Comprobar.Test("el parry la devuelve", () =>
            {
                var s = new PlayerStamina();
                s.Spend(50.0);
                s.Parry();
                Comprobar.Expect(s.Value, 50L + PlayerStamina.ParryRefund);
            });
        });
        Comprobar.Group("postura de la salvaje (§4.1)", () =>
        {
            Comprobar.Test("se quiebra al llenarse y el tope sube", () =>
            {
                var w = new WildPosture(4L);
                double max0 = w.Max;
                Comprobar.Expect(w.Add(max0 - 1L), Comprobar.IsFalse);
                Comprobar.Expect(w.Add(2.0), Comprobar.IsTrue);
                Comprobar.Expect(w.Value, 0L);
                Comprobar.Expect(w.Max, Comprobar.CloseTo(max0 * 1.25, 1e-9));
            });
        });
        Comprobar.Group("armas (§4.5)", () =>
        {
            Comprobar.Test("cualquier cosa en la mano tiene perfil", () =>
            {
                Comprobar.Expect(Weapons.Of(null).Id, "");
                Comprobar.Expect(Weapons.Of("baya").Damage, 3L);
                Comprobar.Expect(Weapons.Of("hacha_piedra").ChoppingTool, Comprobar.IsTrue);
                Comprobar.Expect(Weapons.Of(CombatItems.Arco).IsBow, Comprobar.IsTrue);
            });
            Comprobar.Test("arco del golpe: alcance y cono", () =>
            {
                var w = Weapons.Of(CombatItems.Espada);
                var eye = new Vector3(default(Vector3.CtorZero));
                var look = Vector3.Create(0.0, 0.0, 1.0);
                Comprobar.Expect(Weapons.InArc(w, eye, look, Vector3.Create(0.0, 0.0, 2.0), 0.4), Comprobar.IsTrue);
                Comprobar.Expect(Weapons.InArc(w, eye, look, Vector3.Create(0.0, 0.0, 3.0), 0.4), Comprobar.IsFalse);
                Comprobar.Expect(Weapons.InArc(w, eye, look, Vector3.Create(0.0, 0.0, -1.5), 0.4), Comprobar.IsFalse);
                var spear = Weapons.Of(CombatItems.Lanza);
                Comprobar.Expect(Weapons.InArc(spear, eye, look, Vector3.Create(1.5, 0.0, 1.2), 0.3), Comprobar.IsFalse);
            });
        });
        Comprobar.Group("pose procedural (§4.6)", () =>
        {
            Comprobar.Test("cambia con la fase y vuelve a reposo", () =>
            {
                var m = new Melee();
                Comprobar.Expect(WeaponPose.Of(m).Yaw, 0L);
                m.Step(MeleeTestLib.Dt, attack: true, block: false);
                m.Step(MeleeTestLib.Dt, attack: false, block: false);
                MeleeTestLib.Run(m, 0.06);
                Comprobar.Expect(WeaponPose.Of(m).Yaw, Comprobar.IsNot(0L));
                MeleeTestLib.Run(m, 1.0);
                Comprobar.Expect(WeaponPose.Of(m).Yaw, 0L);
            });
        });
    }
}
