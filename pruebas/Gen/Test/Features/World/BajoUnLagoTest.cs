// Traducido de test/features/world/bajo_un_lago_test.dart.
#nullable disable
namespace Worldloom.Test.Features.World;

public static partial class BajoUnLagoTestLib
{

    /// <summary>
    /// Las cuevas debajo de los lagos (`water.md` §22): el agua del lago
    /// termina en su lecho.
    /// </summary>
    public static void MainOf()
    {
        var bare = new PlanetConfig(seed: 42L);
        var config = bare.WithAtlas(AtlasBuilder.Build(bare));
        var s = new TerrainSampler(config);
        var @base = new DigBase(s);
        var caves = CaveV3SwitchLib.CaveFieldOf(config, @base);
        var lakes = s.Atlas.LandmarksNear(Vector3.Create(0.0, 1.0, 0.0), 60000.0, kinds: DartSet<LandmarkKind>.Of(new LandmarkKind[] { LandmarkKind.MountainLake }));
        // Una cueva bajo un lago: la dirección, el radio de su piso y el del
        // lecho.
        (Vector3, double, double) find()
        {
            var rnd = new DartRandom(3L);
            foreach (var l in lakes)
            {
                var c = Vector3.Create(l.X, l.Y, l.Z);
                var a = c.Cross(Vector3.Create(0.3, 0.2, 0.9)).Normalized();
                var b = c.Cross(a);
                for (long k = 0; k < 40; k++)
                {
                    double an = rnd.NextDouble() * 2L * System.Math.PI;
                    double r = (l.Radius * System.Math.Sqrt(rnd.NextDouble())) / config.Radius;
                    var d = (c + (a * (System.Math.Cos(an) * r)) + (b * (System.Math.Sin(an) * r))).Normalized();
                    (long Face, double U, double V) uv = VoxelGrid.FaceUv(d);
                    (Biome Biome, LinearColor Color, double Radius, bool Wet) g = @base.At(uv.Face, uv.U, uv.V);
                    if (!g.Wet)
                    {
                        continue;
                    }
                    double at(double h)
                    {
                        var p = d * (g.Radius - h);
                        return caves.Density(p.X, p.Y, p.Z, g.Radius);
                    }
                    for (double h = 15.0; h < 70L; h += 0.5)
                    {
                        if (at(h) >= (-0.5))
                        {
                            continue;
                        }
                        while (at(h) < 0L)
                        {
                            h += 0.1;
                        }
                        return (d, g.Radius - h, g.Radius);
                    }
                }
            }
            throw new DartStateError("sin cueva bajo un lago");
        }
        Comprobar.Test("en una cueva bajo un lago se camina: ni nada ni sube al lago", () =>
        {
            var (d, feet, bed) = find();
            var w = new PlanetFlightWorld(s);
            w.VoxelGround = (Vector3 _1) => feet;
            Comprobar.Expect(w.IsWater(d), Comprobar.IsTrue, reason: "arriba hay un lago");
            w.UnderBed = (Vector3 x) => feet < bed - 1L;
            var p = new FlightPhysics(world: w, canFly: false);
            var st = new FlightState(position: d * (feet + p.Tuning.GroundOffset), forward: d.Cross(Vector3.Create(0.1, 0.9, 0.3)).Normalized());
            st.Mode = MotionMode.Grounded;
            for (long k = 0; k < 240; k++)
            {
                p.Step(st, new FlightInput(), (double)1L / 120L);
            }
            Comprobar.Expect(st.Position.Length - feet, Comprobar.CloseTo(p.Tuning.GroundOffset, 0.05));
            Comprobar.Expect(st.InWater, Comprobar.IsFalse);
            // Desde el lago, sigue siendo agua.
            w.UnderBed = (Vector3 _1) => false;
            Comprobar.Expect(w.SurfaceRadius(d), Comprobar.GreaterThan(bed));
        });
        Comprobar.Test("un hueco hondo junto al lago queda seco; el de la orilla se llena", () =>
        {
            var terrain = new PlanetLiquidTerrain(s, (long _1) => null);
            var l = ((Landmark)(object)lakes.First);
            var c = Vector3.Create(l.X, l.Y, l.Z);
            var a = c.Cross(Vector3.Create(0.3, 0.2, 0.9)).Normalized();
            long? dry = default;
            long? wet = default;
            for (double r = 0.0; r < l.Radius * 1.3; r += 0.07)
            {
                long col = VoxelGrid.ColumnAt((c + (a * (r / config.Radius))).Normalized());
                if (terrain.SourceTop(col) is not null)
                {
                    wet = col;
                }
                else if (wet is not null)
                {
                    dry = col;
                    break;
                }
            }
            long fill(long layer)
            {
                long cell = VoxelGrid.CellKey(dry.Value, layer);
                var t = new PlanetLiquidTerrain(s, (long x) => (x == cell) ? (DigMaterial)(DigMaterial.Air) : (DigMaterial)(null));
                var sim = new LiquidSim(t);
                sim.Wake(cell);
                for (long k = 0; k < 20; k++)
                {
                    t.BeginFrame();
                    sim.RunTicks(1L);
                }
                return sim.StoredAt(cell);
            }
            Comprobar.Expect(fill(terrain.NaturalTop(dry.Value) - 200), 0L);
            Comprobar.Expect(fill(terrain.SourceTop(wet.Value).Value), LiquidSim.Full);
        });
    }
}
