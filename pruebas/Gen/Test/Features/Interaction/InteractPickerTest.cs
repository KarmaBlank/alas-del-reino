// Traducido de test/features/interaction/interact_picker_test.dart.
#nullable disable
namespace Worldloom.Test.Features.Interaction;

public static partial class InteractPickerTestLib
{

    public static InteractOffer Offer(string key, Vector3 at, double radius = 0.05, double reach = 0.35)
    {
        return new InteractOffer(key: key, point: at, radius: radius, reach: reach, label: $"E  {key}", name: key, act: () => true);
    }

    public static void MainOf()
    {
        // Cámara en el origen mirando a +x; el viajero un poco delante.
        var eye = new Vector3(default(Vector3.CtorZero));
        var fwd = Vector3.Create(1.0, 0.0, 0.0);
        var me = Vector3.Create(0.3, 0.0, 0.0);
        InteractOffer pick(DartList<InteractOffer> o, object previous = null)
        {
            return InteractPicker.Pick(o, eye: eye, forward: fwd, traveler: me, previous: previous);
        }
        Comprobar.Test("gana el más centrado, no el más cercano", () =>
        {
            var near = InteractPickerTestLib.Offer("cerca", Vector3.Create(0.6, 0.06, 0.0));
            // ~5,7° fuera
            var far = InteractPickerTestLib.Offer("lejos", Vector3.Create(2.0, 0.01, 0.0));
            // casi al centro
            Comprobar.Expect((pick(DartList<InteractOffer>.Of(new InteractOffer[] { near, far })) is { } t1_ ? t1_.Key : default(object)), "lejos");
        });
        Comprobar.Test("fuera del cono angosto no hay objetivo", () =>
        {
            var side = InteractPickerTestLib.Offer("lado", Vector3.Create(1.0, 0.3, 0.0), radius: 0.01);
            // ~16,7°
            Comprobar.Expect(pick(DartList<InteractOffer>.Of(new InteractOffer[] { side })), Comprobar.IsNull);
        });
        Comprobar.Test("el tamaño cuenta: algo grande se toma por el borde", () =>
        {
            double ang = (10L * System.Math.PI) / 180L;
            var at = Vector3.Create(System.Math.Cos(ang), System.Math.Sin(ang), 0.0) * 1.5;
            Comprobar.Expect(pick(DartList<InteractOffer>.Of(new InteractOffer[] { InteractPickerTestLib.Offer("chico", at, radius: 0.01) })), Comprobar.IsNull);
            Comprobar.Expect((pick(DartList<InteractOffer>.Of(new InteractOffer[] { InteractPickerTestLib.Offer("grande", at, radius: 0.2) })) is { } t2_ ? t2_.Key : default(object)), "grande");
        });
        Comprobar.Test("más de 3,5 u del viajero no entra", () =>
        {
            Comprobar.Expect(pick(DartList<InteractOffer>.Of(new InteractOffer[]
            {
                InteractPickerTestLib.Offer("lejísimos", Vector3.Create(4.2, 0.0, 0.0)),
            })), Comprobar.IsNull);
            Comprobar.Expect((pick(DartList<InteractOffer>.Of(new InteractOffer[]
            {
                InteractPickerTestLib.Offer("justo", Vector3.Create(3.7, 0.0, 0.0)),
            })) is { } t3_ ? t3_.Key : default(object)), "justo");
        });
        Comprobar.Test("detrás de la cámara no entra", () =>
        {
            Comprobar.Expect(pick(DartList<InteractOffer>.Of(new InteractOffer[]
            {
                InteractPickerTestLib.Offer("atrás", Vector3.Create(-0.2, 0.0, 0.0)),
            })), Comprobar.IsNull);
        });
        Comprobar.Test("dos en el centro: gana el más cercano a la cámara", () =>
        {
            var a = InteractPickerTestLib.Offer("a", Vector3.Create(1.0, 0.0, 0.0));
            var b = InteractPickerTestLib.Offer("b", Vector3.Create(2.0, 0.0, 0.0));
            Comprobar.Expect((pick(DartList<InteractOffer>.Of(new InteractOffer[] { b, a })) is { } t4_ ? t4_.Key : default(object)), "a");
        });
        Comprobar.Test("el objetivo de antes se queda si está casi igual de centrado", () =>
        {
            double ang = (0.5 * System.Math.PI) / 180L;
            var prev = InteractPickerTestLib.Offer("antes", Vector3.Create(System.Math.Cos(ang * 4L), System.Math.Sin(ang * 4L), 0.0) * 2.0, radius: 0.001);
            var now = InteractPickerTestLib.Offer("ahora", Vector3.Create(System.Math.Cos(ang * 3L), System.Math.Sin(ang * 3L), 0.0) * 2.0, radius: 0.001);
            Comprobar.Expect((pick(DartList<InteractOffer>.Of(new InteractOffer[] { prev, now })) is { } t5_ ? t5_.Key : default(object)), "ahora");
            Comprobar.Expect((pick(DartList<InteractOffer>.Of(new InteractOffer[] { prev, now }), previous: "antes") is { } t6_ ? t6_.Key : default(object)), "antes");
        });
        Comprobar.Test("alcance: el borde a ≤ reach del viajero", () =>
        {
            var o = InteractPickerTestLib.Offer("rama", Vector3.Create(0.66, 0.0, 0.0), radius: 0.05, reach: 0.35);
            Comprobar.Expect(o.InReach(me), Comprobar.IsTrue);
            var far = InteractPickerTestLib.Offer("rama", Vector3.Create(1.5, 0.0, 0.0), radius: 0.05, reach: 0.35);
            Comprobar.Expect(far.InReach(me), Comprobar.IsFalse);
        });
        Comprobar.Test("sin números raros", () =>
        {
            var bad = InteractPickerTestLib.Offer("nan", Vector3.Create(DartDouble.Nan, 0.0, 0.0));
            Comprobar.Expect(pick(DartList<InteractOffer>.Of(new InteractOffer[] { bad })), Comprobar.IsNull);
        });
    }
}
