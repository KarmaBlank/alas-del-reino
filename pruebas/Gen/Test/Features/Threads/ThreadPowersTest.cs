// Traducido de test/features/threads/thread_powers_test.dart.
#nullable disable
namespace Worldloom.Test.Features.Threads;

public static partial class ThreadPowersTestLib
{

    /// <summary>Los poderes salen de los santuarios despiertos (§3).</summary>
    public static void MainOf()
    {
        Comprobar.Test("el primero da el planeo y el segundo el gancho", () =>
        {
            Comprobar.Expect(new ThreadPowers(0L).GlideLevel, Comprobar.IsNull);
            Comprobar.Expect(new ThreadPowers(0L).HookLevel, Comprobar.IsNull);
            Comprobar.Expect(new ThreadPowers(1L).Glide, 1L);
            Comprobar.Expect(new ThreadPowers(1L).HookLevel, Comprobar.IsNull);
            Comprobar.Expect(new ThreadPowers(2L).Hook, 1L);
        });
        Comprobar.Test("con 12 ya está todo: los demás son puntos de viaje", () =>
        {
            Comprobar.Expect(ThreadPowers.Needed, 12L);
            Comprobar.Expect(new ThreadPowers(12L).BonusLife, 50L);
            Comprobar.Expect(new ThreadPowers(850L).BonusLife, 50L);
            Comprobar.Expect(new ThreadPowers(850L).Hook, new ThreadPowers(12L).Hook);
            Comprobar.Expect(ThreadPowers.GainOf(12L), ThreadGain.Life);
            Comprobar.Expect(ThreadPowers.GainOf(13L), ThreadGain.Travel);
            Comprobar.Expect(ThreadPowers.WordsOf(12L).Title, "Alcanzaste tu máximo poder");
            Comprobar.Expect(ThreadPowers.WordsOf(13L).Title, "Nuevo punto de viaje rápido");
        });
        Comprobar.Test("cada uno de los 12 da algo y nada baja", () =>
        {
            for (long n = 1; n <= ThreadPowers.Needed; n++)
            {
                var a = new ThreadPowers(n - 1);
                var b = new ThreadPowers(n);
                long more = (b.Glide - a.Glide) + (b.Hook - a.Hook) + ((b.BonusLife > a.BonusLife) ? 1L : 0L);
                Comprobar.Expect(more, 1L, reason: $"santuario {n}");
                if (b.Glide > a.Glide && a.Glide > 0)
                {
                    Comprobar.Expect(b.GlideLevel.Sink, Comprobar.LessThan(a.GlideLevel.Sink));
                }
                if (b.Hook > a.Hook && a.Hook > 0)
                {
                    Comprobar.Expect(b.HookLevel.Range, Comprobar.GreaterThan(a.HookLevel.Range));
                }
            }
            Comprobar.Expect(ThreadPowers.Full.BonusLife, 0L);
            Comprobar.Expect(new ThreadPowers(9L).BonusLife, 20L);
        });
        Comprobar.Test("a la criatura basta con que le asome una parte", () =>
        {
            var prey = new HookPrey(spheres: DartList<(Vector3, double)>.Of(new (Vector3, double)[]
            {
                (Vector3.Create(16.0, 0.0, 0.0), 0.6),
                (Vector3.Create(15.0, 1.0, 0.0), 0.3),
            }), at: (() => new Vector3(default(Vector3.CtorZero))), arrive: 1.0, valid: () => true, mount: () =>
            {
            });
            var dir = Vector3.Create(1.0, 0.0, 0.0);
            double? hit(System.Func<Vector3, double, bool> seen)
            {
                return prey.Along(Vector3.Create(0.0, 0.3, 0.0), dir, 40.0, seen: seen);
            }
            Comprobar.Expect(hit((Vector3 c, double r) => c.Y > 0.5), Comprobar.CloseTo(15L, 1e-9));
            Comprobar.Expect(hit((Vector3 c, double r) => c.Y < 0.5), Comprobar.CloseTo(16L, 1e-9));
            Comprobar.Expect(hit((Vector3 c, double r) => false), Comprobar.IsNull);
        });
    }
}
