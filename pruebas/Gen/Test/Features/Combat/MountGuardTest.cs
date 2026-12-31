// Traducido de test/features/combat/mount_guard_test.dart.
#nullable disable
namespace Worldloom.Test.Features.Combat;

public static partial class MountGuardTestLib
{

    /// <summary>`combate.md` §9.2: la pelea montada dura y se lee.</summary>
    public static void MainOf()
    {
        Comprobar.Test("montada aguanta: hacen falta 17 golpes o más para cansarla", () =>
        {
            // Nv 1 (~36 de aguante) contra golpes de una salvaje más fuerte.
            const double maxHp = 36.0;
            foreach (double hit in DartList<double>.Of(new double[] { 8.0, 20.0, 40.0, 90.0 }))
            {
                double hp = maxHp;
                long hits = 0;
                while (hp > 0L)
                {
                    hp -= MountGuard.Taken(hit, maxHp);
                    hits++;
                }
                Comprobar.Expect(hits, Comprobar.GreaterThanOrEqualTo(17L), reason: $"golpe {D.S(hit)}");
            }
            // Un golpe chico pega menos que entero (el jinete la cubre).
            Comprobar.Expect(MountGuard.Taken(4.0, maxHp), Comprobar.LessThan(4L));
        });
        Comprobar.Test("a ~2 s por golpe, la pelea montada pasa de 30 s", () => { Comprobar.Expect(2L / MountGuard.Cap, Comprobar.GreaterThan(30L)); });
        Comprobar.Test("avisa una vez al bajar del 30 % y se rearma al reponerse", () =>
        {
            Comprobar.Expect(MountGuard.Warn(0.5, warned: false), Comprobar.IsFalse);
            Comprobar.Expect(MountGuard.Warn(0.3, warned: false), Comprobar.IsTrue);
            Comprobar.Expect(MountGuard.Warn(0.2, warned: true), Comprobar.IsFalse);
            Comprobar.Expect(MountGuard.RearmAt, Comprobar.GreaterThan(MountGuard.WarnAt));
        });
        Comprobar.Test("F6 montado: del borde de la montura, a 6 u o más", () =>
        {
            foreach (double size in DartList<double>.Of(new double[] { 0.8, 1.5, 3.0 }))
            {
                // El borde: ~0,5 × tamaño del centro.
                Comprobar.Expect(MountGuard.PracticeGap(size) - 0.5 * size, Comprobar.GreaterThanOrEqualTo(6L));
            }
        });
        Comprobar.Test("F6 en el ave: fuera de la punta del ala, a 6 u o más", () =>
        {
            foreach (double span in DartList<double>.Of(new double[] { 2.0, 3.7, 6.0 }))
            {
                Comprobar.Expect(MountGuard.BirdGap(span) - (span / 2L), Comprobar.GreaterThanOrEqualTo(6L));
            }
        });
        Comprobar.Test("al bajarse la montura queda fuera de su cuerpo", () =>
        {
            foreach (double size in DartList<double>.Of(new double[] { 0.8, 1.5, 3.0 }))
            {
                Comprobar.Expect(MountPickup.Aside(size), Comprobar.GreaterThan(0.5 * size + 0.5));
            }
        });
        Comprobar.Test("cada tecla montado sale una vez, con el nombre entero", () =>
        {
            var s = MountControls.Slots(basic: "Mordisco", second: "Rayo de luna creciente", charged: "Rayo de luna llena");
            var keys = D.Build(new DartList<string>(), l1_ =>
            {
                foreach ((string Key, string Label, double Ready) x in s)
                {
                    l1_.Add(x.Key);
                }
            });
            Comprobar.Expect(keys.ToSet().Length, keys.Length);
            Comprobar.Expect(keys.Where((string k) => k == "Z").Length, 1L);
            Comprobar.Expect(s.FirstWhere(((string Key, string Label, double Ready) x) => x.Key == "Z").Label, "Rayo de luna llena");
        });
    }
}
