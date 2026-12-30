// Traducido de test/features/building/obra_probe_test.dart.
#nullable disable
namespace Worldloom.Test.Features.Building;

public static partial class ObraProbeTestLib
{

    /// <summary>
    /// La prueba de obra de `--prueba-obra` (`construccion.md` §7.2): la obra
    /// asentada como en el juego (`PlanSeat`), en un suelo liso y en lomas
    /// (donde queda al nivel de su punto alto y la pared y la cerca, sueltas,
    /// por encima del terreno): todo «BIEN», ninguna «FALLA».
    /// </summary>
    public static void MainOf()
    {
        const double r = 12500.0;
        foreach (var it1_ in DartList<(string, double, double, double)>.Of(new (string, double, double, double)[]
        {
            ("suelo liso", 0.0, 0.0, 0.0),
            ("loma que sube hacia la cerca", 0.12, 0.0, 0.0),
            ("loma que baja hacia la cerca", -0.12, 0.0, 0.0),
            ("loma que sube hacia el piso alto", 0.0, 0.12, 0.0),
            ("loma que baja hacia el piso alto", 0.0, -0.12, 0.0),
            ("loma en diagonal", 0.06, 0.06, 0.0),
            ("loma con baches", 0.1, 0.03, 0.08),
            ("llano con baches", 0.0, 0.0, 0.1),
        }))
        {
            var name = it1_.Item1;
            double sx = it1_.Item2;
            double sz = it1_.Item3;
            double bump = it1_.Item4;
            Comprobar.Test($"la obra de prueba en {name}: sube, baja, no atraviesa ni se traba", () =>
            {
                var @base = new BuildBase(1L, Vector3.Create(0.0, r, 0.0), Vector3.Create(0.0, 1.0, 0.0), "");
                var f = @base.Frame;
                double g(double x, double z)
                {
                    return sx * x + sz * z + bump * System.Math.Sin(9L * x) * System.Math.Cos(7L * z);
                }
                var seat = PlanSeat.Seat(ObraProbe.Blueprint, 0L, (-2L) * ObraProbe.C, (-1L) * ObraProbe.C, g);
                Comprobar.Expect(seat.Why, Comprobar.IsNull);
                var pieces = D.Build(new DartList<PieceRecord>(), l2_ =>
                {
                    foreach (var it3_ in seat.Pieces.Indexed)
                    {
                        long i = it3_.Item1;
                        (double H, string Type, double X, double Yaw, double Z) p = it3_.Item2;
                        l2_.Add(new PieceRecord(id: i + 1, @base: 1L, type: p.Type, x: p.X, z: p.Z, h: p.H, yaw: p.Yaw, author: "", born: 0.0));
                    }
                });
                var solids = new SceneryObstacles();
                void door(bool open)
                {
                    solids.Put("obra", PieceRecords.Solids(@base, pieces, open: D.Build(new DartSet<long>(), l4_ =>
                    {
                        if (open)
                        {
                            foreach (var p in pieces)
                            {
                                if (p.Def.Use == PieceUse.Door)
                                {
                                    l4_.Add(p.Id);
                                }
                            }
                        }
                    }), groundAt: g));
                }
                door(false);
                var text = ObraProbe.Report(@base, pieces, ground: (Vector3 d) =>
                {
                    (double H, double X, double Z) l = f.ToLocal(d * r);
                    return f.ToWorld(l.X, l.Z, g(l.X, l.Z)).Length;
                }, push: solids.Push, setDoor: door);
                Comprobar.Expect(text, Comprobar.StartsWith("Prueba de obra:"));
                Comprobar.Expect(text, Comprobar.IsNot(Comprobar.Contains("FALLA")), reason: text);
                Comprobar.Expect(new DartRegExp("BIEN").AllMatches(text).Length, Comprobar.GreaterThan(30L));
            });
        }
    }
}
