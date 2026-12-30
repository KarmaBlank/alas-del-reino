// Traducido de test/features/wildlife/fauna_suelo_test.dart.
#nullable disable
namespace Worldloom.Test.Features.Wildlife;


/// <summary>
/// Un planeta de radio 12 500 con lomas: ondas de 3 u de alto y ~12 u de
/// largo (más empinadas que las del juego) alrededor del polo.
/// </summary>
public partial class Hills : AnimalGround
{
    public const double R = 12500.0;
    public long Calls = 0;
    /// <summary>Sin suelo mallado dentro de este casquete (NaN), si no es null.</summary>
    public Vector3 Hole;

    public double FloorRadius(Vector3 d)
    {
        Calls++;
        if ((Hole is not null) && d.AngleTo(Hole) * R < 2L)
        {
            return DartDouble.Nan;
        }
        double x = d.X * R;
        double z = d.Z * R;
        return R + 1.5 * System.Math.Sin(x * 0.5) * System.Math.Cos(z * 0.45) + 1.5;
    }

    public bool IsWater(Vector3 d)
    {
        return false;
    }
}

/// <summary>Lomas que además saben el suelo de cada animal (sus pies).</summary>
public partial class HillsAt : Hills, AnimalGroundAt
{
    public readonly DartList<double> Feet = new DartList<double>();

    public double FloorRadiusAt(Vector3 d, double f)
    {
        Feet.Add(f);
        return FloorRadius(d);
    }
}
public static partial class FaunaSueloTestLib
{

    /// <summary>El suelo exacto en la dirección de [p].</summary>
    public static double _floor(Hills h, Vector3 p)
    {
        var saved = h.Hole;
        h.Hole = null;
        double f = h.FloorRadius(p.Normalized());
        h.Hole = saved;
        return f;
    }

    public static void MainOf()
    {
        Comprobar.Test("con suelo por animal, pregunta con la altura de sus pies", () =>
        {
            var g = new HillsAt();
            var a = new AnimalAgent(id: 6L, def: Animals.Deer, home: Vector3.Create(0.0, Hills.R, 0.0), size: 1.0, seed: 3L);
            var player = new Vector3(default(Vector3.CtorZero));
            for (long i = 0; i < 120; i++)
            {
                player.SetFrom(a.Position);
                player.AddScaled(a.Heading, -1.2);
                a.Step((double)1L / 60L, player, 5.0, g);
            }
            Comprobar.Expect(g.Feet, Comprobar.IsNotEmpty);
            // Sus pies, cerca de la superficie (no los del viajero ni 0).
            foreach (double f in g.Feet)
            {
                Comprobar.Expect(f, Comprobar.CloseTo(Hills.R + 1.5, 3.1));
            }
        });
        Comprobar.Group("suelo de la fauna (fauna_por_planeta.md §8.1)", () =>
        {
            Comprobar.Test("huyendo por las lomas nunca queda 0,01 u bajo el suelo", () =>
            {
                foreach (var def in DartList<AnimalDef>.Of(new AnimalDef[] { Animals.Rabbit, Animals.Deer, Animals.Aurochs }))
                {
                    foreach (double hz in DartList<double>.Of(new double[] { 30.0, 60.0, 144.0 }))
                    {
                        var hills = new Hills();
                        var g = hills;
                        var home = Vector3.Create(0.0, Hills.R, 0.0);
                        var a = new AnimalAgent(id: 3L, def: def, home: home, size: 1.0, seed: 11L);
                        // El jugador encima: huye y sigue huyendo 20 s.
                        var player = Vector3.Create(0.5, Hills.R + 2L, 0.3);
                        double worst = 0.0;
                        double moved = 0.0;
                        var last = a.Position.Clone();
                        for (long i = 0; i < D.Round((20L * hz)); i++)
                        {
                            player.SetFrom(a.Position);
                            player.AddScaled(a.Heading, -1.2);
                            a.Step(1L / hz, player, 5.0, g);
                            moved += a.Position.DistanceTo(last);
                            last.SetFrom(a.Position);
                            double below = FaunaSueloTestLib._floor(hills, a.Position) - a.Position.Length;
                            if (below > worst)
                            {
                                worst = below;
                            }
                        }
                        Comprobar.Expect(moved, Comprobar.GreaterThan(40L), reason: $"{def.Name} huyó");
                        Comprobar.Expect(worst, Comprobar.LessThan(0.01), reason: $"{def.Name} a {D.S(hz)} Hz");
                    }
                }
            });
            Comprobar.Test("quieto no pregunta el suelo; moviéndose, una vez por paso", () =>
            {
                var hills = new Hills();
                var g = hills;
                var a = new AnimalAgent(id: 4L, def: Animals.Deer, home: Vector3.Create(0.0, Hills.R, 0.0), size: 1.0, seed: 5L);
                // Huyendo: una consulta por paso (a lo sumo).
                var player = new Vector3(default(Vector3.CtorZero));
                for (long i = 0; i < 300; i++)
                {
                    player.SetFrom(a.Position);
                    player.AddScaled(a.Heading, -1.2);
                    a.Step((double)1L / 60L, player, 5.0, g);
                }
                Comprobar.Expect(hills.Calls, Comprobar.LessThanOrEqualTo(301L));
                // Echado a dormir lejos de todo: no pregunta más.
                player.SetValues(0.0, -Hills.R, 0.0);
                for (long i = 0; i < 60L * 60L; i++)
                {
                    a.Step((double)1L / 60L, player, 0.0, g, night: 1.0);
                }
                long before = hills.Calls;
                for (long i = 0; i < 600; i++)
                {
                    a.Step((double)1L / 60L, player, 0.0, g, night: 1.0);
                }
                Comprobar.Expect(hills.Calls - before, Comprobar.LessThan(10L));
            });
            Comprobar.Test("sin suelo mallado no entra: da la vuelta", () =>
            {
                var hills = new Hills();
                var g = hills;
                var home = Vector3.Create(0.0, Hills.R, 0.0);
                var a = new AnimalAgent(id: 5L, def: Animals.Deer, home: home, size: 1.0, seed: 9L);
                // El hueco, 4 u adelante de hacia donde huye.
                var player = new Vector3(default(Vector3.CtorZero));
                player.SetFrom(a.Position);
                player.AddScaled(a.Heading, -1.2);
                a.Step((double)1L / 60L, player, 5.0, g);
                hills.Hole = (a.Position + (a.Heading * 4.0)).Normalized();
                for (long i = 0; i < 600; i++)
                {
                    player.SetFrom(a.Position);
                    player.AddScaled(a.Heading, -1.2);
                    a.Step((double)1L / 60L, player, 5.0, g);
                    double d = a.Position.Normalized().AngleTo(hills.Hole) * Hills.R;
                    Comprobar.Expect(d, Comprobar.GreaterThanOrEqualTo(1.5), reason: $"paso {i}");
                    Comprobar.Expect(double.IsFinite(a.Position.Length), Comprobar.IsTrue);
                }
            });
        });
    }
}
