// Traducido de test/features/colossi/deck_probe_test.dart.
#nullable disable
namespace Worldloom.Test.Features.Colossi;

public static partial class DeckProbeTestLib
{

    /// <summary>
    /// La prueba del lomo (`colosales.md` §12.6.2, pedido del dueño
    /// 2026-12-09: «revisa bien las colisiones encima de los titanes»): en
    /// cada especie, desde el centro del lomo en 8 rumbos hasta el borde, sin
    /// caer y sin cruzar ninguna malla sólida.
    /// </summary>
    public static void MainOf()
    {
        // Es larga: `WL_PARTE=1/4` hace solo un cuarto, para correrla en varios procesos.
        var part = (System.Environment.GetEnvironmentVariable("WL_PARTE") ?? "0/1").Split('/');
        var turn = 0;
        foreach (var kind in ColossusKind.Values)
        {
            if (turn++ % int.Parse(part[1]) != int.Parse(part[0]) % int.Parse(part[1])) continue;
            Comprobar.Test($"{kind.Label}: 8 rumbos por el lomo sin caer ni atravesar", () =>
            {
                var r = DeckProbe.Run(kind);
                D.Print(r.Summary);
                Comprobar.Expect(r.Safe, 8L, reason: r.Summary);
                Comprobar.Expect(r.Crossings, 0L, reason: r.Summary);
            }, timeout: new Timeout(new DartDuration(minutes: 5L)));
        }
    }
}
