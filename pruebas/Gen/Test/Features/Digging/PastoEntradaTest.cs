// Traducido de test/features/digging/pasto_entrada_test.dart.
#nullable disable
namespace Worldloom.Test.Features.Digging;

public static partial class PastoEntradaTestLib
{

    /// <summary>
    /// El pasto sobre una entrada de las cuevas de ruido (`cuevas_v2.md`
    /// §13.7; pasto flotando, 2026-12-16). El hueco de una entrada lo abre
    /// [CaveField] (el techo sube sobre el suelo); su operación
    /// [DigOpKind.window] no cambia la densidad. El pasto miraba solo las
    /// operaciones y quedaba tendido sobre el pozo.
    /// </summary>
    public static void MainOf()
    {
        var config = new PlanetConfig(seed: 42L);
        var @base = DigBase.Of(config);
        double sea = config.Radius;
        var @field = CaveV3SwitchLib.CaveFieldOf(config, @base);
        double ground(Vector3 d)
        {
            (long Face, double U, double V) f = VoxelGrid.FaceUv(d);
            return @base.RadiusAt(f.Face, f.U, f.V);
        }
        // Puntos 0,4 u bajo el suelo (donde mira el pasto) abiertos por el ruido
        // cerca de las entradas de tierra alta.
        DartList<(Vector3, double, DigOp)> open = new DartList<(Vector3, double, DigOp)>();
        for (long face = 0; face < 6 && open.Length < 12; face++)
        {
            for (long i = 0; i < 40 && open.Length < 12; i++)
            {
                for (long j = 0; j < 40 && open.Length < 12; j++)
                {
                    var d = VoxelGrid.Direction(face, (-0.8) + i * 0.04, (-0.8) + j * 0.04);
                    foreach (var s in @field.EntrancesNear(d.X * sea, d.Y * sea, d.Z * sea, CaveField.EntranceCell))
                    {
                        var sd = s.Normalized();
                        double g0 = ground(sd);
                        if (g0 < sea + CaveField.EntranceGround)
                        {
                            continue;
                        }
                        var window = DigOp.Window(sd * g0, CaveField.EntranceRadius + 1L);
                        var (e1, e2) = PastoEntradaTestLib._axes(sd);
                        for (double a = -10.0; a <= 10L; a += 2.5)
                        {
                            for (double b = -10.0; b <= 10L; b += 2.5)
                            {
                                var q = ((sd * g0) + (e1 * a) + (e2 * b)).Normalized();
                                double g = ground(q);
                                var p = q * (g - 0.4);
                                if (DigOps.DensityWith(g, p.X, p.Y, p.Z, DartList<DigOp>.Of(new DigOp[] { window }), caves: @field) < 0L)
                                {
                                    open.Add((p, g, window));
                                }
                            }
                        }
                        if (open.IsNotEmpty)
                        {
                            break;
                        }
                    }
                }
            }
        }
        Comprobar.Test("hay entradas que abren el suelo donde crece el pasto", () => { Comprobar.Expect(open, Comprobar.IsNotEmpty); });
        Comprobar.Test("solo con la operación de la entrada, el suelo parece entero", () =>
        {
            // La causa: así miraba el pasto (sin las cuevas de ruido).
            foreach (var it1_ in open)
            {
                var p = it1_.Item1;
                double g = it1_.Item2;
                var w = it1_.Item3;
                Comprobar.Expect(DigOps.DensityWith(g, p.X, p.Y, p.Z, DartList<DigOp>.Of(new DigOp[] { w })), Comprobar.GreaterThan(0L));
            }
        });
        Comprobar.Test("con las cuevas de ruido, ahí no hay suelo y no nace pasto", () =>
        {
            foreach (var it2_ in open)
            {
                var p = it2_.Item1;
                double g = it2_.Item2;
                var w = it2_.Item3;
                Comprobar.Expect(DigOps.DensityWith(g, p.X, p.Y, p.Z, DartList<DigOp>.Of(new DigOp[] { w }), caves: @field), Comprobar.LessThan(0L));
            }
        });
        Comprobar.Test("lejos de toda entrada el suelo sigue entero a 0,4 u", () =>
        {
            long @checked = 0;
            for (long i = 0; i < 30; i++)
            {
                var d = VoxelGrid.Direction(1L, (-0.6) + i * 0.04, 0.1);
                double g = ground(d);
                var p = d * (g - 0.4);
                if (@field.EntrancesNear(p.X, p.Y, p.Z, 30.0).IsNotEmpty)
                {
                    continue;
                }
                @checked++;
                Comprobar.Expect(DigOps.DensityWith(g, p.X, p.Y, p.Z, new DartList<DigOp>(), caves: @field), Comprobar.GreaterThan(0L));
            }
            Comprobar.Expect(@checked, Comprobar.GreaterThan(10L));
        });
        Comprobar.Test("la capa de las cuevas empieza 2 u antes de su techo", () =>
        {
            Comprobar.Expect(CaveField.InLayer(CaveField.Top - 2.5), Comprobar.IsFalse);
            Comprobar.Expect(CaveField.InLayer(CaveField.Top - 1.5), Comprobar.IsTrue);
            Comprobar.Expect(CaveField.InLayer(40.0), Comprobar.IsTrue);
        });
    }

    public static (Vector3, Vector3) _axes(Vector3 up)
    {
        var t = up.Cross(Vector3.Create(0.0, 0.0, 1.0));
        if (t.Length2 < 1e-6)
        {
            t = up.Cross(Vector3.Create(1.0, 0.0, 0.0));
        }
        t.Normalize();
        return (t, D.Also(up.Cross(t), o3_ => { o3_.Normalize(); }));
    }
}
