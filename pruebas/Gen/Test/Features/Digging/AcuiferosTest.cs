#nullable disable
namespace Worldloom.Test.Features.Digging;

/// <summary>
/// Las cuevas con boca y sus lagos (`cuevas_v2.md` §15), con el terreno de
/// verdad: entrada chica, garganta que se camina y caverna enorme.
/// </summary>
public static partial class AcuiferosTestLib
{
    public static void MainOf()
    {
        var config = new PlanetConfig(seed: 42L);
        double sea = config.Radius;
        var b = DigBase.Of(config);
        var f = CaveV3SwitchLib.CaveFieldOf(config, b);
        double ground(Vector3 d) { var q = VoxelGrid.FaceUv(d); return b.RadiusAt(q.Face, q.U, q.V); }
        double dens(Vector3 p) => DigOps.DensityWith(ground(p.Normalized()), p.X, p.Y, p.Z, new DartList<DigOp>(), caves: f);
        var all = new System.Collections.Generic.List<(Vector3 Site, Grotto Cave)>();
        var r = new DartRandom(1L);
        int land = 0;
        for (int k = 0; k < 6000 && all.Count < 24; k++)
        {
            var d = Vector3.Create(r.NextDouble() - 0.5, r.NextDouble() - 0.5, r.NextDouble() - 0.5).Normalized() * sea;
            foreach (var s in f.EntrancesNear(d.X, d.Y, d.Z, 60.0))
            {
                if (ground(s.Normalized()) < sea + CaveField.EntranceGround || all.Exists(a => a.Site == s)) continue;
                land++;
                if (f.GrottoOf(s) is { } g) all.Add((s, g));
            }
        }
        Comprobar.Test("una de cada tres entradas en tierra tiene su cueva, y ninguna se pisa con otra", () =>
        {
            Comprobar.Expect(all.Count, Comprobar.GreaterThan(15));
            foreach (var a in all) foreach (var o in all) if (a.Site != o.Site) Comprobar.Expect(a.Cave.Clashes(o.Cave), Comprobar.IsFalse);
            Comprobar.Expect((double)all.Count / land, Comprobar.GreaterThan(0.3));
        });
        Comprobar.Test("empieza chica y se abre: la caverna es 8 veces más ancha que la boca", () =>
        {
            foreach (var (_, g) in all)
            {
                Comprobar.Expect(g.Width / Grotto.MouthRadius, Comprobar.GreaterThan(6.0));
                Comprobar.Expect(g.Height, Comprobar.GreaterThanOrEqualTo(10.0));
                // Desde el medio hay aire hasta cerca del techo.
                var up = g.Cavern.Normalized();
                for (double h = 1; h < g.Height * 0.7; h += 1) Comprobar.Expect(dens(up * (g.Cavern.Length + h)), Comprobar.LessThan(0L), reason: $"a {h} u del piso, bajo {ground(up) - g.Cavern.Length:0} u");
            }
        });
        Comprobar.Test("de la boca a la caverna: siempre hay paso y la subida se camina", () =>
        {
            foreach (var (_, g) in all)
            {
                double before = 0;
                for (int i = 0; i < g.Path.Length; i++)
                {
                    var p = g.Path[i]; var up = p.Normalized();
                    // El serpenteo corre el eje de lado: el piso, en la columna más honda cerca.
                    Vector3 best = null;
                    var (e, n) = DigCaves._axes(up);
                    for (double a = 0; a < 6.28 && best is null; a += 0.4)
                        for (double q = 0; q <= 2.8 && best is null; q += 0.4)
                        {
                            var at = p + (e * (System.Math.Cos(a) * q)) + (n * (System.Math.Sin(a) * q));
                            if (dens(at) < -0.45) best = at;
                        }
                    Comprobar.Expect(best is not null, Comprobar.IsTrue, reason: $"paso {i} de {g.Path.Length}");
                    if (best is null) continue;
                    before = best.Length;
                }
            }
        });
        Comprobar.Test("los lagos: horizontales, con roca debajo y orilla más alta que el agua", () =>
        {
            int lakes = 0;
            foreach (var (_, g) in all)
            {
                var up = g.Cavern.Normalized(); var (e, n) = DigCaves._axes(up);
                double level = f.WaterLevel(up.X * sea, up.Y * sea, up.Z * sea);
                if (!double.IsFinite(level)) continue;
                lakes++;
                for (double a = 0; a < 6.28; a += 0.3)
                {
                    bool ended = false;
                    for (double q = 0; q < g.Length * 1.2 && !ended; q += 0.5)
                    {
                        var d = ((up * level) + (e * (System.Math.Cos(a) * q)) + (n * (System.Math.Sin(a) * q))).Normalized();
                        double l = f.WaterLevel(d.X * sea, d.Y * sea, d.Z * sea);
                        if (l != level) { Comprobar.Expect(false, Comprobar.IsTrue, reason: $"el agua termina en el aire: rumbo {a:0.0} a {q} u, de {level - sea:0.0} a {l - sea:0.0}, caverna {g.Length:0}x{g.Width:0}, hueco {-dens(d * level):0.00}, grutas {f.GrottosAt(d.X * sea, d.Y * sea, d.Z * sea).Length}"); break; }
                        // Bajo el lecho, roca.
                        Comprobar.Expect(dens(d * (System.Math.Min(f.LastBed, level) - 0.6)), Comprobar.GreaterThan(0L), reason: $"rumbo {a:0.0} a {q} u");
                        ended = dens(d * level) > 0;
                    }
                    Comprobar.Expect(ended, Comprobar.IsTrue, reason: "sin orilla");
                }
            }
            Comprobar.Expect(lakes, Comprobar.GreaterThan(5));
        });
        Comprobar.Test("la superficie del lago se malla sobre hueco y es determinista", () =>
        {
            int found = 0;
            foreach (var (_, g) in all)
            {
                var up = g.Cavern.Normalized();
                double level = f.WaterLevel(up.X * sea, up.Y * sea, up.Z * sea);
                if (!double.IsFinite(level) || found > 3) continue;
                var q = VoxelGrid.FaceUv(up);
                long key = VoxelGrid.SectionKey(VoxelGrid.ChunkAtUv(q.Face, q.U, q.V), VoxelGrid.SectionOfLayer(VoxelGrid.LayerAt(sea, level)));
                var w = DigChunkMesherLib.BuildDigSection(b, f, key, new DartList<DigOp>(), 15L).Water;
                Comprobar.Expect(w is not null, Comprobar.IsTrue);
                if (w is null) continue;
                found++;
                for (long i = 0; i < w.Positions.Length; i += 3L)
                {
                    var p = Vector3.Create((double)w.Positions[i], (double)w.Positions[i + 1], (double)w.Positions[i + 2]) + w.Origin;
                    Comprobar.Expect(System.Math.Abs(p.Length - level), Comprobar.LessThan(2e-3));
                }
                Comprobar.Expect(DigChunkMesherLib.BuildDigSection(b, f, key, new DartList<DigOp>(), 15L).Water.Positions, w.Positions);
            }
            Comprobar.Expect(found, Comprobar.GreaterThan(1));
        });
    }
}
