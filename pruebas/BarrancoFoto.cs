#nullable disable
using V = System.Numerics.Vector3;
namespace Worldloom.Test.Features.Digging;

/// <summary>Los barrancos (`cuevas_v2.md` §4.2). Con `WL_BARRANCO=archivo.ppm` los dibuja sin abrir el juego.</summary>
public static class BarrancoTestLib
{
    public static void MainOf()
    {
        var config = new PlanetConfig(seed: 42L); double sea = config.Radius; var b = DigBase.Of(config);
        double Ground(Vector3 d) { var q = VoxelGrid.FaceUv(d); return b.RadiusAt(q.Face, q.U, q.V); }
        DigCave cave = null;
        for (long a = 0; a < 24 && cave is null; a++) for (long j = 0; j < 24 && cave is null; j++)
            if (DigCaves.CaveOf(config.Seed, (0, a, j), Ground, sea) is { } c && c.Ravines.IsNotEmpty && c.Ravines.First.Depth > 22) cave = c;
        var rv = cave.Ravines.First;
        var ops = cave.Ops.Where((DigOp o) => o.Amount != 0).ToList();
        double Dens(Vector3 p) => DigOps.DensityWith(Ground(p.Normalized()), p.X, p.Y, p.Z, ops);

        Comprobar.Test("el barranco es un solo tajo: de punta a punta hay aire y piso", () =>
        {
            var cut = ops.Where((DigOp o) => o.Gully is not null).ToList();
            Comprobar.Expect(cut.Length, Comprobar.GreaterThan(6));
            foreach (var o in cut)
            {
                var up = o.Center.Normalized();
                // Bajo la repisa el tajo va corrido: se lo busca de lado a lado.
                var g = o.Gully.S; var (e, n) = DigCaves._axes(up);
                var side = up.Cross(e * System.Math.Cos(g.Angle) + n * System.Math.Sin(g.Angle));
                double open = 9;
                for (double x = -g.R0; x <= g.R0; x += 0.3) open = System.Math.Min(open, Dens(up * (o.Center.Length + (g.Floor0 + g.Floor1) / 2 + 1.6) + side * x));
                Comprobar.Expect(open, Comprobar.LessThan(-0.3), reason: $"{g}");
                Comprobar.Expect(Dens(up * (o.Center.Length + System.Math.Min(o.Gully.S.Floor0, o.Gully.S.Floor1) - 2.5)), Comprobar.GreaterThan(0.0));
                // Ida y vuelta por la lista que se manda.
                var back = DigOp.FromList(o.ToList());
                Comprobar.Expect(back.Gully.S, o.Gully.S);
            }
        });

        if (System.Environment.GetEnvironmentVariable("WL_BARRANCO") is not { } file) return;
        Comprobar.Test("foto", () =>
        {
            foreach (var o in cave.Ops) if (!double.IsFinite(o.Tall + o.Radius + o.Plane)) throw new System.Exception($"{o.Kind} {o.Radius} {o.Amount} {o.Plane} {o.Gully?.S}");
            var mid = (rv.From + rv.To).Normalized(); mid = mid * Ground(mid); if (!double.IsFinite(mid.X)) throw new System.Exception($"{rv}");
            var chunks = new System.Collections.Generic.HashSet<long>();
            var up = mid.Normalized(); var h = (rv.To - rv.From).Normalized(); var s = up.Cross(h).Normalized();
            for (double x = -30; x < 30; x += 2) for (double y = -14; y < 14; y += 2) { var q = VoxelGrid.FaceUv((mid + h * x + s * y).Normalized()); chunks.Add(VoxelGrid.ChunkAtUv(q.Face, q.U, q.V)); }
            var meshes = new System.Collections.Concurrent.ConcurrentBag<DigChunkMesh>();
            System.Threading.Tasks.Parallel.ForEach(chunks, new System.Threading.Tasks.ParallelOptions { MaxDegreeOfParallelism = 3 }, k => meshes.Add(DigChunkMesherLib.BuildDigChunk(DigBase.Of(config), k, ops, 15L, cave: true)));
            var foto = new FotoMalla(2, up, h, s);
            void Shot(int ox, Vector3 eye, Vector3 to) => foto.Toma(ox / 900, meshes, eye, to);
            const int W = 900;
            double wide = rv.Width / 2;
            var end = mid - h * 16 + s * (wide + 1); end = end.Normalized() * (Ground(end.Normalized()) + 1.2);
            Shot(0, end, mid + h * 8 - up * 7);
            var low = (mid - h * 9).Normalized(); double len = Ground(low); while (Dens(low * len) < 0) len -= .2; if (len == Ground(low)) len -= 10;
            Shot(W, low * (len + 1.6), (mid + h * 12) - up * 8);
            foto.Guardar(file);
        });
    }
}
