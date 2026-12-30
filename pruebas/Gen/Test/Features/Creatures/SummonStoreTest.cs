// Traducido de test/features/creatures/summon_store_test.dart.
#nullable disable
namespace Worldloom.Test.Features.Creatures;

public static partial class SummonStoreTestLib
{

    /// <summary>`criaturas.md` §7.1.1: guardar e invocar.</summary>
    public static void MainOf()
    {
        Companion comp(long n)
        {
            var s = CreatureFamilyLib.CodexSpecies[n];
            return new Companion(genome: CreatureGenome.Create(s, 7 + n), name: s.Name);
        }
        Comprobar.Test("quién está afuera y la última se guardan en la partida", () =>
        {
            var p = new CompanionParty();
            p.Add(comp(0L));
            p.Add(comp(1L));
            p.Choose(1L, Terrain.Dry);
            var back = CompanionParty.FromJson(p.ToJson());
            Comprobar.Expect(back.OutIndex, 1L);
            Comprobar.Expect(back.Last, 1L);
            Comprobar.Expect(back.BirdLast, Comprobar.IsFalse);
            // Guardada y el ave la última: nada afuera, V invoca al ave.
            p.OutIndex = null;
            p.BirdLast = true;
            back = CompanionParty.FromJson(p.ToJson());
            Comprobar.Expect(back.OutIndex, Comprobar.IsNull);
            Comprobar.Expect(back.BirdLast, Comprobar.IsTrue);
            Comprobar.Expect(back.Last, 1L);
        });
        Comprobar.Test("una partida vieja (sin «out») no saca a nadie", () =>
        {
            var p = new CompanionParty();
            p.Add(comp(0L));
            var j = p.ToJson();
            j.Remove("out");
            j.Remove("last");
            var back = CompanionParty.FromJson(j);
            Comprobar.Expect(back.OutIndex, Comprobar.IsNull);
            Comprobar.Expect(back.Last, 0L);
        });
        Comprobar.Test("el cuerpo viaja con el lomo sin perder el paso", () =>
        {
            var s = CreatureFamilyLib.CodexSpecies.FirstWhere((SpeciesDef s2) => (s2.Plan == BodyPlan.Quadruped) && (!s2.Aquatic));
            var b = new CreatureBody(CreatureGenome.Create(s, 1L), position: Vector3.Create(0.0, 1.0, 0.0), heading: Vector3.Create(1.0, 0.0, 0.0), ground: new LocalGround());
            b.DesiredVelocity.SetValues(1.0, 0.0, 0.0);
            for (long i = 0; i < 60; i++)
            {
                b.Step((double)1L / 60L);
            }
            var c0 = b.Center.Clone();
            var v0 = b.Velocity.Clone();
            var feet0 = D.Build(new DartList<Vector3>(), l1_ =>
            {
                foreach (var f in b.Feet)
                {
                    l1_.Add(f.Position.Clone());
                }
            });
            var delta = Vector3.Create(0.3, 0.05, -0.2);
            b.Carry(delta);
            // La columna se guarda en float32: 1e-6 es el redondeo, no un error.
            Comprobar.Expect(b.Center.DistanceTo(c0 + delta), Comprobar.LessThan(1e-6));
            Comprobar.Expect(b.Velocity.DistanceTo(v0), Comprobar.LessThan(1e-9));
            for (long k = 0; k < b.Feet.Length; k++)
            {
                Comprobar.Expect(b.Feet[k].Position.DistanceTo(feet0[k] + delta), Comprobar.LessThan(1e-6));
            }
        });
        Comprobar.Test("la medida de cada criatura sale de su cuerpo", () =>
        {
            foreach (var s in CreatureFamilyLib.CodexSpecies)
            {
                var need = SummonNeed.Of(CreatureGenome.Create(s, 3L));
                Comprobar.Expect(need.Length, Comprobar.GreaterThan(0L), reason: s.Name);
                Comprobar.Expect(need.Width, Comprobar.GreaterThan(0L), reason: s.Name);
                Comprobar.Expect(need.Height, Comprobar.GreaterThan(0L), reason: s.Name);
                Comprobar.Expect(need.Walks || need.Swims || need.Flies, Comprobar.IsTrue, reason: s.Name);
                if (s.Aquatic)
                {
                    Comprobar.Expect(need.Walks, Comprobar.IsFalse, reason: s.Name);
                }
            }
        });
    }
}
