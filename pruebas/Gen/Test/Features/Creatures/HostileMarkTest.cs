// Traducido de test/features/creatures/hostile_mark_test.dart.
#nullable disable
namespace Worldloom.Test.Features.Creatures;

public static partial class HostileMarkTestLib
{

    // La marca de las que te pueden atacar (`criaturas.md` §5.2.3).
    public static void MainOf()
    {
        Comprobar.Test("solo las territoriales; las nocturnas, de noche", () =>
        {
            Comprobar.Expect(HostileMark.CanAttack(territorial: true, nocturnal: false, night: 0.0), Comprobar.IsTrue);
            Comprobar.Expect(HostileMark.CanAttack(territorial: false, nocturnal: false, night: 1.0), Comprobar.IsFalse);
            Comprobar.Expect(HostileMark.CanAttack(territorial: true, nocturnal: true, night: 0.0), Comprobar.IsFalse);
            Comprobar.Expect(HostileMark.CanAttack(territorial: true, nocturnal: true, night: 1.0), Comprobar.IsTrue);
        });
        Comprobar.Test("cerca, o lejos solo si te notó", () =>
        {
            double t(double d, bool n)
            {
                return HostileMark.Target(canAttack: true, distance: d, noticed: n);
            }
            Comprobar.Expect(t(8.0, false), 1L);
            Comprobar.Expect(t(20.0, false), 0L);
            Comprobar.Expect(t(20.0, true), 1L);
            Comprobar.Expect(t(40.0, true), 0L);
            Comprobar.Expect(HostileMark.Target(canAttack: false, distance: 2.0, noticed: true), 0L);
        });
        Comprobar.Test("aparece y se va con fundido, sin saltos", () =>
        {
            double a = 0.0;
            a = HostileMark.Step(a, 1.0, (double)1L / 60L);
            Comprobar.Expect(a, Comprobar.InExclusiveRange(0L, 0.1));
            for (long i = 0; i < 120; i++)
            {
                a = HostileMark.Step(a, 1.0, (double)1L / 60L);
            }
            Comprobar.Expect(a, Comprobar.GreaterThan(0.95));
            double b = HostileMark.Step(a, 0.0, (double)1L / 60L);
            Comprobar.Expect(b, Comprobar.LessThan(a));
            Comprobar.Expect(b, Comprobar.GreaterThan(0.9));
        });
        Comprobar.Test("chica y sutil", () =>
        {
            Comprobar.Expect(HostileMark.Side(1.0), Comprobar.LessThan(0.12));
            Comprobar.Expect(HostileMark.Side(10.0), Comprobar.LessThan(0.2));
            Comprobar.Expect(HostileMark.Opacity, Comprobar.LessThanOrEqualTo(0.75));
        });
    }
}
