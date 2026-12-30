// Traducido de test/features/combat/action_fight_test.dart.
#nullable disable
namespace Worldloom.Test.Features.Combat;

public static partial class ActionFightTestLib
{
    public const double Dt = 0.016666666666666666;
    public const double R = 12500.0;

    public static Combatant Creature(string id, Side side, long level = 4, DartList<CreatureElement> el = null, double spd = 8.0, string owner = "")
    {
        el ??= DartList<CreatureElement>.Unmodifiable(new CreatureElement[] { CreatureElement.Fire });
        return new Combatant(id: id, side: side, species: 1L, seed: D.Hash(id), level: level, elements: el, maxHp: 30 + 6 * level, atk: 8.0 + 2 * level, def: 2L + 0.8 * level, spd: spd, techniques: D.Build(new DartList<string>(), l1_ =>
        {
            foreach (var t in Techniques.Loadout(el, 10L))
            {
                l1_.Add(t.Id);
            }
        }), owner: owner);
    }

    public static Vector3 At(double x, double z)
    {
        return Vector3.Create(x, ActionFightTestLib.R, z);
    }

    /// <summary>Una pelea con [n] salvajes a 3 u del jugador 'a' (en el origen).</summary>
    public static ActionFight FightOf(long n = 1, bool ambush = false, bool companion = false)
    {
        var f = new ActionFight(zoneId: 1L, wild: D.Build(new DartList<Fighter>(), l2_ =>
        {
            for (long i = 0; i < n; i++)
            {
                l2_.Add(D.Also(new Fighter(ActionFightTestLib.Creature($"w{i}", Side.Wild)), o3_ => { o3_.Pos.SetFrom(ActionFightTestLib.At(3.0 + i, i * 1.0)); }));
            }
        }), ambush: ambush, seed: 7L);
        f.Join("a", creature: companion ? (Fighter)((D.Also(new Fighter(ActionFightTestLib.Creature("p:a:1", Side.Party, owner: "a"), owner: "a"), o4_ => { o4_.Pos.SetFrom(ActionFightTestLib.At(-1.0, 0.0)); }))) : (Fighter)(null));
        f.Players["a"].Pos.SetFrom(ActionFightTestLib.At(0.0, 0.0));
        return f;
    }

    /// <summary>Mueve los cuerpos hacia su meta (como el controlador) y avanza.</summary>
    public static void Run(ActionFight f, double seconds, System.Action<FightEvent> onEvent = null)
    {
        long n = D.Round((seconds / ActionFightTestLib.Dt));
        for (long i = 0; i < n; i++)
        {
            foreach (var x in f.Fighters.Values)
            {
                var d = x.Goal - x.Pos;
                double len = d.Length;
                double stepLen = x.Speed * ActionFightTestLib.Dt;
                if (len > 1e-6 && (x.Goal.Length2 > 0L))
                {
                    x.Pos.Add(d * ((len <= stepLen) ? 1.0 : stepLen / len));
                }
            }
            f.Step(ActionFightTestLib.Dt);
            if (onEvent is not null)
            {
                f.Events.ForEach(onEvent);
            }
            f.Events.Clear();
        }
    }

    public static void MainOf()
    {
        Comprobar.Group("primer golpe y emboscada (§2)", () =>
        {
            Comprobar.Test("tu primer golpe tambalea a la salvaje", () =>
            {
                var f = ActionFightTestLib.FightOf();
                double dmg = f.PlayerHit("a", "w0", new PlayerHit(@base: 8.0));
                Comprobar.Expect(dmg, Comprobar.GreaterThan(0L));
                Comprobar.Expect(f.Fighters["w0"].Stagger, ActionFight.FirstStrikeStagger);
                Comprobar.Expect(f.FirstStrikePending, Comprobar.IsFalse);
            });
            Comprobar.Test("en emboscada el primer golpe no tambalea", () =>
            {
                var f = ActionFightTestLib.FightOf(ambush: true);
                f.PlayerHit("a", "w0", new PlayerHit(@base: 8.0));
                Comprobar.Expect(f.Fighters["w0"].Stagger, 0L);
            });
        });
        Comprobar.Group("cerebro de la salvaje (§8)", () =>
        {
            Comprobar.Test("se acerca, prepara con marca y golpea al jugador", () =>
            {
                var f = ActionFightTestLib.FightOf();
                DartList<FightEventKind> kinds = new DartList<FightEventKind>();
                ActionFightTestLib.Run(f, 3.0, onEvent: (FightEvent e) =>
                {
                    if (e.Actor == "w0")
                    {
                        kinds.Add(e.Kind);
                    }
                });
                Comprobar.Expect(kinds, Comprobar.Contains(FightEventKind.Windup));
                Comprobar.Expect(kinds, Comprobar.Contains(FightEventKind.Impact));
                Comprobar.Expect(kinds.IndexOf(FightEventKind.Windup), Comprobar.LessThan(kinds.IndexOf(FightEventKind.Impact)));
            });
            Comprobar.Test("la preparación es la de su primer ataque (mordida, §18.2)", () =>
            {
                var g = ActionFightTestLib.FightOf();
                double? windAt = default;
                double? hitAt = default;
                double t = 0.0;
                for (long i = 0; i < 240; i++)
                {
                    ActionFightTestLib.Run(g, ActionFightTestLib.Dt, onEvent: (FightEvent e) =>
                    {
                        if (e.Actor != "w0")
                        {
                            return;
                        }
                        if (e.Kind == FightEventKind.Windup)
                        {
                            windAt ??= t;
                        }
                        if (e.Kind == FightEventKind.Impact)
                        {
                            hitAt ??= t;
                        }
                    });
                    t += ActionFightTestLib.Dt;
                }
                // Mordida: 0,45 s × (0,85–1,1) según la rapidez, y el tirón hasta
                // tocar (§18.8).
                Comprobar.Expect(hitAt.Value - windAt.Value, Comprobar.InInclusiveRange(0.38 + ActionFight.BiteTime, 0.5 + ActionFight.BiteTime + ActionFightTestLib.Dt));
            });
            Comprobar.Test("tambaleada corta la preparación", () =>
            {
                var f = ActionFightTestLib.FightOf();
                bool winding = false;
                for (long i = 0; i < 240 && (!winding); i++)
                {
                    ActionFightTestLib.Run(f, ActionFightTestLib.Dt, onEvent: (FightEvent e) =>
                    {
                        if ((e.Kind == FightEventKind.Windup) && (e.Actor == "w0"))
                        {
                            winding = true;
                        }
                    });
                }
                Comprobar.Expect(winding, Comprobar.IsTrue);
                f.PlayerHit("a", "w0", new PlayerHit(@base: 8.0, heavy: true, poise: 3.0));
                Comprobar.Expect(f.Fighters["w0"].State, BrainState.Staggered);
            });
            Comprobar.Test("atención: cambia de blanco solo con 30 % más", () =>
            {
                var f = ActionFightTestLib.FightOf(companion: true);
                var w = f.Fighters["w0"];
                w.Attention["j:a"] = 10.0;
                w.Target = "j:a";
                w.Attention["p:a:1"] = 12.0;
                // +20 %: no cambia
                ActionFightTestLib.Run(f, 0.6);
                Comprobar.Expect(w.Target, "j:a");
                w.Attention["p:a:1"] = 40.0;
                // mucho más
                w.State = BrainState.Approach;
                w.Timer = 1.0;
                ActionFightTestLib.Run(f, ActionFightTestLib.Dt);
                Comprobar.Expect(w.Target, "p:a:1");
            });
            Comprobar.Test("como mucho 2 preparando contra el mismo blanco", () =>
            {
                var f = ActionFightTestLib.FightOf(n: 4L);
                long maxWinding = 0;
                for (long i = 0; i < 300; i++)
                {
                    ActionFightTestLib.Run(f, ActionFightTestLib.Dt);
                    long n = f.Wild.Where((Fighter w) => (w.Target == "j:a") && ((w.State == BrainState.Windup) || (w.State == BrainState.Strike))).Length;
                    if (n > maxWinding)
                    {
                        maxWinding = n;
                    }
                }
                Comprobar.Expect(maxWinding, Comprobar.LessThanOrEqualTo(2L));
            });
            Comprobar.Test("parry: tambaleada 1,2 s y abierta", () =>
            {
                var f = ActionFightTestLib.FightOf();
                f.GuardOutcome("a", "w0", GuardResult.Parried);
                var w = f.Fighters["w0"];
                Comprobar.Expect(w.Stagger, ActionFight.ParryStagger);
                Comprobar.Expect(w.OpenByPlayer, Comprobar.IsTrue);
            });
            Comprobar.Test("quebrada: el fuerte es golpe decisivo", () =>
            {
                var f = ActionFightTestLib.FightOf(ambush: true);
                var w = f.Fighters["w0"];
                double normal = f.PlayerHit("a", "w0", new PlayerHit(@base: 8.0, mult: 2.2));
                w.Broken = 2.0;
                w.Stagger = 2.0;
                double decisive = f.PlayerHit("a", "w0", new PlayerHit(@base: 8.0, mult: 2.2, heavy: true));
                Comprobar.Expect(decisive, Comprobar.GreaterThanOrEqualTo(normal * 1.9));
            });
        });
        Comprobar.Group("fin (§3.1)", () =>
        {
            Comprobar.Test("victoria al cansar a todas", () =>
            {
                var f = ActionFightTestLib.FightOf();
                for (long i = 0; i < 60 && (f.Result is null); i++)
                {
                    f.PlayerHit("a", "w0", new PlayerHit(@base: 20.0));
                    ActionFightTestLib.Run(f, 0.1);
                }
                Comprobar.Expect(f.Result, FightResult.Victory);
                Comprobar.Expect(f.Fighters["w0"].Tired, Comprobar.IsTrue);
            });
            Comprobar.Test("derrota si no queda nadie dentro", () =>
            {
                var f = ActionFightTestLib.FightOf();
                f.Leave("a");
                Comprobar.Expect(f.Result, FightResult.Defeat);
            });
            Comprobar.Test("la compañera cansada no termina la pelea", () =>
            {
                var f = ActionFightTestLib.FightOf(companion: true);
                f.Fighters["p:a:1"].C.Hp = 0.0;
                ActionFightTestLib.Run(f, 0.5);
                Comprobar.Expect(f.Result, Comprobar.IsNull);
                Comprobar.Expect(f.Fighters["p:a:1"].State, BrainState.Tired);
            });
        });
        Comprobar.Group("compañera (§7)", () =>
        {
            Comprobar.Test("ataca sola a la salvaje que golpeaste", () =>
            {
                var f = ActionFightTestLib.FightOf(n: 2L, companion: true);
                f.PlayerHit("a", "w1", new PlayerHit(@base: 1.0));
                ActionFightTestLib.Run(f, 0.2);
                Comprobar.Expect(f.Fighters["p:a:1"].Target, "w1");
                double hp0 = f.Fighters["w1"].C.Hp;
                ActionFightTestLib.Run(f, 4.0);
                Comprobar.Expect(f.Fighters["w1"].C.Hp, Comprobar.LessThan(hp0));
            });
            Comprobar.Test("la carga se llena sola en 14 s y más rápido peleando", () =>
            {
                var f = ActionFightTestLib.FightOf(companion: true);
                var p = f.Fighters["p:a:1"];
                ActionFightTestLib.Run(f, 7.0);
                Comprobar.Expect(p.Charge, Comprobar.GreaterThan(0.5));
                var g = ActionFightTestLib.FightOf(companion: true);
                var q = g.Fighters["p:a:1"];
                for (long i = 0; i < 4; i++)
                {
                    g.PlayerHit("a", "w0", new PlayerHit(@base: 1.0));
                }
                g.GuardOutcome("a", "w0", GuardResult.Parried);
                Comprobar.Expect(q.Charge, Comprobar.CloseTo(4L * 0.05 + 0.15, 1e-9));
            });
            Comprobar.Test("Q a medias no hace nada", () =>
            {
                var f = ActionFightTestLib.FightOf(companion: true);
                Comprobar.Expect(f.ReleaseAbility("a", "w0"), Comprobar.IsFalse);
            });
            Comprobar.Test("combo: sobre una tambaleada por ti hace ×1,5 y la quiebra", () =>
            {
                double abilityDamage(bool open)
                {
                    var f = ActionFightTestLib.FightOf(ambush: true, companion: true);
                    var p = f.Fighters["p:a:1"];
                    p.Charge = 1.0;
                    p.Pos.SetFrom(ActionFightTestLib.At(2.2, 0.0));
                    if (open)
                    {
                        f.GuardOutcome("a", "w0", GuardResult.Parried);
                    }
                    var w = f.Fighters["w0"];
                    double hp0 = w.C.Hp;
                    Comprobar.Expect(f.ReleaseAbility("a", "w0"), Comprobar.IsTrue);
                    bool combo2 = false;
                    ActionFightTestLib.Run(f, 0.6, onEvent: (FightEvent e) =>
                    {
                        if (e.Kind == FightEventKind.Ability)
                        {
                            combo2 = e.Value == 1;
                        }
                    });
                    Comprobar.Expect(combo2, open);
                    Comprobar.Expect(w.Exposed, Comprobar.GreaterThan(0L));
                    if (open)
                    {
                        Comprobar.Expect(w.Broken, Comprobar.GreaterThan(0L));
                    }
                    return hp0 - w.C.Hp;
                }
                double plain = abilityDamage(open: false);
                double combo = abilityDamage(open: true);
                Comprobar.Expect(combo, Comprobar.GreaterThan(plain * 1.2));
            });
            Comprobar.Test("expuesta: tus golpes hacen ×1,3", () =>
            {
                var f = ActionFightTestLib.FightOf(ambush: true);
                double a = f.PlayerHit("a", "w0", new PlayerHit(@base: 20.0));
                f.Fighters["w0"].Exposed = 3.0;
                double b = f.PlayerHit("a", "w0", new PlayerHit(@base: 20.0));
                Comprobar.Expect(b / a, Comprobar.CloseTo(1.3, 0.1));
            });
        });
        Comprobar.Group("montado (§9)", () =>
        {
            ActionFight ridden()
            {
                var f = new ActionFight(zoneId: 1L, wild: DartList<Fighter>.Of(new Fighter[]
                {
                    D.Also(new Fighter(ActionFightTestLib.Creature("w0", Side.Wild)), o5_ => { o5_.Pos.SetFrom(ActionFightTestLib.At(2.0, 0.0)); }),
                }), ambush: true, seed: 3L);
                f.Join("a", creature: D.Also(new Fighter(ActionFightTestLib.Creature("p:a:1", Side.Party, owner: "a"), owner: "a"), o6_ => { o6_.Pos.SetFrom(ActionFightTestLib.At(0.0, 0.0)); }), mounted: true);
                return f;
            }
            Comprobar.Test("recargas: básica 0,7 s y segunda 4 s", () =>
            {
                var f = ridden();
                Comprobar.Expect(f.MountMove("a", MountMove.Basic, DartList<string>.Of(new string[] { "w0" })), Comprobar.IsTrue);
                Comprobar.Expect(f.MountMove("a", MountMove.Basic, DartList<string>.Of(new string[] { "w0" })), Comprobar.IsFalse);
                ActionFightTestLib.Run(f, 0.75);
                Comprobar.Expect(f.MountMove("a", MountMove.Basic, DartList<string>.Of(new string[] { "w0" })), Comprobar.IsTrue);
                Comprobar.Expect(f.MountMove("a", MountMove.Second, DartList<string>.Of(new string[] { "w0" })), Comprobar.IsTrue);
                ActionFightTestLib.Run(f, 1.0);
                Comprobar.Expect(f.MountMove("a", MountMove.Second, DartList<string>.Of(new string[] { "w0" })), Comprobar.IsFalse);
                Comprobar.Expect(f.MountMove("a", MountMove.Charged, DartList<string>.Of(new string[] { "w0" })), Comprobar.IsFalse);
            });
            Comprobar.Test(("quieto contra una salvaje más fuerte: avisa pasados 30 s y se " + "cansa pasados 40 s (§9.2)"), () =>
            {
                var f = new ActionFight(zoneId: 1L, wild: DartList<Fighter>.Of(new Fighter[]
                {
                    D.Also(new Fighter(ActionFightTestLib.Creature("w0", Side.Wild, level: 6L)), o7_ => { o7_.Pos.SetFrom(ActionFightTestLib.At(3.0, 0.0)); }),
                }), ambush: true, seed: 3L);
                f.Join("a", creature: D.Also(new Fighter(ActionFightTestLib.Creature("p:a:1", Side.Party, owner: "a"), owner: "a"), o8_ => { o8_.Pos.SetFrom(ActionFightTestLib.At(0.0, 0.0)); }), mounted: true);
                f.Players["a"].Pos.SetFrom(ActionFightTestLib.At(0.0, 0.0));
                var m = f.Fighters["p:a:1"];
                double t = 0.0;
                double? warnT = default;
                double? tiredT = default;
                while (t < 120L && (tiredT is null))
                {
                    // Como el controlador: cada mordida al jinete cae en la montura.
                    DartList<double> bites = new DartList<double>();
                    ActionFightTestLib.Run(f, 0.1, onEvent: (FightEvent e) =>
                    {
                        if ((e.Kind == FightEventKind.Impact) && (e.Actor == "w0"))
                        {
                            bites.Add((e.Value == 0) ? 1.0 : e.Value);
                        }
                    });
                    foreach (double w in bites)
                    {
                        f.MountHit("a", "w0", w);
                    }
                    f.Events.Clear();
                    t += 0.1;
                    if ((warnT is null) && (m.C.Hp / m.C.MaxHp) <= MountGuard.WarnAt)
                    {
                        warnT = t;
                    }
                    if (m.Tired || m.C.Hp <= 0L)
                    {
                        tiredT = t;
                    }
                }
                Comprobar.Expect(warnT, Comprobar.IsNotNull);
                Comprobar.Expect(warnT.Value, Comprobar.GreaterThan(30L));
                Comprobar.Expect(tiredT ?? 120.0, Comprobar.GreaterThan(40L));
            });
            Comprobar.Test("la montura cansada te baja", () =>
            {
                var f = ridden();
                var m = f.Fighters["p:a:1"];
                m.C.Hp = 1.0;
                bool down = false;
                f.MountHit("a", "w0", 1.0);
                foreach (var e in f.Events)
                {
                    if (e.Kind == FightEventKind.Dismount)
                    {
                        down = true;
                    }
                }
                Comprobar.Expect(down, Comprobar.IsTrue);
                Comprobar.Expect(f.Players["a"].Mounted, Comprobar.IsFalse);
            });
            Comprobar.Test("el cerebro no mueve a la montura", () =>
            {
                var f = ridden();
                ActionFightTestLib.Run(f, 1.0);
                Comprobar.Expect(f.Fighters["p:a:1"].State, BrainState.Approach);
            });
        });
        Comprobar.Group("cambiar de criatura (§7.1)", () =>
        {
            Comprobar.Test("la nueva llega sin carga y no se cambia otra vez en 8 s", () =>
            {
                var f = ActionFightTestLib.FightOf(companion: true);
                f.Fighters["p:a:1"].Charge = 0.8;
                var next = new Fighter(ActionFightTestLib.Creature("p:a:2", Side.Party, owner: "a"), owner: "a");
                next.Charge = 0.9;
                Comprobar.Expect(f.SwapCreature("a", next), Comprobar.IsTrue);
                Comprobar.Expect(f.CreatureOf("a").Id, "p:a:2");
                Comprobar.Expect(next.Charge, 0L);
                Comprobar.Expect(f.SwapCreature("a", null), Comprobar.IsFalse);
                ActionFightTestLib.Run(f, 8.1);
                Comprobar.Expect(f.SwapCreature("a", null), Comprobar.IsTrue);
            });
        });
        Comprobar.Group("sala (§11)", () =>
        {
            Comprobar.Test("ida y vuelta JSON", () =>
            {
                var f = ActionFightTestLib.FightOf(n: 2L, companion: true);
                ActionFightTestLib.Run(f, 1.5);
                f.PlayerHit("a", "w1", new PlayerHit(@base: 5.0, burn: true));
                var back = ActionFight.FromJson(f.ToJson());
                Comprobar.Expect(back.Fighters.Keys, f.Fighters.Keys);
                Comprobar.Expect(back.Fighters["w1"].C.Hp, f.Fighters["w1"].C.Hp);
                Comprobar.Expect(back.Fighters["w0"].State, f.Fighters["w0"].State);
                Comprobar.Expect(back.Players["a"].Creature, "p:a:1");
                Comprobar.Expect(back.FirstStrikePending, Comprobar.IsFalse);
                var e = new FightEvent(FightEventKind.Impact, actor: "w0", at: ActionFightTestLib.At(1.0, 2.0), value: 1.5);
                var e2 = FightEvent.FromJson(e.ToJson());
                Comprobar.Expect(e2.Kind, e.Kind);
                Comprobar.Expect(e2.At.Z, 2L);
                Comprobar.Expect(e2.Value, 1.5);
            });
            Comprobar.Test("un golpe a una cansada se ignora", () =>
            {
                var f = ActionFightTestLib.FightOf();
                f.Fighters["w0"].C.Hp = 0.0;
                Comprobar.Expect(f.PlayerHit("a", "w0", new PlayerHit(@base: 5.0)), 0L);
            });
            Comprobar.Test("PlayerHit ida y vuelta", () =>
            {
                var h = new PlayerHit(@base: 8.0, mult: 2.2, poise: 3.0, heavy: true, charge: 1.0);
                var b = PlayerHit.FromJson(h.ToJson());
                Comprobar.Expect(b.Base, 8L);
                Comprobar.Expect(b.Heavy, Comprobar.IsTrue);
                Comprobar.Expect(b.Charge, 1L);
            });
        });
        Comprobar.Group("presupuesto (§13)", () =>
        {
            Comprobar.Test("3 zonas × 4 salvajes + compañera: < 0,15 ms por cuadro", () =>
            {
                var fights = D.Build(new DartList<ActionFight>(), l9_ =>
                {
                    for (long i = 0; i < 3; i++)
                    {
                        l9_.Add(ActionFightTestLib.FightOf(n: 4L, companion: true));
                    }
                });
                var sw = new DartStopwatch();
                sw.Start();
                const long frames = 600;
                for (long i = 0; i < frames; i++)
                {
                    foreach (var f in fights)
                    {
                        ActionFightTestLib.Run(f, ActionFightTestLib.Dt);
                    }
                }
                sw.Stop();
                double perFrame = ((double)sw.ElapsedMicroseconds / frames) / 1000L;
                Comprobar.Expect(perFrame, Comprobar.LessThan(0.15));
            });
        });
    }
}
