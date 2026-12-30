// Traducido de test/features/digging/cave_mouth_test.dart.
#nullable disable
namespace Worldloom.Test.Features.Digging;

public static partial class CaveMouthTestLib
{

    /// <summary>`cuevas_v3.md` §5, etapa 5: las tres bocas.</summary>
    public static void MainOf()
    {
        const double sea = 12500.0;
        var geo = new CaveGeology(42L, sea);
        var o = (D.Also(Vector3.Create(1.0, 0.12, -0.3), o1_ => { o1_.Normalize(); })) * (sea - 25L);
        var gal = new PhreaticGallery(geo, o.X, o.Y, o.Z);
        var sw = new DartStopwatch();
        sw.Start();
        var ledge = new CaveMouth(default(CaveMouth.CtorLedge), gal);
        long ledgeUs = sw.ElapsedMicroseconds;
        sw.Reset();
        var crack = new CaveMouth(default(CaveMouth.CtorCrack), gal);
        long crackUs = sw.ElapsedMicroseconds;
        sw.Reset();
        var sink = new CaveMouth(default(CaveMouth.CtorSinkhole), gal, new CollapseRoom(gal));
        long sinkUs = sw.ElapsedMicroseconds;
        Vector3 v3((double, double, double) p)
        {
            return Vector3.Create(p.Item1, p.Item2, p.Item3);
        }
        // Un punto en el marco de la boca: [u] afuera, [v] de costado, [h]
        // arriba desde el techo en el eje.
        Vector3 at(CaveMouth m, double u, double v, double h)
        {
            var @out = v3(m.Out);
            var up = v3(m.Up);
            return v3(m.Origin) + (@out * u) + (up.Cross(@out) * v) + (up * h);
        }
        // Las cajas de cada boca: (u, v, h) mín y máx.
        var boxes = new DartMap<MouthKind, (Vector3 Hi, Vector3 Lo)>
        {
            { MouthKind.Ledge, (Hi: Vector3.Create(14.0, 12.0, ledge.Plateau + 1.5), Lo: Vector3.Create(-12.0, -12.0, ledge.Valley - 1.5)) },
            { MouthKind.Crack, (Hi: Vector3.Create(crack.Gap + 6L, 8.0, crack.SlotTop + 4L), Lo: Vector3.Create(-8.0, -8.0, crack.ExitFloor - 2L)) },
            { MouthKind.Sinkhole, (Hi: Vector3.Create(12.0, 12.0, (((double Hi1, double Hi2, double Lo1, double Lo2, double Roof))(object)sink.Room.Steps.Last).Roof + sink.Cover + 2L), Lo: Vector3.Create(-12.0, -12.0, sink.ExitFloor - 1.5)) },
        };
        var mouths = DartList<CaveMouth>.Of(new CaveMouth[] { ledge, crack, sink });
        Comprobar.Test("elige la boca según dónde corta", () =>
        {
            Comprobar.Expect(CaveMouth.Choose(slopeDeg: 5.0, onFracture: false, overRoom: true), MouthKind.Sinkhole);
            Comprobar.Expect(CaveMouth.Choose(slopeDeg: 50.0, onFracture: true, overRoom: false), MouthKind.Ledge);
            Comprobar.Expect(CaveMouth.Choose(slopeDeg: 25.0, onFracture: true, overRoom: false), MouthKind.Crack);
            Comprobar.Expect(CaveMouth.Choose(slopeDeg: 25.0, onFracture: false, overRoom: false), MouthKind.Ledge);
            D.Print($"armar: cornisa {ledgeUs} µs, grieta {crackUs} µs, dolina {sinkUs} µs");
        });
        Comprobar.Test("cornisa: el estrato duro sobresale 1–3 u; boca ancha y baja", () =>
        {
            var m = ledge;
            Comprobar.Expect(m.FaceAngle, Comprobar.GreaterThanOrEqualTo(CaveMouth.CliffMin));
            double edge(double v2, double h)
            {
                // Desde adentro de la roca hacia afuera, hasta el aire (sin facetas).
                double u = -6.0;
                while (u < 20L)
                {
                    var p = at(m, u, v2, h);
                    if (m.EvaluateBase(p.X, p.Y, p.Z).Distance < 0L)
                    {
                        return u;
                    }
                    u += 0.02;
                }
                return u;
            }
            // Fuera de la boca: la cornisa contra la cara justo encima (corregida
            // por la inclinación de la cara entre las dos alturas).
            double v = m.MouthHalf + 4L;
            double hl = 0.5 * m.LedgeThickness;
            double ha = m.LedgeThickness + 0.3;
            double slant = (ha - hl) / System.Math.Tan((m.FaceAngle * System.Math.PI) / 180L);
            double @out = edge(v, hl) - edge(v, ha) - slant;
            // La boca: ancho a media altura sobre alto en el eje, al ras de la cara.
            double hm = 0.5 * m.ExitFloor;
            double u0 = edge(0.0, hm) - 0.3;
            double w = 0.0;
            for (double s = -12.0; s < 12L; s += 0.05)
            {
                var p = at(m, u0, s, hm);
                if (m.EvaluateBase(p.X, p.Y, p.Z).Distance < 0L)
                {
                    w += 0.05;
                }
            }
            double hgt = 0.0;
            for (double h = m.ExitFloor - 2L; h < m.LedgeThickness; h += 0.05)
            {
                var p = at(m, u0, 0.0, h);
                if (m.EvaluateBase(p.X, p.Y, p.Z).Distance < 0L)
                {
                    hgt += 0.05;
                }
            }
            D.Print(($"cornisa: cara {D.ToStringAsFixed(m.FaceAngle, 0L)}°, sobresale " + $"{D.ToStringAsFixed(@out, 2L)} u, boca {D.ToStringAsFixed(w, 1L)} × " + $"{D.ToStringAsFixed(hgt, 1L)} u ({D.ToStringAsFixed((w / hgt), 2L)}), " + $"{m.Talus.Length} bloques en el talud"));
            Comprobar.Expect(@out, Comprobar.InInclusiveRange(0.8, 3.3));
            Comprobar.Expect(w / hgt, Comprobar.InInclusiveRange(2L, 4.2));
            Comprobar.Expect(m.Talus.Length, Comprobar.GreaterThanOrEqualTo(5L));
        });
        Comprobar.Test("cornisa: el talud llega cerca del labio (da subida)", () =>
        {
            var m = ledge;
            // Bajando desde 1 u afuera del labio: el primer piso.
            double u = (m.TalusTop / (-System.Math.Tan((m.FaceAngle * System.Math.PI) / 180L))) + 1L;
            double h = m.ExitFloor + 1L;
            while (h > m.Valley - 1L)
            {
                var p = at(m, u, 0.0, h);
                if (m.Distance(p.X, p.Y, p.Z) > 0L)
                {
                    break;
                }
                h -= 0.02;
            }
            D.Print(($"talud a {D.ToStringAsFixed((m.ExitFloor - h), 2L)} u bajo el labio " + $"(valle a {D.ToStringAsFixed((m.ExitFloor - m.Valley), 2L)} u)"));
            Comprobar.Expect(m.ExitFloor - h, Comprobar.LessThan(1.6));
        });
        Comprobar.Test("grieta: ranura de 0,8–2 u que se cierra arriba y saca el tubo", () =>
        {
            var m = crack;
            // A lo largo de la ranura al piso + 0,4: aire desde adentro del tubo
            // hasta afuera de la ladera (con facetas).
            double h = m.ExitFloor + 0.4;
            long blocked = 0;
            for (double u = -3.0; u < m.Gap + 2L; u += 0.1)
            {
                // El medio de la ranura a esa distancia: barrer de costado.
                bool found = false;
                for (double s = -2.0; s <= 2.0 && (!found); s += 0.05)
                {
                    var p = at(m, u, s, h);
                    if (m.Distance(p.X, p.Y, p.Z) < 0L)
                    {
                        found = true;
                    }
                }
                if (!found)
                {
                    blocked++;
                }
            }
            // El ancho al piso, en la mitad del tramo de roca (sin facetas).
            double w = 0.0;
            for (double s = -3.0; s < 3L; s += 0.01)
            {
                var p = at(m, 0.5 * m.Gap, s, h);
                if (m.EvaluateBase(p.X, p.Y, p.Z).Distance < 0L)
                {
                    w += 0.01;
                }
            }
            // Arriba de la ranura, recién pasado el corte (bajo la ladera): roca.
            double above = 0.0;
            for (double s = -3.0; s < 3L; s += 0.01)
            {
                var p = at(m, 0.5, s, m.SlotTop + 0.2);
                if (m.EvaluateBase(p.X, p.Y, p.Z).Distance < 0L)
                {
                    above += 0.01;
                }
            }
            D.Print(($"grieta: {D.ToStringAsFixed(w, 2L)} u al piso, cierra a " + $"{D.ToStringAsFixed((m.SlotTop - m.ExitFloor), 1L)} u, ladera " + $"{D.ToStringAsFixed(m.SlopeAngle, 0L)}°, {D.ToStringAsFixed(m.Gap, 1L)} u de " + $"roca, tramos tapados {blocked}"));
            Comprobar.Expect(blocked, 0L);
            // El ancho medido es en el marco de la boca (la traza gira hasta 13°).
            Comprobar.Expect(w, Comprobar.InInclusiveRange(CaveMouth.MinSlot * 0.95, CaveMouth.MaxSlot * 1.1));
            Comprobar.Expect(above, 0L);
        });
        Comprobar.Test("dolina: pozo abierto al cielo hasta la sala, de borde quebrado", () =>
        {
            var m = sink;
            var r = m.Room;
            (double Hi1, double Hi2, double Lo1, double Lo2, double Roof) top = (((double Hi1, double Hi2, double Lo1, double Lo2, double Roof))(object)r.Steps.Last);
            (double, double) c = r.ConeCenter;
            // Del cielo a la sala (el techo del escalón alto): aire todo el camino
            // (con facetas). Más abajo están el cono y sus bloques.
            double t = top.Roof + m.Cover + 1.5;
            long solid = 0;
            while (t > top.Roof - 0.5)
            {
                (double, double, double) p = gal.PointAt(c.Item1, c.Item2, t);
                if (m.Distance(p.Item1, p.Item2, p.Item3) > 0L)
                {
                    solid++;
                }
                t -= 0.05;
            }
            // Paredes casi verticales: la planta de cada estrato a ≤ 0,7 u de la
            // del escalón alto; borde quebrado: no todas iguales.
            var offs = new DartSet<double>();
            foreach ((double Bottom, double Hi1, double Hi2, double Lo1, double Lo2, double Top) p in m.Pit)
            {
                foreach (double d in DartList<double>.Of(new double[] { p.Lo1 - top.Lo1, top.Hi1 - p.Hi1, p.Lo2 - top.Lo2, top.Hi2 - p.Hi2 }))
                {
                    Comprobar.Expect(d, Comprobar.InInclusiveRange(-0.41, 0.71));
                    offs.Add(D.RoundToDouble((d * 10L)));
                }
            }
            D.Print(($"dolina: {m.Pit.Length} estratos, {D.ToStringAsFixed(m.Cover, 1L)} u " + $"de techo, celdas tapadas {solid}"));
            Comprobar.Expect(m.Pit.Length, Comprobar.GreaterThanOrEqualTo(2L));
            Comprobar.Expect(offs.Length, Comprobar.GreaterThan(3L));
            Comprobar.Expect(solid, 0L);
        });
        foreach (var m in mouths)
        {
            Comprobar.Test($"{m.Kind.EnumName}: sin roca suelta en el aire", () =>
            {
                (Vector3 Hi, Vector3 Lo) b = boxes.Get(m.Kind).Value;
                const double h = 0.25;
                var n = ((b.Hi - b.Lo) / h);
                n.Floor();
                long nu = D.ToInt(n.X);
                long nv = D.ToInt(n.Y);
                long nh = D.ToInt(n.Z);
                var rock = DartList<bool>.Filled(nu * nv * nh, false);
                long idx(long i, long j, long k)
                {
                    return (k * nv + j) * nu + i;
                }
                for (long k = 0; k < nh; k++)
                {
                    for (long j = 0; j < nv; j++)
                    {
                        for (long i = 0; i < nu; i++)
                        {
                            var p = at(m, b.Lo.X + i * h, b.Lo.Y + j * h, b.Lo.Z + k * h);
                            rock[idx(i, j, k)] = m.Distance(p.X, p.Y, p.Z) > 0L;
                        }
                    }
                }
                var seen = DartList<bool>.Filled(rock.Length, false);
                DartList<long> stack = new DartList<long>();
                for (long k = 0; k < nh; k++)
                {
                    for (long j = 0; j < nv; j++)
                    {
                        for (long i = 0; i < nu; i++)
                        {
                            bool edge = (i == 0) || (j == 0) || (k == 0) || (i == (nu - 1)) || (j == (nv - 1)) || (k == (nh - 1));
                            long q = idx(i, j, k);
                            if (edge && rock[q])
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
                    long i = D.Mod(q, nu);
                    long j = D.Mod((D.DivInt(q, nu)), nv);
                    long k = D.DivInt(q, (nu * nv));
                    // 26 vecinos (como en el test de la sala).
                    for (long c = 0; c < 27; c++)
                    {
                        long ii = i + (D.Mod(c, 3)) - 1;
                        long jj = j + (D.Mod((D.DivInt(c, 3)), 3)) - 1;
                        long kk = k + (D.DivInt(c, 9)) - 1;
                        if (ii < 0 || jj < 0 || kk < 0 || ii >= nu || jj >= nv || kk >= nh)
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
                D.Print($"{m.Kind.EnumName}: roca suelta {loose} celdas (caja {nu}×{nv}×{nh})");
                Comprobar.Expect(loose, 0L);
            }, timeout: new Timeout(new DartDuration(minutes: 3L)));
            Comprobar.Test($"{m.Kind.EnumName}: es un SDF (|∇| entre 0,9 y 1,1 en el 99 %) y barato", () =>
            {
                (Vector3 Hi, Vector3 Lo) b = boxes.Get(m.Kind).Value;
                var r = new DartRandom(7L);
                long ok = 0;
                long cnt = 0;
                const double e = 0.002;
                double d(Vector3 p)
                {
                    return m.Distance(p.X, p.Y, p.Z);
                }
                DartList<Vector3> ps = new DartList<Vector3>();
                while (cnt < 12000)
                {
                    var p = at(m, b.Lo.X + r.NextDouble() * (b.Hi.X - b.Lo.X), b.Lo.Y + r.NextDouble() * (b.Hi.Y - b.Lo.Y), b.Lo.Z + r.NextDouble() * (b.Hi.Z - b.Lo.Z));
                    ps.Add(p);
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
                var sw2 = new DartStopwatch();
                sw2.Start();
                double acc = 0.0;
                foreach (var p in ps)
                {
                    acc += d(p + Vector3.Create(0.013, 0.0, 0.0));
                }
                double us = (double)sw2.ElapsedMicroseconds / ps.Length;
                D.Print(($"{m.Kind.EnumName}: |∇| en rango {D.ToStringAsFixed(((double)(100 * ok) / cnt), 2L)} %, " + $"{D.ToStringAsFixed(us, 2L)} µs por punto ({D.S(acc)})"));
                Comprobar.Expect((double)ok / cnt, Comprobar.GreaterThanOrEqualTo(0.99));
                Comprobar.Expect(us, Comprobar.LessThan(10L));
            });
        }
    }
}
