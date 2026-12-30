// Traducido de test/features/digging/minar_test.dart.
#nullable disable
namespace Worldloom.Test.Features.Digging;

public static partial class MinarTestLib
{
    public static readonly Biome _hills = Biome.Hills;

    /// <summary>
    /// Minar con el pico (`picar.md` §2, §3.1): cada golpe saca una esfera
    /// entera, así un pozo ahonda lo mismo a cualquier hondura hasta la roca
    /// dura (12 u, el fondo de las cuevas) y un túnel avanza. Suelo plano cerca del polo de un
    /// planeta de radio 12 500.
    /// </summary>
    public static void MainOf()
    {
        const double radius = 12500.0;
        Vector3 point(double x, double z, double r)
        {
            return Vector3.Create(x, radius, z).Normalized() * r;
        }
        double density(Vector3 p, DartList<DigOp> ops)
        {
            return DigOps.DensityWith(radius, p.X, p.Y, p.Z, ops);
        }
        long calls = 0;
        double surface(double x, double z, DartList<DigOp> ops)
        {
            var d = Vector3.Create(x, radius, z).Normalized();
            return DigOps.SurfaceBelow((double r) =>
            {
                calls++;
                return DigOps.DensityWith(radius, d.X * r, d.Y * r, d.Z * r, ops);
            }, radius + 3.6, radius - DigOps.MaxDepth - 0.6).Value;
        }
        Comprobar.Test("un pozo ahonda parejo hasta la roca dura, justo a 80 u", () =>
        {
            DartList<DigOp> ops = new DartList<DigOp>();
            DartList<double> steps = new DartList<double>();
            double? hard = default;
            for (long k = 0; k < 400; k++)
            {
                double s = surface(0.0, 0.0, ops);
                var center = point(0.0, 0.0, s - 0.08);
                var op = DigOps.CarveAt(center, radius);
                if (op is null)
                {
                    hard = radius - s;
                    break;
                }
                ops.Add(op);
                steps.Add(s - surface(0.0, 0.0, ops));
            }
            Comprobar.Expect(hard, Comprobar.IsNotNull);
            Comprobar.Expect(hard.Value, Comprobar.CloseTo(DigOps.MaxDepth, 0.02));
            // Todos los golpes enteros ahondan ~0,33 u (antes: de 0,18 a 0,05).
            foreach (double d in steps.Take(steps.Length - 1))
            {
                Comprobar.Expect(d, Comprobar.CloseTo(0.08 + DigOps.CarveRadius, 0.02));
            }
            // La roca dura bajó de 12 a 80 u con las cuevas v2 (`cuevas_v2.md` §2).
            Comprobar.Expect(DigOps.MaxDepth, Comprobar.CloseTo(80L, 1e-9));
            Comprobar.Expect(steps.Length, Comprobar.LessThanOrEqualTo(250L));
            // El suelo del pozo hondo se encuentra sin marchar de a 0,05 u los
            // 80 u de aire (`surfaceBelow` baja según la distancia).
            calls = 0L;
            Comprobar.Expect(surface(0.0, 0.0, ops), Comprobar.CloseTo(radius - DigOps.MaxDepth, 0.02));
            Comprobar.Expect(calls, Comprobar.LessThan(900L));
        });
        Comprobar.Test("la resta suave de antes se estancaba (por eso el golpe nuevo)", () =>
        {
            DartList<DigOp> ops = new DartList<DigOp>();
            double last = 0.0;
            for (long k = 0; k < 12; k++)
            {
                double s = surface(0.0, 0.0, ops);
                ops.Add(DigOp.Dig(point(0.0, 0.0, s - 0.08)));
                last = s - surface(0.0, 0.0, ops);
            }
            Comprobar.Expect(last, Comprobar.LessThan(0.08));
        });
        Comprobar.Test("un túnel avanza ~0,33 u por golpe y queda con techo", () =>
        {
            DartList<DigOp> ops = new DartList<DigOp>();
            // Pared vertical: se empieza dentro del suelo, a 0,7 u de hondo,
            // mirando en +x.
            const double depth = 0.7;
            double front = 0.0;
            for (long k = 0; k < 8; k++)
            {
                var center = point(front + 0.08, 0.0, radius - depth);
                ops.Add(DigOp.Carve(center));
                // Hasta dónde hay aire en el eje.
                double x = front;
                while (density(point(x + 0.01, 0.0, radius - depth), ops) < 0L)
                {
                    x += 0.01;
                }
                front = x;
            }
            Comprobar.Expect(front, Comprobar.GreaterThan(2.4));
            var mid = point(front / 2L, 0.0, radius - depth);
            Comprobar.Expect(density(mid, ops), Comprobar.LessThan(0L));
            Comprobar.Expect(density(point(front / 2L, 0.0, radius - depth + 0.4), ops), Comprobar.GreaterThan(0L));
        });
        Comprobar.Test("la pared del golpe no es la capa con pasto", () =>
        {
            var c = point(0.0, 0.0, radius - 0.08);
            var ops = DartList<DigOp>.Of(new DigOp[] { DigOp.Carve(c) });
            // Un punto de la pared, cerca del borde de arriba.
            var wall = point(0.24, 0.0, radius - 0.02);
            (bool Added, double Dug, DigMaterial M) m = DigOps.MaterialWith(wall.X, wall.Y, wall.Z, radius, ops, (long d) => DigRules.Natural(MinarTestLib._hills, d), DigMaterial.Soil);
            Comprobar.Expect(m.M, Comprobar.IsNot(DigMaterial.Sod));
            Comprobar.Expect(System.Math.Max((double)0L, m.Dug), 1L);
        });
        Comprobar.Test("carve se guarda y vuelve igual", () =>
        {
            var op = DigOp.Carve(Vector3.Create(1.0, 2.0, 3.0), radius: 0.2);
            Comprobar.Expect(DigOp.FromList(op.ToList()), op);
        });
    }
}
