// Traducido de test/features/building/v3_kit2b_test.dart.
#nullable disable
namespace Worldloom.Test.Features.Building;
using Pieces = global::Worldloom.Features.Building.Domain.Pieces;

public static partial class V3Kit2bTestLib
{

    /// <summary>
    /// Etapa 2b del kit (`construccion_v3.md` §2.1, §2.2): esquinas de techo,
    /// vigas diagonales, marcos como piezas y troncos, sillar y adobe.
    /// </summary>
    public static void MainOf()
    {
        const double c = 0.7;
        const double l = 0.735;
        long next = 1;
        PieceRecord rec(string type, double x, double z, double h, double yaw = 0.0)
        {
            return new PieceRecord(id: next++, @base: 1L, type: type, x: x, z: z, h: h, yaw: yaw, author: "", born: 0.0);
        }
        var kit = D.Build(new DartList<string>(), l1_ =>
        {
            l1_.AddAll(DartList<string>.Unmodifiable(new string[]
            {
                "esquina_ext_tablas",
                "esquina_ext_tejas",
                "esquina_int_tablas",
            }));
            l1_.AddAll(DartList<string>.Unmodifiable(new string[]
            {
                "esquina_int_tejas",
                "esquina_ext45_tablas",
                "esquina_ext45_tejas",
            }));
            l1_.AddAll(DartList<string>.Unmodifiable(new string[] { "esquina_int45_tablas", "esquina_int45_tejas" }));
            l1_.Add(Pieces.VigaDiagonal);
            l1_.Add(Pieces.VigaDiagonal45);
            l1_.Add(Pieces.ParedTroncos);
            l1_.Add(Pieces.MediaParedTroncos);
            l1_.Add(Pieces.HastialTroncos);
            l1_.Add(Pieces.PosteTroncos);
            l1_.Add(Pieces.VigaTroncos);
            l1_.Add(Pieces.HastialSillar);
            l1_.Add(Pieces.MediaParedAdobe);
            l1_.Add(Pieces.HastialAdobe);
            l1_.Add(Pieces.MarcoPuertaPiedra);
            l1_.Add(Pieces.MarcoPuertaLadrillo);
            l1_.Add(Pieces.MarcoPuertaAdobe);
            l1_.Add(Pieces.MarcoPuertaSillar);
            l1_.Add(Pieces.MarcoPuertaTroncos);
            l1_.Add(Pieces.MarcoVentanaPiedra);
            l1_.Add(Pieces.MarcoVentanaLadrillo);
            l1_.Add(Pieces.MarcoVentanaAdobe);
            l1_.Add(Pieces.MarcoVentanaSillar);
            l1_.Add(Pieces.MarcoVentanaTroncos);
        });
        Comprobar.Test("cada pieza nueva está en el catálogo y tiene malla", () =>
        {
            foreach (var id in kit)
            {
                var d = Pieces.Of(id);
                Comprobar.Expect(d, Comprobar.IsNotNull, reason: id);
                var m = PieceMeshes.Model(id);
                Comprobar.Expect(D.DivInt(m.Indices.Length, 3), Comprobar.GreaterThan(10L), reason: id);
                foreach (double v in m.Positions)
                {
                    Comprobar.Expect(double.IsFinite(v), Comprobar.IsTrue, reason: id);
                }
            }
            Comprobar.Expect(Pieces.RoofCorners.Length, 8L);
            Comprobar.Expect(Pieces.Frames.Length, 10L);
        });
        Comprobar.Group("esquinas de techo", () =>
        {
            (double H, long Id, WalkShape Shape, double X, double Yaw, double Z) walk(string id, double yaw = 0.0)
            {
                return (H: 0.0, Id: 1L, Shape: Pieces.Of(id).Walk, X: 0.5 * c, Yaw: yaw, Z: 0.5 * c);
            }
            Comprobar.Test("la exterior empalma con los faldones de sus dos lados", () =>
            {
                foreach (var it2_ in DartList<(string, string)>.Of(new (string, string)[]
                {
                    (Pieces.EsquinaExtTejas, Pieces.TechoTejas),
                    (Pieces.EsquinaExt45Tejas, Pieces.Faldon45Tejas),
                }))
                {
                    var corner = it2_.Item1;
                    var slope = it2_.Item2;
                    (double H, long Id, WalkShape Shape, double X, double Yaw, double Z) p = walk(corner);
                    (double H, long Id, WalkShape Shape, double X, double Yaw, double Z) f = walk(slope);
                    // El borde +x: ahí sigue un faldón que sube en z.
                    foreach (double dz in DartList<double>.Of(new double[] { -0.3, 0.0, 0.3 }))
                    {
                        double x = c - 1e-6;
                        double z = 0.5 * c + dz;
                        Comprobar.Expect(WalkSurfaces.TopOf(p, x, z), Comprobar.CloseTo(WalkSurfaces.TopOf(f, x, z).Value, 1e-9), reason: $"{corner} en +x");
                    }
                    // El borde +z, con el faldón girado (sube en x).
                    (double H, long Id, WalkShape Shape, double X, double Yaw, double Z) g = (H: 0.0, Id: 2L, Shape: f.Shape, X: 0.5 * c, Yaw: (-System.Math.PI) / 2L, Z: 0.5 * c);
                    foreach (double dx in DartList<double>.Of(new double[] { -0.3, 0.0, 0.3 }))
                    {
                        double x = 0.5 * c + dx;
                        double z = c - 1e-6;
                        Comprobar.Expect(WalkSurfaces.TopOf(p, x, z), Comprobar.CloseTo(WalkSurfaces.TopOf(g, x, z).Value, 1e-6), reason: $"{corner} en +z");
                    }
                    // El alero: la esquina −x −z es lo más bajo; +x +z, lo más alto.
                    double low = WalkSurfaces.TopOf(p, 0.01, 0.01).Value;
                    double high = WalkSurfaces.TopOf(p, c - 0.01, c - 0.01).Value;
                    Comprobar.Expect(high, Comprobar.GreaterThan(low));
                }
            });
            Comprobar.Test("la interior baja solo en su esquina", () =>
            {
                (double H, long Id, WalkShape Shape, double X, double Yaw, double Z) p = walk(Pieces.EsquinaIntTejas);
                double corner = WalkSurfaces.TopOf(p, 0.01, 0.01).Value;
                double sideX = WalkSurfaces.TopOf(p, c - 0.01, 0.01).Value;
                double sideZ = WalkSurfaces.TopOf(p, 0.01, c - 0.01).Value;
                Comprobar.Expect(sideX, Comprobar.GreaterThan(corner + 0.2));
                Comprobar.Expect(sideZ, Comprobar.CloseTo(sideX, 1e-9));
                // Más alta que la exterior en el medio (una limahoya, no una lima).
                (double H, long Id, WalkShape Shape, double X, double Yaw, double Z) @out = walk(Pieces.EsquinaExtTejas);
                Comprobar.Expect(WalkSurfaces.TopOf(p, 0.6 * c, 0.3 * c).Value, Comprobar.GreaterThan(WalkSurfaces.TopOf(@out, 0.6 * c, 0.3 * c).Value));
            });
            Comprobar.Test("van en la capa de techo y se apoyan en la pared como un faldón", () =>
            {
                var wall = rec(Pieces.Pared, 0.5 * c, 0.0, 0.0);
                var corner = rec(Pieces.EsquinaExtTejas, 0.5 * c, 0.5 * c, 0.0);
                var s = new BuildSupport(DartList<PieceRecord>.Of(new PieceRecord[] { wall, corner }), (double _1, double _2) => 0.0);
                Comprobar.Expect(s.Supported(corner.Id), Comprobar.IsTrue);
                Comprobar.Expect(Pieces.Of(Pieces.EsquinaInt45Tablas).Layer, CellLayer.Roof);
            });
        });
        Comprobar.Test("la viga diagonal va sobre la pared, un nivel arriba", () =>
        {
            var wall = rec(Pieces.Pared, c, 0.5 * c, 0.0, System.Math.PI / 2L);
            var rafter = rec(Pieces.VigaDiagonal, c, 0.5 * c, l, System.Math.PI / 2L);
            Comprobar.Expect(rafter.Slot, Comprobar.IsNot(wall.Slot));
            var s = new BuildSupport(DartList<PieceRecord>.Of(new PieceRecord[] { wall, rafter }), (double _1, double _2) => 0.0);
            Comprobar.Expect(s.Supported(rafter.Id), Comprobar.IsTrue);
            // No choca con el viajero: va arriba, bajo el techo.
            Comprobar.Expect(Pieces.Of(Pieces.VigaDiagonal45).Solid, Comprobar.IsFalse);
        });
        Comprobar.Group("marcos", () =>
        {
            Comprobar.Test("el hueco vale en su pared y la puerta abre como la de madera", () =>
            {
                foreach (var e in Pieces.Frames.Entries)
                {
                    long mask = (((bool Door, string Wall))(object)e.Value).Door ? WallHoleMeshes.DoorMask : WallHoleMeshes.WindowMask;
                    Comprobar.Expect(WallHoles.Why((((bool Door, string Wall))(object)e.Value).Wall, mask), Comprobar.IsNull, reason: ((string)(object)e.Key));
                    var d = Pieces.Of(((string)(object)e.Key));
                    Comprobar.Expect(d.Category, PieceCategory.Openings);
                    if ((((bool Door, string Wall))(object)e.Value).Door)
                    {
                        Comprobar.Expect(d.Use, PieceUse.Door, reason: ((string)(object)e.Key));
                        Comprobar.Expect(PieceRecords.LeafIds, Comprobar.Contains(((string)(object)e.Key)));
                    }
                    else
                    {
                        Comprobar.Expect(d.Cost.Get("vidrio"), 1L, reason: ((string)(object)e.Key));
                    }
                }
                // La ventana lleva vidrio en su hueco.
                Comprobar.Expect(WallHoles.Glass(WallHoleMeshes.WindowMask), WallHoles.Holes(WallHoleMeshes.WindowMask));
            });
            Comprobar.Test("el marco de puerta deja pasar abierto y tapa cerrado", () =>
            {
                var b = new BuildBase(1L, Vector3.Create(0.0, 12500.0, 0.0), Vector3.Create(0.0, 1.0, 0.0), "A");
                var door = rec(Pieces.MarcoPuertaPiedra, 0.5 * c, 0.0, 0.0);
                float[] shut = PieceRecords.Solids(b, DartList<PieceRecord>.Of(new PieceRecord[] { door }));
                float[] open = PieceRecords.Solids(b, DartList<PieceRecord>.Of(new PieceRecord[] { door }), open: DartSet<long>.Of(new long[] { door.Id }));
                Comprobar.Expect(shut.Length, Comprobar.GreaterThan(open.Length));
            });
        });
        Comprobar.Test("troncos, sillar y adobe: muros que se abren y apoyos", () =>
        {
            foreach (var id in DartList<string>.Of(new string[] { Pieces.ParedTroncos, Pieces.MediaParedTroncos, Pieces.MediaParedAdobe }))
            {
                Comprobar.Expect(WallHoles.CanHole(id), Comprobar.IsTrue, reason: id);
            }
            Comprobar.Expect(WallHoles.RowsOf(Pieces.MediaParedTroncos), 2L);
            // La viga de tronco sostiene un piso como la de madera.
            var post = rec(Pieces.PosteTroncos, 0.0, 0.0, 0.0);
            var post2 = rec(Pieces.PosteTroncos, c, 0.0, 0.0);
            var beam = rec(Pieces.VigaTroncos, 0.5 * c, 0.0, l);
            var s = new BuildSupport(DartList<PieceRecord>.Of(new PieceRecord[] { post, post2, beam }), (double _1, double _2) => 0.0);
            Comprobar.Expect(s.Supported(beam.Id), Comprobar.IsTrue);
        });
        Comprobar.Test("la cabaña de la prueba (v3_kit) se asienta entera, sin choques", () =>
        {
            foreach (var ground in DartList<System.Func<double, double, double>>.Of(new System.Func<double, double, double>[]
            {
                (double x, double z) => 0.0,
                (double x, double z) => (-x) * 0.08 + z * 0.05,
            }))
            {
                var seat = PlanSeat.Seat(ObraProbe.KitCabin, 0L, 0.0, 0.0, ground);
                Comprobar.Expect(seat.Why, Comprobar.IsNull);
                Comprobar.Expect(PlanSeat.LooseOf(seat, ground), Comprobar.IsEmpty);
                long id = 0;
                var slots = D.Build(new DartSet<string>(), l3_ =>
                {
                    foreach ((double H, string Type, double X, double Yaw, double Z) p in seat.Pieces)
                    {
                        l3_.Add(new PieceRecord(id: id++, @base: 1L, type: p.Type, x: p.X, z: p.Z, h: p.H, yaw: p.Yaw, author: "", born: 0.0).Slot);
                    }
                });
                Comprobar.Expect(slots.Length, seat.Pieces.Length);
            }
        });
    }
}
