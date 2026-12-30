// Traducido de test/features/interaction/interact_rule_test.dart.
#nullable disable
namespace Worldloom.Test.Features.Interaction;

public static partial class InteractRuleTestLib
{

    /// <summary>
    /// `mount.md` §15.4 y §15.7: el aviso y la E usan la misma regla, y
    /// montar no tiene regla aparte por cercanía.
    /// </summary>
    public static void MainOf()
    {
        InteractChoice pick(bool target = false, bool focus = false, bool inReach = false)
        {
            return InteractRuleLib.InteractChoiceOf(hasTarget: target, hasFocus: focus, focusInReach: inReach);
        }
        Comprobar.Test("lo de enfrente al alcance es lo que hace la E", () =>
        {
            Comprobar.Expect(pick(target: true), InteractChoice.Target);
            Comprobar.Expect(pick(target: true, focus: true, inReach: true), InteractChoice.Target);
            Comprobar.Expect(pick(focus: true, inReach: true), InteractChoice.Focus);
        });
        Comprobar.Test("algo delante pero lejos es «acércate», nunca montar ni llamar", () =>
        {
            // El caso de v0.4.0: intentabas recoger algo y el ave, detrás o al
            // costado, se quedaba con la E.
            Comprobar.Expect(pick(focus: true), InteractChoice.Approach);
        });
        Comprobar.Test("sin nada bajo el punto de mira: llamar", () => { Comprobar.Expect(pick(), InteractChoice.Call); });
        Comprobar.Test("no hay elección «montar»: se monta solo como objetivo", () =>
        {
            Comprobar.Expect(InteractChoice.Values.Map((System.Func<InteractChoice, string>)((InteractChoice c) => c.EnumName)), Comprobar.IsNot(Comprobar.Contains("mount")));
        });
    }
}
