// Traducido de test/features/combat/hit_feel_test.dart.
#nullable disable
namespace Worldloom.Test.Features.Combat;

public static partial class HitFeelTestLib
{

    /// <summary>`combate.md` §4.2, §4.6 y §4.8: lo que hace que un golpe se sienta.</summary>
    public static void MainOf()
    {
        Comprobar.Group("feedback (§4.6)", () =>
        {
            Comprobar.Test(("parón entre 50 y 90 ms (§4.6.1); el fuerte el más largo y sube " + "con la carga"), () =>
            {
                foreach (var k in SwingKind.Values)
                {
                    foreach (double c in DartList<double>.Of(new double[] { 0.0, 1.0 }))
                    {
                        Comprobar.Expect(HitFeedback.HitStop(k, charge: c), Comprobar.InInclusiveRange(0.05, 0.09));
                    }
                }
                Comprobar.Expect(HitFeedback.HitStop(SwingKind.Heavy), Comprobar.GreaterThan(HitFeedback.HitStop(SwingKind.Light3)));
                Comprobar.Expect(HitFeedback.HitStop(SwingKind.Heavy, charge: 1.0), Comprobar.CloseTo(0.09, 1e-9));
                Comprobar.Expect(HitFeedback.Knockback(SwingKind.Heavy), 1.0);
                Comprobar.Expect(HitFeedback.Knockback(SwingKind.Light1), 0.4);
            });
            Comprobar.Test("retroceso y golpe recibido (§4.6.1)", () =>
            {
                Comprobar.Expect(HitFeedback.Recoil(SwingKind.Light1), 0.12);
                Comprobar.Expect(HitFeedback.Recoil(SwingKind.Heavy), 0.28);
                Comprobar.Expect(HitFeedback.RecoilRanged(1.0), 0.2);
                Comprobar.Expect(HitFeedback.HurtKick(0.0), 0.015);
                Comprobar.Expect(HitFeedback.HurtKick(10.0), Comprobar.CloseTo(0.03, 1e-9));
                Comprobar.Expect(HitFeedback.HurtKick(500.0), 0.06);
                Comprobar.Expect(HitFeedback.ParrySlow, (0.2, 0.25));
            });
            Comprobar.Test("el material sale del cuerpo y el elemento", () =>
            {
                Comprobar.Expect(HitFeedback.MaterialOf(BodyPlan.Quadruped, DartList<CreatureElement>.Of(new CreatureElement[] { CreatureElement.Fire })), HitMaterial.Flesh);
                Comprobar.Expect(HitFeedback.MaterialOf(BodyPlan.Biped, DartList<CreatureElement>.Of(new CreatureElement[] { CreatureElement.Stone })), HitMaterial.Hard);
                Comprobar.Expect(HitFeedback.MaterialOf(BodyPlan.Fish, DartList<CreatureElement>.Of(new CreatureElement[] { CreatureElement.Fire })), HitMaterial.Wet);
                Comprobar.Expect(HitFeedback.MaterialOf(BodyPlan.Serpent, DartList<CreatureElement>.Of(new CreatureElement[] { CreatureElement.Plant })), HitMaterial.Hard);
            });
        });
        Comprobar.Group("la salvaje se encoge con un débil (§4.2)", () =>
        {
            ActionFight make()
            {
                var c = new Combatant(id: "w0", side: Side.Wild, species: 1L, seed: 1L, level: 5L, elements: DartList<CreatureElement>.Unmodifiable(new CreatureElement[] { CreatureElement.Fire }), maxHp: 60L, atk: 6.0, def: 4.0, spd: 5.0, techniques: new DartList<string>());
                var f = new ActionFight(zoneId: 1L, wild: DartList<Fighter>.Of(new Fighter[]
                {
                    D.Also(new Fighter(c), o1_ => { o1_.Pos.SetFrom(Vector3.Create(3.0, 12500.0, 0.0)); }),
                }), seed: 3L);
                f.Join("a");
                f.Players["a"].Pos.SetFrom(Vector3.Create(0.0, 12500.0, 0.0));
                f.FirstStrikePending = false;
                return f;
            }
            Comprobar.Test("se encoge sin quedar tambaleada (no da ×1,5 ni combo)", () =>
            {
                var f = make();
                f.PlayerHit("a", "w0", new PlayerHit(@base: 8.0));
                var w = f.Fighters["w0"];
                Comprobar.Expect(w.Flinch, ActionFight.LightFlinch);
                Comprobar.Expect(w.Stagger, 0L);
                Comprobar.Expect(w.OpenByPlayer, Comprobar.IsFalse);
            });
            Comprobar.Test("las flechas también la encogen (§17.3)", () =>
            {
                var f = make();
                f.PlayerHit("a", "w0", new PlayerHit(@base: 8.0, arrow: true));
                Comprobar.Expect(f.Fighters["w0"].Flinch, ActionFight.LightFlinch);
            });
        });
        Comprobar.Group("salvaje de práctica (§4.8)", () =>
        {
            Comprobar.Test("es de tierra; sin hábitat igual hay una", () =>
            {
                var a = SpawnTable.PracticeSpecies(Habitat.Forest);
                Comprobar.Expect(a, Comprobar.IsNotNull);
                Comprobar.Expect(a.Aquatic, Comprobar.IsFalse);
                var b = SpawnTable.PracticeSpecies(null);
                Comprobar.Expect(b, Comprobar.IsNotNull);
                Comprobar.Expect(b.Aquatic, Comprobar.IsFalse);
            });
        });
    }
}
