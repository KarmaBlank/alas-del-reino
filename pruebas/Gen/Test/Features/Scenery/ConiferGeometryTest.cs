// Traducido de test/features/scenery/conifer_geometry_test.dart.
#nullable disable
namespace Worldloom.Test.Features.Scenery;

public static partial class ConiferGeometryTestLib
{

    /// <summary>Fronda de abeto (`vegetacion_matematica.md` §3.11).</summary>
    public static void MainOf()
    {
        Comprobar.Group("fronda (§3.11)", () =>
        {
            var f = ConiferGeometryLib.BuildFrond(new FrondParams());
            Comprobar.Test("tallo de largo 1 sobre +x, la punta cae y los lados bajan (la «V»)", () =>
            {
                double maxX = 0.0;
                double minY = 0.0;
                double maxZ = 0.0;
                double minZ = 0.0;
                for (long i = 0; i < f.VertexCount; i++)
                {
                    var p = f.Position(i);
                    if (p.X > maxX)
                    {
                        maxX = p.X;
                    }
                    if (p.Y < minY)
                    {
                        minY = p.Y;
                    }
                    if (p.Z > maxZ)
                    {
                        maxZ = p.Z;
                    }
                    if (p.Z < minZ)
                    {
                        minZ = p.Z;
                    }
                }
                Comprobar.Expect(maxX, Comprobar.InInclusiveRange(1.0, 1.15));
                Comprobar.Expect(minY, Comprobar.LessThan(-0.2));
                // Abierta a los dos lados por las ramillas.
                Comprobar.Expect(maxZ, Comprobar.GreaterThan(0.2));
                Comprobar.Expect(minZ, Comprobar.LessThan(-0.2));
            });
            Comprobar.Test("placa con contraste: abajo oscura, arriba clara (§3.11)", () =>
            {
                // Arriba: las agujas que miran al cielo. Abajo: la capa maciza
                // oscura (las caras de una aguja comparten la normal).
                double up = 0.0;
                long nu = 0;
                double under = 0.0;
                long nn = 0;
                for (long i = 0; i < f.VertexCount; i++)
                {
                    double a = (double)f.Colors[i * 4 + 3];
                    if (a < 0.8 || a > 0.97)
                    {
                        continue;
                    }
                    double l = (double)f.Colors[i * 4] + (double)f.Colors[i * 4 + 1] + (double)f.Colors[i * 4 + 2];
                    if (l < 0.4)
                    {
                        under += l;
                        nn++;
                    }
                    else if (f.Normal(i).Y > 0.7)
                    {
                        up += l;
                        nu++;
                    }
                }
                Comprobar.Expect(nn, Comprobar.GreaterThan(100L));
                Comprobar.Expect(nu, Comprobar.GreaterThan(100L));
                Comprobar.Expect(up / nu, Comprobar.GreaterThan((3L * under) / nn));
            });
            Comprobar.Test("misma semilla, misma fronda; otra semilla, otra", () =>
            {
                var a = ConiferGeometryLib.BuildFrond(new FrondParams(), seed: 3L);
                var b = ConiferGeometryLib.BuildFrond(new FrondParams(), seed: 3L);
                var c = ConiferGeometryLib.BuildFrond(new FrondParams(), seed: 4L);
                Comprobar.Expect(a.Positions, b.Positions);
                Comprobar.Expect(a.Colors, Comprobar.IsNot(c.Colors));
            });
        });
        Comprobar.Group("atlas de frondas (§3.11, etapa 2)", () =>
        {
            var atlas = LeafAtlasLib.BuildClumpAtlas(LeafKind.Oak);
            // Si el punto (x, z) del plano de la fronda cae dentro del polígono
            // convexo [poly] (x, z).
            bool inside(DartList<(double, double)> poly, double x, double z)
            {
                long pos = 0;
                long neg = 0;
                for (long k = 0; k < poly.Length; k++)
                {
                    var (ax, az) = poly[k];
                    var (bx, bz) = poly[D.Mod((k + 1), poly.Length)];
                    double c = (bx - ax) * (z - az) - (bz - az) * (x - ax);
                    if (c > 1e-9)
                    {
                        pos++;
                    }
                    if (c < (-1e-9))
                    {
                        neg++;
                    }
                }
                return (pos == 0) || (neg == 0);
            }
            Comprobar.Test("4 frondas después de las hojas sueltas; el contorno abraza lo opaco", () =>
            {
                Comprobar.Expect(atlas.FrondVariants, 4L);
                Comprobar.Expect(atlas.FrondTile(0L), atlas.ClumpVariants + atlas.LeafVariants);
                long cell = D.DivInt(atlas.Size, atlas.Tiles);
                for (long i = 0; i < atlas.FrondVariants; i++)
                {
                    (DartList<Vector2> CoarseOutline, double Cx, double Cz, DartList<DartList<(double X, double Z)>> Halves, double Span) f = atlas.FrondFrames[i];
                    long v = atlas.FrondTile(i);
                    long tx = D.Mod(v, atlas.Tiles);
                    long ty = D.DivInt(v, atlas.Tiles);
                    var hex = D.Build(new DartList<(double, double)>(), l1_ =>
                    {
                        foreach (var q in f.CoarseOutline)
                        {
                            l1_.Add((q.X, q.Y));
                        }
                    });
                    long opaque = 0;
                    for (long y = 0; y < cell; y++)
                    {
                        for (long x = 0; x < cell; x++)
                        {
                            long o = ((ty * cell + y) * atlas.Size + tx * cell + x) * 4;
                            if ((long)atlas.Rgba[o + 3] < 128)
                            {
                                continue;
                            }
                            opaque++;
                            double lx = f.Cx + (((x + 0.5) / cell) - 0.5) * f.Span;
                            double lz = f.Cz + (((y + 0.5) / cell) - 0.5) * f.Span;
                            Comprobar.Expect(inside(hex, lx, lz), Comprobar.IsTrue, reason: $"fronda {i}: fuera del hexágono");
                        }
                    }
                    // Una placa maciza: buena parte de la casilla.
                    Comprobar.Expect(opaque, Comprobar.GreaterThan(D.DivInt((cell * cell), 4)));
                }
            });
        });
    }
}
