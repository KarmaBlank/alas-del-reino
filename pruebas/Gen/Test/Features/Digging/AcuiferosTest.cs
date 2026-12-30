// Traducido de test/features/digging/acuiferos_test.dart.
#nullable disable
namespace Worldloom.Test.Features.Digging;

public static partial class AcuiferosTestLib
{

    /// <summary>
    /// Los acuíferos (`cuevas_v2.md` §8): un nivel por celda de 64 u, diques
    /// entre celdas de nivel distinto y la superficie de los lagos.
    /// </summary>
    public static void MainOf()
    {
        var config = new PlanetConfig(seed: 42L);
        double sea = config.Radius;
        var @field = new CaveField(42L, sea);
        Comprobar.Test(("los niveles: deterministas, ~55 % con agua, entre −40 y +25 u " + "del mar"), () =>
        {
            var other = new CaveField(42L, sea);
            long wet = 0;
            long n = 0;
            var r = new DartRandom(1L);
            for (long k = 0; k < 2000; k++)
            {
                var d = Vector3.Create(r.NextDouble() - 0.5, r.NextDouble() - 0.5, r.NextDouble() - 0.5).Normalized();
                double l = @field.WaterLevel(d.X * sea, d.Y * sea, d.Z * sea);
                Comprobar.Expect(other.WaterLevel(d.X * sea, d.Y * sea, d.Z * sea), l);
                n++;
                if (double.IsFinite(l))
                {
                    wet++;
                    Comprobar.Expect(l - sea, Comprobar.InInclusiveRange(-40L, 25L));
                }
            }
            Comprobar.Expect((double)wet / n, Comprobar.InInclusiveRange(0.45, 0.65));
        });
        Comprobar.Test(("el dique: junto al borde entre dos niveles, roca hasta el más " + "alto"), () =>
        {
            // Recorre una línea de la cara 0 y busca bordes de celda con niveles
            // distintos; a 0,5 u del borde, bajo el nivel más alto, no hay hueco.
            long borders = 0;
            long cells = D.Round((((System.Math.PI / 2L) * sea) / CaveField.AquiferCell));
            for (long i = (D.DivInt(cells, 2)) - 20; i < (D.DivInt(cells, 2)) + 20; i++)
            {
                double v = 0.1;
                double uB = (-1L) + ((double)(2 * i) / cells);
                // borde entre la celda i−1 y la i
                double du = 0.5 / ((System.Math.PI / 4L) * sea);
                // 0,5 u en coordenadas de cara
                var dA = VoxelGrid.Direction(0L, uB - du, v);
                var dB = VoxelGrid.Direction(0L, uB + du, v);
                double lA = @field.WaterLevel(dA.X * sea, dA.Y * sea, dA.Z * sea);
                double lB = @field.WaterLevel(dB.X * sea, dB.Y * sea, dB.Z * sea);
                if (lA == lB)
                {
                    continue;
                }
                borders++;
                double top = System.Math.Max(lA, lB);
                foreach (var d in DartList<Vector3>.Of(new Vector3[] { dA, dB }))
                {
                    for (double r = top - 30L; r < top; r += 1.0)
                    {
                        // Suelo alto: la máscara deja cuevas en toda esa hondura.
                        double ground = top + 40L;
                        Comprobar.Expect(@field.Air(d.X * r, d.Y * r, d.Z * r, ground), Comprobar.LessThanOrEqualTo(0L), reason: $"borde {i} a {D.ToStringAsFixed((r - sea), 1L)} u");
                    }
                }
            }
            Comprobar.Expect(borders, Comprobar.GreaterThan(5L));
        });
        Comprobar.Test(("el lecho: bajo el nivel hay roca, nunca un hueco con agua en el " + "techo"), () =>
        {
            var r = new DartRandom(7L);
            long lakes = 0;
            long open = 0;
            for (long k = 0; k < 4000; k++)
            {
                var d = Vector3.Create(r.NextDouble() - 0.5, r.NextDouble() - 0.5, r.NextDouble() - 0.5).Normalized();
                double l = @field.WaterLevel(d.X * sea, d.Y * sea, d.Z * sea);
                if (!double.IsFinite(l))
                {
                    continue;
                }
                lakes++;
                double air(double q)
                {
                    return @field.Air(d.X * q, d.Y * q, d.Z * q, l + 40L);
                }
                const double top = 0.35;
                const double end = 2.35;
                for (double h = top + 0.05; h < end; h += 0.1)
                {
                    Comprobar.Expect(air(l - h), Comprobar.LessThan(0L), reason: $"a {D.ToStringAsFixed(h, 2L)} u");
                }
                // Más abajo la cueva sigue.
                if (air(l - end - 3L) > 0L)
                {
                    open++;
                }
            }
            Comprobar.Expect(lakes, Comprobar.GreaterThan(1000L));
            Comprobar.Expect(open, Comprobar.GreaterThan(20L));
        });
        Comprobar.Test(("la superficie de un lago: horizontal al nivel, sobre hueco, y " + "cada sección pone la suya"), () =>
        {
            var @base = DigBase.Of(config);
            long found = 0;
            // Secciones de tierra alta de la cara 0 hasta encontrar varias con
            // lago.
            for (long a = 0; a < 400 && found < 4; a++)
            {
                double u = (-0.6) + (D.Mod(a, 20)) * 0.06;
                double v = (-0.6) + (D.DivInt(a, 20)) * 0.06;
                var d = VoxelGrid.Direction(0L, u, v);
                double g = @base.RadiusAt(0L, u, v);
                if (g < sea + 30L)
                {
                    continue;
                }
                double l = @field.WaterLevel(d.X * sea, d.Y * sea, d.Z * sea);
                if ((!double.IsFinite(l)) || l > g - CaveField.AquiferDry)
                {
                    continue;
                }
                long k = VoxelGrid.ChunkAtUv(0L, u, v);
                long s = VoxelGrid.SectionOfLayer(VoxelGrid.LayerAt(sea, l));
                var m = DigChunkMesherLib.BuildDigSection(@base, @field, VoxelGrid.SectionKey(k, s), new DartList<DigOp>(), 15L);
                var w = m.Water;
                if (w is null)
                {
                    continue;
                }
                found++;
                Comprobar.Expect(D.Mod(w.Indices.Length, 6), 0L);
                long onAir = 0;
                for (long i = 0; i < w.Positions.Length; i += 3L)
                {
                    var p = Vector3.Create((double)w.Positions[i], (double)w.Positions[i + 1], (double)w.Positions[i + 2]) + w.Origin;
                    // A la altura del nivel de su celda.
                    double lv = @field.WaterLevel(p.X, p.Y, p.Z);
                    Comprobar.Expect(System.Math.Abs((p.Length - lv)), Comprobar.LessThan(1e-3));
                    var pu = p.Normalized();
                    (long Face, double U, double V) f = VoxelGrid.FaceUv(pu);
                    double gg = @base.RadiusAt(f.Face, f.U, f.V);
                    if (@field.Air(p.X, p.Y, p.Z, gg) > 0L)
                    {
                        onAir++;
                    }
                }
                Comprobar.Expect(onAir, Comprobar.GreaterThan(0L));
                // Determinista.
                var again = DigChunkMesherLib.BuildDigSection(@base, @field, VoxelGrid.SectionKey(k, s), new DartList<DigOp>(), 15L);
                Comprobar.Expect(again.Water.Positions, w.Positions);
            }
            Comprobar.Expect(found, Comprobar.GreaterThan(0L));
        });
    }
}
