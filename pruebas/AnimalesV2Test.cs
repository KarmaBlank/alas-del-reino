#nullable disable
namespace Worldloom.Test.Features.Wildlife;
using Worldloom.Features.Creatures.Domain;
using Worldloom.Features.Creatures.Domain.Body;
using Worldloom.Features.Wildlife.Domain;
using Worldloom.Pruebas;

/// <summary>Animales v2: pies, quietud y uniones (`fauna_por_planeta.md` §8.6).</summary>
public static class AnimalesV2TestLib
{
    public static void MainOf()
    {
        Comprobar.Test("dibujo simple: el pie apoyado resbala menos del 5 % y no se hunde", () =>
        {
            foreach (var d in RevisionAnimales.Todos)
                foreach (var v in new[] { d.WalkSpeed, d.FleeSpeed })
                {
                    var r = RevisionAnimales.Simple(d, v);
                    Comprobar.Expect(r.Slip, Comprobar.LessThan(0.05), reason: $"{d.Name} a {v}");
                    Comprobar.Expect(r.Down, Comprobar.GreaterThan(0.05), reason: $"{d.Name} a {v}: sí apoya");
                    Comprobar.Expect(r.Long, Comprobar.LessThan(1.0001), reason: $"{d.Name} a {v}: largo de la pata");
                    Comprobar.Expect(r.Under, Comprobar.LessThan(0.03), reason: $"{d.Name} a {v}: bajo el suelo");
                }
        });
        Comprobar.Test("comiendo y de pie, en llano y ladera, gira menos de 5° en 20 s", () =>
        {
            foreach (var d in RevisionAnimales.Todos)
                foreach (var g in new[] { BodyGesture.Eat, BodyGesture.Stand })
                    foreach (var slope in new[] { 0.0, 0.5 })
                        Comprobar.Expect(RevisionAnimales.Parado(d, slope, g), Comprobar.LessThan(5.0), reason: $"{d.Name} {g} {slope}");
        });
        Comprobar.Test("al huir de golpe ninguna pata pasa de su largo", () =>
        {
            foreach (var d in RevisionAnimales.Todos)
                foreach (var slope in new[] { 0.0, 0.3 })
                    Comprobar.Expect(RevisionAnimales.Arranca(d, slope).Most, Comprobar.LessThan(1.0001), reason: $"{d.Name} {slope}");
        });
        Comprobar.Test("las que pacen bajan la cabeza por ratos, no varias veces por segundo", () =>
        {
            for (long seed = 1; seed <= 5; seed++)
            {
                var (still, flips) = Pace(seed); var again = Pace(seed);
                Comprobar.Expect(still, Comprobar.GreaterThan(100.0), reason: $"{seed}: come");
                Comprobar.Expect(flips / still, Comprobar.LessThan(0.6), reason: $"{seed}: cambios por segundo");
                Comprobar.Expect(again == (still, flips), Comprobar.IsTrue, reason: $"{seed}: siempre igual");
            }
        });
        Comprobar.Test("cuello, cola y patas siguen unidos quieta, comiendo, andando, corriendo y al arrancar", () =>
        {
            var i = 0;
            foreach (var (name, genome, run) in RevisionUniones.Todas())
            {
                // Las diez de caza y granja y una de cada nueve del códice.
                if (i++ >= 10 && i % 9 != 0) continue;
                foreach (var (move, part, count) in RevisionUniones.Mide(genome, run, 12))
                    Comprobar.Expect(move == "girando" || part.StartsWith("wing"), Comprobar.IsTrue, reason: $"{name} {move}: {part} suelta {count} veces");
            }
        });
    }

    static (double Still, double Flips) Pace(long seed)
    {
        var b = new CreatureBrain(temperament: Temperament.Curious, active: ActiveTime.Always, home: Vector3.Create(0.0, 0.0, 0.0), size: 1.0, seed: seed);
        var p = Vector3.Create(0.0, 0.0, 0.0); var none = new DartList<PlayerSighting>(); double n = 0, flips = 0; var was = false;
        for (var i = 0; i < 6000; i++)
        {
            b.Decide(0.1, p, Vector3.Create(0.0, 0.0, 1.0), none); p.AddScaled(b.DesiredVelocity, 0.1);
            if (b.State == BrainStateOfCreatureBrain.Graze && b.DesiredVelocity.Length2 == 0) { n++; if (b.Eating != was) flips++; }
            was = b.Eating;
        }
        return (n / 10, flips);
    }
}
