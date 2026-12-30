// Traducido de test/features/scenery/leaf_atlas_test.dart.
#nullable disable
namespace Worldloom.Test.Features.Scenery;

public static partial class LeafAtlasTestLib
{

    /// <summary>Atlas de matas (`scenery_v2.md` §26.5).</summary>
    public static void MainOf()
    {
        Comprobar.Group("atlas de matas (§26.5)", () =>
        {
            var a = LeafAtlasLib.BuildClumpAtlas(LeafKind.Oak, size: 512L);
            Comprobar.Test("4 matas, alfa SDF (borde en 0,5) y cada plano bien lleno", () =>
            {
                Comprobar.Expect(a.Variants, 4L);
                long cell = D.DivInt(a.Size, a.Tiles);
                for (long v = 0; v < 4; v++)
                {
                    long on = 0;
                    for (long y = 0; y < cell; y++)
                    {
                        for (long x = 0; x < cell; x++)
                        {
                            long o = (((D.DivInt(v, a.Tiles)) * cell + y) * a.Size + (D.Mod(v, a.Tiles)) * cell + x) * 4;
                            if ((long)a.Rgba[o + 3] >= 128)
                            {
                                on++;
                            }
                        }
                    }
                    // Contra el área del plano (el contorno), no de la casilla: lo que
                    // cuesta es el plano sin hojas.
                    var poly = a.Outlines[v];
                    double area = 0.0;
                    for (long k = 0; k < poly.Length; k++)
                    {
                        area += poly[k].Cross(poly[D.Mod((k + 1), poly.Length)]);
                    }
                    area = System.Math.Abs(area) / 2L;
                    Comprobar.Expect(((double)on / (cell * cell)) / area, Comprobar.InInclusiveRange(0.5, 0.95), reason: $"mata {v}");
                }
            });
            Comprobar.Test("hojas sueltas (§3.9): 8 casillas, hexágono ajustado y bien lleno", () =>
            {
                Comprobar.Expect(a.LeafVariants, 8L);
                long cell = D.DivInt(a.Size, a.Tiles);
                bool inside(DartList<Vector2> poly, Vector2 p)
                {
                    for (long k = 0; k < poly.Length; k++)
                    {
                        var e = poly[D.Mod((k + 1), poly.Length)] - poly[k];
                        if (e.Cross(p - poly[k]) < (-1e-9))
                        {
                            return false;
                        }
                    }
                    return true;
                }
                for (long i = 0; i < a.LeafVariants; i++)
                {
                    long v = a.LeafTile(i);
                    var poly = a.Outlines[v];
                    Comprobar.Expect(poly, Comprobar.HasLength(LeafAtlasLib.OutlineSides));
                    long on = 0;
                    long @out = 0;
                    for (long y = 0; y < cell; y++)
                    {
                        for (long x = 0; x < cell; x++)
                        {
                            long o = (((D.DivInt(v, a.Tiles)) * cell + y) * a.Size + (D.Mod(v, a.Tiles)) * cell + x) * 4;
                            if ((long)a.Rgba[o + 3] < 128)
                            {
                                continue;
                            }
                            if (!inside(poly, Vector2.Create((x + 0.5) / cell, (y + 0.5) / cell)))
                            {
                                @out++;
                            }
                            on++;
                        }
                    }
                    Comprobar.Expect(@out, 0L, reason: $"hoja {i} fuera de su hexágono");
                    double area = 0.0;
                    for (long k = 0; k < poly.Length; k++)
                    {
                        area += poly[k].Cross(poly[D.Mod((k + 1), poly.Length)]);
                    }
                    area = System.Math.Abs(area) / 2L;
                    // El hexágono pinta poco hueco: la hoja cubre al menos el 50 %.
                    Comprobar.Expect(((double)on / (cell * cell)) / area, Comprobar.GreaterThan(0.5), reason: $"hoja {i}");
                }
            });
            Comprobar.Test("el contorno abraza todas las hojas", () =>
            {
                long cell = D.DivInt(a.Size, a.Tiles);
                for (long v = 0; v < 4; v++)
                {
                    var poly = a.Outlines[v];
                    Comprobar.Expect(poly, Comprobar.HasLength(LeafAtlasLib.OutlineSides));
                    for (long y = 0; y < cell; y++)
                    {
                        for (long x = 0; x < cell; x++)
                        {
                            long o = (((D.DivInt(v, a.Tiles)) * cell + y) * a.Size + (D.Mod(v, a.Tiles)) * cell + x) * 4;
                            if ((long)a.Rgba[o + 3] < 128)
                            {
                                continue;
                            }
                            var p = Vector2.Create((x + 0.5) / cell, (y + 0.5) / cell);
                            for (long k = 0; k < poly.Length; k++)
                            {
                                var e = poly[D.Mod((k + 1), poly.Length)] - poly[k];
                                Comprobar.Expect(e.Cross(p - poly[k]), Comprobar.GreaterThanOrEqualTo(-1e-6));
                            }
                        }
                    }
                }
            });
            Comprobar.Test("matas de 15 a 20 hojas en filotaxis", () =>
            {
                var rng = new DartRandom(3L);
                var leaves = LeafAtlasLib.ClumpLeaves(18L, rng);
                Comprobar.Expect(leaves, Comprobar.HasLength(18L));
                // Las del borde, más bajas que las del centro (un montoncito).
                var outer = ((LeafPlacement)(object)leaves.First);
                var inner = ((LeafPlacement)(object)leaves.Last);
                Comprobar.Expect(outer.Base.Y, Comprobar.LessThan(inner.Base.Y));
            });
            Comprobar.Test("el alfa sube hacia el centro de cada hoja y el umbral sube de canto", () =>
            {
                long deep = 0;
                for (long i = 3; i < a.Rgba.Length; i += 4L)
                {
                    if ((long)a.Rgba[i] > 240)
                    {
                        deep++;
                    }
                }
                Comprobar.Expect(deep, Comprobar.GreaterThan(100L));
                Comprobar.Expect(LeafAtlasLib.ErosionThreshold(1.0), Comprobar.CloseTo(0.5, 1e-9));
                // De canto no queda nada (ni el corazón de alpha 1).
                Comprobar.Expect(LeafAtlasLib.ErosionThreshold(0.0), Comprobar.GreaterThan(1L));
                Comprobar.Expect(LeafAtlasLib.ErosionThreshold(0.3), Comprobar.InExclusiveRange(0.5, 1L));
            });
        });
    }
}
