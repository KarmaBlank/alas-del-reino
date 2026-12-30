// Traducido de test/features/interaction/swim_gate_test.dart.
#nullable disable
namespace Worldloom.Test.Features.Interaction;

public static partial class SwimGateTestLib
{

    /// <summary>
    /// `recursos.md` §5.1 y `criaturas.md` §7.3.6: nadando junto a la
    /// acuática montable sale «E Montar» (lo de otros sistemas), pero no lo
    /// propio del campamento.
    /// </summary>
    public static void MainOf()
    {
        Comprobar.Test("nadando se buscan las ofertas de otros sistemas, no lo propio", () =>
        {
            (bool Any, bool Own) g = InteractPicker.Gate(onFoot: true, grounded: false, inWater: true);
            Comprobar.Expect(g.Any, Comprobar.IsTrue);
            Comprobar.Expect(g.Own, Comprobar.IsFalse);
        });
        Comprobar.Test("a pie en el suelo, todo; en el aire o montado, nada", () =>
        {
            Comprobar.Expect(InteractPicker.Gate(onFoot: true, grounded: true, inWater: false), (Any: true, Own: true));
            Comprobar.Expect(InteractPicker.Gate(onFoot: true, grounded: false, inWater: false), (Any: false, Own: false));
            Comprobar.Expect(InteractPicker.Gate(onFoot: false, grounded: true, inWater: true), (Any: false, Own: false));
        });
    }
}
