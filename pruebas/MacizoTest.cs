#nullable disable
namespace Worldloom.Test.Features.Planet;

using Worldloom.Features.Planet.Domain;

/// <summary>Las montañas grandes, los surcos y el terreno de cada mundo (`worldgen.md` §22).</summary>
public static class MacizoTestLib
{
    public static void MainOf()
    {
        var config = new PlanetConfig(seed: 42L, terrain: 2);
        var put = MassifPlace.Put(config);
        var m = put.Massifs[0];
        Comprobar.Test("sale siempre en el mismo sitio y con la misma forma", () =>
        {
            var again = MassifPlace.Put(new PlanetConfig(seed: 42L, terrain: 2)).Massifs[0];
            Comprobar.Expect(again.X, m.X);
            for (int i = 0; i < 400; i++)
            {
                m.Plane(i * 5 - 1000, i * 3 - 600, out var a); again.Plane(i * 5 - 1000, i * 3 - 600, out var b);
                Comprobar.Expect(a.Height, b.Height);
            }
        });
        Comprobar.Test("lejos de ella el suelo es el de siempre", () =>
        {
            var old = new TerrainSampler(config); var now = new TerrainSampler(put); int far = 0;
            for (int i = 0; i < 2000; i++)
            {
                double t = i * 2.399963, y = 1 - 2 * (i + 0.5) / 2000, r = System.Math.Sqrt(1 - y * y);
                double x = r * System.Math.Cos(t), z = r * System.Math.Sin(t);
                if (System.Array.Exists(put.Massifs, o => o.Sample(x, y, z, out _))) continue;
                far++;
                var p = old.Sample(x, y, z); var q = now.Sample(x, y, z);
                Comprobar.Expect(q.Elevation * put.MaxElevation, Comprobar.CloseTo(p.Elevation * config.MaxElevation, 1e-6));
                Comprobar.Expect(q.Color.R, p.Color.R); Comprobar.Expect(q.Biome, p.Biome);
            }
            Comprobar.Expect(far > 1850, true);
        });
        Comprobar.Test("hay de 2 a 4 por mundo, separadas, y la primera cerca del inicio", () =>
        {
            foreach (long seed in new long[] { 1, 7, 42, 99, 2026, 31337, 918273, 55501 })
            {
                var all = MassifPlace.Put(new PlanetConfig(seed: seed, terrain: 2)).Massifs;
                Comprobar.Expect(all.Length >= 2 && all.Length <= 4, true, reason: $"semilla {seed}: {all.Length}");
                var from = TerrainSampler.StartDirection;
                double near = double.MaxValue; foreach (var o in all) near = System.Math.Min(near, System.Math.Acos(o.X * from.X + o.Y * from.Y + o.Z * from.Z) * 12500);
                Comprobar.Expect(near > 2000 && near < 9000, true, reason: $"semilla {seed}: a {near:0} u");
            }
        });
        Comprobar.Test("un mundo de antes sigue con su terreno, y uno nuevo sale con el nuevo", () =>
        {
            var old = Worldloom.Features.Worlds.Domain.WorldEntry.FromJson(D.JsonDecode("{\"id\":\"a\",\"nombre\":\"Viejo\",\"semilla\":42}"));
            Comprobar.Expect(old.Terrain, 1L);
            var list = Worldloom.Features.Worlds.Domain.WorldList.Initial();
            var made = list.Create("Nuevo", 42);
            Comprobar.Expect(made.Terrain, PlanetConfig.LatestTerrain);
            Comprobar.Expect(Worldloom.Features.Worlds.Domain.WorldEntry.FromJson(D.JsonDecode(D.JsonEncode(made.ToJson()))).Terrain, PlanetConfig.LatestTerrain);
            Comprobar.Expect(list.Worlds[0].Terrain, 1L);
            Comprobar.Expect(MassifPlace.Put(new PlanetConfig(seed: 42)).Massifs is null, true);
        });
        Comprobar.Test("se baja caminando por la espiral de una hoya, y el fondo es parejo", () =>
        {
            const double r = 32, rim = 60, floor = 8;
            double last = rim;
            for (double a = 31; a <= 329; a += 1)
            {
                double way = a * System.Math.PI / 180, d = Sinkhole.Edge(r, 1, way) * 0.78, h = Sinkhole.Shape(rim, floor, r, 1, d, way);
                Comprobar.Expect(h <= last + 1e-9 && last - h < 0.6 * d * System.Math.PI / 180, true, reason: $"a {a}°: de {last:0.0} a {h:0.0}");
                last = h;
            }
            Comprobar.Expect(last < floor + 1, true);
            Comprobar.Expect(Sinkhole.Shape(rim, floor, r, 1, 5, 2), floor);
            Comprobar.Expect(Sinkhole.Shape(rim, floor, r, 1, r * 1.2, 2), rim);
        });
        Comprobar.Test("cada mundo tiene sus hoyas, una cerca del inicio, con el agua en su sitio", () =>
        {
            foreach (long seed in new long[] { 42, 7, 2026, 918273, 55501, 31337 })
            {
                var cfg = MassifPlace.Put(new PlanetConfig(seed: seed, terrain: 2)); var at = AtlasBuilder.Assemble(cfg, new DartList<CellProposal>()); double first = double.MaxValue; int some = 0;
                for (long i = 0; i < at.Landmarks.Length; i++) if (at.Landmarks[i].Kind == LandmarkKind.Sinkhole && ++some > 0) first = System.Math.Min(first, System.Math.Acos(at.Landmarks[i].Direction.Dot(TerrainSampler.StartDirection)) * 12500);
                Comprobar.Expect(some >= 4, true, reason: $"semilla {seed}: {some} hoyas");
                Comprobar.Expect(first < 9000 || seed == 918273, true, reason: $"semilla {seed}: la primera a {first:0} u");
            }
            var atlas = AtlasBuilder.Assemble(put, new DartList<CellProposal>());
            var bare = new TerrainSampler(put.WithAtlas(atlas)); int n = 0; double near = double.MaxValue;
            for (long i = 0; i < atlas.Landmarks.Length; i++)
            {
                var l = atlas.Landmarks[i];
                if (l.Kind != LandmarkKind.Sinkhole) continue;
                n++; near = System.Math.Min(near, System.Math.Acos(l.Direction.Dot(TerrainSampler.StartDirection)) * 12500);
                double mid = bare.Elevation(l.X, l.Y, l.Z) * put.MaxElevation;
                Comprobar.Expect(mid < l.B - 1.5 && mid > 0.3, true, reason: $"fondo {mid:0.0} con el piso a {l.B:0.0}");
                Comprobar.Expect(bare.LakeLevel(l.X, l.Y, l.Z), Comprobar.CloseTo(l.B - 0.8, 1e-6));
            }
            Comprobar.Expect(n >= 6, true, reason: $"{n} hoyas");
            Comprobar.Expect(near < 4600, true, reason: $"la más cercana a {near:0} u");
        });
        Comprobar.Test("a pie se sube a la cumbre y se baja al fondo de una hoya", () =>
        {
            var full = put.WithAtlas(AtlasBuilder.Assemble(put, new DartList<CellProposal>()));
            var world = new PlanetFlightWorld(new TerrainSampler(full));
            // Camina de punto en punto; devuelve cuántos alcanzó y dónde quedó.
            (int Reached, Vector3 At) Walk(Vector3[] way, double seconds)
            {
                var p = new FlightPhysics(world: world, canFly: false); int next = 1;
                var st = new FlightState(position: way[0] * (world.SurfaceRadius(way[0]) + p.Tuning.GroundOffset), forward: (way[1] - way[0]).Normalized()); st.Mode = MotionMode.Grounded;
                for (int k = 0; k < seconds * 120 && next < way.Length; k++)
                {
                    var up = st.Position.Normalized(); var to = way[next] - up;
                    if (to.Length * 12500 < 1.2) { next++; continue; }
                    p.Step(st, new FlightInput(walk: (to - up * to.Dot(up)).Normalized()), 1 / 120.0);
                }
                return (next, st.Position);
            }
            double high = 0; Vector3 top = null;
            for (double u = -500; u < 500; u += 8) for (double v = -500; v < 500; v += 8) { m.Plane(u, v, out var q); if (q.Height > high) { var d = m.Direction(u, v); (high, top) = (q.Height, Vector3.Create(d.X, d.Y, d.Z)); } }
            var foot = m.Direction(-1000, 300);
            Comprobar.Expect(Walk([Vector3.Create(foot.X, foot.Y, foot.Z), top], 1200).Reached, 2, reason: "no llega a la cumbre");
            Landmark hoya = null;
            for (long i = 0; i < full.Atlas.Landmarks.Length; i++) if (full.Atlas.Landmarks[i].Kind == LandmarkKind.Sinkhole) { hoya = full.Atlas.Landmarks[i]; break; }
            var (e1, e2) = AtlasBuilder._basis(hoya.Direction);
            var spiral = new Vector3[101];
            for (int k = 0; k <= 100; k++)
            {
                double a = (31 + 2.98 * k) * System.Math.PI / 180, d = Sinkhole.Edge(hoya.A, hoya.C, a) * 0.78;
                spiral[k] = (hoya.Direction + (e1 * System.Math.Cos(hoya.D_ + a) + e2 * System.Math.Sin(hoya.D_ + a)) * (d / 12500)).Normalized();
            }
            var down = Walk(spiral, 300);
            Comprobar.Expect(down.Reached, 101, reason: "no llega abajo");
            Comprobar.Expect(down.At.Length - 12500, Comprobar.LessThan(hoya.B + 4), reason: "no llega al fondo");
            System.Array.Reverse(spiral);
            Comprobar.Expect(Walk(spiral, 400).Reached, 101, reason: "no vuelve a subir");
        });
        Comprobar.Test("no tiene saltos, y la pendiente que dice es la que hay", () =>
        {
            double worst = 0, off = 0; int n = 0;
            for (double u = -1340; u < 1340; u += 7.3) for (double v = -1340; v < 1340; v += 31.7)
            {
                m.Plane(u, v, out var a); m.Plane(u + 0.05, v, out var b);
                worst = System.Math.Max(worst, System.Math.Abs(b.Height - a.Height));
                if (a.Column == 0 && b.Column == 0 && a.Height > 20) { off += System.Math.Abs((b.Height - a.Height) / 0.05 - a.SlopeU); n++; }
            }
            Comprobar.Expect(worst < 2.0, true, reason: $"salto de {worst:0.00} u en 5 cm");
            Comprobar.Expect(off / n < 0.25, true, reason: $"la pendiente se equivoca {off / n:0.00} de media");
        });
        Comprobar.Test("cabe bajo el techo de los parches", () =>
        {
            double top = 0;
            foreach (long seed in new long[] { 1, 7, 42, 99, 2026, 31337 })
            {
                var x = new Massif(seed, 12500, 0, 0, 1);
                for (double u = -1300; u < 1300; u += 9) for (double v = -1300; v < 1300; v += 9) { x.Plane(u, v, out var a); top = System.Math.Max(top, a.Height); }
            }
            Comprobar.Expect(top < Massif.Top - 30, true, reason: $"llega a {top:0}");
        });
    }
}
