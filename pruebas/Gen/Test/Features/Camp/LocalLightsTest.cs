// Traducido de test/features/camp/local_lights_test.dart.
#nullable disable
namespace Worldloom.Test.Features.Camp;

public static partial class LocalLightsTestLib
{

    public static LocalLightRequest At(double x, double intensity = 1.0)
    {
        return new LocalLightRequest(Vector3.Create(x, 0.0, 0.0), 6.0, Vector3.Create(1.0, 0.6, 0.3), intensity);
    }

    public static void MainOf()
    {
        var cam = new Vector3(default(Vector3.CtorZero));
        Comprobar.Test("entra con fundido de 0,5 s, no de golpe", () =>
        {
            var p = new LocalLightPicker();
            p.Submit("antorcha", LocalLightsTestLib.At(1.0));
            p.Step(0.1, cam);
            Comprobar.Expect(((LocalLightSlot)(object)p.Slots.Single).Fade, 0L);
            for (long i = 0; i < 3; i++)
            {
                p.Submit("antorcha", LocalLightsTestLib.At(1.0));
                p.Step(0.1, cam);
            }
            Comprobar.Expect(((LocalLightSlot)(object)p.Slots.Single).Fade, Comprobar.CloseTo(0.6, 1e-9));
            for (long i = 0; i < 5; i++)
            {
                p.Submit("antorcha", LocalLightsTestLib.At(1.0));
                p.Step(0.1, cam);
            }
            Comprobar.Expect(((LocalLightSlot)(object)p.Slots.Single).Fade, 1L);
        });
        Comprobar.Test("al dejar de pedirse se apaga con fundido y libera el lugar", () =>
        {
            var p = new LocalLightPicker();
            for (long i = 0; i < 10; i++)
            {
                p.Submit("antorcha", LocalLightsTestLib.At(1.0));
                p.Step(0.1, cam);
            }
            p.Step(0.25, cam);
            Comprobar.Expect(((LocalLightSlot)(object)p.Slots.Single).Fade, Comprobar.CloseTo(0.5, 1e-9));
            Comprobar.Expect(((LocalLightSlot)(object)p.Slots.Single).Light.Position.X, 1L);
            // sigue en su lugar
            p.Step(0.3, cam);
            Comprobar.Expect(p.Slots, Comprobar.IsEmpty);
        });
        Comprobar.Test("como máximo 4: las de mayor intensidad / distancia²", () =>
        {
            var p = new LocalLightPicker();
            for (long k = 0; k < 3; k++)
            {
                for (long i = 0; i < 6; i++)
                {
                    p.Submit($"lejos{i}", LocalLightsTestLib.At(10.0 + i));
                }
                p.Submit("cerca", LocalLightsTestLib.At(2.0));
                p.Submit("fuerte", LocalLightsTestLib.At(12.0, intensity: 50.0));
                p.Step(0.1, cam);
            }
            var keys = p.Slots.Map((System.Func<LocalLightSlot, object>)((LocalLightSlot s) => s.Key)).ToSet();
            Comprobar.Expect(p.Slots.Length, Comprobar.LessThanOrEqualTo(LocalLightPicker.MaxLights));
            Comprobar.Expect(keys, Comprobar.ContainsAll(DartList<object>.Of(new object[] { "cerca", "fuerte" })));
            Comprobar.Expect(keys, Comprobar.IsNot(Comprobar.Contains("lejos5")));
        });
        Comprobar.Test("el límite sube con la calidad y al bajarlo sobran con fundido", () =>
        {
            var p = new LocalLightPicker();
            p.Limit = LocalLightPicker.MaxLights;
            void frame()
            {
                for (long i = 0; i < 20; i++)
                {
                    p.Submit($"luz{i}", LocalLightsTestLib.At(2.0 + i));
                }
                p.Step(0.1, cam);
            }
            for (long k = 0; k < 8; k++)
            {
                frame();
            }
            Comprobar.Expect(p.Slots.Length, LocalLightPicker.MaxLights);
            p.Limit = 4L;
            frame();
            // Las que sobran no se cortan: bajan.
            Comprobar.Expect(p.Slots.Length, LocalLightPicker.MaxLights);
            Comprobar.Expect(p.Slots.Where((LocalLightSlot s) => s.Fade < 1L).Length, LocalLightPicker.MaxLights - 4);
            for (long k = 0; k < 8; k++)
            {
                frame();
            }
            Comprobar.Expect(p.Slots.Length, 4L);
            Comprobar.Expect(p.Slots.Map((System.Func<LocalLightSlot, object>)((LocalLightSlot s) => s.Key)).ToSet(), DartSet<string>.Of(new string[] { "luz0", "luz1", "luz2", "luz3" }));
        });
        Comprobar.Test("lo que parpadea elige por su peso parejo, no por el destello", () =>
        {
            var p = new LocalLightPicker();
            p.Limit = 1L;
            for (long k = 0; k < 10; k++)
            {
                // La luciérnaga, cerca pero apagada este cuadro; la fogata, lejos.
                var o1_ = p.Ask("luciérnaga");
                o1_.Position.SetValues(1.0, 0.0, 0.0);
                o1_.Range = 3.0;
                o1_.Intensity = D.IsEven(k) ? 0.05 : 2.0;
                o1_.Weight = 1.0;
                var o2_ = p.Ask("fogata");
                o2_.Position.SetValues(5.0, 0.0, 0.0);
                o2_.Range = 8.0;
                o2_.Intensity = 7.0;
                p.Step(0.1, cam);
            }
            Comprobar.Expect(((LocalLightSlot)(object)p.Slots.Single).Key, "luciérnaga");
        });
        Comprobar.Test("la luz pedida con peso 0 no ocupa lugar", () =>
        {
            var p = new LocalLightPicker();
            p.Submit("apagada", LocalLightsTestLib.At(1.0, intensity: 0.0));
            p.Step(0.1, cam);
            Comprobar.Expect(p.Slots, Comprobar.IsEmpty);
        });
    }
}
