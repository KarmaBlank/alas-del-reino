// Traducido de test/features/building/v2_grid_walk_test.dart.
#nullable disable
namespace Worldloom.Test.Features.Building;
using Inventory = global::Worldloom.Features.Inventory.Domain.Inventory;
using Pieces = global::Worldloom.Features.Building.Domain.Pieces;

public static partial class V2GridWalkTestLib
{
    public const double L = 0.735;
    public const double C = 0.7;

    public static (bool Ground, double H, double Nx, double Ny, double Nz, double X, double Z) GroundOf(double x, double z, double h = 0.0)
    {
        return (Ground: true, H: h, Nx: 0.0, Ny: 1.0, Nz: 0.0, X: x, Z: z);
    }

    public static (bool Ground, double H, double Nx, double Ny, double Nz, double X, double Z) Face(double x, double h, double z, double nx, double ny, double nz)
    {
        return (Ground: false, H: h, Nx: nx, Ny: ny, Nz: nz, X: x, Z: z);
    }

    public static double FlatOf(double x, double z)
    {
        return 0.0;
    }

    public static void MainOf()
    {
        var wall = Pieces.Of(Pieces.Pared);
        var floor = Pieces.Of(Pieces.Suelo);
        var block = Pieces.Of(Pieces.BloquePiedra);
        var path = Pieces.Of(Pieces.CaminoTierra);
        Comprobar.Group("Catálogo v2", () =>
        {
            Comprobar.Test("ids únicos y las de v1 no cambian de índice", () =>
            {
                var ids = Pieces.All.Map((System.Func<PieceDef, string>)((PieceDef p) => p.Id)).ToSet();
                Comprobar.Expect(ids.Length, Pieces.All.Length);
                Comprobar.Expect(Pieces.IndexOf(Pieces.Suelo), 0L);
                Comprobar.Expect(Pieces.IndexOf(Pieces.Corral), 16L);
                Comprobar.Expect(Pieces.All.Length, Comprobar.GreaterThan(50L));
            });
            Comprobar.Test("cada pestaña tiene piezas y todo costo es un objeto", () =>
            {
                foreach (var c in PieceCategory.Values)
                {
                    Comprobar.Expect(Pieces.InCategory(c), Comprobar.IsNotEmpty, reason: c.Label);
                }
                foreach (var p in Pieces.All)
                {
                    foreach (var k in p.Cost.Keys)
                    {
                        Comprobar.Expect(Items.Of(k), Comprobar.IsNotNull, reason: $"{p.Id}: {k}");
                    }
                }
            });
            Comprobar.Test("forma de pisar y estanqueidad", () =>
            {
                Comprobar.Expect(floor.Walk, WalkShape.Slab);
                Comprobar.Expect(block.Walk, WalkShape.Block);
                Comprobar.Expect(Pieces.Of(Pieces.Escalera).Walk, WalkShape.Stair);
                Comprobar.Expect(Pieces.Of(Pieces.EscaleraMano).Walk, WalkShape.Ladder);
                Comprobar.Expect(block.Watertight, Comprobar.IsTrue);
                Comprobar.Expect(Pieces.Of(Pieces.Ventana).Watertight, Comprobar.IsFalse);
                Comprobar.Expect(path.IsPath, Comprobar.IsTrue);
            });
        });
        Comprobar.Group("Grilla 3D (§3)", () =>
        {
            Comprobar.Test("en el terreno: celda del nivel más cercano", () =>
            {
                (bool Free, double H, long Level, string Slot, double X, double Yaw, double Z) p = BuildGrid.Place(floor, V2GridWalkTestLib.GroundOf(0.1, 0.3, 0.05), 0.0, grid: true, groundAt: V2GridWalkTestLib.FlatOf);
                Comprobar.Expect(p.Level, 0L);
                Comprobar.Expect(p.X, Comprobar.CloseTo(V2GridWalkTestLib.C / 2L, 1e-9));
                Comprobar.Expect(p.Z, Comprobar.CloseTo(V2GridWalkTestLib.C / 2L, 1e-9));
                Comprobar.Expect(p.Slot, "c:0:0:0:0");
                (bool Free, double H, long Level, string Slot, double X, double Yaw, double Z) high = BuildGrid.Place(floor, V2GridWalkTestLib.GroundOf(0.1, 0.3, 0.5), 0.0, grid: true, groundAt: V2GridWalkTestLib.FlatOf);
                Comprobar.Expect(high.Level, 1L);
                Comprobar.Expect(high.H, Comprobar.CloseTo(V2GridWalkTestLib.L, 1e-9));
            });
            Comprobar.Test("mirando la tapa de una pared: la pared de encima", () =>
            {
                // Tapa de una pared del nivel 0 en el borde z = 0.
                (bool Free, double H, long Level, string Slot, double X, double Yaw, double Z) p = BuildGrid.Place(wall, V2GridWalkTestLib.Face(0.2, V2GridWalkTestLib.L, 0.0, 0.0, 1.0, 0.0), 0.0, grid: true, groundAt: V2GridWalkTestLib.FlatOf);
                Comprobar.Expect(p.Level, 1L);
                Comprobar.Expect(p.Slot, "e:0:0:0:1");
            });
            Comprobar.Test("mirando el canto de un suelo: el suelo vecino", () =>
            {
                (bool Free, double H, long Level, string Slot, double X, double Yaw, double Z) p = BuildGrid.Place(floor, V2GridWalkTestLib.Face(V2GridWalkTestLib.C, 0.01, 0.2, 1.0, 0.0, 0.0), 0.0, grid: true, groundAt: V2GridWalkTestLib.FlatOf);
                Comprobar.Expect(p.Level, 0L);
                Comprobar.Expect(p.X, Comprobar.CloseTo(1.5 * V2GridWalkTestLib.C, 1e-9));
            });
            Comprobar.Test("mirando la tapa de un bloque: el de encima", () =>
            {
                (bool Free, double H, long Level, string Slot, double X, double Yaw, double Z) p = BuildGrid.Place(block, V2GridWalkTestLib.Face(0.2, V2GridWalkTestLib.L, 0.2, 0.0, 1.0, 0.0), 0.0, grid: true, groundAt: V2GridWalkTestLib.FlatOf);
                Comprobar.Expect(p.Level, 1L);
            });
            Comprobar.Test("desde abajo de un piso alto: el nivel de abajo", () =>
            {
                (bool Free, double H, long Level, string Slot, double X, double Yaw, double Z) p = BuildGrid.Place(wall, V2GridWalkTestLib.Face(0.2, V2GridWalkTestLib.L, 0.05, 0.0, -1.0, 0.0), 0.0, grid: true, groundAt: V2GridWalkTestLib.FlatOf);
                Comprobar.Expect(p.Level, 0L);
            });
            Comprobar.Test("ocupado: prueba un nivel más arriba", () =>
            {
                (bool Free, double H, long Level, string Slot, double X, double Yaw, double Z) p = BuildGrid.Place(wall, V2GridWalkTestLib.GroundOf(0.2, 0.01), 0.0, grid: true, groundAt: V2GridWalkTestLib.FlatOf);
                (bool Free, double H, long Level, string Slot, double X, double Yaw, double Z) up = BuildGrid.Up(wall, p);
                Comprobar.Expect(up.Level, p.Level + 1);
                Comprobar.Expect(up.Slot, Comprobar.IsNot(p.Slot));
            });
            Comprobar.Test("con grilla, la escalera gira de a 90°", () =>
            {
                var stair = Pieces.Of(Pieces.Escalera);
                (bool Free, double H, long Level, string Slot, double X, double Yaw, double Z) p = BuildGrid.Place(stair, V2GridWalkTestLib.GroundOf(0.1, 0.1), (System.Math.PI / 2L) + 0.1, grid: true, groundAt: V2GridWalkTestLib.FlatOf);
                Comprobar.Expect(p.Yaw, Comprobar.CloseTo(System.Math.PI / 2L, 1e-9));
            });
            Comprobar.Test("sin grilla: punto exacto y giro de a 15°", () =>
            {
                (bool Free, double H, long Level, string Slot, double X, double Yaw, double Z) p = BuildGrid.Place(floor, V2GridWalkTestLib.GroundOf(0.123, 0.456, 0.07), 0.3, grid: false, groundAt: V2GridWalkTestLib.FlatOf);
                Comprobar.Expect(p.Free, Comprobar.IsTrue);
                Comprobar.Expect(p.Slot, Comprobar.IsNull);
                Comprobar.Expect(p.X, Comprobar.CloseTo(0.123, 1e-9));
                Comprobar.Expect(p.H, Comprobar.CloseTo(0.07, 1e-9));
                Comprobar.Expect(p.Yaw, Comprobar.CloseTo(BuildGrid.FreeYawStep, 1e-9));
            });
            Comprobar.Test("caminos: pegados al terreno, con grilla o sin ella", () =>
            {
                double hill(double x, double z)
                {
                    return 0.1 * x;
                }
                (bool Free, double H, long Level, string Slot, double X, double Yaw, double Z) p = BuildGrid.Place(path, V2GridWalkTestLib.GroundOf(2.5 * V2GridWalkTestLib.C - 0.1, 0.1, 0.11), 0.0, grid: true, groundAt: hill);
                Comprobar.Expect(p.Slot, "p:2:0");
                Comprobar.Expect(p.H, Comprobar.CloseTo(0.1 * 2.5 * V2GridWalkTestLib.C, 1e-9));
                (bool Free, double H, long Level, string Slot, double X, double Yaw, double Z) q = BuildGrid.Place(path, V2GridWalkTestLib.GroundOf(1.13, 0.1, 0.113), 0.0, grid: false, groundAt: hill);
                Comprobar.Expect(q.H, Comprobar.CloseTo(0.113, 1e-9));
                Comprobar.Expect(q.Slot, Comprobar.IsNull);
            });
            Comprobar.Test("las piezas de v1 (a ras del suelo) quedan en el nivel 0", () =>
            {
                Comprobar.Expect(BuildGrid.SlotOfPlaced(wall, 0.2, 0.0, 0.0, 0.13), "e:0:0:0:0");
                Comprobar.Expect(BuildGrid.SlotOfPlaced(wall, 0.2, 0.0, 0.0, -0.1), "e:0:0:0:0");
                Comprobar.Expect(BuildGrid.SlotOfPlaced(wall, 0.2, 0.0, 0.0, V2GridWalkTestLib.L), "e:0:0:0:1");
                Comprobar.Expect(BuildGrid.SlotOfPlaced(wall, 0.2, 0.0, 0.0, 0.0, free: true), Comprobar.IsNull);
            });
        });
        Comprobar.Group("Pisar lo construido (§7)", () =>
        {
            (double H, long Id, WalkShape Shape, double X, double Yaw, double Z) wp(long id, double x, double z, double h, WalkShape s, double yaw = 0.0)
            {
                return (H: h, Id: id, Shape: s, X: x, Yaw: yaw, Z: z);
            }
            Comprobar.Test("la más alta bajo los pies + un escalón", () =>
            {
                var w = new WalkSurfaces(DartList<(double H, long Id, WalkShape Shape, double X, double Yaw, double Z)>.Of(new (double H, long Id, WalkShape Shape, double X, double Yaw, double Z)[]
                {
                    wp(1L, 0.2, 0.2, 0.0, WalkShape.Slab),
                    wp(2L, 0.2, 0.2, V2GridWalkTestLib.L, WalkShape.Slab),
                }));
                // Abajo: el suelo de abajo (el de arriba es techo).
                const double top = 0.0525;
                Comprobar.Expect(w.FloorAt(0.2, 0.2, top), Comprobar.CloseTo(top, 1e-9));
                // Arriba: el piso alto.
                Comprobar.Expect(w.FloorAt(0.2, 0.2, V2GridWalkTestLib.L + top), Comprobar.CloseTo(V2GridWalkTestLib.L + top, 1e-9));
                // Fuera: manda el terreno.
                Comprobar.Expect(w.FloorAt(1.5, 1.5, 0.0), Comprobar.IsNull);
            });
            Comprobar.Test("un bloque se sube solo si es un escalón", () =>
            {
                // Desde la escala ×1,75 (§3.1) un medio bloque (0,37) ya no lo es:
                // se sube por escalera; parado arriba, se pisa.
                var w = new WalkSurfaces(DartList<(double H, long Id, WalkShape Shape, double X, double Yaw, double Z)>.Of(new (double H, long Id, WalkShape Shape, double X, double Yaw, double Z)[]
                {
                    wp(1L, 0.2, 0.2, 0.0, WalkShape.HalfBlock),
                }));
                Comprobar.Expect(w.FloorAt(0.2, 0.2, 0.1), Comprobar.IsNull);
                Comprobar.Expect(w.FloorAt(0.2, 0.2, V2GridWalkTestLib.L / 2L), Comprobar.CloseTo(V2GridWalkTestLib.L / 2L, 1e-9));
                var b = new WalkSurfaces(DartList<(double H, long Id, WalkShape Shape, double X, double Yaw, double Z)>.Of(new (double H, long Id, WalkShape Shape, double X, double Yaw, double Z)[]
                {
                    wp(1L, 0.2, 0.2, 0.0, WalkShape.Block),
                }));
                Comprobar.Expect(b.FloorAt(0.2, 0.2, 0.0), Comprobar.IsNull);
            });
            Comprobar.Test("la escalera sube un nivel a lo largo de su celda", () =>
            {
                var w = new WalkSurfaces(DartList<(double H, long Id, WalkShape Shape, double X, double Yaw, double Z)>.Of(new (double H, long Id, WalkShape Shape, double X, double Yaw, double Z)[]
                {
                    wp(1L, V2GridWalkTestLib.C / 2L, V2GridWalkTestLib.C / 2L, 0.0, WalkShape.Stair),
                }));
                double feet = 0.0;
                for (double z = 0.01; z < V2GridWalkTestLib.C; z += 0.02)
                {
                    double? f = w.FloorAt(V2GridWalkTestLib.C / 2L, z, feet);
                    Comprobar.Expect(f, Comprobar.IsNotNull, reason: $"z={D.S(z)}");
                    Comprobar.Expect(f.Value - feet, Comprobar.LessThan(WalkSurfaces.StepUp));
                    feet = f.Value;
                }
                Comprobar.Expect(feet, Comprobar.CloseTo(V2GridWalkTestLib.L, 0.05));
            });
            Comprobar.Test("girada 90° sube a lo largo de x", () =>
            {
                var w = new WalkSurfaces(DartList<(double H, long Id, WalkShape Shape, double X, double Yaw, double Z)>.Of(new (double H, long Id, WalkShape Shape, double X, double Yaw, double Z)[]
                {
                    wp(1L, 0.2, 0.2, 0.0, WalkShape.Stair, System.Math.PI / 2L),
                }));
                double a = w.FloorAt(0.38, 0.2, 0.5).Value;
                double b = w.FloorAt(0.02, 0.2, 0.5).Value;
                Comprobar.Expect(a, Comprobar.LessThan(b));
            });
            Comprobar.Test("la escalera de mano sube, baja y sostiene", () =>
            {
                // Borde en z = 0, de frente hacia +z.
                var w = new WalkSurfaces(DartList<(double H, long Id, WalkShape Shape, double X, double Yaw, double Z)>.Of(new (double H, long Id, WalkShape Shape, double X, double Yaw, double Z)[]
                {
                    wp(1L, 0.2, 0.0, 0.0, WalkShape.Ladder),
                }));
                (double Bottom, double Fx, double Fz, long Id, double Top) l = w.LadderAt(0.2, 0.08, 0.0).Value;
                Comprobar.Expect(l.Top, Comprobar.CloseTo(V2GridWalkTestLib.L, 1e-9));
                Comprobar.Expect(l.Fz, Comprobar.CloseTo(-1L, 1e-9));
                const double dt = 0.008333333333333333;
                double feet = 0.0;
                for (long k = 0; k < 120; k++)
                {
                    feet = WalkSurfaces.Climb(l, feet, 1.0, dt);
                }
                Comprobar.Expect(feet, Comprobar.CloseTo(V2GridWalkTestLib.L + 0.02, 1e-9));
                Comprobar.Expect(WalkSurfaces.Climb(l, 0.2, 0.0, dt), 0.2);
                Comprobar.Expect(WalkSurfaces.Climb(l, 0.2, -1.0, dt), Comprobar.LessThan(0.2));
                Comprobar.Expect(w.LadderAt(0.2, -0.1, 0.0), Comprobar.IsNull, reason: "por detrás no");
            });
        });
        Comprobar.Group("Materiales (§5.1)", () =>
        {
            Comprobar.Test("la arcilla sale bajo la arena y el barro", () =>
            {
                Comprobar.Expect(DigRules.Natural(Biome.Beach, 6L), DigMaterial.Clay);
                Comprobar.Expect(DigRules.Natural(Biome.Swamp, 4L), DigMaterial.Clay);
                Comprobar.Expect(DigRules.YieldOf(DigMaterial.Clay), BuildMaterials.Arcilla);
            });
            Comprobar.Test("el horno cuece la arcilla en ladrillos", () =>
            {
                var r = Recipes.All.FirstWhere((Recipe r2) => r2.Result == BuildMaterials.Ladrillo);
                Comprobar.Expect(r.Station, StationOfRecipes.Kiln);
                var inv = new Inventory(size: 10L);
                inv.Add(BuildMaterials.Arcilla, 2L);
                Crafting.NearStation = null;
                Comprobar.Expect(Crafting.CanCraft(r, inv, nearCampfire: false), Comprobar.IsFalse);
                Crafting.NearStation = (StationOfRecipes s) => s == StationOfRecipes.Kiln;
                Comprobar.Expect(Crafting.Craft(r, inv, nearCampfire: false), 0L);
                Comprobar.Expect(inv.Count(BuildMaterials.Ladrillo), 2L);
                Crafting.NearStation = null;
            });
            Comprobar.Test("todos los objetos nuevos existen", () =>
            {
                foreach (var i in BuildMaterials.All)
                {
                    Comprobar.Expect(Items.Of(i.Id), Comprobar.IsNotNull);
                }
            });
        });
    }
}
