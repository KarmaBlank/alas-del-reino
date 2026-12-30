// Traducido de test/features/wildlife/animal_hitbox_test.dart.
#nullable disable
namespace Worldloom.Test.Features.Wildlife;

public static partial class AnimalHitboxTestLib
{

    /// <summary>
    /// Dueño, 2026-12-13: «las flechas no les pegan a ciertos animales» y «el
    /// loot del animal no queda donde murió». Planeta de prueba de radio
    /// 1000, suelo liso.
    /// </summary>
    public static void MainOf()
    {
        const double r = 1000.0;
        const double dt = 0.016666666666666666;
        var feet = Vector3.Create(0.0, r, 0.0);
        var heading = Vector3.Create(0.0, 0.0, 1.0);
        // Una flecha a tope desde 10 u de costado, a la altura de [aim]:
        // a qué le pega (la clave del blanco o null si pasa).
        string shoot(DartList<(Vector3 Center, string Key, double Radius)> targets, Vector3 aim)
        {
            var up = aim.Normalized();
            var from = aim + Vector3.Create(10.0, 0.0, 0.0) - (up * 0.05);
            var f = new ArrowFlight();
            f.Shoot(from, ArrowFlight.AimFor(from, aim, 1.0), 1.0);
            for (long i = 0; i < 3L * 60L; i++)
            {
                var hits = f.Step(dt, ground: (Vector3 _1) => r, targets: targets);
                if (hits.IsNotEmpty)
                {
                    return (((Arrow Arrow, Vector3 At, bool Burning, string Key, ArrowSurface Surface))(object)hits.First).Key;
                }
                if (f.Arrows.IsEmpty)
                {
                    return null;
                }
            }
            return null;
        }
        // El centro del torso: el medio de las esferas de la primera pieza del
        // cuerpo (las de su altura).
        Vector3 torsoOf(DartList<(Vector3 Center, string Key, double Radius)> t)
        {
            double h = (((Vector3 Center, string Key, double Radius))(object)t.First).Center.Y;
            var row = t.Where(((Vector3 Center, string Key, double Radius) s) => System.Math.Abs((s.Center.Y - h)) < 1e-4).ToList();
            return row.Fold(new Vector3(default(Vector3.CtorZero)), (System.Func<Vector3, (Vector3 Center, string Key, double Radius), Vector3>)((Vector3 a, (Vector3 Center, string Key, double Radius) s) => a + s.Center)) / (double)row.Length;
        }
        DartList<(Vector3 Center, string Key, double Radius)> targetsOf(AnimalDef d)
        {
            return D.Build(new DartList<(Vector3 Center, string Key, double Radius)>(), l1_ =>
            {
                foreach (var it2_ in AnimalHitbox.Spheres(d, d.Length, feet, heading))
                {
                    var c = it2_.Item1;
                    double rad = it2_.Item2;
                    l1_.Add((Center: c, Key: d.Name, Radius: rad));
                }
            });
        }
        foreach (var d in D.Build(new DartList<AnimalDef>(), l3_ =>
        {
            l3_.AddAll(Animals.All);
            l3_.AddAll(Animals.Farm);
        }))
        {
            Comprobar.Test($"{d.Name}: una flecha al cuerpo pega; una por encima pasa", () =>
            {
                var t = targetsOf(d);
                Comprobar.Expect(t, Comprobar.IsNotEmpty);
                var torso = torsoOf(t);
                Comprobar.Expect(shoot(t, torso), d.Name, reason: "al centro del cuerpo");
                // El borde de arriba del volumen, en el medio del cuerpo.
                double top = 0.0;
                foreach ((Vector3 Center, string Key, double Radius) s in t)
                {
                    double dz = System.Math.Abs((s.Center.Z - torso.Z));
                    if (dz > s.Radius || System.Math.Abs(s.Center.X) > 1e-6)
                    {
                        continue;
                    }
                    double h = s.Center.Length - r + System.Math.Sqrt(s.Radius * s.Radius - dz * dz);
                    top = System.Math.Max(top, h);
                }
                var up = feet.Normalized();
                var inside = feet + (up * (top - d.Length * 0.03)) + Vector3.Create(0.0, 0.0, torso.Z);
                var above = feet + (up * (top + d.Length * 0.08 + 0.01)) + Vector3.Create(0.0, 0.0, torso.Z);
                Comprobar.Expect(shoot(t, inside), d.Name, reason: "justo dentro del borde");
                Comprobar.Expect(shoot(t, above), Comprobar.IsNull, reason: "por encima del lomo");
            });
        }
        Comprobar.Test("el ciervo y el uro: la grupa y el pecho también pegan", () =>
        {
            foreach (var d in DartList<AnimalDef>.Of(new AnimalDef[] { Animals.Deer, Animals.Aurochs }))
            {
                var t = targetsOf(d);
                var torso = torsoOf(t);
                foreach (double z in DartList<double>.Of(new double[] { -0.3, 0.3 }))
                {
                    var p = torso + (heading * (z * d.Length));
                    Comprobar.Expect(shoot(t, p), d.Name, reason: $"{d.Name} a {D.S(z)}L");
                }
            }
        });
        Comprobar.Group("el botín cae donde murió (HuntLoot)", () =>
        {
            double ground(Vector3 _)
            {
                return r;
            }
            Comprobar.Test("a ≤ 0,3 u del cuerpo y en el suelo, lejos de donde nació", () =>
            {
                // Nació en (0, r, 0) y murió 25 u más allá.
                var body = Vector3.Create(0.0, r, 25.0).Normalized() * r;
                var spots = HuntLoot.Spots(body, 3L, ground, seed: 7L);
                Comprobar.Expect(spots, Comprobar.HasLength(3L));
                foreach (var s in spots)
                {
                    Comprobar.Expect(s.DistanceTo(body), Comprobar.LessThanOrEqualTo(0.3));
                    Comprobar.Expect(s.Length, Comprobar.CloseTo(r, 1e-3));
                    Comprobar.Expect(s.DistanceTo(feet), Comprobar.GreaterThan(24L));
                }
            });
            Comprobar.Test("muerto en el aire cae al suelo de abajo; en el agua, flota", () =>
            {
                var air = Vector3.Create(0.0, r + 3L, 10.0);
                foreach (var s in HuntLoot.Spots(air, 2L, ground))
                {
                    Comprobar.Expect(s.Length, Comprobar.CloseTo(r, 1e-3));
                    var below = air.Normalized() * r;
                    Comprobar.Expect(s.DistanceTo(below), Comprobar.LessThanOrEqualTo(0.3));
                }
                // El suelo del agua es su superficie (`surfaceRadius`): ahí queda.
                const double sea = 1000.4;
                foreach (var s in HuntLoot.Spots(Vector3.Create(0.0, r + 0.2, 5.0), 2L, (Vector3 _1) => sea))
                {
                    Comprobar.Expect(s.Length, Comprobar.CloseTo(sea, 1e-3));
                }
            });
        });
    }
}
