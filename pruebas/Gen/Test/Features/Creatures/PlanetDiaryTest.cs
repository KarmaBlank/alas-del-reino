// Traducido de test/features/creatures/planet_diary_test.dart.
#nullable disable
namespace Worldloom.Test.Features.Creatures;

public static partial class PlanetDiaryTestLib
{

    /// <summary>`codice_v2.md` §4.</summary>
    public static void MainOf()
    {
        Comprobar.Test("el nombre del planeta sale de la semilla, siempre el mismo", () =>
        {
            Comprobar.Expect(PlanetNames.Of(42L), PlanetNames.Of(42L));
            var names = D.Build(new DartSet<string>(), l1_ =>
            {
                for (long s = 0; s < 200; s++)
                {
                    l1_.Add(PlanetNames.Of(s));
                }
            });
            Comprobar.Expect(names.Length, Comprobar.GreaterThan(100L));
            foreach (var n in names)
            {
                Comprobar.Expect(DartString.Length(n), Comprobar.InInclusiveRange(3L, 12L), reason: n);
                Comprobar.Expect(DartString.At(n, 0L), DartString.ToUpperCase(DartString.At(n, 0L)), reason: n);
            }
        });
        Comprobar.Test("especies posibles: poco a poco, ⊂ Códice, con sus etapas", () =>
        {
            Habitat world(Vector3 p)
            {
                return (p.Y > 0.3) ? Habitat.Frost : ((p.Y < (-0.3)) ? (Habitat)(null) : (Habitat)(Habitat.Meadow));
            }
            CultureId noCulture(Vector3 p)
            {
                return null;
            }
            var s = new PlanetSurvey(samples: 200L);
            Comprobar.Expect(s.Step(50L, habitatAt: world, cultureAt: noCulture), Comprobar.IsFalse);
            Comprobar.Expect(s.Possible, Comprobar.IsNull);
            Comprobar.Expect(s.Progress, Comprobar.CloseTo(0.25, 1e-9));
            while (!s.Step(50L, habitatAt: world, cultureAt: noCulture))
            {
            }
            var got = s.Possible;
            Comprobar.Expect(got, Comprobar.IsNotEmpty);
            var all = D.Build(new DartSet<long>(), l2_ =>
            {
                foreach (var x in CreatureFamilyLib.CodexSpecies)
                {
                    l2_.Add(x.Number);
                }
            });
            Comprobar.Expect(all.ContainsAll(got), Comprobar.IsTrue);
            // Nada de lo que solo vive en el mar.
            foreach (long n in got)
            {
                var sp = CreatureFamilyLib.SpeciesByNumber(n);
                bool ok = sp.Habitats.Any((Habitat h) => (h == Habitat.Frost) || (h == Habitat.Meadow)) || CreatureFamilyLib.CodexSpecies.Any((SpeciesDef o) => ((o.Adult == n) || (sp.Adult == o.Number)) && got.Contains(o.Number));
                Comprobar.Expect(ok, Comprobar.IsTrue, reason: sp.Name);
            }
            // Una cría posible trae a su adulta.
            foreach (var x in CreatureFamilyLib.CodexSpecies)
            {
                if ((x.Adult is not null) && got.Contains(x.Number))
                {
                    Comprobar.Expect(got, Comprobar.Contains(x.Adult), reason: x.Name);
                }
            }
        });
        Comprobar.Test("la espiral reparte puntos en la esfera unidad", () =>
        {
            for (long i = 0; i < 100; i++)
            {
                Comprobar.Expect(PlanetSurvey.Fibonacci(i, 100L).Length, Comprobar.CloseTo(1L, 1e-6));
            }
        });
    }
}
