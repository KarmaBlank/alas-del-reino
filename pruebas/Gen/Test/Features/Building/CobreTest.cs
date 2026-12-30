// Traducido de test/features/building/cobre_test.dart.
#nullable disable
namespace Worldloom.Test.Features.Building;
using Pieces = global::Worldloom.Features.Building.Domain.Pieces;

public static partial class CobreTestLib
{

    /// <summary>
    /// Las piezas de cobre (`construccion.md` §5.4): el farol alumbra como el
    /// de madera y la veleta apunta de donde viene el viento.
    /// </summary>
    public static void MainOf()
    {
        Comprobar.Test("el farol y la veleta de cobre: costo, uso y malla", () =>
        {
            var farol = Pieces.Of(Pieces.FarolCobre);
            Comprobar.Expect(farol.Cost, new DartMap<string, long> { { "lingote_cobre", 1L }, { "vidrio", 1L }, { "resina", 1L } });
            Comprobar.Expect(farol.Use, PieceUse.Lantern);
            Comprobar.Expect(farol.Category, PieceCategory.Furniture);
            var veleta = Pieces.Of(Pieces.VeletaCobre);
            Comprobar.Expect(veleta.Cost, new DartMap<string, long> { { "lingote_cobre", 2L }, { "palo", 2L } });
            Comprobar.Expect(veleta.Category, PieceCategory.Furniture);
            foreach (var p in DartList<PieceDef>.Of(new PieceDef[] { farol, veleta }))
            {
                Comprobar.Expect(p.Solid, Comprobar.IsFalse);
                foreach (var id in p.Cost.Keys)
                {
                    Comprobar.Expect(Items.IsKnown(id), Comprobar.IsTrue, reason: id);
                }
                Comprobar.Expect(PieceMeshes.Build(p.Id).Indices, Comprobar.IsNotEmpty);
            }
            // La flecha va aparte, como la hoja de una puerta.
            Comprobar.Expect(PieceRecords.LeafIds, Comprobar.Contains(Pieces.VeletaCobre));
            Comprobar.Expect(PieceMeshes.DoorLeaf(Pieces.VeletaCobre).Indices, Comprobar.IsNotEmpty);
            var protos = D.Build(new DartSet<long>(), l1_ =>
            {
                foreach (var id in PieceRecords.LeafIds)
                {
                    l1_.Add(PieceRecords.LeafPrototype(id));
                }
            });
            Comprobar.Expect(protos.Length, PieceRecords.LeafIds.Length);
        });
        Comprobar.Test("la punta de la flecha mira de donde viene el viento", () =>
        {
            var up = Vector3.Create(4000.0, 11000.0, 5000.0).Normalized();
            var b = new BuildBase(1L, up * 12500.0, up, "Robledal");
            foreach (double yaw in DartList<double>.Of(new double[] { 0.0, 1.0, 2.5 }))
            {
                var p = new PieceRecord(id: 7L, @base: 1L, type: Pieces.VeletaCobre, x: 1.4, z: -2.1, h: 0.0, yaw: yaw, author: "1", born: 0.0, free: true);
                foreach (long k in DartList<long>.Of(new long[] { 0L, 1L, 2L, 3L }))
                {
                    // Un viento en el plano de la base.
                    double a = ((k * System.Math.PI) / 2L) + 0.3;
                    var wind = (b.Frame.East * System.Math.Cos(a)) + (b.Frame.North * System.Math.Sin(a));
                    double angle = PieceRecords.VaneAngle(b, p, wind);
                    var m = PieceRecords.Matrix(b, p);
                    m.Multiply(PieceMeshes.VanePose(angle));
                    var tip = (m.Transformed3(Vector3.Create(1.0, PieceMeshes.VaneHeight, 0.0)) - m.Transformed3(Vector3.Create(0.0, PieceMeshes.VaneHeight, 0.0))).Normalized();
                    Comprobar.Expect(tip.Dot(-wind), Comprobar.CloseTo(1L, 1e-3), reason: $"yaw {D.S(yaw)}, {k}");
                }
            }
        });
    }
}
