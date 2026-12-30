#nullable disable
using Worldloom.Features.Resources.Domain;
namespace Worldloom.Test.Features.Resources;

/// <summary>Lo que sueltas se queda en el suelo (`recursos.md` §6.2).</summary>
public static class OwnDropsTestLib
{
    public static void MainOf()
    {
        var at = Vector3.Create(0, 12500, 0);
        Comprobar.Test("lo que solté no vuelve hasta que me alejo", () =>
        {
            var o = new OwnDrops();
            o.Shed("madera", at, 0);
            Comprobar.Expect(o.Holds(7, "madera", at, 0.1, 0.2), Comprobar.IsTrue);
            Comprobar.Expect(o.Holds(7, "madera", at, 0.5, 60), Comprobar.IsTrue);
            Comprobar.Expect(o.Holds(7, "madera", at, 1.2, 61), Comprobar.IsFalse);
            Comprobar.Expect(o.Holds(7, "madera", at, 0.1, 62), Comprobar.IsFalse);
        });
        Comprobar.Test("lo de los demás y lo que cae solo se recoge como siempre", () =>
        {
            var o = new OwnDrops();
            o.Shed("madera", at, 0);
            Comprobar.Expect(o.Holds(1, "piedra", at, 0.1, 0.1), Comprobar.IsFalse);
            Comprobar.Expect(o.Holds(2, "madera", at + Vector3.Create(0.5, 0, 0), 0.1, 0.1), Comprobar.IsFalse);
        });
    }
}
