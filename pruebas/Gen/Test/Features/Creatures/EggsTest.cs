// Traducido de test/features/creatures/eggs_test.dart.
#nullable disable
namespace Worldloom.Test.Features.Creatures;

public static partial class EggsTestLib
{

    /// <summary>`criaturas.md` §16.5: huevos, incubación y crías que crecen.</summary>
    public static void MainOf()
    {
        const double r = 12500.0;
        var sites = D.Build(new DartList<(Vector3 Direction, long Index, double Radius)>(), l1_ =>
        {
            for (long i = 0; i < 40; i++)
            {
                l1_.Add((Direction: (D.Also(Vector3.Create(1.0, 0.002 * i, 0.003 * (D.Mod(i, 7))), o2_ => { o2_.Normalize(); })), Index: i, Radius: 30.0));
            }
        });
        var me = Vector3.Create(r, 0.0, 0.0);
        DartList<EggNest> nests(long cycle, DartSet<long> taken = null)
        {
            taken ??= new DartSet<long>();
            return EggNests.Near(planetSeed: 42L, sites: sites, me: me, planetRadius: r, cycle: cycle, habitatAt: (Vector3 _1) => Habitat.Forest, taken: taken);
        }
        Comprobar.Test("nidos deterministas: 1 de cada 3 sitios por ciclo, y cambian", () =>
        {
            var a = nests(0L);
            var b = nests(0L);
            var c = nests(1L);
            Comprobar.Expect(a.Map((EggNest n) => n.Id), b.Map((EggNest n) => n.Id));
            Comprobar.Expect(a.Length, Comprobar.InInclusiveRange(4L, 24L));
            Comprobar.Expect(c.Map((EggNest n) => n.Id).ToSet().Intersection(a.Map((EggNest n) => n.Id).ToSet()), Comprobar.IsEmpty);
            foreach (var n in a)
            {
                var s = n.Egg.Def;
                Comprobar.Expect(s.Habitats, Comprobar.Contains(Habitat.Forest));
                // Del huevo nace la primera etapa (nadie crece hacia ella).
                Comprobar.Expect(CreatureFamilyLib.CodexSpecies.Any((SpeciesDef o) => o.Adult == s.Number), Comprobar.IsFalse);
                Comprobar.Expect(n.Direction.DistanceTo(me.Normalized()) * r, Comprobar.LessThan(700L));
            }
        });
        Comprobar.Test("un nido que te llevaste no vuelve en ese ciclo", () =>
        {
            var a = nests(3L);
            var gone = nests(3L, taken: DartSet<long>.Of(new long[] { ((EggNest)(object)a.First).Id }));
            Comprobar.Expect(gone.Map((EggNest n) => n.Id), Comprobar.IsNot(Comprobar.Contains(((EggNest)(object)a.First).Id)));
        });
        Comprobar.Test("incuba 15 min de juego", () =>
        {
            var e = new IncubatingEgg(new CreatureEgg(34L, 7L), "fogata", 100.0);
            Comprobar.Expect(e.Ready(100L + 899.0), Comprobar.IsFalse);
            Comprobar.Expect(e.Ready(100L + 900.0), Comprobar.IsTrue);
            Comprobar.Expect(e.Progress(100L + 450.0), Comprobar.CloseTo(0.5, 1e-9));
            var back = IncubatingEgg.FromJson(e.ToJson());
            Comprobar.Expect(back.Egg.Species, 34L);
            Comprobar.Expect(back.StartedAt, 100L);
        });
        Comprobar.Test("llevar, incubar y nacer; se guarda y el reloj hacia atrás no rompe", () =>
        {
            var st = new EggState();
            st.EnterCycle(3L);
            var a = nests(3L);
            Comprobar.Expect(st.Take(((EggNest)(object)a.First)), Comprobar.IsTrue);
            Comprobar.Expect(st.Take(((EggNest)(object)a.First)), Comprobar.IsFalse, reason: "el mismo nido, dos veces");
            foreach (var n in a.Skip(1L).Take(EggState.MaxCarried + 1))
            {
                st.Take(n);
            }
            Comprobar.Expect(st.Carried.Length, EggState.MaxCarried);
            var e = st.Incubate("nido:7", 1000.0, Vector3.Create(1.0, 2.0, 3.0));
            Comprobar.Expect(st.Incubate("nido:7", 1000.0), Comprobar.IsNull, reason: "uno por lugar");
            Comprobar.Expect(st.Carried.Length, EggState.MaxCarried - 1);
            var back = EggState.FromJson(st.ToJson());
            Comprobar.Expect(back.Carried.Length, st.Carried.Length);
            Comprobar.Expect(back.Taken, st.Taken);
            Comprobar.Expect(back.At("nido:7").At, Vector3.Create(1.0, 2.0, 3.0));
            // Otra partida con el reloj en 10: sigue desde ahí.
            Comprobar.Expect(back.Hatch(10.0), Comprobar.IsEmpty);
            Comprobar.Expect(((IncubatingEgg)(object)back.Hatch(10L + IncubatingEgg.HatchSeconds).Single).Egg.Species, e.Egg.Species);
            Comprobar.Expect(back.Incubating, Comprobar.IsEmpty);
            // Ciclo nuevo: los nidos vaciados vuelven.
            back.EnterCycle(4L);
            Comprobar.Expect(back.Taken, Comprobar.IsEmpty);
        });
        Comprobar.Test("la cría crece: 40 % → 70 % a los 30 min → 100 % a los 90", () =>
        {
            Comprobar.Expect(Growth.Scale(0.0), Comprobar.CloseTo(0.4, 1e-9));
            Comprobar.Expect(Growth.Scale(Growth.YoungAt), Comprobar.CloseTo(0.7, 1e-9));
            Comprobar.Expect(Growth.Scale(Growth.AdultAt), 1L);
            Comprobar.Expect(Growth.Step(60.0), 0.4);
            Comprobar.Expect(Growth.Stage(0.0), "cría");
            Comprobar.Expect(Growth.Stage(Growth.AdultAt + 1L), "adulta");
        });
        Comprobar.Test("una cría de Copito nace chica, no se monta y crece a lobo", () =>
        {
            var c = Companion.Hatch(new CreatureEgg(34L, 9L), name: "Copito");
            Comprobar.Expect(c.IsYoung, Comprobar.IsTrue);
            Comprobar.Expect(c.Genome.Size, Comprobar.CloseTo(CreatureGenome.Create(CreatureFamilyLib.SpeciesByNumber(34L), 9L).Size * 0.4, 1e-9));
            Comprobar.Expect(c.CanRide, Comprobar.IsFalse);
            // Crece sola con el tiempo.
            bool grew = false;
            for (long t = 0; t < 100; t++)
            {
                if (c.Grow(60.0))
                {
                    grew = true;
                }
            }
            Comprobar.Expect(grew, Comprobar.IsTrue);
            Comprobar.Expect(c.IsYoung, Comprobar.IsFalse);
            Comprobar.Expect(c.Species.Number, 35L, reason: "Copito → Lobo de ventisca");
            Comprobar.Expect(c.Genome.Size, Comprobar.GreaterThanOrEqualTo(CreatureFamilyLib.SpeciesByNumber(35L).MinSize));
            // Se guarda y vuelve igual.
            var back = Companion.FromJson(c.ToJson());
            Comprobar.Expect(back.Species.Number, 35L);
            Comprobar.Expect(back.Age, c.Age);
        });
    }
}
