#nullable disable
namespace Worldloom.Test.Features.Creatures;

/// <summary>
/// `colosales.md` §12.6.11 y `primera_persona.md` §12.3: metido entre dos postes
/// el cuerpo no salta de uno al otro, y la mano no se redondea con el planeta.
/// </summary>
public static partial class FirmeEnElLomoTestLib
{
    public static void MainOf()
    {
        foreach (var gap in new[] { 0.5, 0.8, 0.95 })
            foreach (var rule in new[] { true, false })
                Comprobar.Test($"cuerpo de 1 u entre dos paredes a {gap} u: {(rule ? "quieto" : "sin la regla salta de una a otra")}", () =>
                {
                    // Cada pared saca del todo, como en el juego cuando una toca el pecho y la otra las patas.
                    Vector3 push(Vector3 p)
                    {
                        double l = System.Math.Max(0, 0.5 - gap / 2 - p.X), r = System.Math.Max(0, p.X + 0.5 - gap / 2);
                        return l + r > 0 ? Vector3.Create(l - r, 0, 0) : null;
                    }
                    var at = Vector3.Create(0.5 - gap / 2, 0, 0);
                    double most = 0;
                    for (var i = 0; i < 60; i++)
                    {
                        var d = rule ? FlightPhysics.Settled(at, push) : push(at);
                        if (d is null) continue;
                        at = at + d;
                        if (i >= 10) most = System.Math.Max(most, d.Length);
                    }
                    Comprobar.Expect(most, rule ? Comprobar.LessThan(0.001) : Comprobar.GreaterThan(0.02));
                });

        Comprobar.Test("contra una sola pared, el empujón es el de siempre", () =>
        {
            Vector3 push(Vector3 p) => p.X < 0.5 ? Vector3.Create(0.5 - p.X, 0, 0) : null;
            Comprobar.Expect(FlightPhysics.Settled(Vector3.Create(0.2, 0, 0), push).X, Comprobar.CloseTo(0.3, 1e-6));
        });

        Comprobar.Test("la mano mide su lugar desde los ojos, sin el redondeo del planeta", () =>
        {
            var view = new Node { EyeAt = Vector3.Create(8123.4567, 7001.123, 6011.77) };
            var arm = new Node(); var tool = new Node();
            view.Add(arm); arm.Add(tool);
            view.Position = view.EyeAt.Clone();
            arm.Position = Vector3.Create(0.0503, -0.04007, 0.15011);
            tool.Position = Vector3.Create(0.00123, 0.0201, 0.0);
            var at = tool.FromEye().GetTranslation();
            Comprobar.Expect(at.DistanceTo(Vector3.Create(0.05153, -0.01997, 0.15011)), Comprobar.LessThan(1e-6));
            Comprobar.Expect(new Node().FromEye(), Comprobar.IsNull);
        });
    }
}
