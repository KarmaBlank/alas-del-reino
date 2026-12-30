// Traducido de test/features/building/piece_meshes_test.dart.
#nullable disable
namespace Worldloom.Test.Features.Building;
using Pieces = global::Worldloom.Features.Building.Domain.Pieces;

public static partial class PieceMeshesTestLib
{

    /// <summary>
    /// `construccion.md` §14 («cada pieza tiene triángulos y entra en su
    /// celda») y §15 (piezas con el estilo del mundo).
    /// </summary>
    public static void MainOf()
    {
        Comprobar.Test("cada pieza: triángulos, normales hacia afuera y en su lugar", () =>
        {
            const double c = 0.7;
            foreach (var def in Pieces.All)
            {
                var m = PieceMeshes.Build(def.Id);
                long tris = D.DivInt(m.Indices.Length, 3);
                D.Print($"{def.Id}: {tris} triángulos");
                Comprobar.Expect(tris, Comprobar.GreaterThan(10L), reason: def.Id);
                Comprobar.Expect(tris, Comprobar.LessThanOrEqualTo(1500L), reason: def.Id);
                double minX = DartDouble.Infinity;
                double maxX = -DartDouble.Infinity;
                double minZ = DartDouble.Infinity;
                double maxZ = -DartDouble.Infinity;
                double maxY = -DartDouble.Infinity;
                for (long i = 0; i < (D.DivInt(m.Positions.Length, 3)); i++)
                {
                    var p = m.Position(i);
                    minX = System.Math.Min(minX, p.X);
                    maxX = System.Math.Max(maxX, p.X);
                    minZ = System.Math.Min(minZ, p.Z);
                    maxZ = System.Math.Max(maxZ, p.Z);
                    maxY = System.Math.Max(maxY, p.Y);
                    Comprobar.Expect(m.Normal(i).Length, Comprobar.CloseTo(1L, 1e-3), reason: def.Id);
                }
                // Bordes y celdas: no se salen de su celda (más el alero del techo
                // y la mitad de un poste en las puntas).
                if ((def.Snap == Snap.Edge) || (def.Snap == Snap.Cell))
                {
                    // Medidas de modelo agrandadas con la pieza (§3.1).
                    double slack = 0.1 * def.Scale;
                    // La pared diagonal (v3) va a lo largo de x de esquina a esquina:
                    // mide la diagonal de la celda y se gira 45° al ponerla.
                    double half = ((def.Layer == CellLayer.Diagonal) && (def.Snap == Snap.Cell)) ? (c / 2L) * D.Sqrt2 : c / 2L;
                    Comprobar.Expect(minX, Comprobar.GreaterThanOrEqualTo((-half) - slack), reason: def.Id);
                    Comprobar.Expect(maxX, Comprobar.LessThanOrEqualTo(half + slack), reason: def.Id);
                    // La hoja de la puerta queda entreabierta hacia adentro (0,14 de
                    // modelo; la redonda, de radio 0,16, hasta 0,17).
                    double depth = (def.Snap == Snap.Edge) ? 0.18 * def.Scale : (c / 2L) + slack;
                    Comprobar.Expect(minZ, Comprobar.GreaterThanOrEqualTo(-depth), reason: def.Id);
                    Comprobar.Expect(maxZ, Comprobar.LessThanOrEqualTo(depth), reason: def.Id);
                }
                if (def.Id == Pieces.Hastial)
                {
                    // Sube hasta debajo del caballete de la paja.
                    Comprobar.Expect(maxY, Comprobar.GreaterThan(BaseRules.WallHeight + 0.2 * def.Scale));
                    Comprobar.Expect(maxY, Comprobar.LessThan(BaseRules.WallHeight + 0.3 * def.Scale));
                }
            }
        });
        Comprobar.Test("LOD lejano: ≤ 12 triángulos, normales de 1 (construccion.md §13)", () =>
        {
            foreach (var def in Pieces.All)
            {
                var m = PieceMeshes.Lod(def.Id);
                Comprobar.Expect(m.TriangleCount, Comprobar.InInclusiveRange(8L, 12L), reason: def.Id);
                for (long i = 0; i < m.VertexCount; i++)
                {
                    Comprobar.Expect(m.Normal(i).Length, Comprobar.CloseTo(1L, 1e-3), reason: def.Id);
                }
            }
        });
        Comprobar.Test("las piezas de borde se dan vuelta con R, en el mismo lugar", () =>
        {
            var wall = Pieces.Of(Pieces.Puerta);
            (string Slot, double X, double Yaw, double Z) a = GridSnap.Snap(wall, 0.41, 0.2, 0.0);
            (string Slot, double X, double Yaw, double Z) b = GridSnap.Snap(wall, 0.41, 0.2, wall.YawStep);
            (string Slot, double X, double Yaw, double Z) back = GridSnap.Snap(wall, 0.41, 0.2, 2L * wall.YawStep);
            Comprobar.Expect(b.Slot, a.Slot);
            Comprobar.Expect(b.X, a.X);
            Comprobar.Expect(b.Z, a.Z);
            Comprobar.Expect(System.Math.Abs((b.Yaw - a.Yaw)), Comprobar.CloseTo(System.Math.PI, 1e-9));
            Comprobar.Expect(back.Yaw, Comprobar.CloseTo(a.Yaw, 1e-9));
            // Lo guardado vuelve igual: el giro ya encajado da el mismo encaje.
            Comprobar.Expect(GridSnap.Snap(wall, b.X, b.Z, b.Yaw).Yaw, Comprobar.CloseTo(b.Yaw, 1e-9));
            Comprobar.Expect(GridSnap.Snap(wall, a.X, a.Z, a.Yaw).Yaw, Comprobar.CloseTo(a.Yaw, 1e-9));
        });
        Comprobar.Test("el hastial queda bajo el faldón del techo que cierra", () =>
        {
            // Marco plano: este = x, arriba = y, norte = este × arriba = z. Una
            // pieza con giro g lleva su x local a dir(g) y su z local a
            // dir(g) × arriba (`piece_records.dart`).
            const double c = 0.7;
            const double h = 0.735;
            // Techo en la celda (0, 0), giro 0: sube hacia el norte (z = c).
            var roof = PieceMeshes.Build(Pieces.Techo);
            // La cara de arriba del faldón es una recta de la punta del alero al
            // caballete (la viga del caballete sobresale 0,035 u).
            double zMin = DartDouble.Infinity;
            double yMax = -DartDouble.Infinity;
            for (long i = 0; i < (D.DivInt(roof.Positions.Length, 3)); i++)
            {
                zMin = System.Math.Min(zMin, roof.Position(i).Z);
                yMax = System.Math.Max(yMax, roof.Position(i).Y);
            }
            double yEave = -DartDouble.Infinity;
            for (long i = 0; i < (D.DivInt(roof.Positions.Length, 3)); i++)
            {
                var p = roof.Position(i);
                if (p.Z < zMin + 0.025)
                {
                    yEave = System.Math.Max(yEave, p.Y);
                }
            }
            double yRidge = yMax - 0.035;
            double roofTop(double worldZ)
            {
                double z = worldZ - (c / 2L);
                double t = D.Clamp((double)((z - zMin) / ((c / 2L) - zMin)), 0.0, 1.0);
                return yEave + (yRidge - yEave) * t;
            }
            // Hastial en el borde oeste de esa celda (x = 0), giro 90°: su x
            // local va al norte.
            var gable = PieceMeshes.Build(Pieces.Hastial);
            long @checked = 0;
            for (long i = 0; i < (D.DivInt(gable.Positions.Length, 3)); i++)
            {
                var p = gable.Position(i);
                if (p.Y < h + 0.02)
                {
                    continue;
                }
                double worldZ = (c / 2L) + p.X;
                if (worldZ < 0L || worldZ > c)
                {
                    continue;
                }
                Comprobar.Expect(p.Y, Comprobar.LessThanOrEqualTo(roofTop(worldZ) + 0.01), reason: $"vértice {i} a z {D.S(worldZ)}");
                @checked++;
            }
            Comprobar.Expect(@checked, Comprobar.GreaterThan(10L));
        });
    }
}
