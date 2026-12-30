// Traducido de test/features/guide/practice_clearing_test.dart.
#nullable disable
namespace Worldloom.Test.Features.Guide;

public static partial class PracticeClearingTestLib
{
    public const double _r = 12500.0;

    /// <summary>Distancia por la superficie entre dos puntos (u).</summary>
    public static double _arc(Vector3 a, Vector3 b)
    {
        return System.Math.Acos(D.Clamp((double)a.Normalized().Dot(b.Normalized()), -1.0, 1.0)) * PracticeClearingTestLib._r;
    }

    /// <summary>La misma dirección (vector_math es float32: ~1 u a este radio).</summary>
    public static bool _same(Vector3 a, Vector3 b)
    {
        return (a.Normalized() - b.Normalized()).Length < 1e-4;
    }

    public static void MainOf()
    {
        var start = Vector3.Create(0.3, 0.8, 0.52).Normalized() * PracticeClearingTestLib._r;
        ClearingLayout find(long seed, System.Func<Vector3, double> surface = null, System.Func<Vector3, bool> water = null)
        {
            return PracticeClearing.Find(start: start, seed: seed, surface: surface ?? (System.Func<Vector3, double>)((Vector3 _1) => PracticeClearingTestLib._r), water: water ?? (System.Func<Vector3, bool>)((Vector3 _1) => false));
        }
        Comprobar.Test("la misma semilla da el mismo claro; otra, otro", () =>
        {
            var a = find(42L).Center;
            var b = find(42L).Center;
            var c = find(7L).Center;
            Comprobar.Expect((a - b).Length, Comprobar.LessThan(1e-6));
            Comprobar.Expect((a - c).Length, Comprobar.GreaterThan(1L));
        });
        Comprobar.Test("entre 12 y 24 u del inicio", () =>
        {
            for (long seed = 0; seed < 30; seed++)
            {
                foreach (var d in PracticeClearing.Candidates(start, seed))
                {
                    double s = PracticeClearingTestLib._arc(start, d * PracticeClearingTestLib._r);
                    Comprobar.Expect(s, Comprobar.InInclusiveRange(11.5, 24.5));
                }
            }
        });
        Comprobar.Test("salta el agua y la pendiente fuerte", () =>
        {
            var cands = PracticeClearing.Candidates(start, 3L);
            var bad = cands.Take(5L).ToList();
            // Los 2 primeros son agua; los 3 siguientes, un montículo empinado.
            var l = find(3L, water: (Vector3 d) => bad.Take(2L).Any((Vector3 b) => PracticeClearingTestLib._same(b, d)), surface: (Vector3 d) => bad.Skip(2L).Any((Vector3 b) => PracticeClearingTestLib._arc(b, d) < 1L) ? PracticeClearingTestLib._r + 5L : PracticeClearingTestLib._r);
            Comprobar.Expect(bad.Any((Vector3 b) => PracticeClearingTestLib._same(b, l.Center)), Comprobar.IsFalse);
            Comprobar.Expect(PracticeClearingTestLib._same(l.Center, cands[5]), Comprobar.IsTrue);
        });
        Comprobar.Test("prefiere un claro a la vista: una loma en medio lo descarta", () =>
        {
            var cands = PracticeClearing.Candidates(start, 3L);
            var first = ((Vector3)(object)cands.First);
            // Una loma de 3 u a mitad de camino hacia el primero.
            var mid = (start.Normalized() + first).Normalized();
            double hill(Vector3 d)
            {
                return (PracticeClearingTestLib._arc(mid, d) < 2L) ? PracticeClearingTestLib._r + 3L : PracticeClearingTestLib._r;
            }
            Comprobar.Expect(PracticeClearing.InSight(start, first, hill), Comprobar.IsFalse);
            Comprobar.Expect(PracticeClearing.InSight(start, first, (Vector3 _1) => PracticeClearingTestLib._r), Comprobar.IsTrue);
            var l = find(3L, surface: hill);
            Comprobar.Expect(PracticeClearingTestLib._same(l.Center, first), Comprobar.IsFalse);
            Comprobar.Expect(PracticeClearing.InSight(start, l.Center.Normalized(), hill), Comprobar.IsTrue);
            // Si ninguno se ve, el primero en tierra y plano igual.
            var all = find(3L, surface: (Vector3 d) => (PracticeClearingTestLib._arc(start, d) > 1L && PracticeClearingTestLib._arc(start, d) < 5L) ? PracticeClearingTestLib._r + 4L : PracticeClearingTestLib._r);
            Comprobar.Expect(PracticeClearingTestLib._same(all.Center, first), Comprobar.IsTrue);
        });
        Comprobar.Test("todo empinado: el más plano, nunca encima del jugador", () =>
        {
            var l = find(1L, surface: (Vector3 d) => PracticeClearingTestLib._r + 0.5 * PracticeClearingTestLib._arc(start, d));
            Comprobar.Expect(PracticeClearingTestLib._arc(start, l.Center.Normalized()) > 11, Comprobar.IsTrue);
        });
        Comprobar.Test("sin candidato bueno, el inicio", () =>
        {
            var l = find(1L, water: (Vector3 _1) => true);
            Comprobar.Expect(PracticeClearingTestLib._same(l.Center, start), Comprobar.IsTrue);
        });
        Comprobar.Test("elige el más plano (no el primero que sirve)", () =>
        {
            var cands = PracticeClearing.Candidates(start, 3L);
            // Un montículo suave (~10°) en cada candidato, salvo los de la
            // dirección del 7.
            var flat = cands[7];
            var bumps = D.Build(new DartList<Vector3>(), l1_ =>
            {
                for (long i = 0; i < cands.Length; i++)
                {
                    if ((D.Mod(i, 8)) != 7)
                    {
                        l1_.Add(cands[i]);
                    }
                }
            });
            double slope(Vector3 d)
            {
                double h = 0.0;
                foreach (var c in bumps)
                {
                    h = System.Math.Max(h, 0.18 * (6L - PracticeClearingTestLib._arc(c, d)));
                }
                return PracticeClearingTestLib._r + h;
            }
            var l = find(3L, surface: slope);
            // Uno de la dirección plana (el 7 o los de más afuera), no el 0.
            Comprobar.Expect(PracticeClearingTestLib._same(l.Center, ((Vector3)(object)cands.First)), Comprobar.IsFalse);
            Comprobar.Expect(D.Build(new DartList<Vector3>(), l2_ =>
            {
                for (long i = 7; i < cands.Length; i += 8L)
                {
                    l2_.Add(cands[i]);
                }
            }).Any((Vector3 c) => PracticeClearingTestLib._same(c, l.Center)), Comprobar.IsTrue);
            Comprobar.Expect(PracticeClearing.SlopeAt(flat, slope), Comprobar.LessThan(PracticeClearing.SlopeAt(((Vector3)(object)cands.First), slope)));
        });
        Comprobar.Test("las piezas, juntas: todo a ≤ 6 u del armero, de cara al inicio", () =>
        {
            var l = find(5L);
            var toStart = start - l.Center;
            Comprobar.Expect(l.Forward.Dot(toStart.Normalized()), Comprobar.GreaterThan(0.99));
            Comprobar.Expect((l.DummyA - l.Rack).Length, Comprobar.CloseTo(2.5, 1e-3));
            Comprobar.Expect((l.DummyB - l.Rack).Length, Comprobar.CloseTo(2.5, 1e-3));
            Comprobar.Expect((l.ArmDummy - l.Rack).Length, Comprobar.CloseTo(3.5, 1e-3));
            Comprobar.Expect((l.Target - l.Rack).Length, Comprobar.CloseTo(5.5, 1e-3));
            Comprobar.Expect(System.Math.Abs(l.Forward.Dot(l.Up)), Comprobar.LessThan(1e-6));
            Comprobar.Expect(System.Math.Abs(l.Side.Dot(l.Forward)), Comprobar.LessThan(1e-6));
        });
    }
}
