#nullable disable
namespace Worldloom.Test;

/// <summary>Ningún titán atraviesa una montaña (`colosales.md` §12.3.1; dueño, 2027-01-01).</summary>
public static class TitanMontanaTestLib
{
    /// <summary>
    /// Lo que le queda libre a la malla de verdad sobre el suelo (uno de cada
    /// 11 vértices): [body] deja afuera patas y pies.
    /// </summary>
    static double Clear(SkinnedArrays m, double[] rest, ColossusWalker w, double scale, System.Func<Vector3, double> ground, bool body = false, double sea = 0)
    {
        double low = 1e9; var f = w.Frames;
        for (long i = 0; i < m.VertexCount; i += 11)
        {
            long j = m._j[i]; if (body && j > 3) continue;
            long o = j * 12;
            double px = m._p[i * 3], py = m._p[i * 3 + 1], pz = m._p[i * 3 + 2];
            // Al marco de reposo de su articulación y de ahí al mundo.
            double dx = px - rest[o], dy = py - rest[o + 1], dz = pz - rest[o + 2];
            double q(long k, double s) { double x = rest[o + k], y = rest[o + k + 1], z = rest[o + k + 2]; return (dx * x + dy * y + dz * z) / (x * x + y * y + z * z); }
            double u = q(3, 1), v = q(6, 1), t = q(9, 1);
            var p = Vector3.Create(f[o] + u * f[o + 3] + v * f[o + 6] + t * f[o + 9], f[o + 1] + u * f[o + 4] + v * f[o + 7] + t * f[o + 10], f[o + 2] + u * f[o + 5] + v * f[o + 8] + t * f[o + 11]);
            double at = ground(p.Normalized());
            // Bajo el agua no se ve, y lo que arrastra por el llano es su andar: cuenta la ladera.
            if (body && at < sea + 2) continue;
            low = System.Math.Min(low, p.Length - at);
        }
        return low;
    }

    public static void MainOf()
    {
        foreach (var seed in new long[] { 1, 42 })
            Comprobar.Test($"semilla {seed}: los de tierra y de mar no meten el cuerpo en una ladera", () =>
            {
                var c = MassifPlace.Put(new PlanetConfig(seed: seed, terrain: PlanetConfig.LatestTerrain));
                var atlas = AtlasBuilder.Build(c);
                c = c.WithAtlas(atlas);
                var s = new TerrainSampler(c);
                double r = c.Radius;
                double Ground(Vector3 d) => s.Elevation(d.X, d.Y, d.Z) * c.MaxElevation + r;
                TitanForms.Active = TitanForms.Generate(seed);
                var (map, first, rest) = ColossusPlan.All(c, ProtectedZones.FromAtlas(atlas), TerrainSampler.StartDirection);
                var all = new System.Collections.Generic.List<(ColossusKind, ColossusRoute)> { (ColossusKind.Tortuga, first) };
                foreach (var o in rest) if (o.Kind.Realm != TitanRealm.Cielo) all.Add((o.Kind, o.Route));
                var report = new System.Text.StringBuilder(); int sunk = 0, all2 = 0;
                foreach (var (kind, route) in all)
                {
                    if (route is null) continue;
                    var mesh = new ColossusMesh(kind: kind, reduced: true);
                    double low = 1e9; int bad = 0, n = 0;
                    for (double at = 0; at < route.Length; at += 60)
                    {
                        var w = kind.Realm == TitanRealm.Tierra ? new ColossusWalker(route, Ground, start: at, scale: kind.Scale, dims: kind.Dims) : new ColossusFloater(route, Ground, flies: false, seaRadius: r, waterY: kind.WaterY, start: at, scale: kind.Scale, dims: kind.Dims);
                        double free = Clear(mesh.Arrays, mesh.Rest, w, kind.Scale, Ground, true, r);
                        n++; if (free < -25) bad++; low = System.Math.Min(low, free);
                    }
                    report.Append($"{kind.Form.Archetype.EnumName}: peor {low:0}, hundido {bad}/{n}; ");
                    sunk += bad; all2 += n;
                }
                // Antes, 1 de cada 4 (y 1 de cada 2 los de mar).
                D.Print($"semilla {seed}: hundidos {sunk} de {all2}");
                Comprobar.Expect(sunk / (double)all2, Comprobar.LessThan(0.015), reason: report.ToString());
            });
        foreach (var seed in new long[] { 1, 42 })
            Comprobar.Test($"semilla {seed}: los del cielo pasan por encima de las cordilleras, con aletas y cola", () =>
            {
                var c = MassifPlace.Put(new PlanetConfig(seed: seed, terrain: PlanetConfig.LatestTerrain));
                c = c.WithAtlas(AtlasBuilder.Build(c));
                var s = new TerrainSampler(c);
                double r = c.Radius;
                double Ground(Vector3 d) => s.Elevation(d.X, d.Y, d.Z) * c.MaxElevation + r;
                TitanForms.Active = TitanForms.Generate(seed);
                var kind = ColossusKind.Of(TitanRealm.Cielo)[0];
                var mesh = new ColossusMesh(kind: kind, reduced: true);
                // Parte junto a lo más alto del mundo, a propósito.
                Vector3 peak = null; double best = 0;
                for (int i = 0; i < 60000; i++)
                {
                    double z = 1 - 2 * (i + 0.5) / 60000, a = i * 2.399963, q = System.Math.Sqrt(1 - z * z);
                    var d = Vector3.Create(q * System.Math.Cos(a), z, q * System.Math.Sin(a));
                    double h = Ground(d); if (h > best) { best = h; peak = d; }
                }
                var report = new System.Text.StringBuilder($"{kind.Form.Archetype.EnumName} cumbre {best - r:0}: ");
                for (int go = 0; go < 4; go++)
                {
                    var t = peak.Cross(Vector3.Create(0.3, 1.0, 0.1)).Normalized(); var b = peak.Cross(t);
                    double an = go * 1.3; var away = t * System.Math.Cos(an) + b * System.Math.Sin(an);
                    Vector3 Far(double u) => (peak + away * (u / r)).Normalized();
                    var w = new ColossusFloater(ColossusPlan.SkyLine(Far(-3500), Far(go == 3 ? 400 : 3500), r), Ground, flies: true, seaRadius: r, scale: kind.Scale, speed: ColossusPlan.Speed * kind.Form.SpeedScale, dims: kind.Dims, flyHeight: kind.Form.FlyHeight ?? ColossusFloater.SkyHeight);
                    double low = 1e9, fast = 0, before = w.Center.Length, high = 0; int legs = 0;
                    for (long i = 0; i < 2 * 3600 * 5; i++)
                    {
                        for (int k = 0; k < 6; k++) w.Update(1 / 30.0);
                        double now = w.Center.Length; fast = System.Math.Max(fast, System.Math.Abs(now - before) * 5); before = now; high = System.Math.Max(high, now - r);
                        if (w.AtEnd) { if (++legs > 2) break; w.Follow(ColossusPlan.SkyNext(w.Direction, seed, go * 10 + legs, r, Ground)); }
                        if (i % 75 == 0) low = System.Math.Min(low, Clear(mesh.Arrays, mesh.Rest, w, kind.Scale, Ground));
                    }
                    report.Append($"[{go}] libre {low:0}, sube a {fast:0.0} u/s, hasta {high:0}, tramos {legs}; ");
                    Comprobar.Expect(low, Comprobar.GreaterThan(15.0), reason: report.ToString());
                    Comprobar.Expect(fast, Comprobar.LessThan(7.0), reason: report.ToString());
                }
                D.Print(report.ToString());
            });
    }
}
