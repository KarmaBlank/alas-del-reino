#nullable disable
namespace Worldloom.Test.Features.Wildlife;
using Worldloom.Features.Wildlife.Domain;

/// <summary>Manada, beber, descanso y acecho (`fauna_por_planeta.md` §8.6).</summary>
public static class AnimalesVidaTestLib
{
    const double R = 2000, Dt = 1.0 / 30;
    static readonly Vector3 Up = Vector3.Create(0.0, 1.0, 0.0), Nobody = Up * -R;

    /// <summary>Llano con agua más allá de [shore] u hacia +x.</summary>
    sealed class Playa(double shore) : AnimalGround
    {
        public long Asked;
        public double FloorRadius(Vector3 d) => R;
        public bool IsWater(Vector3 d) { Asked++; return d.X * R > shore; }
    }

    /// <summary>Un prado con piedras redondas de medio metro y más.</summary>
    sealed class Pedregal((Vector3 At, double R)[] stones) : AnimalGround, AnimalSolids
    {
        public double FloorRadius(Vector3 d) => R;
        public bool IsWater(Vector3 d) => false;
        public Vector3 Push(Vector3 p, double r)
        {
            foreach (var (at, big) in stones)
            {
                var o = p - at;
                if (o.Length < big + r && o.Length > 1e-6) return o * ((big + r) / o.Length - 1);
            }
            return null;
        }
    }

    static AnimalAgent Uno(AnimalDef def, double x, double z, long id, long group = -1) => new(id: id, def: def, home: Vector3.Create(x, R, z).Normalized() * R, size: 1.0, seed: 100 + id, group: group);

    static double Lejos(AnimalAgent a) => a.Position.DistanceTo(a.Home);

    public static void MainOf()
    {
        Comprobar.Test("cada cosa dura: come y camina varios segundos", () =>
        {
            foreach (var d in Animals.All)
            {
                var g = new Playa(1e9); var a = Uno(d, 0, 0, 3); var last = a.State; var changes = 0;
                for (var i = 0; i < 600 * 30; i++) { a.Step(Dt, Nobody, 0.0, g, night: d.Activity == AnimalActivity.Night ? 1.0 : 0.0, worldAge: i * Dt); if (a.State != last) { changes++; last = a.State; } }
                Comprobar.Expect(changes / 10.0, Comprobar.LessThan(10.0), reason: $"{d.Name}: cambios por minuto");
            }
        });
        Comprobar.Test("ningún animal cruza una piedra, y tampoco se queda trabado", () =>
        {
            var stones = System.Linq.Enumerable.ToArray(System.Linq.Enumerable.Select(System.Linq.Enumerable.Range(0, 40), i =>
                (Vector3.Create(System.Math.Cos(i * 2.4) * (1.5 + i * 0.25), R, System.Math.Sin(i * 2.4) * (1.5 + i * 0.25)).Normalized() * R, 0.5 + 0.1 * (i % 4))));
            foreach (var d in Animals.All)
            {
                var g = new Pedregal(stones); var a = Uno(d, 0, 0, 5); double deepest = 0, walked = 0; var was = a.Position.Clone();
                for (var i = 0; i < 180 * 30; i++)
                {
                    a.Step(Dt, Nobody, 0.0, g, night: d.Activity == AnimalActivity.Night ? 1.0 : 0.0, worldAge: i * Dt);
                    foreach (var (at, big) in stones) deepest = System.Math.Max(deepest, (big - a.Position.DistanceTo(at)) / big);
                    walked += a.Position.DistanceTo(was); was = a.Position.Clone();
                }
                Comprobar.Expect(deepest, Comprobar.LessThan(0.35), reason: $"{d.Name}: se metió {deepest:0.00}");
                Comprobar.Expect(walked, Comprobar.GreaterThan(1.0), reason: $"{d.Name}: caminó {walked:0.0}");
            }
        });
        Comprobar.Test("la manada se mueve junta, suelta y lejos de su casa; igual en todas las PC", () =>
        {
            var g = new Playa(1e9);
            List<AnimalAgent> Herd() => [Uno(Animals.Sheep, 0, 0, 1, 1), Uno(Animals.Sheep, 1, 0, 2, 1), Uno(Animals.Sheep, 0, 1, 3, 1)];
            var one = Herd(); var two = Herd(); double far = 0, spread = 0; var n = 0;
            for (var i = 0; i < 400 * 30; i++)
            {
                foreach (var h in new[] { one, two }) foreach (var a in h) a.Step(Dt, Nobody, 0.0, g, worldAge: 1000 + i * Dt);
                far = System.Math.Max(far, Lejos(one[0])); spread += one[0].Position.DistanceTo(one[1].Position); n++;
                Comprobar.Expect(Lejos(one[1]), Comprobar.LessThan(7.5));
            }
            Comprobar.Expect(far, Comprobar.GreaterThan(3.2), reason: "sale de su casa");
            Comprobar.Expect(spread / n, Comprobar.LessThan(3.5), reason: "van juntas");
            Comprobar.Expect(spread / n, Comprobar.GreaterThan(0.4), reason: "pero sueltas");
            for (var k = 0; k < 3; k++) Comprobar.Expect(one[k].Position.DistanceTo(two[k].Position), Comprobar.LessThan(1e-9));
        });
        Comprobar.Test("va a beber a la orilla, no entra al agua ni la busca más de 24 veces", () =>
        {
            foreach (var d in new[] { Animals.Rabbit, Animals.Deer, Animals.Goat })
            {
                var g = new Playa(4); var a = Uno(d, 0, 0, 5); double drank = 0, most = -9; 
                for (var i = 0; i < 600 * 30; i++) { a.Step(Dt, Nobody, 0.0, g, worldAge: i * Dt); most = System.Math.Max(most, a.Position.X); if (a.State == AnimalState.Drink) { drank += Dt; Comprobar.Expect(a.Position.X, Comprobar.GreaterThan(3.0)); } }
                Comprobar.Expect(drank, Comprobar.GreaterThan(10.0), reason: d.Name);
                Comprobar.Expect(most, Comprobar.LessThan(4.0), reason: $"{d.Name} seco");
                var dry = new Playa(1e9); var b = Uno(d, 0, 0, 5); for (var i = 0; i < 20 * 30; i++) b.Step(Dt, Nobody, 0.0, dry, worldAge: i * Dt);
                var asked = dry.Asked; for (var i = 0; i < 20 * 30; i++) b.Step(Dt, Nobody, 0.0, dry, worldAge: 20 + i * Dt);
                Comprobar.Expect((double)(dry.Asked - asked), Comprobar.LessThan(105.0), reason: "sin agua cerca deja de buscar");
            }
        });
        Comprobar.Test("de noche el de día vuelve a su casa y se echa; el conejo descansa a ratos", () =>
        {
            var g = new Playa(1e9); var d = Uno(Animals.Deer, 0, 0, 1, 7);
            for (var i = 0; i < 300 * 30 && Lejos(d) < 3; i++) d.Step(Dt, Nobody, 0.0, g, worldAge: i * Dt);
            Comprobar.Expect(Lejos(d), Comprobar.GreaterThan(2.9));
            for (var i = 0; i < 40 * 30; i++) d.Step(Dt, Nobody, 0.0, g, night: 1.0, worldAge: 300 + i * Dt);
            Comprobar.Expect(d.State == AnimalState.Sleep, Comprobar.IsTrue); Comprobar.Expect(Lejos(d), Comprobar.LessThan(1.6));
            var r = Uno(Animals.Rabbit, 0, 0, 2); double slept = 0;
            for (var i = 0; i < 600 * 30; i++) { r.Step(Dt, Nobody, 0.0, g, night: 1.0, worldAge: i * Dt); if (r.State == AnimalState.Sleep) slept += Dt; }
            Comprobar.Expect(slept, Comprobar.GreaterThan(60.0)); Comprobar.Expect(slept, Comprobar.LessThan(500.0));
        });
        Comprobar.Test("el zorro acecha, la presa huye de él y nunca la alcanza", () =>
        {
            var g = new Playa(1e9); var hunts = 0;
            for (long k = 0; k < 6; k++)
            {
                var fox = Uno(Animals.Fox, 0, 0, 10 + k); var prey = Uno(Animals.Rabbit, 5, 0, 20 + k); var fled = false;
                for (var i = 0; i < 240 * 30; i++)
                {
                    foreach (var a in new[] { fox, prey }) a.Step(Dt, Nobody, 0.0, g, night: 1.0, worldAge: i * Dt);
                    if (fox.WantsPrey) { var was = fox.State; fox.Hunt(FaunaLife.IsPrey(fox, prey) ? prey : null); if (fox.State == AnimalState.Stalk) hunts++; }
                    if (fox.State == AnimalState.Chase) { fled |= prey.State == AnimalState.Flee; Comprobar.Expect(fox.Position.DistanceTo(prey.Position), Comprobar.GreaterThan(0.5)); }
                }
                Comprobar.Expect(fled, Comprobar.IsTrue, reason: $"{k}: huyó"); Comprobar.Expect(prey.Dead, Comprobar.IsFalse);
                Comprobar.Expect(Lejos(prey), Comprobar.LessThan(30.0), reason: "vuelve a su casa");
            }
            Comprobar.Expect((double)hunts, Comprobar.GreaterThan(5.0));
        });
        Comprobar.Test("si aparece quien juega, el zorro suelta a su presa", () =>
        {
            var g = new Playa(1e9); var fox = Uno(Animals.Fox, 0, 0, 1); var prey = Uno(Animals.Rabbit, 6, 0, 2);
            fox.Hunt(prey); fox.Step(Dt, Nobody, 0.0, g, night: 1.0); Comprobar.Expect(fox.State == AnimalState.Stalk, Comprobar.IsTrue);
            fox.Step(Dt, fox.Position + Vector3.Create(1.0, 0.0, 0.0), 2.0, g, night: 1.0);
            Comprobar.Expect(fox.Quarry is null, Comprobar.IsTrue); Comprobar.Expect(fox.State == AnimalState.Alert, Comprobar.IsTrue);
        });
    }
}
