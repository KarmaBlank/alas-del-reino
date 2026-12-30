// Traducido de test/features/creatures/air_level_test.dart.
#nullable disable
namespace Worldloom.Test.Features.Creatures;

public static partial class AirLevelTestLib
{

    /// <summary>
    /// Planeando sobre lomas (`criaturas.md` §4.3.4): el cuerpo va a nivel y
    /// no copia el terreno de abajo; de un salto pasa al aire sin que los
    /// pies busquen el suelo.
    /// </summary>
    public static void MainOf()
    {
        // Lomas de ±0,8 u cada ~5 u.
        Vector3 hill(Vector3 p)
        {
            return Vector3.Create(p.X, 0.8 * System.Math.Sin(p.X * 1.2) * System.Math.Cos(p.Z * 1.2 + 0.7), p.Z);
        }
        LocalGround fit(Vector3 p, double reach)
        {
            return LocalGround.Fit(p, hill, up: Vector3.Create(0.0, 1.0, 0.0), reach: reach);
        }
        foreach (var s in D.Build(new DartList<SpeciesDef>(), l1_ =>
        {
            foreach (var s2 in PlanetCodex.Generate(42L).Species)
            {
                if (s2.Wings && s2.Rideable)
                {
                    l1_.Add(s2);
                }
            }
        }))
        {
            Comprobar.Test($"{s.Name}: a nivel sobre lomas y pies junto al cuerpo", () =>
            {
                var g = CreatureGenome.Create(s, 1L);
                var b = new CreatureBody(g, position: hill(new Vector3(default(Vector3.CtorZero))));
                b.GroundSource = fit;
                b.FootQuery = hill;
                b.Ridden = true;
                b.AccelScale = 6.0;
                for (long i = 0; i < 60; i++)
                {
                    b.DesiredVelocity.SetValues(5.0, 0.0, 0.0);
                    b.Step((double)1L / 60L);
                }
                double rest = 0.0;
                foreach (var f in b.Feet)
                {
                    rest = System.Math.Max(rest, f.Position.DistanceTo(b.Center));
                }
                // Su postura de pie en llano: el lomo de algunas ya va inclinado.
                var flat = new CreatureBody(g, position: new Vector3(default(Vector3.CtorZero)));
                flat.Ridden = true;
                for (long i = 0; i < 60; i++)
                {
                    flat.Step((double)1L / 60L);
                }
                var seat = new Vector3(default(Vector3.CtorZero));
                var up = new Vector3(default(Vector3.CtorZero));
                var fwd = new Vector3(default(Vector3.CtorZero));
                flat.SaddleFrom(flat.Frames, seat, up, fwd, gap: 0.0);
                double still = System.Math.Acos(D.Clamp((double)up.Y, -1.0, 1.0));
                // Salta: el cuerpo sigue abajo y se dibuja subido.
                for (long i = 1; i <= 20; i++)
                {
                    b.Lift = i * 0.1;
                    b.Step((double)1L / 60L);
                }
                b.LiftOff(Vector3.Create(0.0, 25.0, 0.0));
                double tilt = 0.0;
                double shake = 0.0;
                double far = 0.0;
                Vector3 prev = default;
                for (long i = 0; i < 300; i++)
                {
                    b.DesiredVelocity.SetValues(9.0, -1.2, 0.0);
                    b.Step((double)1L / 60L);
                    foreach (var f in b.Feet)
                    {
                        far = System.Math.Max(far, f.Position.DistanceTo(b.Center));
                    }
                    b.SaddleFrom(b.Frames, seat, up, fwd, gap: 0.0);
                    if (i > 60)
                    {
                        tilt = System.Math.Max(tilt, System.Math.Acos(D.Clamp((double)up.Y, -1.0, 1.0)));
                        if (prev is not null)
                        {
                            shake = System.Math.Max(shake, up.DistanceTo(prev));
                        }
                    }
                    prev = up.Clone();
                }
                const double deg = 57.29577951308232;
                D.Print(($"{s.Name}: inclinación {D.ToStringAsFixed((tilt * deg), 1L)}° · " + $"sacudida {D.ToStringAsFixed((shake * deg * 60L), 0L)}°/s · " + $"pies {D.ToStringAsFixed((far / rest), 2L)}×"));
                Comprobar.Expect((tilt - still) * deg, Comprobar.LessThan(8L));
                Comprobar.Expect(shake * deg * 60L, Comprobar.LessThan(20L));
                Comprobar.Expect(far, Comprobar.LessThan(rest * 1.6));
                // Al bajar vuelve a sentir el suelo real.
                b.Airborne = false;
                b.Step((double)1L / 60L);
                Comprobar.Expect(b.Ground.Normal.Dot(Vector3.Create(0.0, 1.0, 0.0)), Comprobar.LessThan(1L - 1e-6));
            });
            Comprobar.Test($"{s.Name}: planeando, el lomo va pegado al jinete", () =>
            {
                const double gap = 0.05;
                var b = new CreatureBody(CreatureGenome.Create(s, 1L), position: hill(new Vector3(default(Vector3.CtorZero))));
                b.GroundSource = fit;
                b.FootQuery = hill;
                b.Ridden = true;
                b.AccelScale = 6.0;
                for (long i = 0; i < 30; i++)
                {
                    b.Step((double)1L / 60L);
                }
                b.LiftOff(Vector3.Create(0.0, 25.0, 0.0));
                var seat = new Vector3(default(Vector3.CtorZero));
                var up = new Vector3(default(Vector3.CtorZero));
                var fwd = new Vector3(default(Vector3.CtorZero));
                b.SaddleFrom(b.Frames, seat, up, fwd, gap: gap);
                var rider = seat.Clone();
                var v = Vector3.Create(9.0, -2.5, 0.0);
                double far = 0.0;
                for (long i = 0; i < 300; i++)
                {
                    rider.AddScaled(v, (double)1L / 60L);
                    // Como la lleva el controlador al planear (§4.3.4).
                    var err = b.RideError(rider - Vector3.Create(0.0, b.SaddleRise(gap), 0.0), Vector3.Create(1.0, 0.0, 0.0));
                    b.DesiredVelocity.SetFrom(v + (err * 6.0));
                    b.Step((double)1L / 60L);
                    b.SaddleFrom(b.Frames, seat, up, fwd, gap: gap);
                    if (i > 60)
                    {
                        far = System.Math.Max(far, seat.DistanceTo(rider));
                    }
                }
                D.Print($"{s.Name}: silla a {D.ToStringAsFixed(far, 3L)} u del jinete (tamaño {D.ToStringAsFixed(b.Genome.Size, 2L)})");
                // El jinete se dibuja en la silla y se corre hasta 0,6 × el tamaño
                // (`_seatRider`): más lejos que eso, flota. La mitad de margen.
                Comprobar.Expect(far, Comprobar.LessThan(0.3 * b.Genome.Size));
            });
        }
    }
}
