// Traducido de test/features/creatures/hold_on_test.dart.
#nullable disable
namespace Worldloom.Test.Features.Creatures;

public static partial class HoldOnTestLib
{

    /// <summary>
    /// Juega la prueba a [fps]: [lean] recibe el estado y dice cómo te
    /// inclinas. Devuelve cómo terminó y en cuántos segundos.
    /// </summary>
    public static (HoldOn, double) _play(long seed, System.Func<HoldOn, double, (double, double)> lean, double difficulty = 0.0, double fps = 60.0)
    {
        var h = new HoldOn(seed: seed, difficulty: difficulty);
        double t = 0.0;
        while ((h.Result == HoldResult.Going) && t < 90L)
        {
            var (x, y) = lean(h, t);
            h.Step(1L / fps, x, y);
            t += 1L / fps;
        }
        return (h, t);
    }

    public static (double, double) _good(HoldOn h, double t)
    {
        return (h.Buck is null) ? (0.0, 0.0) : (h.Buck.X, h.Buck.Y);
    }

    /// <summary>Ve el aviso [delay] s tarde.</summary>
    public static System.Func<HoldOn, double, (double, double)> _late(double delay)
    {
        Buck seen = default;
        double since = 0.0;
        return (HoldOn h, double t) =>
        {
            if (h.Buck != seen)
            {
                seen = h.Buck;
                since = t;
            }
            if ((seen is null) || t - since < delay)
            {
                return (0.0, 0.0);
            }
            return (seen.X, seen.Y);
        };
    }

    public static void MainOf()
    {
        var seeds = DartList<long>.Unmodifiable(new long[] { 1L, 2L, 3L, 7L, 42L, 99L, 1234L, 6868L });
        Comprobar.Test("sin tocar nada, te tira", () =>
        {
            foreach (double d in DartList<double>.Of(new double[] { 0.0, 0.5, 1.0 }))
            {
                foreach (long s in seeds)
                {
                    var (h, t) = HoldOnTestLib._play(s, (HoldOn _1, double _2) => (0.0, 0.0), difficulty: d);
                    Comprobar.Expect(h.Result, HoldResult.Thrown, reason: $"{s} {D.S(d)}");
                    Comprobar.Expect(t, Comprobar.GreaterThan(4L));
                }
            }
        });
        Comprobar.Test("aguantando bien llegas en el tiempo de la tabla", () =>
        {
            foreach (double d in DartList<double>.Of(new double[] { 0.0, 0.5, 1.0 }))
            {
                foreach (long s in seeds)
                {
                    var (h, t) = HoldOnTestLib._play(s, HoldOnTestLib._good, difficulty: d);
                    Comprobar.Expect(h.Result, HoldResult.Tamed);
                    // Cada tirón limpio adelanta: menos que los 14 + 6·d de aguantar.
                    Comprobar.Expect(t, Comprobar.InInclusiveRange(9L + 3L * d, 14L + 6L * d));
                }
            }
        });
        Comprobar.Test("una sola tecla siempre, o todas a la vez, no alcanza", () =>
        {
            foreach (long s in seeds)
            {
                foreach ((double, double) lean in DartList<(double, double)>.Of(new (double, double)[] { (1.0, 0.0), (-1.0, 0.0), (0.0, -1.0), (1.0, -1.0) }))
                {
                    var (h, _) = HoldOnTestLib._play(s, (HoldOn _1, double _2) => lean);
                    Comprobar.Expect(h.Result, HoldResult.Thrown, reason: $"{s} {D.S(lean)}");
                }
            }
        });
        Comprobar.Test("reaccionar tarde, pero dentro del aviso, alcanza", () =>
        {
            foreach (long s in seeds)
            {
                Comprobar.Expect(HoldOnTestLib._play(s, HoldOnTestLib._late(0.35)).Item1.Result, HoldResult.Tamed);
                Comprobar.Expect(HoldOnTestLib._play(s, HoldOnTestLib._late(0.7), difficulty: 1.0).Item1.Result, HoldResult.Tamed);
            }
        });
        Comprobar.Test("avisa con tiempo: se puede leer y reaccionar (antes 0,55 s)", () =>
        {
            foreach (double d in DartList<double>.Of(new double[] { 0.0, 0.5, 1.0 }))
            {
                var h = new HoldOn(seed: 7L, difficulty: d);
                DartList<double> tells = new DartList<double>();
                double told = 0.0;
                while (h.Result == HoldResult.Going)
                {
                    var was = h.Phase;
                    var (x, y) = HoldOnTestLib._good(h, 0.0);
                    h.Step((double)1L / 60L, x, y);
                    if (h.Phase == BuckPhase.Tell)
                    {
                        told += (double)1L / 60L;
                    }
                    if ((was == BuckPhase.Tell) && (h.Phase == BuckPhase.Pull))
                    {
                        tells.Add(told);
                        told = 0.0;
                    }
                }
                Comprobar.Expect(tells.Length, Comprobar.GreaterThan(2L));
                Comprobar.Expect(tells.Take(2L), Comprobar.EveryElement(Comprobar.GreaterThan(1.7)));
                Comprobar.Expect(tells, Comprobar.EveryElement(Comprobar.GreaterThan(0.8)));
            }
        });
        Comprobar.Test("sin entender nada, los dos primeros tirones no te tiran", () =>
        {
            foreach (double d in DartList<double>.Of(new double[] { 0.0, 0.5, 1.0 }))
            {
                foreach (long s in seeds)
                {
                    var (h, _) = HoldOnTestLib._play(s, (HoldOn _1, double _2) => (0.0, 0.0), difficulty: d);
                    Comprobar.Expect(h.Bucks, Comprobar.GreaterThanOrEqualTo(2L), reason: $"{s} {D.S(d)}");
                }
            }
        });
        Comprobar.Test("un principiante que tarda 0,9 s igual la calma si es fácil", () =>
        {
            foreach (long s in seeds)
            {
                Comprobar.Expect(HoldOnTestLib._play(s, HoldOnTestLib._late(0.9)).Item1.Result, HoldResult.Tamed, reason: $"{s}");
            }
        });
        Comprobar.Test("el aro del aviso baja de 1 a 0 y dice si vas bien", () =>
        {
            var h = new HoldOn(seed: 3L);
            while (h.Phase != BuckPhase.Tell)
            {
                h.Step((double)1L / 60L, 0.0, 0.0);
            }
            double last = h.Lead;
            Comprobar.Expect(last, Comprobar.GreaterThan(0.95));
            while (h.Phase == BuckPhase.Tell)
            {
                var (x, y) = HoldOnTestLib._good(h, 0.0);
                h.Step((double)1L / 60L, x, y);
                Comprobar.Expect(h.Lead, Comprobar.LessThanOrEqualTo(last));
                last = h.Lead;
            }
            Comprobar.Expect(last, Comprobar.LessThan(0.05));
            Comprobar.Expect(h.Leaning, Comprobar.IsTrue);
            h.Step((double)1L / 60L, -h.Buck.X, -h.Buck.Y);
            Comprobar.Expect(h.Leaning, Comprobar.IsFalse);
        });
        Comprobar.Test("igual a 30 y a 144 FPS", () =>
        {
            foreach (long s in seeds)
            {
                (HoldOn, double) a = HoldOnTestLib._play(s, HoldOnTestLib._good, fps: 30.0);
                (HoldOn, double) b = HoldOnTestLib._play(s, HoldOnTestLib._good, fps: 144.0);
                Comprobar.Expect(a.Item1.Bucks, b.Item1.Bucks);
                Comprobar.Expect(a.Item2, Comprobar.CloseTo(b.Item2, 0.08));
            }
        });
        Comprobar.Test("todo tirón avisa antes y nunca se repite seguido", () =>
        {
            var h = new HoldOn(seed: 5L);
            var phase = h.Phase;
            Buck last = default;
            for (long i = 0; i < 1200 && (h.Result == HoldResult.Going); i++)
            {
                var (x, y) = HoldOnTestLib._good(h, 0.0);
                h.Step((double)1L / 60L, x, y);
                if (h.Phase == phase)
                {
                    continue;
                }
                if (h.Phase == BuckPhase.Pull)
                {
                    Comprobar.Expect(phase, BuckPhase.Tell);
                }
                if (h.Phase == BuckPhase.Tell)
                {
                    Comprobar.Expect(h.Buck, Comprobar.IsNot(last));
                    last = h.Buck;
                }
                phase = h.Phase;
            }
        });
        Comprobar.Test("la dificultad crece con el tamaño, lo rara y el vuelo", () =>
        {
            double small = HoldOn.DifficultyOf(size: 0.8);
            Comprobar.Expect(small, 0L);
            Comprobar.Expect(HoldOn.DifficultyOf(size: 2.0), Comprobar.GreaterThan(small));
            Comprobar.Expect(HoldOn.DifficultyOf(size: 2.5, picky: true, flies: true), 1L);
        });
    }
}
