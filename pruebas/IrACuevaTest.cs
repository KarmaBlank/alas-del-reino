#nullable disable
namespace Worldloom.Test.Features.Digging;

/// <summary>«Ir a… Boca de cueva» deja delante de una cueva de verdad, mirando hacia adentro (`herramientas_dev.md` §5).</summary>
public static class IrACuevaTestLib
{
    public static void MainOf()
    {
        foreach (var seed in System.Environment.GetEnvironmentVariable("WL_SEMILLA") is { } own ? new[] { long.Parse(own) } : new[] { 42L, 7L, 1234L }) Comprobar.Test($"parado frente a la boca se ve hacia adentro (terreno 5, semilla {seed})", () =>
        {
            var config = MassifPlace.Put(new PlanetConfig(seed: seed, terrain: 5)); config = config.WithAtlas(AtlasBuilder.Build(config));
            var b = DigBase.Of(config); var f = CaveV3SwitchLib.CaveFieldOf(config, b); double sea = config.Radius;
            double Ground(Vector3 d) { var q = VoxelGrid.FaceUv(d); return b.RadiusAt(q.Face, q.U, q.V); }
            Vector3 path0(Grotto g) => g.Mouth;
            double Dens(Vector3 p) => DigOps.DensityWith(Ground(p.Normalized()), p.X, p.Y, p.Z, new DartList<DigOp>(), caves: f);
            var photo = System.Environment.GetEnvironmentVariable("WL_BOCAS"); FotoMalla foto = null;
            var r = new DartRandom(3L); var seen = new System.Collections.Generic.HashSet<Vector3>(); int crags = 0; var bad = new System.Collections.Generic.List<string>();
            for (int k = 0; k < 9000 && seen.Count < 14; k++)
            {
                var d = Vector3.Create(r.NextDouble() - 0.5, r.NextDouble() - 0.5, r.NextDouble() - 0.5).Normalized() * sea;
                foreach (var s in f.EntrancesNear(d.X, d.Y, d.Z, 60.0))
                {
                    if (Ground(s.Normalized()) < sea + CaveField.EntranceGround || seen.Contains(s) || f.GrottoOf(s) is not { } g) continue;
                    seen.Add(s);
                    var (at, look) = CaveVisit.Mouth(g, Ground);
                    var eye = at + at.Normalized() * 0.45;
                    var natural = new DartList<DigOp>();
                    foreach (var region in DigCaves.RegionsNear(at, 30))
                        if (DigCaves.CaveOf(seed, region, d => { var q = VoxelGrid.FaceUv(d); var w = b.At(q.Face, q.U, q.V); return w.Wet ? sea : w.Radius; }, sea, @field: f) is { } c) natural.AddAll(c.Ops);
                    var here = natural.Where((DigOp o) => o.Center.DistanceTo(at) < 40).ToList();
                    double All(Vector3 p) => DigOps.DensityWith(Ground(p.Normalized()), p.X, p.Y, p.Z, here, caves: f);
                    if (here.Any((DigOp o) => o.Crag is not null)) crags++;
                    // De pie, en un abanico de rayos: cuántos llegan a un lugar bajo techo.
                    var up = at.Normalized(); var ahead = (path0(g) - at); ahead = (ahead - up * ahead.Dot(up)).Normalized(); var side = up.Cross(ahead); int dark = 0;
                    for (int i = -6; i <= 6; i++) for (int j = -4; j <= 8; j++)
                    {
                        var dir = ((look - eye).Normalized() + side * (i * 0.05) + up * ((j - 2) * 0.05)).Normalized();
                        for (double t = 1; t < 11; t += 0.25)
                        {
                            var p = eye + dir * t; if (All(p) >= 0) break;
                            bool roof = false; for (double q = 0.3; q < 4 && !roof; q += 0.3) roof = All(p + up * q) > 0;
                            if (roof) { dark++; break; }
                        }
                    }
                    if (dark < 25) bad.Add($"{seen.Count} se ve poco: {dark} de 169");
                    // Y se entra caminando: piso sin escalones y lugar para la cabeza, hasta donde ya es cueva.
                    double foot = at.Length; var way = f.PathOf(g);
                    for (double t = -6.9; t < 14; t += 0.2)
                    {
                        // Por el eje de la garganta.
                        Vector3 axis = path0(g) + ahead * t;
                        for (int i = 1; i < way.Length; i++) { double x0 = (way[i - 1] - g.Mouth).Dot(ahead), x1 = (way[i] - g.Mouth).Dot(ahead); if (t >= x0 && t <= x1) { axis = way[i - 1] + (way[i] - way[i - 1]) * ((t - x0) / System.Math.Max(1e-6, x1 - x0)); break; } }
                        var d2 = axis.Normalized(); double rr = foot + 0.45; while (rr > foot - 1 && All(d2 * rr) < 0) rr -= 0.05;
                        if (rr > foot + 0.42 || All(d2 * (rr + 0.7)) >= 0) { bad.Add($"{seen.Count} no se entra a {t:0.0} u (escalón {rr - foot:0.00}, techo a {System.Linq.Enumerable.FirstOrDefault(System.Linq.Enumerable.Range(1, 60), q => All(d2 * (rr + 0.1 + q * 0.1)) >= 0) * 0.1:0.0})"); break; }
                        foot = rr;
                    }
                    // Ninguna roca ni árbol delante (`worldgen.md` §22.7).
                    var open = CaveSurfaceOpeningsLib.CaveOpeningsOf(config);
                    for (double t = 1; t < 5; t += 1) if (!open.Blocks(at + (path0(g) - at) * (t / 7), 0.5)) bad.Add("la llegada no queda libre");
                    if (photo is not null && seen.Count <= 6)
                    {
                        var ops = new DigOps(sea); ops.SetNatural(natural);
                        var chunks = new System.Collections.Generic.HashSet<long>();
                        for (double x = -8; x < 12; x += 1.5) for (double y = -8; y < 8; y += 1.5) { var q = VoxelGrid.FaceUv((path0(g) + ahead * x + side * y).Normalized()); chunks.Add(VoxelGrid.ChunkAtUv(q.Face, q.U, q.V)); }
                        var meshes = new System.Collections.Generic.List<DigChunkMesh>();
                        foreach (var key in chunks) meshes.Add(DigChunkMesherLib.BuildDigChunk(b, key, ops.OpsFor(key), 15L, cave: true, field: f));
                        foto ??= new FotoMalla(6, up, ahead, side);
                        foto.Mira(up, ahead, side);
                        foto.Toma(seen.Count - 1, meshes, eye - ahead * 1, look);
                    }
                    var (inside, _) = CaveVisit.Cavern(g, p => Dens(p));
                    if (inside is null || Dens(inside + inside.Normalized() * 0.5) >= 0 || Dens(inside - inside.Normalized() * 0.3) < 0) bad.Add("caverna sin piso");
                }
            }
            if (photo is not null) foto.Guardar(photo);
            if (System.Environment.GetEnvironmentVariable("WL_INFORME") is { } file) System.IO.File.AppendAllText(file, $"{seed}: {seen.Count} cuevas, {crags} con peñasco; mal: {string.Join("; ", bad)}\n");
            Comprobar.Expect(seen.Count > 10 && bad.Count * 10 <= seen.Count, true, reason: $"{seen.Count} cuevas; mal: {string.Join("; ", bad)}");
        });
    }
}
