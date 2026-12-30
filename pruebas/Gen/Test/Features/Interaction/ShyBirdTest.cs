// Traducido de test/features/interaction/shy_bird_test.dart.
#nullable disable
namespace Worldloom.Test.Features.Interaction;

public static partial class ShyBirdTestLib
{

    public static InteractOffer _offer(string key, Vector3 at, double radius = 0.05, double reach = 0.35, double? shyNear = default)
    {
        return new InteractOffer(key: key, point: at, radius: radius, reach: reach, label: $"E  {key}", name: key, act: () => true, shyNear: shyNear);
    }

    /// <summary>`mount.md` §15: recoger y accionar le ganan a «Montar».</summary>
    public static void MainOf()
    {
        var eye = new Vector3(default(Vector3.CtorZero));
        var fwd = Vector3.Create(1.0, 0.0, 0.0);
        var me = Vector3.Create(0.3, 0.0, 0.0);
        InteractOffer pick(DartList<InteractOffer> o)
        {
            return InteractPicker.Pick(o, eye: eye, forward: fwd, traveler: me);
        }
        // El ave grande a un lado: su borde toca el centro de la vista.
        double ang = (10L * System.Math.PI) / 180L;
        InteractOffer bird(double near = 2.5)
        {
            return ShyBirdTestLib._offer("ave", Vector3.Create(System.Math.Cos(ang), System.Math.Sin(ang), 0.0) * 2.0, radius: 0.9, reach: DartDouble.Infinity, shyNear: near);
        }
        Comprobar.Test("una rama delante le gana al ave que asoma por el borde", () =>
        {
            var branch = ShyBirdTestLib._offer("rama", Vector3.Create(0.6, 0.01, 0.0));
            Comprobar.Expect((pick(DartList<InteractOffer>.Of(new InteractOffer[] { bird(), branch })) is { } t1_ ? t1_.Key : default(object)), "rama");
        });
        Comprobar.Test("sin nada más que hacer, el ave sigue siendo el objetivo", () =>
        {
            Comprobar.Expect((pick(DartList<InteractOffer>.Of(new InteractOffer[] { bird() })) is { } t2_ ? t2_.Key : default(object)), "ave");
        });
        Comprobar.Test("mirada de frente y cerca, el ave compite como siempre", () =>
        {
            var front = ShyBirdTestLib._offer("ave", Vector3.Create(1.2, 0.0, 0.0), radius: 0.9, reach: DartDouble.Infinity, shyNear: 2.5);
            var rock = ShyBirdTestLib._offer("piedra", Vector3.Create(2.5, 0.02, 0.0));
            Comprobar.Expect((pick(DartList<InteractOffer>.Of(new InteractOffer[] { rock, front })) is { } t3_ ? t3_.Key : default(object)), "ave");
        });
        Comprobar.Test("de frente pero lejos de montar: cede", () =>
        {
            var front = ShyBirdTestLib._offer("ave", Vector3.Create(3.0, 0.0, 0.0), radius: 0.9, reach: DartDouble.Infinity, shyNear: 2.0);
            var rock = ShyBirdTestLib._offer("piedra", Vector3.Create(1.0, 0.02, 0.0));
            Comprobar.Expect((pick(DartList<InteractOffer>.Of(new InteractOffer[] { front, rock })) is { } t4_ ? t4_.Key : default(object)), "piedra");
        });
        Comprobar.Test("una que no es tímida no cambia", () =>
        {
            var a = ShyBirdTestLib._offer("a", Vector3.Create(1.0, 0.0, 0.0));
            var b = ShyBirdTestLib._offer("b", Vector3.Create(2.0, 0.0, 0.0));
            Comprobar.Expect((pick(DartList<InteractOffer>.Of(new InteractOffer[] { b, a })) is { } t5_ ? t5_.Key : default(object)), "a");
        });
    }
}
