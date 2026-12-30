// Traducido de test/features/digging/collapse_room_test.dart.
#nullable disable
namespace Worldloom.Test.Features.Digging;

public static partial class CollapseRoomTestLib
{

    /// <summary>`cuevas_v3.md` §4.4, etapa 4: la sala de colapso.</summary>
    public static void MainOf()
    {
        const double sea = 12500.0;
        var geo = new CaveGeology(42L, sea);
        var o = (D.Also(Vector3.Create(1.0, 0.12, -0.3), o1_ => { o1_.Normalize(); })) * (sea - 25L);
        var gal = new PhreaticGallery(geo, o.X, o.Y, o.Z);
        var sw0 = new DartStopwatch();
        sw0.Start();
        var room = new CollapseRoom(gal);
        var cave = new CollapseCave(gal, room);
        long buildUs = sw0.ElapsedMicroseconds;
        Vector3 at(double a, double b, double t)
        {
            (double, double, double) p = gal.PointAt(a, b, t);
            return Vector3.Create(p.Item1, p.Item2, p.Item3);
        }
        Comprobar.Test("está en un cruce de diaclasas, con planta de paralelogramo", () =>
        {
            // Las dos normales de planta: la del tubo y la de otra familia, a ≥ 25°.
            double cos = System.Math.Abs((room.N1.Item1 * room.N2.Item1 + room.N1.Item2 * room.N2.Item2));
            Comprobar.Expect(cos, Comprobar.LessThan(System.Math.Cos((25L * System.Math.PI) / 180L)));
            (double, double, double) p = gal.OnCurve(room.Along, 0.0, -0.1).P;
            (double Distance, long Family) f = geo.FractureAt(p.Item1, p.Item2, p.Item3);
            Comprobar.Expect(f.Family, Comprobar.IsNot(0L));
            Comprobar.Expect(f.Distance, Comprobar.LessThan(0.6));
            D.Print(($"sala a {D.ToStringAsFixed(room.Along, 1L)} u, {room.Steps.Length} " + $"escalones, techos {D.S(room.Steps.Map((System.Func<(double Hi1, double Hi2, double Lo1, double Lo2, double Roof), string>)(((double Hi1, double Hi2, double Lo1, double Lo2, double Roof) s) => D.ToStringAsFixed(s.Roof, 1L))).ToList())} u, " + $"{room.Blocks.Length} bloques, armar {buildUs} µs"));
        });
        Comprobar.Test("techo escalonado en bordes de estrato, y alto", () =>
        {
            for (long k = 0; k < room.Steps.Length; k++)
            {
                (double Hi1, double Hi2, double Lo1, double Lo2, double Roof) s = room.Steps[k];
                // Cada techo es el borde inferior de un estrato (plano).
                Comprobar.Expect(s.Roof + gal.Ceiling, Comprobar.CloseTo(geo.LayerBottom(gal.CeilingLayer + 1 + k), 1e-9));
                if (k > 0)
                {
                    Comprobar.Expect(s.Roof, Comprobar.GreaterThan(room.Steps[k - 1].Roof));
                    Comprobar.Expect(s.Hi1 - s.Lo1, Comprobar.LessThan(room.Steps[k - 1].Hi1 - room.Steps[k - 1].Lo1));
                }
            }
            // En el medio del escalón alto, subiendo desde el cono: el aire llega
            // hasta su techo (sin facetas: ± 0,05; con facetas suaves, −0,5 y, si
            // ahí se desprendió un bloque junto a la diaclasa, hasta +0,9).
            (double Hi1, double Hi2, double Lo1, double Lo2, double Roof) top = (((double Hi1, double Hi2, double Lo1, double Lo2, double Roof))(object)room.Steps.Last);
            double det = room.N1.Item1 * room.N2.Item2 - room.N1.Item2 * room.N2.Item1;
            double s1 = 0.5 * (top.Lo1 + top.Hi1);
            double s2 = 0.5 * (top.Lo2 + top.Hi2);
            double a = (s1 * room.N2.Item2 - s2 * room.N1.Item2) / det;
            double b = (room.N1.Item1 * s2 - room.N2.Item1 * s1) / det;
            double roofOf(System.Func<Vector3, double> d)
            {
                double t = top.Roof - 2L;
                while (d(at(a, b, t)) < 0L)
                {
                    t += 0.02;
                }
                return t;
            }
            Comprobar.Expect(roofOf((Vector3 p) => cave.EvaluateBase(p.X, p.Y, p.Z).Distance), Comprobar.CloseTo(top.Roof, 0.05));
            Comprobar.Expect(roofOf((Vector3 p) => cave.Distance(p.X, p.Y, p.Z)) - top.Roof, Comprobar.InInclusiveRange(-0.5, 0.9));
            // Mucho más alta que el tubo.
            Comprobar.Expect(top.Roof - room.Floor, Comprobar.GreaterThan(6L));
        });
        Comprobar.Test("bloques de colapso: 1–5 u, apoyados y medio hundidos en el cono", () =>
        {
            Comprobar.Expect(room.Blocks.Length, Comprobar.GreaterThanOrEqualTo(8L));
            long big = 0;
            foreach (var b in room.Blocks)
            {
                var (hx, hy, hz) = b.Half;
                Comprobar.Expect(hx, Comprobar.InInclusiveRange(CollapseRoom.BlockMin, CollapseRoom.BlockMax));
                Comprobar.Expect(hy, Comprobar.LessThanOrEqualTo(hx));
                if (hx >= 1.0)
                {
                    big++;
                }
                // El centro sobre el cono y el bloque tocándolo: entre el 20 y el 60 %
                // del alto queda hundido.
                (double A, double B, double T) l = gal.Local(b.C.Item1, b.C.Item2, b.C.Item3);
                double r = System.Math.Sqrt(D.Pow(l.A - room.ConeCenter.Item1, 2L) + D.Pow(l.B - room.ConeCenter.Item2, 2L));
                double above = l.T - room.FloorAt(r);
                Comprobar.Expect(above / hy, Comprobar.InInclusiveRange(0.2 * 2L - 1L, 0.95));
            }
            // Hay bloques grandes (≥ 2 u de lado), no solo grava.
            Comprobar.Expect(big, Comprobar.GreaterThanOrEqualTo(2L));
        });
        Comprobar.Test(("no hay roca suelta en el aire: toda la roca de la caja de la sala " + "toca el borde de la caja"), () =>
        {
            // Rejilla de 0,25 u en el marco local (a, b, t) sobre la caja de la
            // sala; relleno por inundación de la roca desde el borde de la caja.
            (double Hi1, double Hi2, double Lo1, double Lo2, double Roof) s = (((double Hi1, double Hi2, double Lo1, double Lo2, double Roof))(object)room.Steps.First);
            double span = room.Reach + 1L;
            const double h = 0.25;
            long na = D.Ceil(((2L * span) / h));
            long nb = na;
            double t0 = room.Floor - 1.5;
            double t1 = (((double Hi1, double Hi2, double Lo1, double Lo2, double Roof))(object)room.Steps.Last).Roof + 1.5;
            long nt = D.Ceil(((t1 - t0) / h));
            var rock = DartList<bool>.Filled(na * nb * nt, false);
            long idx(long i, long j, long k)
            {
                return (k * nb + j) * na + i;
            }
            for (long k = 0; k < nt; k++)
            {
                for (long j = 0; j < nb; j++)
                {
                    for (long i = 0; i < na; i++)
                    {
                        (double, double, double) p = gal.PointAt(room.Center.Item1 - span + i * h, room.Center.Item2 - span + j * h, t0 + k * h);
                        rock[idx(i, j, k)] = cave.Distance(p.Item1, p.Item2, p.Item3) > 0L;
                    }
                }
            }
            var seen = DartList<bool>.Filled(rock.Length, false);
            DartList<long> stack = new DartList<long>();
            for (long k = 0; k < nt; k++)
            {
                for (long j = 0; j < nb; j++)
                {
                    for (long i = 0; i < na; i++)
                    {
                        bool edge = (i == 0) || (j == 0) || (k == 0) || (i == (na - 1)) || (j == (nb - 1)) || (k == (nt - 1));
                        long q = idx(i, j, k);
                        if (edge && rock[q] && (!seen[q]))
                        {
                            seen[q] = true;
                            stack.Add(q);
                        }
                    }
                }
            }
            while (stack.IsNotEmpty)
            {
                long q = stack.RemoveLast();
                long i = D.Mod(q, na);
                long j = D.Mod((D.DivInt(q, na)), nb);
                long k = D.DivInt(q, (na * nb));
                // 26 vecinos: una astilla unida por una arista (más fina que la
                // rejilla) sigue pegada, y surface nets la une por un vértice.
                for (long n = 0; n < 27; n++)
                {
                    long di = (D.Mod(n, 3)) - 1;
                    long dj = (D.Mod((D.DivInt(n, 3)), 3)) - 1;
                    long dk = (D.DivInt(n, 9)) - 1;
                    if (n == 13)
                    {
                        continue;
                    }
                    long ii = i + di;
                    long jj = j + dj;
                    long kk = k + dk;
                    if (ii < 0 || jj < 0 || kk < 0 || ii >= na || jj >= nb || kk >= nt)
                    {
                        continue;
                    }
                    long r = idx(ii, jj, kk);
                    if (rock[r] && (!seen[r]))
                    {
                        seen[r] = true;
                        stack.Add(r);
                    }
                }
            }
            long loose = 0;
            for (long q = 0; q < rock.Length; q++)
            {
                if (rock[q] && (!seen[q]))
                {
                    loose++;
                }
            }
            D.Print(($"roca suelta: {loose} celdas de {D.S(h * h * h)} u³ (caja {na}×{nb}×{nt}, " + $"planta {D.ToStringAsFixed((s.Hi1 - s.Lo1), 1L)} u)"));
            Comprobar.Expect(loose, 0L);
        }, timeout: new Timeout(new DartDuration(minutes: 3L)));
        Comprobar.Test("es un SDF: |∇| entre 0,9 y 1,1 en el 99 % cerca de la pared", () =>
        {
            var r = new DartRandom(7L);
            long ok = 0;
            long cnt = 0;
            const double e = 0.002;
            double d(Vector3 p)
            {
                return cave.Distance(p.X, p.Y, p.Z);
            }
            (double Hi1, double Hi2, double Lo1, double Lo2, double Roof) s = (((double Hi1, double Hi2, double Lo1, double Lo2, double Roof))(object)room.Steps.First);
            double span = ((s.Hi1 - s.Lo1 + s.Hi2 - s.Lo2) / 2L) + 4L;
            while (cnt < 12000)
            {
                var p = at(room.Center.Item1 + (r.NextDouble() - 0.5) * 2L * span, room.Center.Item2 + (r.NextDouble() - 0.5) * 2L * span, room.Floor - 1L + r.NextDouble() * ((((double Hi1, double Hi2, double Lo1, double Lo2, double Roof))(object)room.Steps.Last).Roof - room.Floor + 2L));
                double v = d(p);
                if (System.Math.Abs(v) > 3L)
                {
                    continue;
                }
                double g = Vector3.Create(d(p + Vector3.Create(e, 0.0, 0.0)) - d(p - Vector3.Create(e, 0.0, 0.0)), d(p + Vector3.Create(0.0, e, 0.0)) - d(p - Vector3.Create(0.0, e, 0.0)), d(p + Vector3.Create(0.0, 0.0, e)) - d(p - Vector3.Create(0.0, 0.0, e))).Length / (2L * e);
                if (g >= 0.9 && g <= 1.1)
                {
                    ok++;
                }
                cnt++;
            }
            D.Print($"|∇| en rango: {D.ToStringAsFixed(((double)(100 * ok) / cnt), 2L)} %");
            Comprobar.Expect((double)ok / cnt, Comprobar.GreaterThanOrEqualTo(0.99));
        });
        Comprobar.Test("costo por punto", () =>
        {
            var r = new DartRandom(9L);
            (double Hi1, double Hi2, double Lo1, double Lo2, double Roof) s = (((double Hi1, double Hi2, double Lo1, double Lo2, double Roof))(object)room.Steps.First);
            double span = ((s.Hi1 - s.Lo1 + s.Hi2 - s.Lo2) / 2L) + 4L;
            var ps = D.Build(new DartList<Vector3>(), l2_ =>
            {
                for (long i = 0; i < 20000; i++)
                {
                    l2_.Add(at(room.Center.Item1 + (r.NextDouble() - 0.5) * 2L * span, room.Center.Item2 + (r.NextDouble() - 0.5) * 2L * span, room.Floor + r.NextDouble() * ((((double Hi1, double Hi2, double Lo1, double Lo2, double Roof))(object)room.Steps.Last).Roof - room.Floor)));
                }
            });
            foreach (var p in ps.Take(2000L))
            {
                cave.Distance(p.X, p.Y, p.Z);
            }
            var sw = new DartStopwatch();
            sw.Start();
            double acc = 0.0;
            foreach (var p in ps)
            {
                acc += cave.Distance(p.X, p.Y, p.Z);
            }
            double us = (double)sw.ElapsedMicroseconds / ps.Length;
            D.Print($"sala: {D.ToStringAsFixed(us, 2L)} µs por punto ({D.S(acc)})");
            Comprobar.Expect(us, Comprobar.LessThan(8L));
        });
    }
}
