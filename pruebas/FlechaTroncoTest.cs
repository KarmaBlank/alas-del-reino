#nullable disable
using Worldloom.Features.Combat.Domain;
using Worldloom.Features.Scenery.Domain;
namespace Worldloom.Test.Features.Combat;

/// <summary>La flecha se clava en el tronco que se ve (`combate.md` §18.30).</summary>
public static class FlechaTroncoTestLib
{
    public static void MainOf()
    {
        // Un pino: tronco de 0,2 de radio y 1 de bajo copa; la copa llega casi al suelo.
        var up = Vector3.Create(0, 1, 0);
        var data = new DartList<double>();
        new Obstacle(up * 0.5, up, 0.18, halfLength: 0.3).WriteTo(data);
        new Obstacle(up * 4, up, 1.5, squash: 2).WriteTo(data);
        var o = new SceneryObstacles();
        o.Put("p", DartTyped.Float32ListFromList(data), new long[] { 7, 7 });
        Comprobar.Test("se clava en la corteza a cualquier alto y no en el aire de la copa", () =>
        {
            foreach (var h in new[] { 0.3, 2.0, 5.0 })
            {
                var hit = o.ArrowAlong(Vector3.Create(-4, h, 0.01), Vector3.Create(4, h, 0.01), 0.01, _ => (0.76, 0.27));
                var radius = 0.2 * (0.76 + (0.27 - 0.76) * h / 7);
                Comprobar.Expect(hit != null, Comprobar.IsTrue);
                Comprobar.Expect(-4 + 8 * hit.Value.T, Comprobar.CloseTo(-radius, 0.005));
            }
        });
        Comprobar.Test("por entre las hojas pasa de largo", () =>
            Comprobar.Expect(o.ArrowAlong(Vector3.Create(-4, 3, 0.8), Vector3.Create(4, 3, 0.8), 0.01, _ => (0.76, 0.27)) == null, Comprobar.IsTrue));
        Comprobar.Test("cayendo casi vertical también la encuentra", () =>
            Comprobar.Expect(TrunkHit.Along(Vector3.Create(0.5, 6, 0), Vector3.Create(0, 1, 0), up * 0, up * 7, 0.2, 0.05) is > 0 and < 1, Comprobar.IsTrue));
    }
}
