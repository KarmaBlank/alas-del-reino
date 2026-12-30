// Traducido de test/features/combat/mount_log_test.dart.
#nullable disable
namespace Worldloom.Test.Features.Combat;

public static partial class MountLogTestLib
{

    /// <summary>`combate.md` §9.2: el registro de la pelea montada en `--prueba`.</summary>
    public static void MainOf()
    {
        Comprobar.Test("el clic dice a qué distancia estaba y por qué no salió", () =>
        {
            var l = MountLog.Click(t: 3.25, move: "básico", nearest: 4.04, reach: 2.4, inReach: 0L, aimed: 0L, result: "fuera de alcance");
            Comprobar.Expect(l, Comprobar.Contains("3.25 s"));
            Comprobar.Expect(l, Comprobar.Contains("4.0 u"));
            Comprobar.Expect(l, Comprobar.Contains("(2.4 u)"));
            Comprobar.Expect(l, Comprobar.EndsWith("→ fuera de alcance"));
            Comprobar.Expect(MountLog.Click(t: 0.0, move: "básico", nearest: DartDouble.Infinity, reach: 2.4, inReach: 0L, aimed: 0L, result: "sin pelea"), Comprobar.Contains("—"));
        });
        Comprobar.Test("el golpe dice quién, cuánto y el aguante antes y después", () =>
        {
            var l = MountLog.Hit(t: 1.0, from: "Tu ave", to: "Lobo", damage: 7.2, hpAfter: 45.0, maxHp: 60.0);
            Comprobar.Expect(l, Comprobar.Contains("Tu ave → Lobo"));
            Comprobar.Expect(l, Comprobar.Contains("daño 7.2"));
            Comprobar.Expect(l, Comprobar.Contains("aguante 52 → 45 de 60"));
        });
    }
}
