#nullable disable
using Worldloom.Features.Player.Domain;
namespace Worldloom.Test.Features.Player;

/// <summary>Saltar sobre algo que se mueve no duele (`loop_criaturas.md` §14.1).</summary>
public static class SaltoTitanTestLib
{
    /// <summary>Un salto de 0,73 u sobre un lomo que se mueve a [deck] u/s; [late]: ya venía cayendo un paso.</summary>
    static double Jump(double deck, bool late)
    {
        var m = new FallMeter();
        const double dt = 1 / 120.0;
        double ground = 12600, y = 0, v = 3.2;
        if (late) m.Step(ground, falling: true, landed: false);
        for (var i = 0; i < 600; i++)
        {
            v -= 7 * dt;
            y += v * dt;
            ground += deck * dt;
            m.Carried(deck * dt);
            if (y <= 0) return m.Step(ground, falling: false, landed: true);
            m.Step(ground + y, falling: true, landed: false, jumped: true);
        }
        return double.NaN;
    }

    public static void MainOf() => Comprobar.Test("saltar en el lomo de un titán que sube o baja no quita vida", () =>
    {
        foreach (var deck in new[] { -3.0, -0.5, 0, 0.5, 3 })
            foreach (var late in new[] { false, true })
                Comprobar.Expect(Health.FallDamage(Jump(deck, late)), Comprobar.CloseTo(0, 0));
    });
}
