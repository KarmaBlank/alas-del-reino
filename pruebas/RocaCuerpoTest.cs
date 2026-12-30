#nullable disable
using Worldloom.Features.Scenery.Domain;
using Worldloom.Features.Scenery.Data;
using Worldloom.Features.Scenery.Presentation;
namespace Worldloom.Test.Features.Scenery;

/// <summary>Una piedra no se atraviesa caminando, ni con los pies ni con la cabeza (`scenery_v2.md` §20.6).</summary>
public static class RocaCuerpoTestLib
{
    sealed class Flat : FlightWorld
    {
        public SceneryObstacles Rocks;
        public double SeaRadius => 12490;
        public double SurfaceRadius(Vector3 d) => 12500;
        public double FloorRadius(Vector3 d) => 12500;
        public bool IsWater(Vector3 d) => false;
        public double Updraft(Vector3 p) => 0;
        public Vector3 ObstaclePush(Vector3 p, double r) => Rocks.Push(p, r);
    }

    public static void MainOf()
    {
        Comprobar.Test("caminando contra cualquier piedra ni el cuerpo ni los ojos entran", () =>
        {
            Comprobar.Expect((double)Walk(), Comprobar.CloseTo(0, 0));
        });
        Comprobar.Test("al volver a una zona, sus piedras vuelven a frenar", () =>
        {
            Comprobar.Expect(SceneryRenderer.SolidAgain(100, solid: false, near: true), Comprobar.IsTrue);
            Comprobar.Expect(SceneryRenderer.SolidAgain(100, solid: true, near: true), Comprobar.IsFalse);
            Comprobar.Expect(SceneryRenderer.SolidAgain(240, solid: false, near: true), Comprobar.IsFalse);
        });
        Comprobar.Test("volar libre: con Shift se acelera y al soltarlo se vuelve al paso normal", () =>
        {
            var w = new Flat { Rocks = new SceneryObstacles() };
            var way = Vector3.Create(1, 0, 0);
            var s = new FlightState(position: Vector3.Create(0, 12600, 0), forward: way.Clone());
            var p = new FlightPhysics(world: w, abilities: BirdLib.WalkerAbilities, canFly: false, tuning: FlightTuning.Traveler);
            double Run(bool boost, int steps)
            {
                var from = s.Position.Clone();
                for (var i = 0; i < steps; i++) p._devFly(s, new FlightInput(walk: way.Clone(), boost: boost), 1 / 120.0);
                return s.Position.DistanceTo(from) / (steps / 120.0);
            }
            Comprobar.Expect(Run(false, 60), Comprobar.CloseTo(FlightPhysics.DevSlow, 0.5));
            Run(true, 480);
            Comprobar.Expect(Run(true, 60), Comprobar.CloseTo(FlightPhysics.DevFastest, 5));
            Comprobar.Expect(Run(false, 60), Comprobar.CloseTo(FlightPhysics.DevSlow, 0.5));
        });
    }

    static int Walk()
    {
            const double ground = 12500;
            var hulls = RockVariantsLib.BuildRockHulls(42);
            int walks = 0, inside = 0; double deepest = 0;
            for (long v = 0; v < hulls.Length; v++)
                foreach (var width in new[] { 0.5, 1.0, 1.8, 3.0 })
                    for (var turn = 0; turn < 8; turn++)
                    {
                        var data = new DartList<double>();
                        var up = Vector3.Create(0, 1, 0);
                        var at = up * (ground - 0.05 * width);
                        Obstacle.Rock(at, up, width, v, turn * 0.8).WriteTo(data);
                        var rocks = new SceneryObstacles { RockHulls = hulls };
                        rocks.Put("p", DartTyped.Float32ListFromList(data));
                        var w = new Flat { Rocks = rocks };
                        var way = Vector3.Create(System.Math.Cos(turn), 0, System.Math.Sin(turn));
                        var s = new FlightState(position: (up * ground - way * (width * 1.6 + 0.6)).Normalized() * (ground + 0.12), forward: way.Clone());
                        var p = new FlightPhysics(world: w, abilities: BirdLib.WalkerAbilities, canFly: false, tuning: FlightTuning.Traveler);
                        walks++;
                        var bad = 0.0;
                        for (var i = 0; i < 480; i++)
                        {
                            p.Step(s, new FlightInput(walk: way.Clone()), 1 / 120.0);
                            foreach (var h in new[] { 0.0, 0.32 })
                                bad = System.Math.Max(bad, Depth(rocks, s.Position + s.Position.Normalized() * h));
                        }
                        if (bad > 0.02) inside++;
                        deepest = System.Math.Max(deepest, bad);
                    }
            System.Console.WriteLine($"{walks} caminatas, {inside} entran, lo más hondo {deepest:0.000}");
            return inside;
    }

    /// <summary>Cuánto queda un punto bajo la superficie de la piedra.</summary>
    static double Depth(SceneryObstacles rocks, Vector3 p)
    {
        if (rocks.Push(p, 0.0001) == null) return 0;
        return rocks.Push(p, 0.0001).Length;
    }
}
