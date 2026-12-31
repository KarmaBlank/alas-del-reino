#nullable disable
namespace Worldloom.Test;

/// <summary>
/// `--cuevas archivo.ppm [semilla]`: cortes verticales y plantas del campo de
/// cuevas con el terreno de verdad (`cuevas_v2.md` §15), sin abrir el juego.
/// Azul: cielo; gris: roca; claro: cueva; naranja: sitio de una entrada.
/// </summary>
public static class RevisionCuevas
{
    public static int Correr(string[] a)
    {
        long seed = a.Length > 2 ? long.Parse(a[2]) : 42;
        var config = new PlanetConfig(seed: seed);
        var b = DigBase.Shared(config);
        double Ground(Vector3 d) { var f = VoxelGrid.FaceUv(d); var g = b.At(f.Face, f.U, f.V); return g.Wet ? config.Radius : g.Radius; }
        // Las entradas en tierra alta más cercanas a unos puntos al azar.
        var field = CaveV3SwitchLib.CaveFieldOf(config, b);
        var rnd = new DartRandom(3);
        var sites = new System.Collections.Generic.List<Vector3>();
        for (int tries = 0; sites.Count < 5 && tries < 20000; tries++)
        {
            var d = Vector3.Create(rnd.NextDouble() - 0.5, rnd.NextDouble() - 0.5, rnd.NextDouble() - 0.5).Normalized() * config.Radius;
            foreach (var s in field.EntrancesNear(d.X, d.Y, d.Z, 80))
            {
                if (field.GrottoOf(s) is null) continue;
                sites.Add(s); break;
            }
        }
        const int W = 560, H = 230; const double U = 0.5;
        var img = new byte[W * 2 * H * sites.Count * 3];
        System.Threading.Tasks.Parallel.For(0, sites.Count, k =>
        {
            var fb = DigBase.Shared(config); var f = CaveV3SwitchLib.CaveFieldOf(config, fb);
            double Gr(Vector3 d) { var q = VoxelGrid.FaceUv(d); var g = fb.At(q.Face, q.U, q.V); return g.Wet ? config.Radius : g.Radius; }
            var up = sites[k].Normalized(); double g0 = Gr(up); var gr = f.GrottoOf(sites[k]);
            // El corte sigue la línea de la boca a la caverna.
            var e = gr.Cavern - (up * gr.Cavern.Dot(up)); double far = e.Length; e = e.Normalized(); var n = up.Cross(e);
            lock (sites) System.Console.WriteLine($"{k}: caverna a {far:0} u, {gr.Length * 2:0} x {gr.Width * 2:0} x {gr.Height:0} u, hondo {g0 - gr.Cavern.Length:0}");
            void Put(int x, int y, int r, int gg, int bb) { var o = ((k * H + y) * W * 2 + x) * 3; img[o] = (byte)r; img[o + 1] = (byte)gg; img[o + 2] = (byte)bb; }
            for (int x = 0; x < W; x++)
            {
                var d = (up + e * ((x - W / 5) * U / g0)).Normalized(); double g = Gr(d);
                for (int y = 0; y < H; y++)
                {
                    double r = g0 + 22 - y * U;
                    if (r > g) { Put(x, y, 150, 190, 230); continue; }
                    bool air = f.Air(d.X * r, d.Y * r, d.Z * r, g) > 0;
                    int t = air ? 235 : 85; if (air && r < f.WaterLevel(d.X * r, d.Y * r, d.Z * r)) Put(x, y, 30, 150, 170); else Put(x, y, t, t, air ? 200 : 90);
                }
                Put(x, 0, 0, 0, 0);
            }
            // Planta a la altura del piso de la caverna.
            for (int x = 0; x < W; x++) for (int y = 0; y < H; y++)
            {
                var d = (up + e * ((x - W / 5) * U / g0) + n * ((y - H / 2) * U / g0)).Normalized(); double g = Gr(d), r = gr.Cavern.Length + 1.5; bool pond = f.WaterLevel(d.X * r, d.Y * r, d.Z * r) > 0;
                bool air = f.Air(d.X * r, d.Y * r, d.Z * r, g) > 0;
                bool near = (x - W / 5) * (x - W / 5) + (y - H / 2) * (y - H / 2) < 30;
                Put(W + x, y, near ? 255 : air && pond ? 30 : air ? 235 : 85, near ? 140 : air ? 235 : 85, near ? 0 : air ? 200 : 90);
            }
        });
        using var o = System.IO.File.Create(a[1]);
        o.Write(System.Text.Encoding.ASCII.GetBytes($"P6 {W * 2} {H * sites.Count} 255\n")); o.Write(img);
        return 0;
    }
}
