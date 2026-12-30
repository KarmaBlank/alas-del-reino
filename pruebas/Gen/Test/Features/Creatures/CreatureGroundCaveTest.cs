// Traducido de test/features/creatures/creature_ground_cave_test.dart.
#nullable disable
namespace Worldloom.Test.Features.Creatures;

public static partial class CreatureGroundCaveTestLib
{

    /// <summary>
    /// Las criaturas en una cueva (2026-12-16: las que caían a la cueva
    /// rebotaban, temblaban o cruzaban paredes). Su suelo es el de su propia
    /// altura ([PlanetFlightWorld.floorRadiusFor]), no el que el pico calcula
    /// para los pies del viajero ([PlanetFlightWorld.voxelGround]), que lejos
    /// de él es la superficie de arriba.
    /// </summary>
    public static void MainOf()
    {
        var config = new PlanetConfig(seed: 42L);
        var sampler = new TerrainSampler(config);
        var d = Vector3.Create(0.3, 0.8, 0.52);
        d.Normalize();
        double natural = config.Radius + sampler.Elevation(d.X, d.Y, d.Z) * config.MaxElevation;
        // Una cueva cuyo piso está 20 u bajo el suelo natural, de 30 u de ancho.
        double floor = natural - 20L;
        var world = new PlanetFlightWorld(sampler);
        // Para el viajero (afuera, lejos): la superficie de arriba.
        world.VoxelGround = (Vector3 _1) => natural;
        // Para cada cuerpo: el primer suelo bajo sus pies.
        world.VoxelGroundFor = (Vector3 dir, double feet) =>
        {
            if (dir.AngleTo(d) * natural > 15L)
            {
                return null;
            }
            return (feet < natural - 3L) ? floor : natural;
        };
        var creatures = new FlightCreatureWorld(world);
        Comprobar.Test("una criatura en la cueva pisa el piso de la cueva", () =>
        {
            var p = d * (floor + 0.6);
            Comprobar.Expect(creatures.GroundPoint(p).Length, Comprobar.CloseTo(floor, 1e-3));
        });
        Comprobar.Test("cayendo por el pozo, su suelo es el de abajo y no el de afuera", () =>
        {
            for (double h = natural - 4L; h > floor + 0.5; h -= 2L)
            {
                Comprobar.Expect(creatures.GroundPoint(d * h).Length, Comprobar.CloseTo(floor, 1e-3), reason: $"a {D.ToStringAsFixed((natural - h), 0L)} u bajo el suelo");
            }
        });
        Comprobar.Test("su plano local queda parejo (sin mezclar la superficie)", () =>
        {
            var g = creatures.LocalGround(d * (floor + 0.6), reach: 1.2);
            Comprobar.Expect(g.Point.Length, Comprobar.CloseTo(floor, 1e-3));
            Comprobar.Expect(g.Normal.Dot(d), Comprobar.GreaterThan(0.999));
        });
        Comprobar.Test("afuera, sobre el suelo, todo como antes", () =>
        {
            var p = d * (natural + 0.6);
            Comprobar.Expect(creatures.GroundPoint(p).Length, Comprobar.CloseTo(natural, 1e-3));
        });
        Comprobar.Test("si su sección aún no tiene malla, el suelo de antes", () =>
        {
            var w2 = new PlanetFlightWorld(sampler);
            w2.VoxelGround = ((Vector3 _1) => natural);
            w2.VoxelGroundFor = ((Vector3 _1, double _2) => DartDouble.Nan);
            var c2 = new FlightCreatureWorld(w2);
            Comprobar.Expect(c2.GroundPoint(d * (floor + 0.6)).Length, Comprobar.CloseTo(natural, 1e-3));
        });
    }
}
