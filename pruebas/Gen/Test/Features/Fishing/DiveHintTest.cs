// Traducido de test/features/fishing/dive_hint_test.dart.
#nullable disable
namespace Worldloom.Test.Features.Fishing;

public static partial class DiveHintTestLib
{

    // Que se entienda que se puede bucear montado (pesca_y_cocina.md §5.6).
    public static void MainOf()
    {
        (string Prompt, string Toast) step(DiveHint h, bool swimMount = true, bool inWater = true, bool diving = false)
        {
            return h.Update(0.1, swimMount: swimMount, inWater: inWater, diving: diving);
        }
        Comprobar.Test("flotando montado en una de agua, dice cómo bucear", () =>
        {
            var h = new DiveHint();
            Comprobar.Expect(step(h).Prompt, DiveHint.FloatText);
        });
        Comprobar.Test("a pie, en tierra o en una que no bucea, nada", () =>
        {
            var h = new DiveHint();
            Comprobar.Expect(step(h, swimMount: false).Prompt, Comprobar.IsNull);
            Comprobar.Expect(step(h, inWater: false).Prompt, Comprobar.IsNull);
        });
        Comprobar.Test("al hundirse: el aire una sola vez y cómo subir unos segundos", () =>
        {
            var h = new DiveHint();
            (string Prompt, string Toast) first = step(h, diving: true);
            Comprobar.Expect(first.Toast, DiveHint.AirText);
            Comprobar.Expect(first.Prompt, DiveHint.DiveText);
            for (double t = 0.0; t < DiveHint.ReminderSeconds + 0.5; t += 0.1)
            {
                step(h, diving: true);
            }
            Comprobar.Expect(step(h, diving: true).Prompt, Comprobar.IsNull);
            step(h);
            // sube
            Comprobar.Expect(step(h, diving: true).Toast, Comprobar.IsNull, reason: "una sola vez");
        });
        Comprobar.Test("tras unos buceos ya no hace falta", () =>
        {
            var h = new DiveHint();
            for (long i = 0; i < DiveHint.LearnedAfter; i++)
            {
                step(h, diving: true);
                step(h);
            }
            Comprobar.Expect(h.Dives, DiveHint.LearnedAfter);
            Comprobar.Expect(step(h).Prompt, Comprobar.IsNull);
            // Ni el recordatorio de subir en el buceo siguiente.
            Comprobar.Expect(step(h, diving: true).Prompt, Comprobar.IsNull);
        });
    }
}
