// Traducido de test/features/combat/bow_tiers_test.dart.
#nullable disable
namespace Worldloom.Test.Features.Combat;

public static partial class BowTiersTestLib
{

    /// <summary>
    /// Dueño, 2026-12-15: tiers de arco. La salida depende de la tensión ×
    /// el tier y la gravedad actúa siempre.
    /// </summary>
    public static void MainOf()
    {
        const double r = 1000.0;
        // Hasta dónde llega (u sobre el suelo) un tiro horizontal desde 0,45 u
        // de alto (los ojos del viajero) o a 30° hacia arriba.
        double reach((double Curve, double Damage, string Id, double MaxSpeed, double MinSpeed, string Name, long Tier, DartList<double> Tint) b, double draw, double up = 0.0)
        {
            var from = Vector3.Create(0.0, r + 0.45, 0.0);
            var dir = (Vector3.Create(1.0, 0.0, 0.0) + Vector3.Create(0.0, up, 0.0));
            dir.Normalize();
            var f = new ArrowFlight();
            f.Shoot(from, dir, draw, bow: b);
            for (long i = 0; i < 60L * 16L; i++)
            {
                var hits = f.Step((double)1L / 60L, ground: (Vector3 _1) => r);
                if (hits.IsNotEmpty)
                {
                    var at = (((Arrow Arrow, Vector3 At, bool Burning, string Key, ArrowSurface Surface))(object)hits.First).At;
                    return Vector3.Create(at.X, 0.0, at.Z).Length;
                }
            }
            return DartDouble.Infinity;
        }
        Comprobar.Test("rústico flojo cae casi al frente; a tope llega lejos pero no tanto", () =>
        {
            Comprobar.Expect(reach(BowTiers.Rustic, 0.15), Comprobar.LessThan(1.6));
            double full = reach(BowTiers.Rustic, 1.0, up: 0.577);
            double best = reach(BowTiers.Composite, 1.0, up: 0.577);
            Comprobar.Expect(full, Comprobar.GreaterThan(60L));
            Comprobar.Expect(full, Comprobar.LessThan(best * 0.45));
        });
        Comprobar.Test("el bueno con poca tensión ya sale disparado y a tope llega muy lejos", () =>
        {
            Comprobar.Expect(reach(BowTiers.Composite, 0.15), Comprobar.GreaterThan(3.5));
            Comprobar.Expect(reach(BowTiers.Composite, 0.15), Comprobar.GreaterThan(reach(BowTiers.Rustic, 0.15) * 3L));
            Comprobar.Expect(reach(BowTiers.Composite, 1.0, up: 0.577), Comprobar.GreaterThan(300L));
        });
        Comprobar.Test("cada tier sale más rápido que el anterior a toda tensión", () =>
        {
            foreach (double d in DartList<double>.Of(new double[] { 0.0, 0.3, 0.6, 1.0 }))
            {
                var v = D.Build(new DartList<double>(), l1_ =>
                {
                    foreach ((double Curve, double Damage, string Id, double MaxSpeed, double MinSpeed, string Name, long Tier, DartList<double> Tint) b in BowTiers.All)
                    {
                        l1_.Add(BowTiers.Speed(b, d));
                    }
                });
                Comprobar.Expect(v[0], Comprobar.LessThan(v[1]));
                Comprobar.Expect(v[1], Comprobar.LessThan(v[2]));
            }
        });
        Comprobar.Test("a tope, aimFor llega a la mira con cualquier tier", () =>
        {
            var from = Vector3.Create(0.0, r + 0.45, 0.0);
            var target = Vector3.Create(20.0, r + 0.4, 3.0);
            foreach ((double Curve, double Damage, string Id, double MaxSpeed, double MinSpeed, string Name, long Tier, DartList<double> Tint) b in BowTiers.All)
            {
                var f = new ArrowFlight();
                f.Shoot(from, ArrowFlight.AimFor(from, target, 1.0, bow: b), 1.0, bow: b);
                (Arrow Arrow, Vector3 At, bool Burning, string Key, ArrowSurface Surface)? hit = default;
                for (long i = 0; i < 600 && (hit is null); i++)
                {
                    var h = f.Step((double)1L / 60L, ground: (Vector3 _1) => r, targets: DartList<(Vector3 Center, string Key, double Radius)>.Of(new (Vector3 Center, string Key, double Radius)[]
                    {
                        (Center: target, Key: "x", Radius: 0.3),
                    }));
                    if (h.IsNotEmpty)
                    {
                        hit = (((Arrow Arrow, Vector3 At, bool Burning, string Key, ArrowSurface Surface))(object)h.First);
                    }
                }
                Comprobar.Expect((hit is { } t2_ ? t2_.Key : default(string)), "x", reason: b.Name);
                Comprobar.Expect(hit.Value.Arrow.Power, b.Damage);
            }
        });
        Comprobar.Test("las mejoras se hacen en el banco con el arco de antes y el lingote", () =>
        {
            Recipe of(string id)
            {
                return Recipes.All.FirstWhere((Recipe x) => x.Result == id);
            }
            var cobre = of(CombatItems.ArcoCobre);
            Comprobar.Expect(cobre.Station, StationOfRecipes.Workbench);
            Comprobar.Expect(cobre.Ingredients.Get(CombatItems.Arco), 1L);
            Comprobar.Expect(cobre.LearnedBy, Comprobar.Contains("lingote_cobre"));
            var hierro = of(CombatItems.ArcoHierro);
            Comprobar.Expect(hierro.Ingredients.Get(CombatItems.ArcoCobre), 1L);
            Comprobar.Expect(hierro.LearnedBy, Comprobar.Contains("lingote_hierro"));
            Comprobar.Expect(BowTiers.IsBow(CombatItems.ArcoHierro), Comprobar.IsTrue);
        });
    }
}
